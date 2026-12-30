// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Poner el plano: usa el modo de colocar del juego (rotar, colocar y cancelar son sus teclas) y, al mirar algo ya construido, lo encaja en su cuadrícula.
using System;
using System.Collections.Generic;
using Construction;
using HarmonyLib;
using RedLoader;
using SonsSdk;
using Sons.Crafting.Structures;
using TheForest.Player.Actions;
using TheForest.Utils;
using UnityEngine;
using Structure = Construction.Structure;
namespace Esquemas;

internal static class Poner
{
    private const float C = Molde.C, F = Molde.F;
    private static PlayerStructurePlaceAction _a;
    internal static Plan Actual;
    internal static bool Va, Pegado;
    internal static string Falla;
    private static float _otra;

    private static PlayerStructurePlaceAction Accion()
    {
        if (_a == null && LocalPlayer.GameObject != null)
            _a = LocalPlayer.GameObject.GetComponentInChildren<PlayerStructurePlaceAction>(true);
        return _a;
    }

    internal static bool Empezar(Plan p)
    {
        if (Accion() == null)
            return false;
        Actual = p.Limpio().Con(0);
        _receta = Planero.Base + Actual.Id;
        _otra = Time.unscaledTime + .2f;
        return true;
    }

    internal static bool Empezar(Copia c)
    {
        if (Accion() == null)
            return false;
        _receta = c.Id;
        _otra = Time.unscaledTime + .2f;
        return true;
    }

    internal static bool Entrar(int receta)
    {
        var a = Accion();
        var r = Planero.De(receta);
        if (a == null || r == null)
            return false;
        if (a.InPlacementMode)
            a.ExitPlacementMode();
        var f = LocalPlayer.Transform.forward;
        a.EnterPlacementMode(r, false, false, new Vector3(-f.x, 0, -f.z).normalized);
        Va = true;
        Pegado = false;
        _receta = receta;
        return true;
    }

    private static int _receta;

    internal static void Paso()
    {
        if (_otra > 0 && Time.unscaledTime > _otra && !Input.GetMouseButton(0))
        { // el mismo clic que escogió no puede ponerlo
            if (Reparto.Lista(_receta, out var no))
            {
                _otra = 0;
                if (no != null && Comun.EnPantalla.Si)
                    SonsTools.ShowMessage(no, 5);
                else
                    Entrar(_receta);
            }
        }
        if (Va && (_a == null || !_a.InPlacementMode))
        {
            Va = false;
            Falla = null;
        }
    }

    internal static void Puesto()
    {
        if (Va && Config.Seguir.Value) _otra = Time.unscaledTime + .35f;
    }

    internal static void Olvidar()
    {
        _a = null;
        Va = Pegado = false;
        _otra = 0;
        _mapa.Clear();
        _de = null;
    }

    // ---------- lo que hay construido, en cuadros de la misma cuadrícula ----------
    private static readonly HashSet<(int T, int X, int Y, int Z)> _mapa = new();
    private static Structure _de;
    private static float _leido;
    private static Vector3 _o;
    private static Quaternion _q;
    private static readonly Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Collider> _cerca = new(4000);

    internal static int Tipo(Structure s)
    {
        if (s == null)
            return 0;
        var n = s.GetIl2CppType().Name;
        return n switch { "FakePilarStructure" => 1, "PilarStructure" => 2, "BeamStructure" => 3, "FloorStructure" => 4, "RampStructure" => 5, "ApexStructure" => 7, "WallStructure" => 8, "DoorStructure" => 16, _ => 0 };
    }

    /// <summary>El nudo de la cuadrícula al que pertenece la pieza.</summary>
    private static bool Nudo(Structure s, int t, out Vector3 o, out Quaternion q)
    {
        var tr = s.transform;
        q = Quaternion.Euler(0, tr.eulerAngles.y, 0);
        o = tr.position;
        switch (t)
        {
            case 1:
            case 2:
            case 3:
                break;
            case 4:
                o -= q * new Vector3(C / 2, .1625f, C / 2);
                break;
            case 8:
                o -= q * new Vector3(0, F, C / 2);
                break;
            case 16:
                o -= q * new Vector3(0, .225f, C / 2);
                break;
            default:
                return false;
        }
        return true;
    }

    private static Vector3 Medio(Structure s, int t)
    {
        var tr = s.transform;
        return t == 3 ? tr.position + tr.forward * (C / 2)
        : t == 4 ? tr.position - new Vector3(0, .1625f, 0)
        : t == 8 ? tr.position - new Vector3(0, F, 0)
        : tr.position;
    }

    private static (int, int, int, int) K(int t, Vector3 l) =>
        (t, Mathf.RoundToInt(l.x / C * 2), Mathf.RoundToInt(l.y / F), Mathf.RoundToInt(l.z / C * 2));

    private static void Leer(Structure s, int t, Vector3 donde)
    {
        if (s == _de && Time.unscaledTime < _leido + 1.5f)
            return;
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        if (!Nudo(s, t, out _o, out _q))
            return;
        _de = s;
        _leido = Time.unscaledTime;
        _mapa.Clear();
        var inv = Quaternion.Inverse(_q);
        int n = Physics.OverlapSphereNonAlloc(donde, 20f, _cerca, ~0, QueryTriggerInteraction.Ignore);
        var ya = new HashSet<int>();
        for (int i = 0; i < n; i++)
        {
            var c = _cerca[i];
            if (c == null)
                continue;
            var x = c.GetComponentInParent<Structure>();
            if (x == null || !ya.Add(x.GetInstanceID()))
                continue;
            int k = Tipo(x);
            if (k is 0 or 7 || x.GetComponentInParent<StructureCraftingNode>() != null)
                continue;
            if (k == 5)
            {
                _mapa.Add(K(9, inv * (x.transform.position - _o)));
                continue;
            } // 9: las tablas inclinadas de un techo
            _mapa.Add(K(k, inv * (Medio(x, k) - _o)));
        }
        Leyo = $"{n} colisiones, {_mapa.Count} piezas, {reloj.Elapsed.TotalMilliseconds:F1} ms";
    }

    internal static string Leyo = "";
    internal static int Cambios;
    private static Plan _uq;
    private static Vector3 _up;
    private static Quaternion _ur;
    private static float _ut;

    /// <summary>De dónde a dónde va lo construido a esa altura, siguiendo las vigas (o las paredes que las llevarían) desde la más cercana a lo que se mira.</summary>
    private static bool Huella(int fila, float x, float z, out int x0, out int x1, out int z0, out int z1)
    {
        x0 = z0 = 999;
        x1 = z1 = -999;
        var l = new HashSet<(int X, int Z)>();
        foreach (var (t, a, b, c) in _mapa) if (t == 3 && b == fila || t == 8 && b == fila - 6)
            l.Add((a, c));
        if (l.Count == 0)
            return false;
        (int X, int Z) uno = default;
        float d = 1e9f;
        foreach (var v in l)
        {
            float q = (v.X - x) * (v.X - x) + (v.Z - z) * (v.Z - z);
            if (q < d)
            {
                d = q;
                uno = v;
            }
        }
        var cola = new Queue<(int X, int Z)>();
        cola.Enqueue(uno);
        l.Remove(uno);
        while (cola.Count > 0)
        {
            var v = cola.Dequeue();
            int e = v.X % 2 != 0 ? 1 : 0;
            x0 = Math.Min(x0, v.X - e);
            x1 = Math.Max(x1, v.X + e);
            z0 = Math.Min(z0, v.Z - 1 + e);
            z1 = Math.Max(z1, v.Z + 1 - e);
            for (int a = -2; a <= 2; a++)
                for (int b = -2; b <= 2; b++)
                    if (Math.Abs(a) + Math.Abs(b) == 2 && l.Remove((v.X + a, v.Z + b)))
                        cola.Enqueue((v.X + a, v.Z + b));
        }
        return true;
    }

    /// <summary>Qué hay ya en ese contorno: 1 paredes, 2 un techo de dos aguas. Un techo tiene dos tablas o más a media altura; una escalera, una.</summary>
    private static int Ocupado(int fila, int x0, int x1, int z0, int z1)
    {
        int r = 0, n = 0;
        foreach (var (t, x, y, z) in _mapa)
        {
            if (t is 8 or 16 && y == fila && x >= x0 && x <= x1 && z >= z0 && z <= z1)
                r = 1;
            if (t == 9 && y == fila + 3 && x > x0 && x < x1 && z > z0 && z < z1)
                n++;
        }
        return n > 1 ? 2 : r;
    }

    private static bool Hay(int t, int x, int y, int z) => _mapa.Contains((t, x, y, z));
    private static int Par(float v, int n) =>
        n % 2 == 0 ? Mathf.RoundToInt(v / 2) * 2 : Mathf.FloorToInt(v / 2) * 2 + 1;
    private static readonly Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<RaycastHit> _toca = new(160);

    /// <summary>Lo primero que se mira sin contar el plano que se lleva en la mano. Con grueso, también lo que queda casi en la mira.</summary>
    private static Structure Mirar(Transform cam, float grueso, out RaycastHit h)
    {
        int capas = ~LayerMask.GetMask("Player", "LocalPlayer", "Ignore Raycast", "Water");
        var de = cam.position + cam.forward * .3f;
        int n = grueso > 0
        ? Physics.SphereCastNonAlloc(de, grueso, cam.forward, _toca, 11f, capas, QueryTriggerInteraction.Ignore)
        : Physics.RaycastNonAlloc(de, cam.forward, _toca, 11f, capas, QueryTriggerInteraction.Ignore);
        h = default;
        Structure s = null;
        float d = 1e9f, suelo = 1e9f;
        for (int i = 0; i < n; i++)
        {
            var x = _toca[i];
            if (x.distance <= 0)
                continue;
            var c = x.collider;
            if (c == null || c.GetComponentInParent<StructureCraftingNode>() != null)
                continue;
            var e = c.GetComponentInParent<Structure>();
            if (e == null)
            {
                suelo = Mathf.Min(suelo, x.distance);
                continue;
            }
            if (x.distance < d)
            {
                d = x.distance;
                h = x;
                s = e;
            }
        }
        return d < suelo + (grueso > 0 ? 1.2f : 0) ? s : null; // al mirar la tierra justo delante del borde también cuenta el borde
    }

    /// <summary>Dónde queda el plano si se pega a lo que se mira. Trabaja en medios cuadros.</summary>
    internal static bool Encaje(out Plan plan, out Vector3 pos, out Quaternion rot)
    {
        plan = Actual;
        pos = default;
        rot = default;
        var cam = LocalPlayer.MainCamTr;
        var s = Mirar(cam, 0, out var h) ?? Mirar(cam, .6f, out h);
        if (s == null)
            return false;
        int t = Tipo(s);
        if (t is 0 or 5 or 7
        || s.GetComponentInParent<StructureCraftingNode>() != null
        || t == 3 && s.gameObject.name.Contains("Leaning"))
            return false;
        Leer(s, t, h.point);
        if (_de == null)
            return false;
        var inv = Quaternion.Inverse(_q);
        var l = inv * (h.point - _o) / C * 2;
        var yo = inv * (LocalPlayer.Transform.position - _o) / C * 2;
        var m = K(t, inv * (Medio(s, t) - _o));
        var d = inv * cam.forward;
        bool ex = Mathf.Abs(d.x) > Mathf.Abs(d.z);
        int dx = ex ? (d.x > 0 ? 1 : -1) : 0, dz = ex ? 0 : d.z > 0 ? 1 : -1;
        int fila = m.Item3 + (t is 8 or 16 || t == 2 ? 6 : 0);
        var p = Actual;
        int an = p.An, fo = p.Fondo;
        float cx, cz;
        int baja = 0;
        switch (p.K)
        {
            case Clase.Pared:
                {
                    if (t == 4 || t == 3)
                        fila = m.Item3;
                    int linea = Mathf.RoundToInt((ex ? l.x : l.z) / 2) * 2, lado = Par(ex ? l.z : l.x, an);
                    if (t is 8 or 16)
                    {
                        bool enX = m.Item2 % 2 == 0;
                        if (enX != ex)
                        {
                            ex = enX;
                            dx = ex ? (d.x > 0 ? 1 : -1) : 0;
                            dz = ex ? 0 : d.z > 0 ? 1 : -1;
                            lado = Par(ex ? l.z : l.x, an);
                        }
                        linea = ex ? m.Item2 : m.Item4;
                    }
                    if (Config.Medir.Value && Huella(fila, l.x, l.z, out int a0, out int a1, out int b0, out int b1))
                    {
                        int u = ex ? b0 : a0, w = ex ? b1 : a1;
                        if (w - u is >= 2 and <= 16)
                        {
                            plan.An = an = (w - u) / 2;
                            lado = (u + w) / 2;
                        }
                    }
                    cx = ex ? linea : lado;
                    cz = ex ? lado : linea;
                    for (int i = 0; i < an; i++)
                    {
                        int q = lado - an + 1 + 2 * i;
                        if (Hay(8, ex ? linea : q, fila, ex ? q : linea))
                        {
                            Falla = "pared";
                            return false;
                        }
                    }
                    int hay = 0;
                    for (int i = 0; i < an; i++)
                    {
                        int q = lado - an + 1 + 2 * i;
                        if (Hay(3, ex ? linea : q, fila, ex ? q : linea)
                        || Hay(4, ex ? linea - 1 : q, fila, ex ? q : linea - 1)
                        || Hay(4, ex ? linea + 1 : q, fila, ex ? q : linea + 1))
                            hay++;
                    }
                    if (hay == 0)
                    {
                        Falla = "viga";
                        return false;
                    }
                    plan.Sobre = 1;
                    break;
                }
            case Clase.Piso:
            case Clase.Rampa:
                {
                    if (t is 8 or 16)
                        fila = m.Item3;
                    int x = Par(l.x, 1), z = Par(l.z, 1);
                    bool Lleno(int a, int b) => Hay(4, a, fila, b);
                    int f0 = fila;
                    bool ya = false;
                    for (int k = 0; k <= 7 && !ya; k++)
                    {
                        fila = f0 - k;
                        if (Lleno(x, z))
                        {
                            ya = true;
                            break;
                        }
                        for (int a = -2; a <= 2 && !ya; a += 2)
                            for (int b = -2; b <= 2 && !ya; b += 2)
                                if (Lleno(x + a, z + b))
                                {
                                    x += a;
                                    z += b;
                                    ya = true;
                                }
                    }
                    if (!ya)
                    {
                        Falla = "piso";
                        return false;
                    } // si se mira una pared o una puerta, su piso está más abajo
                    bool encima = Lleno(Par(yo.x, 1), Par(yo.z, 1)) && yo.y > fila * F / C * 2 - .5f;
                    if (!encima)
                    {
                        dx = -dx;
                        dz = -dz;
                    }
                    for (int i = 0; i < 12 && Lleno(x + dx * 2, z + dz * 2); i++)
                    {
                        x += dx * 2;
                        z += dz * 2;
                    }
                    if (p.K == Clase.Rampa && Config.Medir.Value)
                    {
                        var tr = Terrain.activeTerrain;
                        float alto = _o.y + fila * F;
                        for (fo = 1; fo < 8; fo++)
                        {
                            var fin = _o + _q * new Vector3((x + dx * (1 + 2 * fo)) * C / 2, 0, (z + dz * (1 + 2 * fo)) * C / 2);
                            if (tr == null || alto - fo * Molde.H / 2 <= tr.SampleHeight(fin) + tr.transform.position.y + .25f)
                                break;
                        }
                        plan.La = fo;
                        baja = fo * 3;
                    }
                    else if (p.K == Clase.Rampa)
                        baja = fo * 3;
                    int lado = Par(ex ? l.z : l.x, an);
                    cx = ex ? x + dx * (1 + fo) : lado;
                    cz = ex ? lado : z + dz * (1 + fo);
                    plan.Sobre = 1;
                    break;
                }
            default:
                {
                    if (p.K == Clase.Techo
    && t == 4
    && !Hay(3, m.Item2 + 1, m.Item3 + 6, m.Item4)
    && Hay(8, m.Item2, m.Item3, m.Item4))
                        return false;
                    if (p.K == Clase.Techo && t == 4)
                        fila = m.Item3 + 6;
                    if (!Huella(fila, l.x, l.z, out int x0, out int x1, out int z0, out int z1))
                    {
                        Falla = "arriba";
                        return false;
                    }
                    for (int k = 0; ; k++)
                    {
                        int hay = Ocupado(fila, x0, x1, z0, z1);
                        if (hay == 0)
                            break;
                        if (hay == 1)
                            fila += 6;
                        if (hay == 2 || k > 5 || !Huella(fila, l.x, l.z, out x0, out x1, out z0, out z1))
                        {
                            Falla = "ocupado";
                            return false;
                        }
                    } // si ya tiene paredes, va en el piso de arriba
                    int mx = (x1 - x0) / 2, mz = (z1 - z0) / 2;
                    if (Config.Medir.Value && mx is >= 1 and <= 8 && mz is >= 1 and <= 8)
                    {
                        plan.An = ex ? mz : mx;
                        plan.La = ex ? mx : mz;
                    }
                    else if (an != fo && (ex ? fo : an) != mx && (ex ? an : fo) == mx)
                    {
                        ex = !ex;
                        dx = ex ? (d.x > 0 ? 1 : -1) : 0;
                        dz = ex ? 0 : d.z > 0 ? 1 : -1;
                    }
                    plan = plan.Limpio();
                    an = plan.An;
                    fo = plan.Fondo;
                    p = plan;
                    int wx = ex ? fo : an, wz = ex ? an : fo;
                    cx = Dentro(l.x, wx, x0, x1);
                    cz = Dentro(l.z, wz, z0, z1);
                    bool vigas = Hay(3, Mathf.RoundToInt(cx) - wx + 1, fila, Mathf.RoundToInt(cz) - wz)
                    || Hay(3, Mathf.RoundToInt(cx) + wx - 1, fila, Mathf.RoundToInt(cz) + wz)
                    || Hay(3, Mathf.RoundToInt(cx) - wx, fila, Mathf.RoundToInt(cz) - wz + 1)
                    || Hay(3, Mathf.RoundToInt(cx) + wx, fila, Mathf.RoundToInt(cz) + wz - 1);
                    bool piso = Hay(4, Mathf.RoundToInt(cx) - wx + 1, fila, Mathf.RoundToInt(cz) - wz + 1);
                    if (p.K == Clase.Techo)
                    {
                        if (p.Techo != 2 && piso)
                        {
                            Falla = "techo";
                            return false;
                        }
                        plan.Sobre = vigas ? 1 : 0;
                    }
                    else if (!vigas && !piso)
                    {
                        Falla = "arriba";
                        return false;
                    }
                    else
                        plan.Sobre = piso ? 2 : 1;
                    break;
                }
        }
        Falla = null;
        plan = plan.Limpio().Con(plan.Sobre);
        float yaw = Mathf.Atan2(-dx, -dz) * Mathf.Rad2Deg + (p.K == Clase.Rampa ? 180 : 0);
        rot = _q * Quaternion.Euler(0, yaw, 0);
        pos = _o + _q * new Vector3(cx / 2 * C, (fila - baja) * F, cz / 2 * C) + rot * new Vector3(0, 0, plan.Atras);
        return true;
    }

    /// <summary>El centro más cercano a lo que se mira sin salirse de lo construido; si es más grande, queda centrado.</summary>
    private static float Dentro(float v, int n, int a, int b)
    {
        int w = n;
        if (b - a <= 2 * w)
        {
            float c = (a + b) / 2f;
            return Mathf.Abs(c - Par(c, w)) < .1f ? c : Par(c + .01f, w);
        }
        return Mathf.Clamp(Par(v, w), a + w, b - w);
    }

    /// <summary>Una casa entera casi siempre toca un árbol o una piedra y el juego no la deja poner: si está sobre el terreno, se puede.</summary>
    private static void Grande(PlayerStructurePlaceAction.SinglePlaceOperation o)
    {
        bool vale = o._HasValidPlacementTarget_k__BackingField;
        var t = Terrain.activeTerrain;
        var v = o.PreviewStructureNode;
        var b = v?.GetComponent<BoxCollider>();
        if (t == null || b == null)
            return;
        var p = o._placementTargetRoot.position;
        var q = o._placementTargetRotation.rotation;
        if (new Vector2(p.x - LocalPlayer.Transform.position.x, p.z - LocalPlayer.Transform.position.z).sqrMagnitude > 900)
            return;
        for (int i = 0; i < 49; i++)
        {
            var w = p + q * (b.center + new Vector3(b.size.x * (i % 7 / 6f - .5f), 0, b.size.z * (i / 7 / 6f - .5f)));
            _alt[i] = t.SampleHeight(w);
        }
        Array.Sort(_alt);
        float ras = _alt[28] + t.transform.position.y + .3f;
        if (vale && (Mathf.Abs(p.y - ras) < .05f || Apoya(p, q, b, ras)))
            return;
        p.y = ras; // más o menos a ras: las patas bajan solas donde el terreno cae
        o._placementTargetRoot.position = p;
        v.transform.SetPositionAndRotation(p, q);
        if (!vale)
            o.TogglePlaceIcon(true);
        o._HasValidPlacementTarget_k__BackingField = true;
    }

    /// <summary>¿Va sobre algo construido (una plataforma, otro techo)? Entonces manda la altura del juego; en campo libre la dejaría en el aire.</summary>
    private static bool Apoya(Vector3 p, Quaternion q, BoxCollider b, float ras)
    {
        for (int i = 0; i < 9; i++)
        {
            var w = p + q * (b.center + new Vector3(b.size.x * (i % 3 - 1) * .45f, 0, b.size.z * (i / 3 - 1) * .45f));
            w.y = p.y + .3f;
            if (p.y > ras
            && Physics.Raycast(w, Vector3.down, out var h, p.y - ras + .6f, LayerMask.GetMask("Prop", "BasicCollider"), QueryTriggerInteraction.Ignore)
            && h.collider.GetComponentInParent<Structure>() != null)
                return true;
        }
        return false;
    }

    private static readonly float[] _alt = new float[49];

    /// <summary>Después de que el juego movió el plano: si se mira algo construido, se pega ahí.</summary>
    internal static void Ajusta(PlayerStructurePlaceAction.SinglePlaceOperation o)
    {
        if (Va && o._recipe != null && Copia.Es(o._recipe._id))
        {
            Grande(o);
            return;
        }
        if (!Va || o._recipe == null || !Planero.EsPlan(o._recipe._id))
            return;
        Plan q = Actual;
        Vector3 p = default;
        Quaternion r = default;
        Falla = null;
        bool pega = Config.Encajar.Value && Encaje(out q, out p, out r);
        if (pega)
        {
            _uq = q;
            _up = p;
            _ur = r;
            _ut = Time.unscaledTime;
        }
        else if (Pegado && Time.unscaledTime - _ut < .15f)
        {
            pega = true;
            q = _uq;
            p = _up;
            r = _ur;
        }
        if (!pega)
            q = Actual; // un parpadeo de un instante no lo suelta
        int id = Planero.Base + q.Id;
        if (o._recipe._id != id)
        {
            var n = Planero.De(id);
            if (n == null)
                return;
            o._recipe = n;
            Cambios++;
            o.InitPreviewStructure(n, false);
            StructureCraftingSystem._instance._refreshRequiredItemsUi = true;
            _receta = Planero.Base + Actual.Id;
        }
        if (pega != Pegado)
        {
            Pegado = pega;
            if (pega)
                Comun.Ruidos.Golpe("clic", .5f);
        }
        var v = o.PreviewStructureNode;
        if (v == null)
            return;
        if (pega)
        {
            o._placementTargetRoot.position = p;
            o._placementTargetRotation.rotation = r;
            v.transform.SetPositionAndRotation(p, r);
            if (!o._HasValidPlacementTarget_k__BackingField)
                o.TogglePlaceIcon(true);
            o._HasValidPlacementTarget_k__BackingField = true;
        }
        else if (Actual.K == Clase.Techo || Falla is "ocupado" or "pared")
        {
            if (o._HasValidPlacementTarget_k__BackingField)
                o.TogglePlaceIcon(false);
            o._HasValidPlacementTarget_k__BackingField = false;
        }
    }
}
/// <summary>Lo que se le engancha al juego: hacer el plano cuando lo pide (red o partida guardada) y encajar al ponerlo.</summary>
internal static class Ganchos
{
    internal static void Poner_(HarmonyLib.Harmony h)
    {
        void P(Type t, string m, string mio, bool antes)
        {
            var o = AccessTools.GetDeclaredMethods(t).Find(x => x.Name == m || x.Name.EndsWith(m));
            if (o == null)
            {
                RLog.Error($"[Esquemas] no está {t.Name}.{m}");
                return;
            }
            var a = new HarmonyMethod(typeof(Ganchos), mio);
            if (antes)
                h.Patch(o, a);
            else
                h.Patch(o, null, a);
        }
        P(typeof(StructureCraftingSystem), "ScrewNodeStructuresData__OnDeserialize", nameof(Carga), true);
        P(typeof(Bolt.PrefabDatabase), "Find", nameof(Busca), true);
        P(typeof(StructureCraftingNodeCreate_Meta), "IEventFactory_Dispatch", nameof(Llega_), true);
        P(typeof(PlayerStructurePlaceAction.SinglePlaceOperation), "IPlaceOperation_Update", nameof(Mueve), false);
        P(typeof(PlayerStructurePlaceAction.SinglePlaceOperation), "IPlaceOperation_OnPlace", nameof(Puso), false);
        P(typeof(FreeFormGhostPrefab), "DeployFreeForm", nameof(Hecha), false);
    }

    private static void Carga(StructureCraftingSystem.ScrewNodeStructuresData __0)
    {
        try
        {
            var l = __0?._structures;
            if (l == null)
                return;
            for (int i = 0; i < l.Count; i++)
                if (Planero.Mio(l[i].Id))
                    Planero.De(l[i].Id);
        }
        catch (Exception e)
        {
            RLog.Error("[Esquemas] cargar: " + e);
        }
    }

    private static void Busca(Bolt.PrefabId __0)
    {
        int v = __0.Value;
        if (Planero.Mio(v) && !Planero.Hechos.ContainsKey(v))
            try
            {
                Planero.De(v);
            }
            catch (Exception e)
            {
                RLog.Error("[Esquemas] red: " + e);
            }
    }

    /// <summary>Otro jugador puso un plano: quien aloja lo arma antes de que el juego lo busque; si no, lo descarta sin avisar.</summary>
    private static void Llega_(Bolt.Event __0)
    {
        try
        {
            var e = __0?.TryCast<StructureCraftingNodeCreate>();
            if (e != null)
                Busca(e.PrefabId);
        }
        catch (Exception e)
        {
            RLog.Error("[Esquemas] ajeno: " + e);
        }
    }

    private static void Mueve(PlayerStructurePlaceAction.SinglePlaceOperation __instance)
    {
        if (!Poner.Va)
            return;
        try
        {
            Poner.Ajusta(__instance);
        }
        catch (Exception e)
        {
            Poner.Va = false;
            RLog.Error("[Esquemas] encajar: " + e);
        }
    }

    private static void Puso() => Poner.Puesto();

    private static void Hecha(FreeFormGhostPrefab __instance)
    {
        try
        {
            Enlace.Pide(__instance.transform);
        }
        catch (Exception e)
        {
            RLog.Error("[Esquemas] terminar: " + e);
        }
    }
}
/// <summary>Al terminar un plano pegado a otra construcción, une sus piezas con las vecinas: así el juego sabe quién sostiene a quién.</summary>
internal static class Enlace
{
    private static readonly List<(Vector3 P, Quaternion Q, float R, float T)> _l = new();
    internal static int Unidas;

    internal static void Pide(Transform t)
    {
        var c = t.GetComponentInParent<StructureCraftingNode>();
        if (c == null || !Planero.EsPlan(c._recipe?._id ?? 0))
            return;
        var p = Plan.De(c._recipe._id - Planero.Base);
        if (p.Sobre == 0)
            return;
        _l.Add((c.transform.position, c.transform.rotation, Mathf.Max(p.An, p.Fondo + 1) * Molde.C + 6, Time.unscaledTime + 1.5f));
    }

    internal static void Paso()
    {
        if (_l.Count == 0 || Time.unscaledTime < _l[0].T)
            return;
        var x = _l[0];
        _l.RemoveAt(0);
        try
        {
            Unidas = Unir(x.P, x.Q, x.R);
            RLog.Msg($"[Esquemas] {Unidas} uniones nuevas");
        }
        catch (Exception e)
        {
            RLog.Error("[Esquemas] unir: " + e);
        }
    }

    private static int Unir(Vector3 o, Quaternion q, float r)
    {
        var m = new Molde();
        var de = new List<Structure>();
        var inv = Quaternion.Inverse(q);
        var ya = new HashSet<int>();
        foreach (var c in Physics.OverlapSphere(o, r, ~0, QueryTriggerInteraction.Ignore))
        {
            var s = c.GetComponentInParent<Structure>();
            int t = Poner.Tipo(s);
            if (t == 0
            || t == 7
            || !ya.Add(s.GetInstanceID())
            || s.GetComponentInParent<StructureCraftingNode>() != null)
                continue;
            var e = s.GetComponentInChildren<StructureElement>();
            if (e == null)
                continue;
            var x = m.Pon(t, inv * (s.transform.position - o), inv * s.transform.rotation);
            x.E.Add((1, inv * (e.transform.position - o), Quaternion.identity, 1));
            de.Add(s);
        }
        m.Unir();
        int n = 0;
        for (int i = 0; i < de.Count; i++)
        {
            var u = m.Piezas[i].Une;
            int top = Math.Min(u.Length, de[i].LinkedStructureCount);
            for (int k = 0; k < top; k++)
                if (u[k] >= 0 && !de[i].TryGetStructureAtDir<Structure>((Directions)k, out _))
                {
                    de[i].SetStructureAtDir(k, de[u[k]].Cast<IStructure>());
                    n++;
                }
        }
        return n;
    }

    internal static void Olvidar() => _l.Clear();
}
