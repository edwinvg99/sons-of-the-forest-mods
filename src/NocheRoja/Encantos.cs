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

public class DatosEncantos { public int Almas; public string Reliquias, Armas, Abiertos, Refuerzos, Flechas; }
public class GuardadoEncantos : ICustomSaveable<DatosEncantos>
{
    public string Name =>
        "NocheRojaArmas";
    public bool IncludeInPlayerSave =>
    true;
    public DatosEncantos Save() =>
    new() { Almas = Encantos.Almas, Reliquias = string.Join(";", Encantos.Reliquias), Armas = string.Join(";", Encantos.Mias.Select(x => $"{x.Key}:{(byte)x.Value.E}:{x.Value.N}")), Abiertos = string.Join(";", Encantos.Abiertos), Refuerzos = string.Join(";", Encantos.Refuerzos.Select(x => $"{x.Key}:{x.Value}")), Flechas = (byte)Encantos.Flecha + ";" + string.Join(";", Encantos.Flechas) };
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
    internal static int[] Todas
    {
        get
        {
            if (_todas != null)
                return _todas;
            var l = _fijas.ToList();
            try
            {
                var t = Sons.Items.Core.ItemDatabaseManager.Items;
                for (int i = 0; i < t.Count; i++)
                {
                    var d = t[i];
                    if (d != null
                    && d.Id > 20000
                    && d.MeleeWeaponData != null
                    && (d._type & Sons.Items.Core.Types.Weapon) != 0
                    && !l.Contains(d.Id))
                        l.Add(d.Id);
                }
            }
            catch (Exception ex)
            {
                RLog.Warning("[Noche] armas: " + ex.Message);
            }
            return _todas = l.ToArray();
        }
    }

    private static int[] _todas;
    private static readonly int[] _fijas = { 431, 356, 379, 380, 359, 367, 477, 474, 485, 525, 340, 663, 394, 396, 503, 355, 386, 358, 361, 353, 365, 360, 443, 459, 405, 393, 392 };
    internal const int Lanza = 474;

    internal static void Olvidar()
    {
        Almas = 0;
        Array.Clear(Reliquias);
        Mias.Clear();
        Refuerzos.Clear();
        Abiertos.Clear();
        _ult.Clear();
        Array.Clear(Flechas);
        Flecha = 0;
        _ajenas.Clear();
        _todas = null;
        _mano = 0;
        Mochila.Olvidar();
        Fulgor.QuitarTodo();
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
        {
            var f = (d.Flechas ?? "").Split(';');
            for (int i = 1; i < f.Length && i <= Flechas.Length; i++)
                if (int.TryParse(f[i], out int n))
                    Flechas[i - 1] = Math.Clamp(n, 0, Motor.TopeFlechas);
            if (byte.TryParse(f[0], out byte s) && s < Flechas.Length && Flechas[s] > 0)
                Flecha = (Encanto)s;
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
        Rotulo.Otra();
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

    /// <summary>Lo que dice el letrero al empuñarla.</summary>
    internal static string Letrero(int id)
    {
        if (!Juego.Activo || !Config.Textos.Value || Comun.Interruptor.Apagados)
            return null;
        string s = null;
        if (Mias.TryGetValue(id, out var m))
            s = $"<color=#{Rotulo.Hex(Color.Lerp(Textos.Color_((byte)m.E), Color.white, .15f))}>{Textos.De(m.E)} {Textos.Romano(m.N)}</color>";
        if (DeFlecha(id) && Flecha != 0)
            s = (s == null ? "" : s + "<color=#aeb8d0>  ·  </color>") + $"<color=#{Rotulo.Hex(Color.Lerp(Textos.Color_((byte)Flecha), Color.white, .15f))}>" + T("Flechas: ", "Arrows: ") + $"{Textos.De(Flecha)} ×{Flechas[(byte)Flecha]}</color>";
        int r = Reforzada(id);
        if (r > 0)
            s = (s == null ? "" : s + "<color=#aeb8d0>  ·  </color>") + "<color=#9eb8ff>" + (Comun.Idioma.Chino ? $"强化 {r}" : Comun.Idioma.T($"Refuerzo {r}", $"Reinforced {r}")) + "</color>";
        return s;
    }

    internal static int Reforzada(int id) => Refuerzos.TryGetValue(id, out byte n) ? n : 0;

    internal static bool Reforzar(int id)
    {
        int n = Reforzada(id) + 1;
        if (n > Motor.Refuerzos || !Todas.Contains(id) || !Paga(Motor.CuestaRefuerzo(n)))
            return false;
        Refuerzos[id] = (byte)n;
        Rotulo.Otra();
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

    // ---------- flechas hechizadas ----------
    /// <summary>Cuántas quedan de cada poder y cuál está elegido. La flecha es la de siempre: se recoge y se vuelve a usar; lo que se gasta es el poder.</summary>
    internal static readonly int[] Flechas = new int[8];
    internal static Encanto Flecha;
    internal static bool DeFlecha(int id) =>
    id is 360 or 443 or 365;

    internal static bool Hechizar(Encanto e, int lotes)
    {
        int n = Motor.Lote * lotes;
        if (Flechas[(byte)e] + n > Motor.TopeFlechas || !Paga(Motor.CuestaFlechas(e) * lotes))
            return false;
        Flechas[(byte)e] += n;
        if (Flecha == 0)
            Flecha = e;
        Volver();
        return true;
    }

    /// <summary>La siguiente que tenga; después de la última, ninguna.</summary>
    internal static void Cicla()
    {
        int k = (byte)Flecha;
        for (int i = 0; i < 8; i++)
        {
            k = (k + 1) % 8;
            if (k == 0 || Flechas[k] > 0)
                break;
        }
        Elegir((Encanto)k);
    }

    internal static void Elegir(Encanto e)
    {
        if (Flecha == e)
            return;
        Flecha = e;
        Volver();
        Rotulo.Otra();
        Fulgor.Suena(e == 0 ? "fx_tira5" : "fx_tira" + (byte)e, .25f);
    }

    // ---------- golpear ----------
    /// <summary>El arma de la mano, preguntada en el momento.</summary>
    internal static int EnMano()
    {
        try
        {
            var r = LocalPlayer.Inventory.RightHandItem;
            return r != null ? r._itemID : 0;
        }
        catch
        {
            return 0;
        }
    }

    private static int _mano, _tiro;
    private static readonly Dictionary<int, float> _ult = new();
    private static bool _dicho;
    internal static int Golpes;

    /// <summary>En cada cuadro: una pulsación dura uno solo.</summary>
    internal static void Tecla()
    {
        if (Input.GetKeyDown(Config.TeclaFlecha.Value)
        && DeFlecha(_mano)
        && Cursor.lockState == CursorLockMode.Locked)
            Cicla();
    }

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
            _faltas = 0;
        }
        if (h is 355 or 386 or 358 or 361 or 353 or 365 or 360 or 443 or 459)
            _tiro = h;
        if (_dicta > 0 && t > _dicta)
        {
            _dicta = 0;
            Vestir();
            Avisa();
        }
        Preparar(t);
        Ajenas(t);
    }

    private static float _dicta;
    /// <summary>De qué arma salió cada clase de proyectil: si cambias de arma con la flecha en el aire, el poder sigue siendo el del arco.</summary>
    private static readonly Dictionary<ImpactProjectileType, (int Arma, float Cuando, Encanto F)> _vuelo = new();

    private static ImpactProjectileType Clase_(IImpactData d) =>
        d.ProjectileType == ImpactProjectileType.Arrow
        ? ImpactProjectileType.Arrow
        : ImpactProjectileType.Bullet;

    private static int DeCual(IImpactData d) =>
        _vuelo.TryGetValue(Clase_(d), out var v) && Time.time - v.Cuando < 12f ? v.Arma : _tiro;

    private static Vector3 Donde(DamageNode n, VailActor a)
    {
        var p = n.transform.position;
        var o = LocalPlayer.MainCamTr;
        var c = a.Position() + Vector3.up * 1.2f;
        if ((p - c).sqrMagnitude > 1.5f)
            p = c;
        return o == null ? p : p + (o.position - p).normalized * .25f;
    }

    public static void AlDisparar(Sons.Weapon.RangedWeapon __instance)
    {
        try
        {
            if (!Juego.Activo
                || LocalPlayer.Transform == null
                || !__instance.transform.IsChildOf(LocalPlayer.Transform.root))
                return;
            int id = __instance._weaponItemId;
            if (id <= 0)
                id = _mano;
            bool fl = DeFlecha(id);
            Encanto f = 0;
            if (fl && Flecha != 0 && Flechas[(byte)Flecha] > 0)
            {
                f = Flecha;
                if (--Flechas[(byte)f] == 0)
                {
                    Flecha = 0;
                    Volver();
                    Rotulo.Otra();
                }
            }
            if (id != Lanza)
            {
                _tiro = id;
                var q = fl ? ImpactProjectileType.Arrow : ImpactProjectileType.Bullet;
                _vuelo[q] = (id, Time.time, f);
            }
            bool enc = Mias.TryGetValue(id, out var m);
            if (f != 0)
                m = (f, 2);
            if (enc || f != 0)
            {
                var b = __instance.LastFiredProjectile;
                if (b != null)
                    Fulgor.Dispara(b.transform, (byte)m.E, m.N, fl || id == Lanza);
                Fulgor.Suena("fx_tira" + (byte)m.E, fl ? .75f : .32f, null, UnityEngine.Random.Range(.94f, 1.06f));
            }
        }
        catch (Exception ex)
        {
            if (!_dicho)
            {
                _dicho = true;
                RLog.Warning("[Noche] tiro: " + ex);
            }
        }
    }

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
#if PRUEBA
            {
                var q = impactData?.Sender?.GetRootTransform();
                RLog.Msg($"[Noche] golpe {impactData?.ImpactType} {impactData?.ProjectileType} de {(q == null ? "nadie" : q.name)} mío {q != null && LocalPlayer.Transform != null && q.IsChildOf(LocalPlayer.Transform.root)} mano {_mano} tiro {_tiro} daño {impactData?.RemainingRawDamage}");
            }
#endif
            if (!Juego.Activo
                || Mias.Count == 0 && Refuerzos.Count == 0 && _vuelo.Count == 0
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
            : DeCual(impactData);
            bool enc = Mias.TryGetValue(arma, out var m);
            if (tipo == ImpactType.Projectile
            && Clase_(impactData) == ImpactProjectileType.Arrow
            && _vuelo.TryGetValue(ImpactProjectileType.Arrow, out var vu)
            && vu.F != 0
            && Time.time - vu.Cuando < 12f)
            {
                m = (vu.F, 2);
                enc = true;
            }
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
            if (tipo == ImpactType.Melee)
                Fulgor.Estalla(Donde(__instance, a), (byte)m.E, m.N, .5f);
            if (m.E == Encanto.Explosion)
                return;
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

    /// <summary>La flecha explosiva hiere a los enemigos de alrededor; ni a los jugadores, ni a Kelvin y Virginia, ni a lo construido.</summary>
    internal static void Explota(Vector3 p, ulong de)
    {
        var h = Motor.Hace(Encanto.Explosion, 2);
        var l = VailActorManager.GetActiveActors();
        var cerca = new List<(VailActor, float)>();
        for (int i = 0; l != null && i < l.Count; i++)
        {
            var a = l[i];
            if (a == null || a._isDead || !Tropas.EsEnemigo((int)a.TypeId))
                continue;
            float d = (a.Position() + Vector3.up - p).magnitude;
            if (d < h.Vida + .6f)
                cerca.Add((a, d));
        }
        foreach (var (a, d) in cerca)
        {
            a.DamageActor(h.Dano * Mathf.Lerp(1f, .4f, Mathf.Clamp01(d / h.Vida)), false);
            if (!Tropas.EsJefe(a) && !a._isDead)
                a.AddStatusEffect(StatusEffectType.KnockBack, .6f);
        }
        Juego.Contar(w =>
        {
            w.Write((byte)7);
            w.Write(de);
            w.Write(p.x);
            w.Write(p.y);
            w.Write(p.z);
            w.Write((byte)Encanto.Explosion);
        });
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
            case Encanto.Hielo:
                a.AddStatusEffect(StatusEffectType.Cold, h.Dura);
                a.DamageActor(h.Dano, false);
                Tropas.Congela(a, h.Dura, h.Vida);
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
    private static GameObject _arma;

    /// <summary>Por aquí pasa toda arma que aparece en la mano.</summary>
    public static void AlEmpunar(Sons.Player.InventoryProps __instance, GameObject newObjectInstance, Sons.Inventory.ItemInstance itemInstance)
    {
        try
        {
            if (!Juego.Activo
            || newObjectInstance == null
            || itemInstance == null
            || LocalPlayer.Transform == null
            || !Todas.Contains(itemInstance._itemID))
                return;
            if (!__instance.transform.IsChildOf(LocalPlayer.Transform.root))
            {
                var en = __instance.GetComponentInParent<BoltEntity>();
                if (en == null || !en.isAttached)
                    return;
                ulong de = en.networkId.Packed;
                _ajenas[de] = _ajenas.TryGetValue(de, out var x)
                ? x with { G = newObjectInstance, Id = itemInstance._itemID, Mira = Time.unscaledTime + .5f }
                : new Ajeno { G = newObjectInstance, Id = itemInstance._itemID };
                return;
            }
            _arma = newObjectInstance;
            _armaId = itemInstance._itemID;
            _dicta = Time.unscaledTime + .3f;
        }
        catch { }
    }

    private static int _armaId;
    internal static void Apagar() =>
        Fulgor.QuitarTodo();
    internal static void Volver() =>
    _dicta = Time.unscaledTime + .3f;
#if PRUEBA
    internal static void Manos()
    {
        var l = new List<string>();
        foreach (var r in LocalPlayer.Transform.root.GetComponentsInChildren<Renderer>(true))
            if (r.name == "NocheVetas")
            {
                var pa = r.transform.parent;
                l.Add($"{pa.name}#{pa.gameObject.GetInstanceID()} {r.sharedMaterial?.name} visible {r.gameObject.activeInHierarchy && r.enabled}");
            }
        RLog.Msg($"[NocheRoja] MANOS mano {_mano} armaId {_armaId} arma {(_arma == null
        ? "nula"
        : _arma.name + "#" + _arma.GetInstanceID() + " activa " + _arma.activeInHierarchy)} puestas {Fulgor.Puestas.Count} vetas {string.Join(" | ", l)}");
    }
#endif
    private static void Quitar() => Fulgor.Quitar(_arma);

    // lo que llevan los demás: cada quien avisa qué empuñó y con qué poder
    private record struct Ajeno
    {
        public GameObject G;
        public int Id, IdE;
        public byte E, N, F;
        public float Mira;
    }

    private static readonly Dictionary<ulong, Ajeno> _ajenas = new();
    private static (int, byte, byte, byte) _dicho_;

    internal static void Ajena(ulong de, int id, byte e, byte n, byte f)
    {
        if (de == 0 || de == Jugadores.MiId())
            return;
        _ajenas.TryGetValue(de, out var x);
        _ajenas[de] = x with { IdE = id, E = e, N = n, F = f, Mira = Time.unscaledTime + .5f };
    }

    private static float _proxFl;

    private static void Ajenas(float t)
    {
        bool mira = t > _proxFl;
        if (mira)
        {
            _proxFl = t + .4f;
            Cuidar();
            if (DeFlecha(_mano) && _armaId == _mano && _dicta == 0)
                Fulgor.Flecha(_arma, _mano, Flecha != 0 ? (byte)Flecha : Mias.TryGetValue(_mano, out var mm) ? (byte)mm.E : (byte)0, true);
        }
        foreach (var k in _ajenas.Keys.ToList())
        {
            var x = _ajenas[k];
            if (x.Mira == 0 && DeFlecha(x.Id) && x.IdE == x.Id && mira)
                Fulgor.Flecha(x.G, x.Id, x.F != 0 ? x.F : x.E, false);
            if (x.Mira == 0 || t < x.Mira)
                continue;
            _ajenas[k] = x with { Mira = 0 };
            if (x.G == null)
                continue;
            Fulgor.Quitar(x.G);
            if (x.IdE == x.Id && (x.E | x.F) != 0)
                try
                {
                    Fulgor.Poner(x.G, x.Id, x.E, x.N, false);
                }
                catch (Exception ex)
                {
                    RLog.Warning("[Noche] ajena: " + ex.Message);
                }
        }
    }

    private static void Avisa()
    {
        if (!BoltNetwork.isRunning)
            return;
        Mias.TryGetValue(_mano, out var m);
        byte f = DeFlecha(_mano) ? (byte)Flecha : (byte)0;
        var d = (_mano, (byte)m.E, m.N, f);
        if (d == _dicho_ || d.Item2 == 0 && f == 0 && _dicho_.Item2 == 0 && _dicho_.Item4 == 0)
            return;
        _dicho_ = d;
        int h = _mano;
        Juego.Manda_(Pide.Viste, w =>
        {
            w.Write(Jugadores.MiId());
            w.Write(h);
            w.Write((byte)m.E);
            w.Write(m.N);
            w.Write(f);
        });
    }

    // Si el arma volvió a la mano con la mochila abierta, o el juego rehizo sus piezas, el poder se queda sin dibujar: se mira cada rato y se vuelve a poner.
    // al entrar al mundo se preparan los poderes que ya se tienen, uno cada rato
    private static float _prepara;

    private static void Preparar(float t)
    {
        if (t < _prepara)
            return;
        _prepara = t + .25f;
        for (byte e = 1; e < 8; e++)
            if ((Flechas[e] > 0 || Mias.Values.Any(m => (byte)m.E == e)) && Fulgor.Prepara(e))
                return;
        _prepara = t + 3f;
    }

    private static int _faltas;

    private static void Cuidar()
    {
        if (_dicta != 0
        || _arma == null
        || _armaId != _mano
        || !_arma.activeInHierarchy
        || Comun.Interruptor.Apagados
        || !Mias.TryGetValue(_mano, out var m)
        || m.E == 0)
            return;
        if (Fulgor.Tiene(_arma, (byte)m.E, m.N))
        {
            _faltas = 0;
            return;
        }
        if (_faltas++ < 8)
            Vestir();
#if PRUEBA
        Comun.Ordenes.Dice($"REPUESTO {_mano} {_faltas}");
#endif
    }

    private static int _sono;
    private static float _sonoEn;

    /// <summary>El rugido del arma al sacarla y al lanzar el golpe.</summary>
    public static void AlAtacar(Sons.Weapon.MeleeWeaponController __instance)
    {
        try
        {
            if (Juego.Activo && __instance.IsLocalPlayer() && Mias.TryGetValue(_mano, out var m) && m.E != 0)
                Fulgor.Suena("fx_pega" + (byte)m.E, .42f, null, UnityEngine.Random.Range(.94f, 1.05f));
        }
        catch { }
    }

    private static void Vestir()
    {
        Quitar();
        if (_arma == null || _armaId != _mano || !_arma.activeInHierarchy)
            return;
        Mias.TryGetValue(_mano, out var m);
        if (m.E == 0)
            return;
        if (_sono != _mano * 10 + (byte)m.E || Time.unscaledTime - _sonoEn > 20f)
        {
            _sono = _mano * 10 + (byte)m.E;
            _sonoEn = Time.unscaledTime;
            Fulgor.Suena("fx_saca" + (byte)m.E, .55f);
        }
        try
        {
            Fulgor.Poner(_arma, _mano, (byte)m.E, m.N, true);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Noche] brillo: " + ex);
        }
    }
}
