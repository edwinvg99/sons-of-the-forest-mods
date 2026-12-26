// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using System;
using System.Collections.Generic;
using RedLoader;
using Sons.Input;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Agricultura;
/// <summary>La ventana de la bolsa de cultivo, con cinco pestañas: las semillas y sus variedades, los abonos y remedios, un resumen del huerto, sus cuentas y la guía. Sin tener la bolsa se abre solo con la guía. La misma ventana sirve para la compostera, el silo, el secadero y el armario de semillas.</summary>
public partial class Bolsa : MonoBehaviour
{
    public Bolsa(IntPtr p) : base(p) { }
    private static Bolsa _yo;
    private static bool _pedida, _fallo, _fuego;
    private static float _hasta, _proxCuenta, _proxFuego, _abrio;
    private static int _hoja, _total, _secas, _listas, _creciendo, _muertas, _enfermas, _maleza, _cansadas, _estacion;
    private static double _pronto;
    private static Parcela _comp;
    internal static bool Abierta => _yo != null && _yo.enabled;

    /// <summary>Desde la mochila: primero se guarda la mochila y luego se abre la ventana.</summary>
    internal static void DesdeMochila()
    {
        _pedida = true;
        _hasta = Time.unscaledTime + 4f;
        LocalPlayer.Inventory.Close(false);
    }

    internal static void Pendiente()
    {
        if (!_pedida)
            return;
        if (Time.unscaledTime > _hasta)
        {
            _pedida = false;
            return;
        }
        if (LocalPlayer.IsInWorld && Cursor.lockState == CursorLockMode.Locked)
        {
            _pedida = false;
            Abrir();
        }
    }

    /// <summary>La ventana de algo construido: compostera, silo, secadero o armario de semillas.</summary>
    internal static void AbrirDe(Parcela p)
    {
        if (Abierta)
            return;
        _comp = p;
        _vistos.Clear();
        _pag = 0;
        if (p.Tipo == Clase.Semillero)
        {
            _cual = Semillas.Elegida;
            if (Semillas.Hay(_cual) == 0)
                foreach (var l in Motor.Lotes(p))
                {
                    _cual = l.Cultivo;
                    break;
                }
        }
        Mostrar();
    }

    /// <summary>El silo y el secadero no necesitan la bolsa: guardan frutos, no semillas.</summary>
    private static bool PideBolsa => _comp != null && _comp.Tipo is Clase.Compostera or Clase.Semillero;

    internal static void Abrir()
    {
        if (Abierta) return;
        _comp = null;
        Mostrar();
    }

    private static void Mostrar()
    {
        if (PideBolsa && !Semillas.TengoBolsa)
        {
            _comp = null;
            Huerto.Avisar(T("Necesitas una bolsa de cultivo: 2 telas y 1 cuerda.", "You need a seed bag: 2 cloth and 1 rope."));
            return;
        }
        if (_yo == null)
        {
            var g = new GameObject("AgroBolsa");
            DontDestroyOnLoad(g);
            g.hideFlags = HideFlags.HideAndDontSave;
            _yo = g.AddComponent<Bolsa>();
            _yo.useGUILayout = false;
        }
        if (SoloGuia)
        {
            _hoja = HojaGuia;
            _forzada = true;
        }
        else if (_forzada)
        {
            _forzada = false;
            _hoja = 0;
        }
        Cartel.Quitar();
        _yo.enabled = true;
        _fallo = false;
        _proxCuenta = _proxFuego = 0;
        _abrio = Time.unscaledTime;
        try
        {
            InputSystem.SetState(InputState.Locked, true);
        }
        catch { }
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    internal static void Cerrar()
    {
        _pedida = false;
        if (!Abierta)
            return;
        _yo.enabled = false;
        _comp = null;
        try
        {
            InputSystem.SetState(InputState.Locked, false);
        }
        catch { }
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    internal static void Paso()
    {
        float t = Time.unscaledTime;
        if (Input.GetKeyDown(KeyCode.Escape)
        || t > _abrio + .3f
        && (Input.GetKeyDown(Huerto.TeclaB) || _comp != null && Input.GetKeyDown(Huerto.Tecla))
        || LocalPlayer.Transform == null
        || PideBolsa && !Semillas.TengoBolsa
        || _comp != null && Huerto.M.PorNum(_comp.Num) != _comp)
        {
            Cerrar();
            return;
        }
        if (_comp == null)
        {
            if (SoloGuia)
                _hoja = HojaGuia;
            else if (Input.GetKeyDown(KeyCode.Tab))
            {
                _hoja = (_hoja + 1) % 5;
                _proxCuenta = 0;
            }
            if (_hoja == 0)
                for (int i = 0; i < Motor.Fichas.Length; i++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                        Elegir((byte)(i + 1));
            if (_hoja == HojaGuia)
                for (int i = 0; i < Temas; i++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                    {
                        _tema = i;
                        _proxCuenta = 0;
                    }
        }
        if (t >= _proxCuenta)
        {
            _proxCuenta = t + .5f;
            Contar();
        }
        if (_hoja == 1 && _comp == null && t >= _proxFuego)
        {
            _proxFuego = t + 1.5f;
            _fuego = Semillas.FuegoCerca();
        }
    }

    private static void Elegir(byte c)
    {
        if (Semillas.Hay(c) > 0)
        {
            Semillas.Elegida = c;
            Semillas.Modo = 0;
        }
    }

    private static readonly Dictionary<int, int> _tengo = new();

    private static int Tengo(int id)
    {
        if (!_tengo.TryGetValue(id, out int n))
            _tengo[id] = n = Objetos.Tengo(id);
        return n;
    }

    /// <summary>Lo que se muestra se cuenta dos veces por segundo, no en cada dibujo.</summary>
    private static void Contar()
    {
        _tengo.Clear();
        if (_comp == null && _hoja == HojaGuia)
        {
            ArmarGuia();
            return;
        }
        _total = _secas = _listas = _creciendo = _muertas = _enfermas = _maleza = _cansadas = 0;
        _pronto = double.MaxValue;
        _estacion = Huerto.Tiempo().Estacion & 3;
        Array.Clear(_enSilos);
        _secasHay = 0;
        var m = Huerto.M;
        if (_comp != null)
        {
            m.Crecer(_comp, Huerto.Hora(), Huerto.Tiempo());
            return;
        }
        foreach (var p in m.Parcelas)
        {
            if (p.Tipo == Clase.Silo)
                for (int i = 1; i <= 9; i++)
                    _enSilos[i] += p.Cosas[i];
            else if (p.Tipo == Clase.Secadero)
                _secasHay += p.Cosas[0];
            if (p.Tipo != Clase.Bancal)
                continue;
            _total++;
            if (m.ConSuelo && p.Nutri < Motor.Cansada)
                _cansadas++;
            if (p.Muerta)
            {
                _muertas++;
                continue;
            }
            if (p.Plaga == Plaga.Maleza)
                _maleza++;
            else if (p.Plaga != 0)
                _enfermas++;
            if (p.Cultivo == 0)
                continue;
            if (p.Madura)
            {
                _listas++;
                continue;
            }
            _creciendo++;
            if (m.ConSed && p.Agua < Motor.Poca)
                _secas++;
            var f = Motor.De(p.Cultivo);
            double v = m.Ritmo * Motor.Epoca(f, _estacion, p.Genes) * (1 + .05 * Genes.De(p.Genes, Genes.Rapida)) * m.Tierra(f, p);
            if (v > .001)
                _pronto = Math.Min(_pronto, (1 - p.Avance) * f.Dias / v);
        }
    }

    // ---------- dibujo ----------
    private static readonly Color Fondo = new(.045f, .052f, .088f, .975f), Tarjeta = new(.085f, .098f, .155f, 1f), Viva = new(.140f, .158f, .262f, 1f), Oro = new(.56f, .64f, 1f), Tenue = new(.60f, .65f, .78f), Verde = new(.52f, .82f, .42f), Rojo = new(.94f, .45f, .34f), Azul = new(.42f, .70f, .96f), Ambar = new(.96f, .70f, .32f);
    private static readonly Color[] Tono = { default, new(1f, .86f, .42f), new(.93f, .76f, .52f), new(1f, .42f, .32f), new(1f, .64f, .26f), new(.70f, .88f, .46f), new(.80f, .50f, .40f), new(1f, .58f, .22f), new(1f, .34f, .24f), new(.90f, .52f, .68f) };

    private static Color DeColor(byte c, bool viva)
    {
        var t = Tono[c];
        t.a = viva ? 1f : .35f;
        return t;
    }

    private static GUIStyle _t, _n, _p, _c, _d, _g, _m, _mc;

    private static void Estilos()
    {
        if (_t != null)
            return;
        GUIStyle E(int s, TextAnchor a, bool n) => new(GUI.skin.label) { fontSize = s, alignment = a, fontStyle = n ? FontStyle.Bold : FontStyle.Normal, wordWrap = false, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
        _t = E(25, TextAnchor.MiddleLeft, true);
        _n = E(18, TextAnchor.MiddleLeft, true);
        _p = E(14, TextAnchor.MiddleLeft, false);
        _c = E(14, TextAnchor.MiddleCenter, true);
        _d = E(14, TextAnchor.MiddleRight, false);
        _g = E(26, TextAnchor.MiddleCenter, true);
        _m = E(12, TextAnchor.MiddleLeft, false);
        _mc = E(12, TextAnchor.MiddleCenter, false);
    }

    private static void Caja(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private static void Di(Rect r, string s, GUIStyle e, Color c)
    {
        GUI.color = c;
        GUI.Label(r, s, e);
        GUI.color = Color.white;
    }

    private static bool Boton(Rect r, string s, bool puede, bool puesto = false)
    {
        var e = Event.current;
        bool enc = puede && r.Contains(e.mousePosition);
        Caja(r, puesto ? Oro
        : !puede ? new Color(.105f, .115f, .165f)
        : enc ? new Color(.27f, .30f, .54f)
        : new Color(.165f, .190f, .310f));
        Di(r, s, _c, puesto ? new Color(.04f, .05f, .14f) : puede ? Color.white : new Color(.42f, .45f, .56f));
        if (!enc || e.type != EventType.MouseDown || e.button != 0)
            return false;
        e.Use();
        _proxCuenta = 0;
        return true;
    }

    internal static string Epoca(int e) =>
        e switch { 0 => T("primavera", "spring"), 1 => T("verano", "summer"), 2 => T("otoño", "autumn"), _ => T("invierno", "winter") };
    private const float W = 1000, H = 668;

    private void OnGUI()
    {
        if (LocalPlayer.Transform == null
            || Event.current.type is not (EventType.Repaint or EventType.MouseDown))
            return;
        Estilos();
        float k = Mathf.Max(.8f, Screen.height / 1080f), an = Screen.width / k, al = Screen.height / k;
        var r = new Rect((an - W) / 2, (al - H) / 2, W, H);
        try
        {
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
            Caja(r, Fondo);
            Caja(new Rect(r.x, r.y, W, 3), Oro);
            Di(new Rect(r.x + 24, r.y + 14, 400, 34), _comp == null
            ? SoloGuia ? T("Guía del huerto", "Farming guide") : T("Bolsa de cultivo", "Seed bag")
            : _comp.Tipo switch { Clase.Silo => "Silo", Clase.Secadero => T("Secadero", "Drying rack"), Clase.Semillero => T("Armario de semillas", "Seed cabinet"), _ => T("Compostera", "Compost bin") }, _t, Color.white);
            Di(new Rect(r.xMax - 324, r.y + 14, 300, 34), T("Esc para cerrar", "Esc to close"), _d, Tenue);
            if (_comp != null)
            {
                switch (_comp.Tipo)
                {
                    case Clase.Silo:
                        Silo(r);
                        break;
                    case Clase.Secadero:
                        Secadero(r);
                        break;
                    case Clase.Semillero:
                        Semillero(r);
                        break;
                    default:
                        Compostera(r);
                        break;
                }
                return;
            }
            if (!SoloGuia)
            {
                float px = r.x + 236;
                for (int i = 0; i < 5; i++)
                {
                    float pw = i switch { 0 => 100, 1 => 150, 2 => 106, 3 => 92, _ => 84 };
                    if (Boton(new Rect(px, r.y + 16, pw, 30), i switch { 0 => T("Semillas", "Seeds"), 1 => T("Abonos y remedios", "Soil & remedies"), 2 => T("Tu huerto", "Your garden"), 3 => T("Cuentas", "Records"), _ => T("Guía", "Guide") }, true, _hoja == i))
                    {
                        _hoja = i;
                        _proxCuenta = 0;
                    }
                    px += pw + 8;
                }
            }
            float y = r.y + 62;
            if (_hoja == 0)
            {
                for (byte c = 1; c <= Motor.Fichas.Length; c++, y += 64)
                    Fila(new Rect(r.x + 20, y, W - 40, 59), c);
                Di(new Rect(r.x + 24, y + 2, W - 48, 20), T("Las semillas de una mata bien cuidada a veces salen mejores. Dos variedades juntas se cruzan.", "Seeds from well-kept plants sometimes improve. Two varieties side by side will cross."), _p, Tenue);
            }
            else if (_hoja == 1)
            {
                foreach (var m in Semillas.Mezclas)
                {
                    Preparado(new Rect(r.x + 20, y, W - 40, 104), m);
                    y += 112;
                }
                Di(new Rect(r.x + 24, y, W - 48, 20), T($"Los abonos se echan mirando la parcela: [{Huerto.TeclaB}] para escoger y [{Huerto.Tecla}] para echar.", $"To use a fertilizer, look at a plot: [{Huerto.TeclaB}] to choose and [{Huerto.Tecla}] to apply."), _p, Tenue);
            }
            else if (_hoja == 2)
                Resumen(r, y);
            else if (_hoja == HojaGuia)
                Guia(r, y);
            else Cuentas(r, y);
        }
        catch (Exception ex)
        {
            if (!_fallo)
            {
                _fallo = true;
                RLog.Error("[Agro] bolsa: " + ex);
            }
        }
        finally { GUI.matrix = Matrix4x4.identity; }
    }

    private static string Un(double d, bool coma = false)
    {
        string s = d.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
        return coma ? s.Replace('.', ',') : s;
    }

    private static string Tiempo(double d) =>
        d < 1
        ? T($"{Math.Max(1, (int)Math.Round(d * 24))} h", $"{Math.Max(1, (int)Math.Round(d * 24))} h")
        : T($"{Un(d, true)} días", $"{Un(d)} days");

    private static void Dato(float x, float y, float w, int n, string s, Color c)
    {
        Di(new Rect(x, y, w, 32), n.ToString(), _g, c);
        Di(new Rect(x, y + 34, w, 20), s, _c, Tenue);
    }

    private static void Dibujo_(Rect r, string icono, Color c)
    {
        var ic = Dibujo.IconoDe(icono);
        if (ic == null)
            return;
        GUI.color = c;
        GUI.DrawTexture(r, ic, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
    }

    // ---------- semillas ----------
    private static void Fila(Rect r, byte c)
    {
        var f = Motor.De(c);
        var lote = Semillas.Puesta(c);
        int hay = Semillas.Hay(c), id = Objetos.DeCultivo(c), fr = Tengo(id), tipos = Semillas.Lotes(c).Count;
        ushort g = lote?.G ?? 0;
        bool puesta = Semillas.Elegida == c && hay > 0 && Semillas.Modo == 0;
        Caja(r, puesta ? Viva : Tarjeta);
        if (puesta)
            Caja(new Rect(r.x, r.y, 4, r.height), Oro);
        var tono = Tono[c];
        tono.a = hay > 0 || fr > 0 ? 1f : .35f;
        Dibujo_(new Rect(r.x + 12, r.y + 6, 47, 47), "icono_" + Objetos.De(id).Clave, tono);
        float x = r.x + 70, y1 = r.y + 7, y2 = r.y + 31;
        Di(new Rect(x, y1, 130, 24), T(f.Es, f.En), _n, hay > 0 ? Color.white : Tenue);
        Di(new Rect(x, y2, 130, 20), T(hay == 1 ? "1 semilla" : hay == 0 ? "sin semillas" : $"{hay} semillas", hay == 1 ? "1 seed" : hay == 0 ? "no seeds" : $"{hay} seeds"), _p, hay > 0 ? Oro : Tenue);
        double v = Motor.Epoca(f, _estacion, g), dias = f.Dias / (v * (1 + .05 * Genes.De(g, Genes.Rapida)) * Math.Max(.01, Huerto.M.Ritmo));
        x = r.x + 206;
        Di(new Rect(x, y1, 160, 22), T($"Madura en {Un(dias, true)} días", $"Ripens in {Un(dias)} days"), _p, v < .3 ? Rojo : v < .9 ? Ambar : Verde);
        Di(new Rect(x, y2, 160, 20), v < .3 ? T("No es su época", "Wrong season")
        : v < .9 ? T("Va lento en esta época", "Slow this season")
        : T("Buena época", "Good season"), _p, Tenue);
        x = r.x + 378;
        Di(new Rect(x, y1, 100, 22), !Huerto.M.ConSed ? ""
        : f.Sed < 1.75f ? T("Mucha agua", "Lots of water")
        : f.Sed < 2.3f ? T("Agua normal", "Normal water")
        : T("Poca agua", "Little water"), _p, Azul);
        Di(new Rect(x, y2, 100, 20), T($"Da {f.Min} a {f.Max}", $"Yields {f.Min}-{f.Max}"), _p, Tenue);
        x = r.x + 486;
        if (lote != null)
        {
            if (tipos > 1)
            {
                if (Boton(new Rect(x, y1 + 1, 24, 20), "<", true))
                    Semillas.OtraVariedad(c, -1);
                if (Boton(new Rect(x + 180, y1 + 1, 24, 20), ">", true))
                    Semillas.OtraVariedad(c, 1);
                Di(new Rect(x + 24, y1, 156, 22), T($"variedad {Semillas.Lotes(c).IndexOf(lote) + 1} de {tipos} · hay {lote.N}", $"variety {Semillas.Lotes(c).IndexOf(lote) + 1} of {tipos} · {lote.N} left"), _mc, Color.white);
            }
            else
                Di(new Rect(x, y1, 204, 22), Genes.Suma(g) == 0
                ? T("semilla común", "common seed")
                : T("variedad mejorada", "improved variety"), _mc, Genes.Suma(g) == 0 ? Tenue : Color.white);
            for (int i = 0; i < Genes.Cuantos; i++)
            {
                float x0 = x + i * 52;
                Di(new Rect(x0, y2 - 2, 48, 15), Semillas.Cualidad(i), _mc, Genes.De(g, i) > 0 ? Verde : Tenue);
                for (int k = 0; k < Genes.Max; k++)
                    Caja(new Rect(x0 + 4 + k * 8, y2 + 14, 6, 5), k < Genes.De(g, i) ? Verde : new Color(1, 1, 1, .13f));
            }
        }
        if (Boton(new Rect(r.xMax - 252, r.y + 15, 116, 29), puesta ? T("Se siembra", "Planting") : T("Sembrar", "Plant this"), hay > 0, puesta))
            Elegir(c);
        if (Boton(new Rect(r.xMax - 128, r.y + 15, 116, 29), T($"Semillas ({fr})", $"Seeds ({fr})"), fr > 0 && hay < Semillas.Tope))
            Semillas.Sacar(c);
        if (Event.current.type == EventType.Repaint
        && new Rect(r.xMax - 128, r.y + 15, 116, 29).Contains(Event.current.mousePosition))
            Pista(new Rect(r.xMax - 268, r.y + 44, 256, 20), T("Saca 2 semillas de un fruto", "Take 2 seeds from one fruit"));
    }

    private static void Pista(Rect r, string s)
    {
        Caja(r, new Color(0, 0, 0, .85f));
        Di(r, s, _mc, Oro);
    }

    // ---------- abonos y remedios ----------
    private static void Preparado(Rect r, Semillas.Mezcla m)
    {
        int hay = Semillas.Dosis(m.Cual);
        bool abono = m.Cual <= Semillas.Hueso, puesto = abono && Semillas.Modo == m.Cual && hay > 0;
        Caja(r, puesto ? Viva : Tarjeta);
        if (puesto)
            Caja(new Rect(r.x, r.y, 4, r.height), Oro);
        Dibujo_(new Rect(r.x + 14, r.y + 14, 76, 76), "dosis_" + m.Clave, new Color(1, 1, 1, hay > 0 ? 1f : .4f));
        float x = r.x + 108;
        Di(new Rect(x, r.y + 12, 260, 26), T(m.Es, m.En), _n, hay > 0 ? Color.white : Tenue);
        Di(new Rect(x + 270, r.y + 14, 160, 24), T(hay == 1 ? "1 dosis" : $"{hay} dosis", hay == 1 ? "1 dose" : $"{hay} doses"), _p, hay > 0 ? Oro : Tenue);
        Di(new Rect(x, r.y + 42, 520, 20), T(m.HaceEs, m.HaceEn), _p, Verde);
        Di(new Rect(x, r.y + 66, 520, 20), T(m.OjoEs, m.OjoEn), _p, !abono && Tengo(Objetos.Rociador) > 0 ? Tenue : Ambar);
        float bx = r.xMax - 244;
        if (m.De != 0)
        {
            int de = Tengo(m.De);
            bool falta = m.ConFuego && !_fuego;
            if (Boton(new Rect(bx, r.y + (abono ? 14 : 28), 230, 30), T($"Preparar {m.Salen}", $"Make {m.Salen}"), de >= m.Cuantos && !falta && hay + m.Salen <= Semillas.Tope))
                Semillas.Preparar(m);
            Di(new Rect(bx, r.y + (abono ? 45 : 59), 230, 18), T($"{m.DeEs} (tienes {de})", $"{m.DeEn} (you have {de})"), _mc, de < m.Cuantos ? Rojo : falta ? Ambar : Tenue);
        }
        else
            Di(new Rect(bx, r.y + 20, 230, 20), T(m.DeEs, m.DeEn), _mc, Tenue);
        if (abono
        && Boton(new Rect(bx, r.y + 66, 230, 28), puesto ? T("Listo para echar", "Ready to apply") : T("Echar este", "Use this one"), hay > 0, puesto))
            Semillas.Modo = puesto ? 0 : m.Cual;
    }

    // ---------- el huerto ----------
    private static void Resumen(Rect r, float y)
    {
        Caja(new Rect(r.x + 20, y, W - 40, 176), Tarjeta);
        float x = r.x + 36, cw = (W - 72) / 4;
        if (_total == 0)
            Di(new Rect(x, y + 60, W - 72, 24), T("Todavía no hay parcelas. Golpea la tierra tres veces con la azada.", "No plots yet. Hit the soil three times with the hoe."), _c, Tenue);
        else
        {
            Dato(x, y + 10, cw, _total, T("parcelas", "plots"), Color.white);
            Dato(x + cw, y + 10, cw, _creciendo, T("creciendo", "growing"), Verde);
            Dato(x + 2 * cw, y + 10, cw, _listas, T("para cosechar", "to harvest"), Oro);
            Dato(x + 3 * cw, y + 10, cw, _muertas, T("secas", "withered"), _muertas > 0 ? Rojo : Tenue);
            Dato(x, y + 78, cw, _secas, T("con sed", "thirsty"), _secas > 0 ? Rojo : Tenue);
            Dato(x + cw, y + 78, cw, _enfermas, T("enfermas", "sick"), _enfermas > 0 ? Rojo : Tenue);
            Dato(x + 2 * cw, y + 78, cw, _maleza, T("con maleza", "weedy"), _maleza > 0 ? Ambar : Tenue);
            Dato(x + 3 * cw, y + 78, cw, _cansadas, T("con la tierra cansada", "with tired soil"), _cansadas > 0 ? Ambar : Tenue);
        }
        Di(new Rect(x, y + 148, W - 72, 20), T("Estamos en ", "It is ") + Epoca(_estacion) + (_creciendo > 0 && _pronto < 1000
            ? T($"  ·  la próxima cosecha, en {Tiempo(_pronto)}", $"  ·  next harvest in {Tiempo(_pronto)}")
            : ""), _p, Tenue);
        y += 190;
        Di(new Rect(x, y, 400, 24), T("CÓMO CUIDARLO", "HOW TO KEEP IT HEALTHY"), _n, Oro);
        y += 34;
        foreach (var (a, b) in Consejos())
        {
            Di(new Rect(x, y, 170, 22), a, _n, Color.white);
            Di(new Rect(x + 176, y, W - 240, 22), b, _p, Tenue);
            y += 42;
        }
    }

    private static (string, string)[] Consejos() => new[] {
        (T("Rota", "Rotate"), T("No siembres seguido la misma familia: maíz y caña; papa, tomate y ají. Cansa la tierra y trae pulgón.", "Don't repeat a family: corn and cane; potato, tomato and chili. It tires the soil and brings aphids.")),
        (T("Siembra fríjol", "Plant beans"), T("Es el único que le devuelve nutrientes a la tierra. Va bien después del maíz.", "The only crop that gives nutrients back. Great after corn.")),
        (T("Abona", "Fertilize"), T("Compost para todo, ceniza si la tierra es ácida, harina de huesos si está agotada.", "Compost for everything, ash if the soil is acidic, bone meal if it is worn out.")),
        (T("Riega sin pasarte", "Don't overwater"), T("La tierra encharcada da hongo. Si lo ves (manchas blancas), déjala secar un poco o usa remedio de cebolla.", "Soaked soil brings fungus. If you see white patches, let it dry a bit or use onion remedy.")),
        (T("Revisa a menudo", "Check often"), T("El hongo y el pulgón pasan de una parcela a la de al lado. Cúralos pronto y arranca la maleza.", "Fungus and aphids spread to the next plot. Treat them early and pull the weeds.")),
        (T("Guarda la mejor", "Keep the best"), T("Siembra las semillas mejoradas y pon juntas dos variedades del mismo cultivo para cruzarlas.", "Plant improved seeds, and put two varieties of the same crop side by side to cross them.")),
        (T("Mide la tierra", "Measure"), T("Con el medidor en la mochila ves los nutrientes y la acidez de cada parcela.", "With the soil meter in your backpack you can see each plot's nutrients and acidity.")) };

    // ---------- las cuentas ----------
    private static readonly int[] _enSilos = new int[10];
    private static int _secasHay;

    private static void Cuentas(Rect r, float y)
    {
        var l = Huerto.M.Libro;
        uint tot = 0, mayor = 1;
        for (int i = 1; i <= 9; i++)
        {
            tot += l.Frutos[i];
            mayor = Math.Max(mayor, l.Frutos[i]);
        }
        float x = r.x + 20, cw = (W - 40) / 5;
        Caja(new Rect(x, y, W - 40, 80), Tarjeta);
        Dato(x, y + 12, cw, (int)tot, T("frutos recogidos", "items harvested"), Oro);
        Dato(x + cw, y + 12, cw, (int)l.Cosechas, T("cosechas", "harvests"), Color.white);
        Dato(x + 2 * cw, y + 12, cw, (int)l.Maquina, T("los recogió la máquina", "picked by machine"), Azul);
        Dato(x + 3 * cw, y + 12, cw, (int)l.Secos, T("porciones secadas", "portions dried"), Ambar);
        Dato(x + 4 * cw, y + 12, cw, (int)l.Perdidas, T("matas perdidas", "plants lost"), l.Perdidas > 0 ? Rojo : Tenue);
        y += 94;
        float aw = 560;
        Di(new Rect(x + 4, y, 300, 24), T("LO QUE HA DADO CADA CULTIVO", "WHAT EACH CROP HAS GIVEN"), _n, Oro);
        Di(new Rect(x + aw - 120, y + 2, 110, 20), T("en los silos", "in the silos"), _d, Tenue);
        float y0 = y + 32;
        for (byte c = 1; c <= 9; c++, y0 += 47)
        {
            Caja(new Rect(x, y0, aw, 42), Tarjeta);
            var f = Motor.De(c);
            Dibujo_(new Rect(x + 8, y0 + 4, 34, 34), "icono_" + Objetos.De(Objetos.DeCultivo(c)).Clave, DeColor(c, l.Frutos[c] > 0));
            Di(new Rect(x + 52, y0, 110, 42), T(f.Es, f.En), _p, l.Frutos[c] > 0 ? Color.white : Tenue);
            var b = new Rect(x + 164, y0 + 14, 250, 14);
            Caja(b, new Color(1, 1, 1, .08f));
            if (l.Frutos[c] > 0)
                Caja(new Rect(b.x, b.y, Mathf.Max(3, b.width * l.Frutos[c] / mayor), b.height), Verde);
            Di(new Rect(x + 424, y0, 60, 42), l.Frutos[c].ToString(), _p, l.Frutos[c] > 0 ? Color.white : Tenue);
            Di(new Rect(x + aw - 70, y0, 60, 42), _enSilos[c] > 0 ? _enSilos[c].ToString() : "—", _d, _enSilos[c] > 0 ? Oro : Tenue);
        }
        float gx = x + aw + 14, gw = W - 40 - aw - 14;
        Di(new Rect(gx + 4, y, gw, 24), T("RECOGIDO EN DOS SEMANAS", "PICKED IN TWO WEEKS"), _n, Oro);
        var g = new Rect(gx, y + 32, gw, 246);
        Caja(g, Tarjeta);
        int alto = 1, hoy = l.PorDia[Libro.Dias - 1], suma = 0;
        foreach (int d in l.PorDia)
        {
            alto = Math.Max(alto, d);
            suma += d;
        }
        float bw = (gw - 32) / Libro.Dias, piso = g.yMax - 34, sube = 168;
        Caja(new Rect(g.x + 14, piso, gw - 28, 1), new Color(1, 1, 1, .25f));
        for (int i = 0; i < Libro.Dias; i++)
        {
            int d = l.PorDia[i];
            if (d == 0)
                continue;
            float h = Mathf.Max(3, sube * d / alto);
            var q = new Rect(g.x + 16 + i * bw + 2, piso - h, bw - 4, h);
            Caja(q, i == Libro.Dias - 1 ? Oro : Verde);
            if (d == alto || i == Libro.Dias - 1)
                Di(new Rect(q.x - 12, q.y - 18, q.width + 24, 16), d.ToString(), _mc, Color.white);
        }
        Di(new Rect(g.x + 16, piso + 6, 160, 18), T("hace 13 días", "13 days ago"), _m, Tenue);
        Di(new Rect(g.xMax - 116, piso + 6, 100, 18), T("hoy", "today"), _d, Tenue);
        if (suma == 0)
            Di(new Rect(g.x, g.y + 90, gw, 22), T("Nada todavía.", "Nothing yet."), _c, Tenue);
        float yy = g.yMax + 14;
        Caja(new Rect(gx, yy, gw, 144), Tarjeta);
        int silos = 0;
        foreach (int n in _enSilos)
            silos += n;
        foreach (var (a, b) in new[] { (T("Recogido hoy", "Picked today"), hoy.ToString()), (T("En dos semanas", "In two weeks"), suma.ToString()), (T("Guardado en silos", "Stored in silos"), silos.ToString()), (T("Verdura seca lista", "Dried and ready"), _secasHay.ToString()) })
        {
            yy += 8;
            Di(new Rect(gx + 16, yy, gw - 100, 26), a, _p, Tenue);
            Di(new Rect(gx + gw - 96, yy, 80, 26), b, _d, Color.white);
            yy += 25;
        }
    }

    // ---------- el silo y el secadero ----------
    private static void Nivel(float x, float y, int hay, int cabe, Color c)
    {
        var b = new Rect(x, y, 560, 18);
        Caja(b, new Color(1, 1, 1, .10f));
        Caja(new Rect(b.x, b.y, b.width * hay / Math.Max(1, cabe), b.height), c);
    }

    private static void Ojo(Rect r) =>
        Di(new Rect(r.x + 24, r.yMax - 32, W - 48, 20), T("Si lo desarmas, se pierde lo que tenga guardado.", "If you dismantle it, everything stored in it is lost."), _p, Ambar);

    private static void Silo(Rect r)
    {
        var p = _comp;
        int hay = Motor.Dentro_(p), libre = Motor.Libre(p), llevo = 0;
        for (byte c = 1; c <= 9; c++)
            llevo += Tengo(Objetos.DeCultivo(c));
        float y = r.y + 62, x = r.x + 36;
        Caja(new Rect(r.x + 20, y, W - 40, 84), Tarjeta);
        Di(new Rect(x, y + 12, 600, 22), T($"Guardado: {hay} de {Motor.CabeSilo}", $"Stored: {hay} of {Motor.CabeSilo}") + (libre == 0 ? T("  ·  está lleno", "  ·  it's full") : ""), _p, libre == 0 ? Ambar : Color.white);
        Nivel(x, y + 42, hay, Motor.CabeSilo, Oro);
        if (Boton(new Rect(r.xMax - 284, y + 22, 248, 40), llevo > 0
            ? T($"Guardar todo ({llevo})", $"Store everything ({llevo})")
            : T("No llevas cosecha", "You carry no crops"), llevo > 0 && libre > 0))
        {
            int va = libre;
            for (byte c = 1; c <= 9 && va > 0; c++)
            {
                int n = Math.Min(va, Tengo(Objetos.DeCultivo(c)));
                if (n > 0)
                {
                    Guardar(p, c, n);
                    va -= n;
                }
            }
        }
        y += 98;
        for (byte c = 1; c <= 9; c++)
        {
            var q = new Rect(r.x + 20 + (c - 1) % 3 * 322, y + (c - 1) / 3 * 148, 316, 140);
            int id = Objetos.DeCultivo(c), n = p.Cosas[c], t = Tengo(id), sale = Math.Min(n, Objetos.De(id).Tope - t), entra = Math.Min(t, libre);
            var f = Motor.De(c);
            Caja(q, Tarjeta);
            Dibujo_(new Rect(q.x + 12, q.y + 12, 58, 58), "icono_" + Objetos.De(id).Clave, DeColor(c, n + t > 0));
            Di(new Rect(q.x + 84, q.y + 10, 150, 24), T(f.Es, f.En), _n, n + t > 0 ? Color.white : Tenue);
            Di(new Rect(q.x + 84, q.y + 36, 220, 18), T($"en el silo {n}", $"in the silo {n}"), _p, n > 0 ? Oro : Tenue);
            Di(new Rect(q.x + 84, q.y + 55, 220, 18), T($"llevas {t}", $"you carry {t}"), _p, Tenue);
            float bw = 71, by = q.y + 92;
            if (Boton(new Rect(q.x + 10, by, bw, 32), T("Dejar 1", "Store 1"), entra > 0))
                Guardar(p, c, 1);
            if (Boton(new Rect(q.x + 85, by, bw, 32), T($"Dejar {Math.Max(1, entra)}", $"Store {Math.Max(1, entra)}"), entra > 1))
                Guardar(p, c, entra);
            if (Boton(new Rect(q.x + 160, by, bw, 32), T("Sacar 1", "Take 1"), sale > 0))
                Retirar(p, c, 1, id);
            if (Boton(new Rect(q.x + 235, by, bw, 32), T($"Sacar {Math.Max(1, Math.Min(10, sale))}", $"Take {Math.Max(1, Math.Min(10, sale))}"), sale > 1))
                Retirar(p, c, Math.Min(10, sale), id);
        }
        Ojo(r);
    }

    private static void Secadero(Rect r)
    {
        var p = _comp;
        int secas = p.Cosas[0], hay = Motor.Dentro_(p), crudas = hay - secas, libre = Motor.Libre(p), caben = Objetos.De(Objetos.Seca).Tope - Tengo(Objetos.Seca), sale = Math.Min(secas, caben);
        float y = r.y + 62, x = r.x + 36;
        Caja(new Rect(r.x + 20, y, W - 40, 108), Tarjeta);
        double falta = (1 - p.Avance) / (Motor.Orea[_estacion] * Math.Max(.01, Huerto.M.Ritmo));
        bool llueve = Huerto.Tiempo().Llueve;
        Di(new Rect(x, y + 12, 560, 22), T($"Ocupado: {hay} de {Motor.CabeSecadero} porciones", $"In use: {hay} of {Motor.CabeSecadero} portions") + (crudas > 0
        ? T($"  ·  secándose {crudas}, van en {p.Avance * 100:F0} %", $"  ·  drying {crudas}, {p.Avance * 100:F0}% done")
        : ""), _p, Color.white);
        Nivel(x, y + 42, crudas > 0 ? (int)(p.Avance * 100) : 0, 100, Ambar);
        Di(new Rect(x, y + 72, 600, 22), crudas == 0 ? T("Pon verduras de abajo. En verano se secan más rápido; con lluvia, nada.", "Add vegetables from below. Summer is faster; in the rain nothing dries.")
            : llueve ? T("Está lloviendo: mientras tanto no se seca.", "It's raining: nothing dries for now.")
            : T($"La tanda estará lista en {Tiempo(falta)}, si no llueve.", $"This batch will be ready in {Tiempo(falta)}, if it doesn't rain."), _p, llueve && crudas > 0 ? Azul : Tenue);
        if (Boton(new Rect(r.xMax - 284, y + 32, 248, 40), secas > 0
            ? caben > 0 ? T($"Sacar {sale} de verdura seca", $"Take {sale} dried") : T("No te cabe más", "You can't carry more")
            : T("Todavía no hay nada seco", "Nothing dried yet"), sale > 0))
            Retirar(p, 0, sale, Objetos.Seca);
        y += 122;
        int k = 0;
        for (byte c = 1; c <= 9; c++)
        {
            int por = Motor.Porciones(c);
            if (por == 0)
                continue;
            var q = new Rect(r.x + 20 + k % 3 * 322, y + k / 3 * 140, 316, 132);
            k++;
            int id = Objetos.DeCultivo(c), n = p.Cosas[c], t = Tengo(id), entra = Math.Min(t, libre / por);
            var f = Motor.De(c);
            Caja(q, Tarjeta);
            Dibujo_(new Rect(q.x + 12, q.y + 12, 58, 58), "icono_" + Objetos.De(id).Clave, DeColor(c, n + t > 0));
            Di(new Rect(q.x + 84, q.y + 10, 150, 24), T(f.Es, f.En), _n, n + t > 0 ? Color.white : Tenue);
            Di(new Rect(q.x + 84, q.y + 36, 220, 18), T($"llevas {t}", $"you carry {t}") + (n > 0 ? T($"  ·  secándose {n}", $"  ·  drying {n}") : ""), _p, n > 0 ? Ambar : Tenue);
            Di(new Rect(q.x + 84, q.y + 55, 220, 18), por == 1
            ? T("da 1 porción", "gives 1 portion")
            : T($"da {por} porciones", $"gives {por} portions"), _p, Verde);
            float by = q.y + 88;
            if (Boton(new Rect(q.x + 10, by, 96, 32), T("Poner 1", "Add 1"), entra > 0))
                Guardar(p, c, 1);
            if (Boton(new Rect(q.x + 110, by, 96, 32), T($"Poner {Math.Max(1, entra)}", $"Add {Math.Max(1, entra)}"), entra > 1))
                Guardar(p, c, entra);
            if (Boton(new Rect(q.x + 210, by, 96, 32), T("Quitar 1", "Remove 1"), n > 0 && t < Objetos.De(id).Tope))
                Retirar(p, c, 1, id);
        }
        Ojo(r);
    }

    private static Vector3 Junto(Parcela p) =>
        new(p.X, p.Y + 1f, p.Z);
    private const string Suena = "event:/SotF Events/player sounds/Inv/Pickups/pickup_BlueberrySeed";

    /// <summary>Del morral a lo construido. Lo que no cupo, o si nadie contestó, vuelve al morral.</summary>
    private static void Guardar(Parcela p, byte c, int n)
    {
        int id = Objetos.DeCultivo(c), antes = Objetos.Tengo(id);
        if (antes < n)
            return;
        LocalPlayer.Inventory.RemoveItem(id, n);
        int van = antes - Objetos.Tengo(id);
        if (van <= 0)
            return;
        _proxCuenta = 0;
        Huerto.Pedir(Que.Meter, p, (byte)van, null, r =>
        {
            int entro = r is { Bien: true } b ? b.Frutos : 0;
            if (entro < van)
                Objetos.Dar(id, van - entro);
            if (entro > 0)
                Huerto.Sonar(Suena, Junto(p));
            else
                Huerto.Fallo(r);
            _proxCuenta = 0;
        }, Mensaje.Junta(c, 0));
    }

    private static void Retirar(Parcela p, byte c, int n, int id) =>
        Huerto.Pedir(Que.Retirar, p, (byte)n, null, r =>
        {
            if (r is { Bien: true } b)
            {
                Objetos.Dar(id, b.Frutos);
                Huerto.Sonar(Suena, Junto(p));
            }
            else
                Huerto.Fallo(r);
            _proxCuenta = 0;
        }, Mensaje.Junta(c, 0));

    // ---------- el armario de semillas ----------
    private static byte _cual = 1;
    private static int _pag;
    private const int PorPag = 8;

    private static void Semillero(Rect r)
    {
        var p = _comp;
        float y = r.y + 62, bw = (W - 40) / 9f;
        var hay = new int[10];
        var de = new List<(ushort G, int N)>();
        foreach (var (c, g, n) in Motor.Lotes(p))
        {
            hay[c] += n;
            if (c == _cual)
                de.Add((g, n));
        }
        de.Sort((a, b) => Genes.Suma(a.G) != Genes.Suma(b.G)
        ? Genes.Suma(b.G) - Genes.Suma(a.G)
        : a.G.CompareTo(b.G));
        var mias = Semillas.Lotes(_cual);
        int tipos = p.Cosas.Length / 3;
        for (byte c = 1; c <= 9; c++)
        {
            var q = new Rect(r.x + 20 + (c - 1) * bw + 2, y, bw - 4, 82);
            bool enc = q.Contains(Event.current.mousePosition);
            Caja(q, c == _cual ? Viva : enc ? new Color(.110f, .125f, .195f) : Tarjeta);
            if (c == _cual)
                Caja(new Rect(q.x, q.yMax - 3, q.width, 3), Oro);
            int m = Semillas.Hay(c);
            Dibujo_(new Rect(q.x + q.width / 2 - 21, q.y + 5, 42, 42), "icono_" + Objetos.De(Objetos.DeCultivo(c)).Clave, DeColor(c, m + hay[c] > 0));
            Di(new Rect(q.x, q.y + 48, q.width, 16), T(Motor.De(c).Es, Motor.De(c).En), _mc, c == _cual ? Color.white : Tenue);
            Di(new Rect(q.x, q.y + 63, q.width, 16), $"{m} · {hay[c]}", _mc, m + hay[c] > 0 ? Oro : Tenue);
            if (enc && Event.current.type == EventType.MouseDown && Event.current.button == 0)
            {
                Event.current.Use();
                _cual = c;
                _pag = 0;
                return;
            }
        }
        y += 96;
        float cw = (W - 40) / 2 - 6, x1 = r.x + 20, x2 = r.x + 20 + cw + 12;
        Di(new Rect(x1 + 4, y, cw, 24), T($"EN TU BOLSA: {Semillas.Hay(_cual)}", $"IN YOUR BAG: {Semillas.Hay(_cual)}"), _n, Oro);
        Di(new Rect(x2 + 4, y, cw, 24), T($"EN EL ARMARIO: {hay[_cual]}", $"IN THE CABINET: {hay[_cual]}"), _n, Oro);
        Di(new Rect(x2, y + 2, cw, 20), T($"{tipos} de {Motor.Variedades} variedades", $"{tipos} of {Motor.Variedades} varieties"), _d, tipos >= Motor.Variedades ? Ambar : Tenue);
        y += 32;
        for (int i = 0; i < Math.Min(PorPag, mias.Count); i++)
        {
            var l = mias[i];
            int ya = 0;
            bool esta = false;
            foreach (var (g, n) in de) if (g == l.G)
            {
                ya = n;
                esta = true;
            }
            int cabe = !esta && tipos >= Motor.Variedades ? 0 : Math.Min(l.N, Motor.PorVariedad - ya);
            Lote(new Rect(x1, y + i * 48, cw, 44), l.G, l.N, T("Dejar 1", "Store 1"), T("Dejar todas", "Store all"), cabe, (g, n) => Dejar(p, _cual, g, n));
        }
        if (mias.Count == 0)
            Di(new Rect(x1 + 4, y + 8, cw, 22), T("No llevas semillas de este cultivo.", "You carry no seeds of this crop."), _p, Tenue);
        int pags = Math.Max(1, (de.Count + PorPag - 1) / PorPag);
        _pag = Math.Min(_pag, pags - 1);
        int libre = Semillas.Tope - Semillas.Hay(_cual);
        for (int i = 0; i < PorPag && _pag * PorPag + i < de.Count; i++)
        {
            var (g0, n0) = de[_pag * PorPag + i];
            Lote(new Rect(x2, y + i * 48, cw, 44), g0, n0, T("Sacar 1", "Take 1"), T("Sacar todas", "Take all"), Math.Min(n0, libre), (g, n) => Traer(p, _cual, g, n));
        }
        if (de.Count == 0)
            Di(new Rect(x2 + 4, y + 8, cw, 22), T("Aquí todavía no hay de este cultivo.", "None of this crop here yet."), _p, Tenue);
        if (pags > 1)
        {
            if (Boton(new Rect(x2 + cw - 120, r.yMax - 54, 26, 22), "<", _pag > 0))
                _pag--;
            Di(new Rect(x2 + cw - 92, r.yMax - 54, 62, 22), $"{_pag + 1} / {pags}", _mc, Color.white);
            if (Boton(new Rect(x2 + cw - 28, r.yMax - 54, 26, 22), ">", _pag < pags - 1))
                _pag++;
        }
        Di(new Rect(r.x + 24, r.yMax - 54, 640, 20), T("Es de todos: cualquier jugador puede dejar y sacar semillas.", "It is shared: any player can store and take seeds."), _p, Tenue);
        Ojo(r);
    }

    private static void Lote(Rect r, ushort g, int n, string uno, string todas, int cabe, Action<ushort, int> hace)
    {
        Caja(r, Tarjeta);
        Di(new Rect(r.x + 10, r.y, 40, r.height), "x" + n, _n, Color.white);
        for (int i = 0; i < Genes.Cuantos; i++)
        {
            float x0 = r.x + 56 + i * 52;
            Di(new Rect(x0, r.y + 8, 48, 15), Semillas.Cualidad(i), _mc, Genes.De(g, i) > 0 ? Verde : Tenue);
            for (int k = 0; k < Genes.Max; k++)
                Caja(new Rect(x0 + 4 + k * 8, r.y + 27, 6, 5), k < Genes.De(g, i) ? Verde : new Color(1, 1, 1, .13f));
        }
        if (Boton(new Rect(r.xMax - 194, r.y + 8, 84, 28), uno, cabe > 0))
            hace(g, 1);
        if (Boton(new Rect(r.xMax - 104, r.y + 8, 96, 28), todas, cabe > 1))
            hace(g, cabe);
    }

    private static void Dejar(Parcela p, byte c, ushort g, int n)
    {
        Semillas.Sumar(c, -n, g);
        Huerto.Pedir(Que.Meter, p, (byte)n, null, r =>
        {
            int entro = r is { Bien: true } b ? b.Frutos : 0;
            if (entro < n)
                Semillas.Sumar(c, n - entro, g);
            if (entro > 0)
                Huerto.Sonar(Suena, Junto(p));
            else
                Huerto.Fallo(r);
            _proxCuenta = 0;
        }, Mensaje.Junta(c, g));
    }

    private static void Traer(Parcela p, byte c, ushort g, int n) =>
        Huerto.Pedir(Que.Retirar, p, (byte)n, null, r =>
        {
            if (r is { Bien: true } b)
            {
                Semillas.Sumar(c, b.Frutos, g);
                Huerto.Sonar(Suena, Junto(p));
            }
            else
                Huerto.Fallo(r);
            _proxCuenta = 0;
        }, Mensaje.Junta(c, g));

    // ---------- la compostera ----------
    private static (int Id, int Puntos)[] _restos;
    private static readonly HashSet<int> _vistos = new();     // lo que se acabó sigue en su casilla: si se corrieran, el siguiente clic caería en otra cosa

    /// <summary>Todo lo que se puede volver compost, y cuánto vale.</summary>
    private static (int Id, int Puntos)[] Restos
    {
        get
        {
            if (_restos != null)
                return _restos;
            var l = new List<(int, int)> { (484, 1) };
            foreach (int id in Semillas.Plantas)
                l.Add((id, 2));
            l.Add((Arepa.Id, 3));
            for (byte c = 1; c <= Motor.Fichas.Length; c++)
                l.Add((Objetos.DeCultivo(c), 4));
            return _restos = l.ToArray();
        }
    }

    private static readonly Dictionary<int, (Texture Icono, string Nombre)> _cosa = new();

    private static (Texture Icono, string Nombre) Cosa(int id)
    {
        if (_cosa.TryGetValue(id, out var q) && q.Icono != null)
            return q;
        var u = Sons.Items.Core.ItemDatabaseManager.ItemById(id)?._uiData;
        string n = u?._title ?? id.ToString();
        try
        {
            if (u != null && !string.IsNullOrEmpty(u._translationKey))
            {
                var s = LocalizationTools.ItemsTable.GetEntry(u._translationKey)?.LocalizedValue;
                if (!string.IsNullOrEmpty(s))
                    n = s;
            }
        }
        catch { }
        return _cosa[id] = (u?._icon, n);
    }

    private static void Compostera(Rect r)
    {
        var p = _comp;
        int listas = Motor.Listas(p), cabe = Motor.Cabe(p);
        float y = r.y + 62, x = r.x + 36;
        Caja(new Rect(r.x + 20, y, W - 40, 104), Tarjeta);
        var b = new Rect(x, y + 40, 600, 18);
        Caja(b, new Color(1, 1, 1, .10f));
        float m = (float)p.Materia, f = (float)p.Nutri;
        Caja(new Rect(b.x, b.y, b.width * m, b.height), new Color(.52f, .36f, .20f));
        Caja(new Rect(b.x + b.width * m, b.y, b.width * f, b.height), new Color(.46f, .60f, .28f));
        Di(new Rect(x, y + 12, 600, 22), T(p.Nutri + p.Materia < .01 ? "Está vacía. Échale restos de abajo."
            : f > .01f ? $"Compost hecho: {m * 100:F0} %   ·   restos pudriéndose: {f * 100:F0} %"
            : $"Compost hecho: {m * 100:F0} %", p.Nutri + p.Materia < .01 ? "It's empty. Add scraps from below."
            : f > .01f ? $"Finished compost: {m * 100:F0}%   ·   rotting scraps: {f * 100:F0}%"
            : $"Finished compost: {m * 100:F0}%"), _p, Color.white);
        double falta = f / (new[] { .35, .5, .35, .14 }[_estacion] * Math.Max(.01, Huerto.M.Ritmo));
        Di(new Rect(x, y + 68, 600, 22), f > .01f
        ? T($"Los restos estarán listos en {Tiempo(falta)}. En verano va más rápido.", $"Scraps will be ready in {Tiempo(falta)}. Summer is faster.")
        : T($"Llena da {Motor.Dosis} dosis de abono.", $"A full bin gives {Motor.Dosis} doses of fertilizer."), _p, Tenue);
        if (Boton(new Rect(r.xMax - 284, y + 32, 248, 40), listas > 0
            ? T($"Sacar {listas} de compost", $"Take {listas} compost")
            : T("Todavía no hay compost", "No compost yet"), listas > 0 && Semillas.Dosis(Semillas.Compost) + listas <= Semillas.Tope))
            Sacar(p);
        y += 118;
        Di(new Rect(x, y, W - 72, 22), T("Lo que tienes para echarle", "What you can add"), _n, Oro);
        Di(new Rect(r.xMax - 336, y, 300, 22), cabe > 0
        ? T($"le caben {cabe} puntos", $"room for {cabe} points")
        : T("está llena", "it's full"), _d, cabe > 0 ? Tenue : Ambar);
        y += 32;
        int k = 0;
        foreach (var (id, pt) in Restos)
        {
            int n = Tengo(id);
            if (n > 0)
                _vistos.Add(id);
            if (!_vistos.Contains(id) || k >= 15)
                continue;
            var (ic, nom) = Cosa(id);
            var q = new Rect(r.x + 20 + k % 3 * 322, y + k / 3 * 82, 316, 76);
            k++;
            Caja(q, Tarjeta);
            if (ic != null)
                GUI.DrawTexture(new Rect(q.x + 8, q.y + 14, 48, 48), ic, ScaleMode.ScaleToFit);
            Di(new Rect(q.x + 64, q.y + 8, 150, 22), nom, _p, Color.white);
            Di(new Rect(q.x + 64, q.y + 30, 150, 18), n > 0 ? T($"tienes {n}", $"you have {n}") : T("se acabó", "none left"), _m, n > 0 ? Tenue : Ambar);
            Di(new Rect(q.x + 64, q.y + 48, 150, 18), T(pt == 1 ? "1 punto" : $"{pt} puntos", pt == 1 ? "1 point" : $"{pt} points"), _m, Verde);
            int todas = Math.Min(Math.Min(n, cabe / pt), 200 / pt);
            if (Boton(new Rect(q.xMax - 98, q.y + 9, 88, 27), T("Echar 1", "Add 1"), todas > 0))
                Echar(p, id, 1, pt);
            if (Boton(new Rect(q.xMax - 98, q.y + 40, 88, 27), T($"Echar {Math.Max(1, todas)}", $"Add {Math.Max(1, todas)}"), todas > 1))
                Echar(p, id, todas, pt);
        }
        if (k == 0)
            Di(new Rect(x, y + 20, W - 72, 24), T("No llevas nada que sirva: hojas, plantas silvestres, arepas o lo que da el huerto.", "You carry nothing useful: leaves, wild plants, arepas or garden produce."), _p, Tenue);
    }

    private static void Echar(Parcela p, int id, int n, int puntos)
    {
        int antes = Objetos.Tengo(id);
        if (antes < n)
            return;
        LocalPlayer.Inventory.RemoveItem(id, n);
        int van = antes - Objetos.Tengo(id);
        if (van <= 0)
            return;
        _proxCuenta = 0;
        Huerto.Pedir(Que.Echar, p, (byte)(van * puntos), null, r =>
        {
            if (r is { Bien: true })
                Huerto.Sonar("event:/player/actions/dig", new Vector3(p.X, p.Y + .5f, p.Z));
            else
            {
                Objetos.Dar(id, van);
                Huerto.Fallo(r);
            }
            _proxCuenta = 0;
        });
    }

    private static void Sacar(Parcela p) =>
        Huerto.Pedir(Que.Sacar, p, 0, null, r =>
        {
            if (r is { Bien: true } b)
            {
                Semillas.SumarDosis(Semillas.Compost, b.Frutos);
                Huerto.Sonar("event:/player/actions/dig", new Vector3(p.X, p.Y + .5f, p.Z));
            }
            else
                Huerto.Fallo(r);
            _proxCuenta = 0;
        });
#if PRUEBA
    internal static void Mete(Parcela p, byte c, int n) =>
        Guardar(p, c, n);
    internal static void Saca_(Parcela p, byte c, int n) =>
    Retirar(p, c, n, c == 0 ? Objetos.Seca : Objetos.DeCultivo(c));
    internal static void Deja(Parcela p, byte c, ushort g, int n) =>
    Dejar(p, c, g, n);
    internal static void Trae(Parcela p, byte c, ushort g, int n) =>
    Traer(p, c, g, n);
    internal static void Cual(byte c) =>
    _cual = c;

    internal static void Hoja(int h, int tema = -1)
    {
        _hoja = h;
        if (tema >= 0) _tema = tema;
        _proxCuenta = 0;
    }

    internal static string Estado() =>
        $"abierta {Abierta} hoja {_hoja}; semillas {Semillas.ParaGuardar()}; {_total} parcelas, {_creciendo} creciendo, {_secas} secas, {_listas} listas, {_muertas} muertas, {_enfermas} enfermas, {_maleza} con maleza, {_cansadas} cansadas";
#endif
}
