// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// La ventana: tres columnas (mundo, jugadores, muertes). Los textos se arman una vez por segundo, no en cada cuadro.
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using Sons.Input;
using TheForest.Utils;
using UnityEngine;

using static Comun.Idioma;

namespace WorldStats;

public class Panel : MonoBehaviour
{
    public Panel(IntPtr ptr) : base(ptr) { }
    private void Start() { useGUILayout = false; }

    private static bool _abierto;
    private static float _proxDatos, _proxPedido;
    private static Vector2 _sj, _sm;
    internal static bool Abierto => _abierto;

    private void Update()
    {
#if PRUEBA
        Prueba.Paso();
#endif
        if (!Config.Activado.Value || LocalPlayer._instance == null || LocalPlayer.Transform == null)
        {
            if (_abierto)
                Cerrar();
            return;
        }
        Red.Saludar();
        if (_abierto)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(Config.Tecla.Value))
            {
                Cerrar();
                return;
            }
            if (Time.unscaledTime > _proxDatos)
            {
                _proxDatos = Time.unscaledTime + 1f;
                Datos.Refrescar();
            }
            if (Time.unscaledTime > _proxPedido)
            {
                _proxPedido = Time.unscaledTime + 2f;
                Datos.Intentar("pedir", Red.Pedir);
            }
        }
        else if (Cursor.lockState == CursorLockMode.Locked && Input.GetKeyDown(Config.Tecla.Value)) Abrir();
    }

    internal static void Abrir()
    {
        _abierto = true;
        _proxDatos = Time.unscaledTime + 1f;
        _proxPedido = 0f;
        _sj = _sm = Vector2.zero;
        Datos.OtraVezNombres();
        Datos.Refrescar();
        try { InputSystem.SetState(InputState.Locked, true); } catch { }
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    internal static void Cerrar()
    {
        _abierto = false;
        try { InputSystem.SetState(InputState.Locked, false); } catch { }
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    // ------------------------------------------------------------ dibujo
    private static readonly Color Fondo = new(0.055f, 0.06f, 0.075f, 0.97f), Tarjeta = new(0.1f, 0.11f, 0.135f, 1f), Linea = new(0.2f, 0.215f, 0.255f, 1f), Ambar = new(.56f, .64f, 1f, 1f),
        Rojo = new(0.93f, 0.38f, 0.33f, 1f), Verde = new(0.36f, 0.86f, 0.48f, 1f), Azul = new(0.35f, 0.66f, 1f, 1f), Morado = new(0.7f, 0.56f, 1f, 1f), Naranja = new(0.96f, 0.6f, 0.3f, 1f);
    private const string Tenue = "9aa0aa";
    private static GUIStyle _titulo, _grupo, _izq, _der, _nombre, _nota, _chip, _grande, _izqP, _derP, _cerrar;

    private static void Estilos()
    {
        if (_titulo != null) return;
        GUIStyle E(int t, TextAnchor a, bool n = false, bool parte = false) => new(GUI.skin.label) { fontSize = t, alignment = a, fontStyle = n ? FontStyle.Bold : FontStyle.Normal, richText = true, wordWrap = parte, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
        _titulo = E(22, TextAnchor.MiddleLeft, true);
        _grupo = E(11, TextAnchor.MiddleLeft, true);
        _izq = E(13, TextAnchor.MiddleLeft);
        _der = E(13, TextAnchor.MiddleRight, true);
        _nombre = E(16, TextAnchor.MiddleLeft, true);
        _nota = E(12, TextAnchor.UpperLeft, false, true);
        _chip = E(12, TextAnchor.MiddleCenter, true);
        _grande = E(24, TextAnchor.MiddleCenter, true);
        _izqP = E(12, TextAnchor.MiddleLeft);
        _derP = E(12, TextAnchor.MiddleRight);
        _cerrar = E(11, TextAnchor.MiddleRight);
    }

    private static void Caja(Rect r, Color c)
    {
        var p = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = p;
    }

    private static void Texto(Rect r, string t, GUIStyle e, Color c)
    {
        var p = GUI.color;
        GUI.color = c;
        GUI.Label(r, t, e);
        GUI.color = p;
    }

    private static void Barra(Rect r, float f, Color c)
    {
        Caja(r, Linea);
        Caja(new Rect(r.x, r.y, r.width * Mathf.Clamp01(f), r.height), c);
    }

    private static void Grupo(float x, ref float y, float w, string t)
    {
        Texto(new Rect(x, y, w, 18), t, _grupo, Ambar);
        y += 22f;
    }

    private static void Fila(float x, ref float y, float w, string a, string b, Color? c = null)
    {
        Texto(new Rect(x, y, w, 21), a, _izq, new Color(0.72f, 0.75f, 0.8f, 1f));
        Texto(new Rect(x, y, w, 21), b, _der, c ?? Color.white);
        y += 21f;
    }

    private static void FilaBarra(float x, ref float y, float w, string a, string b, float f, Color c)
    {
        Texto(new Rect(x, y, 78, 18), a, _izq, new Color(0.72f, 0.75f, 0.8f, 1f));
        Barra(new Rect(x + 82, y + 6, w - 82 - 62, 7), f, c);
        Texto(new Rect(x + w - 58, y, 58, 18), b, _der, Color.white);
        y += 20f;
    }

    private void OnGUI()
    {
        if (!_abierto || LocalPlayer.Transform == null) return;
        Estilos();
        float k = Mathf.Max(1f, Screen.height / 1440f);      // en pantallas 4K se agranda todo parejo
#if PRUEBA
        if (Escala > 0f) k = Escala;
#endif
        float an = Screen.width / k, al = Screen.height / k;
        float w = Mathf.Min(1120f, an - 30f), h = Mathf.Min(690f, al - 30f);
        var r = new Rect((an - w) / 2f, (al - h) / 2f, w, h);
        try
        {
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            Caja(r, Fondo);
            Caja(new Rect(r.x, r.y, r.width, 3f), Ambar);
            Texto(new Rect(r.x + 22, r.y + 14, 200, 32), T("Estadísticas", "World Stats"), _titulo, Color.white);
            float cx = r.x + 200;
            foreach (var t in new[] { Datos.Dia, $"{Datos.Hora} · {(Datos.DeDia ? T("de día", "day") : T("de noche", "night"))}", Datos.Estacion, T("Dificultad: ", "Difficulty: ") + Datos.Modo })
            {
                float cw = 26 + t.Length * 7f;
                Caja(new Rect(cx, r.y + 19, cw, 24), Tarjeta);
                Texto(new Rect(cx, r.y + 19, cw, 24), t, _chip, Color.white);
                cx += cw + 7;
            }
            Texto(new Rect(r.xMax - 142, r.y + 19, 120, 24), Comun.Manual.Cierra(Config.Tecla.Value), _cerrar, new Color(0.45f, 0.48f, 0.53f, 1f));
            float top = r.y + 58, alto = r.yMax - top - 16, c1 = 316f, sep = 14f, resto = (w - 40 - c1 - sep * 2) / 2f;
            Columna1(new Rect(r.x + 20, top, c1, alto));
            Columna2(new Rect(r.x + 20 + c1 + sep, top, resto, alto));
            Columna3(new Rect(r.x + 20 + c1 + sep * 2 + resto, top, resto, alto));
        }
        catch (Exception ex)
        {
            if (!_fallo)
            {
                _fallo = true;
                RLog.Warning("[Stats] panel: " + ex);
            }
        }
        finally { GUI.matrix = Matrix4x4.identity; }
    }

    private static bool _fallo;

    private static void Columna1(Rect r)
    {
        Caja(r, Tarjeta);
        float x = r.x + 14, w = r.width - 28, y = r.y + 12;
        var m = Datos.M;
        Grupo(x, ref y, w, T("MUNDO", "WORLD"));
        if (Datos.EstacionFija)
            Fila(x, ref y, w, T("Estación", "Season"), T("Fijada", "Locked"));
        else if (Datos.FaltaEstacion > 0)
            Fila(x, ref y, w, (Comun.Idioma.Chino
            ? $"{Datos.Estacion}结束"
            : T("Termina " + (Datos.Estacion == "Primavera" ? "la primavera" : "el " + Datos.Estacion.ToLowerInvariant()), Datos.Estacion + " ends")), Datos.FaltaEstacion == 1
            ? T("en 1 día", "in 1 day")
            : (Comun.Idioma.Chino
            ? $"{Datos.FaltaEstacion} 天后"
            : T($"en {Datos.FaltaEstacion} días", $"in {Datos.FaltaEstacion} days")));
        Fila(x, ref y, w, T("Temperatura afuera", "Temperature outside"), Datos.Temperatura);
        Fila(x, ref y, w, T("Clima", "Weather"), Datos.Clima);
        foreach (var (a, b) in Datos.Ajustes) Fila(x, ref y, w, a, b);
        if (!m.Hay)
        {
            y += 10;
            Texto(new Rect(x, y, w, 60), T("Esperando los datos del anfitrión. Necesita tener este mod.", "Waiting for the host's data. The host needs this mod."), _nota, new Color(0.6f, 0.63f, 0.67f, 1f));
            return;
        }
        Fila(x, ref y, w, T("Árboles cortados", "Trees cut"), Mil(m.Arboles));
        y += 10;
        Grupo(x, ref y, w, T("CANÍBALES", "CANNIBALS"));
        string enojo = m.Enojo >= 100 ? T("Al máximo", "Maxed out")
            : m.Enojo >= 70 ? T("Muy enojados", "Very angry")
            : m.Enojo >= 40 ? T("Enojados", "Angry")
            : m.Enojo >= 15 ? T("Molestos", "Annoyed")
            : T("Tranquilos", "Calm");
        var ce = m.Enojo >= 70 ? Rojo : m.Enojo >= 40 ? Naranja : Verde;
        Fila(x, ref y, w, T("Enojo con ustedes", "Anger at you"), $"{enojo} · {m.Enojo}%", ce);
        Barra(new Rect(x, y + 2, w, 7), m.Enojo / 100f, ce);
        y += 16;
        foreach (var (a, b) in new[] { (T("Por los días que llevan", "Days survived"), m.PorDias), (T("Por los que han matado", "Cannibals killed"), m.PorMuertes), (T("Por los árboles cortados", "Trees cut"), m.PorArboles), (T("Por entrar a sus aldeas", "Entering their villages"), m.PorAldeas) })
        {
            Texto(new Rect(x + 10, y, w - 10, 18), a, _izqP, new Color(0.6f, 0.63f, 0.67f, 1f));
            Texto(new Rect(x, y, w, 18), $"+{b}%", _derP, new Color(0.6f, 0.63f, 0.67f, 1f));
            y += 18;
        }
        y += 4;
        Fila(x, ref y, w, T("Armadura que usan", "Armor they wear"), m.Armadura + "%");
        Fila(x, ref y, w, T("Veces vistos en sus aldeas", "Times seen in their villages"), Mil(m.Aldeas));
        if (m.UltimaVezHoras >= 0)
            Fila(x, ref y, w, T("Última vez que los vieron", "Last time they saw you"), Hace(m.UltimaVezHoras));
        y += 10;
        Grupo(x, ref y, w, T("COMPAÑEROS", "COMPANIONS"));
        Fila(x, ref y, w, "Kelvin", Estado(m.Kelvin), m.Kelvin == 2 ? Rojo : Color.white);
        Fila(x, ref y, w, "Virginia", Estado(m.Virginia, "a") + (m.Virginia == 1
        ? m.Confianza switch { 0 => T(" · desconfía mucho", " · very wary"), 1 => T(" · desconfía", " · wary"), 3 => T(" · confía", " · trusts you"), 4 => T(" · confía mucho", " · trusts you a lot"), _ => " · neutral" }
        : ""), m.Virginia == 2 ? Rojo : Color.white);
    }

    private static string Estado(byte e, string fin = "o") =>
        e switch { 1 => T("Viv" + fin, "Alive"), 2 => T("Muert" + fin, "Dead"), _ => T("Sin datos", "No data") };

    private static string Hace(int h) =>
        h < 1 ? T("hace un momento", "just now")
        : h < 48 ? (Comun.Idioma.Chino ? $"{h} 小时前" : T($"hace {h} h", $"{h} h ago"))
        : (Comun.Idioma.Chino ? $"{h / 24} 天前" : T($"hace {h / 24} días", $"{h / 24} days ago"));

    private static string Mil(int n) =>
        n.ToString("N0", Espanol ? _es : System.Globalization.NumberFormatInfo.InvariantInfo);
    private static readonly System.Globalization.NumberFormatInfo _es = new() { NumberGroupSeparator = ".", NumberDecimalSeparator = ",", NumberDecimalDigits = 0 };

    private static void Columna2(Rect r)
    {
        const float alto = 286f, paso = alto + 10f;
        var l = Datos.Jugadores;
        float total = l.Count * paso - 10f;
        bool rueda = total > r.height;
        float w = r.width - (rueda ? 16 : 0);
        _sj = GUI.BeginScrollView(r, _sj, new Rect(0, 0, w, total));
        try
        {
            for (int i = 0; i < l.Count; i++)
                Ficha(new Rect(0, i * paso, w, alto), l[i]);
            if (l.Count == 1)
                Texto(new Rect(4, paso, w - 8, 40), T("Cuando otro jugador con este mod se conecte, aquí salen también sus datos.", "When another player with this mod joins, their stats show up here too."), _nota, new Color(0.6f, 0.63f, 0.67f, 1f));
        }
        finally
        {
            GUI.EndScrollView();
        }
    }

    private static void Ficha(Rect r, Jugador j)
    {
        Caja(r, Tarjeta);
        Caja(new Rect(r.x, r.y, 3f, r.height), j.Yo ? Ambar : Azul);
        float x = r.x + 14, w = r.width - 28, y = r.y + 10;
        string lejos = "";
        if (!j.Yo && j.Cuerpo != null && LocalPlayer.Transform != null)
        {
            string d = Mil(Mathf.RoundToInt(Vector3.Distance(j.Cuerpo.position, LocalPlayer.Transform.position)));
            lejos = (Comun.Idioma.Chino ? $"距离 {d} 米" : T($"a {d} m de ti", $"{d} m away"));
        }
        ;
        Texto(new Rect(x, y, w - 100, 24), j.Nombre != "" ? j.Nombre : j.Yo ? T("Tú", "You") : T("Jugador", "Player"), _nombre, Color.white);
        Texto(new Rect(x, y, w, 24), j.Yo ? (j.Nombre == "" ? "" : T("tú", "you")) : lejos, _der, new Color(0.6f, 0.63f, 0.67f, 1f));
        y += 26;
        if (!j.ConDatos)
        {
            Texto(new Rect(x, y + 4, w, 60), T("Esperando sus datos. Necesita tener este mod en su PC.", "Waiting for their data. They need this mod too."), _nota, new Color(0.6f, 0.63f, 0.67f, 1f));
            return;
        }
        string mal = j.Vida == 0 ? T("En el suelo", "Down")
            : j.Enfermo && j.Frio ? T("Con frío y enfermedad", "Cold and sick")
            : j.Enfermo ? T("Con enfermedad", "Sick")
            : j.Frio ? T("Con frío", "Cold")
            : "";
        Texto(new Rect(x, y, w, 18), Datos.Lugar(j.Lugar) + (mal == "" ? "" : $"  <color=#ED6154>{mal}</color>"), _izq, new Color(0.6f, 0.63f, 0.67f, 1f));
        y += 26;
        FilaBarra(x, ref y, w, T("Vida", "Health"), $"{j.Vida}/{j.VidaMax}", j.Vida / (float)Mathf.Max(1, j.VidaMax), Rojo);
        FilaBarra(x, ref y, w, T("Energía", "Energy"), j.Energia + "%", j.Energia / 100f, Verde);
        FilaBarra(x, ref y, w, T("Comida", "Food"), j.Comida + "%", j.Comida / 100f, Naranja);
        FilaBarra(x, ref y, w, T("Agua", "Water"), j.Agua + "%", j.Agua / 100f, Azul);
        FilaBarra(x, ref y, w, T("Descanso", "Rest"), j.Descanso + "%", j.Descanso / 100f, Morado);
        y += 6;
        Fila(x, ref y, w, T("Nivel de fuerza", "Strength level"), $"{j.Fuerza}  <color=#{Tenue}>({j.SubeFuerza}% {T("al siguiente", "to next")})</color>");
        Fila(x, ref y, w, T("Piezas de armadura", "Armor pieces"), j.Armadura == 0 ? T("Ninguna", "None") : j.Armadura.ToString());
        Fila(x, ref y, w, T("Cosas consumidas", "Items consumed"), Mil(j.Comidas));
        string f = Datos.Objeto(j.Favorita);
        if (f != "")
            Fila(x, ref y, w, T("Lo que más consume", "Most consumed"), $"{f} ({j.FavoritaVeces})");
        Fila(x, ref y, w, T("Objetos fabricados", "Items crafted"), Mil(j.Fabricados));
    }

    private static int _ver;

    private static void Columna3(Rect r)
    {
        Caja(r, Tarjeta);
        float x = r.x + 14, w = r.width - 28, y = r.y + 10, tx = x;
        var m = Datos.M;
        for (int i = 0; i < 3; i++)
        {
            string t = i == 0 ? T("Muertes", "Kills")
                : i == 1 ? T("Vivos", "Alive")
                : T("Cuevas y búnkeres", "Caves & bunkers");
            float tw = 22 + t.Length * 7f;
            var b = new Rect(tx, y, tw, 24);
            bool on = _ver == i;
            tx += tw + 6;
            Caja(b, on ? Ambar : Fondo);
            Texto(b, t, _chip, on ? Color.black : new Color(0.8f, 0.82f, 0.86f, 1f));
            if (GUI.Button(b, GUIContent.none, _nada ??= new GUIStyle()))
            {
                _ver = i;
                _sm = Vector2.zero;
            }
        }
        y += 34;
        if (!m.Hay)
        {
            Texto(new Rect(x, y, w, 40), T("Esperando los datos del anfitrión.", "Waiting for the host's data."), _nota, Apagado);
            return;
        }
        int[] c = new int[4];
        float fondo = r.yMax - 10;
        if (_ver == 0)
        {
            int hoy = 0;
            foreach (var k in m.Muertes)
            {
                c[Datos.Clase(k.Tipo)] += k.Total;
                hoy += k.Hoy;
            }
            Tres(x, ref y, w, c);
            Fila(x, ref y, w, T("Hoy", "Today"), Mil(hoy));
            if (m.MejorDiaMuertes > 0)
                Fila(x, ref y, w, T("El día con más muertes", "Deadliest day"), T("Día ", "Day ") + $"{m.MejorDia} ({Mil(m.MejorDiaMuertes)})");
            Fila(x, ref y, w, T("Promedio por día", "Average per day"), ((c[0] + c[1] + c[2] + c[3]) / (float)Mathf.Max(1, Datos.NumeroDia)).ToString("0.0", Espanol ? _es : System.Globalization.NumberFormatInfo.InvariantInfo));
            y += 8;
            Caja(new Rect(x, y, w, 1), Linea);
            y += 8;
            Lista(new Rect(x, y, w, fondo - y), m.Muertes.Count, i => m.Muertes[i].Tipo, i => m.Muertes[i].Total, T("Todavía ninguna.", "None yet."));
        }
        else if (_ver == 1)
        {
            foreach (var k in m.Vivos) c[Datos.Clase(k.Tipo)] += k.Total;
            Tres(x, ref y, w, c);
            Texto(new Rect(x, y, w, 34), T("Los que quedan en toda la isla.", "Left on the whole island."), _nota, Apagado);
            y += 24;
            Caja(new Rect(x, y, w, 1), Linea);
            y += 8;
            Lista(new Rect(x, y, w, fondo - y), m.Vivos.Count, i => m.Vivos[i].Tipo, i => m.Vivos[i].Total, T("Ninguno.", "None."));
        }
        else
        {
            Fila(x, ref y, w, T("Aldeas habitadas", "Inhabited villages"), $"{m.AldeasVivas} {T("de", "of")} {m.AldeasTotal}");
            Fila(x, ref y, w, T("Caníbales en aldeas", "Cannibals in villages"), Mil(m.EnAldeas));
            y += 8;
            Caja(new Rect(x, y, w, 1), Linea);
            y += 8;
            Texto(new Rect(x, y, w, 18), T("Enemigos que quedan adentro", "Enemies left inside"), _izq, Apagado);
            y += 24;
            foreach (var k in m.Sitios)
            {
                if (y + 21 > fondo)
                    break;
                Fila(x, ref y, w, Datos.Sitio(k.Tipo), k.Total == 0 ? T("Vacío", "Empty") : Mil(k.Total), k.Total == 0 ? Verde : Color.white);
            }
        }
    }

    private static readonly Color Apagado = new(0.6f, 0.63f, 0.67f, 1f);
    private static GUIStyle _nada;

    private static void Tres(float x, ref float y, float w, int[] c)
    {
        float a = (w - 16) / 3f;
        for (int i = 1; i <= 3; i++)
        {
            var b = new Rect(x + (i - 1) * (a + 8), y, a, 58);
            Caja(b, Fondo);
            Texto(new Rect(b.x, b.y + 6, a, 30), Mil(c[i]), _grande, ColorDe(i));
            Texto(new Rect(b.x, b.y + 36, a, 16), i == 1 ? T("Caníbales", "Cannibals")
            : i == 2 ? T("Mutantes", "Mutants")
            : T("Animales", "Animals"), _chip, new Color(0.72f, 0.75f, 0.8f, 1f));
        }
        y += 68;
    }

    private static Color ColorDe(int clase) => clase switch { 1 => Rojo, 2 => Morado, 3 => Verde, _ => Azul };

    private static void Lista(Rect v, int n, Func<int, byte> tipo, Func<int, int> total, string vacio)
    {
        const float fila = 23f;
        float tot = n * fila, wi = v.width - (tot > v.height ? 18 : 0);
        int mayor = n > 0 ? Mathf.Max(1, total(0)) : 1;
        _sm = GUI.BeginScrollView(v, _sm, new Rect(0, 0, wi, Mathf.Max(tot, 1)));
        try
        {
            for (int i = 0; i < n; i++)
            {
                float fy = i * fila;
                if (fy + fila < _sm.y || fy > _sm.y + v.height)
                    continue;
                byte t = tipo(i);
                var col = ColorDe(Datos.Clase(t));
                Caja(new Rect(0, fy + 7, 8, 8), col);
                Texto(new Rect(16, fy, 130, 21), Datos.Nombre(t), _izq, Color.white);
                Barra(new Rect(150, fy + 8, Mathf.Max(10, wi - 150 - 44), 6), total(i) / (float)mayor, col);
                Texto(new Rect(0, fy, wi, 21), Mil(total(i)), _der, Color.white);
            }
            if (n == 0) Texto(new Rect(0, 0, wi, 20), vacio, _nota, Apagado);
        }
        finally { GUI.EndScrollView(); }
    }
#if PRUEBA
    internal static void Pestana(int i) { _ver = i; }
    internal static float Escala;
#endif
}
