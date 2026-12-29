// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La ventana de cada aparato: a la izquierda cómo está y cómo se prende; a la derecha lo suyo (depósito, recetas, reglas, toda la red o las cámaras).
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
namespace Ingenieria;

public class Pantalla : MonoBehaviour
{
    public Pantalla(IntPtr p) : base(p) { }
    private void OnGUI() =>
    Ventana.Dibujar();
}
internal static partial class Ventana
{
    private const float W = 1040, H = 640;
    internal static Aparato A;
    internal static bool Abierta =>
    A != null;
    internal static Tipo? Mirando =>
    _mira != null ? _mira.Tipo : null;
    private static Puesta _mira;
    private static GameObject _pan;
    private static bool _fallo;
    private static float _abrio, _baja = -1, _espera, _proxCont;
    internal static int Hoja;
    private static int _pag, _pag2, _cam, _regla = -1;
    private static string _dice;
    private static float _diceHasta;

    internal static void Olvidar()
    {
        Cerrar();
        _mira = null;
        if (_pan != null)
            UnityEngine.Object.Destroy(_pan);
        _pan = null;
        _ic.Clear();
    }

    internal static void Abrir(Aparato a)
    {
        if (Abierta || a == null || LocalPlayer.IsInInventory)
            return;
        A = a;
        Buscador.Nuevo();
        Hoja = _pag = _pag2 = _pagR = 0;
        _eligiendo = false;
        _ve = -1;
        _deQuien = 0;
        _bien = null;
        _regla = -1;
        _dice = null;
        _proxCont = 0;
        _abrio = Time.unscaledTime;
        _tengo.Clear();
        Soltar(true);
    }

    internal static void Cerrar()
    {
        if (!Abierta)
            return;
        A = null;
        Soltar(false);
    }
#if PRUEBA
    internal static void Editar(int k) =>
        _regla = k;

    internal static void PruebaMeter(Aparato a, int id, int n)
    {
        _proxTengo = 0;
        Contar_(Time.unscaledTime);
        _espera = 0;
        Meter(a, id, n);
    }

    internal static void PruebaSacar(Aparato a, bool s, int id, int n)
    {
        _espera = 0;
        Sacar(a, s, id, n);
    }
#endif
    private static readonly Dictionary<int, Texture> _ic = new();
    private static Texture Icon(int id) =>
    Retrato.De(id, Silueta(id));

    private static Texture Silueta(int id)
    {
        if (_ic.TryGetValue(id, out var t) && t != null)
            return t;
        try
        {
            t = ItemTools.GetIcon(id).Item1;
        }
        catch
        {
            t = null;
        }
        return _ic[id] = t;
    }

    private static readonly Dictionary<int, int> _tengo = new();
    private static float _proxTengo;
    private static List<(int Id, int N)> _llevo = new();

    private static void Contar_(float t)
    {
        if (t < _proxTengo)
            return;
        _proxTengo = t + .6f;
        var inv = LocalPlayer.Inventory;
        _tengo.Clear();
        _llevo.Clear();
        foreach (int id in Recetario.Todos)
        {
            int n = 0;
            try
            {
                n = inv.AmountOf(id);
            }
            catch { }
            if (n > 0)
            {
                _tengo[id] = n;
                _llevo.Add((id, n));
            }
        }
    }

    private static int Tengo(int id) =>
        _tengo.TryGetValue(id, out int n) ? n : 0;

    private static void Dice(string s)
    {
        _dice = s;
        _diceHasta = Time.unscaledTime + 3f;
    }

    // ---------- cuál se está mirando ----------
    private static bool Toca(Tipo t) =>
        t is Tipo.Interruptor or Tipo.Palanca or Tipo.Boton or Tipo.Compuerta;
    private static float Alto(Tipo t) =>
    t switch { Tipo.Cinta or Tipo.CurvaD or Tipo.CurvaI or Tipo.Clasificador => .7f, Tipo.Palanca or Tipo.Boton => .85f, Tipo.Generador or Tipo.Bateria or Tipo.Almacen or Tipo.FarolBajo => .55f, Tipo.Interruptor or Tipo.Fusibles or Tipo.Puerta => 1.25f, Tipo.CamaraPared or Tipo.CamaraMini => 0f, _ => 1f };
    private static readonly List<Puesta> _junto = new();
    private static float _proxJunto;

    internal static void Paso(float t)
    {
        var k = Config.Tecla.Value;
        bool usa = Input.GetKeyDown(k);
        if (Abierta)
        {
            bool escribe = Buscador.Paso();
            if (escribe)
                usa = false;
            if (Inge.M.Por(A.Num) is not { } v)
                Cerrar();
            else
            {
                A = v;
                if (!escribe && Input.GetKeyDown(KeyCode.Escape)
                || t > _abrio + .3f && usa
                || (LocalPlayer.Transform.position - new Vector3(A.X, A.Y, A.Z)).sqrMagnitude > 60f)
                    Cerrar();
                else
                {
                    Contar_(t);
                    if (A.EsMaquina)
                        Oir(A);
                    if (t > _proxCont && A.Guarda)
                    {
                        _proxCont = t + 1f;
                        var a = A;
                        if (!Inge.Mando)
                            Inge.Pedir(Pide.Contenido, a, null, b =>
                            {
                                if (b != null)
                                    Motor.LeerContenido(a, b);
                            });
                    }
                }
            }
            usa = false;
        }
        var antes = _mira;
        _mira = null;
        if (!Abierta
        && Puesta.Todas.Count > 0
        && Cursor.lockState == CursorLockMode.Locked
        && !LocalPlayer.IsInInventory)
        {
            var c = LocalPlayer.MainCamTr;
            float m = 34f;
            if (t >= _proxJunto)
            {
                _proxJunto = t + .25f;
                _junto.Clear();
                var q = c.position;
                foreach (var o in Puesta.Todas)
                    if (o != null && o.A is { } z && (z.X - q.x) * (z.X - q.x) + (z.Z - q.z) * (z.Z - q.z) < 36f)
                        _junto.Add(o);
            }     // solo los de alrededor: así no cuesta tener muchos
            if (_junto.Count > 0)
            {
                var cp = c.position;
                var cf = c.forward;
                foreach (var o in _junto)
                {
                    if (o == null || o.A == null)
                        continue;
                    var d = o.transform.position - cp;
                    if (Mathf.Abs(d.y + 1) > 3f)
                        continue;
                    float da = Apunta(o, cp, cf);
                    if (da >= 0)
                    {
                        if (da - 10 < m)
                        {
                            m = da - 10;
                            _mira = o;
                        }
                        continue;
                    }
                    if (d.x * d.x + d.z * d.z > 9f)
                        continue;
                    float an = Vector3.Angle(cf, d + Vector3.up * Alto(o.Tipo));
                    if (o.Tipo is Tipo.Reflector or Tipo.Sensor or Tipo.Sirena or Tipo.Eolico || o.A.EsCamara)
                        an += 4f;
                    if (an < m)
                    {
                        m = an;
                        _mira = o;
                    }
                }
            }
            if (_mira != null)
            {
                if (_mira != antes)
                    _baja = -1;
                bool ll = Toca(_mira.Tipo);
                if (!_mira.A.SeApaga)
                {
                    if (usa)
                        Abrir(_mira.A);
                }
                else
                {
                    if (usa)
                        _baja = t;
                    if (_baja > 0 && Input.GetKeyUp(k))
                    {
                        _baja = -1;
                        if (ll)
                            Alternar(_mira.A);
                        else
                            Abrir(_mira.A);
                    }
                    else if (_baja > 0 && t - _baja > .45f)
                    {
                        _baja = -1;
                        if (ll)
                            Abrir(_mira.A);
                        else
                            Alternar(_mira.A);
                    }
                }
            }
            else
                _baja = -1;
        }
        bool hace = Abierta || _mira != null;
        if (hace && _pan == null)
        {
            _pan = new GameObject("IngenieriaPantalla");
            UnityEngine.Object.DontDestroyOnLoad(_pan);
            _pan.AddComponent<Pantalla>().useGUILayout = false;
        }
        else if (_pan != null && _pan.activeSelf != hace)
            _pan.SetActive(hace);
    }

    /// <summary>Lo que hace la tecla sobre lo que se maneja con la mano.</summary>
    private static string Verbo(Aparato a) =>
        a.Tipo switch
{
    Tipo.Palanca => a.Prende
        ? T("Bajar la palanca", "Pull the lever down", "拉下拉杆")
        : T("Subir la palanca", "Push the lever up", "推起拉杆"),
    Tipo.Boton => T("Pulsar", "Press", "按下"),
    Tipo.Compuerta => a.Prende ? T("Cerrar", "Close") : T("Abrir", "Open"),
    _ => a.Prende ? T("Apagar", "Turn off") : T("Prender", "Turn on")
};

    internal static void Alternar(Aparato a)
    {
        bool v = !a.Prende;
        Inge.Pedir(Pide.Prende, a, w => w.Write(v), null);
        Inge.Sonar("event:/SotF Events/player sounds/ElectricGrid/Electric_LightSwitch", new Vector3(a.X, a.Y + 1, a.Z), .8f);
    }

    private static Color De(Aparato a) =>
        Cortado(a) || a.Como is Marcha.SinCorriente or Marcha.SinCombustible ? Lienzo.Rojo
        : a.Como is Marcha.SinMaterial or Marcha.Lleno or Marcha.SinReceta ? Ambar
        : a.Como == Marcha.Andando || a.Corriente && a.Activo ? Verde
        : Tenue;

    /// <summary>Lo apagó la caja de fusibles porque la corriente no alcanza.</summary>
    private static bool Cortado(Aparato a)
    {
        if (a.Manda != 0)
            return false;
        foreach (var f in Inge.M.L)
            if (f.Tipo == Tipo.Fusibles && f.Corte > 0 && f.Red == a.Red)
                for (int i = 0; i < f.Corte && i < Motor.Cortes.Length; i++)
                    if (a.Toca(Motor.Cortes[i]))
                        return true;
        return false;
    }

    /// <summary>En una línea, cómo está.</summary>
    internal static string Como(Aparato a) =>
        Cortado(a) ? T("Cortado: falta corriente", "Cut: not enough power") : !a.Activo && a.Tipo is (Tipo.Eolico or Tipo.Transformador or Tipo.Sensor) ? T("Apagado", "Off") : a.Tipo == Tipo.Bateria && !a.Activo ? (Comun.Idioma.Chino
        ? $"关闭 · 电量 {a.Nivel * 100:F0}%"
        : T($"Apagada · carga {a.Nivel * 100:F0} %", $"Off · charge {a.Nivel * 100:F0}%")) : a.Tipo switch
{
    Tipo.Bateria => (Comun.Idioma.Chino
        ? $"电量 {a.Nivel * 100:F0}%"
        : T($"Carga {a.Nivel * 100:F0} %", $"Charge {a.Nivel * 100:F0}%")),
    Tipo.Generador => (a.Activo
        ? a.Nivel > 0 ? T("Prendido", "On") : T("Sin leña", "Out of fuel")
        : T("Apagado", "Off")) + (Comun.Idioma.Chino
        ? $" · 燃料 {a.Nivel * 100:F0}%"
        : T($" · leña {a.Nivel * 100:F0} %", $" · fuel {a.Nivel * 100:F0}%")),
    Tipo.Eolico => (Comun.Idioma.Chino
        ? $"产生 {Motor.Eol * Planta.Viento:F0} W"
        : T($"Da {Motor.Eol * Planta.Viento:F0} W", $"Gives {Motor.Eol * Planta.Viento:F0} W")),
    Tipo.Interruptor => (a.Prende ? T("Prendido", "On") : T("Apagado", "Off")) + " · " + Textos.De(a.A),
    Tipo.Fusibles => a.Corte == 0
        ? T("Todo conectado", "Everything connected")
        : (Comun.Idioma.Chino
        ? $"已切断：{string.Join("、", Motor.Cortes.Take(a.Corte).Select(Textos.De))}"
        : T($"Cortó: {string.Join(", ", Motor.Cortes.Take(a.Corte).Select(Textos.De))}", $"Cut: {string.Join(", ", Motor.Cortes.Take(a.Corte).Select(Textos.De))}")),
    Tipo.Transformador => a.Red == 0 ? T("Sin conectar", "Not connected") : T("Conectado", "Connected"),
    Tipo.Almacen or Tipo.Bodega or Tipo.Estante or Tipo.Repisa => Inge.Mando
        ? (Comun.Idioma.Chino
        ? $"{Motor.Suma(a.Entra)} / {Motor.Tope(a.Tipo)}"
        : T($"{Motor.Suma(a.Entra)} de {Motor.Tope(a.Tipo)}", $"{Motor.Suma(a.Entra)} of {Motor.Tope(a.Tipo)}"))
        : T("Abrir", "Open"),
    >= Tipo.Poste and <= Tipo.PosteBajoDoble => a.Red == 0 ? T("Sin conectar", "Not connected") : T("Conectado", "Connected"),
    Tipo.Farol or Tipo.FarolBajo when a.Activo && a.Corriente && (a.Elige & 1) == 0 && !Planta.Oscuro => T("Se prende de noche", "Turns on at night"),
    Tipo.Sensor when a.Corriente => a.Enemigo ? T("¡Enemigo cerca!", "Enemy near!")
        : a.Jugador ? T("Jugador cerca", "Player near")
        : T("Vigilando", "Watching"),
    Tipo.Palanca => (a.Prende
        ? T("Arriba: deja pasar", "Up: lets through", "向上：放行")
        : T("Abajo: corta", "Down: cuts", "向下：切断")) + " · " + Tono_(a.A - Dest.GrupoA + 1),
    Tipo.Boton => (a.Prende ? T("Dando paso", "Active", "已触发") : T("En espera", "Waiting", "等待中")) + " · " + Tono_(a.A - Dest.GrupoA + 1),
    Tipo.Compuerta when a.Corriente => a.Activo ? T("Abierta", "Open", "已打开") : T("Cerrada", "Closed", "已关闭"),
    _ => a.EsMaquina && a.Termino && a.Como == Marcha.Listo ? T("Pedidos terminados", "Orders done", "订单已完成")
        : a.EsMaquina || a.EsCinta ? Textos.De(a.Como)
        : !a.Activo ? T("Apagado", "Off")
        : a.Corriente ? T("Funcionando", "Running")
        : T("Sin corriente", "No power")
};

    internal static void Dibujar()
    {
        if (AppDomain.CurrentDomain.GetData("edwingg.foto") is true) return;
        if (LocalPlayer.Transform == null) return;
        Estilos();
        Escala(out float an, out float al);
        try
        {
            if (Abierta)
            {
                if (A.EsMaquina)
                    Taller_(an, al);
                else
                    Marco(an, al);
                return;
            }
            if (Event.current.type != EventType.Repaint
            || _mira == null
            || _mira.A == null
            || LocalPlayer.IsInInventory
            || !Comun.EnPantalla.Si)
                return;
            Letrero(_mira, an, al);
        }
        catch (Exception ex)
        {
            if (!_fallo)
            {
                _fallo = true;
                RLog.Error("[Inge] pantalla: " + ex);
            }
        }
        finally
        {
            GUI.matrix = Matrix4x4.identity;
        }
    }

    private static void Marco(float an, float al)
    {
        var a = A;
        var r = new Rect((an - W) / 2, (al - H) / 2, W, H);
        Caja(r, Fondo);
        Caja(new Rect(r.x, r.y, W, 3), Oro);
        Di(new Rect(r.x + 24, r.y + 14, 420, 34), Obra.Nombre(a.Tipo), Titulo, Color.white);
        Di(new Rect(r.xMax - 164, r.y + 14, 140, 34), T("Esc para cerrar", "Esc to close"), Derecha, Tenue);
        float x = r.x + 20, y = r.y + 62, w = 268;
        Caja(new Rect(x, y, w, H - 82), Tarjeta);
        x += 16;
        w -= 32;
        Di(new Rect(x, y + 12, w, 22), Como(a), Nombre, De(a));
        float hd = Parrafo.CalcHeight(new GUIContent(Textos.Hace(a.Tipo)), w);
        Di(new Rect(x, y + 42, w, hd), Textos.Hace(a.Tipo), Parrafo, Claro);
        y += 54 + hd;
        if (a.Tipo is Tipo.Bateria or Tipo.Generador)
        {
            Barra(new Rect(x, y, w, 8), a.Nivel, a.Nivel < .2f ? Lienzo.Rojo : a.Nivel < .5f ? Ambar : Verde);
            y += 20;
        }
        float g = Motor.Gasta(a);
        if (g > 0)
        {
            Di(new Rect(x, y, w, 20), (Comun.Idioma.Chino ? $"耗电 {g:F0} W" : T($"Gasta {g:F0} W", $"Uses {g:F0} W")), Texto, Tenue);
            y += 22;
        }
        if (!a.EsAlmacen)
        {
            Di(new Rect(x, y, w, 20), a.Red == 0 ? T("Sin red: ponlo junto a otro aparato o tráele cable.", "No grid: place it next to another device or bring wire.")
            : Inge.M.Redes.TryGetValue(a.Red, out var red) ? (Comun.Idioma.Chino
            ? $"电网：供电 {red.Da:F0} W，用电 {red.Pide:F0} W"
            : T($"Red: entran {red.Da:F0} W, se usan {red.Pide:F0} W", $"Grid: {red.Da:F0} W in, {red.Pide:F0} W used"))
            : "", Menor, a.Red == 0 ? Ambar : Tenue);
            y += 28;
        }
        if (a.SeApaga)
        {
            if (Boton(new Rect(x, y, w, 36), Verbo(a), true, a.Prende))
                Alternar(a);
            y += 44;
            if (a.Manda >= 0)
            {
                var tx = Cortado(a)
                ? T("Lo cortaron los fusibles porque la corriente no alcanza. Vuelve solo.", "The fuse box cut it: there is not enough power. It comes back on its own.")
                : (Comun.Idioma.Chino
                ? $"现在由控制器管理：{(a.Manda == 1 ? "开" : "关")}。"
                : T($"Ahora manda el controlador: {(a.Manda == 1 ? "prendido" : "apagado")}.", $"The controller is in charge now: {(a.Manda == 1 ? "on" : "off")}."));
                Di(new Rect(x, y, w, 36), tx, Parrafo, Ambar);
                y += 40;
            }
        }
        if (a.SeManda)
        {
            Di(new Rect(x, y, w, 18), T("Grupo, para mandarlo aparte", "Group, to control it separately"), Menor, Tenue);
            y += 22;
            Grupos(new Rect(x, y, w, 30), a);
            y += 42;
        }
        if (_dice != null && Time.unscaledTime < _diceHasta) Di(new Rect(x, r.yMax - 62, w, 36), _dice, Parrafo, Ambar);
        var z = new Rect(r.x + 304, r.y + 62, W - 324, H - 82);
        if (a.EsAlmacen)
        {
            Pestanas(z.x, z.y, T("Guardado", "Stored", "已存放"), T("Señales", "Signals", "信号") + (a.Reglas.Count > 0 ? $" · {a.Reglas.Count}" : ""));
            z.y += 42;
            z.height -= 42;
            if (Hoja == 1)
            {
                Senales(z, a);
                return;
            }
        }
        switch (a.Tipo)
        {
            case Tipo.Almacen:
            case Tipo.Estante:
            case Tipo.Repisa:
            case Tipo.Bodega:
                Deposito(z, a);
                break;
            case Tipo.Farol:
            case Tipo.FarolBajo:
                Cuando(z, a);
                break;
            case Tipo.Generador:
                Lena(z, a);
                break;
            case Tipo.Bateria:
                Mejoras(new Rect(z.x, z.y, z.width, 190), a);
                Red_(new Rect(z.x, z.y + 206, z.width, z.height - 206), a);
                break;
            case Tipo.Cinta:
            case Tipo.CurvaD:
            case Tipo.CurvaI:
            case Tipo.Clasificador:
            case Tipo.Compuerta:
                Filtro(z, a);
                break;
            case Tipo.Interruptor:
                Destino(z, a);
                break;
            case Tipo.Palanca:
            case Tipo.Boton:
                Manda_(z, a);
                break;
            case Tipo.Controlador:
                Reglas(z, a);
                break;
            case Tipo.Computadora:
                Compu(z, a);
                break;
            case Tipo.Camara:
            case Tipo.CamaraPared:
            case Tipo.CamaraMini:
                Camara(z, a);
                break;
            default:
                Red_(z, a);
                break;
        }
    }

    // ---------- piezas ----------
    private static bool Casilla(Rect r, int id, string n, bool puede, Color c, out bool todo)
    {
        var e = Event.current;
        bool enc = puede && r.Contains(e.mousePosition);
        todo = false;
        Caja(r, enc ? new Color(.165f, .190f, .310f) : Viva);
        Icono(new Rect(r.x + 6, r.y + 5, r.height - 10, r.height - 10), Icon(id), puede ? Color.white : new Color(1, 1, 1, .4f));
        Di(new Rect(r.x + r.height + 2, r.y + 4, r.width - r.height - 6, r.height / 2 - 2), Modelos.Nombre(id), Menor, puede ? Color.white : Tenue);
        Di(new Rect(r.x + r.height + 2, r.y + r.height / 2, r.width - r.height - 6, r.height / 2 - 4), n, Menor, c);
        if (!enc || e.type != EventType.MouseDown || e.button > 1)
            return false;
        todo = e.button == 1;
        e.Use();
        return true;
    }

    private static int Cuanto(bool todo) => todo ? 999 : Input.GetKey(KeyCode.LeftShift) ? 10 : 1;

    private static void Lista(Rect z, string titulo, List<(int Id, int N)> l, ref int pag, int col, Action<int, int> toca, Func<int, bool> puede = null, string vacio = null)
    {
        Di(new Rect(z.x, z.y, z.width - 90, 22), titulo, Texto, Oro);
        const float h = 46;
        int fil = Math.Max(1, (int)((z.height - 28) / (h + 6))), por = fil * col, pags = Math.Max(1, (l.Count + por - 1) / por);
        pag = Mathf.Clamp(pag, 0, pags - 1);
        if (pags > 1)
        {
            if (Boton(new Rect(z.xMax - 84, z.y, 26, 22), "<", pag > 0))
                pag--;
            Di(new Rect(z.xMax - 58, z.y, 32, 22), $"{pag + 1}/{pags}", MenorC, Tenue);
            if (Boton(new Rect(z.xMax - 26, z.y, 26, 22), ">", pag < pags - 1))
                pag++;
            var e = Event.current;
            if (e.type == EventType.ScrollWheel && z.Contains(e.mousePosition))
            {
                pag = Mathf.Clamp(pag + (e.delta.y > 0 ? 1 : -1), 0, pags - 1);
                e.Use();
            }
        }
        if (l.Count == 0)
        {
            Di(new Rect(z.x, z.y + 32, z.width, 40), vacio ?? T("Nada.", "Nothing."), Parrafo, Tenue);
            return;
        }
        float w = (z.width - (col - 1) * 6) / col;
        for (int i = pag * por; i < l.Count && i < (pag + 1) * por; i++)
        {
            int k = i - pag * por;
            var (id, n) = l[i];
            if (Casilla(new Rect(z.x + k % col * (w + 6), z.y + 28 + k / col * (h + 6), w, h), id, "× " + n, puede == null || puede(id), Tenue, out bool todo))
            {
                toca(id, Cuanto(todo));
                return;
            }
        }
    }

    /// <summary>Primero se le quita al jugador y después se pide; lo que no entre se le devuelve.</summary>
    private static void Meter(Aparato a, int id, int n, Pide q = Pide.Meter)
    {
        if (Time.unscaledTime < _espera)
            return;
        _espera = Time.unscaledTime + .12f;
        n = Math.Min(n, id == 78 && Tengo(id) > 0 ? 2 : Tengo(id));
        if (q == Pide.Meter && Inge.Mando)
            n = Math.Min(n, Inge.M.Cabe(a, id));
        if (n <= 0)
        {
            Dice(T("No le cabe más de eso.", "It cannot hold more of that."));
            return;
        }
        var inv = LocalPlayer.Inventory;
        int van = 0;
        while (van < n && inv.RemoveItem(id, 1))
            van++;
        if (van <= 0)
        {
            Dice(T("No pude sacarlo de la mochila.", "Could not take it from your backpack."));
            return;
        }
        Inge.Pedir(q, a, w =>
        {
            w.Write((ushort)id);
            w.Write((ushort)van);
        }, r =>
        {
            int ok = Inge.Numero(r);
            if (ok < van)
            {
                Inge.Dar(id, van - ok);
                if (Abierta)
                    Dice(r == null ? T("Quien aloja no contestó: te lo devolví.", "The host did not answer: you got it back.")
                    : ok == 0 ? T("No le cabe más de eso.", "It cannot hold more of that.")
                    : (Comun.Idioma.Chino ? $"已放入 {ok} 个。" : T($"Entraron {ok}.", $"{ok} went in.")));
            }
            _proxCont = _proxTengo = 0;
        });
        _proxTengo = 0;
    }

    private static void Sacar(Aparato a, bool salida, int id, int n)
    {
        if (Time.unscaledTime < _espera)
            return;
        _espera = Time.unscaledTime + .12f;
        int cabe = 0;
        try
        {
            cabe = LocalPlayer.Inventory.GetMaxAmountOf(id) - LocalPlayer.Inventory.AmountOf(id);
        }
        catch
        {
            cabe = n;
        }
        n = Math.Min(n, cabe);
        if (n <= 0)
        {
            Dice(T("No te cabe más de eso en la mochila.", "Your backpack cannot hold more of that."));
            return;
        }
        Inge.Pedir(Pide.Sacar, a, w =>
        {
            w.Write(salida);
            w.Write((ushort)id);
            w.Write((ushort)n);
        }, r =>
        {
            int ok = Inge.Numero(r);
            if (ok > 0)
                Inge.Dar(id, ok);
            _proxCont = _proxTengo = 0;
        });
    }

    private static List<(int, int)> De(SortedDictionary<int, int> d) =>
        d.Select(x => (x.Key, x.Value)).ToList();
    private static string Ayuda =>
    T("Clic: uno · Shift: diez · clic derecho: todo", "Click: one · Shift: ten · right click: all");

    // ---------- lo de cada uno ----------
    private static bool _eligiendo;

    private static void Deposito(Rect z, Aparato a)
    {
        int tope = Motor.Tope(a.Tipo), hay = Motor.Suma(a.Entra);
        var b = new Rect(z.x, z.yMax - 34, z.width, 34);
        z.height -= 44;
        Caja(b, Tarjeta);
        Di(new Rect(b.x + 12, b.y, 120, 34), T("Solo recibe:", "Only accepts:"), Texto, Tenue);
        if (a.Elige != 0)
            Icono(new Rect(b.x + 130, b.y + 3, 28, 28), Icon(a.Elige), Color.white);
        Di(new Rect(b.x + (a.Elige != 0 ? 166 : 130), b.y, 260, 34), a.Elige == 0 ? T("cualquier cosa", "anything") : Modelos.Nombre(a.Elige), Texto, Oro);
        if (a.Elige != 0
            && Boton(new Rect(b.xMax - 320, b.y + 4, 150, 26), T("Cualquier cosa", "Anything"), true))
            Inge.Pedir(Pide.Elige, a, w => w.Write((ushort)0), null);
        if (Boton(new Rect(b.xMax - 160, b.y + 4, 150, 26), _eligiendo ? T("Volver", "Back") : T("Elegir una cosa", "Pick one item"), true, _eligiendo))
        {
            _eligiendo = !_eligiendo;
            _pag = 0;
            return;
        }
        Buscador.Larga(new Rect(z.x, z.y, z.width, 27), ref _pag);
        z.y += 38;
        z.height -= 38;
        if (_eligiendo)
        {
            Lista(z, T("Qué debe recibir. Lo que ya está adentro se queda.", "What it should accept. What is already inside stays."), Filtra(Conocidos().Select(i => (i, Tengo(i)))), ref _pag, 4, (id, _) =>
            {
                Inge.Pedir(Pide.Elige, a, w => w.Write((ushort)id), null);
                _eligiendo = false;
                _pag = 0;
            });
            return;
        }
        float w = (z.width - 20) / 2;
        Lista(new Rect(z.x, z.y, w, z.height - 28), (Comun.Idioma.Chino
        ? $"已存放 · {hay} / {tope}"
        : T($"Guardado · {hay} de {tope}", $"Stored · {hay} of {tope}")), Filtra(De(a.Entra)), ref _pag, 2, (id, n) => Sacar(a, false, id, n), null, Buscador.Usa
        ? Buscador.Nada
        : T("Vacío. Toca algo de tu mochila para guardarlo.", "Empty. Click something from your backpack to store it."));
        Lista(new Rect(z.x + w + 20, z.y, w, z.height - 28), T("Tu mochila", "Your backpack"), Filtra(_llevo), ref _pag2, 2, (id, n) => Meter(a, id, n), a.Elige == 0 ? null : id => id == a.Elige, Buscador.Usa
        ? Buscador.Nada
        : T("No llevas nada que se pueda guardar.", "You carry nothing that can be stored."));
        Di(new Rect(z.x, z.yMax - 22, w, 22), Ayuda, Menor, Tenue);
        if (Boton(new Rect(z.x + w + 20, z.yMax - 24, 210, 24), T("Guardar lo que ya hay", "Store matching items"), _llevo.Any(x => a.Entra.ContainsKey(x.Id))))
            foreach (var (id, n) in _llevo.ToList()) if (a.Entra.ContainsKey(id))
            {
                _espera = 0;
                Meter(a, id, n);
            }
    }

    private static void Cuando(Rect z, Aparato a)
    {
        Di(new Rect(z.x, z.y, z.width, 22), T("Cuándo alumbra", "When it is lit"), Texto, Oro);
        for (int i = 0; i < 2; i++)
        {
            ushort k = (ushort)(a.Elige & ~1 | i);
            if (Boton(new Rect(z.x + i * 212, z.y + 34, 200, 36), i == 0 ? T("Solo de noche", "Only at night") : T("Siempre", "Always"), true, (a.Elige & 1) == i))
                Inge.Pedir(Pide.Elige, a, w => w.Write(k), null);
        }
        Di(new Rect(z.x, z.y + 84, z.width, 22), T("Tono de la luz", "Light tone"), Texto, Oro);
        for (int i = 0; i < Puesta.Tonos.Length; i++)
        {
            ushort k = (ushort)(a.Elige & 1 | i << 1);
            if (Boton(new Rect(z.x + i % 3 * 142, z.y + 116 + i / 3 * 42, 134, 34), i switch { 0 => T("Cálida", "Warm"), 1 => T("Blanca", "White"), 2 => T("Fría", "Cool"), 3 => T("Azul", "Blue"), 4 => T("Violeta", "Violet"), _ => T("Verde", "Green") }, true, a.Elige >> 1 == i))
                Inge.Pedir(Pide.Elige, a, w => w.Write(k), null);
        }
        Red_(new Rect(z.x, z.y + 214, z.width, z.height - 214), a);
    }

    private static readonly int[] _fija = { 392, 395, 78, 414 };
    private static IEnumerable<int> _lena =>
    _fija.Concat(Motor.Otros.Keys);

    private static void Lena(Rect z, Aparato a)
    {
        Di(new Rect(z.x, z.y, z.width, 22), T("Qué quema", "What it burns"), Texto, Oro);
        float y = z.y + 30;
        foreach (int id in _lena)
        {
            int n = Tengo(id);
            float da = Motor.Combustible(id);
            var r = new Rect(z.x, y, 420, 50);
            if (Casilla(r, id, (Comun.Idioma.Chino
            ? $"填充 {da * 100:F0}% · 你有 {n}"
            : T($"llena {da * 100:F0} % · tienes {n}", $"fills {da * 100:F0}% · you have {n}")), n > 0 && a.Nivel < .99f, Tenue, out bool todo))
                Meter(a, id, Math.Min(Cuanto(todo), Mathf.CeilToInt((1.02f - a.Nivel) / da)), Pide.Cargar);
            y += 56;
        }
        Di(new Rect(z.x, y + 4, z.width, 22), Ayuda, Menor, Tenue);
        y += 40;
        Red_(new Rect(z.x, y, z.width, z.yMax - y), a);
    }

    private static void Filtro(Rect z, Aparato a)
    {
        Di(new Rect(z.x, z.y, z.width, 22), a.Tipo == Tipo.Clasificador
            ? T("Qué sigue derecho", "What goes straight")
            : T("Qué lleva", "What it carries"), Texto, Oro);
        if (Boton(new Rect(z.x, z.y + 30, 300, 34), a.Tipo == Tipo.Clasificador
        ? T("Repartir todo por turnos", "Split everything evenly")
        : T("Lo que sirva donde llega", "Whatever fits where it ends"), true, a.Elige == 0))
            Inge.Pedir(Pide.Elige, a, w => w.Write((ushort)0), null);
        if (a.Elige != 0)
        {
            Icono(new Rect(z.x + 320, z.y + 28, 38, 38), Icon(a.Elige), Color.white);
            Di(new Rect(z.x + 366, z.y + 30, 320, 34), (Comun.Idioma.Chino
            ? $"只运送{Modelos.Nombre(a.Elige)}"
            : T($"Solo {Modelos.Nombre(a.Elige)}", $"Only {Modelos.Nombre(a.Elige)}")), Texto, Oro);
        }
        var l = Conocidos();
        Buscador.Larga(new Rect(z.x, z.y + 76, z.width, 27), ref _pag);
        Lista(new Rect(z.x, z.y + 114, z.width, z.height - 226), a.Tipo == Tipo.Clasificador
        ? T("O una cosa derecho y el resto a los lados", "Or one item straight and the rest to the sides")
        : T("O solo una clase de cosa", "Or just one kind of item"), Filtra(l.Select(i => (i, Tengo(i)))), ref _pag, 4, (id, _) => Inge.Pedir(Pide.Elige, a, w => w.Write((ushort)id), null), null, Buscador.Nada);
        void Voltea(bool li)
        {
            Inge.Pedir(Pide.Reves, a, w => w.Write(li), b =>
            {
                int n = Inge.Numero(b);
                if (n > 0)
                    Dice(li
        ? T($"Cambiaron {n} piezas.", $"{n} pieces turned around.", $"已反转 {n} 段。")
        : T("Ahora va al contrario.", "It now runs the other way.", "现在反向运行。"));
            });
            Ruidos.Golpe("desvia", .9f);
        }
        float ab = z.yMax - 100;
        Di(new Rect(z.x, ab, 110, 34), T("Dirección", "Direction", "方向"), Texto, Oro);
        if (Boton(new Rect(z.x + 112, ab, 270, 34), T("Invertir toda la línea", "Reverse the whole line", "反转整条线"), true))
            Voltea(true);
        if (Boton(new Rect(z.x + 394, ab, 220, 34), T("Solo esta pieza", "Only this piece", "仅此一段"), true))
            Voltea(false);
        Di(new Rect(z.x, z.yMax - 52, z.width, 52), a.Tipo == Tipo.Clasificador
        ? T("Tiene tres salidas: al frente y a los dos lados. Pega una cinta, una máquina o un almacén en cada una. Si una salida está llena o vacía, usa las otras cuando puede.", "It has three exits: ahead and on both sides. Put a belt, machine or storage on each. If an exit is full or missing, it uses the others when it can.")
        : T("Toma de lo que tenga pegado atrás (almacén, máquina, cinta o un soporte del juego) y deja en lo que tenga adelante. Las flechas amarillas dicen hacia dónde va. Para doblar, usa una curva.", "It takes from whatever touches its back end (storage, machine, belt or one of the game's holders) and drops into whatever is ahead. The yellow arrows show the way. To turn, use a curve."), Parrafo, Tenue);
    }

    private static List<(int Id, int N)> Filtra(IEnumerable<(int Id, int N)> l) =>
        l.Where(x => Buscador.Va(x.Id, Tengo(x.Id) > 0)).ToList();
    private static List<int> _con;
    private static float _proxCon;

    private static List<int> Conocidos()
    {
        float t = Time.unscaledTime;
        if (_con != null && t < _proxCon)
            return _con;
        _proxCon = t + 3f;
        var s = new SortedSet<int>();
        foreach (var r in Inge.M.Recetas)
        {
            foreach (var x in r.Entra)
                s.Add(x.Id);
            foreach (var x in r.Sale)
                s.Add(x.Id);
        }
        foreach (var a in Inge.M.L)
        {
            foreach (var k in a.Entra.Keys)
                s.Add(k);
            foreach (var k in a.Sale.Keys)
                s.Add(k);
        }
        foreach (var x in _llevo)
            s.Add(x.Id);
        return _con = s.Where(Recetario.SeGuarda).OrderBy(i => Modelos.Nombre(i)).ToList();
    }

    private static void Destino(Rect z, Aparato a)
    {
        Di(new Rect(z.x, z.y, z.width, 22), T("Qué corta cuando está apagado", "What it cuts when it is off"), Texto, Oro);
        float w = (z.width - 36) / 4;
        for (int i = 0; i <= (int)Dest.GrupoH; i++)
        {
            var d = (Dest)i;
            if (Boton(new Rect(z.x + i % 4 * (w + 12), z.y + 34 + i / 4 * 44, w, 36), Mayus(Textos.De(d)), true, a.A == d))
                Inge.Pedir(Pide.Dest, a, q => q.Write((byte)d), null);
        }
        Di(new Rect(z.x, z.y + 270, z.width, 60), T("Vale para todo lo conectado a la misma red de cables, también las lámparas del juego. Prendido, cada cosa queda como estaba.", "Applies to everything on the same wire network, including the game's own lamps. When on, everything goes back to how it was."), Parrafo, Tenue);
    }

    internal static string Mayus(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s[1..];

    // ---------- el controlador ----------
    private static void Reglas(Rect z, Aparato a)
    {
        var l = a.Reglas;
        void Manda(List<Regla> n) => Inge.Pedir(Pide.Reglas, a, w =>
        {
            w.Write((byte)n.Count);
            foreach (var g in n)
                g.Escribir(w);
        }, null);
        List<Regla> Copia() => l.Select(Copia_).ToList();
        if (_regla >= l.Count)
            _regla = -1;
        Di(new Rect(z.x, z.y, 300, 22), (Comun.Idioma.Chino
            ? $"规则 · {l.Count} / {Motor.MaxReglas}"
            : T($"Reglas · {l.Count} de {Motor.MaxReglas}", $"Rules · {l.Count} of {Motor.MaxReglas}")), Texto, Oro);
        float y = z.y + 28;
        bool ed = _regla >= 0;
        float alto = ed ? 26 : 38;
        for (int i = 0; i < l.Count; i++)
        {
            var g = l[i];
            var r = new Rect(z.x, y, z.width, alto - 4);
            y += alto;
            var e = Event.current;
            bool enc = r.Contains(e.mousePosition);
            Caja(r, _regla == i ? new Color(.180f, .200f, .350f) : enc ? Viva : Tarjeta);
            Caja(new Rect(r.x, r.y, 4, r.height), g.Cumple ? Verde : new Color(1, 1, 1, .12f));
            Di(new Rect(r.x + 14, r.y, r.width - 150, r.height), Frase(g), Texto, g.Cumple ? Color.white : Claro);
            if (!ed)
            {
                if (Boton(new Rect(r.xMax - 124, r.y + 4, 30, r.height - 8), "↑", i > 0))
                {
                    var c = Copia();
                    (c[i - 1], c[i]) = (c[i], c[i - 1]);
                    Manda(c);
                    return;
                }
                if (Boton(new Rect(r.xMax - 88, r.y + 4, 80, r.height - 8), T("Quitar", "Remove"), true))
                {
                    var c = Copia();
                    c.RemoveAt(i);
                    Manda(c);
                    return;
                }
            }
            if (enc && e.type == EventType.MouseDown)
            {
                e.Use();
                _regla = _regla == i ? -1 : i;
            }
        }
        if (!ed)
        {
            if (l.Count < Motor.MaxReglas)
            {
                y += 6;
                if (Boton(new Rect(z.x, y, 170, 34), T("Agregar regla", "Add rule"), true))
                {
                    var c = Copia();
                    c.Add(new Regla { Que = Var.Noche, Mayor = true, A = Dest.Luces });
                    Manda(c);
                    _regla = c.Count - 1;
                }
                y += 44;
                Di(new Rect(z.x, y, z.width, 20), T("O empieza con una lista", "Or start from one of these"), Menor, Tenue);
                y += 24;
                var p = Ejemplos();
                for (int i = 0; i < p.Length && y < z.yMax - 24; i++)
                    if (Boton(new Rect(z.x + i % 2 * (z.width / 2 + 4), y + i / 2 * 36, z.width / 2 - 4, 30), Frase(p[i]), true))
                    {
                        var c = Copia();
                        c.Add(p[i]);
                        Manda(c);
                        return;
                    }
            }
            return;
        }
        // editar: tres renglones de botones que dicen la frase
        var k = Copia_(l[_regla]);
        bool toco = false;
        y += 8;
        Di(new Rect(z.x, y, 80, 22), T("SI", "IF"), Nombre, Oro);
        if (Boton(new Rect(z.xMax - 100, y - 2, 100, 26), T("Listo", "Done"), true))
        {
            _regla = -1;
            return;
        }
        y += 28;
        float w = (z.width - 30) / 6;
        for (int i = 0; i <= (int)Var.Cosas; i++)
        {
            var v = (Var)i;
            if (Boton(new Rect(z.x + i % 6 * (w + 6), y + i / 6 * 32, w, 28), Corta(v), true, k.Que == v))
            {
                if (k.Que != v)
                {
                    k.Que = v;
                    k.Valor = v switch { Var.Bateria => 20, Var.Hora => 19, Var.Viento => 60, Var.Temperatura => 0, Var.Genera => 100, Var.Gasta => 200, Var.Deposito => 30, Var.Cosas => 50, _ => 0 };
                    k.Mayor = Regla.SiNo(v) || v is Var.Hora or Var.Viento or Var.Gasta;
                    if (v == Var.Cosas && k.Item == 0)
                        k.Item = 392;
                    toco = true;
                }
            }
        }
        y += 70;
        if (Regla.SiNo(k.Que))
        {
            if (Boton(new Rect(z.x, y, 130, 28), T("Sí", "Yes"), true, k.Mayor))
            {
                k.Mayor = true;
                toco = true;
            }
            if (Boton(new Rect(z.x + 138, y, 130, 28), T("No", "No"), true, !k.Mayor))
            {
                k.Mayor = false;
                toco = true;
            }
        }
        else
        {
            var (pa, mi, ma) = Textos.Pasos(k.Que);
            if (Boton(new Rect(z.x, y, 130, 28), T("menos de", "less than"), true, !k.Mayor))
            {
                k.Mayor = false;
                toco = true;
            }
            if (Boton(new Rect(z.x + 138, y, 130, 28), T("más de", "more than"), true, k.Mayor))
            {
                k.Mayor = true;
                toco = true;
            }
            int s = 0;
            if (Boton(new Rect(z.x + 290, y, 40, 28), "−−", k.Valor > mi))
                s = -5;
            if (Boton(new Rect(z.x + 334, y, 36, 28), "−", k.Valor > mi))
                s = -1;
            Di(new Rect(z.x + 374, y, 90, 28), k.Valor + Textos.Unidad(k.Que), Centro, Color.white);
            if (Boton(new Rect(z.x + 468, y, 36, 28), "+", k.Valor < ma))
                s = 1;
            if (Boton(new Rect(z.x + 508, y, 40, 28), "++", k.Valor < ma))
                s = 5;
            if (s != 0)
            {
                k.Valor = (short)Mathf.Clamp(k.Valor + s * pa, mi, ma);
                toco = true;
            }
        }
        if (k.Que == Var.Cosas)
        {
            Icono(new Rect(z.x + 566, y - 2, 32, 32), Icon(k.Item), Color.white);
            var co = Conocidos();
            int q = co.IndexOf(k.Item);
            if (Boton(new Rect(z.x + 604, y, 30, 28), "<", co.Count > 0))
            {
                k.Item = (ushort)co[(q <= 0 ? co.Count : q) - 1];
                toco = true;
            }
            if (Boton(new Rect(z.x + 638, y, 30, 28), ">", co.Count > 0))
            {
                k.Item = (ushort)co[(q + 1) % co.Count];
                toco = true;
            }
        }
        y += 38;
        Di(new Rect(z.x, y, 140, 22), T("ENTONCES", "THEN"), Nombre, Oro);
        if (Boton(new Rect(z.x + 140, y - 2, 110, 28), Mayus(Textos.Accion(k.A, true)), true, k.Prender))
        {
            k.Prender = true;
            toco = true;
        }
        if (Boton(new Rect(z.x + 256, y - 2, 110, 28), Mayus(Textos.Accion(k.A, false)), true, !k.Prender))
        {
            k.Prender = false;
            toco = true;
        }
        if (Boton(new Rect(z.x + 386, y - 2, z.width - 386, 28), T("Si no, lo contrario", "Otherwise, the opposite"), true, k.Contrario))
        {
            k.Contrario = !k.Contrario;
            toco = true;
        }
        y += 34;
        w = (z.width - 36) / 7;
        for (int i = 0; i <= (int)Dest.GrupoH; i++)
        {
            var d = (Dest)i;
            if (Boton(new Rect(z.x + i % 7 * (w + 6), y + i / 7 * 32, w, 28), Mayus(Textos.De(d)), true, k.A == d))
            {
                k.A = d;
                toco = true;
            }
        }
        if (toco)
        {
            var c = Copia();
            c[_regla] = k;
            if (!Inge.Mando)
                a.Reglas[_regla] = k;
            Manda(c);
        }
    }

    private static Regla Copia_(Regla g) =>
        new() { Que = g.Que, Mayor = g.Mayor, Valor = g.Valor, Item = g.Item, A = g.A, Prender = g.Prender, Contrario = g.Contrario, Cumple = g.Cumple };
    private static string Corta(Var v) =>
    v switch { Var.Genera => T("Entra", "Power in"), Var.Gasta => T("Se gasta", "Power used"), Var.Deposito => T("Depósito", "Water tank"), Var.Cosas => T("Almacén", "Storage"), Var.Enemigo => T("Enemigo", "Enemy"), Var.Jugador => T("Jugador", "Player"), _ => Mayus(Textos.De(v)) };
    private static Regla[] Ejemplos() =>
        new[] { new Regla { Que = Var.Bateria, Valor = 20, A = Dest.Luces, Prender = false, Contrario = false }, new Regla { Que = Var.Deposito, Valor = 30, A = Dest.Bombas }, new Regla { Que = Var.Enemigo, Mayor = true, A = Dest.Sirenas }, new Regla { Que = Var.Noche, Mayor = true, A = Dest.Reflectores }, new Regla { Que = Var.Bateria, Valor = 25, A = Dest.Generadores }, new Regla { Que = Var.Lluvia, Mayor = true, A = Dest.Aspersores, Prender = false } };

    internal static string Frase(Regla g)
    {
        string v = Textos.De(g.Que), q = Regla.SiNo(g.Que) ? g.Mayor ? (Comun.Idioma.Chino ? $"{v}" : T($"es cierto: {v}", $"{v}")) : (Comun.Idioma.Chino ? $"没有{v}" : T($"no hay {v}", $"no {v}"))
        : g.Que == Var.Cosas ? (Comun.Idioma.Chino
        ? $"{Modelos.Nombre(g.Item)}{(g.Mayor ? "多于" : "少于")} {g.Valor}"
        : T($"hay {(g.Mayor ? "más" : "menos")} de {g.Valor} {Modelos.Nombre(g.Item)}", $"there are {(g.Mayor ? "more" : "fewer")} than {g.Valor} {Modelos.Nombre(g.Item)}"))
        : $"{v} {(g.Mayor ? ">" : "<")} {g.Valor}{Textos.Unidad(g.Que)}";
        if (Regla.SiNo(g.Que) && g.Mayor)
            q = g.Que switch { Var.Noche => T("es de noche", "it is night"), Var.Lluvia => T("llueve", "it is raining"), Var.Enemigo => T("hay un enemigo cerca", "an enemy is near"), _ => T("hay un jugador cerca", "a player is near") };
        else if (Regla.SiNo(g.Que))
            q = g.Que switch { Var.Noche => T("es de día", "it is day"), Var.Lluvia => T("no llueve", "it is not raining"), Var.Enemigo => T("no hay enemigos cerca", "no enemies are near"), _ => T("no hay jugadores cerca", "no players are near") };
        return (Comun.Idioma.Chino
        ? $"如果{q} → {Textos.Accion(g.A, g.Prender)}{Textos.De(g.A)}"
        : T($"SI {q} → {Textos.Accion(g.A, g.Prender)} {Textos.De(g.A)}", $"IF {q} → {Textos.Accion(g.A, g.Prender)} {Textos.De(g.A)}")) + (g.Contrario ? "" : T(" (y nada más)", " (only that)"));
    }

    // ---------- la computadora ----------
    private static void Compu(Rect z, Aparato a)
    {
        if (!a.Anda)
        {
            Di(z, !a.Activo
            ? T("Está apagada.", "It is off.")
            : T("Sin corriente no prende.", "It needs power to start."), Parrafo, Ambar);
            return;
        }
        string[] h = { T("Red", "Grid"), T("Aparatos", "Devices"), T("Cámaras", "Cameras"), T("Almacenes", "Storages") };
        for (int i = 0; i < 4; i++)
            if (Boton(new Rect(z.x + i * 128, z.y, 120, 30), h[i], true, Hoja == i))
            {
                Hoja = i;
                _pag = 0;
            }
        z = new Rect(z.x, z.y + 42, z.width, z.height - 42);
        if (Hoja == 0)
            Red_(z, a);
        else if (Hoja == 1)
            Lista_(z, a);
        else if (Hoja == 2)
            Camara(z, a);
        else
            Total(z, a);
    }

    private static List<(int, int)> _total = new();
    private static float _proxTotal;

    private static void Total(Rect z, Aparato a)
    {
        float t = Time.unscaledTime;
        if (t > _proxTotal)
        {
            _proxTotal = t + 2f;
            Inge.Pedir(Pide.Todas, a, null, b => _total = De(Motor.LeerTotal(b)).OrderByDescending(x => x.Item2).ToList());
        }
        int n = Inge.M.L.Count(x => x.EsAlmacen && Planta.Cerca(x, a)), s = _total.Sum(x => x.Item2);
        Buscador.Larga(new Rect(z.x, z.y, z.width, 27), ref _pag);
        z.y += 38;
        z.height -= 38;
        Lista(z, (Comun.Idioma.Chino
        ? $"{n} 个存储中共有 {s} 件物品"
        : T($"{s} objetos en {n} almacenes", $"{s} items in {n} storages")), Filtra(_total), ref _pag, 4, (_, _) => { }, null, Buscador.Usa
        ? Buscador.Nada
        : T("No hay nada guardado cerca.", "Nothing is stored nearby."));
    }

    private static void Dato(Rect r, string que, string v, Color c)
    {
        Caja(r, Tarjeta);
        Di(new Rect(r.x + 14, r.y + 8, r.width - 20, 18), que, Menor, Tenue);
        Di(new Rect(r.x + 14, r.y + 28, r.width - 20, 26), v, Nombre, c);
    }

    private static void Red_(Rect z, Aparato a)
    {
        if (a.Red == 0 || !Inge.M.Redes.TryGetValue(a.Red, out var r))
        {
            Di(new Rect(z.x, z.y, z.width, 60), T("No está conectado. Los aparatos pegados (a menos de 3 metros) comparten la corriente solos. Para más lejos, con el cable en la mano: clic en la cajita gris con cobre de este aparato y clic en la de otro.", "Not connected. Devices next to each other (within 3 metres) share power by themselves. For longer distances, hold the wire: click this device's small grey box with copper, then click another device's."), Parrafo, Ambar);
            return;
        }
        Di(new Rect(z.x, z.y, z.width, 22), T("La red de cables", "The wire network"), Texto, Oro);
        float w = (z.width - 24) / 3, y = z.y + 28;
        Dato(new Rect(z.x, y, w, 62), T("Entra", "In"), $"{r.Da:F0} W", r.Falta ? Lienzo.Rojo : Verde);
        Dato(new Rect(z.x + w + 12, y, w, 62), T("Se gasta", "Used"), $"{r.Pide:F0} W", r.Falta ? Lienzo.Rojo : Color.white);
        Dato(new Rect(z.x + 2 * (w + 12), y, w, 62), T("Baterías", "Batteries"), r.Cabe < .5f ? T("ninguna", "none") : $"{r.Carga / r.Cabe * 100:F0} %", r.Cabe > .5f && r.Carga / r.Cabe < .2f ? Lienzo.Rojo : Color.white);
        y += 72;
        Barra(new Rect(z.x, y, z.width, 8), r.Da < 1 ? 1 : r.Pide / r.Da, r.Falta ? Lienzo.Rojo : r.Pide > r.Da * .8f ? Ambar : Verde);
        y += 20;
        if (r.Falta)
        {
            Di(new Rect(z.x, y, z.width, 22), (Comun.Idioma.Chino
            ? $"缺少 {r.Pide - r.Da:F0} W。启动发电机、增加太阳能板或关闭某些设备。"
            : T($"Faltan {r.Pide - r.Da:F0} W. Prende un generador, agrega paneles o apaga algo.", $"{r.Pide - r.Da:F0} W short. Start a generator, add panels or turn something off.")), Texto, Lienzo.Rojo);
            y += 26;
        }
        var g = Inge.M.L.Where(q => q.Red == a.Red).GroupBy(q => q.Tipo).OrderBy(q => q.Key).ToList();
        int col = 3, i = 0;
        foreach (var q in g)
        {
            var c = new Rect(z.x + i % col * (w + 12), y + i / col * 30, w, 26);
            if (c.yMax > z.yMax)
                break;
            Caja(c, Viva);
            Di(new Rect(c.x + 10, c.y, w - 60, 26), Obra.Nombre(q.Key), Menor, Color.white);
            int si = q.Count(x => x.Corriente && x.Activo || x.EsFuente && x.Da > 0);
            Di(new Rect(c.xMax - 58, c.y, 50, 26), q.Count() == si ? $"× {si}" : $"{si}/{q.Count()}", Derecha, si == q.Count() ? Verde : Ambar);
            i++;
        }
        if (r.DaOtro > 0)
        {
            var c = new Rect(z.x + i % col * (w + 12), y + i / col * 30, w, 26);
            if (c.yMax <= z.yMax)
            {
                Caja(c, Viva);
                Di(new Rect(c.x + 10, c.y, w - 70, 26), T("Paneles y otros", "Panels and others"), Menor, Color.white);
                Di(new Rect(c.xMax - 68, c.y, 60, 26), $"{r.DaOtro:F0} W", Derecha, Verde);
            }
        }
    }

    private static void Lista_(Rect z, Aparato a)
    {
        var l = Inge.M.L.Where(q => q.Red == a.Red
            && (q.SeManda || q.Tipo is Tipo.Bateria or Tipo.Interruptor or Tipo.Controlador or Tipo.Sensor)).OrderBy(q => q.Tipo).ThenBy(q => q.Num).ToList();
        const int por = 26;
        int pags = Math.Max(1, (l.Count + por - 1) / por);
        _pag = Mathf.Clamp(_pag, 0, pags - 1);
        if (pags > 1)
        {
            if (Boton(new Rect(z.xMax - 84, z.y - 38, 26, 22), "<", _pag > 0))
                _pag--;
            Di(new Rect(z.xMax - 58, z.y - 38, 32, 22), $"{_pag + 1}/{pags}", MenorC, Tenue);
            if (Boton(new Rect(z.xMax - 26, z.y - 38, 26, 22), ">", _pag < pags - 1))
                _pag++;
        }
        float w = (z.width - 12) / 2;
        for (int i = _pag * por; i < l.Count && i < (_pag + 1) * por; i++)
        {
            var q = l[i];
            int k = i - _pag * por;
            var r = new Rect(z.x + k % 2 * (w + 12), z.y + k / 2 * 38, w, 34);
            if (r.yMax > z.yMax + 4)
                break;
            Caja(r, Tarjeta);
            Caja(new Rect(r.x, r.y, 4, r.height), De(q));
            Di(new Rect(r.x + 14, r.y, 150, r.height), Obra.Nombre(q.Tipo) + (q.Grupo > 0 ? " " + (char)('A' + q.Grupo - 1) : ""), Menor, Color.white);
            Di(new Rect(r.x + 160, r.y, w - 250, r.height), Como(q), Menor, De(q));
            if ((q.SeManda || q.Tipo is Tipo.Interruptor or Tipo.Controlador)
            && Boton(new Rect(r.xMax - 82, r.y + 4, 76, r.height - 8), q.Prende ? T("Apagar", "Turn off") : T("Prender", "Turn on"), true, q.Prende))
                Alternar(q);
        }
    }

    private static void Camara(Rect z, Aparato a)
    {
        var l = a.EsCamara
            ? new List<Aparato> { a }
            : Inge.M.L.Where(q => q.EsCamara && q.Red == a.Red).ToList();
        if (l.Count == 0)
        {
            Di(new Rect(z.x, z.y, z.width, 40), T("No hay cámaras en esta red.", "There are no cameras on this network."), Parrafo, Tenue);
            return;
        }
        _cam = (_cam % l.Count + l.Count) % l.Count;
        var c = l[_cam];
        float w = Mathf.Min(z.width, (z.height - 88) * 16 / 9f);
        var r = new Rect(z.x + (z.width - w) / 2, z.y, w, w * 9 / 16f);
        Camaras.Pinta(r, c, Comun.Idioma.Chino ? $"摄像头 {_cam + 1}" : T($"CÁMARA {_cam + 1}", $"CAMERA {_cam + 1}"), 1);
        var s = Inge.M.L.FirstOrDefault(q => q.Tipo == Tipo.Sensor && q.Red == a.Red && q.Enemigo);
        if (s != null && c.Anda)
            DiS(new Rect(r.x, r.yMax - 34, r.width, 24), T("¡ENEMIGO DETECTADO!", "ENEMY DETECTED!"), Centro, Lienzo.Rojo);
        float b = r.yMax + 10, x = z.x;
        if (Boton(new Rect(x, b, 44, 32), "<", l.Count > 1))
            _cam--;
        Di(new Rect(x + 48, b, 74, 32), $"{_cam + 1} / {l.Count}", Centro, Tenue);
        if (Boton(new Rect(x + 126, b, 44, 32), ">", l.Count > 1))
            _cam++;
        x = z.xMax - 3 * 124 + 8;
        for (int i = 0; i < 3; i++)
            if (Boton(new Rect(x + i * 124, b, 116, 32), Camaras.DeVista(i), true, Camaras.Vista(c) == i))
                Camaras.Cambia(c, i);
        b += 40;
        x = z.x;
        if (Boton(new Rect(x, b, 40, 32), "←", true))
            Camaras.Gira(c, -1, 0);
        if (Boton(new Rect(x + 44, b, 40, 32), "→", true))
            Camaras.Gira(c, 1, 0);
        if (Boton(new Rect(x + 88, b, 40, 32), "↑", true))
            Camaras.Gira(c, 0, -1);
        if (Boton(new Rect(x + 132, b, 40, 32), "↓", true))
            Camaras.Gira(c, 0, 1);
        if (Boton(new Rect(x + 188, b, 150, 32), T("Girar sola", "Sweep", "自动转动"), true, !Camaras.Quieta(c)))
            Camaras.Ronda(c);
        x = z.xMax - 3 * 124 + 8;
        Di(new Rect(x, b, 60, 32), "Zoom", Texto, Tenue);
        int zo = Camaras.Zoom(c);
        if (Boton(new Rect(x + 124, b, 54, 32), "−", zo > 0))
            Camaras.Acerca(c, -1);
        Di(new Rect(x + 182, b, 58, 32), Camaras.DeZoom(c), Centro, Color.white);
        if (Boton(new Rect(x + 244, b, 54, 32), "+", zo < 3))
            Camaras.Acerca(c, 1);
        float ru = Event.current.type == EventType.ScrollWheel && r.Contains(Event.current.mousePosition)
            ? Event.current.delta.y
            : 0;
        if (ru != 0)
        {
            Event.current.Use();
            Camaras.Acerca(c, ru < 0 ? 1 : -1);
        }
    }

    internal static Color Color_(Aparato a) => De(a);
}
