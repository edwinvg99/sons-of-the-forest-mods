// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las tarjetas del inicio del panel: a qué grupo va cada mod, qué dice y su foto. Cada mod deja la suya (con su foto adentro) donde el dueño del panel la encuentre.
using System;
using System.Collections.Generic;
using UnityEngine;
using static Comun.Idioma;
namespace Comun;

internal static class Tarjetas
{
    private const string Lista = "edwingg.tarjetas";
    private const int An = 640, Al = 240;
    /// <summary>Los grupos, de arriba abajo, con su color. Uno que no esté en la tabla va en el último.</summary>
    private static readonly (string Es, string En, Color C)[] _g = {
        ("Mundo y clima", "World & weather", new(.22f, .74f, .97f)), ("Combate", "Combat", new(1f, .35f, .43f)), ("Animales", "Animals", new(.20f, .83f, .60f)), ("Base y objetos", "Base & items", new(.36f, .55f, 1f)), ("Explorar", "Explore", new(.69f, .48f, 1f)), ("Jugadores", "Players", new(.96f, .45f, .82f)), ("Extras", "Extras", new(.56f, .64f, .78f)) };
    // grupo, puesto, nombre corto y qué hace
    private static readonly Dictionary<string, object[]> _d = new()
    {
        ["ClimaExtremo"] = new object[] { 0, 0, "Clima extremo", "Extreme weather", "Lanza tormentas y huracanes", "Start storms and hurricanes" },
        ["ClimaHora"] = new object[] { 0, 1, "Clima y hora", "Weather & time", "Cambia la hora y el tiempo", "Set the time and weather" },
        ["GroundMist"] = new object[] { 0, 2, "Neblina", "Ground mist", "Niebla a ras del suelo", "Low fog over the ground" },
        ["NocheRoja"] = new object[] { 0, 3, "Noche roja", "Blood moon", "Asedios, jefes y almas", "Sieges, bosses and souls" },
        ["LimpiezaMundo"] = new object[] { 0, 4, "Limpieza", "Cleanup", "Recoge lo que sobra", "Clears what is left over" },
        ["WeaponSkins"] = new object[] { 1, 0, "Camuflajes", "Weapon skins", "Otro aspecto para tus armas", "A new look for your weapons" },
        ["EnemyHealthBars"] = new object[] { 1, 1, "Barras de vida", "Health bars", "La vida de cada enemigo", "How much health enemies have" },
        ["RadarAmenazas"] = new object[] { 1, 2, "Radar", "Radar", "Avisa si hay enemigos cerca", "Warns you of nearby enemies" },
        ["PreciseBowAim"] = new object[] { 1, 3, "Puntería del arco", "Bow aim", "Dónde va a caer la flecha", "Where the arrow will land" },
        ["RideableHorse"] = new object[] { 2, 0, "Caballo", "Horse", "Llámalo, móntalo y carga", "Call it, ride it, haul logs" },
        ["DogCompanion"] = new object[] { 2, 1, "Perra", "Dog", "Te sigue, avisa y trae cosas", "Follows, warns and fetches" },
        ["Agricultura"] = new object[] { 3, 0, "Huerto", "Farming", "Siembra, riega y cocina", "Plant, water and cook" },
        ["Ingenieria"] = new object[] { 3, 1, "Ingeniería", "Engineering", "Energía, cintas y máquinas", "Power, belts and machines" },
        ["Minerales"] = new object[] { 3, 2, "Minerales", "Minerals", "Pica, funde y recubre", "Mine, smelt and plate" },
        ["ExtraMat"] = new object[] { 3, 3, "Manta extra", "Extra mat", "Más espacio en la mochila", "More room in the backpack" },
        ["Esquemas"] = new object[] { 3, 4, "Esquemas", "Schematics", "Casas enteras para llenar", "Whole houses to fill in" },
        ["Tarzan"] = new object[] { 4, 5, "Tarzán", "Tarzan", "Trepa y salta entre árboles", "Climb and leap through trees" },
        ["Expediciones"] = new object[] { 4, 0, "Expediciones", "Expeditions", "Contratos y tesoros", "Contracts and treasure" },
        ["MinerHelmet"] = new object[] { 4, 1, "Casco minero", "Miner helmet", "Luz con las manos libres", "Hands-free light" },
        ["Explorador"] = new object[] { 4, 2, "Explorador", "Explorer", "Encuentra cuevas y objetos", "Find caves and items" },
        ["ProgressTree"] = new object[] { 4, 3, "Árbol de progreso", "Progress tree", "Metas de esta partida", "Goals for this save" },
        ["WorldStats"] = new object[] { 4, 4, "Estadísticas", "World stats", "Los números del mundo", "Your world in numbers" },
        ["MarcadorPareja"] = new object[] { 5, 0, "Marcador", "Marker", "Señala un lugar a los demás", "Point a place out to others" },
        ["RescueAlert"] = new object[] { 5, 1, "Rescate", "Rescue alert", "Quién cayó y dónde está", "Who went down, and where" },
        ["Partida"] = new object[] { 5, 2, "Partida", "Game", "Dificultad y teletransporte", "Difficulty and teleport" },
        ["PhotoMode"] = new object[] { 6, 0, "Modo foto", "Photo mode", "Cámara libre y sin letreros", "Free camera, clean screen" },
        ["PerformanceMode"] = new object[] { 6, 1, "Rendimiento", "Performance", "Más FPS cuando haga falta", "More FPS when you need it" },
        ["AjustesHUD"] = new object[] { 6, 2, "Nebula y otros", "Nebula and others", "Ajustes de los demás mods", "Settings for other mods" },
    };

    /// <summary>Deja la tarjeta de este mod y su foto a la vista del panel, aunque el panel sea de una versión que no lo conozca.</summary>
    internal static void Publicar(string id)
    {
        var d = AppDomain.CurrentDomain;
        if (d.GetData(Lista) is not Dictionary<string, object[]> l)
            d.SetData(Lista, l = new Dictionary<string, object[]>());
        byte[] f = null;
        try
        {
            using var s = typeof(Tarjetas).Assembly.GetManifestResourceStream("tarjeta.jpg");
            if (s != null)
            {
                f = new byte[s.Length];
                for (int n = 0, q; n < f.Length && (q = s.Read(f, n, f.Length - n)) > 0; n += q) { }
            }
        }
        catch { }
        l[id] = new object[] { _d.TryGetValue(id, out var x) ? x : null, f };
    }

    private static object[] De(string id) =>
        _d.TryGetValue(id, out var x) ? x
        : AppDomain.CurrentDomain.GetData(Lista) is Dictionary<string, object[]> l
        && l.TryGetValue(id, out var y) ? y[0] as object[]
        : null;

    internal static int Cuantos =>
        _g.Length;
    internal static string Titulo(int g) =>
    T(_g[g].Es, _g[g].En);
    internal static Color Tono(int g) =>
    _g[g].C;
    internal static Color Tono(string id) =>
    Tono(Grupo(id));
    internal static int Grupo(string id) =>
        De(id) is { } x ? Math.Clamp((int)x[0], 0, _g.Length - 1) : _g.Length - 1;
    internal static int Puesto(string id) =>
    De(id) is { } x ? (int)x[1] : 99;
    internal static string Nombre(string id) =>
        De(id) is { } x ? T((string)x[2], (string)x[3]) : null;
    internal static string Frase(string id) =>
    De(id) is { } x ? T((string)x[4], (string)x[5]) : "";

    // ---------- la foto ----------
    private static readonly Dictionary<string, Texture2D> _t = new();
    private static int _cuadro;

    /// <summary>Se lee la primera vez que se ve, una por cuadro: abrir el panel no traba el juego.</summary>
    private static Texture2D Imagen(string id)
    {
        if (_t.TryGetValue(id, out var t))
            return t;
        if (_cuadro == Time.frameCount || Event.current.type != EventType.Repaint)
            return null;
        _cuadro = Time.frameCount;
        try
        {
            if (AppDomain.CurrentDomain.GetData(Lista) is Dictionary<string, object[]> l
            && l.TryGetValue(id, out var x)
            && x[1] is byte[] b)
            {
                t = new Texture2D(2, 2, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                if (!ImageConversion.LoadImage(t, b, false))
                    t = null;
                else if (t.width % 4 == 0 && t.height % 4 == 0)
                    t.Compress(false);
            }
        }
        catch
        {
            t = null;
        }
        return _t[id] = t;
    }

    private static Texture2D _velo;
    private static GUIStyle _marco, _aro;

    private static Texture2D Hacer(int an, int al, Func<int, int, float> a)
    {
        var p = new Color32[an * al];
        for (int y = 0; y < al; y++)
            for (int x = 0; x < an; x++)
                p[y * an + x] = new Color(1, 1, 1, a(x, y));
        var t = new Texture2D(an, al, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        t.SetPixels32(p);
        t.Apply(false, true);
        return t;
    }

    private static float Dentro(int x, int y, float r, float mete)
    {
        float dx = Mathf.Max(0, Mathf.Abs(x + .5f - 16) - (16 - r)), dy = Mathf.Max(0, Mathf.Abs(y + .5f - 16) - (16 - r));
        return Mathf.Clamp01(r - mete - Mathf.Sqrt(dx * dx + dy * dy) + .5f);
    }

    private static GUIStyle Nueve(Texture2D t)
    {
        var s = new GUIStyle { border = new RectOffset(12, 12, 12, 12) };
        s.normal.background = t;
        return s;
    }

    /// <summary>La foto llena la tarjeta (se recorta con un grupo: el recorte de Unity no sirve en este juego), con sombra a la izquierda para que se lea lo escrito. Lo importante de cada foto está un poco a la derecha del centro.</summary>
    internal static void Foto(Rect r, string id, bool encima, bool apagado)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        var c = Tono(id);
        var t = Imagen(id);
        if (t == null)
            Lienzo.Caja(r, new Color(c.r * .30f, c.g * .30f, c.b * .34f));
        else
        {
            float cabe = r.width / r.height, es = (float)t.width / t.height;
            float an = cabe < es ? r.height * es : r.width, al = cabe < es ? r.height : r.width / es, sale = Mathf.Clamp(an * .62f - r.width / 2, 0, an - r.width);
            GUI.color = apagado ? new Color(.30f, .30f, .36f) : encima ? Color.white : new Color(.93f, .93f, .95f);
            GUI.BeginGroup(r);
            GUI.DrawTexture(new Rect(-sale, (r.height - al) / 2, an, al), t);
            GUI.EndGroup();
        }
        _velo ??= Hacer(64, 1, (x, _) => Mathf.Lerp(.88f, .06f, Mathf.SmoothStep(0, 1, Mathf.Clamp01((x / 63f - .12f) / .82f))));
        GUI.color = new Color(.026f, .032f, .066f);
        GUI.DrawTexture(r, _velo);
        GUI.color = Color.white;
        Lienzo.Caja(new Rect(r.x, r.y, 4, r.height), apagado ? c * .5f : c);
        _marco ??= Nueve(Hacer(32, 32, (x, y) => 1 - Dentro(x, y, 10, 0)));
        GUI.color = new Color(Lienzo.Fondo.r, Lienzo.Fondo.g, Lienzo.Fondo.b, 1);
        GUI.Label(r, "", _marco);
        GUI.color = Color.white;
        if (encima)
            Aro(r, c);
    }

    internal static void Aro(Rect r, Color c)
    {
        _aro ??= Nueve(Hacer(32, 32, (x, y) => Mathf.Clamp01(Dentro(x, y, 10, 0) - Dentro(x, y, 10, 2))));
        GUI.color = c;
        GUI.Label(r, "", _aro);
        GUI.color = Color.white;
    }
}
