// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los avisos en pantalla y la ventana de la estación: ahora, lo que viene, qué hacer y, si se permite, provocarlo.
using System;
using Comun;
using RedLoader;
using Sons.Atmosphere;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace ClimaExtremo;

public class Pantalla : MonoBehaviour
{
    public Pantalla(IntPtr p) : base(p) { }
    private void OnGUI() =>
    Vista.Dibujar();
}
internal static class Vista
{
    internal static bool Abierta;
    private static int _hoja, _fuerza = 2;
    private static bool _cerca, _fallo;
    private static float _abrio, _cartelHasta, _destello;
    private static string _cartel, _cartel2;
    private static bool _malo;
    private static GameObject _pan;
    private static GUIStyle _gr;
    private static GUIStyle Grande =>
    _gr ??= new GUIStyle(Titulo) { alignment = TextAnchor.MiddleCenter };

    internal static void Olvidar()
    {
        Cerrar();
        _cartel = null;
        _cerca = false;
        _destello = 0;
        if (_pan != null)
            UnityEngine.Object.Destroy(_pan);
        _pan = null;
    }

    internal static void Cartel(string a, string b, bool malo = false)
    {
        _cartel = a;
        _cartel2 = b;
        _malo = malo;
        _cartelHasta = Time.unscaledTime + 6f;
    }

    internal static void Destello(float f) =>
    _destello = Mathf.Max(_destello, f * .8f);

    internal static void Abrir(int h = -1)
    {
        if (Abierta || LocalPlayer.IsInInventory)
            return;
        Abierta = true;
        if (h >= 0)
            _hoja = h;
        _abrio = Time.unscaledTime;
        Soltar(true);
    }

    internal static void Cerrar()
    {
        if (!Abierta)
            return;
        Abierta = false;
        Soltar(false);
    }

    private static bool PuedeProvocar => Clima.Mando && Config.Provocar.Value;

    internal static void Paso(float t)
    {
        if (_destello > 0)
            _destello = Mathf.Max(0, _destello - Time.unscaledDeltaTime * 3.5f);
        if (_cartel != null && t > _cartelHasta)
            _cartel = null;
        bool usa = Input.GetKeyDown(Config.Tecla.Value);
        if (Abierta && (Input.GetKeyDown(KeyCode.Escape) || t > _abrio + .3f && usa))
        {
            Cerrar();
            usa = false;
        }
        _cerca = false;
        if (!Abierta
        && Puesta.Todas.Count > 0
        && Cursor.lockState == CursorLockMode.Locked
        && !LocalPlayer.IsInInventory)
        {
            var c = LocalPlayer.MainCamTr;
            foreach (var o in Puesta.Todas)
                if (o != null && o.Cual == Obra.Estacion)
                {
                    var p = o.transform.position + Vector3.up * 1.4f;
                    if ((p - c.position).sqrMagnitude < 9f && Vector3.Angle(c.forward, p - c.position) < 40f)
                    {
                        _cerca = true;
                        break;
                    }
                }
            if (_cerca && usa)
                Abrir(0);
        }
        bool hace = Abierta || _cerca || _cartel != null || _destello > 0;
        if (hace && _pan == null)
        {
            _pan = new GameObject("ClimaExtremoPantalla");
            UnityEngine.Object.DontDestroyOnLoad(_pan);
            _pan.AddComponent<Pantalla>().useGUILayout = false;
        }
        else if (_pan != null && _pan.activeSelf != hace)
            _pan.SetActive(hace);
    }

    internal static void Dibujar()
    {
        if (LocalPlayer.Transform == null) return;
        Estilos();
        Escala(out float an, out float al);
        try
        {
            float t = Time.unscaledTime;
            if (_destello > 0 && Event.current.type == EventType.Repaint)
                Caja(new Rect(0, 0, an, al), new Color(.92f, .95f, 1f, _destello));
            if (Abierta)
            {
                Ventana(an, al);
                return;
            }
            if (Event.current.type != EventType.Repaint
            || LocalPlayer.IsInInventory
            || Comun.Escena.Hay
            || !Comun.EnPantalla.Si)
                return;
            if (_cerca)
            {
                float x = an / 2, y = al * .66f;
                Caja(new Rect(x - 130, y, 260, 40), new Color(.035f, .042f, .078f, .72f));
                Caja(new Rect(x - 120, y + 7, 26, 26), new Color(.90f, .88f, .82f));
                Di(new Rect(x - 120, y + 7, 26, 26), Comun.Manual.Tecla(Config.Tecla.Value), Centro, new Color(.1f, .1f, .1f));
                Di(new Rect(x - 86, y + 8, 210, 24), T("Ver la estación", "Check the station"), Texto, Color.white);
            }
            if (_cartel != null)
            {
                float a = Mathf.Clamp01(Mathf.Min(_cartelHasta - t, (6f - (_cartelHasta - t)) * 3f)), y = al * .17f, w = Mathf.Max(520, Centro.CalcSize(new GUIContent(_cartel2)).x + 60);
                var c = _malo ? Rojo : Oro;
                c.a = a;
                Caja(new Rect(an / 2 - w / 2, y, w, 66), new Color(.035f, .042f, .078f, .78f * a));
                Caja(new Rect(an / 2 - w / 2, y + 63, w, 3), c);
                DiS(new Rect(an / 2 - w / 2, y + 8, w, 30), _cartel, Grande, c);
                DiS(new Rect(an / 2 - w / 2, y + 37, w, 20), _cartel2, Centro, new Color(1, 1, 1, a));
            }
        }
        catch (Exception ex)
        {
            if (!_fallo)
            {
                _fallo = true;
                RLog.Error("[Clima] pantalla: " + ex);
            }
        }
        finally
        {
            GUI.matrix = Matrix4x4.identity;
        }
    }

    private const float W = 960, H = 610;
    private static Color De(Fenomeno f) =>
    f switch { Fenomeno.Tormenta => new(.95f, .84f, .40f), Fenomeno.Huracan => new(.94f, .45f, .34f), Fenomeno.Inundacion => new(.36f, .64f, .95f), Fenomeno.Sequia => new(.95f, .62f, .28f), Fenomeno.Ventisca => new(.78f, .90f, 1f), Fenomeno.Niebla => new(.68f, .72f, .72f), Fenomeno.Vendaval => new(.52f, .82f, .62f), _ => Verde };

    private static void Ventana(float an, float al)
    {
        var r = new Rect((an - W) / 2, (al - H) / 2, W, H);
        Caja(r, Fondo);
        Caja(new Rect(r.x, r.y, W, 3), Oro);
        Di(new Rect(r.x + 24, r.y + 14, 330, 34), T("Estación meteorológica", "Weather station"), Titulo, Color.white);
        int n = PuedeProvocar ? 3 : 2;
        if (_hoja >= n)
            _hoja = 0;
        string[] h = { T("Pronóstico", "Forecast"), T("Qué hace cada uno", "What each one does"), T("Provocar", "Trigger") };
        float x = r.x + 372;
        for (int i = 0; i < n; i++)
        {
            float w = i == 1 ? 164 : 112;
            if (Boton(new Rect(x, r.y + 16, w, 30), h[i], true, _hoja == i))
                _hoja = i;
            x += w + 8;
        }
        Di(new Rect(r.xMax - 164, r.y + 14, 140, 34), T("Esc para cerrar", "Esc to close"), Derecha, Tenue);
        var z = new Rect(r.x + 20, r.y + 62, W - 40, H - 82);
        if (_hoja == 0)
            Pronostico(z);
        else if (_hoja == 1)
            Guia(z);
        else
            Provoca(z);
    }

    private static void Dato(Rect r, string que, string v, float barra, Color c)
    {
        Caja(r, Tarjeta);
        Di(new Rect(r.x + 14, r.y + 8, r.width - 28, 18), que, Menor, Tenue);
        Di(new Rect(r.x + 14, r.y + 26, r.width - 28, 26), v, Nombre, Color.white);
        Barra(new Rect(r.x + 14, r.yMax - 12, r.width - 28, 4), barra, c);
    }

    private static void Pronostico(Rect z)
    {
        var a = Efectos.A;
        double h = Clima.Hora();
        var e = Clima.M.Actual(h);
        float w = (z.width - 36) / 4, y = z.y;
        float te = 0;
        try
        {
            te = TemperatureManager.Instance._currentAmbientTemperature;
        }
        catch { }
        var we = TheForest.World.WeatherSystem.Instance;
        int ll = we == null || !we.IsRaining ? 0 : (int)we.CurrentRainType;
        float vi = Mathf.Max(a.Viento, we == null ? 0 : we._windIntensity * .35f);
        Dato(new Rect(z.x, y, w, 70), T("Viento", "Wind"), $"{Mathf.Round(6 + vi * 145)} km/h", vi / 1.2f, Verde);
        Dato(new Rect(z.x + (w + 12), y, w, 70), T("Temperatura", "Temperature"), $"{Mathf.Round(te)} °C", Mathf.InverseLerp(-20, 40, te), te < 5 ? Azul : te > 28 ? Lienzo.Rojo : Oro);
        Dato(new Rect(z.x + 2 * (w + 12), y, w, 70), a.Nieve > .15f || we != null && we.IsSnowing ? T("Nieve", "Snow") : T("Lluvia", "Rain"), ll <= 0 ? T("Nada", "None")
        : ll == 1 ? T("Poca", "Light")
        : ll == 2 ? T("Media", "Medium")
        : T("Mucha", "Heavy"), ll / 3f, Azul);
        Dato(new Rect(z.x + 3 * (w + 12), y, w, 70), T("Subida del mar", "Sea rise"), $"{a.Mar:F1} m", a.Mar / 6f, Azul);
        y += 84;
        var c = new Rect(z.x, y, z.width, 112);
        Caja(c, e == null ? Tarjeta : Viva);
        var co = De(e?.Tipo ?? 0);
        Caja(new Rect(c.x, c.y, 5, c.height), co);
        Di(new Rect(c.x + 22, c.y + 10, 200, 18), T("Ahora", "Now"), Menor, Tenue);
        if (e == null)
        {
            Di(new Rect(c.x + 22, c.y + 32, 600, 30), T("Calma", "Calm"), Titulo, Color.white);
            Di(new Rect(c.x + 22, c.y + 68, c.width - 44, 22), T("Buen momento para salir, construir y guardar leña y agua.", "A good time to go out, build, and store wood and water."), Texto, Claro);
        }
        else
        {
            Di(new Rect(c.x + 22, c.y + 28, 600, 30), $"{Textos.Nombre(e.Tipo)} · {Textos.Fuerza(e.Fuerza)}", Titulo, co);
            Di(new Rect(c.x + 22, c.y + 60, c.width - 44, 20), Textos.Avisa(e.Tipo, e.Va(h)) + T(" · termina ", " · ends ") + Textos.Falta(e.Fin - h), Texto, Color.white);
            Di(new Rect(c.x + 22, c.y + 80, c.width - 44, 20), Textos.Consejo(e.Tipo), Texto, Claro);
            Barra(new Rect(c.x + 22, c.yMax - 9, c.width - 44, 4), (float)((h - e.Inicio) / e.Dura), co);
        }
        y += 124;
        Di(new Rect(z.x, y, 400, 20), T("Lo que viene", "Coming up"), Texto, Tenue);
        y += 26;
        int k = 0;
        foreach (var p in Clima.M.Plan)
        {
            if (p.Inicio <= h || k >= 3)
                continue;
            k++;
            var f = new Rect(z.x, y, z.width, 66);
            y += 72;
            bool seguro = p.Inicio - h < 48;
            Caja(f, Tarjeta);
            Caja(new Rect(f.x, f.y, 5, f.height), seguro ? De(p.Tipo) : Tenue);
            Di(new Rect(f.x + 22, f.y + 9, 560, 24), seguro
            ? $"{Textos.Nombre(p.Tipo)} · {Textos.Fuerza(p.Fuerza)}"
            : (Comun.Idioma.Chino
            ? $"可能：{Textos.Nombre(p.Tipo)}"
            : T($"Posible: {Textos.Nombre(p.Tipo)}", $"Possible: {Textos.Nombre(p.Tipo)}")), Nombre, seguro ? Color.white : Claro);
            Di(new Rect(f.x + 22, f.y + 36, 600, 20), seguro
            ? (Comun.Idioma.Chino
            ? $"将持续 {Textos.Dura(p.Dura)}"
            : T($"Durará {Textos.Dura(p.Dura)}", $"Will last {Textos.Dura(p.Dura)}"))
            : T("Todavía está lejos: puede cambiar.", "Still far away: it may change."), Texto, Tenue);
            Di(new Rect(f.xMax - 260, f.y + 20, 240, 26), Textos.Falta(p.Inicio - h), Derecha, Oro);
        }
        if (k == 0)
            Di(new Rect(z.x, y, z.width, 24), Clima.M.Pausa
            ? T("El clima está fijo desde el mod Clima y hora: no vendrá nada.", "The weather is fixed by another mod: nothing is coming.")
            : T("Nada a la vista.", "Nothing in sight."), Texto, Claro);
    }

    private static void Guia(Rect z)
    {
        float w = (z.width - 12) / 2, h = (z.height - 36) / 4;
        for (int i = 1; i <= Motor.Tipos; i++)
        {
            var f = (Fenomeno)i;
            var r = new Rect(z.x + (i - 1) % 2 * (w + 12), z.y + (i - 1) / 2 * (h + 12), w, h);
            Caja(r, Tarjeta);
            Caja(new Rect(r.x, r.y, 5, h), De(f));
            Di(new Rect(r.x + 18, r.y + 8, w - 130, 22), Textos.Nombre(f), Nombre, De(f));
            int v = Clima.M.Vividos[i];
            Di(new Rect(r.xMax - 140, r.y + 8, 126, 22), v == 0 ? ""
            : v == 1 ? T("pasaron 1", "lived through 1")
            : (Comun.Idioma.Chino ? $"经历过 {v} 次" : T($"pasaron {v}", $"lived through {v}")), Derecha, Tenue);
            Di(new Rect(r.x + 18, r.y + 34, w - 34, h - 38), Textos.Hace(f), Parrafo, Claro);
        }
        var q = new Rect(z.x + w + 12, z.y + 3 * (h + 12), w, h);
        Caja(q, Tarjeta);
        Caja(new Rect(q.x, q.y, 5, h), Oro);
        Di(new Rect(q.x + 18, q.y + 8, w - 30, 22), T("Lo que se construye", "What you can build"), Nombre, Oro);
        Di(new Rect(q.x + 18, q.y + 34, w - 34, h - 38), T("Con una estación avisa tres horas antes. El pararrayos recibe los rayos a 45 metros a la redonda. La sirena suena en la base cuando algo empieza.", "A station warns you three hours ahead. The rod takes every strike within 45 metres. The siren sounds at the base when something starts."), Parrafo, Claro);
    }

    private static void Provoca(Rect z)
    {
        Di(new Rect(z.x, z.y, z.width, 20), T("Empieza ya, para todos los jugadores. Lo que estuviera anunciado se corre.", "Starts now, for every player. Whatever was forecast is pushed back."), Texto, Tenue);
        float y = z.y + 34;
        Di(new Rect(z.x, y, 90, 32), T("Fuerza", "Strength"), Texto, Claro);
        for (int i = 1; i <= 3; i++)
            if (Boton(new Rect(z.x + 90 + (i - 1) * 158, y, 150, 32), Textos.Fuerza(i), true, _fuerza == i))
                _fuerza = i;
        y += 50;
        for (int i = 1; i <= Motor.Tipos; i++)
        {
            var r = new Rect(z.x + (i - 1) % 3 * 306, y + (i - 1) / 3 * 62, 294, 50);
            if (Boton(r, Textos.Nombre((Fenomeno)i), true, Clima.Ahora?.Tipo == (Fenomeno)i))
            {
                Clima.M.Lanzar((Fenomeno)i, _fuerza, Clima.Hora());
                Cerrar();
                return;
            }
        }
        if (Boton(new Rect(z.x, y + 206, 294, 44), T("Que vuelva la calma", "Bring back the calm"), Clima.Ahora != null))
        {
            Clima.M.Cortar(Clima.Hora());
            Cerrar();
        }
    }
}
