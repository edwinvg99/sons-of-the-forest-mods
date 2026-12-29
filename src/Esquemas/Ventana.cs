// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La ventana: 1 qué construir, 2 cómo, 3 mirar el plano y lo que cuesta. Con un botón queda listo para ponerlo.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using RedLoader;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Esquemas;

public class Pantalla : MonoBehaviour
{
    public Pantalla(IntPtr p) : base(p) { }

    private void OnGUI()
    {
        var t = Event.current.type;
        if (t is EventType.Repaint or EventType.MouseDown or EventType.MouseUp or EventType.MouseDrag)
            Ventana.Dibujar();
    }
}
internal static class Ventana
{
    internal static bool Abierta;
    private static GameObject _g;
    private static Plan _p = new() { K = Clase.Casa, An = 4, La = 2, Pi = 1, Techo = 2, Vent = 1, Puerta = 1 };
    private static Molde _m;
    private static List<(int Item, int N)> _n;
    private static Texture2D _t;
    private static float _giro = 148, _abrio;
    private static bool _tira, _leido;
    private static int _hecho = -1;
    private static readonly Dictionary<int, Texture> _ic = new();
    private static List<int> _fav = new();
    private static bool _copias, _web;
    private static int _cual, _pag, _alto;
    private static string _dice;
    private static Build _b, _abre;
    private static int _cuadro;
    private static Vector3 _mira;
    private static Copia Elegida =>
    !_copias ? null : _web ? _b?.C : Copia.Hay.TryGetValue(_cual, out var c) ? c : null;

    internal static Plan P
    {
        get => _p; set
        {
            _p = value.Limpio();
            _m = null;
        }
    }

    internal static void Abrir()
    {
        if (Abierta
            || LocalPlayer.Transform == null
            || !LocalPlayer.IsInWorld
            || LocalPlayer.IsInInventory
            || Interruptor.Apagados)
            return;
        if (!_leido)
        {
            _leido = true;
            if (Config.Ultimo.Value is > 0 and <= Plan.Todos)
                _p = Plan.De(Config.Ultimo.Value).Con(0).Limpio();
            _fav = (Config.Favoritos.Value ?? "").Split(',').Select(x => int.TryParse(x, out int n) ? n : 0).Where(n => n is > 0 and <= Plan.Todos).Take(6).ToList();
        }
        if (_g == null)
        {
            _g = new GameObject("EsquemasVentana");
            UnityEngine.Object.DontDestroyOnLoad(_g);
            _g.hideFlags = HideFlags.HideAndDontSave;
            _g.AddComponent<Pantalla>();
        }
        _g.SetActive(true);
        Copia.Cargar();
        _mira = Camera.main != null ? Camera.main.transform.forward : Vector3.forward;
        if (_copias && _web)
            Builds.Buscar();
        _dice = null;
        Abierta = true;
        _abrio = Time.unscaledTime;
        _tira = false;
        Ruidos.Volumen = Config.Volumen.Value;
        Soltar(true);
        Suena("toma");
    }

    internal static void Cerrar()
    {
        if (!Abierta)
            return;
        Abierta = false;
        if (_g != null)
            _g.SetActive(false);
        Soltar(false);
    }

    internal static void Paso()
    {
        if (Abierta)
        {
            Builds.Paso();
            if (_abre != null && Time.frameCount > _cuadro + 1)
            {
                _b = _abre;
                _abre = null;
                Builds.Abrir(_b, _mira);
                _m = null;
            }
            if (LocalPlayer.Transform == null
            || Input.GetKeyDown(KeyCode.Escape)
            || Time.unscaledTime > _abrio + .25f && Input.GetKeyDown(Config.Tecla.Value))
                Cerrar();
            return;
        }
        if (Config.Tecla.Value != KeyCode.None
            && Input.GetKeyDown(Config.Tecla.Value)
            && Cursor.lockState == CursorLockMode.Locked)
            Abrir();
    }

    private static void Suena(string s) => Ruidos.Golpe(s, .7f);

    private static bool B(Rect r, string s, bool puede = true, bool puesto = false)
    {
        if (!Boton(r, s, puede, puesto))
            return false;
        Suena("clic");
        return true;
    }

    internal static string Nombre_(Clase k) =>
        k switch { Clase.Piso => T("Piso", "Floor"), Clase.Pared => T("Pared", "Wall"), Clase.Techo => T("Techo", "Roof"), Clase.Casa => T("Casa", "House"), Clase.Torre => T("Torre", "Tower"), Clase.Porche => T("Porche", "Porch"), _ => T("Rampa", "Ramp") };
    internal static string Hace(Clase k) =>
        k switch { Clase.Piso => T("La base, o un piso junto a otro", "A base, or a floor next to another"), Clase.Pared => T("Con ventanas o puerta", "With windows or a door"), Clase.Techo => T("Plano o de dos aguas, sobre paredes", "Flat or gable, on top of walls"), Clase.Casa => T("Piso, paredes y techo de una vez", "Floor, walls and roof at once"), Clase.Torre => T("Plataforma alta con columnas", "Raised platform on pillars"), Clase.Porche => T("Piso y techo, sin paredes", "Floor and roof, no walls"), _ => T("Para subir a un piso alto", "To reach a raised floor") };
    internal static string Corto(Plan p) =>
        $"{Nombre_(p.K)} {p.An}" + (p.K is Clase.Pared ? "" : $"×{p.La}") + (p.Pi > 1 ? T($", {p.Pi} pisos", $", {p.Pi} storeys", $"，{p.Pi} 层") : "");

    private static bool Paso_(float x, ref float y, string n, ref int v, int a, int b, string dice)
    {
        Di(new Rect(x, y, 130, 36), n, Texto, Claro);
        int an = v;
        if (B(new Rect(x + 136, y, 44, 36), "−", v > a))
            v--;
        Redonda(new Rect(x + 186, y, 108, 36), Flujo.Hueco);
        Di(new Rect(x + 186, y, 108, 36), dice, Centro, Color.white);
        if (B(new Rect(x + 300, y, 44, 36), "+", v < b))
            v++;
        y += 40;
        return v != an;
    }

    private static bool Cual(float x, ref float y, string n, ref int v, params (int V, string S, bool Va)[] l)
    {
        Di(new Rect(x, y, 344, 22), n, Texto, Claro);
        y += 23;
        int an = v;
        float w = (344 - 6f * (l.Length - 1)) / l.Length;
        for (int i = 0; i < l.Length; i++)
            if (B(new Rect(x + i * (w + 6), y, w, 32), l[i].S, l[i].Va, v == l[i].V))
                v = l[i].V;
        y += 40;
        return v != an;
    }

    private static void Llave(float x, ref float y, string n, RedLoader.ConfigEntry<bool> c)
    {
        var q = new Rect(x, y, 344, 32);
        var e = Event.current;
        bool enc = q.Contains(e.mousePosition);
        Di(new Rect(x, y, 290, 32), n, Texto, enc ? Color.white : Claro);
        Interruptor_(new Rect(q.xMax - 44, y + 4, 44, 24), c.Value, enc);
        if (enc && e.type == EventType.MouseDown && e.button == 0)
        {
            c.Value = !c.Value;
            e.Use();
            Suena("clic");
        }
        y += 36;
    }

    internal static void Dibujar()
    {
        if (!Abierta)
            return;
        Escala(out float an, out float al);
        Flujo.Estilos_();
        const float W = 1180, H = 740;
        var r = new Rect((an - W) / 2, (al - H) / 2, W, H);
        Redonda(r, Fondo, true);
        Raya(new Rect(r.x + 14, r.y, W - 28, 3));
        Di(new Rect(r.x + 24, r.y + 14, 500, 34), T("Esquemas de construcción", "Build schematics"), Titulo, Color.white);
        Di(new Rect(r.xMax - 264, r.y + 14, 240, 34), Manual.Cierra(Config.Tecla.Value), Derecha, Tenue);
        var p = _p;
        bool cambia = false;
        // 1: qué
        var a = Flujo.Columna(new Rect(r.x + 18, r.y + 58, 270, H - 76), 1, T("Qué construir", "What to build"), Flujo.Pone);
        float y = a.y;
        foreach (Clase k in Enum.GetValues(typeof(Clase)))
        {
            var q = new Rect(a.x, y, a.width, 66);
            bool es_ = !_copias && p.K == k;
            if (B(q, "", true, es_))
            {
                p.K = k;
                _copias = false;
                cambia = true;
            }
            Di(new Rect(q.x + 14, q.y + 9, q.width - 20, 24), Nombre_(k), Nombre, Color.white);
            Di(new Rect(q.x + 14, q.y + 35, q.width - 20, 20), Hace(k), Menor, es_ ? Color.white : Tenue);
            y += 72;
        }
        {
            var q = new Rect(a.x, y, a.width, 66);
            if (B(q, "", true, _copias))
            {
                _copias = true;
                _m = null;
                if (!Copia.Hay.ContainsKey(_cual) || !Copia.Mias.Contains(_cual))
                    _cual = Copia.Mias.LastOrDefault();
            }
            Di(new Rect(q.x + 14, q.y + 9, q.width - 20, 24), T("Copias y Builds", "Copies and Builds"), Nombre, Color.white);
            Di(new Rect(q.x + 14, q.y + 35, q.width - 20, 20), T("Lo que construiste, o lo de otros", "What you built, or what others did"), Menor, _copias ? Color.white : Tenue);
        }
        // 2: cómo
        if (_copias)
        {
            Copiar(new Rect(r.x + 300, r.y + 58, 368, H - 76));
            Tercera(r, W, H);
            return;
        }
        a = Flujo.Columna(new Rect(r.x + 300, r.y + 58, 368, H - 76), 2, T("Tamaño y forma", "Size and shape"), Flujo.Hace);
        float x = a.x;
        y = a.y;
        string M(int n) => $"{n}  ({(n * Molde.C).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} m)";
        cambia |= Paso_(x, ref y, T("Ancho", "Width"), ref p.An, 1, 8, M(p.An));
        if (p.K != Clase.Pared)
            cambia |= Paso_(x, ref y, p.K == Clase.Rampa ? T("Largo", "Length") : T("Fondo", "Depth"), ref p.La, 1, 8, M(p.La));
        if (p.K is not (Clase.Piso or Clase.Techo or Clase.Rampa))
            cambia |= Paso_(x, ref y, T("Pisos", "Storeys"), ref p.Pi, 1, 4, p.Pi.ToString());
        y += 4;
        if (p.K is Clase.Casa or Clase.Techo or Clase.Porche or Clase.Torre)
        {
            var l = new List<(int, string, bool)>();
            if (p.K == Clase.Casa)
                l.Add((0, T("Sin techo", "None"), true));
            if (p.K != Clase.Torre)
                l.Add((2, T("Dos aguas", "Gable"), p.DosAguas()));
            l.Add((1, T("Plano", "Flat"), true));
            l.Add((3, T("Baranda", "Railing"), true));
            cambia |= Cual(x, ref y, T("Techo", "Roof"), ref p.Techo, l.ToArray());
            if (!p.DosAguas() && p.K != Clase.Torre)
            {
                Di(new Rect(x, y - 8, 344, 20), T("Dos aguas pide un ancho o un fondo par.", "A gable roof needs an even width or depth."), Menor, Tenue);
                y += 16;
            }
        }
        if (p.K is Clase.Casa or Clase.Pared)
        {
            cambia |= Cual(x, ref y, T("Ventanas", "Windows"), ref p.Vent, (0, T("Ninguna", "None"), true), (1, T("Algunas", "Some"), true), (2, T("Todas", "All"), true));
            cambia |= Cual(x, ref y, T("Entrada", "Entrance"), ref p.Puerta, (0, T("Ninguna", "None"), true), (1, T("Puerta", "Door"), true), (2, T("Abierta", "Open"), true));
        }
        if (p.K is Clase.Casa or Clase.Porche or Clase.Torre)
        {
            bool cabe = p.CabeEscalera;
            cambia |= Cual(x, ref y, cabe
            ? T("Escalera por dentro", "Inside stairs")
            : T("Escalera: pide 2×3 y un piso o techo plano arriba", "Stairs: need 2×3 and a floor or flat roof above"), ref p.Sube, (0, T("Sin escalera", "None"), true), (1, T("Con escalera", "Stairs"), cabe));
        }
        if (p.K == Clase.Rampa)
            Di(new Rect(x, y, 344, 40), T($"Sube {p.La * 1.35f:F1} m. Pegada a un piso, su largo se calcula solo.", $"Climbs {p.La * 1.35f:F1} m. Attached to a floor, its length is set for you.", $"升高 {p.La * 1.35f:F1} 米。连接到地板时，长度会自动计算。"), Flujo.Chico, Tenue);
        // lo que cambia cómo se pone
        y = a.yMax - 212;
        Llave(x, ref y, T("Tomar el tamaño de lo construido", "Match the building's size"), Config.Medir);
        Llave(x, ref y, T("Seguir poniendo el mismo", "Keep placing the same"), Config.Seguir);
        // favoritos: abajo, siempre en el mismo sitio
        y = a.yMax - 128;
        Di(new Rect(x, y, 200, 24), T("Favoritos", "Favourites"), Texto, Claro);
        int id = p.Limpio().Id;
        bool es = _fav.Contains(id);
        if (B(new Rect(x + 204, y - 2, 140, 28), es ? T("Quitar", "Remove") : T("Guardar este", "Save this"), es || _fav.Count < 6))
        {
            if (es)
                _fav.Remove(id);
            else
                _fav.Add(id);
            Config.Favoritos.Value = string.Join(",", _fav);
            Config.Category.SaveToFile(false);
        }
        y += 34;
        for (int i = 0; i < 6; i++)
        {
            var q = new Rect(x + i % 2 * 175, y + i / 2 * 31, 169, 27);
            if (i < _fav.Count)
            {
                var f = Plan.De(_fav[i]);
                if (B(q, Corto(f), true, _fav[i] == id))
                {
                    p = f;
                    cambia = true;
                }
            }
            else
                Redonda(q, Flujo.Hueco);
        }
        if (cambia) P = p;
        Tercera(r, W, H);
    }

    private static void Copiar(Rect r)
    {
        var a = Flujo.Columna(r, 2, _web ? T("Builds de la web", "Builds from the web") : T("Mis copias", "My copies"), Flujo.Hace);
        float y = a.y;
        if (B(new Rect(a.x, y, 169, 34), T("Mis copias", "My copies"), true, !_web))
        {
            _web = false;
            _m = null;
            _dice = null;
        }
        if (B(new Rect(a.x + 175, y, 169, 34), T("Builds de la web", "Web Builds"), true, _web))
        {
            if (!_web)
                Builds.Buscar();
            _web = true;
            _m = null;
            _dice = null;
        }
        y += 42;
        if (_web)
        {
            Web(a, y);
            return;
        }
        Di(new Rect(a.x, y, a.width, 54), T("1. Mira una construcción de troncos.\n2. Abre esta ventana y púlsalo.\n3. Ponla donde quieras.", "1. Look at a log building.\n2. Open this window and press it.\n3. Place it wherever you want.", "1. 看向一座原木建筑。\n2. 打开此窗口并按下按钮。\n3. 放在你想要的地方。"), Flujo.Chico, Claro);
        y += 60;
        bool lleno = Copia.Mias.Count >= 10;
        if (B(new Rect(a.x, y, a.width, 40), T("Copiar lo que estoy mirando", "Copy what I am looking at"), !lleno))
        {
            try
            {
                var c = Copia.Mirada(out _dice);
                if (c != null)
                {
                    _cual = c.Id;
                    _m = null;
                    Suena("toma");
                }
            }
            catch (Exception e)
            {
                _dice = T("No se pudo copiar.", "It could not be copied.");
                RLog.Error("[Esquemas] copiar: " + e);
            }
        }
        y += 44;
        var d = _dice ?? (lleno
        ? T("Caben 10: quita una para copiar otra.", "10 fit: remove one to copy another.")
        : null);
        if (d != null)
            Di(new Rect(a.x, y, a.width, 36), d, Flujo.Chico, Color.white);
        y += 38;
        for (int i = 0; i < Copia.Mias.Count; i++)
        {
            int id = Copia.Mias[i];
            if (!Copia.Hay.TryGetValue(id, out var c))
                continue;
            if (B(new Rect(a.x, y, 244, 30), T($"Copia {i + 1}: {c.Piezas} piezas", $"Copy {i + 1}: {c.Piezas} pieces", $"副本 {i + 1}：{c.Piezas} 个部件"), true, id == _cual))
            {
                _cual = id;
                _m = null;
            }
            if (B(new Rect(a.x + 250, y, 94, 30), T("Quitar", "Remove")))
            {
                c.Olvida();
                if (_cual == id)
                {
                    _cual = Copia.Mias.LastOrDefault();
                    _m = null;
                }
                break;
            }
            y += 34;
        }
        if (Elegida is { } k)
        {
            int n = Copia.Mias.IndexOf(k.Id) + 1;
            if (B(new Rect(a.x, a.yMax - 38, a.width, 38), T("Guardar esta como Build para la web", "Save this one as a web Build")))
                try
                {
                    _dice = T("Guardada: ", "Saved: ") + Builds.Exportar(k, T($"Mi construccion {n}", $"My building {n}", $"我的建筑 {n}"), _giro) + T(". Está en la carpeta de Builds.", ". It is in the Builds folder.");
                    _m = null;
                    Suena("toma");
                }
                catch (Exception e)
                {
                    _dice = T("No se pudo guardar.", "It could not be saved.");
                    RLog.Error("[Esquemas] exportar: " + e);
                }
        }
    }

    private static void Web(Rect a, float y)
    {
        Di(new Rect(a.x, y, a.width, 38), T("Baja un Build de sotf-mods.com, deja el archivo .json en la carpeta y pulsa Actualizar.", "Get a Build from sotf-mods.com, drop the .json file in the folder and press Refresh."), Flujo.Chico, Claro);
        y += 44;
        if (B(new Rect(a.x, y, 169, 32), T("Abrir la carpeta", "Open the folder")))
            Builds.VerCarpeta();
        if (B(new Rect(a.x + 175, y, 169, 32), T("Actualizar", "Refresh"), !Builds.Buscando))
            Builds.Buscar();
        y += 40;
        const int Por = 6;
        var l = Builds.Lista;
        int pags = Math.Max(1, (l.Count + Por - 1) / Por);
        _pag = Mathf.Clamp(_pag, 0, pags - 1);
        if (l.Count == 0)
            Di(new Rect(a.x, y, a.width, 60), Builds.Buscando
            ? T("Buscando…", "Searching…")
            : T("Todavía no hay ninguno.", "There are none yet."), Flujo.ChicoC, Tenue);
        for (int i = 0; i < Por && _pag * Por + i < l.Count; i++)
        {
            var b = l[_pag * Por + i];
            var q = new Rect(a.x, y + i * 40, a.width, 36);
            if (B(q, "", _abre == null, b == _b))
            {
                if (b.C != null || b.Falla != null)
                {
                    _b = b;
                    _m = null;
                }
                else
                {
                    _abre = b;
                    _cuadro = Time.frameCount;
                }
                _alto = 0;
            }
            Di(new Rect(q.x + 10, q.y + 1, 250, 20), b.Nombre, Texto, Color.white);
            Di(new Rect(q.x + 10, q.y + 18, 250, 16), b == _abre ? T("Abriendo…", "Opening…") : b.Autor, Menor, Tenue);
            Di(new Rect(q.x + 256, q.y, 80, 36), T($"{b.Piezas} pzs", $"{b.Piezas} pcs", $"{b.Piezas} 件"), Derecha, Claro);
        }
        y += Por * 40;
        if (pags > 1)
        {
            if (B(new Rect(a.x, y, 44, 28), "‹", _pag > 0))
                _pag--;
            Di(new Rect(a.x + 50, y, 244, 28), $"{_pag + 1} / {pags}", Centro, Claro);
            if (B(new Rect(a.x + 300, y, 44, 28), "›", _pag < pags - 1))
                _pag++;
        }
        y += 32;
        if (_b == null)
            return;
        if (_b.Falla != null)
        {
            Di(new Rect(a.x, y, a.width, 60), _b.Falla, Flujo.Chico, Flujo.Falta);
            return;
        }
        if (_b.C == null)
            return;
        Paso_(a.x, ref y, T("Altura", "Height"), ref _alto, -10, 10, _alto == 0
            ? T("Suelo", "Ground")
            : (_alto * .45f).ToString("+0.0;-0.0", System.Globalization.CultureInfo.InvariantCulture) + " m");
        if (_b.Foto != null && a.yMax - y > 60)
            GUI.DrawTexture(new Rect(a.x, y, a.width, a.yMax - y), _b.Foto, ScaleMode.ScaleAndCrop);
    }

    private static void Tercera(Rect r, float W, float H)
    {
        var copia = Elegida;
        if (_copias && copia == null)
        {
            Flujo.Columna(new Rect(r.x + 680, r.y + 58, W - 698, H - 76), 3, _web ? T("Escoge un Build", "Pick a Build") : T("Sin copias todavía", "No copies yet"), Flujo.Tuyo);
            return;
        }
        Rect a;
        float y;
        if (_m == null)
        {
            _m = copia?.M ?? Casa.Armar(_p);
            _n = Vista.Contar(_m);
            _t = Vista.Pintar(_m, _giro);
        }
        // 3: el plano
        a = Flujo.Columna(new Rect(r.x + 680, r.y + 58, W - 698, H - 76), 3, copia?.Nombre != null ? copia.Nombre
            : copia != null ? T($"Copia de {copia.Piezas} piezas", $"Copy with {copia.Piezas} pieces", $"{copia.Piezas} 个部件的副本")
            : Corto(_p), Flujo.Tuyo);
        var z = new Rect(a.x, a.y - 4, a.width, a.width * Vista.Al / Vista.An);
        Redonda(z, Flujo.Hueco, true);
        GUI.DrawTexture(z, _t);
        var e = Event.current;
        if (e.type == EventType.MouseDown && z.Contains(e.mousePosition))
            _tira = true;
        if (e.type == EventType.MouseUp)
            _tira = false;
        if (e.type == EventType.MouseDrag && _tira)
        {
            _giro -= e.delta.x * .6f;
            _t = Vista.Pintar(_m, _giro);
        }
        Di(new Rect(z.x + 12, z.yMax - 24, z.width - 24, 20), copia != null && copia.Piezas > 1500
        ? T("Es enorme: mientras esté sin terminar pueden bajar los FPS cerca.", "Huge: FPS may drop near it until it is finished.")
        : T("Arrastra para darle la vuelta", "Drag to turn it"), Menor, Tenue);
        y = z.yMax + 10;
        int j = 0;
        for (int i = 0; i < _n.Count && i < 8; i++)
        {
            var (it, n) = _n[i];
            if (!_ic.TryGetValue(it, out var ic))
            {
                try
                {
                    ic = ItemTools.GetIcon(it).Item1;
                }
                catch { }
                _ic[it] = ic;
            }
            var q = new Rect(a.x + j % 2 * 230, y + j / 2 * 46, 224, 42);
            Redonda(q, Flujo.Hueco);
            if (i == 7 && _n.Count > 8)
            {
                Di(q, T($"y {_n.Count - 7} materiales más", $"and {_n.Count - 7} more materials", $"以及另外 {_n.Count - 7} 种材料"), Flujo.ChicoC, Claro);
                break;
            }
            Icono(new Rect(q.x + 6, q.y + 4, 34, 34), ic, Color.white);
            Di(new Rect(q.x + 48, q.y, 52, 42), n.ToString(), Flujo.Cifra, Color.white);
            Di(new Rect(q.x + 98, q.y, 124, 42), Vista.Nombre(it), Flujo.Chico, Claro);
            j++;
        }
        if (Flujo.Grande(new Rect(a.x, a.yMax - 50, a.width, 50), T("Poner este plano", "Place this plan"), Flujo.Tuyo, true))
        {
            if (copia == null)
                Listo();
            else
            {
                if (!copia.Propia)
                {
                    copia = copia.Alta(_alto * .45f);
                    copia.Guarda();
                }
                Listo(copia);
            }
        }
    }

    internal static void Listo(Copia c)
    {
        Cerrar();
        Ruidos.Golpe("empieza", .8f);
        Poner.Empezar(c);
    }

    internal static void Listo()
    {
        Config.Ultimo.Value = _p.Id;
        Config.Category.SaveToFile(false);
        Cerrar();
        Ruidos.Golpe("empieza", .8f);
        Poner.Empezar(_p);
    }

    private static bool DosAguas(this Plan p) => p.An % 2 == 0 || p.La % 2 == 0;
}
