// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Bajas por arma y camuflajes de maestría (se ganan, no se eligen de entrada).
//   - Cuando TÚ golpeas a un enemigo o animal se anota con qué arma; si cae, la baja es de esa arma. Se mira en tu
//     propio PC, así que funciona igual si eres el anfitrión o el invitado.
//   - Solo se revisan los que acabas de herir, cuatro veces por segundo. Sin nadie herido no se hace nada.
//   - Las bajas seguidas hacen una racha que sube el brillo de los camuflajes con luz; el arco sube con la cuerda.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using HarmonyLib;
using RedLoader;
using Sons.Ai.Vail;
using Sons.Weapon;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;

namespace WeaponSkins;

internal static class Maestria
{
    internal static Dictionary<int, int> Bajas = new();        // arma -> bajas
    internal static int Total { get; private set; }
    private static string Archivo => Path.Combine(Application.dataPath, "..", "UserData", "ArmasAccesorios_Bajas.json");

    internal static void Iniciar()
    {
        try
        {
            if (File.Exists(Archivo))
                Bajas = JsonSerializer.Deserialize<Dictionary<int, int>>(File.ReadAllText(Archivo)) ?? new();
        }
        catch (Exception ex)
        {
            RLog.Warning("[Kills] reading: " + ex.Message);
        }
        Total = Bajas.Values.Sum();
        var h = new HarmonyLib.Harmony("edwingg.weaponskins.kills");
        foreach (var t in new[] { typeof(AlHerir) })
            try
            {
                h.PatchAll(t);
            }
            catch (Exception ex)
            {
                RLog.Warning("[Kills] hook: " + ex.Message);
            }
    }

    private static void Guardar()
    {
        try
        {
            string t = Archivo + ".nuevo";
            File.WriteAllText(t, JsonSerializer.Serialize(Bajas));
            File.Move(t, Archivo, true);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Kills] saving: " + ex.Message);
        }
    }

    // ---------------------------------------------------------------- qué está ganado
    /// <summary>Por cuánto se multiplica lo que pide cada una.</summary>
    internal static int Veces => Mathf.Clamp(Config.Reto?.Value ?? 1, 1, Tope);
    internal const int Tope = 20;
    internal static int De(int arma) => Bajas.TryGetValue(arma, out int n) ? n : 0;

    internal static bool Abierta(Skin s, int arma) =>
        s == null
        || (s.BajasArma == 0 || De(arma) >= s.BajasArma) && (s.BajasTotal == 0 || Total >= s.BajasTotal);

    internal static string Falta(Skin s, int arma) =>
        s.BajasArma > 0
        ? $"{Math.Min(De(arma), s.BajasArma)}/{s.BajasArma} {T("bajas", "kills")}"
        : $"{Math.Min(Total, s.BajasTotal)}/{s.BajasTotal} {T("en total", "in total")}";

    internal static Skin Proxima(int arma) => Skins.Todas.FirstOrDefault(s => s.BajasArma > 0 && !Abierta(s, arma));
    internal static Skin ProximaTotal() => Skins.Todas.FirstOrDefault(s => s.BajasTotal > 0 && Total < s.BajasTotal);

    // ---------------------------------------------------------------- a quién acabo de herir
    private class Herido { public VailActor Quien; public int Id, Arma; public float Cuando; }
    private static readonly List<Herido> _heridos = new();
    private static float _prox;
    private const float Espera = 25f;      // por si se desangra o se quema
    internal static int UltimoDisparo;
    internal static float DisparoEn = -99f;
    private const int Lanza = 474;

    internal static void Disparo(int arma)
    {
        if (arma > 0)
        {
            UltimoDisparo = arma;
            DisparoEn = Time.time;
        }
    }

    internal static void Golpe(DamageNode nodo, IImpactData dato)
    {
        if (LocalPlayer.Transform == null || nodo == null || dato == null) return;
        var tipo = dato.ImpactType;
        if (tipo != ImpactType.Projectile && tipo != ImpactType.Melee) return;
        var de = dato.Sender?.GetRootTransform();
        bool mio = de != null && de.IsChildOf(LocalPlayer.Transform.root);
        var a = nodo.GetComponentInParent<VailActor>();
#if PRUEBA
        RLog.Msg($"[A] impacto {tipo} {dato.ProjectileType} jugador {dato.IsPlayer} de {(de == null ? "nadie" : de.name)} mío {mio} a {(a == null ? "nadie" : a.TypeId + " muerto " + a._isDead)}");
        if (a == null)
        {
            string ru = nodo.name;
            var tt = nodo.transform;
            for (int i = 0; i < 8 && tt.parent != null; i++)
            {
                tt = tt.parent;
                ru = tt.name + "/" + ru;
            }
            var gr = nodo.GetRootTransform();
            RLog.Msg($"[A]   nodo {ru} | raíz {(gr == null ? "-" : gr.name)} | hijo {(gr == null ? "-" : gr.GetComponentInChildren<VailActor>()?.name)} | carne {nodo.IsFlesh()}");
        }
#endif
        if (!mio || a == null || a._isDead || dato.IsPlayerTrap) return;
        if (a.ClassId != VailActorClassId.Animal && !ProjectSettings.IsEnemy(a.TypeId))
            return;      // Kelvin y Virginia no cuentan
        int arma = 0;
        if (tipo == ImpactType.Projectile)
            arma = dato.ProjectileType == ImpactProjectileType.Spear ? Lanza
            : Time.time - DisparoEn < 12f ? UltimoDisparo
            : 0;
        if (arma == 0)
        {
            var it = LocalPlayer.Inventory?.RightHandItem;
            if (it != null) arma = it._itemID;
        }
        if (arma == 0) return;
        int id = a.GetInstanceID();
        var h = _heridos.Find(x => x.Id == id);
        if (h == null)
            _heridos.Add(h = new Herido { Id = id });
        h.Quien = a;
        h.Arma = arma;
        h.Cuando = Time.time;
        _prox = 0f;
    }

    /// <summary>Cada cuadro: sin heridos ni racha son dos comparaciones.</summary>
    internal static void Paso()
    {
        if (_heridos.Count == 0) return;
        float ya = Time.time;
        if (ya < _prox) return;
        _prox = ya + .25f;
        for (int i = _heridos.Count - 1; i >= 0; i--)
        {
            var h = _heridos[i];
            if (h.Quien == null || ya - h.Cuando > Espera)
            {
                _heridos.RemoveAt(i);
                continue;
            }
            if (!h.Quien._isDead) continue;
            _heridos.RemoveAt(i);
            Baja(h.Arma);
        }
    }

    internal static void Olvidar()
    {
        _heridos.Clear();
        _racha = 0;
        _rachaHasta = 0f;
        _avisos.Clear();
    }

    // ---------------------------------------------------------------- una baja
    private static int _racha;
    private static float _rachaHasta;

    /// <summary>0 a 1: sube con cada baja seguida, aguanta un rato y se apaga suave.</summary>
    internal static float Calor
    {
        get
        {
            if (_racha == 0)
                return 0f;
            float queda = _rachaHasta - Time.time;
            if (queda <= 0f)
            {
                _racha = 0;
                return 0f;
            }
            return Mathf.Min(1f, .4f + .2f * (_racha - 1)) * Mathf.Clamp01(queda / 6f);
        }
    }

    private static bool Gano(Skin s, int antes, int total0) =>
        s.BajasArma > 0 && antes < s.BajasArma && antes + 1 >= s.BajasArma
        || s.BajasTotal > 0 && total0 < s.BajasTotal && Total >= s.BajasTotal;

    internal static void Baja(int arma)
    {
        int antes = De(arma), total0 = Total;
        Bajas[arma] = antes + 1;
        Total++;
        _racha++;
        _rachaHasta = Time.time + 20f;
        Movimiento.Golpe(1f);
        Guardar();
#if PRUEBA
        RLog.Msg($"[A] baja con {arma}: {antes + 1}, total {Total}, racha {_racha}");
#endif
        if (Skins.Todas.Any(s => Gano(s, antes, total0))) Skins.Cambiaron();      // vuelve la que estaba guardada
        if (!Config.AvisoBajas.Value) return;
        bool gano = false;
        foreach (var s in Skins.Todas)
            if (Gano(s, antes, total0))
            {
                _avisos.RemoveAll(v => v.S == null);
                _avisos.Add(new Aviso { S = s, Arma = arma, Dura = 7f });
                gano = true;
            }
        if (!gano && !_avisos.Any(v => v.S != null))
        {
            _avisos.Clear();
            _avisos.Add(new Aviso { Arma = arma, Dura = 2.6f });
        }
    }

    // ---------------------------------------------------------------- aviso
    private class Aviso { public Skin S; public int Arma; public float Dura, Desde = -1f; }
    private static readonly List<Aviso> _avisos = new();
    internal static bool HayAviso => _avisos.Count > 0;
    private static GUIStyle _peq, _grande;
    private static int _nombreDe;
    private static string _nombre;

    private static string Nombre(int arma)
    {
        if (_nombreDe == arma && _nombre != null) return _nombre;
        _nombreDe = arma;
        _nombre = T("Arma", "Weapon");
        try
        {
            if (Sons.Items.Core.ItemDatabaseManager.TryFindItemById(arma, out var d) && d != null)
                _nombre = d.UiData?.GetTitleLocalized() ?? d.Name;
        }
        catch { }
        return _nombre;
    }

    private static void Caja(Rect r, Color c)
    {
        var p = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = p;
    }

    internal static void Dibujar()
    {
        if (Event.current.type != EventType.Repaint) return;
        var v = _avisos[0];
        float ya = Time.unscaledTime;
        if (v.Desde < 0f)
            v.Desde = ya;
        float t = ya - v.Desde;
        if (t > v.Dura)
        {
            _avisos.RemoveAt(0);
            return;
        }
        _peq ??= new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true };
        _grande ??= new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, richText = true };
        float alfa = Mathf.Clamp01(Mathf.Min(t / .25f, (v.Dura - t) / .6f)), corre = (1f - Mathf.Clamp01(t / .25f)) * 30f;
        var gc = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alfa);
        if (v.S == null)
        {   // baja sencilla: cuánto falta para el siguiente
            int n = De(v.Arma);
            var s = Proxima(v.Arma) ?? ProximaTotal();
            int meta = s == null ? 0 : s.BajasArma > 0 ? s.BajasArma : s.BajasTotal, van = s != null && s.BajasArma == 0 ? Total : n;
            var r = new Rect(Screen.width - 300f + corre, Screen.height * .62f, 270f, s != null ? 50f : 28f);
            Caja(r, new Color(.05f, .055f, .07f, .82f * alfa));
            Caja(new Rect(r.x, r.y, 3f, r.height), new Color(.56f, .64f, 1f, alfa));
            GUI.Label(new Rect(r.x + 12, r.y + 4, 250, 20), $"<b>{Nombre(v.Arma)}</b>  <color=#8fa3ff>{n} {(n == 1 ? T("baja", "kill") : T("bajas", "kills"))}</color>", _peq);
            if (s != null)
            {
                GUI.Label(new Rect(r.x + 12, r.y + 21, 250, 20), $"<color=#9aa0aa>{s.Nombre}: {van}/{meta}</color>", _peq);
                var b = new Rect(r.x + 12, r.yMax - 7, r.width - 24, 3);
                Caja(b, new Color(.2f, .21f, .25f, alfa));
                b.width *= Mathf.Clamp01(van / (float)meta);
                Caja(b, new Color(.36f, .86f, .48f, alfa));
            }
        }
        else
        {
            float w = 420f, h = 96f;
            var r = new Rect((Screen.width - w) / 2f, Screen.height * .16f - corre, w, h);
            Caja(r, new Color(.05f, .055f, .07f, .92f * alfa));
            Caja(new Rect(r.x, r.y, w, 3f), new Color(.56f, .64f, 1f, alfa));
            var m = Skins.Muestra(v.S);
            var q = new Rect(r.x + 12, r.y + 14, 116, 68);
            if (m != null)
                GUI.DrawTexture(q, m, ScaleMode.StretchToFill, false);
            GUI.Label(new Rect(r.x + 142, r.y + 12, 270, 20), T("<color=#8fa3ff>CAMUFLAJE DE MAESTRÍA</color>", "<color=#8fa3ff>MASTERY SKIN UNLOCKED</color>"), _peq);
            GUI.Label(new Rect(r.x + 142, r.y + 29, 270, 28), v.S.Nombre, _grande);
            GUI.Label(new Rect(r.x + 142, r.y + 60, 270, 20), $"<color=#b4b8bf>{(v.S.BajasArma > 0
                ? (Comun.Idioma.Chino
                ? $"用于 {Nombre(v.Arma)} · {v.S.BajasArma} 次击杀"
                : T($"Para {Nombre(v.Arma)} · {v.S.BajasArma} bajas", $"For {Nombre(v.Arma)} · {v.S.BajasArma} kills"))
                : (Comun.Idioma.Chino
                ? $"用于你的所有武器 · {v.S.BajasTotal} 次击杀"
                : T($"Para todas tus armas · {v.S.BajasTotal} bajas", $"For all your weapons · {v.S.BajasTotal} kills")))}</color>", _peq);
        }
        GUI.color = gc;
    }

    // ---------------------------------------------------------------- qué tan tenso está el arco (o el tirachinas)
    private static RangedWeaponController _arco;
    private static float _tension;
    internal static float Tension => _tension;
#if PRUEBA
    internal static float Fija = -1f;

    internal static void PonerCero()
    {
        Bajas.Clear();
        Total = 0;
        _racha = 0;
        Guardar();
    }
#endif
    /// <summary>El arma que tengo en la mano se tensa (arcos y tirachinas): en reposo su luz queda más baja, para que se note al tensar.</summary>
    internal static bool ConCuerda;

    internal static void MirarArco(RangedWeaponController c)
    {
        if (c != null && (_arco is null || _arco.Pointer != c.Pointer))
            ConCuerda = c.TryCast<BowWeaponController>() != null || c.TryCast<SlingshotWeaponController>() != null;
        if (c == null || !ConCuerda)
        {
            _tension = 0f;
            ConCuerda = false;
        }
        _arco = c;
    }

    internal static void PasoArco()
    {
#if PRUEBA
        if (Fija >= 0f)
        {
            _tension = Fija;
            return;
        }
#endif
        if (_arco is null || !ConCuerda)
            return;
        if (_arco == null)
        {
            _arco = null;
            _tension = 0f;
            ConCuerda = false;
            return;
        }
        var est = _arco._attackState;
        bool tensa = _arco._isCharging && est != RangedWeaponController.AttackState.Idle && !_arco._isReloading;
        float meta = !tensa ? 0f : est == RangedWeaponController.AttackState.MidAttack ? 1f : .8f;
        _tension = Mathf.MoveTowards(_tension, meta, Time.deltaTime * (tensa ? 1.5f : 4f));
    }
}

/// <summary>Todo golpe que se calcula en este PC pasa por aquí.</summary>
[HarmonyPatch(typeof(DamageNode), "OnImpact")]
internal static class AlHerir
{
    private static void Prefix(DamageNode __instance, IImpactData impactData)
    {
        try
        {
            Maestria.Golpe(__instance, impactData);
        }
        catch (Exception ex)
        {
            if (!_dicho)
            {
                _dicho = true;
                RLog.Warning("[Kills] hit: " + ex);
            }
        }
    }

    private static bool _dicho;
}
