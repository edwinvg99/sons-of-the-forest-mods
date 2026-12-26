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

    private void OnGUI()
    {
        if (Event.current.type == EventType.Repaint
        || Ventana.Abierta && Event.current.type == EventType.MouseDown)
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
        foreach (var p in _p.Values)
            if (p.G != null)
                UnityEngine.Object.Destroy(p.G);
        _p.Clear();
        _que = 0;
        _cartel = null;
        _premio = null;
        _suma = 0;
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

    private static void Poner_(char c, int a, int b, float x, float z, float ancho, float sube, Func<Vector3, GameObject> hacer)
    {
        var y = LocalPlayer.Transform.position;
        float d = D2(y, x, z);
        var k = (c, a, b);
        if (!_p.TryGetValue(k, out var p))
        {
            if (d > (ancho < 1 ? 100f * 100f : 105f * 105f))
                return;
            Modelos_();
            p = new Puesto { P = Juego.Donde(x, z, ancho, c == 'c'), Nacio = Time.unscaledTime, Sube = sube };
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
            Poner_('c', c.Num, 0, c.X + 2.3f, c.Z + 1.2f, .9f, .9f, q => Cofre_(c, q));
            if (!_p.TryGetValue(('c', c.Num, 0), out var p))
            {
                Marca(new Vector3(c.X, Juego.Alto(c.X, c.Z) + 1.5f, c.Z), T("Cofre", "Chest"), 0);
                continue;
            }
            Marca(p.P + Vector3.up * 1.3f, T("Cofre", "Chest"), 0);
            if (Apunta(p.P + Vector3.up * .4f, ref mejor))
            {
                que = 2;
                num = c.Num;
            }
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
            || _jefe != 0);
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
        return g;
    }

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
                Cartel(T($"Noche roja {d}", $"Blood moon {d}"), T($"{oleadas} oleadas. En la última viene {Textos.De(j)}.", $"{oleadas} waves. {Textos.De(j)} comes in the last one."), true);
                Juego.SonarLejos(Sonidos.Trueno, lado, 1f);
                Juego.SonarLejos(Sonidos.Grito, p + Vector3.right * 30, 1f);
                break;
            case Suceso.Oleada:
                Cartel(T($"Oleada {d} de {oleadas}", $"Wave {d} of {oleadas}"), noche
                ? T("Salen de las tumbas", "They rise from the graves")
                : T("La tierra se mueve", "The ground is moving"), true, 3f);
                if (d > 1)
                    Juego.SonarLejos(Sonidos.Grito, p, .8f);
                break;
            case Suceso.SaleJefe:
                Cartel(Textos.De(j), Textos.Poder(j), true, 7f);
                break;
            case Suceso.CaeJefe:
                Cartel(T($"{Textos.De((Jefe)d)} cayó", $"{Textos.De((Jefe)d)} is down"), T("Acaben con los que quedan.", "Finish off the rest."));
                break;
            case Suceso.Ganada:
                Cartel(T("Aguantaron la noche roja", "You survived the blood moon"), T("Hay un cofre para cada jugador.", "There is a chest for every player."));
                break;
            case Suceso.Amanecio:
                Cartel(T("Amaneció", "Dawn has come"), T("La luz los consume, pero no hay cofre.", "The light burns them away, but there is no chest."), true);
                break;
            case Suceso.TumbaAbre:
                Cartel(Textos.Tumba(d), T($"{oleadas} oleadas. No se alejen: si se van, se cierra.", $"{oleadas} waves. Stay close: it closes if you leave."), true);
                Juego.SonarLejos(Sonidos.Grito, p + Vector3.right * 20, 1f);
                break;
            case Suceso.TumbaGanada:
                Cartel(T("La tumba es suya", "The grave is yours"), T("Hay un cofre para cada jugador.", "There is a chest for every player."));
                break;
            case Suceso.TumbaPierde:
                Cartel(T("La tumba se cerró", "The grave has closed"), T("Pueden volver a intentarlo.", "You can try again."), true);
                break;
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
        _suma = t < _sumaHasta ? _suma + n : n;
        _sumaHasta = t + 3f;
    }

    internal static void Premio(List<Cosita> l, int almas, Jefe j)
    {
        _premio = new();
        foreach (var c in l)
            _premio.Add((Ventana.Icon(c.Id), $"{Nombre(c.Id)} x{c.N}", Color.white));
        _premio.Add((Tex("ic_alma", false), T($"{almas} almas", $"{almas} souls"), new Color(1f, .45f, .38f)));
        if (j != 0)
            _premio.Add((Tex("ic_r" + (byte)j, false), T($"Reliquia: {Textos.Reliquia(j)}", $"Relic: {Textos.Reliquia(j)}"), Textos.Color_((byte)j)));
        _premioHasta = Time.unscaledTime + 10f;
    }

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
            if (LocalPlayer.IsInInventory || Comun.Escena.Hay || Cursor.lockState != CursorLockMode.Locked)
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
            if (Config.Panel.Value) Pelea(an, al, t);
            if (_que != 0) Letrero(an, al);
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
            }
            else if (t < _sumaHasta)
            {
                float a = Mathf.Clamp01(_sumaHasta - t), y = al * .60f;
                Icono(new Rect(an / 2 - 44, y, 24, 24), Tex("ic_alma", false), new Color(1f, .40f, .34f, a));
                DiS(new Rect(an / 2 - 14, y, 160, 24), T($"+{_suma} {(_suma == 1 ? "alma" : "almas")}", $"+{_suma} {(_suma == 1 ? "soul" : "souls")}"), Texto, new Color(1f, .75f, .70f, a));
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
            ? T($"Noche roja {b.Nivel + 1}", $"Blood moon {b.Nivel + 1}")
            : Textos.Tumba(b.Nivel), Izq, Hueso);
        int va = Mathf.Clamp(b.Oleada, 0, b.Oleadas);
        string s = b.Paso == global::NocheRoja.Paso.Espera
        ? T($"Oleada {va + 1} de {b.Oleadas} en {Mathf.Max(0, b.Reloj):F0} s", $"Wave {va + 1} of {b.Oleadas} in {Mathf.Max(0, b.Reloj):F0} s")
        : T($"Oleada {va} de {b.Oleadas} · {(b.Quedan == 1 ? "queda 1" : $"quedan {b.Quedan}")}", $"Wave {va} of {b.Oleadas} · {b.Quedan} left");
        DiS(new Rect(x0 + 52, y + 26, 260, 18), s, Menor, Claro);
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
                b = T($"{_cala + 1} oleadas · ", $"{_cala + 1} waves · ") + Textos.Botin(_cala);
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
