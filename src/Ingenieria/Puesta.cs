// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Va en cada construcción terminada: la une con sus datos y mueve lo que se mueve. Solo se tocan las cercanas y solo si cambió algo.
using System;
using System.Collections.Generic;
using Comun;
using RedLoader;
using Sons.Electricity;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using static Comun.Modelos;
namespace Ingenieria;

public class Puesta : MonoBehaviour
{
    public Puesta(IntPtr p) : base(p) { }
    internal static readonly List<Puesta> Todas = new();
    private static readonly List<Puesta> _cerca = new();
    private static float _prox;
    internal Tipo Tipo;
    internal Aparato A;
    internal ElectricDevice Dev;
    internal PowerGenerator Gen;
    private Transform _ver, _a, _b;
    private MeshRenderer _foco, _luz;
    private MeshRenderer[] _nivel;
    private Transform[] _marcas;
    private readonly List<(int Id, GameObject G)> _bultos = new();
    private int _color = -1, _visto = -1, _prendida = -1;
    private float _abre, _giro, _vel, _baja = -1;
    private Transform _llave;
    private MeshRenderer _llaveLuz;
    private int _llaveVe = -1;
    internal bool Abierta;

    private void OnEnable()
    {
        int i = name.IndexOf(Obra.Marca, StringComparison.Ordinal);
        var n = i < 0 ? "" : name[(i + Obra.Marca.Length)..].Replace("(Clone)", "").Trim();
        Tipo = Enum.TryParse<Tipo>(n, true, out var t) ? t : Tipo.Nada;
        if (Tipo == Tipo.Nada)
            return;
        Dev = GetComponent<ElectricDevice>();
        Gen = GetComponent<PowerGenerator>();
        _ver = transform.Find("Renderables");
        if (_ver == null)
            return;
        _foco = De("Foco");
        _luz = De("Luz");
        _llave = _ver.Find("Llave");
        _llaveLuz = De("LlaveLuz");
        switch (Tipo)
        {
            case Tipo.Eolico:
                _a = _ver.Find("Cabeza");
                _b = _ver.Find("Cabeza/Aspas");
                break;
            case Tipo.Interruptor:
                _a = _ver.Find("Palanca");
                break;
            case Tipo.Sirena:
                _a = _ver.Find("Gira");
                _luz = De("Gira/Luz");
                break;
            case Tipo.Puerta:
                _a = _ver.Find("Hoja0");
                _b = _ver.Find("Hoja1");
                break;
            case Tipo.Trituradora:
                _a = _ver.Find("Rodillo0");
                _b = _ver.Find("Rodillo1");
                break;
            case Tipo.Sierra:
                _a = _ver.Find("Disco");
                break;
            case Tipo.Ensambladora:
                _a = _ver.Find("Brazo");
                break;
            case Tipo.Taladro:
                _a = _ver.Find("Broca");
                break;
            case Tipo.Cinta:
                _marcas = new Transform[4];
                for (int k = 0; k < 4; k++)
                    _marcas[k] = _ver.Find("Marca" + k);
                break;
            case Tipo.Bateria:
            case Tipo.Fusibles:
                {
                    int c = Tipo == Tipo.Bateria ? 10 : 6;
                    _nivel = new MeshRenderer[c];
                    for (int k = 0; k < c; k++)
                        _nivel[k] = De("Nivel" + k);
                    break;
                }
        }
        if (!Todas.Contains(this)) Todas.Add(this);
    }

    private MeshRenderer De(string n)
    {
        var t = _ver.Find(n);
        return t == null ? null : t.GetComponent<MeshRenderer>();
    }

    private void OnDisable()
    {
        try
        {
            if (Inge.Activo && A != null && Hilo != null && _hilo.PowerGrid != null)
                PowerGrid.RemoveWire(_hilo.Cast<IPowerGridWire>());
        }
        catch { }
        Todas.Remove(this);
        _cerca.Remove(this);
        foreach (var b in _bultos)
            if (b.G != null)
                Destroy(b.G);
        _bultos.Clear();
        A = null;
    }

    private Wire _hilo;
    internal Wire Hilo => _hilo != null ? _hilo : _hilo = GetComponent<Wire>();

    internal PowerGrid Grid
    {
        get
        {
            try
            {
                var g = Dev != null ? Dev.PowerGrid : null;
                return g ?? Hilo?.PowerGrid;
            }
            catch
            {
                return null;
            }
        }
    }

    /// <summary>Dos listas: todas, y las que se ven de cerca, que son las únicas que se mueven.</summary>
    internal static void Cuadro(float t)
    {
        var y = LocalPlayer.Transform;
        if (y == null || Todas.Count == 0)
            return;
        if (t > _prox)
        {
            _prox = t + .6f;
            _cerca.Clear();
            foreach (var p in Todas)
                if (p != null
                && p.A != null
                && (p.transform.position - y.position).sqrMagnitude < (p.Tipo is Tipo.Eolico ? 14400f : 2500f))
                {
                    _cerca.Add(p);
                    try
                    {
                        p.Pintar();
                    }
                    catch (Exception ex)
                    {
                        RLog.Warning("[Inge] pintar: " + ex.Message);
                    }
                }
            Alumbrar(y.position);
        }
        float dt = Time.deltaTime;
        for (int i = _cerca.Count - 1; i >= 0; i--)
        {
            var p = _cerca[i];
            if (p != null && p.A != null)
                p.Mover(t, dt);
        }
    }

    private static readonly Color[] _c = { new(.10f, .10f, .10f), new(.25f, 1f, .35f), new(1f, .62f, .12f), new(1f, .12f, .08f), new(.35f, .75f, 1f) };
    private static Material Luz(int k) =>
    Brillo(_c[k], k == 0 ? 1f : 2.2f);

    private void Pintar()
    {
        int c = A.Como switch { Marcha.Andando => 1, Marcha.SinMaterial or Marcha.Lleno or Marcha.SinReceta => 2, Marcha.SinCorriente or Marcha.SinCombustible => 3, _ => A.Corriente && A.Activo ? 1 : 0 };
        if (Tipo == Tipo.Sensor && A.Corriente)
            c = A.Enemigo ? 3 : A.Jugador ? 4 : 1;
        if (Tipo == Tipo.Eolico)
            c = A.Activo ? 1 : 3;
        if (_llaveLuz != null)
        {
            int e = A.Activo ? 1 : 3;
            if (e != _llaveVe)
            {
                _llaveVe = e;
                _llaveLuz.sharedMaterial = Luz(e);
            }
        }
        if (c != _color)
        {
            _color = c;
            if (_foco != null)
                _foco.sharedMaterial = Luz(c);
        }
        if (_nivel != null)
        {
            int n = Tipo == Tipo.Bateria ? Mathf.RoundToInt(A.Nivel * 10) : A.Corte;
            if (n != _visto)
            {
                _visto = n;
                for (int i = 0; i < _nivel.Length; i++)
                    if (_nivel[i] != null)
                        _nivel[i].sharedMaterial = Tipo == Tipo.Bateria ? Luz(i >= n ? 0 : n <= 2 ? 3 : n <= 5 ? 2 : 1) : Luz(i < n ? 3 : 1);
            }
        }
        if (_luz != null)
        {
            int on = A.Anda ? 1 : 0;
            if (Tipo == Tipo.Horno)
                on = A.Como == Marcha.Andando ? 1 : 0;
            if (on != _prendida)
            {
                _prendida = on;
                _luz.sharedMaterial = on == 0
                ? Brillo(Tipo == Tipo.Sirena ? new Color(.20f, .03f, .02f) : new Color(.03f, .04f, .04f))
                : Tipo switch { Tipo.Reflector => Brillo(new Color(1f, .95f, .82f), 9f), Tipo.Sirena => Brillo(new Color(1f, .10f, .05f), 8f), Tipo.Horno => Brillo(new Color(1f, .30f, .04f), 1.5f), _ => Brillo(new Color(.05f, .14f, .13f)) };
                if (Tipo == Tipo.Reflector)
                {
                    var o = _ver.Find("Foco1/Luz");
                    if (o != null)
                        o.GetComponent<MeshRenderer>().sharedMaterial = _luz.sharedMaterial;
                }
                if (Tipo is Tipo.Controlador or Tipo.Computadora)
                    for (int i = 0; i < _ver.childCount; i++)
                    {
                        var h = _ver.GetChild(i);
                        if (h.name == "Linea")
                            h.gameObject.SetActive(on == 1);
                    }
            }
        }
        else if (Tipo == Tipo.Reflector)
        {
            _luz = De("Foco0/Luz");
            _prendida = -1;
        }
        if (Tipo == Tipo.Cinta)
            Bultos();
        if (Tipo == Tipo.Puerta)
        {
            bool cerca = false;
            float r = A.Corriente ? 3.2f : 1.7f;
            foreach (var g in Inge.Gente)
                if ((g - transform.position).sqrMagnitude < r * r)
                    cerca = true;
            Abierta = A.Corriente ? A.Manda >= 0 ? A.Manda == 1 : A.Prende && cerca : cerca;
        }
    }

    private void Mover(float t, float dt)
    {
        if (_llave != null)
        {
            float b = _baja < 0 ? A.Activo ? 1 : 0 : Mathf.MoveTowards(_baja, A.Activo ? 1 : 0, dt * 6);
            if (b != _baja)
            {
                _baja = b;
                _llave.localRotation = Quaternion.Euler(Mathf.Lerp(38, -38, b), 0, 0);
            }
        }
        bool anda = A.Como == Marcha.Andando;
        switch (Tipo)
        {
            case Tipo.Eolico:
                {
                    float v = Planta.Viento;
                    _vel = Mathf.MoveTowards(_vel, A.Activo ? 30 + v * 620 : 0, dt * 160);
                    if (_vel <= 0)
                        break;
                    _a.rotation = Quaternion.Slerp(_a.rotation, Quaternion.LookRotation(-Planta.Sopla), dt * .4f);
                    _giro = (_giro + dt * _vel) % 360;
                    _b.localRotation = Quaternion.Euler(0, 0, _giro);
                    break;
                }
            case Tipo.Interruptor:
                _abre = Mathf.MoveTowards(_abre, A.Prende ? 1 : 0, dt * 6);
                _a.localRotation = Quaternion.Euler(Mathf.Lerp(32, -32, _abre), 0, 0);
                break;
            case Tipo.Sirena:
                if (A.Anda)
                {
                    float k = .75f + .35f * Mathf.Sin(t * 11f);
                    _a.localScale = Vector3.one * k * 1.25f;
                }
                break;
            case Tipo.Puerta:
                {
                    float a = Mathf.MoveTowards(_abre, Abierta ? 1 : 0, dt * (A.Corriente ? 1.9f : 1f));
                    if (a == _abre)
                        break;
                    if (_abre is 0 or 1)
                        Inge.Sonar("event:/endgame/sfx_endgame/slide_door_open", transform.position, .5f);
                    _abre = a;
                    float s = Mathf.SmoothStep(0, 1, a) * 1.12f;
                    _a.localPosition = new Vector3(-s, 0, 0);
                    _b.localPosition = new Vector3(s, 0, 0);
                    break;
                }
            case Tipo.Trituradora:
                _vel = Mathf.MoveTowards(_vel, anda ? 160 : 0, dt * 200);
                if (_vel > 0)
                {
                    _giro = (_giro + dt * _vel) % 360;
                    _a.localRotation = Quaternion.Euler(-_giro, 0, 0);
                    _b.localRotation = Quaternion.Euler(_giro, 0, 0);
                }
                break;
            case Tipo.Sierra:
                _vel = Mathf.MoveTowards(_vel, anda ? 1400 : 0, dt * 900);
                if (_vel > 0)
                {
                    _giro = (_giro + dt * _vel) % 360;
                    _a.localRotation = Quaternion.Euler(_giro, 0, 0);
                }
                break;
            case Tipo.Taladro:
                _vel = Mathf.MoveTowards(_vel, anda ? 300 : 0, dt * 200);
                if (_vel > 0)
                {
                    _giro = (_giro + dt * _vel) % 360;
                    _a.localRotation = Quaternion.Euler(0, _giro, 0);
                    _a.localPosition = new Vector3(0, .75f - .10f * Mathf.Abs(Mathf.Sin(t * .6f)), 0);
                }
                break;
            case Tipo.Ensambladora:
                if (anda)
                    _a.localRotation = Quaternion.Euler(0, -38 + 34 * Mathf.Sin(t * 1.7f), 0);
                break;
            case Tipo.Cinta:
                {
                    if (anda)
                        _giro = (_giro + dt * 1.1f) % .48f;
                    for (int i = 0; i < 4; i++)
                        if (_marcas[i] != null)
                        {
                            var p = _marcas[i].localPosition;
                            p.z = -.88f + i * .48f + _giro;
                            _marcas[i].localPosition = p;
                        }
                    int k = 0;
                    float paso = dt * 1.1f / Motor.LargoCinta;
                    for (int i = 0; i < _bultos.Count && i < A.Lleva.Count; i++, k++)
                    {
                        if (_bultos[i].G == null)
                            continue;
                        var q = _bultos[i].G.transform.localPosition;
                        float en = -1f + 2f * A.Lleva[i].En;
                        q.z = anda && Mathf.Abs(q.z - en) < .7f
                        ? Mathf.MoveTowards(q.z, en, dt * (Mathf.Abs(q.z - en) * 4f + .6f))
                        : en;
                        _bultos[i].G.transform.localPosition = q;
                    }
                    if (A.Lleva.Count != _bultos.Count)
                        Bultos();
                    break;
                }
        }
    }

    /// <summary>Lo que va encima de la cinta: la forma del objeto del juego.</summary>
    private void Bultos()
    {
        if (!Config.Objetos.Value)
        {
            foreach (var b in _bultos)
                if (b.G != null)
                    Destroy(b.G);
            _bultos.Clear();
            return;
        }
        bool igual = _bultos.Count == A.Lleva.Count;
        for (int i = 0; igual && i < _bultos.Count; i++)
            if (_bultos[i].Id != A.Lleva[i].Item)
                igual = false;
        if (igual)
            return;
        var viejos = new List<(int Id, GameObject G)>(_bultos);
        _bultos.Clear();
        foreach (var b in A.Lleva)
        {
            float z = -1f + 2f * b.En;
            int m = -1;
            for (int i = 0; i < viejos.Count; i++)
                if (viejos[i].Id == b.Item
                && viejos[i].G != null
                && (m < 0
                || Mathf.Abs(viejos[i].G.transform.localPosition.z - z) < Mathf.Abs(viejos[m].G.transform.localPosition.z - z)))
                    m = i;
            if (m >= 0)
            {
                _bultos.Add(viejos[m]);
                viejos.RemoveAt(m);
                continue;
            }
            var g = Forma(_ver, b.Item);
            g.transform.localPosition = new Vector3(0, .71f, z);
            _bultos.Add((b.Item, g));
        }
        foreach (var v in viejos)
            if (v.G != null)
                Destroy(v.G);
    }

    internal static GameObject Forma(Transform p, int id)
    {
        float e = id is 78 or 408 or 406 or 409 ? .38f
        : id is 395 or 576 or 577 or 578 ? .45f
        : id == 392 ? .7f
        : id == 652 ? .4f
        : id is 506 or 634 or 403 or 630 or 480 or 481 ? .6f
        : 1f;
        var g = new GameObject("Bulto");
        g.transform.SetParent(p, false);
        DelJuego(g.transform, id, new Vector3(0, .06f, 0), Quaternion.Euler(0, 90, 0), e);
        return g;
    }

    // ---------- luz de verdad: solo unas pocas, las más cercanas, y sin sombras ----------
    private static readonly List<GameObject> _faros = new();
    internal static float Fuerza = 70000f;

    private static void Alumbrar(Vector3 y)
    {
        var l = new List<(float D, Puesta P)>();
        foreach (var p in _cerca)
            if (p.Tipo == Tipo.Reflector && p.A.Anda)
                l.Add(((p.transform.position - y).sqrMagnitude, p));
        l.Sort((a, b) => a.D.CompareTo(b.D));
        int n = Mathf.Min(l.Count, Config.Luces.Value);
        while (_faros.Count < n)
        {
            var g = new GameObject("IngenieriaFaro");
            g.hideFlags = HideFlags.HideAndDontSave;
            var hd = GameObjectExtension.AddHDLight(g, HDLightTypeAndShape.ConeSpot);
            hd.EnableShadows(false);
            hd.SetRange(38f);
            hd.SetSpotAngle(95f, 25f);
            hd.SetIntensity(Fuerza, LightUnit.Candela);
            hd.affectsVolumetric = false;
            g.GetComponent<Light>().color = new Color(1f, .94f, .82f);
            _faros.Add(g);
        }
        for (int i = 0; i < _faros.Count; i++)
        {
            var g = _faros[i];
            if (g == null)
            {
                _faros.RemoveAt(i--);
                continue;
            }
            bool si = i < n;
            if (si)
            {
                var t = l[i].P.transform;
                g.transform.SetPositionAndRotation(t.TransformPoint(new Vector3(0, 3.05f, .30f)), t.rotation * Quaternion.Euler(20, 0, 0));
            }
            if (g.activeSelf != si)
                g.SetActive(si);
        }
    }

    internal static void Olvidar()
    {
        _cerca.Clear();
        foreach (var g in _faros)
            if (g != null)
                Destroy(g);
        _faros.Clear();
    }
}
