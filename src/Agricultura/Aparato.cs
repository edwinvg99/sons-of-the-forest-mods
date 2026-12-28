// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using System;
using System.Collections.Generic;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
namespace Agricultura;
/// <summary>Lo que se construye para el huerto: compostera, bidón, depósito, aspersor, bomba, control de riego, invernadero, silo, secadero, armario de semillas y cosechadora. La construcción la guarda el juego; lo que tiene adentro va con el huerto, y se encuentran por el sitio donde están. Aquí solo se juntan los dos y se muestra cómo está.</summary>
public class Aparato : MonoBehaviour
{
    public Aparato(IntPtr p) : base(p) { }
    internal static readonly List<Aparato> Todos = new();
    private Clase _tipo;
    private Transform _nivel;
    private GameObject _corriente, _agua;
    private float _alto = -9, _prueba, _descansa, _miroAgua;
    private double _hora = -1;
    private bool _habia, _hayRio, _pozoBajo;
    private int _podado = -1;
    internal Parcela P;
    /// <summary>El juego enciende y apaga esta pieza vacía según haya corriente: así lo saben todos los jugadores.</summary>
    internal const string SitioCorriente = "Renderables/Corriente", SitioAgua = "Renderables/TopSpinPivot/Agua", SitioNivel = "Renderables/Nivel", Marca = "AgroTipo_";

    private void OnEnable()
    {
        _tipo = Clase.Compostera;
        for (int i = 1; i <= (int)Clase.Cosechadora; i++)
            if (transform.Find(Marca + i) != null)
                _tipo = (Clase)i;
        _nivel = transform.Find(SitioNivel);
        var c = transform.Find(SitioCorriente);
        _corriente = c != null ? c.gameObject : null;
        c = transform.Find(SitioAgua);
        _agua = c != null ? c.gameObject : null;
        _alto = -9;
        _habia = false;
        _visto = -1;
        if (_tipo == Clase.Cosechadora && _brazo == null)
        {
            _brazo = transform.Find("Renderables/Brazo")?.gameObject.AddComponent<Brazo>();
            if (_brazo != null)
                _brazo.enabled = false;
        }
        if (!Todos.Contains(this))
            Todos.Add(this);
    }

    private void OnDisable()
    {
        Todos.Remove(this);
        if (P != null) _idos[P] = Time.unscaledTime;
        P = null;
    }

    /// <summary>Los que perdieron su construcción en esta partida: si alguien los estaba moviendo, el siguiente de su clase que aparezca es el mismo.</summary>
    private static readonly Dictionary<Parcela, float> _idos = new();

    private static Parcela Mudado(Motor m, Clase c)
    {
        Parcela r = null;
        float d = -1;
        foreach (var (p, t) in _idos) if (p.Tipo == c && t > d && m.PorNum(p.Num) == p && !Hay(p))
        {
            d = t;
            r = p;
        }
        if (r != null)
        {
            _idos.Remove(r);
            _solo.Remove(r);
        }
        return r;
    }

    private Brazo _brazo;
    private int _visto = -1;
    internal Clase Tipo =>
        _tipo;
    internal bool Corriente =>
    _corriente != null && _corriente.activeSelf;
    internal bool Echa =>
    _agua != null && _agua.activeSelf;

    /// <summary>¿Sigue en pie la construcción de estos datos?</summary>
    internal static bool Hay(Parcela p)
    {
        foreach (var a in Todos)
            if (a != null && a.P == p)
                return true;
        return false;
    }

    /// <summary>Cómo está su red eléctrica: si hay de dónde sacar corriente, si el aparato está encendido, cuánta llega y cuánta se pide.</summary>
    internal static (bool Hay, bool Prendido, float Da, float Pide) Red(Parcela p)
    {
        foreach (var a in Todos)
            if (a != null && a.P == p)
            {
                try
                {
                    var d = a.GetComponent<Sons.Electricity.ElectricDevice>();
                    var g = d?.PowerGrid;
                    return g == null || g._powerGenerators == null || g._powerGenerators.Count == 0
                    ? default
                    : (true, d.IsOn, g.CurrentPowerOutput, g.CurrentPowerLoad);
                }
                catch
                {
                    return default;
                }
            }
        return default;
    }

    internal static bool Encendido(Parcela p)
    {
        foreach (var a in Todos)
            if (a != null && a.P == p)
                return a.Corriente;
        return false;
    }

    private static int _turno, _viejo, _maquina;
    private static float _prox, _proxViejo, _proxMaquina;
    private static readonly Dictionary<Parcela, float> _solo = new();

    internal static void Entrar()
    {
        Todos.Clear();
        _solo.Clear();
        _idos.Clear();
        _turno = _viejo = _maquina = 0;
        _prox = _proxViejo = _proxMaquina = 0;
    }

    /// <summary>Cada vez mira uno solo. En la partida del anfitrión, además, hace andar los eléctricos, le hace sitio en el huerto al que no lo tenga, y olvida los datos del que ya no está.</summary>
    internal static void Paso(float t, Motor m, Anfitrion anf)
    {
        if (Todos.Count > 0 && t >= _prox)
        {
            _prox = t + Mathf.Max(.1f, 1f / Todos.Count);
            if (_turno >= Todos.Count)
                _turno = 0;
            var a = Todos[_turno++];
            if (a != null)
                try
                {
                    a.Mirar(t, m, anf);
                }
                catch (Exception ex)
                {
                    _prox = t + 30f;
                    RLog.Warning("[Agro] aparato: " + ex);
                }
        }
        if (anf == null)
            return;
        if (Todos.Count > 0 && t >= _proxMaquina)
        {
            _proxMaquina = t + Mathf.Max(.1f, 1.5f / Todos.Count);
            if (_maquina >= Todos.Count)
                _maquina = 0;
            var a = Todos[_maquina++];
            if (a != null && a.P != null)
                try
                {
                    if (a.Andar(t, m, anf))
                    {
                        _maquina--;
                        _proxMaquina = 0;
                    }
                }
                catch (Exception ex)
                {
                    _proxMaquina = t + 30f;
                    RLog.Warning("[Agro] máquina: " + ex);
                }
        }
        if (t < _proxViejo || m.Parcelas.Count == 0)
            return;
        _proxViejo = t + 1f;
        for (int i = 0; i < 24; i++)
        {
            if (_viejo >= m.Parcelas.Count)
                _viejo = 0;
            var p = m.Parcelas[_viejo++];
            if (p.Tipo == Clase.Bancal)
                continue;
            Vigilar(p, t, anf);
            break;
        }
    }

    // Que un dato no tenga construcción puede ser solo que todavía no cargó: se borra únicamente si pasa un minuto entero con el jugador al lado y sigue sin haber nada.
    private static void Vigilar(Parcela p, float t, Anfitrion anf)
    {
        var y = LocalPlayer.Transform;
        if (Hay(p) || y == null || (y.position - new Vector3(p.X, p.Y, p.Z)).sqrMagnitude > 25f * 25f)
        {
            _solo.Remove(p);
            return;
        }
        if (Comun.Mover.EnMano(Obras.Plano(p.Tipo)))
        {
            _solo[p] = t;
            return;
        }
        if (!_solo.TryGetValue(p, out float d))
        {
            _solo[p] = t;
            return;
        }
        if (t - d < 60f)
            return;
        _solo.Remove(p);
        _idos.Remove(p);
        RLog.Msg($"[Agro] {p.Tipo} desarmado: se olvida lo que tenía");
        anf.Hacer(Que.Quitar, p.Num, 0, null);
    }

    private void Mirar(float t, Motor m, Anfitrion anf)
    {
        if (P != null && m.PorNum(P.Num) != P)
            P = null;
        var c = transform.position;
        if (P == null)
            P = m.AparatoEn(_tipo, c.x, c.y, c.z);
        if (P == null && anf != null && Mudado(m, _tipo) is { } va)
        {
            P = va;
            m.Mudar(va, c.x, c.y, c.z, transform.eulerAngles.y);
            anf.Cambio(va);
            Huerto.Repintar(va);
        }
        if (P == null && anf != null)
        {
            var r = anf.Hacer(Que.Poner, 0, 0, new Parcela { Tipo = _tipo, X = c.x, Y = c.y, Z = c.z, Giro = transform.eulerAngles.y, Labrado = Motor.Golpes });
            if (r.Bien)
                P = m.PorNum(r.Num);
        }
        if (_tipo == Clase.Invernadero
            && _podado != Huerto.Siembra
            && LocalPlayer.Transform != null
            && (LocalPlayer.Transform.position - c).sqrMagnitude < 50f * 50f)
        {
            _podado = Huerto.Siembra;
            Huerto.Pasto(c, 2.6f);
        }
        if (_agua != null)     // el aspersor echa agua mientras riega, y unos segundos al recibir corriente para que se vea que sirve
        {
            bool co = Corriente;
            if (co && !_habia)
                _prueba = t + 8f;
            _habia = co;
            bool echa = co && P != null && P.Como != Marcha.SinAgua && (P.Como == Marcha.Andando || t < _prueba);
            if (_agua.activeSelf != echa)
                _agua.SetActive(echa);
        }
        if (_brazo != null)
        {
            bool mueve = P != null
            && P.Como == Marcha.Andando
            && LocalPlayer.Transform != null
            && (LocalPlayer.Transform.position - c).sqrMagnitude < 60f * 60f;
            if (mueve)
                _brazo.Hasta = t + 6f;
            if (mueve && !_brazo.enabled)
                _brazo.enabled = true;
        }
        Nivel();
        Contenido();
    }

    /// <summary>Lo que se ve de lo guardado: en el silo, un cajón con lo que más hay; en el secadero, las rodajas en sus bandejas. Solo toca el juego si cambió.</summary>
    private void Contenido()
    {
        if (_tipo is not (Clase.Silo or Clase.Secadero))
            return;
        byte cual = 0;
        int mas = 0, f = 17;
        if (P?.Cosas != null)
        {
            if (_tipo == Clase.Silo)
            {
                for (byte i = 1; i <= 9; i++)
                    if (P.Cosas[i] > mas)
                    {
                        mas = P.Cosas[i];
                        cual = i;
                    }
                mas = Mathf.Min(mas, 34);
                f = cual * 100 + mas;
            }
            else
                foreach (var b in P.Cosas)
                    f = f * 251 + b;
        }
        f &= 0x7FFFFFFF;
        if (f == _visto)
            return;
        _visto = f;
        var ver = transform.Find("Renderables");
        if (ver == null)
            return;
        if (_tipo == Clase.Silo)
        {
            var m = ver.Find("Muestra");
            if (m == null) return;
            for (int i = m.childCount - 1; i >= 0; i--)
                Destroy(m.GetChild(i).gameObject);
            var o = cual == 0 ? null : Objetos.De(Objetos.DeCultivo(cual));
            var malla = o == null ? null : Dibujo.Malla(o.Malla);
            if (malla == null || o.Mat == null)
                return;
            var ta = malla.bounds.size;
            float largo = Mathf.Max(ta.x, ta.z);
            int nx = Mathf.Clamp((int)(.76f / (ta.x * .9f)), 1, 6), nz = Mathf.Clamp((int)(.50f / (ta.z * .9f)), 1, 5), pisos = mas > 30 ? 2 : 1, van = 0;
            for (int k = 0; k < pisos; k++)
                for (int x = 0; x < nx; x++)
                    for (int z = 0; z < nz; z++)
                    {
                        if (van >= mas)
                            return;
                        van++;
                        int az = (x * 7 + z * 13 + k * 5) % 9;
                        var g = new GameObject("Fruto");
                        var q = g.transform;
                        q.SetParent(m, false);
                        q.localPosition = new Vector3((x - (nx - 1) / 2f) * .76f / nx, k * Mathf.Min(.09f, ta.y * .7f) - .02f, (z - (nz - 1) / 2f) * .50f / nz);
                        q.localRotation = Quaternion.Euler(0, largo > ta.y * 1.8f ? az * 4 - 16 + (az % 2) * 180 : az * 40, 0);
                        g.AddComponent<MeshFilter>().sharedMesh = malla;
                        g.AddComponent<MeshRenderer>().sharedMaterial = o.Mat;
                    }
            return;
        }
        var que = new List<byte>();
        if (P?.Cosas != null)
            for (byte i = 0; i <= 9; i++)
                for (int k = P.Cosas[i] * (i == 0 ? 1 : Motor.Porciones(i)); k > 0 && que.Count < Motor.CabeSecadero; k--)
                    que.Add(i);     // primero lo seco: queda en la bandeja de arriba
        int n = 0;
        foreach (var b in ver.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!b.name.StartsWith("Tanda"))
                continue;
            n = int.Parse(b.name.Substring(5));
            bool hay = n * 2 < que.Count;
            if (b.gameObject.activeSelf != hay)
                b.gameObject.SetActive(hay);
            if (hay)
                b.sharedMaterial = Dibujo.Rodajas(Colores[que[n * 2]]);
        }
    }

    /// <summary>El color de las rodajas: el 0 es lo ya seco.</summary>
    private static readonly Color[] Colores = { new(.52f, .30f, .15f), new(1f, .82f, .30f), new(.98f, .88f, .62f), new(.95f, .25f, .16f), new(1f, .55f, .16f), Color.white, new(.55f, .22f, .16f), new(1f, .46f, .12f), new(.85f, .12f, .08f), new(.95f, .84f, .92f) };
    private static readonly System.Random _azar = new();

    /// <summary>Solo el anfitrión: el turno de un aparato eléctrico. Verdadero si le quedó trabajo para enseguida.</summary>
    private bool Andar(float t, Motor m, Anfitrion anf)
    {
        switch (_tipo)
        {
            case Clase.Aspersor:
                {
                    bool co = Corriente;
                    if (co && t < _descansa)
                        return false;
                    bool mas = m.Aspersar(P, co, 3, anf.Cambio);
                    _descansa = !mas && P.Como == Marcha.Andando ? t + 20f : 0;
                    return mas;
                }     // cuando riega, sigue echando agua un rato aunque la tierra ya esté mojada
            case Clase.Bomba:
                {
                    double h = Huerto.Hora(), van = _hora < 0 || h < _hora ? 0 : h - _hora;
                    _hora = h;
                    if (t > _miroAgua)
                    {
                        _miroAgua = t + 60f;
                        _hayRio = Huerto.AguaDulce(transform.position);
                    }
                    if (_hayRio || Pozos.Cerca(transform.position) is not { } pozo)
                    {
                        m.Bombear(P, Corriente, _hayRio, van, anf.Cambio);
                        return false;
                    }
                    double da = Pozos.Da(pozo);
                    if (da <= 0)
                        _pozoBajo = true;
                    else if (da >= Pozos.PorTrago)
                        _pozoBajo = false;     // cuando llega a lo que se deja para beber, espera a que suba un trago entero
                    double saco = m.Bombear(P, Corriente, !_pozoBajo, van, anf.Cambio, da);
                    if (saco > 0)
                        Pozos.Sacar(pozo, saco);
                    return false;
                }
            case Clase.Control:
                {
                    var e = Corriente ? Marcha.Listo : Marcha.Apagado;
                    if (P.Como != e)
                    {
                        P.Como = e;
                        anf.Cambio(P);
                    }
                    return false;
                }
            case Clase.Cosechadora:
                {
                    bool co = Corriente;
                    if (co && t < _descansa)
                        return false;
                    m.Recoger(P, co, 1, Huerto.Hora(), _azar, anf.Cambio);
                    _descansa = P.Como == Marcha.Andando ? t + 4f : t + 2f;
                    return false;
                }     // una mata cada pocos segundos, para que se vea trabajar
            default: return false;
        }
    }

    /// <summary>Sube o baja lo de adentro. Solo toca el juego si cambió.</summary>
    internal void Nivel()
    {
        if (_nivel == null)
            return;
        float v = P == null ? 0 : _tipo == Clase.Compostera ? (float)(P.Nutri + P.Materia) : (float)P.Agua;
        v = Mathf.Round(Mathf.Clamp01(v) * 60f) / 60f;
        if (v == _alto)
            return;
        _alto = v;
        bool hay = v > 0;
        if (_nivel.gameObject.activeSelf != hay)
            _nivel.gameObject.SetActive(hay);
        if (!hay)
            return;
        if (_tipo == Clase.Deposito)
        {
            float r = Mathf.Lerp(.548f, .708f, v);
            _nivel.localPosition = new Vector3(0, .18f + .74f * v, 0);
            _nivel.localScale = new Vector3(r, 1f, r);
        }
        else
            _nivel.localPosition = new Vector3(0, _tipo == Clase.Compostera ? .06f + .70f * v : .13f + .78f * v, 0);
    }

    /// <summary>Lo que se le acaba de echar o sacar se ve enseguida.</summary>
    internal static void Tocar(Parcela p)
    {
        foreach (var a in Todos)
            if (a != null && a.P == p)
            {
                a.Nivel();
                a.Contenido();
            }
    }
}
/// <summary>El brazo de la cosechadora gira de mata en mata mientras trabaja. Está apagado el resto del tiempo.</summary>
public class Brazo : MonoBehaviour
{
    public Brazo(IntPtr p) : base(p) { }
    internal float Hasta;
    private float _hacia, _cambia;

    private void Update()
    {
        float t = Time.unscaledTime;
        if (t > Hasta)
        {
            enabled = false;
            return;
        }
        if (t > _cambia)
        {
            _cambia = t + UnityEngine.Random.Range(1.6f, 2.8f);
            _hacia = UnityEngine.Random.Range(-170f, 170f);
        }
        transform.localRotation = Quaternion.RotateTowards(transform.localRotation, Quaternion.Euler(0, _hacia, 0), 95f * Time.deltaTime);
    }
}
