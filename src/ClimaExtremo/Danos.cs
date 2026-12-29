// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que el viento le hace a la base y a lo que anda suelto. Lo decide quien aloja, con el mismo daño que usa el juego: las piezas se tuercen, se reparan y al final caen.
using System;
using System.Collections.Generic;
using System.Linq;
using Construction;
using RedLoader;
using Sons.Ai.Vail;
using Sons.Crafting.Structures;
using Sons.Weapon;
using TheForest.Utils;
using UnityEngine;
namespace ClimaExtremo;

internal static class Danos
{
    internal static int Golpes, Caidas, Torcidas, Muebles;
    private static double _va;
    private static ushort _evento;
    private static int _quedan;
    private static bool _dicho;
    private static readonly List<Structure> _flojas = new();
    private static StructureDestructionManager _man;
    private static string _roto;
    private static int _capas;

    internal static void Olvidar()
    {
        _va = 0;
        _evento = 0;
        _flojas.Clear();
        _man = null;
        _libres.Clear();
        _choca.Clear();
        _sueltos.Clear();
        _bichos.Clear();
        _dicho = false;
    }

    private static float Parte =>
        Config.Dano.Value switch { Destrozo.Light => .16f, Destrozo.Severe => .36f, _ => .22f };

    internal static void Turno(double dh)
    {
        var e = Clima.Ahora;
        if (e == null || dh <= 0)
            return;
        if (e.Num != _evento)
        {
            _evento = e.Num;
            _dicho = false;
            _quedan = Config.Dano.Value switch { Destrozo.Light => 0, Destrozo.Severe => 6 + 6 * e.Fuerza, _ => 1 + 2 * e.Fuerza };
            _flojas.RemoveAll(x => x == null);
        }
        float v = Efectos.A.Viento;
        if (Config.Dano.Value == Destrozo.Off || v < .74f)
            return;
        _va += dh * (v - .6f) * (Config.Dano.Value == Destrozo.Severe ? 34 : 20);
        if (_va < 1)
            return;
        _va = UnityEngine.Random.value * .4;
        try
        {
#if PRUEBA
            Comun.Reloj.Mide("golpe", () => Golpear());
#else
            Golpear();
#endif
        }
        catch (Exception ex)
        {
            var s = ex.ToString();
            if (s != _roto)
            {
                _roto = s;
                RLog.Error("[Clima] base: " + s);
            }
        }
    }

    /// <summary>Al cargar: la primera búsqueda congela el juego unos 80 ms.</summary>
    internal static void Preparar()
    {
        if (_man == null)
            _man = UnityEngine.Object.FindObjectOfType<StructureDestructionManager>();
    }

    /// <summary>El viento pega primero en lo que está de frente y en los techos. Más de la mitad de las veces insiste en lo que ya aflojó.</summary>
    internal static bool Golpear()
    {
        var p = Rayos.Alguien();
        if (_flojas.Count > 0 && UnityEngine.Random.value < .55f)
        {
            int i = UnityEngine.Random.Range(0, _flojas.Count);
            var f = _flojas[i];
            if (Viva(f) && (f.transform.position - p).sqrMagnitude < 70f * 70f)
            {
                Danar(f, Parte * UnityEngine.Random.Range(.75f, 1.25f), f.transform.position);
                return true;
            }
            _flojas.RemoveAt(i);
        }
        if (_capas == 0)
            _capas = ~LayerMask.GetMask("Player", "LocalPlayer", "Ignore Raycast", "Water", "PickUp", "Grab", "Character", "ImpactDetect", "Pusher", "Camera", "Held", "BasicTrigger");
        var s = Efectos.Sopla;
        for (int k = 0; k < 14; k++)
        {
            var o = p + new Vector3(UnityEngine.Random.Range(-26f, 26f), 0, UnityEngine.Random.Range(-26f, 26f));
            Vector3 de, va;
            if ((k & 1) == 0)
            {
                de = o - s * 32f + Vector3.up * UnityEngine.Random.Range(1f, 9f);
                va = s;
            }
            else
            {
                va = (s + Vector3.down * 1.4f).normalized;
                de = o - va * 40f;
            }
            if (!Physics.Raycast(de, va, out var h, 64f, _capas, QueryTriggerInteraction.Ignore))
                continue;
            var x = h.collider.GetComponentInParent<Structure>();
            if (Viva(x))
            {
                Danar(x, Parte * UnityEngine.Random.Range(.75f, 1.25f), h.point);
                return true;
            }
            if (Config.Muebles.Value)
            {
                var m = h.collider.GetComponentInParent<ScrewStructureDestruction>();
                if (m != null)
                {
                    Mueble(m, h.point);
                    return true;
                }
            }
        }
        return false;
    }

    private static bool Viva(Structure x)
    {
        try
        {
            return x != null && x.gameObject.activeInHierarchy && x.transform.childCount > 0 && x.IsCompleted();
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Quita una parte de la resistencia de la pieza, por el mismo camino que un golpe del juego.</summary>
    internal static void Danar(Structure x, float parte, Vector3 donde)
    {
        if (_man == null)
            _man = UnityEngine.Object.FindObjectOfType<StructureDestructionManager>();
        if (_man == null || !Viva(x))
            return;
        var i = _man.GetStructureInfo(x, true);
        float va = i.Health, max = i.MaxHealth, q = max * parte;
        if (max <= 0 || va <= 0)
            return;
        bool cae = va - q <= 0;
        if (cae && _quedan <= 0)
        {
            q = va - max * .30f;
            if (q <= max * .02f)
                return;
            cae = false;
        }
        bool antes = StructureDestructionManager.IsDistorted(x);
        var d = new StructureImpactProcessingData();
        d.Structure = x;
        d.StructureInfo = i;
        d.Damage = q;
        d.ImpactData = new MeleeImpactData(null, default, q, donde, Efectos.Sopla, null).Cast<IImpactData>();
        _man.TryPassAllProcessors(d);
        Golpes++;
        if (cae)
        {
            _quedan--;
            Caidas++;
            _flojas.Remove(x);
        }
        else
        {
            _man._structureHealth[x] = d.StructureInfo;
            if (!_flojas.Contains(x) && _flojas.Count < 14)
                _flojas.Add(x);
            if (!antes && StructureDestructionManager.IsDistorted(x))
                Torcidas++;
        }
        byte q2 = cae ? (byte)2 : _dicho ? (byte)0 : (byte)1;
        _dicho = true;
        Clima.Contar(w =>
        {
            w.Write((byte)6);
            w.Write(donde.x);
            w.Write(donde.y);
            w.Write(donde.z);
            w.Write(q2);
        });
    }

    private static void Mueble(ScrewStructureDestruction m, Vector3 donde)
    {
        Golpes++;
        if (m._currentHp > 1)
        {
            m._currentHp--;
            return;
        }
        if (_quedan <= 0)
            return;
        _quedan--;
        Muebles++;
        m.DestroyStructure();
        Clima.Contar(w =>
        {
            w.Write((byte)6);
            w.Write(donde.x);
            w.Write(donde.y);
            w.Write(donde.z);
            w.Write((byte)2);
        });
    }

    /// <summary>Un árbol que cayó encima: lo que quedó debajo del tronco se lleva un golpe fuerte.</summary>
    internal static void Arbol(Vector3 p, Vector3 d)
    {
        if (Config.Dano.Value == Destrozo.Off)
            return;
        d.y = 0;
        d.Normalize();
        var ya = new HashSet<IntPtr>();
        int n = 0;
        foreach (var c in Physics.OverlapCapsule(p + d * 3f + Vector3.up * 1.5f, p + d * 17f + Vector3.up * 3f, 1.5f, ~LayerMask.GetMask("Terrain"), QueryTriggerInteraction.Ignore))
        {
            var x = c.GetComponentInParent<Structure>();
            if (x == null || !ya.Add(x.Pointer) || n >= 6)
                continue;
            n++;
            Danar(x, Parte * 2.6f, x.transform.position);
        }
    }

    // ---------- animales y cosas sueltas ----------
    private static readonly List<Rigidbody> _sueltos = new();
    private static readonly List<(VailActor A, float K)> _bichos = new();
    internal static int Llevados =>
    _bichos.Count;
    internal static int Sueltos =>
    _sueltos.Count;
    /// <summary>Lo pequeño se va con el viento; un venado apenas se mueve. Los compañeros y los enemigos no.</summary>
    private static float Ligero(int t) =>
        t switch { 1 or 2 or 3 or 5 or 7 or 34 or 35 or 37 or 57 or 60 => 1f, 6 => .7f, 33 => .2f, _ => 0f };
    private static readonly List<Rigidbody> _libres = new();
    private static readonly List<Collider> _choca = new();

    /// <summary>Palos y piedras: el juego los congela al posarse, así que hay que soltarlos para que el viento los lleve.</summary>
    private static bool Menudo(Rigidbody r)
    {
        var n = r.name;
        return r.mass <= 5f
        && (n.StartsWith("StickPickup") || n.StartsWith("RockPickup") || n.StartsWith("SmallRockPickup"));
    }

    /// <summary>Terminada la ráfaga, lo que se soltó vuelve a quedar quieto.</summary>
    internal static void Posar()
    {
        foreach (var x in _libres)
            if (x != null)
            {
                if (!x.isKinematic)
                {
                    x.velocity = Vector3.zero;
                    x.angularVelocity = Vector3.zero;
                    x.isKinematic = true;
                }
            }
        foreach (var k in _choca)
            if (k != null)
                k.enabled = false;
        _choca.Clear();
        _libres.Clear();
    }

    /// <summary>Al empezar una ráfaga: qué hay cerca que se pueda llevar.</summary>
    internal static void Rafaga()
    {
        Posar();
        _sueltos.Clear();
        _bichos.Clear();
        if (!Config.Arrastra.Value || Efectos.A.Viento < .8f || !Clima.Mando)
            return;
        var p = LocalPlayer.Transform.position;
        var ya = new HashSet<IntPtr>();
        foreach (var c in Physics.OverlapSphere(p, 20f, LayerMask.GetMask("PickUp", "Prop", "Default", "Grab"), QueryTriggerInteraction.Collide))
        {
            var r = c.attachedRigidbody;
            if (r == null
            || r.mass > 90f
            || !ya.Add(r.Pointer)
            || r.isKinematic && !Menudo(r)
            || r.transform.root.name.StartsWith("TreeCrash")
            || r.transform.root == LocalPlayer.Transform.root)
                continue;
            if (r.isKinematic)
            {
                if (Efectos.BajoTecho(r.position))
                    continue;
                foreach (var k in r.GetComponentsInChildren<Collider>(true))
                    if (!k.isTrigger && !k.enabled)
                    {
                        k.enabled = true;
                        _choca.Add(k);
                    }
                r.isKinematic = false;
                _libres.Add(r);
            }
            _sueltos.Add(r);
            if (_sueltos.Count >= 14)
                break;
        }
        var l = VailActorManager.GetActiveActors();
        for (int i = 0; i < l.Count && _bichos.Count < 10; i++)
        {
            var a = l[i];
            if (a == null || a.IsDead())
                continue;
            float k = Ligero((int)a.TypeId);
            if (k > 0 && (a.Position() - p).sqrMagnitude < 60f * 60f && !Efectos.BajoTecho(a.Position()))
                _bichos.Add((a, k));
        }
    }
#if PRUEBA
    private static readonly Dictionary<IntPtr, (string N, Vector3 P)> _marca = new();

    /// <summary>La primera vez anota; la segunda dice cuánto se movió cada cosa y hacia dónde respecto al viento.</summary>
    internal static string Donde()
    {
        if (_marca.Count == 0)
        {
            foreach (var x in _sueltos)
                if (x != null)
                    _marca[x.Pointer] = (x.name, x.position);
            foreach (var (a, _) in _bichos) if (a != null)
                _marca[a.Pointer] = ("bicho " + a.TypeId, a.Position());
            return $"anotados {_marca.Count} libres {_libres.Count} chocadores {_choca.Count}";
        }
        var r = new List<string>();
        foreach (var x in UnityEngine.Object.FindObjectsOfType<Rigidbody>())
            if (_marca.TryGetValue(x.Pointer, out var m))
            {
                var d = x.position - m.P;
                r.Add(FormattableString.Invariant($"{m.N} {d.magnitude:F1} m, a favor {Vector3.Dot(d, Efectos.Sopla):F1}"));
            }
        foreach (var a in VailActorManager.GetActiveActors())
            if (_marca.TryGetValue(a.Pointer, out var m))
            {
                var d = a.Position() - m.P;
                r.Add(FormattableString.Invariant($"{m.N} {d.magnitude:F1} m, a favor {Vector3.Dot(d, Efectos.Sopla):F1}"));
            }
        _marca.Clear();
        return string.Join(" | ", r);
    }

    internal static string Vivos()
    {
        var h = new Dictionary<string, int>();
        int n = 0, k = 0;
        foreach (var r in UnityEngine.Object.FindObjectsOfType<Rigidbody>())
        {
            n++;
            if (r.isKinematic || r.IsSleeping())
                continue;
            k++;
            var s = $"{r.transform.root.name}/{r.name} capa {LayerMask.LayerToName(r.gameObject.layer)} {r.mass:F0}kg {(_sueltos.Exists(x => x != null && x.Pointer == r.Pointer) ? "EMPUJADO" : "")}";
            h.TryGetValue(s, out int c);
            h[s] = c + 1;
        }
        return $"cuerpos {n} despiertos {k}: " + string.Join(" | ", h.OrderByDescending(x => x.Value).Take(12).Select(x => x.Value + " " + x.Key));
    }
#endif
    internal static void Fisico(float r, float dt)
    {
        if (r <= .05f) return;
        var s = Efectos.Sopla;
        float v = (Efectos.A.Viento - .5f) * r * Config.Fuerza.Value;
        foreach (var x in _sueltos)
            if (x != null && !x.isKinematic && Vector3.Dot(x.velocity, s) < 2.6f)
                x.AddForce((s + Vector3.up * .15f) * (v * 34f), ForceMode.Acceleration);      // menos no vence el roce
        foreach (var (a, k) in _bichos)
        {
            if (a != null && !a.IsDead()) a.MoveActor(s * (v * k * 7f * dt), dt);
        }
    }
}
