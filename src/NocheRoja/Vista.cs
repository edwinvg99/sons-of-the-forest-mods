// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que se ve: las tumbas, las fosas, los cofres, el cuadro de la pelea, la vida del jefe, las marcas y los avisos grandes.
using System;
using System.Collections.Generic;
using System.IO;
using Comun;
using RedLoader;
using Sons.Ai.Vail;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
using static Comun.Modelos;
namespace NocheRoja;

public class Pantalla : MonoBehaviour
{
    public Pantalla(IntPtr p) : base(p) { }
#if PRUEBA
    internal static bool Sin;
#endif
    private void OnGUI()
    {
#if PRUEBA
        if (Sin) return;
#endif
        Rotulo.Dibujar();
        if (Event.current.type == EventType.Repaint || Ventana.Abierta && Event.current.type == EventType.MouseDown)
#if PRUEBA
            Comun.Reloj.Mide("panel", Vista.Dibujar);
#else
        Vista.Dibujar();
#endif
    }
}
internal static class Vista
{
    // ---------- las cosas puestas en la isla ----------
    private sealed class Puesto
    {
        internal GameObject G;
        internal Vector3 P;
        internal float Nacio, Sube;
        internal bool Sigue;
    }

    private static readonly Dictionary<(char, int, int), Puesto> _p = new();
    private static Pantalla _pan;
    internal static ushort Rastro;

    internal static void Olvidar()
    {
        _ult.Clear();
        _ultHasta = 0;
        _ultDe = 0;
        foreach (var p in _p.Values)
            if (p.G != null)
                UnityEngine.Object.Destroy(p.G);
        _p.Clear();
        _que = 0;
        _cartel = null;
        _premio = null;
        _suma = _pelea = 0;
        _triunfoHasta = 0;
        SigueAltar = false;
        _mio = null;
        Rastro = 0;
        _marcas.Clear();
        _jefe = 0;
        if (_pan != null)
            _pan.enabled = false;
    }

    private static void Prender(bool si)
    {
        if (_pan == null)
        {
            if (!si)
                return;
            var g = new GameObject("NochePantalla") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(g);
            _pan = g.AddComponent<Pantalla>();
            _pan.useGUILayout = false;
        }
        if (_pan.enabled != si)
            _pan.enabled = si;
    }

    private static float D2(Vector3 y, float x, float z) => (y.x - x) * (y.x - x) + (y.z - z) * (y.z - z);

    private static void Poner_(char c, int a, int b, float x, float z, float ancho, float sube, Func<Vector3, GameObject> hacer, Vector3? fijo = null)
    {
        var y = LocalPlayer.Transform.position;
        float d = D2(y, x, z);
        var k = (c, a, b);
        if (!_p.TryGetValue(k, out var p))
        {
            if (d > (ancho < 1 ? 100f * 100f : 105f * 105f))
                return;
            Modelos_();
            p = new Puesto { P = fijo ?? Juego.Donde(x, z, ancho, c == 'c'), Nacio = Time.unscaledTime, Sube = sube };
            try
            {
                p.G = hacer(p.P);
            }
            catch (Exception ex)
            {
                RLog.Warning($"[Noche] {c}: {ex}");
            }
            _p[k] = p;
            if (p.G != null && sube > 0)
                p.G.transform.position = p.P + Vector3.down * 1.4f;
        }
        else if (d > 150f * 150f)
            return;
        p.Sigue = true;
    }

    internal static void Modelos_()
    {
        Cargar("NocheRoja", "NocheRoja.bin");
        var m = Mat("gothic_statue");
        if (m != null)
        {
            m.SetColor("_BaseColor", new Color(.55f, .53f, .50f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", .12f);
        }
    }

    internal static void Turno(float t)
    {
        var y = LocalPlayer.Transform.position;
        var M = Juego.M;
        foreach (var p in _p.Values)
            p.Sigue = false;
        _marcas.Clear();
        _mio = null;
        float lejos = 1e9f;
        void Mio(Vector3 q, Jefe j)
        {
            float d = (q - y).sqrMagnitude;
            if (d < lejos)
            {
                lejos = d;
                _mio = (q, j);
            }
        }
        int que = 0;
        ushort num = 0;
        float mejor = 3.4f;
        var cam = LocalPlayer.MainCamTr;
        bool Apunta(Vector3 q, ref float m)
        {
            float d = Vector3.Distance(y + Vector3.up * .6f, q);
            if (d >= m || d > 1.7f && Vector3.Angle(cam.forward, q - cam.position) > 42f)
                return false;
            m = d;
            return true;
        }
        foreach (var u in M.Tumbas)
        {
            bool vacia = u.Estado == Estado.Vacia;
            Poner_('t', u.Num, vacia ? 1 : 0, u.X, u.Z, 2.2f, 0, q => Tumba_(u, q, vacia));
            if (u.Num == Rastro)
            {
                if (vacia)
                    Rastro = 0;
                else
                    Marca(new Vector3(u.X, Juego.Alto(u.X, u.Z) + 2.4f, u.Z), Textos.Tumba(u.Calaveras), 1);
            }
            if (u.Estado == Estado.Dormida
            && D2(y, u.X, u.Z) < 400f
            && _p.TryGetValue(('t', u.Num, 0), out var p)
            && Apunta(p.P + Vector3.up * .7f, ref mejor))
            {
                que = 1;
                num = u.Num;
                _cala = u.Calaveras;
            }
        }
        foreach (var b in M.Batallas)
        {
            for (int i = 0; i < b.Fosas.Count; i++)
            {
                var f = b.Fosas[i];
                int j = i;
                Poner_('f', b.Num, i, f.X, f.Z, .7f, b.EsNoche ? 2.2f : 1.4f, q => Fosa(q, b.Num * 31 + j));
            }
            float d = Mathf.Sqrt(D2(y, b.X, b.Z));
            if (d > 45f && (b.EsNoche || d < 200f))
                Marca(new Vector3(b.X, Juego.Alto(b.X, b.Z) + 3f, b.Z), b.EsNoche ? T("Noche roja", "Blood moon") : Textos.Tumba(b.Nivel), 2);
        }
        foreach (var c in M.Cofres)
        {
            if (Encantos.Abierto(c))
                continue;
            bool fijo = !float.IsNaN(c.Y);
            float cx = c.X + (fijo ? 0 : 2.3f), cz = c.Z + (fijo ? 0 : 1.2f), cy = fijo ? c.Y : Juego.Alto(c.X, c.Z);
            Poner_('c', c.Num, 0, cx, cz, .9f, .9f, q => Cofre_(c, q), fijo ? new Vector3(cx, cy, cz) : null);
            if (!_p.TryGetValue(('c', c.Num, 0), out var p))
            {
                Marca(new Vector3(cx, cy + 1.5f, cz), T("Cofre", "Chest"), 0);
                Mio(new Vector3(cx, cy, cz), c.Jefe);
                continue;
            }
            Mio(p.P, c.Jefe);
            Marca(p.P + Vector3.up * 1.3f, T("Cofre", "Chest"), 0);
            if (Apunta(p.P + Vector3.up * .4f, ref mejor))
            {
                que = 2;
                num = c.Num;
            }
        }
        if (SigueAltar)
        {
            Vector3? q = Altar_(y, out float da);
            if (q == null || da < 4f)
                SigueAltar = false;
            else
                Marca(q.Value + Vector3.up * 1.6f, T("Altar de sangre", "Blood altar"), 1);
        }
        List<(char, int, int)> fuera = null;
        foreach (var k in _p)
            if (!k.Value.Sigue)
                (fuera ??= new()).Add(k.Key);
        if (fuera != null)
            foreach (var k in fuera)
            {
                if (_p[k].G != null)
                    UnityEngine.Object.Destroy(_p[k].G);
                _p.Remove(k);
            }
        if (que == 0 && Altar.Cerca())
            que = 3;
        if (que != _que || num != _num)
        {
            _que = que;
            _num = num;
            _lleva = 0;
        }
        if (_jefe != 0 && t > _jefeHasta)
            _jefe = 0;
        Prender(Ventana.Abierta
            || _que != 0
            || M.Batallas.Count > 0 && Config.Panel.Value
            || _marcas.Count > 0 && Config.Marcas.Value
            || _cartel != null
            || _premio != null
            || t < _sumaHasta
            || Zonas.Destello > 0
            || Zonas.Hay
            || t < _ultHasta && Config.Ultimos.Value
            || t < _triunfoHasta
            || _jefe != 0);
    }

    /// <summary>El cofre sin abrir más cercano, para decir a cuánto está.</summary>
    private static (Vector3 P, Jefe J)? _mio;
    internal static bool SigueAltar;

    internal static Vector3? Altar_(Vector3 y, out float d)
    {
        Vector3? m = null;
        d = 1e9f;
        foreach (var a in Juego.Altares.L)
        {
            float q = Vector3.Distance(new Vector3(a.x, a.y, a.z), y);
            if (q < d)
            {
                d = q;
                m = new Vector3(a.x, a.y, a.z);
            }
        }
        return m;
    }

    private static void Solido(GameObject g, string cual)
    {
        var c = Caja(cual);
        var b = g.AddComponent<BoxCollider>();
        b.center = c.center;
        b.size = c.size;
    }

    private static GameObject Con(Transform t, string cual, Vector3 p, float giro = 0, float e = 1f, bool solido = false, Vector3? incl = null)
    {
        var g = Poner(t, cual, p, Quaternion.Euler(incl?.x ?? 0, giro, incl?.z ?? 0), e);
        if (solido)
            Solido(g, cual);
        return g;
    }

    private static GameObject Raiz(string n, Vector3 p, float giro)
    {
        var g = new GameObject(n);
        g.transform.position = p;
        g.transform.rotation = Quaternion.Euler(0, giro, 0);
        return g;
    }

    private static void Vela(Transform t, Vector3 p, bool arde)
    {
        Con(t, "vela", p, p.x * 90);
        if (!arde)
            return;
        Pieza(t, "Llama", Esfera, Brillo(new Color(1f, .22f, .06f), 5f), p + Vector3.up * .345f, Quaternion.identity, new Vector3(.022f, .055f, .022f));
        Pieza(t, "Halo", Cuadro, Zonas.Suma(new Color(1f, .16f, .05f), .35f, 2), p + Vector3.up * .34f, Quaternion.identity, Vector3.one * .7f).AddComponent<Mira>();
    }

    /// <summary>Cuatro formas; las calaveras de encima dicen lo dura que es.</summary>
    private static GameObject Tumba_(Tumba u, Vector3 p, bool vacia)
    {
        var g = Raiz("NocheTumba", p, u.Num * 57 % 360);
        var t = g.transform;
        float so = .12f;
        Vector3 cal;
        switch (u.Estilo)
        {
            case 0:
                Con(t, "lapida0", new Vector3(0, -.06f, 1.15f), 0, 1.15f, true);
                Con(t, "monte0", new Vector3(0, -.04f, 0));
                for (int i = -1; i < 2; i += 2)
                {
                    Con(t, "cerca", new Vector3(i * 1.35f, -.1f, .1f), 90, 1f, true);
                }
                Con(t, "cruz0", new Vector3(-1.1f, -.12f, 1.5f), 12, .8f, false, new Vector3(6, 0, 9));
                if (vacia)
                    Con(t, "ataud", new Vector3(0, .05f, 0), 0, .9f);
                cal = new Vector3(0, .22f, .62f);
                break;
            case 1:
                Con(t, "cruz2", new Vector3(0, -.15f, 1.35f), 0, 1f, true, new Vector3(-4, 0, 5));
                Con(t, vacia ? "ataud" : "ataudc", new Vector3(0, .02f, 0), 0, 1f, true, new Vector3(3, 0, 0));
                Con(t, "monte1", new Vector3(1.25f, -.05f, .1f), 90, .8f);
                Con(t, "cruz1", new Vector3(-1.5f, -.15f, .5f), 25, .75f, false, new Vector3(9, 0, -12));
                cal = new Vector3(0, .46f, .2f);
                break;
            case 2:
                Con(t, "sarcofago", new Vector3(0, -.08f, 0), 0, .9f, true);
                Con(t, "obelisco", new Vector3(0, -.1f, 2.1f), 0, 1f, true);
                Con(t, "lapida1", new Vector3(1.7f, -.1f, 1.2f), -20, .9f, true, new Vector3(5, 0, 7));
                Con(t, "lapida1", new Vector3(-1.8f, -.1f, 1.0f), 24, .85f, true, new Vector3(-7, 0, -4));
                cal = new Vector3(0, .99f, 0);
                break;
            default:
                Con(t, "estatua", new Vector3(0, -.05f, 1.55f), 180, 1.1f, true);
                Con(t, "losa", new Vector3(0, .0f, 0), 0, 1.5f, true);
                for (int i = -1; i < 2; i += 2)
                    Con(t, i < 0 ? "lapida0" : "lapida1", new Vector3(i * 1.55f, -.12f, .8f), i * -18, .85f, true, new Vector3(4, 0, i * 5));
                cal = new Vector3(0, .16f, .1f);
                break;
        }
        for (int i = 0; i < u.Calaveras; i++)
            Con(t, "calavera", cal + Vector3.right * ((i - (u.Calaveras - 1) / 2f) * .30f), 180 + (i - 1) * 14, 1f);
        for (int i = 0; i < 2 + u.Calaveras; i++)
        {
            float a = (i + .5f) / (2 + u.Calaveras) * Mathf.PI;
            var q = new Vector3(Mathf.Cos(a) * 1.25f, 0, -.9f - Mathf.Sin(a) * .55f);
            q.y = Juego.Alto((t.rotation * q + p).x, (t.rotation * q + p).z) - p.y;
            Vela(t, q, !vacia);
        }
        _ = so;
        return g;
    }

    private static GameObject Fosa(Vector3 p, int s)
    {
        var g = Raiz("NocheFosa", p, s * 73 % 360);
        var t = g.transform;
        Con(t, "monte" + (s & 1), new Vector3(0, -.05f, 0), 0, .95f);
        string[] l = { "lapida0", "cruz0", "lapida1", "cruz1" };
        Con(t, l[s / 2 % 4], new Vector3(0, -.12f, .95f), 0, .9f, true, new Vector3(s % 7 - 3, 0, s % 11 - 5));
        return g;
    }

    private static GameObject Cofre_(Cofre c, Vector3 p)
    {
        var g = Raiz("NocheCofre", p, c.Num * 41 % 360);
        var t = g.transform;
        Con(t, "cofre", Vector3.zero, 0, 1.1f, true);
        var col = c.Clase == 0 ? new Color(1f, .20f, .08f)
        : c.Clase == 3 ? new Color(1f, .62f, .15f)
        : new Color(.95f, .80f, .45f);
        Pieza(t, "Halo", Cuadro, Zonas.Suma(col, .30f, 2), new Vector3(0, .5f, 0), Quaternion.identity, Vector3.one * 2.6f).AddComponent<Mira>();
        for (int i = 0; i < 2; i++)
            Pieza(t, "Haz", Cuadro, Zonas.Suma(col, HazLuz, 2), new Vector3(0, .4f, 0), Quaternion.Euler(0, i * 90, 0), new Vector3(1.5f, 26f, 1f)).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    internal static float HazLuz = .5f;

    // ---------- cada cuadro ----------
    private static int _que;
    private static ushort _num;
    private static byte _cala;
    private static float _lleva;
    private static bool _espera;
    internal static bool Forzar;
    private static float Dura =>
    _que == 1 ? 3f : _que == 2 ? .9f : 0f;

    internal static void Paso(float t)
    {
        Aura();
        foreach (var p in _p.Values)
            if (p.Sube > 0 && p.G != null)
            {
                float a = (t - p.Nacio) / p.Sube;
                if (a >= 1)
                {
                    p.Sube = 0;
                    p.G.transform.position = p.P;
                }
                else
                    p.G.transform.position = p.P + Vector3.down * 1.4f * (1 - Mathf.SmoothStep(0, 1, a));
            }
        if (_cartel != null && t > _cartelHasta)
            _cartel = null;
        if (_premio != null && t > _premioHasta)
            _premio = null;
        if (_que is 0 or 3 || Ventana.Abierta)
        {
            _lleva = 0;
            return;
        }
        if (!_espera
            && (Forzar || Input.GetKey(Config.TeclaUsar.Value) && Cursor.lockState == CursorLockMode.Locked))
        {
            _lleva += Time.deltaTime;
            if (_lleva < Dura)
                return;
            _lleva = 0;
            if (_que == 1)
            {
                _espera = true;
                Juego.Pedir(Pide.Profanar, _num, r =>
                {
                    _espera = false;
                    if (r == null)
                        Juego.Avisar(Juego.M.Batallas.Count >= Motor.MaxBatallas
        ? T("Ya hay demasiadas peleas a la vez.", "Too many fights at once already.")
        : T("No se pudo profanar.", "It could not be defiled."));
                });
            }
            else
            {
                var c = Juego.M.Cofres.Find(x => x.Num == _num);
                if (c != null)
                    Encantos.Abrir(c);
                _que = 0;
            }
        }
        else
            _lleva = Mathf.Max(0, _lleva - Time.deltaTime * 3f);
    }

    // ---------- lo que se anuncia ----------
    internal static void Suceso_(Suceso s, Jefe j, int oleadas, Vector3 p, ushort tumba, int d)
    {
        var y = LocalPlayer.Transform;
        if (y == null || !Juego.Activo)
            return;
        p.y = Juego.Alto(p.x, p.z);
        float l = Vector3.Distance(p, y.position);
        bool noche = tumba == 0, cerca = l < 170f;
        if (!noche && !cerca)
            return;
        Terror.Suceso_(s, p);
        if (s is Suceso.Empieza or Suceso.TumbaAbre)
        {
            _pelea = 0;
            _triunfoHasta = 0;
        }
        var lado = y.position + new Vector3(30, 8, 20);
        switch (s)
        {
            case Suceso.Aviso:
                Cartel(T("Esta noche hay luna roja", "Tonight is a blood moon"), T("Prepara la base: al caer la noche saldrán de sus tumbas.", "Get your base ready: at nightfall they will rise from their graves."), true);
                Juego.SonarLejos(Sonidos.Lejos, lado, .8f);
                break;
            case Suceso.Atardecer:
                Cartel(T("El cielo se está poniendo rojo", "The sky is turning red"), T("Falta poco. Reúnanse y carguen las armas.", "Not long now. Gather up and load your weapons."), true);
                Juego.SonarLejos(Sonidos.Lejos, lado, 1f);
                break;
            case Suceso.Empieza:
                Cartel((Comun.Idioma.Chino ? $"第 {d} 次血月" : T($"Noche roja {d}", $"Blood moon {d}")), (Comun.Idioma.Chino
                ? $"共 {oleadas} 波。最后一波会出现{Textos.De(j)}。"
                : T($"{oleadas} oleadas. En la última viene {Textos.De(j)}.", $"{oleadas} waves. {Textos.De(j)} comes in the last one.")), true);
                Juego.SonarLejos(Sonidos.Trueno, lado, 1f);
                Juego.SonarLejos(Sonidos.Grito, p + Vector3.right * 30, 1f);
                break;
            case Suceso.Oleada:
                Cartel((Comun.Idioma.Chino
                ? $"第 {d} / {oleadas} 波"
                : T($"Oleada {d} de {oleadas}", $"Wave {d} of {oleadas}")), noche
                ? T("Salen de las tumbas", "They rise from the graves")
                : T("La tierra se mueve", "The ground is moving"), true, 3f);
                if (d > 1)
                    Juego.SonarLejos(Sonidos.Grito, p, .8f);
                break;
            case Suceso.SaleJefe:
                Cartel(Textos.De(j), Textos.Poder(j), true, 7f);
                break;
            case Suceso.CaeJefe:
                Cartel((Comun.Idioma.Chino
                ? $"{Textos.De((Jefe)d)}倒下了"
                : T($"{Textos.De((Jefe)d)} cayó", $"{Textos.De((Jefe)d)} is down")), (Comun.Idioma.Chino
                ? $"{Textos.Reliquia((Jefe)d)}：会在宝箱中。解决剩下的敌人。"
                : T($"{Textos.Reliquia((Jefe)d)}: estará en el cofre. Acaben con los que quedan.", $"{Textos.Reliquia((Jefe)d)}: it will be in the chest. Finish off the rest.")), false, 6f);
                break;
            case Suceso.Ganada:
                Triunfo((Comun.Idioma.Chino
                ? $"熬过了第 {d} 次血月！"
                : T($"¡Noche roja {d} superada!", $"Blood moon {d} survived!")), j, true);
                break;
            case Suceso.Amanecio:
                Cartel(T("Amaneció", "Dawn has come"), T("La luz los consume, pero no hay cofre.", "The light burns them away, but there is no chest."), true);
                break;
            case Suceso.TumbaAbre:
                Cartel(Textos.Tumba(d), (Comun.Idioma.Chino
                ? $"共 {oleadas} 波。不要走远：离开后坟墓会关闭。"
                : T($"{oleadas} oleadas. No se alejen: si se van, se cierra.", $"{oleadas} waves. Stay close: it closes if you leave.")), true);
                Juego.SonarLejos(Sonidos.Grito, p + Vector3.right * 20, 1f);
                break;
            case Suceso.TumbaGanada:
                Triunfo(T("¡La tumba es suya!", "The grave is yours!"), j, false);
                break;
            case Suceso.TumbaPierde:
                Cartel(T("La tumba se cerró", "The grave has closed"), T("Pueden volver a intentarlo.", "You can try again."), true);
                break;
        }
    }

    // ---------- el resultado ----------
    private static string _triunfo;
    private static Jefe _triunfoJefe;
    private static bool _triunfoNoche;
    private static float _triunfoHasta, _triunfoNace;
    private static int _pelea;

    private static void Triunfo(string s, Jefe j, bool noche)
    {
        _triunfo = s;
        _triunfoJefe = j;
        _triunfoNoche = noche;
        _triunfoNace = Time.unscaledTime;
        _triunfoHasta = _triunfoNace + 16f;
        _cartel = null;
        var y = LocalPlayer.Transform.position;
        Juego.Sonar(Sonidos.Logro, y, 1f);
        if (noche)
            Musica.Golpe("golpe4", .8f);
    }

    private static void Resultado(float an, float al, float t)
    {
        float a = Mathf.Clamp01(Mathf.Min((t - _triunfoNace) * 3f, _triunfoHasta - t)), w = 620, x = an / 2 - w / 2, y = al * .16f;
        Color K(Color c)
        {
            c.a *= a;
            return c;
        }
        bool jefe = _triunfoJefe != 0;
        int n = 1 + (jefe ? 1 : 0) + (_triunfoNoche && Juego.M.Proxima >= 0 ? 1 : 0);
        Caja(new Rect(x, y, w, 196), Capa(.88f * a));
        Caja(new Rect(x, y, w, 3), K(Oro));
        DiS(new Rect(x, y + 14, w, 40), _triunfo, Grande, K(Oro));
        float c0 = x + 20, cw = (w - 40 - (n - 1) * 10) / n;
        void Dato(string ic, Color col, string s, string s2)
        {
            Caja(new Rect(c0, y + 64, cw, 56), new Color(1, 1, 1, .06f * a));
            Icono(new Rect(c0 + 10, y + 74, 36, 36), Tex(ic, false), K(col));
            Di(new Rect(c0 + 56, y + 70, cw - 60, 24), s, Lienzo.Nombre, K(Color.white));
            Di(new Rect(c0 + 56, y + 94, cw - 60, 18), s2, Menor, K(Claro));
            c0 += cw + 10;
        }
        Dato("ic_alma", new Color(1f, .45f, .38f), (Comun.Idioma.Chino ? $"+{_pelea} 灵魂" : T($"+{_pelea} almas", $"+{_pelea} souls")), T("ganadas en esta pelea", "earned in this fight"));
        if (jefe)
            Dato("ic_jefe", Textos.Color_((byte)_triunfoJefe), Textos.De(_triunfoJefe), T("jefe vencido", "boss defeated"));
        if (_triunfoNoche && Juego.M.Proxima >= 0)
            Dato("ic_luna", Sangre, (Comun.Idioma.Chino
            ? $"{Math.Max(1, Juego.Faltan)} 个夜晚后"
            : T($"En {Math.Max(1, Juego.Faltan)} noches", $"In {Math.Max(1, Juego.Faltan)} nights")), T("vuelve la luna roja", "the red moon returns"));
        if (_mio is not { } m)
        {
            Di(new Rect(x, y + 134, w, 44), T("Ya abriste tu cofre.", "You already opened your chest."), Centro, K(Claro));
            return;
        }
        string que = m.J != 0
        ? (Comun.Idioma.Chino
        ? $"里面有{Textos.Reliquia(m.J)}圣物、灵魂、弹药等。"
        : T($"Trae la reliquia {Textos.Reliquia(m.J)}, almas, munición y más.", $"It holds the {Textos.Reliquia(m.J)} relic, souls, ammo and more."))
        : T("Trae almas, munición y más.", "It holds souls, ammo and more.");
        Icono(new Rect(x + 28, y + 136, 42, 42), Tex("ic_cofre", false), K(Oro));
        Di(new Rect(x + 86, y + 132, w - 100, 26), (Comun.Idioma.Chino
        ? $"你的宝箱在 {Textos.Metros(Vector3.Distance(m.P, LocalPlayer.Transform.position))} 外：按 {Comun.Manual.Tecla(Config.TeclaUsar.Value)} 打开"
        : T($"Tu cofre está a {Textos.Metros(Vector3.Distance(m.P, LocalPlayer.Transform.position))}: ábrelo con la {Comun.Manual.Tecla(Config.TeclaUsar.Value)}", $"Your chest is {Textos.Metros(Vector3.Distance(m.P, LocalPlayer.Transform.position))} away: open it with {Comun.Manual.Tecla(Config.TeclaUsar.Value)}")), Lienzo.Nombre, K(Color.white));
        Di(new Rect(x + 86, y + 158, w - 100, 20), que, Texto, K(Claro));
    }

    // ---------- el daño del suelo ----------
    private static Texture2D _borde;
    private static readonly List<(Vector3 P, Clase C, float R)> _peligros = new();
    private static string Zona_(Clase c) =>
    c switch { Clase.Veneno => T("Veneno", "Poison"), Clase.Fuego => T("Fuego", "Fire"), Clase.Rayo => T("Rayo", "Lightning"), _ => T("Golpe", "Slam") };

    private static void Peligro(float an, float al, float k)
    {
        if (Zonas.Golpe > 0)
        {
            if (_borde == null)
            {
                const int L = 64;
                var d = new Color32[L * L];
                for (int j = 0; j < L; j++)
                    for (int i = 0; i < L; i++)
                    {
                        float u = (i + .5f) / L * 2 - 1, v = (j + .5f) / L * 2 - 1;
                        d[j * L + i] = new Color32(255, 255, 255, (byte)(255 * Mathf.SmoothStep(0, 1, Mathf.Clamp01((Mathf.Sqrt(u * u * u * u + v * v * v * v) - .45f) / .75f))));
                    }
                _borde = new Texture2D(L, L, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                _borde.SetPixels32(d);
                _borde.Apply(false, true);
            }
            GUI.color = new Color(.95f, .03f, .02f, Zonas.Golpe * .95f);
            GUI.DrawTexture(new Rect(0, 0, an, al), _borde);
            GUI.color = Color.white;
        }
        if (!Zonas.Hay)
            return;
        float pulso = .75f + .25f * Mathf.Sin(Time.unscaledTime * 11f), ocupa = 0;
        if (Zonas.Dentro != 0)
        {
            string s = Zonas.Ya
            ? (Comun.Idioma.Chino
            ? $"{Zona_(Zonas.Dentro)}！快离开那里"
            : T($"¡{Zona_(Zonas.Dentro)}! Sal de ahí", $"{Zona_(Zonas.Dentro)}! Get out of there"))
            : (Comun.Idioma.Chino
            ? $"离开圆圈！即将来袭：{Zona_(Zonas.Dentro)}"
            : T($"¡Sal del círculo! Viene: {Zona_(Zonas.Dentro).ToLower()}", $"Get out of the circle! Incoming: {Zona_(Zonas.Dentro).ToLower()}"));
            float w = Lienzo.Nombre.CalcSize(new GUIContent(s)).x + 74, x = an / 2 - w / 2, y = al * .70f;
            ocupa = w / 2 + 46;
            Caja(new Rect(x, y, w, 44), new Color(.30f, .01f, .01f, .86f));
            Caja(new Rect(x, y, w, 3), new Color(1f, .12f, .08f, pulso));
            Caja(new Rect(x, y + 41, w, 3), new Color(1f, .12f, .08f, pulso));
            Icono(new Rect(x + 12, y + 7, 30, 30), Tex("ic_calavera", false), new Color(1f, .25f, .2f, pulso));
            Di(new Rect(x + 54, y + 6, w - 58, 32), s, Lienzo.Nombre, Color.white);
        }
        Zonas.Peligros(_peligros);
        var cam = LocalPlayer.MainCam;
        var yo = LocalPlayer.Transform.position;
        foreach (var (p, c, r) in _peligros)
        {
            float d = Vector3.Distance(p, yo);
            if (d < r || d > 45f)
                continue;
            var v = cam.WorldToScreenPoint(p + Vector3.up * 1.1f);
            if (v.z < .5f)
                continue;
            float e = Mathf.Clamp(300f / v.z, 20f, 44f), x = v.x / k, z = (Screen.height - v.y) / k;
            if (Mathf.Abs(x - an / 2) < ocupa && Mathf.Abs(z - al * .70f - 22) < 62)
                continue;
            Redonda(new Rect(x - 40, z - e / 2 - 6, 80, e + 28), new Color(.20f, .01f, .01f, .78f));
            Icono(new Rect(x - e / 2, z - e / 2, e, e), Tex("ic_calavera", false), new Color(1f, .30f, .24f, pulso));
            DiS(new Rect(x - 80, z + e / 2, 160, 18), Zona_(c), MenorC, Color.white);
        }
    }

    private static byte _jefe;
    private static ulong _jefeId;
    private static float _jefeVida, _jefeHasta;
    private static ushort _jefeDe;
    internal static ulong JefeId =>
    _jefeId;
    internal static bool JefeVivo(ushort batalla) =>
    _jefe != 0 && _jefeDe == batalla && Time.unscaledTime < _jefeHasta;
    private static VailActor _jefeA;
    private static float _proxAura;
    private static ulong _jefeAId;

    private static void Aura()
    {
        float t = Time.unscaledTime;
        if (t > _jefeHasta || t < _proxAura || Time.timeScale <= 0)
            return;
        _proxAura = t + .11f;
        if (_jefeA == null || _jefeAId != _jefeId)
        {
            _jefeA = Tropas.PorRed(_jefeId);
            _jefeAId = _jefeId;
            if (_jefeA == null)
            {
                _proxAura = t + 1f;
                return;
            }
        }
        if (_jefeA._isDead)
            return;
        var p = _jefeA.transform.position;
        if ((p - LocalPlayer.Transform.position).sqrMagnitude < 70f * 70f)
            Zonas.Aura(p, Textos.Color_(_jefe));
    }

    internal static void JefeRapido(byte[] b)
    {
        var r = new BinaryReader(new MemoryStream(b));
        byte j = r.ReadByte();
        if (j == 200)
        {
            Ultimos(b);
            return;
        }
        ushort n = r.ReadUInt16();
        ulong id = r.ReadUInt64();
        float v = r.ReadUInt16() / 60000f;
        if (!Juego.Activo)
            return;
        var a = Juego.M.Batallas.Find(x => x.Num == n);
        if (a == null
        || LocalPlayer.Transform == null
        || D2(LocalPlayer.Transform.position, a.X, a.Z) > 170f * 170f)
            return;
        _jefe = j;
        _jefeDe = n;
        _jefeId = id;
        _jefeVida = v;
        _jefeHasta = Time.unscaledTime + 2f;
    }

    // ---------- pantalla ----------
    private static readonly List<(Vector3 P, string S, int C)> _marcas = new();

    private static void Marca(Vector3 p, string s, int c)
    {
        if (_marcas.Count < 9)
            _marcas.Add((p, s, c));
    }

    private static string _cartel, _cartel2;
    private static bool _malo, _fallo;
    private static float _cartelHasta, _cartelDura, _premioHasta, _sumaHasta;
    private static int _suma;
    private static List<(Texture T, string S, Color C)> _premio;

    internal static void Cartel(string a, string b, bool malo = false, float dura = 5f)
    {
        _cartel = a;
        _cartel2 = b;
        _malo = malo;
        _cartelDura = dura;
        _cartelHasta = Time.unscaledTime + dura;
    }

    internal static void Suma(int n)
    {
        float t = Time.unscaledTime;
        _pelea += n;
        _suma = t < _sumaHasta ? _suma + n : n;
        _sumaHasta = t + 3f;
    }

    internal static void Premio(List<Cosita> l, int almas, Jefe j)
    {
        _premio = new();
        foreach (var c in l)
            _premio.Add((Ventana.Icon(c.Id) ?? Tex("ic_cofre", false), $"{Textos.Cosa(c.Id)} x{c.N}", Color.white));
        _premio.Add((Tex("ic_alma", false), (Comun.Idioma.Chino ? $"{almas} 灵魂" : T($"{almas} almas", $"{almas} souls")), new Color(1f, .45f, .38f)));
        if (j != 0)
            _premio.Add((Tex("ic_r" + (byte)j, false), (Comun.Idioma.Chino
            ? $"圣物：{Textos.Reliquia(j)}"
            : T($"Reliquia: {Textos.Reliquia(j)}", $"Relic: {Textos.Reliquia(j)}")), Textos.Color_((byte)j)));
        _premioPie = j == 0 ? null
        : Juego.Altares.L.Count == 0 ? (Comun.Idioma.Chino
        ? $"{Textos.Reliquia(j)}：建造鲜血祭坛，为武器附上{Textos.De(Motor.De(j))}。"
        : T($"{Textos.Reliquia(j)}: construye un altar de sangre para encantar un arma con {Textos.De(Motor.De(j)).ToLower()}.", $"{Textos.Reliquia(j)}: build a blood altar to enchant a weapon with {Textos.De(Motor.De(j)).ToLower()}."))
        : (Comun.Idioma.Chino
        ? $"{Textos.Reliquia(j)}：带到你的鲜血祭坛，为武器附上{Textos.De(Motor.De(j))}。"
        : T($"{Textos.Reliquia(j)}: llévala a tu altar de sangre para encantar un arma con {Textos.De(Motor.De(j)).ToLower()}.", $"{Textos.Reliquia(j)}: take it to your blood altar to enchant a weapon with {Textos.De(Motor.De(j)).ToLower()}."));
        _premioHasta = Time.unscaledTime + 14f;
        _triunfoHasta = 0;
    }

    private static string _premioPie;
    internal static readonly Color Sangre = new(.93f, .24f, .20f), Hueso = new(.90f, .86f, .78f);
    private static Color Capa(float a) =>
    new(.055f, .025f, .022f, a);

    internal static void Dibujar()
    {
        if (LocalPlayer.Transform == null || LocalPlayer.MainCam == null)
            return;
        Estilos();
        float k = Escala(out float an, out float al);
        try
        {
            if (Ventana.Abierta)
            {
                Ventana.Dibujar(an, al);
                return;
            }
            if (Event.current.type != EventType.Repaint)
                return;
            if (Zonas.Destello > 0)
                Caja(new Rect(0, 0, an, al), new Color(.75f, .85f, 1f, Zonas.Destello * .28f));
            if (!Comun.EnPantalla.Si
            || LocalPlayer.IsInInventory
            || Comun.Escena.Hay
            || Cursor.lockState != CursorLockMode.Locked)
                return;
            float t = Time.unscaledTime;
            if (Config.Marcas.Value)
            {
                var cam = LocalPlayer.MainCam;
                var y = LocalPlayer.Transform.position;
                foreach (var (p, s, c) in _marcas)
                {
                    float d = Vector3.Distance(p, y);
                    if (d < 4f)
                        continue;
                    var v = cam.WorldToScreenPoint(p);
                    if (v.z < .1f)
                        continue;
                    float x = v.x / k, z = (Screen.height - v.y) / k;
                    if (x < 0 || x > an)
                        continue;
                    z = Mathf.Clamp(z, 60, al - 60);
                    var col = c == 0 ? Oro : c == 1 ? Hueso : Sangre;
                    Icono(new Rect(x - 13, z - 12, 28, 28), Tex(c == 0 ? "ic_cofre" : c == 1 ? "ic_tumba" : "ic_luna", false), new Color(0, 0, 0, .8f));
                    Icono(new Rect(x - 14, z - 14, 28, 28), Tex(c == 0 ? "ic_cofre" : c == 1 ? "ic_tumba" : "ic_luna", false), col);
                    DiS(new Rect(x - 110, z + 14, 220, 18), s, MenorC, Color.white);
                    DiS(new Rect(x - 110, z + 29, 220, 18), Textos.Metros(d), MenorC, col);
                }
            }
            if (t < _ultHasta && Config.Ultimos.Value)
                Calaveras(an, al, k);
            Peligro(an, al, k);
            if (Config.Panel.Value)
                Pelea(an, al, t);
            if (_que != 0)
                Letrero(an, al);
            if (t < _triunfoHasta && _cartel == null)
                Resultado(an, al, t);
            if (_cartel != null)
            {
                float a = Mathf.Clamp01(Mathf.Min(_cartelHasta - t, (_cartelDura - (_cartelHasta - t)) * 3f)), y = al * .17f, w = Mathf.Max(480, Centro.CalcSize(new GUIContent(_cartel2)).x + 60);
                Caja(new Rect(an / 2 - w / 2, y, w, 70), Capa(.80f * a));
                var c = _malo ? Sangre : Oro;
                c.a = a;
                Caja(new Rect(an / 2 - w / 2, y + 67, w, 3), c);
                DiS(new Rect(an / 2 - w / 2, y + 7, w, 34), _cartel, Grande, c);
                DiS(new Rect(an / 2 - w / 2, y + 40, w, 20), _cartel2, Centro, new Color(1, 1, 1, a));
            }
            if (_premio != null)
            {
                float y = al * .17f + 82, w = 290, x = an / 2 - w / 2;
                foreach (var (i, s, c) in _premio)
                {
                    Caja(new Rect(x, y, w, 32), Capa(.74f));
                    Icono(new Rect(x + 6, y + 2, 28, 28), i, i != null && i.name.StartsWith("ic_") ? c : Color.white);
                    Di(new Rect(x + 42, y + 6, w - 48, 20), s, Texto, c);
                    y += 35;
                }
                if (_premioPie != null)
                {
                    float pw = Centro.CalcSize(new GUIContent(_premioPie)).x + 40;
                    Caja(new Rect(an / 2 - pw / 2, y + 4, pw, 34), Capa(.84f));
                    Caja(new Rect(an / 2 - pw / 2, y + 36, pw, 2), Oro);
                    Di(new Rect(an / 2 - pw / 2, y + 4, pw, 32), _premioPie, Centro, Color.white);
                }
            }
            else if (t < _sumaHasta)
            {
                float a = Mathf.Clamp01(_sumaHasta - t), y = al * .60f;
                Icono(new Rect(an / 2 - 44, y, 24, 24), Tex("ic_alma", false), new Color(1f, .40f, .34f, a));
                DiS(new Rect(an / 2 - 14, y, 160, 24), (Comun.Idioma.Chino
                ? $"+{_suma} 灵魂"
                : T($"+{_suma} {(_suma == 1 ? "alma" : "almas")}", $"+{_suma} {(_suma == 1 ? "soul" : "souls")}")), Texto, new Color(1f, .75f, .70f, a));
            }
        }
        catch (Exception ex)
        {
            if (!_fallo)
            {
                _fallo = true;
                RLog.Error("[Noche] pantalla: " + ex);
            }
        }
        finally
        {
            GUI.matrix = Matrix4x4.identity;
        }
    }

    // ---------- los últimos de la oleada ----------
    private sealed class Ult
    {
        internal ulong Id;
        internal Vector3 P;
        internal VailActor A;
        internal bool Jefe, Sigue;
    }

    private static readonly List<Ult> _ult = new();
    private static float _ultHasta;
    private static int _ultDe;
    private static Texture2D _punta;

    private static void Ultimos(byte[] b)
    {
        var r = new BinaryReader(new MemoryStream(b));
        r.ReadBytes(13);
        ushort num = r.ReadUInt16();
        byte ol = r.ReadByte();
        int n = r.ReadByte();
        if (!Juego.Activo || LocalPlayer.Transform == null)
            return;
        var a = Juego.M.Batallas.Find(x => x.Num == num);
        var yo = LocalPlayer.Transform.position;
        if (a == null || D2(yo, a.X, a.Z) > 170f * 170f)
            return;
        foreach (var u in _ult)
            u.Sigue = false;
        for (int i = 0; i < n; i++)
        {
            ulong id = r.ReadUInt64();
            var p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            bool j = r.ReadBoolean();
            if (p.y < -900f)
                continue;
            var u = _ult.Find(x => !x.Sigue && x.Id == id);
            if (u == null)
                _ult.Add(u = new Ult { Id = id });
            u.P = p;
            u.Jefe = j;
            u.Sigue = true;
            if (u.A == null && id != 0)
                u.A = Tropas.PorRed(id);
        }
        _ult.RemoveAll(x => !x.Sigue);
        _ultHasta = Time.unscaledTime + 1.3f;
        int de = num * 256 + ol;
        if (_ult.Count == 0 || de == _ultDe)
            return;
        _ultDe = de;
        if (Config.Ultimos.Value)
            Juego.SonarLejos(Sonidos.Grito, _ult[0].P, .6f);
    }

    /// <summary>Encima de cada uno si se ve; si no, alrededor de la mira con una punta: arriba es al frente, abajo es a la espalda.</summary>
    private static void Calaveras(float an, float al, float k)
    {
        var cam = LocalPlayer.MainCam;
        var yo = LocalPlayer.Transform.position;
        float pulso = .80f + .20f * Mathf.Sin(Time.unscaledTime * 5f);
        foreach (var u in _ult)
        {
            var p = u.P;
            try
            {
                if (u.A != null)
                {
                    if (u.A._isDead)
                        continue;
                    p = u.A.transform.position;
                }
            }
            catch
            {
                u.A = null;
            }
            float d = Vector3.Distance(p, yo);
            p += Vector3.up * (u.Jefe ? 2.9f : 2.35f);
            var v = cam.WorldToScreenPoint(p);
            float x = v.x / k, y = (Screen.height - v.y) / k, e = u.Jefe ? 44 : 36;
            var c = new Color(1f, .27f, .22f, pulso);
            var ic = Tex(u.Jefe ? "ic_jefe" : "ic_calavera", false);
            if (v.z < .1f || x < 40 || x > an - 40)
            {
                var l = cam.transform.InverseTransformPoint(p);
                float g = Mathf.Atan2(l.x, l.z), rx = al * .36f;
                x = an / 2 + Mathf.Sin(g) * rx;
                y = al / 2 - Mathf.Cos(g) * al * .27f;
                float px = an / 2 + Mathf.Sin(g) * (rx + 38), py = al / 2 - Mathf.Cos(g) * (al * .27f + 38);
                var antes = GUI.matrix;
                GUI.matrix = Matrix4x4.TRS(new Vector3(px * k, py * k, 0), Quaternion.Euler(0, 0, g * Mathf.Rad2Deg), new Vector3(k, k, 1));
                if (_punta == null)
                    _punta = Punta();
                Icono(new Rect(-13, -9, 26, 18), _punta, c);
                GUI.matrix = antes;
            }
            else if (d < 5f)
                continue;
            else
                y = Mathf.Clamp(y - e / 2 - 24, 150, al - 170); // el recuadro va encima de la cabeza, no sobre la cara
            string s = Textos.Metros(d);
            Redonda(new Rect(x - 31, y - e / 2 - 7, 62, e + 30), new Color(.93f, .24f, .20f, .55f * pulso));
            Redonda(new Rect(x - 29, y - e / 2 - 5, 58, e + 26), new Color(.10f, .01f, .01f, .92f));
            Icono(new Rect(x - e / 2, y - e / 2, e, e), ic, c);
            DiS(new Rect(x - 60, y + e / 2 + 1, 120, 18), s, MenorC, Color.white);
        }
    }

    private static Texture2D Punta()
    {
        const int n = 52, m = 36;
        var p = new Color32[n * m];
        for (int y = 0; y < m; y++)
            for (int x = 0; x < n; x++)
            {
                float medio = n * .5f * (1 - (y + .5f) / m), dx = Mathf.Abs(x + .5f - n * .5f);
                p[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(medio - dx + .5f));
            }
        var t = new Texture2D(n, m, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        t.SetPixels32(p);
        t.Apply();
        return t;
    }

    private static void Pelea(float an, float al, float t)
    {
        var q = LocalPlayer.Transform.position;
        Batalla b = null;
        float m = 170f * 170f;
        foreach (var x in Juego.M.Batallas)
        {
            float d = D2(q, x.X, x.Z);
            if (d < m)
            {
                m = d;
                b = x;
            }
        }
        if (b == null)
            return;
        bool jefe = _jefe != 0 && _jefeDe == b.Num;
        float w = 380, h = jefe ? 86 : 50, x0 = an / 2 - w / 2, y = 38;
        Caja(new Rect(x0, y, w, h), Capa(.70f));
        Caja(new Rect(x0, y, w, 2), Sangre);
        Icono(new Rect(x0 + 8, y + 9, 34, 34), Tex(b.EsNoche ? "ic_luna" : "ic_tumba", false), Sangre);
        DiS(new Rect(x0 + 52, y + 6, 240, 20), b.EsNoche
            ? (Comun.Idioma.Chino
            ? $"第 {b.Nivel + 1} 次血月"
            : T($"Noche roja {b.Nivel + 1}", $"Blood moon {b.Nivel + 1}"))
            : Textos.Tumba(b.Nivel), Izq, Hueso);
        int va = Mathf.Clamp(b.Oleada, 0, b.Oleadas);
        bool guia = t < _ultHasta && Config.Ultimos.Value && b.Quedan > 0;
        string s = b.Paso == global::NocheRoja.Paso.Espera
        ? (Comun.Idioma.Chino
        ? $"第 {va + 1} / {b.Oleadas} 波将在 {Mathf.Max(0, b.Reloj):F0} 秒后开始"
        : T($"Oleada {va + 1} de {b.Oleadas} en {Mathf.Max(0, b.Reloj):F0} s", $"Wave {va + 1} of {b.Oleadas} in {Mathf.Max(0, b.Reloj):F0} s"))
        : (Comun.Idioma.Chino
        ? $"第 {va} / {b.Oleadas} 波 · 剩余 {b.Quedan}{(guia ? "：跟随骷髅标记" : "")}"
        : T($"Oleada {va} de {b.Oleadas} · {(b.Quedan == 1 ? "queda 1" : $"quedan {b.Quedan}")}{(guia ? ": sigue la calavera" : "")}", $"Wave {va} of {b.Oleadas} · {b.Quedan} left{(guia ? ": follow the skull" : "")}"));
        DiS(new Rect(x0 + 52, y + 26, 316, 18), s, Menor, Claro);
        for (int i = 0; i < b.Oleadas; i++)
            Caja(new Rect(x0 + w - 14 - (b.Oleadas - i) * 15, y + 13, 11, 11), i < va - (b.Paso == global::NocheRoja.Paso.Pelea ? 1 : 0) ? Sangre
            : i == va - 1 ? new Color(1f, .62f, .35f)
            : new Color(1, 1, 1, .16f));
        if (!jefe)
            return;
        var c = Textos.Color_(_jefe);
        Icono(new Rect(x0 + 14, y + 54, 22, 22), Tex("ic_jefe", false), c);
        DiS(new Rect(x0 + 52, y + 49, 200, 18), Textos.De((Jefe)_jefe), Izq, c);
        DiS(new Rect(x0 + w - 74, y + 49, 60, 18), $"{Mathf.CeilToInt(_jefeVida * 100)} %", Derecha, Color.white);
        Barra(new Rect(x0 + 52, y + 70, w - 66, 7), _jefeVida, c);
    }

    private static void Letrero(float an, float al)
    {
        string a, b;
        Color c = Tenue;
        switch (_que)
        {
            case 1:
                a = T("Profanar: ", "Defile: ") + Textos.Tumba(_cala);
                b = (Comun.Idioma.Chino
                ? $"{_cala + 1} 波 · "
                : T($"{_cala + 1} oleadas · ", $"{_cala + 1} waves · ")) + Textos.Botin(_cala);
                c = Sangre;
                break;
            case 2:
                a = T("Abrir el cofre", "Open the chest");
                b = T("Tu parte es solo tuya", "Your share is yours alone");
                c = Oro;
                break;
            default:
                a = T("Altar de sangre", "Blood altar");
                b = T("Encantar armas", "Enchant weapons");
                c = Sangre;
                break;
        }
        float w = Mathf.Max(320, Menor.CalcSize(new GUIContent(b)).x + 80), x = an / 2 - w / 2, y = al * .66f;
        Caja(new Rect(x, y, w, 58), Capa(.80f));
        Caja(new Rect(x, y, 3, 58), c);
        Caja(new Rect(x + 14, y + 14, 28, 28), Hueso);
        Di(new Rect(x + 14, y + 14, 28, 28), Comun.Manual.Tecla(Config.TeclaUsar.Value), Centro, new Color(.1f, .08f, .08f));
        Di(new Rect(x + 54, y + 7, w - 130, 20), a, Texto, Color.white);
        Di(new Rect(x + 54, y + 28, w - 60, 18), b, Menor, Claro);
        if (_que == 1)
            for (int i = 0; i < 3; i++)
                Icono(new Rect(x + w - 74 + i * 22, y + 6, 20, 20), Tex("ic_calavera", false), i < _cala ? Sangre : new Color(1, 1, 1, .14f));
        if (Dura > 0)
            Barra(new Rect(x + 54, y + 50, w - 68, 3), _lleva / Dura, c);
    }

    private static GUIStyle _gr, _iz;
    private static GUIStyle Grande =>
    _gr ??= new GUIStyle(Titulo) { alignment = TextAnchor.MiddleCenter };
    private static GUIStyle Izq =>
    _iz ??= new GUIStyle(Centro) { alignment = TextAnchor.MiddleLeft };
}
/// <summary>El halo mira siempre a la cámara.</summary>
public class Mira : MonoBehaviour
{
    public Mira(IntPtr p) : base(p) { }

    private void Update()
    {
        var c = LocalPlayer.MainCamTr;
        if (c != null)
            transform.rotation = c.rotation;
    }
}
