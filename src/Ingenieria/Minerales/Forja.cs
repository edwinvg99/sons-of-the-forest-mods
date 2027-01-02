// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las armas recubiertas: qué metal lleva cada una, cuánto cambia y cómo se ve. Cada jugador guarda las suyas; a los demás se les cuenta para que las vean.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using RedLoader;
using Sons.Items.Core;
using Sons.Player;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Minerales;

public class DatosForja { public string Armas; }
public class GuardadoForja : ICustomSaveable<DatosForja>
{
    public string Name =>
    "MineralesArmas";
    public bool IncludeInPlayerSave =>
    true;
    public DatosForja Save() =>
    new() { Armas = string.Join(";", Forja.Mias.Select(x => x.Key + ":" + x.Value)) };
    public void Load(DatosForja d) =>
    Forja.Recibir(d);
}
internal static class Forja
{
    internal static readonly Dictionary<int, byte> Mias = new();
    internal static readonly GuardadoForja Guardado = new();
    internal static Metal Lleva(int id) =>
    !Comun.Interruptor.Apagados && Mias.TryGetValue(id, out byte m) ? (Metal)m : Metal.Nada;
    internal static string Nombre(Metal m) =>
        m switch { Metal.Cobre => T("Cobre", "Copper"), Metal.Hierro => T("Hierro", "Iron"), Metal.Oro => T("Oro", "Gold"), Metal.Diamante => T("Diamante", "Diamond"), Metal.Solafita => T("Solafita", "Solafite"), _ => T("Sin recubrir", "Uncoated") };
    internal static Color De(Metal m) =>
        m switch { Metal.Cobre => new(.95f, .42f, .20f), Metal.Hierro => new(.62f, .64f, .68f), Metal.Oro => new(1f, .70f, .22f), Metal.Diamante => new(.32f, .86f, 1f), Metal.Solafita => new(1f, .52f, .10f), _ => Color.gray };
    private static Color Tinte(Metal m) =>
        m switch { Metal.Cobre => new(.90f, .42f, .22f), Metal.Hierro => new(.66f, .63f, .61f), Metal.Oro => new(1f, .70f, .15f), Metal.Diamante => new(.36f, .85f, .98f), _ => new(1f, .50f, .08f) };

    internal static void Recibir(DatosForja d)
    {
        Mias.Clear();
        if (!string.IsNullOrEmpty(d?.Armas))
            foreach (var x in d.Armas.Split(';'))
            {
                var p = x.Split(':');
                if (p.Length == 2
                && int.TryParse(p[0], out int i)
                && byte.TryParse(p[1], out byte m)
                && m is > 0 and <= (byte)Metal.Solafita)
                    Mias[i] = m;
            }
    }

    // ---------- qué se puede recubrir ----------
    private static readonly HashSet<int> _no = new() { 394, 353, 503, 688 };
    private static List<int> _todas;

    /// <summary>Todo lo que corta o golpea y se lleva en la mano, menos lo que funciona con motor, corriente o fuego.</summary>
    internal static List<int> Todas
    {
        get
        {
            if (_todas != null)
                return _todas;
            var l = new List<int>();
            foreach (int id in new[] { 663, 431, 356, 379, 380, 359, 367, 477, 474, 485, 525, 340 })
            {
                var d = ItemDatabaseManager.ItemById(id);
                if (d != null && d.MeleeWeaponData != null)
                    l.Add(id);
            }
            return _todas = l;
        }
    }

    internal static bool Sirve(int id) => Todas.Contains(id) && !_no.Contains(id);

    // ---------- lo que cambia ----------
    private struct Era
    {
        internal float Dano, Suelo, Carga, Vel, Cansado, Bloqueo, Esf, EsfSuelo, EsfCarga, Derriba, Corte, Peso;
    }

    private static readonly Dictionary<int, Era> _era = new();

    /// <summary>Los números del arma son los del juego por lo que da el metal. Al salir de la partida vuelven a ser los de siempre.</summary>
    internal static void Aplicar(int id)
    {
        var d = ItemDatabaseManager.ItemById(id)?.MeleeWeaponData;
        if (d == null)
            return;
        if (!_era.TryGetValue(id, out var e))
            _era[id] = e = new Era { Dano = d.Damage, Suelo = d.GroundSmashDamage, Carga = d.ChargeAttackDamage, Vel = d.SwingSpeed, Cansado = d.SwingSpeedTired, Bloqueo = d.BlockDamagePercent, Esf = d.StaminaCost, EsfSuelo = d.GroundSmashStamina, EsfCarga = d.ChargeAttackStamina, Derriba = d.KnockdownCriticalPercent, Corte = d.Dismember, Peso = d.Weight };
        var m = Motor.Da(id, Lleva(id));
        d.BlockDamagePercent = e.Bloqueo <= 0 ? e.Bloqueo : 1 - (1 - e.Bloqueo) * (1 - m.Bloqueo);
        d.StaminaCost = e.Esf * m.Esfuerzo;
        d.GroundSmashStamina = e.EsfSuelo * m.Esfuerzo;
        d.ChargeAttackStamina = e.EsfCarga * m.Esfuerzo;
        d.KnockdownCriticalPercent = e.Derriba + m.Derriba;
        d.Dismember = e.Corte * m.Corte;
        d.Weight = e.Peso * m.Peso;
        d.Damage = e.Dano * m.Dano;
        d.GroundSmashDamage = e.Suelo * m.Dano;
        d.ChargeAttackDamage = e.Carga * m.Dano;
        d.SwingSpeed = e.Vel * m.Vel;
        d.SwingSpeedTired = e.Cansado * m.Vel;
        try
        {
            foreach (var c in LocalPlayer.Transform.root.GetComponentsInChildren<Sons.Weapon.GenericMeleeWeaponController>(false))
                if (c.GetItemId() == id)
                    Afilar(c, id);
        }
        catch { }
    }

    /// <summary>La rapidez del brazo en el arma empuñada. El tamaño del corte (_treeMaxSwingHits) no se toca: más grande, los golpes caen en el mismo hueco y no quitan nada.</summary>
    private static void Afilar(Sons.Weapon.GenericMeleeWeaponController c, int id) => c.ApplySwingSpeed();

    internal static void Todo()
    {
        foreach (int id in Mias.Keys.Concat(_era.Keys).Distinct().ToList()) Aplicar(id);
    }

    /// <summary>Con los mods apagados las armas pegan y se ven como las del juego; el recubrimiento no se pierde.</summary>
    internal static void Interruptor()
    {
        Todo();
        RepintarTodo();
    }

    internal static void Olvidar()
    {
        Mias.Clear();
        foreach (var (id, e) in _era)
        {
            var d = ItemDatabaseManager.ItemById(id)?.MeleeWeaponData;
            if (d == null)
                continue;
            d.Damage = e.Dano;
            d.GroundSmashDamage = e.Suelo;
            d.ChargeAttackDamage = e.Carga;
            d.SwingSpeed = e.Vel;
            d.SwingSpeedTired = e.Cansado;
            d.BlockDamagePercent = e.Bloqueo;
            d.StaminaCost = e.Esf;
            d.GroundSmashStamina = e.EsfSuelo;
            d.ChargeAttackStamina = e.EsfCarga;
            d.KnockdownCriticalPercent = e.Derriba;
            d.Dismember = e.Corte;
            d.Weight = e.Peso;
        }
        _era.Clear();
        _vivas.Clear();
        _todas = null;
        _umbral.Clear();
        foreach (var c in _copias.Values)
            if (c != null)
                UnityEngine.Object.Destroy(c);
        _copias.Clear();
        foreach (var t in _hechas.Values)
            if (t != null)
                UnityEngine.Object.Destroy(t);
        _hechas.Clear();
        _limpias.Clear();
    }

    /// <summary>El juego tumba el árbol cuando le falta cierta parte de la madera (40 %). Con un hacha recubierta hace falta quitarle menos. Se pone en cada hachazo sobre
    /// los troncos ya empezados que estén al lado, y con un hacha sin recubrir vuelve al número del juego. «CheckPercentage» no sirve para esto: el juego no pasa por ahí.</summary>
    internal static void Talar(int id)
    {
        float t = Motor.Da(id, Lleva(id)).Tala;
        if (t <= 1f && _umbral.Count == 0)
            return;
        var yo = LocalPlayer.Transform.position;
        foreach (var tc in UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.TreeCutting.TreeCutManager>())
        {
            if (tc._broken || (tc.transform.position - yo).sqrMagnitude > 36f)
                continue;
            if (!_umbral.TryGetValue(tc.Pointer, out float era))
                _umbral[tc.Pointer] = era = tc._breakThreshold;
            tc._breakThreshold = era / Mathf.Max(1f, t);
#if PRUEBA
            RLog.Msg($"[Minas] tala: quitado {tc.GetGrid()?._removedPercent:F1} de {tc._breakThreshold:F1} (era {era})");
#endif
        }
    }

    private static readonly Dictionary<IntPtr, float> _umbral = new();

    internal static void Forjar(int id, Metal m)
    {
        Mias[id] = (byte)m;
        Aplicar(id);
        Repintar(0);
        Minas.Contar_();
        Comun.Rotulo.Otra();
    }

    internal static string Letrero(int id)
    {
        var m = Lleva(id);
        return m == Metal.Nada || !Minas.Activo || !Comun.EnPantalla.Si
        ? null
        : $"<color=#{Comun.Rotulo.Hex(Color.Lerp(De(m), Color.white, .25f))}>{Nombre(m)}</color>";
    }

    /// <summary>Un pico para empezar, armado en la manta con piedras, palos y cuerda: sin él no se podría sacar el primer mineral.</summary>
    internal static void Basico()
    {
        try
        {
            var b = GameState.CraftingSystem._recipeDatabase._recipes;
            for (int i = 0; i < b.Count; i++)
            {
                var q = b[i]._resultingItems;
                if (q != null && q.Count > 0 && q[0].Id == Motor.Pico)
                    return;
            }
            new SonsSdk.ItemTools.RecipeBuilder().AddIngredient(393, 4).AddIngredient(392, 2).AddIngredient(403, 1).AddResult(Motor.Pico).Animation(SonsSdk.ItemTools.CraftAnimations.CraftedSpear).BuildAndAdd();
        }
        catch (Exception ex)
        {
            RLog.Warning("[Minas] pico: " + ex.Message);
        }
    }

    // ---------- cómo se ven ----------
    private sealed class Viva
    {
        internal GameObject G;
        internal int Id;
        internal ulong De;
        internal float Otra;
        internal byte Puesto;
    }

    private static readonly List<Viva> _vivas = new();
    private static readonly int PMetal = Shader.PropertyToID("_GoldAmount");
    private static MaterialPropertyBlock _b;

    /// <summary>Por aquí pasa toda arma que aparece en una mano, propia o ajena.</summary>
    public static void AlEmpunar(InventoryProps __instance, GameObject newObjectInstance, Sons.Inventory.ItemInstance itemInstance)
    {
        try
        {
            if (!Minas.Activo || newObjectInstance == null || itemInstance == null)
                return;
            int id = itemInstance._itemID;
            if (!Sirve(id))
                return;
            ulong de = 0;
            if (LocalPlayer.Transform == null || !__instance.transform.IsChildOf(LocalPlayer.Transform.root))
            {
                var e = __instance.GetComponentInParent<BoltEntity>();
                if (e == null || !e.isAttached)
                    return;
                de = e.networkId.Packed;
            }
            _vivas.RemoveAll(v => v.G == null || v.G == newObjectInstance);
            var n = new Viva { G = newObjectInstance, Id = id, De = de, Otra = Time.unscaledTime + .25f };
            _vivas.Add(n);
            Anotar(n);
            Pintar(n);
            if (de == 0)
            {
                var c = newObjectInstance.GetComponentInChildren<Sons.Weapon.GenericMeleeWeaponController>(true);
                if (c != null)
                    Afilar(c, id);
            }
        }
        catch (Exception ex) { RLog.Warning("[Minas] mano: " + ex.Message); }
    }

    internal static void Repintar(ulong de)
    {
        foreach (var v in _vivas)
            if (v.G != null && v.De == de)
            {
                v.Otra = Time.unscaledTime + .25f;
                Pintar(v);
            }
    }

    internal static void RepintarTodo()
    {
        foreach (var v in _vivas)
            if (v.G != null)
                Pintar(v);
    }

    private static float _proxMira;

    internal static void Paso(float t)
    {
        bool mira = t > _proxMira;
        if (mira)
            _proxMira = t + 1f;
        for (int i = _vivas.Count - 1; i >= 0; i--)
        {
            var v = _vivas[i];
            if (v.G == null)
                _vivas.RemoveAt(i);
            else if (v.Otra > 0 && t > v.Otra)
            {
                v.Otra = 0;
                Pintar(v);
            }
            else if (mira && v.Puesto != 0 && v.G.activeInHierarchy && !Sigue(v))
                Pintar(v);
        }
    }

    private static Metal Cual(Viva v)
    {
        if (!Config.Brillo.Value)
            return Metal.Nada;
        if (v.De == 0)
            return Lleva(v.Id);
        return Minas.M.Armas.TryGetValue(v.De, out var l) && l.TryGetValue(v.Id, out byte m)
        ? (Metal)m
        : Metal.Nada;
    }

    private static void Pintar(Viva v)
    {
        var m = Cual(v);
        if (m == Metal.Nada && v.Puesto == 0)
            return;
        v.Puesto = (byte)m;
        int n = Vestir(v.G.transform, v.Id, m);
#if PRUEBA
        RLog.Msg($"[Minas] pinto {v.Id} de {v.De} con {m}: {n} partes");
#endif
    }

    private const string Sangre = "BloodOnItemInstance";
    private static readonly Dictionary<(int, Metal), Material> _copias = new();
    private static readonly Dictionary<(int, string, int), Texture> _limpias = new();
    private static readonly Dictionary<(int, Metal), Texture2D> _hechas = new();
    internal static float Metalico = .68f, Pulido = .85f;
    private static readonly int PMapa = Shader.PropertyToID("_BaseColorMap"), PBase = Shader.PropertyToID("_BaseColor"), PMet = Shader.PropertyToID("_Metallic"), PSmo = Shader.PropertyToID("_Smoothness"), PMascara = Shader.PropertyToID("_GoldRevealMask");
    private static readonly System.Reflection.MethodInfo _vista = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "WeaponSkins")?.GetTypes().FirstOrDefault(t => t.Name == "VistaScopeWorks")?.GetMethod("Cambio", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
    private static bool EsMia(Texture t) => t != null && t.name.StartsWith("Metal ");

    /// <summary>Recién empuñada, antes de que un camuflaje la cambie: así se sabe cómo era.</summary>
    private static void Anotar(Viva v)
    {
        foreach (var r in v.G.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
                if (ms[i] != null
                && ms[i].HasProperty(PMetal)
                && ms[i].GetTexture(PMapa) is Texture t
                && !EsMia(t)
                && !t.name.StartsWith("Skin "))
                    _limpias[(v.Id, r.name, i)] = t;
        }
    }

    /// <summary>La textura del arma con el metal encima, solo donde el juego dice que va el baño: el mango queda como es. Se hace una vez por arma y metal.</summary>
    private static Texture2D Hacer(Texture de, Texture mascara, Metal m)
    {
        var k = (de.GetInstanceID(), m);
        if (_hechas.TryGetValue(k, out var h) && h != null)
            return h;
        const int L = 512;
        var a = Leer(de, L);
        var b = mascara == null ? null : Leer(mascara, L);
        var c = Tinte(m);
        var n = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color32>(L * L);
        var so = n.AsSpan();
        for (int i = 0; i < so.Length; i++)
        {
            var x = a[i];
            float l = (x.r * .3f + x.g * .59f + x.b * .11f) / 255f, q = b == null
            ? 1f
            : Mathf.Clamp01((Mathf.Max(b[i].r, Mathf.Max(b[i].g, b[i].b)) / 255f - .04f) * 8f), f = .72f + .42f * Mathf.Sqrt(l);
            so[i] = new Color32(M(x.r, c.r * f, q), M(x.g, c.g * f, q), M(x.b, c.b * f, q), x.a);
        }
        h = new Texture2D(L, L, TextureFormat.RGBA32, true, false) { name = "Metal " + m + " " + de.name, hideFlags = HideFlags.DontUnloadUnusedAsset, anisoLevel = 4 };
        h.SetPixels32(n);
        h.Apply(true, false);
        h.Compress(true);
        h.Apply(false, true);
        return _hechas[k] = h;
    }

    private static byte M(byte a, float b, float q) => (byte)Mathf.Clamp(Mathf.Lerp(a, b * 255f, q), 0, 255);

    private static Color32[] Leer(Texture t, int l)
    {
        var rt = RenderTexture.GetTemporary(l, l, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var antes = RenderTexture.active;
        bool sr = GL.sRGBWrite;
        GL.sRGBWrite = true;
        Graphics.Blit(t, rt);
        RenderTexture.active = rt;
        var x = new Texture2D(l, l, TextureFormat.RGBA32, false);
        x.ReadPixels(new Rect(0, 0, l, l), 0, 0);
        RenderTexture.active = antes;
        GL.sRGBWrite = sr;
        RenderTexture.ReleaseTemporary(rt);
        Color32[] c = x.GetPixels32();
        UnityEngine.Object.Destroy(x);
        return c;
    }

    private static void Bano(Material x, Metal m, Texture limpia)
    {
        limpia ??= x.GetTexture(PMapa);
        if (limpia == null)
            return;
        if (m == Metal.Nada)
        {
            x.SetTexture(PMapa, limpia);
            return;
        }
        x.SetFloat(PMetal, 0);
        x.SetTexture(PMapa, Hacer(limpia, x.GetTexture(PMascara), m));
        x.SetColor(PBase, Color.white);
        x.SetFloat(PMet, Metalico);
        x.SetFloat(PSmo, Pulido);
    }

    /// <summary>Va en el material y no aparte, porque hay mods de miras que redibujan el arma y solo ven el material. Si lleva un camuflaje del mod de camuflajes, cada quien elige cuál se ve.</summary>
    internal static int Vestir(Transform g, int id, Metal m)
    {
        var l = g.GetComponentsInChildren<Renderer>(true);
        if (m != Metal.Nada && !Config.Tapa.Value)
            foreach (var r in l)
            {
                if (r.name == "SkinBrillo" && r.gameObject.activeSelf)
                    return -1;
                foreach (var x in r.sharedMaterials)
                    if (x != null
                    && (x.name.Contains(" skin ")
                    || x.HasProperty(PMapa) && x.GetTexture(PMapa) is Texture t && t.name.StartsWith("Skin ")))
                        return -1;
            }
        _b ??= new MaterialPropertyBlock();
        int n = 0;
        bool cambio = false;
        foreach (var r in l)
        {
            if (r.name == "SkinBrillo")
            {
                if (m != Metal.Nada && r.gameObject.activeSelf)
                {
                    r.gameObject.SetActive(false);
                    cambio = true;
                }
                continue;
            }
            var ms = r.sharedMaterials;
            bool otra = false, mia = false;
            for (int i = 0; i < ms.Length; i++)
            {
                var x = ms[i];
                if (x == null || !x.HasProperty(PMetal))
                    continue;
                mia = true;
                _limpias.TryGetValue((id, r.name, i), out var limpia);
                if (x.name.EndsWith(Sangre))
                {
                    Bano(x, m, limpia);
                    continue;
                }
                if (m == Metal.Nada)
                    continue;
                var k = (limpia != null ? limpia.GetInstanceID() : x.GetInstanceID(), m);
                if (!_copias.TryGetValue(k, out var c) || c == null)
                {
                    c = new Material(x) { name = x.name + " metal", hideFlags = HideFlags.DontUnloadUnusedAsset };
                    Bano(c, m, limpia);
                    _copias[k] = c;
                }
                if (c != x)
                {
                    ms[i] = c;
                    otra = true;
                }
            }
            if (otra)
            {
                r.sharedMaterials = ms;
                cambio = true;
            }
            if (!mia)
                continue;
            n++;
            r.GetPropertyBlock(_b);
            if (_b.HasFloat(PMetal) && m != Metal.Nada)
            {
                _b.SetFloat(PMetal, 0f);
                r.SetPropertyBlock(_b);
            }
        }
        if (cambio) try { _vista?.Invoke(null, null); } catch { }
        return n;
    }

    /// <summary>El juego rehace a veces el material (la sangre) y el mod de camuflajes lo vuelve a pintar: se mira cada segundo si sigue siendo el nuestro.</summary>
    private static bool Sigue(Viva v)
    {
        foreach (var r in v.G.GetComponentsInChildren<Renderer>(false))
        {
            if (r.name == "SkinBrillo")
            {
                if (Config.Tapa.Value)
                    return false;
                continue;
            }
            var x = r.sharedMaterial;
            if (x != null && x.HasProperty(PMetal) && !EsMia(x.GetTexture(PMapa)))
                return false;
        }
        return true;
    }
}
