// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using System;
using UnityEngine;
using static Comun.Idioma;
namespace Agricultura;
/// <summary>El letrero sobre la parcela que se mira: qué es, cómo está de agua y de salud, y qué hace la tecla. Solo existe mientras hay algo que decir.</summary>
public class Cartel : MonoBehaviour
{
    public Cartel(IntPtr p) : base(p) { }
    private static Cartel _yo;
    private static string _a, _b, _c;
    private static float _van, _agua, _salud, _avance;
    private static bool _barras, _planta;
    private static Color _color;
    private static GUIStyle _e1, _e2;
    private static readonly Color Oro = new(.76f, .84f, 1f), Azul = new(.36f, .68f, 1f), Verde = new(.42f, .84f, .42f), Rojo = new(1f, .42f, .32f), Ambar = new(.80f, .62f, 1f);

    internal static void Quitar()
    {
        if (_yo != null && _yo.enabled) _yo.enabled = false;
    }

    internal static string Texto(Parcela p)
    {
        if (p.Tipo == Clase.Compostera)
        {
            int hay = Motor.Listas(p);
            return T("Compostera · ", "Compost bin · ") + (hay > 0 ? (Chino ? $"{hay} 份堆肥可取" : T($"{hay} de compost listos", $"{hay} compost ready"))
            : p.Nutri > .01 ? T("pudriéndose", "rotting")
            : T("vacía", "empty"));
        }
        if (p.Tipo == Clase.Silo)
        {
            int hay = Motor.Dentro_(p);
            return T("Silo", "Silo") + " · " + (hay == 0
            ? T("vacío", "empty")
            : (Chino
            ? $"{hay} / {Motor.CabeSilo} 件"
            : T($"{hay} de {Motor.CabeSilo} frutos", $"{hay} of {Motor.CabeSilo} items")));
        }
        if (p.Tipo == Clase.Secadero)
        {
            int secas = p.Cosas[0], crudas = Motor.Dentro_(p) - secas;
            string s = crudas > 0
            ? (Chino
            ? $"晾晒中 {p.Avance * 100:F0}%"
            : T($"secándose {p.Avance * 100:F0} %", $"drying {p.Avance * 100:F0}%"))
            : "", l = secas > 0
            ? (Chino
            ? $"{secas} 份可取"
            : T(secas == 1 ? "1 porción lista" : $"{secas} porciones listas", secas == 1 ? "1 portion ready" : $"{secas} portions ready"))
            : "";
            return T("Secadero · ", "Drying rack · ") + (l + s == "" ? T("vacío", "empty") : l != "" && s != "" ? l + " · " + s : l + s);
        }
        if (p.Tipo == Clase.Semillero)
        {
            int hay = Motor.Dentro_(p), v = p.Cosas.Length / 3;
            return T("Armario de semillas · ", "Seed cabinet · ") + (hay == 0
            ? T("vacío", "empty")
            : (Chino
            ? $"{hay} 粒种子，{v} 个品种"
            : T($"{hay} semilla{(hay == 1 ? "" : "s")}, {v} variedad{(v == 1 ? "" : "es")}", $"{hay} seed{(hay == 1 ? "" : "s")}, {v} variet{(v == 1 ? "y" : "ies")}")));
        }
        if (p.Tipo == Clase.Cosechadora)
            return T("Cosechadora · ", "Harvester · ") + p.Como switch { Marcha.Apagado => T("sin corriente", "no power"), Marcha.SinSilo => T("sin silo", "no silo"), Marcha.Lleno => T("silo lleno", "silo full"), Marcha.Andando => T("cosechando", "harvesting"), _ => T("lista", "ready") };
        if (p.Guarda)
            return (p.Tipo == Clase.Bidon
            ? T("Bidón de agua", "Water barrel")
            : T("Depósito de agua", "Water tank")) + (Chino
            ? $" · 剩 {Motor.Quedan(p)} / {Motor.Llenos(p.Tipo)} 次浇水"
            : T($" · {Motor.Quedan(p)} de {Motor.Llenos(p.Tipo)} riegos", $" · {Motor.Quedan(p)} of {Motor.Llenos(p.Tipo)} waterings"));
        string como = p.Como switch { Marcha.Apagado => T("sin corriente", "no power"), Marcha.SinAgua => T("sin agua", "no water"), Marcha.Andando => p.Tipo == Clase.Bomba ? T("bombeando", "pumping") : T("regando", "watering"), _ => p.Tipo == Clase.Bomba ? T("todo está lleno", "everything is full") : T("listo", "ready") };
        if (p.Tipo == Clase.Aspersor)
            return T("Aspersor · ", "Sprinkler · ") + como;
        if (p.Tipo == Clase.Bomba)
            return T("Bomba de agua · ", "Water pump · ") + como;
        if (p.Tipo == Clase.Invernadero)
            return T("Invernadero", "Greenhouse");
        if (p.Tipo == Clase.Control)
            return p.Como == Marcha.Apagado
            ? T("Control de riego · sin corriente", "Irrigation control · no power")
            : (Chino
            ? $"灌溉控制器 · 水分低于 {Motor.Umbral(p) * 100:F0}%"
            : T($"Control de riego · regar si baja del {Motor.Umbral(p) * 100:F0} %", $"Irrigation control · water below {Motor.Umbral(p) * 100:F0}%"));
        if (!p.Lista)
            return T("Tierra a medio labrar", "Half-tilled soil");
        var f = Motor.De(p.Cultivo);
        if (f == null)
            return T("Tierra labrada", "Tilled soil") + (p.Bajo ? T(" · invernadero", " · greenhouse") : "");
        int e = Motor.Etapa(p);
        string n = T(f.Es, f.En);
        if (p.Muerta)
            return n + T(" · se secó", " · withered");
        if (e == 3)
            return n + T(" · para cosechar", " · ready to harvest");
        return n + (e switch { 0 => T(" · brotando ", " · sprouting "), 1 => T(" · creciendo ", " · growing "), _ => T(" · madurando ", " · ripening ") }) + Mathf.FloorToInt((float)p.Avance * 100f) + " %";
    }

    internal static void Poner(Parcela p, float van)
    {
        if (_yo == null)
        {
            var g = new GameObject("AgroCartel");
            DontDestroyOnLoad(g);
            g.hideFlags = HideFlags.HideAndDontSave;
            _yo = g.AddComponent<Cartel>();
            _yo.useGUILayout = false;
        }
        _a = Texto(p);
        _filas.Clear();
        string k = Huerto.Tecla.ToString(), s = Huerto.TeclaB.ToString(), q = (Chino ? $"按住 [{k}]：移除" : T($"Sostén [{k}]: quitar", $"Hold [{k}]: remove"));
        var f = Motor.De(p.Cultivo);
        _color = p.Muerta ? Rojo : Oro;
        _barras = p.Lista;
        _planta = f != null && !p.Muerta;
        _agua = (float)p.Agua;
        _salud = (float)p.Salud;
        _avance = (float)p.Avance;
        bool sed = Huerto.M.ConSed;
        var el = Motor.De(Semillas.Elegida);
        string cual = (Chino ? T(el.Es, el.En) : T(el.Es.ToLowerInvariant(), el.En.ToLowerInvariant()));
        var abono = Semillas.Modo > 0 ? Semillas.Mezclas[Semillas.Modo - 1] : null;
        _b = Huerto.Toca(p) switch
        {
            Huerto.Hacer.Regar => (Chino
                ? $"[{k}] 浇水（剩 {Regadera.Quedan()} 次）     "
                : T($"[{k}] Regar (quedan {Regadera.Quedan()})     ", $"[{k}] Water ({Regadera.Quedan()} left)     ")) + q,
            Huerto.Hacer.SinAgua => T("La regadera está vacía     ", "The watering can is empty     ") + q,
            Huerto.Hacer.Sembrar => (Chino
                ? $"[{k}] 播种 {cual}（{Semillas.Hay(Semillas.Elegida)}）     [{s}] 切换     "
                : T($"[{k}] Sembrar {cual} ({Semillas.Hay(Semillas.Elegida)})     [{s}] cambiar     ", $"[{k}] Plant {cual} ({Semillas.Hay(Semillas.Elegida)})     [{s}] switch     ")) + q,
            Huerto.Hacer.Compostera or Huerto.Hacer.Almacen => (Chino ? $"[{k}] 打开" : T($"[{k}] Abrir", $"[{k}] Open")),
            Huerto.Hacer.Llenar => (Chino ? $"[{k}] 装满浇水壶" : T($"[{k}] Llenar la regadera", $"[{k}] Fill the watering can")),
            Huerto.Hacer.Verter => (Chino
                ? $"[{k}] 倒入浇水壶的水"
                : T($"[{k}] Echarle el agua de la regadera", $"[{k}] Pour in the watering can")),
            Huerto.Hacer.SinRegadera => T("Con la regadera en la mano puedes llenarla aquí", "Hold the watering can to fill it here"),
            Huerto.Hacer.BidonVacio => T("Se llena con la lluvia o con una bomba", "Rain or a pump fills it"),
            Huerto.Hacer.Desyerbar => (Chino
                ? $"[{k}] 拔除杂草     "
                : T($"[{k}] Arrancar la maleza     ", $"[{k}] Pull the weeds     ")) + q,
            Huerto.Hacer.Tratar => (Chino
                ? $"[{k}] 使用药剂（{Semillas.Dosis(Semillas.Remedio(p.Plaga))}）     "
                : T($"[{k}] Echar remedio ({Semillas.Dosis(Semillas.Remedio(p.Plaga))})     ", $"[{k}] Apply remedy ({Semillas.Dosis(Semillas.Remedio(p.Plaga))})     ")) + q,
            Huerto.Hacer.Abonar => (Chino
                ? $"[{k}] 施用{T(abono?.Es, abono?.En)}（{Semillas.Dosis(Semillas.Modo)}）     [{s}] 切换     "
                : T($"[{k}] Echar {abono?.Es.ToLowerInvariant()} ({Semillas.Dosis(Semillas.Modo)})     [{s}] cambiar     ", $"[{k}] Apply {abono?.En.ToLowerInvariant()} ({Semillas.Dosis(Semillas.Modo)})     [{s}] switch     ")) + q,
            Huerto.Hacer.SinBolsa => (Chino
                ? $"播种需要种子袋     按住 [{s}]：指南     "
                : T($"Para sembrar necesitas una bolsa de cultivo     Sostén [{s}]: guía     ", $"You need a seed bag to plant     Hold [{s}]: guide     ")) + q,
            Huerto.Hacer.SinSemillas => (Chino
                ? $"你没有种子     按住 [{s}]：打开种子袋     "
                : T($"No tienes semillas     Sostén [{s}]: abrir la bolsa     ", $"You have no seeds     Hold [{s}]: open the bag     ")) + q,
            Huerto.Hacer.Limpiar => (Chino
                ? $"[{k}] 清理土地     "
                : T($"[{k}] Limpiar la tierra     ", $"[{k}] Clear the soil     ")) + q,
            Huerto.Hacer.Cosechar => (Chino ? $"[{k}] 收获     " : T($"[{k}] Cosechar     ", $"[{k}] Harvest     ")) + q,
            _ => p.Guarda ? T("Está lleno", "It is full")
                : p.Tipo == Clase.Control ? (Chino ? $"[{s}] 更改浇水时机" : T($"[{s}] Cambiar cuándo riega", $"[{s}] Change when it waters"))
                : p.Tipo == Clase.Cosechadora ? (Chino
                ? $"[{s}] 收获后重新播种：{(p.Repite == 1 ? "是" : "否")}"
                : T($"[{s}] Resembrar al cosechar: {(p.Repite == 1 ? "sí" : "no")}", $"[{s}] Replant after harvest: {(p.Repite == 1 ? "yes" : "no")}"))
                : p.EsAparato ? Pista(p)
                : p.Lista ? q
                : T("Golpéala otra vez con la azada", "Hit it again with the hoe")
        };
        _c = p.Tipo == Clase.Control ? Zona(p)
            : p.Tipo == Clase.Cosechadora ? Cosecha(p)
            : p.Tipo == Clase.Secadero && Motor.Dentro_(p) > p.Cosas[0] && Huerto.Tiempo().Llueve ? T("Con lluvia no se seca nada.", "Nothing dries in the rain.")
            : Aviso(p, f, sed);
        if (_barras) Ficha(p, f);
        _van = van;
        if (!_yo.enabled) _yo.enabled = true;
    }

    // La ficha de una parcela va de arriba abajo: un dato por renglón, con su barra y su número.
    private static readonly System.Collections.Generic.List<(string Que, float Cuanto, string Dice, Color Color)> _filas = new();
    private static string _nombre, _estado;
    private static string[] _teclas = Array.Empty<string>();
    private static string _deTeclas;
    private static readonly Color Blanco = new(.95f, .96f, .98f), Aviso_ = new(.86f, .76f, 1f), Lila = new(.66f, .62f, 1f), Tierra = new(.42f, .80f, .74f);
    private static string Por(double v) => Mathf.RoundToInt((float)v * 100f) + " %";

    private static void Ficha(Parcela p, Ficha f)
    {
        int i = _a.IndexOf(" · ", StringComparison.Ordinal);
        _nombre = i < 0 ? _a : _a.Substring(0, i);
        _estado = i < 0 ? null : _a.Substring(i + 3);
        bool crece = _planta && Motor.Etapa(p) < 3;
        if (crece)
        {
            int q = _estado.LastIndexOf(' ', _estado.Length - 3);
            string e = _estado.Substring(0, q);
            _filas.Add((char.ToUpper(e[0]) + e.Substring(1), _avance, Mathf.FloorToInt(_avance * 100f) + " %", Lila));
            _estado = null;
        }
        _filas.Add((T("Agua", "Water", "水分"), _agua, Por(p.Agua), _agua < Motor.Poca ? Rojo : Azul));
        if (_planta)
            _filas.Add((T("Salud", "Health", "健康"), _salud, Por(p.Salud), _salud < .35f ? Rojo : _salud < .7f ? Ambar : Verde));
        if (Huerto.M.ConSuelo && Objetos.Tengo(Objetos.Medidor) > 0)     // los números de la tierra, solo para quien lleva el medidor
        {
            _filas.Add((T("Nutrientes", "Nutrients", "养分"), (float)p.Nutri, Por(p.Nutri), p.Nutri < Motor.Cansada ? Rojo : Tierra));
            _filas.Add((T("Materia", "Matter", "有机质"), (float)p.Materia, Por(p.Materia), Tierra));
            int ph = f == null ? 0 : p.Ph < f.PhMin - .2 ? -1 : p.Ph > f.PhMax + .2 ? 1 : 0;
            _filas.Add((T("Acidez (pH)", "Soil pH", "酸碱度"), -1f, p.Ph.ToString("F1") + (f == null ? ""
            : ph == 0 ? T(" · bien", " · good", " · 合适")
            : ph < 0 ? T(" · muy ácida", " · too acidic", " · 过酸")
            : T(" · poco ácida", " · too alkaline", " · 过碱")), ph == 0 ? Blanco : Rojo));
        }
        if (_deTeclas != _b)
        {
            _deTeclas = _b;
            _teclas = _b.Split("     ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
    }

    private static GUIStyle _f1, _f2, _f3, _f4;
    private static float _altoAviso;
    private static string _deAviso;
    private static float _conK;

    private static void Pintar(float k)
    {
        if (_f1 == null)
        {
            _f1 = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            _f2 = new GUIStyle(_f1) { fontStyle = FontStyle.Normal };
            _f3 = new GUIStyle(_f1) { alignment = TextAnchor.MiddleRight };
            _f4 = new GUIStyle(_f2) { alignment = TextAnchor.UpperLeft, wordWrap = true };
        }
        _f1.fontSize = Mathf.RoundToInt(25 * k);
        _f2.fontSize = _f3.fontSize = Mathf.RoundToInt(18 * k);
        _f4.fontSize = Mathf.RoundToInt(17 * k);
        int larga = 0;
        foreach (var t in _teclas)
            larga = Mathf.Max(larga, t.Length);
        float w = Mathf.Max(372f, larga * 8.8f + 40f) * k, m = 18 * k, u = w - 2 * m, fila = 29 * k;
        if (_c != null && (_deAviso != _c || _conK != k))
        {
            _deAviso = _c;
            _conK = k;
            _altoAviso = _f4.CalcHeight(new GUIContent(_c), u);
        }
        float h = 52 * k + (_estado != null ? 26 * k : 0) + _filas.Count * fila + (_c != null ? _altoAviso + 8 * k : 0) + 14 * k + _teclas.Length * 25 * k + 8 * k, x = Mathf.Min(Screen.width / 2f + 130 * k, Screen.width - w - 12 * k), y = Mathf.Clamp(Screen.height * .5f - h * .42f, 12 * k, Screen.height - h - 12 * k);
        Caja(new Rect(x, y, w, h), new Color(.04f, .05f, .08f, .80f));
        Caja(new Rect(x, y, 4 * k, h), _color);
        x += m;
        float z = y + 10 * k;
        Sombra(new Rect(x, z, u, 34 * k), _nombre, _f1, _color);
        z += 38 * k;
        if (_estado != null)
        {
            Sombra(new Rect(x, z, u, 24 * k), char.ToUpper(_estado[0]) + _estado.Substring(1), _f2, _planta ? Verde : _color == Rojo ? Rojo : Blanco);
            z += 26 * k;
        }
        foreach (var d in _filas)
        {
            Sombra(new Rect(x, z, 130 * k, fila), d.Que, _f2, Blanco);
            Sombra(new Rect(x + (d.Cuanto < 0 ? 120 * k : 270 * k), z, u - (d.Cuanto < 0 ? 120 * k : 270 * k), fila), d.Dice, _f3, d.Color);
            if (d.Cuanto >= 0)
            {
                var r = new Rect(x + 122 * k, z + fila / 2f - 5 * k, 148 * k, 10 * k);
                Caja(r, new Color(1, 1, 1, .18f));
                r.width *= Mathf.Clamp01(d.Cuanto);
                Caja(r, d.Color);
            }
            z += fila;
        }
        if (_c != null)
        {
            z += 4 * k;
            Sombra(new Rect(x, z, u, _altoAviso + 2 * k), _c, _f4, _planta && _agua <= .02f && Huerto.M.ConSed ? Rojo : Aviso_);
            z += _altoAviso + 4 * k;
        }
        z += 6 * k;
        Caja(new Rect(x, z, u, Mathf.Max(1f, k)), new Color(1, 1, 1, .22f));
        z += 6 * k;
        foreach (var t in _teclas)
        {
            Sombra(new Rect(x, z, u, 25 * k), t, _f2, Blanco);
            z += 25 * k;
        }
        if (_van > .35f)
        {
            var r = new Rect(x, y + h + 5 * k, u, 6 * k);
            Caja(r, new Color(0, 0, 0, .6f));
            r.width *= Mathf.Clamp01(_van / Huerto.Sostener);
            Caja(r, new Color(1f, .45f, .3f));
        }
    }

    /// <summary>Qué le falta a un aspersor o a una bomba, o qué está haciendo.</summary>
    private static string Pista(Parcela p)
    {
        if (p.Como == Marcha.Apagado) return SinLuz(p);
        if (p.Tipo == Clase.Bomba)
            return p.Como switch { Marcha.SinAgua => Seca(p), Marcha.Andando => T("Llena los depósitos y bidones a menos de 40 metros", "Fills tanks and barrels within 40 meters"), _ => T("Espera a que los depósitos o bidones bajen", "Waiting for tanks or barrels to go down") };
        if (p.Como == Marcha.SinAgua)
            return Huerto.M.Fuente(p, false) == null
            ? T("Pon un bidón o un depósito a menos de 16 metros", "Place a barrel or a tank within 16 meters")
            : T("El depósito está vacío", "The tank is empty");
        return Huerto.M.ControlDe(p) is { } c
        ? (Chino
        ? $"控制器在水分低于 {Motor.Umbral(c) * 100:F0}% 时启动"
        : T($"El control lo enciende si algo baja del {Motor.Umbral(c) * 100:F0} %", $"The control turns it on below {Motor.Umbral(c) * 100:F0}%"))
        : T("Riega lo que se esté secando a 6 metros", "Waters whatever is drying within 6 meters");
    }

    private static string Seca(Parcela p)
    {
        if (!Pozos.Hay)
            return T("Tiene que estar al lado de un río o un lago", "It must be next to a stream or a lake", "必须放在河流或湖泊旁边");
        var w = Pozos.Cerca(new UnityEngine.Vector3(p.X, p.Y, p.Z));
        if (w == null)
            return T("Tiene que estar al lado de un río, un lago o un pozo", "It must be next to a stream, a lake or a well", "必须放在河流、湖泊或水井旁边");
        return Pozos.Helado(w)
            ? T("El pozo está congelado. Con muro de piedra no se congela", "The well is frozen. With a stone wall it never freezes", "水井结冰了。加上石墙就不会结冰")
            : T("El pozo está bajo. Sigue sola cuando suba el agua", "The well is low. It goes on by itself as water returns", "水井水位低，水回升后会自动继续");
    }

    /// <summary>Qué le falta a la cosechadora, o qué hace.</summary>
    /// <summary>Por qué un aparato no tiene corriente: sin conectar, apagado a mano, de noche o porque la red pide más de lo que llega.</summary>
    private static string SinLuz(Parcela p)
    {
        bool ella = p.Tipo is Clase.Bomba or Clase.Cosechadora;
        var (red, prendido, da, pide) = Aparato.Red(p);
        if (!red)
            return T(ella ? "Conéctala con cable a un panel solar" : "Conéctalo con cable a un panel solar", "Wire it to a solar panel");
        if (!prendido)
            return T(ella
            ? "Está apagada: sostén [E] para encenderla"
            : "Está apagado: sostén [E] para encenderlo", "It is switched off: hold [E] to turn it on");
        return da < pide * .1f ? T("De noche el panel no da. Ponle al lado una batería de carrito de golf", "Panels give nothing at night. Put a golf cart battery next to it")
            : da < pide ? (Chino
            ? $"电力不足：需要 {pide:F0}，可用 {da:F0}。请再加一块太阳能板"
            : T($"Falta corriente: se necesitan {pide:F0} y llegan {da:F0}. Añade otro panel", $"Not enough power: {pide:F0} needed, {da:F0} available. Add another panel"))
            : T("La corriente está volviendo", "Power is coming back");
    }

    private static string Cosecha(Parcela p) =>
        p.Como switch { Marcha.Apagado => SinLuz(p), Marcha.SinSilo => T("Pon un silo a menos de 16 metros: ahí guarda lo que recoge.", "Place a silo within 16 meters: it stores the harvest there."), Marcha.Lleno => T("Saca algo del silo para que pueda seguir.", "Take something out of the silo so it can go on."), _ => T("Recoge lo maduro a menos de 6 metros y lo lleva al silo.", "Picks ripe crops within 6 meters and takes them to the silo.") };
    private static float _proxZona;
    private static Parcela _deZona;
    private static string _zona;

    /// <summary>Lo que miden los sensores del control: se vuelve a contar una vez por segundo, y solo mientras se mira.</summary>
    private static string Zona(Parcela p)
    {
        if (p.Como == Marcha.Apagado)
            return SinLuz(p);
        if (_deZona == p && Time.unscaledTime < _proxZona)
            return _zona;
        _deZona = p;
        _proxZona = Time.unscaledTime + 1f;
        var z = Huerto.M.Zona(p);
        return _zona = z.Parcelas == 0
            ? T("No hay parcelas a menos de 16 metros.", "No plots within 16 meters.")
            : (Chino
            ? $"{z.Parcelas} 个地块，最干 {z.Seca * 100:F0}%   ·   {(z.Enfermas == 0 ? "全部健康" : z.Enfermas + " 个有问题")}   ·   {z.Aspersores} 个洒水器   ·   储水 {z.Riegos} 次"
            : T($"{z.Parcelas} parcelas, la más seca {z.Seca * 100:F0} %   ·   {(z.Enfermas == 0 ? "todas sanas" : z.Enfermas + " con problemas")}   ·   {z.Aspersores} aspersor{(z.Aspersores == 1 ? "" : "es")}   ·   {z.Riegos} riegos guardados", $"{z.Parcelas} plots, driest {z.Seca * 100:F0}%   ·   {(z.Enfermas == 0 ? "all healthy" : z.Enfermas + " in trouble")}   ·   {z.Aspersores} sprinkler{(z.Aspersores == 1 ? "" : "s")}   ·   {z.Riegos} waterings stored"));
    }

    /// <summary>Lo más urgente que le pasa a la parcela, y qué hacer.</summary>
    private static string Aviso(Parcela p, Ficha f, bool sed)
    {
        if (!p.Lista) return null;
        bool viva = f != null && !p.Muerta, suelo = Huerto.M.ConSuelo;
        if (viva && p.Plaga is Plaga.Hongo or Plaga.Pulgon)
        {
            bool h = p.Plaga == Plaga.Hongo;
            int d = Semillas.Dosis(Semillas.Remedio(p.Plaga));
            string n = h ? T("Tiene hongo: ", "It has fungus: ") : T("Tiene pulgón: ", "It has aphids: ");
            if (d == 0)
                return n + (h
                ? T("prepara remedio de cebolla en la bolsa.", "make onion remedy in the bag.")
                : T("prepara remedio de ají en la bolsa.", "make chili remedy in the bag."));
            return n + (Objetos.Tengo(Objetos.Rociador) > 0
            ? T("échale el remedio.", "apply the remedy.")
            : T("te falta un rociador: botella de vodka, cable y cinta.", "you need a sprayer: vodka bottle, wire and duct tape."));
        }
        if (viva && sed && p.Agua <= .02)
            return T("¡Tiene sed! Si sigue seca se muere.", "It's thirsty! It will die if it stays dry.");
        if (viva && sed && p.Agua < Motor.Poca)
            return T("Le falta agua: crece despacio.", "Low on water: growing slowly.");
        if (p.Plaga == Plaga.Maleza)
            return T("La maleza le quita agua y alimento.", "Weeds steal its water and food.");
        if (Semillas.Modo > 0 && Motor.Quema(p, (Abono)Semillas.Modo))
            return T("Cuidado: ya está bien abonada, y esto la quema.", "Careful: it is already well fed, and this will burn it.");
        if (viva && !p.Bajo && !p.Madura && f.Epoca[Huerto.Tiempo().Estacion & 3] < .3f)
            return T("Con este frío casi no crece.", "It barely grows in this cold.");
        if (viva && p.Madura && Huerto.M.SeCruza(p))
            return T("Se cruza con la variedad de al lado: la semilla puede salir de las dos.", "It crosses with the variety next to it: the seed can take after both.");
        if (!suelo || p.Muerta)
            return null;
        if (p.Nutri < Motor.Cansada)
            return T("La tierra está cansada: abónala o siembra fríjol.", "The soil is tired: fertilize it or plant beans.");
        var e = f ?? (Semillas.Modo == 0 && Semillas.Hay(Semillas.Elegida) > 0
            ? Motor.De(Semillas.Elegida)
            : null);
        if (e == null)
            return null;
        if (f == null && Motor.SeRepite(p, e.Id))
            return T("Aquí hubo algo de la misma familia: mejor cambia de cultivo.", "The same family grew here: better switch crops.");
        return p.Ph < e.PhMin - .2 ? T("La tierra es muy ácida para este cultivo: échale ceniza.", "The soil is too acidic for this crop: add ash.")
            : p.Ph > e.PhMax + .2 ? T("A la tierra le sobra ceniza: échale compost.", "The soil has too much ash: add compost.")
            : null;
    }

    private void OnGUI()     // siempre en el mismo sitio, un poco debajo de la mira
    {
        if (Event.current.type != EventType.Repaint || _a == null || !Comun.EnPantalla.Si) return;
        float k = Screen.height / 1080f;
        if (_barras)
        {
            Pintar(k);
            return;
        }
        if (_e1 == null)
        {
            _e1 = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            _e2 = new GUIStyle(_e1) { fontStyle = FontStyle.Normal };
        }
        _e1.fontSize = Mathf.RoundToInt(22 * k);
        _e2.fontSize = Mathf.RoundToInt(17 * k);
        float w = Mathf.Max(360f, Mathf.Max(_b.Length, _c?.Length ?? 0) * 8.6f + 30) * k, x = (Screen.width - w) / 2f, y = Screen.height * .62f, h = (62 + (_c != null ? 26 : 0)) * k;
        Caja(new Rect(x, y, w, h), new Color(0, 0, 0, .60f));
        Sombra(new Rect(x, y + 3 * k, w, 30 * k), _a, _e1, _color);
        float z = y + 33 * k;
        if (_c != null)
        {
            Sombra(new Rect(x, z, w, 24 * k), _c, _e2, Ambar);
            z += 25 * k;
        }
        Sombra(new Rect(x, z, w, 26 * k), _b, _e2, Color.white);
        if (_van > .35f)
        {
            var r = new Rect(Screen.width / 2f - 80 * k, y + h + 4 * k, 160 * k, 5 * k);
            Caja(r, new Color(0, 0, 0, .6f));
            r.width *= Mathf.Clamp01(_van / Huerto.Sostener);
            Caja(r, new Color(1f, .45f, .3f));
        }
    }

    private static void Caja(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private static void Sombra(Rect r, string s, GUIStyle e, Color c)
    {
        GUI.color = new Color(0, 0, 0, .8f);
        GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), s, e);
        GUI.color = c;
        GUI.Label(r, s, e);
        GUI.color = Color.white;
    }
}
