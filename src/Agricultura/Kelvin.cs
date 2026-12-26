// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Kelvin en el huerto. Su cuaderno trae una frase más: «cuidar el huerto», qué parte, y si es una vez o hasta nueva orden.
// La orden viaja por el mismo mensaje del juego que las demás, así que un invitado también puede darla. Kelvin lo mueve el anfitrión con el punto de trabajo que el juego usa para despejar matas.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RedLoader;
using Sons.Gameplay;
using Sons.Items.Core;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Agricultura;

internal static class Kelvin
{
    /// <summary>Números que el cuaderno del juego no usa: la acción, los dos menús que siguen, y desde cuál es nuestra una orden de «quedarse».</summary>
    private const int Accion = 40, MenuQue = 100, MenuCuanto = 101, Nuestra = 200;
    private const Robby.OrderType Lleva = Robby.OrderType.StayHere;
    private const float Cerca = 60f, Aguante = 25f;
    private static bool _parche, _roto;
    private static Robby _r;
    private static float _proxBusca, _prox;
    private static Faena _f;
    private static Parcela _p;
    private static bool _hecha, _ocioso;
    private static float _desde;
    private static GameObject _marca;
    private static string _porCargar;
    private static float _cargarEn;
    internal static bool Trabaja => _f != null;
    // El juego pone una «Y» entre las dos últimas columnas: «cuida el huerto, riega Y descansa».
    private static string[] Partes =>
        new[] { T("HAZ DE TODO", "DO IT ALL"), T("RIEGA", "WATER"), T("QUITA PLAGAS", "CLEAR PESTS"), T("COSECHA", "HARVEST"), T("SIEMBRA", "PLANT") };

    internal static void Registrar()
    {
        if (_parche) return;
        _parche = true;
        try
        {
            var h = new HarmonyLib.Harmony("agricultura.kelvin");
            void P(string m, string antes, string despues = null) => h.Patch(AccessTools.Method(typeof(Robby), m), antes == null ? null : new HarmonyMethod(typeof(Kelvin), antes), despues == null ? null : new HarmonyMethod(typeof(Kelvin), despues));
            P(nameof(Robby.BuildTactipadUI), null, nameof(AlArmarCuaderno));
            P(nameof(Robby.LocalPlayerGiveOrdersFromTactipad), nameof(AlEntregar));
            P(nameof(Robby.OnGiveOrderServer), nameof(AlRecibir), nameof(AlRecibida));
            P("Sons_Ai_Vail_IRobbyCallbacks_OnBushCleared", nameof(AlTrabajar));
        }
        catch (Exception ex) { RLog.Error("[Agro] kelvin: " + ex); }
    }

    private static void Error(string donde, Exception ex)
    {
        if (_roto)
            return;
        _roto = true;
        RLog.Error($"[Agro] kelvin, {donde}: {ex}");
    }

    // ---------- el cuaderno ----------
    /// <summary>La parcela más cercana, si hay huerto por aquí.</summary>
    private static Parcela Cercana(Vector3 c)
    {
        Parcela r = null;
        float mejor = Cerca * Cerca;
        foreach (var p in Huerto.M.Parcelas)
        {
            if (p.Tipo != Clase.Bancal || MathF.Abs(p.Y - c.y) > 12f)
                continue;
            float x = p.X - c.x, z = p.Z - c.z, d = x * x + z * z;
            if (d < mejor)
            {
                mejor = d;
                r = p;
            }
        }
        return r;
    }

    public static void AlArmarCuaderno(Robby __instance)
    {
        try
        {
            if (!Huerto.Activo || !Config.Kelvin.Value || Cercana(LocalPlayer.Transform.position) == null)
                return;
            var c = __instance._tactiPad;
            if (c == null)
                return;
            c.AddMenuItem(0, Accion, T("CUIDA EL HUERTO", "TEND THE GARDEN"), MenuQue);
            var q = Partes;
            for (int i = 0; i < q.Length; i++)
                c.AddMenuItem(MenuQue, i, q[i], MenuCuanto);
            c.AddMenuItem(MenuCuanto, 0, T("DESCANSA", "REST"), -1);
            c.AddMenuItem(MenuCuanto, 1, T("SIGUE PENDIENTE", "KEEP AT IT"), -1);
        }
        catch (Exception ex) { Error("cuaderno", ex); }
    }

    public static bool AlEntregar(Robby __instance)
    {
        try
        {
            var c = __instance._tactiPad;
            if (c == null || c.GetSelection(0) != Accion)
                return true;
            int que = Math.Clamp(c.GetSelection(MenuQue), 0, Faena.Tareas - 1), cuanto = c.GetSelection(MenuCuanto) == 1 ? 1 : 0;
            if (Red.SoyInvitado)
                __instance.ClientSendOrders(Lleva, Nuestra + que, cuanto);
            else
                __instance.ServerGiveOrders(Lleva, Nuestra + que, cuanto, LocalPlayer.Transform);
            return false;
        }
        catch (Exception ex)
        {
            Error("entregar", ex);
            return true;
        }
    }

    /// <summary>Le llega una orden a Kelvin, de quien sea. Si es nuestra, para el juego será «seguir» a una marca invisible en el huerto: así deja lo que estaba haciendo como siempre.</summary>
    public static void AlRecibir(Robby __instance, ref Robby.OrderType orderType, ref int subOrderType, ref int subOrderType2, ref Transform fromPlayer, ref bool __state)
    {
        __state = false;
        try
        {
            if (orderType != Lleva || subOrderType < Nuestra)
            {
                Soltar();
                return;
            }
            int que = subOrderType - Nuestra;
            bool siempre = subOrderType2 == 1;
            orderType = Robby.OrderType.Follow;
            subOrderType = subOrderType2 = 0;     // si algo falla, que al menos siga a quien le habló
            if (Huerto.Anf == null || que >= Faena.Tareas || fromPlayer == null)
            {
                Soltar();
                return;
            }
            var p = Cercana(fromPlayer.position);
            if (p == null)
            {
                Soltar();
                return;
            }
            Empezar(__instance, new Faena(Huerto.M, (Tarea)que, siempre, p.X, p.Y, p.Z, new System.Random()));
            Marca(new Vector3(p.X, p.Y, p.Z));
            fromPlayer = _marca.transform;
            __state = true;
        }
        catch (Exception ex) { Error("orden", ex); }
    }

    public static void AlRecibida(bool __state)
    {
        if (__state) _prox = Time.time + 1f;
    }

    // ---------- trabajar ----------
    private static void Marca(Vector3 p)
    {
        if (_marca == null)
        {
            _marca = new GameObject("Agro_Kelvin");
        }
        _marca.transform.position = p;
    }

    private static void Empezar(Robby r, Faena f)
    {
        Soltar();
        _r = r;
        _f = f;
        _ocioso = true;
        _dicho = Falta.Nada;
        _miran = 0;
        _proxAtiende = Time.time + 4f;
        f.Cambio = p =>
        {
            Huerto.Anf?.Cambio(p);
            Huerto.Repintar(p);
        };
        f.AlSuelo = Suelo;
        var rio = new Dictionary<long, bool>();
        f.Rio = p =>
        {
            long k = ((long)MathF.Floor(p.X / 8f) << 32) ^ (uint)(int)MathF.Floor(p.Z / 8f);
            if (!rio.TryGetValue(k, out bool b))
                rio[k] = b = Huerto.AguaDulce(new Vector3(p.X, p.Y, p.Z), 16f);
            return b;
        };
    }

    /// <summary>Con los mods apagados deja de trabajar, sin olvidar el encargo.</summary>
    internal static void Pausa() => Punto(false);

    private static void Soltar()
    {
        if (_f == null) return;
        _f = null;
        _p = null;
        Punto(false);
    }

    internal static void Olvidar()
    {
        _f = null;
        _p = null;
        _r = null;
        _porCargar = null;
        _cargarEn = 0;
    }

    private static void Punto(bool b)
    {
        try
        {
            var s = _r != null ? _r._clearStimuliInstance : null;
            if (s != null)
                s.enabled = b;
        }
        catch { }
    }

    /// <summary>Se llama cuatro veces por segundo; sin encargo no hace nada.</summary>
    internal static void Paso(float t)
    {
        if (Huerto.Anf == null)
            return;
        try
        {
            if (_porCargar != null)
                Retomar(t);
            if (_f != null && Time.time >= _prox)
                Seguir();
        }
        catch (Exception ex)
        {
            Error("paso", ex);
            Soltar();
        }
    }

    private static void Seguir()
    {
        float t = Time.time;
        _prox = t + .25f;
        if (_r == null)
        {
            Soltar();
            return;
        }
        if (!_r.IsAlive())
        {
            Soltar();
            return;
        }
        if (_r._waitingForOrders || _r._interactingPlayer != null || _r._injuredState != Robby.InjuredState.None)
        {
            _desde = t;
            _prox = t + .5f;
            return;
        }     // le están hablando, o está herido
        double h = Huerto.Hora();
        var c = Huerto.Tiempo();
        var k = _r.transform.position;
        if (Atiende(t, k))
        {
            _desde = t;
            return;
        }
        if (_p != null)
        {
            if (Huerto.M.PorNum(_p.Num) != _p || !_hecha && _f.Necesita(_p, h, c) == null)
            {
                _p = null;
            }     // la quitaron, o alguien se adelantó
            else if (t - _desde > Aguante)
            {
                if (!_hecha) _f.Saltar(_p, h);
                _p = null;
            }
            else if (_hecha && t - _desde > 4f)
                _p = null;
            else
            {
                if (!_hecha)
                    Empujar(t, k);
                else
                    Control(false);
                return;
            }
        }
        _p = _f.Siguiente(k.x, k.z, h, c);
        if (_p != null)
        {
            _hecha = false;
            _desde = _avanzo = t;
            _falta = float.MaxValue;
            _ocioso = false;
            var a = new Vector3(_p.X, _p.Y, _p.Z);
            a.y = Huerto.Piso(a, a.y);
            Marca(a);
            var s = _r._clearStimuliInstance;
            s.enabled = false;
            s.transform.position = a;
            s.SetPosition(a);
            Control(false);
            s.enabled = true;
            return;
        }
        if (_f.Siempre)
        {
            if (!_ocioso)
            {
                _ocioso = true;
                Punto(false);
            }
            Falto(_f);
            Control(true);
            _prox = t + 3f;
            return;
        }     // nada por ahora: espera ahí mismo
        var f = _f;
        var quien = _r;
        Soltar();
        Resumen(f);
        var j = Quien();
        if (j != null)
            quien.ServerGiveOrders(Robby.OrderType.TakeBreak, 0, 0, j);
    }

    /// <summary>A veces está distraído (vio una fogata nueva, estaba descansando): si no se acerca en unos segundos, se le corta lo que hace y vuelve a mirar qué hay.</summary>
    private static void Empujar(float t, Vector3 k)
    {
        Control(false);
        float x = k.x - _p.X, z = k.z - _p.Z, d = MathF.Sqrt(x * x + z * z);
        if (d < _falta - .3f)
        {
            _falta = d;
            _avanzo = t;
        }
        if (d < 2.2f || t - _avanzo < 3.5f)
            return;
        _avanzo = t;
        _falta = float.MaxValue;
        _r._actor.InterruptCurrentAction(Sons.Ai.Vail.InterruptReason.Priority);
    }

    private static float _avanzo, _falta;

    /// <summary>Si alguien se le para enfrente y lo mira, se detiene unos segundos para que le puedan hablar. Después sigue, y no vuelve a parar enseguida.</summary>
    private static bool Atiende(float t, Vector3 k)
    {
        if (t < _proxAtiende)
            return false;
        bool mira = false;
        var l = PlayerTracker.Instance?.AllPlayerEntities;
        if (l != null)
            foreach (var e in l)
                if (e != null && e.isAttached && Encara(e.transform, k))
                {
                    mira = true;
                    break;
                }
        if (!mira && LocalPlayer.Transform != null)
            mira = Encara(LocalPlayer.Transform, k);
        if (!mira)
        {
            if (_miran > 0 && t - _miran > .4f)
            {
                _p = null;
                _proxAtiende = t + 2f;
            }
            _miran = 0;
            return false;
        }
        if (_miran == 0)
        {
            _miran = t;
            return false;
        }
        if (t - _miran < .4f)
            return false;
        if (t - _miran > 7f)
        {
            _miran = 0;
            _p = null;
            _proxAtiende = t + 15f;
            return false;
        }
        if (_r._followTransform != _marca.transform || _r._currentOrderOverride != _r._followPlayerOverride)
        {
            Punto(false);
            Marca(k);
            Control(true);
            _r._actor.InterruptCurrentAction(Sons.Ai.Vail.InterruptReason.Priority);
        }
        return true;
    }

    private static bool Encara(Transform j, Vector3 k)
    {
        var d = k - j.position;
        if (MathF.Abs(d.y) > 2.5f)
            return false;
        d.y = 0;
        float m = d.magnitude;
        if (m > 3.2f || m < .1f)
            return false;
        var v = j.forward;
        v.y = 0;
        return Vector3.Angle(v, d) < 14f;
    }

    private static float _miran, _proxAtiende;

    /// <summary>De quién se deja llevar Kelvin: del punto de trabajo, o de la marca mientras espera.</summary>
    private static void Control(bool espera)
    {
        var o = espera ? _r._followPlayerOverride : _r._orderData._clearAreaOrders[0]._controllerOverride;
        if (espera && _r._followTransform != _marca.transform)
            _r._followTransform = _marca.transform;
        if (_r._currentOrderOverride != o)
            _r.SetControllerOverride(o);
    }

    private static Transform Quien()
    {
        Transform r = null;
        float mejor = float.MaxValue;
        var k = _r.transform.position;
        var l = PlayerTracker.Instance?.AllPlayerEntities;
        if (l != null)
            foreach (var e in l)
            {
                if (e == null || !e.isAttached)
                    continue;
                float d = (e.transform.position - k).sqrMagnitude;
                if (d < mejor)
                {
                    mejor = d;
                    r = e.transform;
                }
            }
        return r ?? LocalPlayer.Transform;
    }

    /// <summary>El juego avisa que Kelvin ya arrancó la mata: dos veces, a mitad del movimiento y al final.</summary>
    public static bool AlTrabajar(Robby __instance)
    {
        if (_f == null) return true;
        try
        {
            if (_p == null)
                return false;
            if (_hecha)
            {
                _p = null;
                _prox = 0;
                return false;
            }
            _hecha = true;
            _desde = Time.time;
            var p = _p;
            byte cu = p.Cultivo;
            var q = _f.Hacer(p, Huerto.Hora(), Huerto.Tiempo());
            if (q is { } hizo)
            {
                Mostrar(hizo, p);
                Huerto.Anf?.Contar((byte)hizo, p.Num);
            }
        }
        catch (Exception ex)
        {
            Error("trabajo", ex);
            Soltar();
        }
        return false;
    }

    /// <summary>Lo cosechado sin silo queda al lado de la parcela, para recogerlo.</summary>
    private static void Suelo(Parcela p, byte cultivo, int n)
    {
        var d = ItemDatabaseManager.ItemById(Objetos.DeCultivo(cultivo));
        if (d == null)
            return;
        var k = _r != null ? _r.transform.position : new Vector3(p.X, p.Y, p.Z);
        var nada = new Il2CppSystem.Nullable<Vector3>();
        for (int i = 0; i < n; i++)
            try
            {
                float a = i * 2.4f, l = .25f + .09f * i;
                TheForest.Items.Utils.ItemUtils.SpawnItemPickup(d, k + new Vector3(Mathf.Cos(a) * l, .6f + .05f * i, Mathf.Sin(a) * l), Quaternion.Euler(0, a * 57f, 0), Vector3.zero, false, true, false, false, null, null, 1, nada, nada, true, false);
            }
            catch (Exception ex)
            {
                Error("soltar", ex);
            }
    }

    // ---------- lo que se ve y se dice ----------
    private static void Mostrar(Que q, Parcela p)
    {
        if (p == null)
            return;
        var a = new Vector3(p.X, p.Y + .2f, p.Z);
        var y = LocalPlayer.Transform;
        if (y == null || (y.position - a).sqrMagnitude > 45f * 45f)
            return;
        if (q == Que.Regar)
            Lluvia.Echar(new Vector3(p.X, p.Y, p.Z));
        else
            Huerto.Sonar(q == Que.Sembrar
            ? "event:/SotF Events/player sounds/Inv/Pickups/pickup_BlueberrySeed"
            : Huerto.Hojas, a);
    }

    /// <summary>En «sigue pendiente» avisa una sola vez lo que le hace falta, y vuelve a avisar si se arregló y volvió a faltar.</summary>
    private static void Falto(Faena f)
    {
        var x = f.Falta & (f.Que == Tarea.Sembrar
            ? Falta.Agua | Falta.Silo | Falta.Semillas | Falta.Epoca
            : Falta.Agua | Falta.Silo);
        var nuevo = x & ~_dicho;
        _dicho = x;
        if (nuevo == 0)
            return;
        var d = new byte[] { 0, 0, 0, 0, (byte)nuevo, (byte)f.Que };
        Decir(d);
        Huerto.Anf?.Contar(255, 0, d);
    }

    private static Falta _dicho;

    private static void Resumen(Faena f)
    {
        byte B(int n) => (byte)Math.Min(255, n);
        var d = new[] { B(f.Regadas), B(f.Cuidadas), B(f.Frutos), B(f.Sembradas), (byte)f.Falta, (byte)f.Que };
        Decir(d);
        Huerto.Anf?.Contar(255, 0, d);
    }

    /// <summary>Le llega a un invitado lo que hizo Kelvin.</summary>
    internal static void Contado(byte que, Parcela p, byte[] d)
    {
        try
        {
            if (que == 255)
            {
                if (d.Length >= 6)
                    Decir(d);
            }
            else
                Mostrar((Que)que, p);
        }
        catch (Exception ex)
        {
            Error("contado", ex);
        }
    }

    private static void Decir(byte[] d)
    {
        var l = new List<string>();
        void N(int n, string es, string en)
        {
            if (n > 0)
                l.Add(T(es, en));
        }
        N(d[0], $"regó {d[0]}", $"watered {d[0]}");
        N(d[1], $"cuidó {d[1]}", $"tended {d[1]}");
        N(d[2], $"cosechó {d[2]} frutos", $"harvested {d[2]} crops");
        N(d[3], $"sembró {d[3]}", $"planted {d[3]}");
        var f = (Falta)d[4];
        string s = l.Count > 0 ? T("Kelvin terminó: ", "Kelvin is done: ") + string.Join(", ", l) + "." : "", m = "";
        if ((f & Falta.Agua) != 0)
            m = T("No tiene agua: hace falta un bidón o depósito con agua a menos de 16 m.", "There is no water: he needs a barrel or tank with water within 16 m.");
        else if ((f & Falta.Silo) != 0)
            m = T("Lo demás no cabe: hace falta un silo a menos de 16 m.", "No room for the rest: he needs a silo within 16 m.");
        else if ((f & Falta.Semillas) != 0)
            m = T("Para sembrar necesita semillas en un armario a menos de 16 m.", "To plant he needs seeds in a seed cabinet within 16 m.");
        else if ((f & Falta.Epoca) != 0)
            m = T("Las semillas del armario no se dan en esta época.", "The seeds in the cabinet don't grow this season.");
        else if ((f & Falta.Camino) != 0)
            m = T("No pudo llegar a una parcela.", "He couldn't reach a plot.");
        if (s == "" && m == "")
            s = T("Kelvin: el huerto está al día.", "Kelvin: the garden is all set.");
        else if (s == "")
            s = "Kelvin: " + char.ToLowerInvariant(m[0]) + m.Substring(1);
        else if (m != ""
        && !((f & (Falta.Semillas | Falta.Epoca)) != 0
        && (Tarea)d[5] == Tarea.Todo
        && (f & (Falta.Agua | Falta.Silo)) == 0))
            s += " " + m;
        Huerto.Avisar(s, 7f);
    }

    internal static class Lluvia
    {
        private static Transform _g;
        private static Vector3 _donde;
        private static float _empezo = -1;

        internal static void Echar(Vector3 p)
        {
            Fin();
            _donde = p + Vector3.up * .1f;
            _empezo = Time.time;
            _g = Dibujo.Gotas().transform;
            _g.position = _donde + Vector3.up;
            Huerto.Sonar("event:/SotF Events/player sounds/EatDrink/Water Container/waterContainer_FillingUp", p);
        }

        private static void Fin()
        {
            if (_g != null)
                UnityEngine.Object.Destroy(_g.gameObject);
            _g = null;
            _empezo = -1;
        }

        internal static void Paso()
        {
            if (_empezo < 0)
                return;
            float s = Time.time - _empezo;
            if (s > 1.6f || _g == null)
            {
                Fin();
                return;
            }
            float c = Mathf.Repeat(s / .28f, 1f);
            _g.SetPositionAndRotation(_donde + Vector3.up * (1.02f - c * .28f), Quaternion.Euler(0, Mathf.Floor(s / .28f) * 73f, 0));
        }
    }

    // ---------- guardado: si estaba trabajando, al volver a entrar sigue ----------
    internal static string ParaGuardar() =>
        _f?.Guardar() ?? _porCargar;
    internal static void Recibir(string s) =>
    _porCargar = string.IsNullOrEmpty(s) ? null : s;

    private static void Retomar(float t)
    {
        if (_f != null)
        {
            _porCargar = null;
            return;
        }
        if (_cargarEn == 0)
        {
            _cargarEn = t + 8f;
            return;
        }
        if (t < _cargarEn || t < _proxBusca)
            return;
        _proxBusca = t + 5f;
        if (t > _cargarEn + 60f)
        {
            _porCargar = null;
            return;
        }
        var r = UnityEngine.Object.FindObjectOfType<Robby>();
        if (r == null || r._actor == null)
            return;
        var f = Faena.Leer(Huerto.M, _porCargar, new System.Random());
        _porCargar = null;
        if (f == null)
            return;
        Marca(new Vector3(f.X, f.Y, f.Z));
        r.ServerGiveOrders(Lleva, Nuestra + (int)f.Que, f.Siempre ? 1 : 0, _marca.transform);
    }
#if PRUEBA
    internal static string Estado() =>
        $"atiende {_miran > 0} " + (_f == null
        ? $"sin encargo; por cargar {_porCargar ?? "nada"}"
        : $"{_f.Que} siempre {_f.Siempre}; van riego {_f.Regadas} cuidado {_f.Cuidadas} frutos {_f.Frutos} (suelo {_f.Sueltos}) siembra {_f.Sembradas}; falta {_f.Falta}; parcela {(_p == null ? "ninguna" : _p.Num + " " + _f.Necesita(_p, Huerto.Hora(), Huerto.Tiempo()))} hecha {_hecha} ocioso {_ocioso}");
#endif
}
