// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las almas, las reliquias y las armas encantadas de cada jugador, y lo que hacen al golpear.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using RedLoader;
using Sons.Ai.Vail;
using Sons.Gameplay;
using Sons.Weapon;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace NocheRoja;

public class DatosEncantos { public int Almas; public string Reliquias, Armas, Abiertos, Refuerzos; }
public class GuardadoEncantos : ICustomSaveable<DatosEncantos>
{
    public string Name =>
        "NocheRojaArmas";
    public bool IncludeInPlayerSave =>
    true;
    public DatosEncantos Save() =>
    new() { Almas = Encantos.Almas, Reliquias = string.Join(";", Encantos.Reliquias), Armas = string.Join(";", Encantos.Mias.Select(x => $"{x.Key}:{(byte)x.Value.E}:{x.Value.N}")), Abiertos = string.Join(";", Encantos.Abiertos), Refuerzos = string.Join(";", Encantos.Refuerzos.Select(x => $"{x.Key}:{x.Value}")) };
    public void Load(DatosEncantos d) =>
    Encantos.Recibir(d);
}
internal static class Encantos
{
    internal static readonly GuardadoEncantos Guardado = new();
    internal static int Almas;
    internal static readonly int[] Reliquias = new int[6];
    internal static readonly Dictionary<int, (Encanto E, byte N)> Mias = new();
    internal static readonly List<string> Abiertos = new(); /// <summary>Lo reforzada que está cada arma, aparte de su encanto.</summary>
    internal static readonly Dictionary<int, byte> Refuerzos = new();
    /// <summary>Todo lo que se puede encantar, de corte o de tiro.</summary>
    internal static readonly int[] Todas = { 431, 356, 379, 380, 359, 367, 477, 474, 485, 525, 340, 663, 394, 396, 503, 355, 386, 358, 361, 353, 365, 360, 443, 459 };
    internal const int Lanza = 474;

    internal static void Olvidar()
    {
        Almas = 0;
        Array.Clear(Reliquias);
        Mias.Clear();
        Refuerzos.Clear();
        Abiertos.Clear();
        _ult.Clear();
        _mano = 0;
        Quitar();
    }

    internal static void Recibir(DatosEncantos d)
    {
        Olvidar();
        if (d == null)
            return;
        Almas = Math.Max(0, d.Almas);
        var r = (d.Reliquias ?? "").Split(';');
        for (int i = 0; i < r.Length && i < 6; i++)
            int.TryParse(r[i], out Reliquias[i]);
        foreach (var x in (d.Armas ?? "").Split(';'))
        {
            var p = x.Split(':');
            if (p.Length == 3
            && int.TryParse(p[0], out int id)
            && byte.TryParse(p[1], out byte e)
            && byte.TryParse(p[2], out byte n)
            && e is > 0 and <= 5
            && n is > 0 and <= 3)
                Mias[id] = ((Encanto)e, n);
        }
        foreach (var x in (d.Refuerzos ?? "").Split(';'))
        {
            var p = x.Split(':');
            if (p.Length == 2
            && int.TryParse(p[0], out int id)
            && byte.TryParse(p[1], out byte n)
            && n is > 0 and <= Motor.Refuerzos)
                Refuerzos[id] = n;
        }
        Abiertos.AddRange((d.Abiertos ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).TakeLast(40));
    }

    internal static void Gana(int n)
    {
        if (!Juego.Activo) return;
        Almas += n;
        Vista.Suma(n);
    }

    /// <summary>¿Lo lleva guardado o puesto en alguna de sus armas?</summary>
    private static bool Lleva(int id)
    {
        var v = LocalPlayer.Inventory;
        try
        {
            if (v.AmountOf(id) > 0)
                return true;
        }
        catch { }
        foreach (int a in new[] { 355, 386, 358, 361, 365, 360 })
            try
            {
                var l = v.GetItemInstancesOfType(a);
                if (l != null)
                    for (int i = 0; i < l.Count; i++)
                        if (Puesto(l[i], id))
                            return true;
                if (v.RightHandItem?._itemID == a && Puesto(v.RightHandItem, id))
                    return true;
            }
            catch { }
        return false;
    }

    private static bool Puesto(Sons.Inventory.ItemInstance x, int id)
    {
        var m = x?._modules;
        if (m != null)
            for (int i = 0; i < m.Count; i++)
            {
                var w = m[i]?.TryCast<Sons.Inventory.RangedWeaponItemInstanceModule>()?._weaponMods;
                if (w != null)
                    for (int k = 0; k < w.Count; k++)
                        if (w[k] != null && w[k].ModItemId == id)
                            return true;
            }
        return false;
    }

    // ---------- el cofre ----------
    private static string Clave(Cofre c) =>
        $"{c.Num}/{c.Vence:F2}";
    internal static bool Abierto(Cofre c) =>
    Abiertos.Contains(Clave(c));

    internal static void Abrir(Cofre c)
    {
        if (Abierto(c))
            return;
        Abiertos.Add(Clave(c));
        if (Abiertos.Count > 40)
            Abiertos.RemoveAt(0);
        var l = Motor.Botin(c.Clase, c.Nivel, Lleva, Juego.Existe, Juego.Az);
        foreach (var x in l)
            Juego.Dar(x.Id, x.N);
        int al = Motor.AlmasCofre(c.Clase, c.Nivel);
        Almas += al;
        if (c.Jefe != 0)
            Reliquias[(byte)c.Jefe]++;
        Vista.Premio(l, al, c.Jefe);
        Juego.Sonar(Sonidos.Cofre, LocalPlayer.Transform.position, 1f);
        Juego.Sonar(Sonidos.Logro, LocalPlayer.Transform.position, .9f);
    }

    // ---------- encantar ----------
    internal static (int Almas, int Reliquias, int Nivel) Precio(int id, Encanto e)
    {
        int n = Mias.TryGetValue(id, out var m) && m.E == e ? m.N + 1 : 1;
        var c = Motor.Cuesta(Math.Min(n, 3));
        return (c.Almas, c.Reliquias, n);
    }

    internal static bool Puede(int id, Encanto e)
    {
        var p = Precio(id, e);
        return p.Nivel <= 3 && Almas >= p.Almas && Reliquias[(byte)e] >= p.Reliquias;
    }

    internal static bool Encantar(int id, Encanto e)
    {
        if (!Puede(id, e))
            return false;
        var p = Precio(id, e);
        Almas -= p.Almas;
        Reliquias[(byte)e] -= p.Reliquias;
        Mias[id] = (e, (byte)p.Nivel);
        Vestir();
        Juego.Sonar(Sonidos.Encanta, LocalPlayer.Transform.position, .8f);
        return true;
    }

    // ---------- gastar almas ----------
    private static bool Paga(int n)
    {
        if (Almas < n)
            return false;
        Almas -= n;
        Juego.Sonar(Sonidos.Encanta, LocalPlayer.Transform.position, .55f);
        return true;
    }

    internal static bool Canjear(Jefe j)
    {
        if (!Paga(Motor.PrecioReliquia))
            return false;
        Reliquias[(byte)j]++;
        return true;
    }

    /// <summary>Lo que lleva y lo que le cabe; la munición y las demás cosas solo se venden si caben todas.</summary>
    internal static (int Tiene, int Cabe) Cuantos(int id)
    {
        try
        {
            var v = LocalPlayer.Inventory;
            return (v.AmountOf(id), v.GetMaxAmountOf(id));
        }
        catch
        {
            return (0, 0);
        }
    }

    internal static bool Comprar(int k)
    {
        var a = Motor.Tienda[k];
        var (t, c) = Cuantos(a.Id);
        if (t + a.N > c || !Paga(a.Precio))
            return false;
        Juego.Dar(a.Id, a.N);
        return true;
    }

    internal static int Reforzada(int id) => Refuerzos.TryGetValue(id, out byte n) ? n : 0;

    internal static bool Reforzar(int id)
    {
        int n = Reforzada(id) + 1;
        if (n > Motor.Refuerzos || !Todas.Contains(id) || !Paga(Motor.CuestaRefuerzo(n)))
            return false;
        Refuerzos[id] = (byte)n;
        return true;
    }

    /// <summary>El mismo golpe pasa por varias partes del cuerpo: se sube una sola vez.</summary>
    private static readonly int[] _subidos = new int[24];
    private static int _iSub;
    internal static float Subio;

    private static void Sube(IImpactData g, int n)
    {
        int k = g.GetUniqueId();
        if (Array.IndexOf(_subidos, k) >= 0)
            return;
        _subidos[_iSub++ % _subidos.Length] = k;
        float d = g.RemainingRawDamage;
        if (d <= 0)
            return;
        g.SetRemainingRawDamage(d * Motor.Refuerzo(n));
        Subio += d * (Motor.Refuerzo(n) - 1);
    }

    // ---------- golpear ----------
    private static int _mano, _tiro;
    private static readonly Dictionary<int, float> _ult = new();
    private static bool _dicho;
    internal static int Golpes;

    internal static void Turno(float t)
    {
        int h = 0;
        try
        {
            var r = LocalPlayer.Inventory.RightHandItem;
            if (r != null)
                h = r._itemID;
        }
        catch { }
        if (h != _mano)
        {
            _mano = h;
            _dicta = t + .4f;
        }
        if (h is 355 or 386 or 358 or 361 or 353 or 365 or 360 or 443 or 459)
            _tiro = h;
        if (_dicta > 0 && t > _dicta)
        {
            _dicta = 0;
            Vestir();
        }
    }

    private static float _dicta;

    /// <summary>Todo golpe que se calcula en este PC pasa por aquí.</summary>
    /// <summary>De una vez: la cura normal del juego sube poco a poco y se pierde con el siguiente golpe.</summary>
    internal static void Cura(float n)
    {
        var v = LocalPlayer.Vitals;
        float h = v.GetHealth();
        if (h <= 0)
            return;
        h = Mathf.Min(v.GetMaxHealth(), h + n);
        float meta = Mathf.Max(h, v._targetHealth);
        v.SetHealth(h);
        v.SetTargetHealth(meta);
    }

    public static void AlHerir(DamageNode __instance, IImpactData impactData)
    {
        try
        {
            if (!Juego.Activo
                || Mias.Count == 0 && Refuerzos.Count == 0
                || impactData == null
                || LocalPlayer.Transform == null
                || impactData.IsPlayerTrap)
                return;
            var tipo = impactData.ImpactType;
            if (tipo != ImpactType.Projectile && tipo != ImpactType.Melee)
                return;
            var de = impactData.Sender?.GetRootTransform();
            if (de == null || !de.IsChildOf(LocalPlayer.Transform.root))
                return;
            int arma = tipo == ImpactType.Melee ? _mano
            : impactData.ProjectileType == ImpactProjectileType.Spear ? Lanza
            : _tiro;
            bool enc = Mias.TryGetValue(arma, out var m);
            int re = Reforzada(arma);
            if (!enc && re == 0)
                return;
            var a = __instance.GetComponentInParent<VailActor>();
            if (a == null || a._isDead || (int)a.TypeId is 9 or 10)
                return;
            if (re > 0)
                Sube(impactData, re);
            if (!enc || !Tropas.EsEnemigo((int)a.TypeId))
                return;
            int k = a.GetInstanceID();
            float t = Time.time;
            if (_ult.TryGetValue(k, out float u) && t - u < .35f)
                return;
            if (_ult.Count > 60)
                _ult.Clear();
            _ult[k] = t;
            Golpes++;
            if (m.E == Encanto.Sangre)
            {
                Cura(Motor.Hace(m.E, m.N).Vida);
                return;
            }
            if (Juego.Mando)
                Aplica(a, m.E, m.N);
            else
                Juego.PedirGolpe(Tropas.IdRed(a), m.E, m.N);
        }
        catch (Exception ex)
        {
            if (!_dicho)
            {
                _dicho = true;
                RLog.Warning("[Noche] golpe: " + ex);
            }
        }
    }

    /// <summary>Solo en quien aloja, que es quien lleva la vida de los enemigos.</summary>
    internal static void Aplica(VailActor a, Encanto e, int n)
    {
        if (a == null || a._isDead || !Tropas.EsEnemigo((int)a.TypeId)) return;
        var h = Motor.Hace(e, n);
        switch (e)
        {
            case Encanto.Veneno:
                a.AddStatusEffect(StatusEffectType.Poisoned, h.Dura);
                Tropas.Enferma(a, e, h.Dano, h.Dura);
                break;
            case Encanto.Fuego:
                a.AddStatusEffect(StatusEffectType.Burning, h.Dura);
                Tropas.Enferma(a, e, h.Dano, h.Dura);
                break;
            case Encanto.Segador:
                {
                    float v = a.GetHealth(), x = a.GetMaxHealth();
                    if (!Tropas.EsJefe(a) && v > 0 && v <= x * h.Vida)
                    {
                        a.DamageActor(99999f, false);
                        var p = a.Position() + Vector3.up;
                        Juego.Contar(w =>
                        {
                            w.Write((byte)5);
                            w.Write(p.x);
                            w.Write(p.y);
                            w.Write(p.z);
                        });
                    }
                    break;
                }
            case Encanto.Rayo:
                {
                    var l = new List<Vector3> { a.Position() + Vector3.up * 1.2f };
                    var ya = new HashSet<int> { a.GetInstanceID() };
                    a.AddStatusEffect(StatusEffectType.Electrocute, h.Dura);
                    a.DamageActor(h.Dano, false);
                    float d = h.Dano;
                    var q = l[0];
                    var todos = VailActorManager.GetActiveActors();
                    for (int s = 0; s < h.Saltos; s++)
                    {
                        VailActor m = null;
                        float c = 64f;
                        for (int i = 0; i < todos.Count; i++)
                        {
                            var o = todos[i];
                            if (o == null || o._isDead || ya.Contains(o.GetInstanceID()) || !Tropas.EsEnemigo((int)o.TypeId))
                                continue;
                            float x = (o.Position() + Vector3.up * 1.2f - q).sqrMagnitude;
                            if (x < c)
                            {
                                c = x;
                                m = o;
                            }
                        }
                        if (m == null)
                            break;
                        ya.Add(m.GetInstanceID());
                        q = m.Position() + Vector3.up * 1.2f;
                        l.Add(q);
                        d *= .7f;
                        m.AddStatusEffect(StatusEffectType.Electrocute, h.Dura);
                        m.DamageActor(d, false);
                    }
                    if (l.Count == 1)
                        l.Add(l[0] + Vector3.up * .9f);
                    Juego.Contar(w =>
                    {
                        w.Write((byte)4);
                        w.Write((byte)l.Count);
                        foreach (var p in l)
                        {
                            w.Write(p.x);
                            w.Write(p.y);
                            w.Write(p.z);
                        }
                    });
                    break;
                }
        }
    }

    // ---------- cómo se ve el arma ----------
    private static GameObject _luz, _arma;
    private static readonly List<Transform> _ch = new();
    private static Bounds _caja;

    /// <summary>Por aquí pasa toda arma que aparece en la mano.</summary>
    public static void AlEmpunar(Sons.Player.InventoryProps __instance, GameObject newObjectInstance, Sons.Inventory.ItemInstance itemInstance)
    {
        try
        {
            if (!Juego.Activo
            || newObjectInstance == null
            || itemInstance == null
            || LocalPlayer.Transform == null
            || !__instance.transform.IsChildOf(LocalPlayer.Transform.root)
            || !Todas.Contains(itemInstance._itemID))
                return;
            _arma = newObjectInstance;
            _armaId = itemInstance._itemID;
            _dicta = Time.unscaledTime + .3f;
        }
        catch { }
    }

    private static int _armaId;
    internal static void Apagar() => Quitar();
    internal static void Volver() => _dicta = Time.unscaledTime + .3f;

    private static void Quitar()
    {
        if (_luz != null) UnityEngine.Object.Destroy(_luz);
        _luz = null;
        _ch.Clear();
    }

    private static void Vestir()
    {
        Quitar();
        if (_arma == null || _armaId != _mano || !_arma.activeInHierarchy || !Mias.TryGetValue(_mano, out var m))
            return;
        Renderer mejor = null;
        float v = 0;
        foreach (var r in _arma.GetComponentsInChildren<Renderer>(false))
        {
            if (!r.enabled || r.TryCast<MeshRenderer>() == null && r.TryCast<SkinnedMeshRenderer>() == null)
                continue;
            var s = r.localBounds.size;
            float x = s.magnitude * r.transform.lossyScale.x;
            if (x > v && x < 3f)
            {
                v = x;
                mejor = r;
            }
        }
        if (mejor == null)
            return;
        _caja = mejor.localBounds;
        _luz = new GameObject("NocheEncanto");
        _luz.transform.SetParent(mejor.transform, false);
        float e = 1f / Mathf.Max(.001f, mejor.transform.lossyScale.x);
        for (int i = 0; i < 2 + m.N; i++)
        {
            var g = Modelos.Pieza(_luz.transform, "c", Modelos.Cuadro, Zonas.Suma(Textos.Color_((byte)m.E), 6f, 2), Vector3.zero, Quaternion.identity, Vector3.one * e * .06f);
            g.layer = mejor.gameObject.layer;
            g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _ch.Add(g.transform);
        }
    }

    /// <summary>Unas chispas que recorren el arma.</summary>
    internal static void Cuadro_()
    {
        if (_luz == null)
            return;
        var c = LocalPlayer.MainCamTr;
        if (c == null)
            return;
        float t = Time.time;
        var s = _caja.size;
        int l = s.x > s.y && s.x > s.z ? 0 : s.y > s.z ? 1 : 2;
        for (int i = 0; i < _ch.Count; i++)
        {
            if (_ch[i] == null)
                return;
            float f = Mathf.Repeat(t * .35f + i / (float)_ch.Count, 1f), a = t * 5f + i * 2.1f;
            var p = _caja.center;
            p[l] += (f - .5f) * s[l];
            p[(l + 1) % 3] += Mathf.Cos(a) * s[(l + 1) % 3] * .55f;
            p[(l + 2) % 3] += Mathf.Sin(a) * s[(l + 2) % 3] * .55f;
            _ch[i].localPosition = p;
            _ch[i].rotation = c.rotation;
        }
    }
}
