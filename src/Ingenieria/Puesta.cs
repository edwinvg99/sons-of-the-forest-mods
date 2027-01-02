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
    private readonly List<Encima> _bultos = new();
    private List<(Transform T, Vector3 P, Quaternion R)> _patas;
    private int _firma, _union = -1, _color = -1, _visto = -1, _prendida = -1;
    private float _abre, _giro, _vel, _baja = -1;
    private Transform _llave;
    private MeshRenderer _llaveLuz;
    private int _llaveVe = -1;
    internal bool Abierta;
    private bool _volteo;
    private int _vista = -1;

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
            case Tipo.Camara:
            case Tipo.CamaraPared:
            case Tipo.CamaraMini:
                _a = _ver.Find("Cabeza");
                _foco = De("Cabeza/Foco");
                break;
            case Tipo.Interruptor:
            case Tipo.Palanca:
                _a = _ver.Find("Palanca");
                _abre = -1;
                break;
            case Tipo.Boton:
                _a = _ver.Find("Hongo");
                _nivel = new MeshRenderer[5];
                for (int k = 0; k < 5; k++)
                    _nivel[k] = De("Nivel" + k);
                break;
            case Tipo.Compuerta:
                _a = _ver.Find("Lamina");
                _abre = -1;
                _marcas = new Transform[3];
                for (int k = 0; k < 3; k++)
                    _marcas[k] = _ver.Find("Marca" + k);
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
            case Tipo.Farol:
            case Tipo.FarolBajo:
                _luz = De((Tipo == Tipo.Farol ? "street_lamp_01" : "farol_bajo") + "/street_lamp_01_glass");
                _nivel = new[] { De("Bombilla") };
                break;
            case Tipo.Cinta:
            case Tipo.CurvaD:
            case Tipo.CurvaI:
                {
                    int c = Tipo == Tipo.Cinta ? 4 : 3;
                    _marcas = new Transform[c];
                    for (int k = 0; k < c; k++)
                        _marcas[k] = _ver.Find("Marca" + k);
                    break;
                }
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

    internal bool Alumbra =>
        A.Anda && ((A.Elige & 1) != 0 || Planta.Oscuro || A.Grupo > 0 && A.Manda == 1);     // el farol con letra también sirve de aviso de día
    internal static readonly Color[] Tonos = { new(1f, .66f, .34f), new(1f, .93f, .82f), new(.72f, .86f, 1f), new(.28f, .48f, 1f), new(.68f, .36f, 1f), new(.36f, 1f, .50f) };
    private Color Tono =>
    Tonos[Mathf.Min(A.Elige >> 1, Tonos.Length - 1)];
    private Wire _hilo;
    internal Wire Hilo =>
    _hilo != null ? _hilo : _hilo = GetComponent<Wire>();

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
            Inge.M.Repasa();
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
            Velar(y.position);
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
    /// <summary>La torre de luces del que avisa (una por señal, del color de su letra) y la marca de color del que obedece.</summary>
    private float _hunde, _antesN;
    private int _van = -1, _pinta = -1;
    private Transform _torre;
    private MeshRenderer[] _avisos;
    private MeshRenderer _marca;
    private int _firmaT = -1;

    private void Avisos()
    {
        int f = A.Grupo * 4 + A.Manda + 1;
        if (A.DaSeñal)
            foreach (var g in A.Reglas)
                f = f * 31 + (int)g.A * 2 + (g.Cumple ? 1 : 0) + 7;
        if (f == _firmaT)
            return;
        _firmaT = f;
        int n = A.DaSeñal ? A.Reglas.Count : 0;
        if (n != (_avisos?.Length ?? 0))
        {
            if (_torre != null)
                Destroy(_torre.gameObject);
            _torre = null;
            _avisos = null;
            if (n > 0 && Obra.Cajas.TryGetValue(Tipo, out var caja))
            {
                _torre = new GameObject("Torre").transform;
                _torre.SetParent(_ver, false);
                _torre.localPosition = new Vector3(caja.x / 2 + .13f, 0, 0);
                Obra.Disco(_torre, Obra.Oscuro, new Vector3(0, .02f, 0), .16f, .04f);
                Obra.Vara(_torre, Obra.Acero, Vector3.zero, new Vector3(0, 1.16f, 0), .032f);
                Obra.Disco(_torre, Obra.Oscuro, new Vector3(0, 1.17f, 0), .115f, .03f);
                _avisos = new MeshRenderer[n];
                for (int i = 0; i < n; i++)
                {
                    float y = 1.235f + i * .10f;
                    _avisos[i] = Obra.Disco(_torre, Obra.Oscuro, new Vector3(0, y, 0), .10f, .082f).GetComponent<MeshRenderer>();
                    Obra.Disco(_torre, Obra.Oscuro, new Vector3(0, y + .048f, 0), .110f, .014f);
                }
                Obra.Disco(_torre, Obra.Acero, new Vector3(0, 1.20f + n * .10f, 0), .085f, .03f);
                foreach (var r in _torre.GetComponentsInChildren<MeshRenderer>())
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        for (int i = 0; i < n && _avisos != null; i++)
        {
            var c = Ventana.Letra(A.Reglas[i].A - Dest.GrupoA + 1);
            _avisos[i].sharedMaterial = A.Reglas[i].Cumple
            ? Brillo(c, 1.6f)
            : Brillo(new Color(c.r * .10f, c.g * .10f, c.b * .10f));
        }
        if (_llaveLuz == null)
            return;
        if (A.Grupo == 0)
        {
            if (_marca != null)
                Destroy(_marca.gameObject);
            _marca = null;
            return;
        }
        if (_marca == null)
        {
            _marca = Obra.Bloque(_ver, Obra.Oscuro, _llaveLuz.transform.localPosition + new Vector3(0, -.108f, .002f), new Vector3(.058f, .016f, .006f), null, "Marca de grupo").GetComponent<MeshRenderer>();
            _marca.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var m = Ventana.Letra(A.Grupo);
        _marca.sharedMaterial = Brillo(m, A.Manda == 0 ? .35f : 1.8f);
    }

    private GameObject _mejora;
    private bool _mejorada;

    /// <summary>La mejora se ve: la broca del taladro queda azul de diamante, y los demás llevan una chapa con dos tornillos junto al interruptor.</summary>
    private void Mejora()
    {
        if (_mejorada == A.Mejora)
            return;
        _mejorada = A.Mejora;
        if (_mejora != null)
            Destroy(_mejora);
        _mejora = null;
        if (!A.Mejora)
            return;
        if (Tipo == Tipo.Taladro && _a != null)
        {
            _mejora = Obra.Punta(_a);
            return;
        }
        if (_llaveLuz == null)
            return;
        var g = new GameObject("Mejora").transform;
        g.SetParent(_ver, false);
        g.localPosition = _llaveLuz.transform.localPosition + new Vector3(0, .055f, .002f);
        g.localRotation = Quaternion.identity;
        var c = Tipo == Tipo.Bateria ? Obra.Cobre : Obra.Claro;
        Obra.Bloque(g, c, Vector3.zero, new Vector3(.110f, .040f, .008f));
        Obra.Bloque(g, Brillo(new Color(.30f, .55f, 1f), 1.4f), new Vector3(0, 0, .005f), new Vector3(.060f, .010f, .003f));
        for (int i = -1; i < 2; i += 2)
            Pieza(g, "Tornillo", Esfera, Obra.Oscuro, new Vector3(i * .044f, 0, .005f), Quaternion.identity, Vector3.one * .012f);
        foreach (var r in g.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _mejora = g.gameObject;
    }

    private void Pintar()
    {
        Mejora();
        Avisos();
        if (A.EsCamara && _vista != Motor.Vista(A))
        {
            _vista = Motor.Vista(A);
            foreach (var r in _ver.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name is "security_camera_01" or "security_camera_02")
                    r.sharedMaterial = Obra.Pintada(r.name, _vista);
        }
        if (A.EsMando || Tipo == Tipo.Compuerta)
        {
            int l = Tipo == Tipo.Compuerta ? A.Grupo : A.A - Dest.GrupoA + 1;
            bool da = A.Activo;
            int k = l * 2 + (da ? 1 : 0);
            if (k != _pinta)
            {
                if (_pinta < 0 || _pinta / 2 != l)
                {
                    _van = -1;
                    foreach (var r in _ver.GetComponentsInChildren<MeshRenderer>(true))
                        if (r.name == "Color")
                            r.sharedMaterial = l > 0 ? Obra.Pintura(l) : Obra.Acero;
                }
                _pinta = k;
                var co = l > 0 ? Ventana.Letra(l) : new Color(.25f, 1f, .35f);
                var m = da ? Brillo(co, 1.5f) : Brillo(new Color(co.r * .08f, co.g * .08f, co.b * .08f));
                foreach (var n in new[] { "Luz", "Luz2" })
                {
                    var r = De(n);
                    if (r != null)
                        r.sharedMaterial = m;
                }
            }
        }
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
        if (A.EsFarol)
        {
            int on = Alumbra ? 1 + (A.Elige >> 1) : 0;
            if (on != _prendida)
            {
                if (_prendida >= 0 && (on > 0) != (_prendida > 0) && Time.time > _clic)
                {
                    _clic = Time.time + .25f;
                    Inge.Sonar("event:/SotF Events/player sounds/ElectricGrid/Electric_LightSwitch", transform.position + Vector3.up, .35f);
                }
                _prendida = on;
                if (_luz != null)
                    _luz.sharedMaterial = on > 0 ? Brillo(Tono, Vidrio) : Mat("street_lamp_01_glass");
                if (_nivel[0] != null)
                    _nivel[0].sharedMaterial = on > 0
                    ? Brillo(Color.Lerp(Tono, Color.white, .3f), Vidrio * 4)
                    : Brillo(new Color(.30f, .28f, .24f));
            }
            return;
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
        if (_luz != null && !A.EsMando && Tipo != Tipo.Compuerta)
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
        if (A.EsCinta || A.EsMaquina)
        {
            if (_union != Inge.M.Vuelta)
            {
                _union = Inge.M.Vuelta;
                int f = Union.Firma(A);
                if (f != _firma)
                {
                    _firma = f;
                    Union.Hacer(A, transform, _ver, ref _patas);
                    if (Tipo == Tipo.Clasificador)
                        Bocas();
                }
            }
            if (Tipo == Tipo.Clasificador)
            {
                int q = A.Elige;
                for (int k = 0; k < 4; k++)
                    q = q * 31 + A.Para[k].Count;
                if (q != _elegido)
                {
                    _elegido = q;
                    Bocas();
                }
            }
            Bultos();
        }
        else if (A.EsRepisa)
            Repisas();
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

    /// <summary>Las cuatro flechas del clasificador dicen por dónde recibe y por dónde entrega hoy. La boca que no lleva a nada no tiene flecha.</summary>
    private int _elegido = -1;

    private void Bocas()
    {
        bool sola = A.Llegan.Count == 0 && A.EstDe == null;
        for (int k = 0; k < 4; k++)
            if (A.Hacia[k] != null || A.EstA[k] != null || A.DeLado[k] != null)
                sola = false;
        for (int k = 0; k < 4; k++)
        {
            var f = _ver.Find("Marca" + (k == 3 ? 0 : k + 1));
            if (f == null)
                continue;
            bool en = A.Mete(k);
            f.gameObject.SetActive(sola || en || A.Hacia[k] != null || A.EstA[k] != null);
            var (x, z, w) = en
            ? Motor.Camino(A, .13f, 0, (k + 1) % 4)
            : Motor.Camino(Tipo.Clasificador, .87f, k, A.Reves);
            if (!en && k == 3)
            {
                x = 0;
                z = A.Reves ? .52f : -.52f;
                w = A.Reves ? 0 : 180;
            }
            f.localPosition = new Vector3(x, .703f, z);
            f.localRotation = Quaternion.Euler(0, w, 0);
            bool tono = !en && Motor.De_(A, k).Count > 0;
            foreach (var mr in f.GetComponentsInChildren<MeshRenderer>(true))
                mr.sharedMaterial = tono ? Modelos.Brillo(Ventana.Tonos_[k]) : Obra.Ambar;     // del mismo color que su tarjeta en la ventana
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
        if (A.EsMaquina) Rueda(anda, Motor.Largo(Tipo), dt);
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
            case Tipo.Palanca:
                {
                    float a = _abre < 0 ? A.Prende ? 1 : 0 : Mathf.MoveTowards(_abre, A.Prende ? 1 : 0, dt * 4.5f);
                    if (a == _abre)
                        break;
                    if (_abre is 0 or 1)
                        Ruidos.Golpe("desvia", .8f, transform.position + Vector3.up, .8f);
                    if (_abre > 0 && a is 0 or 1 && _abre is not (0 or 1 or -1))
                        Ruidos.Golpe("encaja", .9f, transform.position + Vector3.up, a == 1 ? 1f : .8f);
                    _abre = a;
                    _a.localRotation = Quaternion.Euler(Mathf.Lerp(42, -42, Mathf.SmoothStep(0, 1, a)), 0, 0);
                    break;
                }
            case Tipo.Boton:
                {
                    float a = Mathf.MoveTowards(_abre, A.Prende && t < _hunde ? 1 : A.Prende ? .45f : 0, dt * 9);
                    if (A.Prende && A.Nivel > _antesN + .02f)
                    {
                        _hunde = t + .22f;
                        Ruidos.Golpe("clic", 1f, transform.position + Vector3.up, .75f);
                    }
                    else if (!A.Prende && _antesN > 0)
                        Ruidos.Golpe("clic", .6f, transform.position + Vector3.up, 1.15f);
                    _antesN = A.Prende ? A.Nivel : 0;
                    if (a != _abre)
                    {
                        _abre = a;
                        _a.localPosition = new Vector3(0, 1.01f - .032f * a, 0);
                    }
                    int n = A.Prende ? Mathf.Clamp(Mathf.CeilToInt(A.Nivel * 5), 1, 5) : 0;
                    if (n != _van)
                    {
                        _van = n;
                        var c = Ventana.Letra(A.A - Dest.GrupoA + 1);
                        for (int k = 0; k < 5; k++)
                            if (_nivel[k] != null)
                                _nivel[k].sharedMaterial = k < n ? Brillo(c, 1.5f) : Luz(0);
                    }
                    break;
                }
            case Tipo.Camara:
            case Tipo.CamaraPared:
            case Tipo.CamaraMini:
                if (_a != null)
                    _a.localRotation = Quaternion.Slerp(_a.localRotation, Camaras.Cabeza(A, t), Mathf.Min(1, dt * 5));
                break;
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
                    _a.localRotation = Quaternion.Euler(0, -90 + 30 * Mathf.Sin(t * 1.7f), 0);
                break;
            case Tipo.Cinta:
            case Tipo.CurvaD:
            case Tipo.CurvaI:
            case Tipo.Clasificador:
            case Tipo.Compuerta:
                {
                    if (Tipo == Tipo.Compuerta)
                    {
                        bool si = A.Activo;
                        if (!si)
                            foreach (var b in A.Lleva)
                            {
                                float p = b.En * Motor.Largo(A) / Motor.Largo(Tipo);
                                if (p > Motor.Espera_ + .02f && p < .80f)
                                    si = true;
                            }
                        float a = _abre < 0 ? si ? 1 : 0 : Mathf.MoveTowards(_abre, si ? 1 : 0, dt * (si ? 2.4f : 3.2f));     // si algo va pasando, espera a que termine
                        if (a != _abre)
                        {
                            var o = transform.position + Vector3.up;
                            if (_abre is 0 or 1)
                                Ruidos.Golpe("desvia", .8f, o, si ? .9f : .75f);
                            else if (a == 0 && _abre > 0)
                                Ruidos.Golpe("martillo", .55f, o, .7f);
                            _abre = a;
                            _a.localPosition = new Vector3(0, .705f + .52f * Mathf.SmoothStep(0, 1, a), 0);
                        }
                    }
                    float largo = Motor.Largo(Tipo);
                    if (_marcas != null)
                    {
                        int c = _marcas.Length;
                        if (anda)
                            _giro = (_giro + dt * 1.1f / largo) % (1f / c);
                        for (int i = 0; i < c; i++)
                            if (_marcas[i] != null)
                            {
                                var (x, z, w) = Motor.Camino(Tipo, .04f + (float)i / c * .97f + _giro * .97f, 0, A.Reves);
                                _marcas[i].localPosition = new Vector3(x, .703f, z);
                                if (Tipo != Tipo.Cinta || _volteo != A.Reves)
                                    _marcas[i].localRotation = Quaternion.Euler(0, w, 0);
                            }
                        _volteo = A.Reves;
                    }
                    Rueda(anda, Motor.Largo(A), dt);
                    break;
                }
        }
    }

    private void Rueda(bool anda, float largo, float dt)
    {
        if (A.Lleva.Count != _bultos.Count)
            Bultos();
        for (int i = 0; i < _bultos.Count && i < A.Lleva.Count; i++)
        {
            var b = _bultos[i];
            if (b.G == null)
                continue;
            float en = A.Lleva[i].En;
            float ve = anda && Mathf.Abs(b.En - en) < .5f
            ? Mathf.MoveTowards(b.En, en, dt * (Mathf.Abs(b.En - en) * 4f + .6f / largo))
            : en;
            if (ve == b.En && b.Sal == A.Lleva[i].Sal && !b.Nuevo)
                continue;
            b.En = ve;
            b.Sal = A.Lleva[i].Sal;
            b.Nuevo = false;
            var (x, z, w) = Motor.Camino(A, ve, b.Sal, A.Lleva[i].Por);
            b.G.transform.localPosition = new Vector3(x, .71f, z);
            if (Tipo != Tipo.Cinta && !A.EsMaquina)
                b.G.transform.localRotation = Quaternion.Euler(0, w, 0);
        }
    }

    private sealed class Encima
    {
        internal int Id;
        internal GameObject G;
        internal float En;
        internal byte Sal;
        internal bool Nuevo = true;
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
        var viejos = new List<Encima>(_bultos);
        _bultos.Clear();
        foreach (var b in A.Lleva)
        {
            int m = -1;
            for (int i = 0; i < viejos.Count; i++)
                if (viejos[i].Id == b.Item
                && viejos[i].G != null
                && (m < 0 || Mathf.Abs(viejos[i].En - b.En) < Mathf.Abs(viejos[m].En - b.En)))
                    m = i;
            if (m >= 0)
            {
                _bultos.Add(viejos[m]);
                viejos.RemoveAt(m);
                continue;
            }
            var g = Forma(_ver, b.Item);
            var (x, z, w) = Motor.Camino(A, b.En, b.Sal, b.Por);
            g.transform.localPosition = new Vector3(x, .71f, z);
            g.transform.localRotation = Quaternion.Euler(0, w, 0);
            _bultos.Add(new Encima { Id = b.Item, G = g, En = b.En, Sal = b.Sal });
        }
        foreach (var v in viejos)
            if (v.G != null)
                Destroy(v.G);
    }

    /// <summary>La estantería enseña una muestra de lo que guarda, repartida según cuánto hay de cada cosa. No es un dibujo por objeto.</summary>
    private void Repisas()
    {
        int caben = Motor.Huecos(Tipo), por = caben == 24 ? 6 : caben == 12 ? 4 : 2;
        float alto = Tipo == Tipo.Bodega ? 1.25f : Tipo == Tipo.Estante ? .75f : 1;
        var q = new List<(int Id, int N)>();
        if (Config.Objetos.Value)
            foreach (var b in A.Lleva)
            {
                int k = Mathf.Max(1, Mathf.CeilToInt(b.En * caben - .02f)), n = Mathf.Clamp(1 + (int)(b.En * Motor.Tope(Tipo) / k / 8f), 1, 3);
                for (; k > 0 && q.Count < caben; k--)
                    q.Add((b.Item, n));
            }
        bool igual = q.Count == _bultos.Count;
        for (int i = 0; igual && i < q.Count; i++)
            igual = _bultos[i].Id == q[i].Id && _bultos[i].Sal == q[i].N;
        if (igual)
            return;
        foreach (var b in _bultos)
            if (b.G != null)
                Destroy(b.G);
        _bultos.Clear();
        for (int i = 0; i < q.Count; i++)
        {
            int f = i / por, c = i % por;
            float x = (c / 2 - (por / 2 - 1) / 2f) * .93f + (c % 2 == 0 ? -.215f : .215f);
            var g = Forma(_ver, q[i].Id, .8f);
            Monton(g, q[i].Id, q[i].N);
            g.transform.localPosition = new Vector3(x, f == 3 ? 1.92f * alto + .024f : (.443f + f * .49f) * alto + .012f, 0);
            g.transform.localRotation = Quaternion.Euler(0, 90, 0);
            _bultos.Add(new Encima { Id = q[i].Id, G = g, Sal = (byte)q[i].N });
        }
    }

    /// <summary>Lo pequeño se ve en montoncito: hasta tres, según cuánto haya. Lo grande, uno por hueco.</summary>
    private static void Monton(GameObject g, int id, int n)
    {
        if (n < 2)
            return;
        float m = 0;
        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            var z = r.bounds.size;
            m = Mathf.Max(m, Mathf.Max(z.x, z.z));
        }
        if (m <= 0 || m > .24f)
            return;
        for (int k = 1; k < n; k++)
            DelJuego(g.transform, id, new Vector3(k == 1 ? .13f : -.12f, .048f, k == 1 ? .12f : -.12f), Quaternion.Euler(0, k == 1 ? 125 : 40, 0), .8f);
    }

    internal static GameObject Forma(Transform p, int id, float k = 1)
    {
        float e = id is 78 or 408 or 406 or 409 ? .33f
        : id == 640 ? .5f
        : id is 395 or 576 or 577 or 578 ? .45f
        : id == 392 ? .7f
        : id == 652 ? .4f
        : id is 506 or 634 or 403 or 630 or 480 or 481 ? .6f
        : 1f;
        var g = new GameObject("Bulto");
        g.transform.SetParent(p, false);
        DelJuego(g.transform, id, new Vector3(0, .06f * k, 0), Quaternion.Euler(0, 90, 0), e * k);
        if (!Recetario.SeJunta(id))
            Acomoda(g.transform, id, k);
        return g;
    }

    private static readonly Dictionary<int, (Quaternion R, float E, Vector3 P)> _acomodo = new();

    /// <summary>Armas, herramientas y el trineo no se hicieron para una cinta: lo que queda parado se acuesta, lo largo se achica a 62 cm y todo se apoya abajo. La pieza llega un momento después: se mide la primera vez y se recuerda.</summary>
    private static void Acomoda(Transform g, int id, float k)
    {
        if (g.childCount == 0)
            return;
        var h = g.GetChild(0);
        if (_acomodo.TryGetValue(id, out var x))
        {
            h.localRotation = x.R;
            h.localScale = Vector3.one * (x.E * k);
            h.localPosition = x.P * k;
            return;
        }
        System.Collections.IEnumerator Espera()
        {
            float t = Time.time;
            while (g != null && h != null && g.GetComponentInChildren<MeshFilter>() == null)
            {
                if (Time.time - t > 4)
                    yield break;
                yield return null;
            }
            yield return null;
            if (g == null || h == null)
                yield break;
            if (!_acomodo.ContainsKey(id))
                Medir_(g, h, id, k);
            if (_acomodo.TryGetValue(id, out var y))
            {
                h.localRotation = y.R;
                h.localScale = Vector3.one * (y.E * k);
                h.localPosition = y.P * k;
            }
        }
        Espera().RunCoro();
    }

    private static void Medir_(Transform g, Transform h, int id, float k)
    {
        Bounds Mide()
        {
            bool hay = false;
            Bounds b = default;
            foreach (var f in g.GetComponentsInChildren<MeshFilter>())
            {
                var m = f.sharedMesh;
                if (m == null)
                    continue;
                var q = g.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var c = m.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = q.MultiplyPoint3x4(c.center + Vector3.Scale(c.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (hay)
                        b.Encapsulate(p);
                    else
                    {
                        b = new Bounds(p, Vector3.zero);
                        hay = true;
                    }
                }
            }
            return b;
        }
        var b = Mide();
        if (b.size.y > .2f && b.size.y > Mathf.Max(b.size.x, b.size.z))
        {
            h.localRotation = Quaternion.Euler(90, 0, 0) * h.localRotation;
            b = Mide();
        }
        float l = Mathf.Max(b.size.x, b.size.z), max = .62f * k;
        if (l > max)
        {
            h.localScale *= max / l;
            b = Mide();
        }
        h.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        _acomodo[id] = (h.localRotation, h.localScale.x / k, h.localPosition / k);
    }

    // ---------- luz de verdad: solo unas pocas, las más cercanas, y sin sombras ----------
    private static float _clic;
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

    // los faroles: la misma idea, con luz cálida para todos lados
    private static readonly List<GameObject> _candiles = new();
    internal static float Vela = 6000f, Vidrio = 1.4f;
    internal void Repinta() =>
    _prendida = -1;

    private static void Velar(Vector3 y)
    {
        var l = new List<(float D, Puesta P)>();
        foreach (var p in _cerca)
            if (p.A.EsFarol && p.Alumbra)
                l.Add(((p.transform.position - y).sqrMagnitude, p));
        l.Sort((a, b) => a.D.CompareTo(b.D));
        int n = Mathf.Min(l.Count, Config.Faroles.Value);
        while (_candiles.Count < n)
        {
            var g = new GameObject("IngenieriaVela");
            g.hideFlags = HideFlags.HideAndDontSave;
            var hd = GameObjectExtension.AddHDLight(g, HDLightTypeAndShape.Point);
            hd.EnableShadows(false);
            hd.SetRange(16f);
            hd.SetIntensity(Vela, LightUnit.Candela);
            hd.affectsVolumetric = false;
            g.GetComponent<Light>().color = new Color(1f, .66f, .34f);
            _candiles.Add(g);
        }
        for (int i = 0; i < _candiles.Count; i++)
        {
            var g = _candiles[i];
            if (g == null)
            {
                _candiles.RemoveAt(i--);
                continue;
            }
            bool si = i < n;
            if (si)
            {
                bool a = l[i].P.Tipo == Tipo.Farol;
                g.transform.position = l[i].P.transform.TransformPoint(new Vector3(0, a ? 2.72f : 1.17f, 0));
                g.GetComponent<Light>().color = l[i].P.Tono;
                g.GetComponent<HDAdditionalLightData>().SetIntensity(a ? Vela * 1.5f : Vela * .5f, LightUnit.Candela);
            }
            if (g.activeSelf != si)
                g.SetActive(si);
        }
    }

    internal static void Olvidar()
    {
        _cerca.Clear();
        foreach (var g in _candiles)
            if (g != null)
                Destroy(g);
        _candiles.Clear();
        foreach (var g in _faros)
            if (g != null)
                Destroy(g);
        _faros.Clear();
    }
}
