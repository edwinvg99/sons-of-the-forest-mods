// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Un tablero de encargos para la base: misiones por toda la isla, rangos, tienda, talentos y una historia, compartido entre los jugadores.
using System;
using Comun;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Expediciones;

public class ExpedicionesMod : SonsMod
{
    public ExpedicionesMod()
    {
#if PRUEBA
        OnUpdateCallback = () =>
        {
            Ordenes.Paso("Expediciones", a => Oye(a) || Prueba.Orden(a));
            Reloj.Mide("paso", Expe.Paso);
            Prueba.Auto();
            Prueba.Cuevas();
            Simula.Paso();
        };
#else
        OnUpdateCallback = Expe.Paso;
#endif
    }
#if PRUEBA
    private static bool Oye(string[] a)
    {
        if (a[0] == "oye")
        {
            Ordenes.Dice(Musica.Estado());
            return true;
        }
        if (a[0] == "suena")
        {
            Ecos.Suceso_((Suceso)int.Parse(a[1]));
            return true;
        }
        return false;
    }
#endif
    protected override void OnSdkInitialized()
    {
        ClassInjector.RegisterTypeInIl2Cpp<Pantalla>();
        ClassInjector.RegisterTypeInIl2Cpp<Tablero>();
        Config.Init();
        AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Comun.Interruptor.Crear("Expediciones", () =>
        {
            Ventana.Cerrar();
            Vista.Olvidar();
            Talentos.Olvidar();
            Ecos.Olvidar();
        });
        Expe.Red.Registrar();
        Musica.Inicia("Expediciones");
        SdkEvents.OnWorldExited.Subscribe(Expe.Olvidar);
        RLog.Msg("[Expe] listo");
    }

    protected override void OnSonsSceneInitialized(ESonsScene s)
    {
        if (s == ESonsScene.Game)
        {
            if (Mundo.Vale("Expediciones"))
            {
                Obra.Entrar();
                Expe.Entrar();
            }
            else
                Planos.Fuera();
        }
        else
        {
            Expe.Olvidar();
            Mundo.Otra();
        }
    }

    protected override void OnGameStart() => Expe.Empezar();
}
#if PRUEBA
internal static class Prueba
{
    private static bool _auto;
    private static float _sig, _ini, _desde;
    private static ushort _num;
    private static int _et = -1, _enCv = -1;
    private static readonly System.Collections.Generic.List<string> _cola = new();

    /// <summary>Juega solo un encargo entero: va a cada punto, sostiene la tecla, tumba enemigos y vuelve.</summary>
    internal static void Auto()
    {
        if (!Expe.Activo || Time.unscaledTime < _sig)
            return;
        var M = Expe.M;
        float t = Time.unscaledTime;
        _sig = t + .5f;
        if (!_auto)
        {
            if (_cola.Count == 0)
                return;
            var a = _cola[0].Split(' ');
            _cola.RemoveAt(0);
            M.Activas.Clear();
            var o0 = a[0] == "Historia"
            ? M.Historia(int.Parse(a[1]))
            : M.Hacer(Enum.Parse<Tipo>(a[0]), int.Parse(a[1]), a.Length > 2 ? (Extra)int.Parse(a[2]) : 0);
            if (o0 == null)
            {
                Ordenes.Dice($"{a[0]}: no salió");
                return;
            }
            M.Ofertas.Add(o0);
            M.Hacer(Pide.Aceptar, o0.Num, 0, 0);
            _num = o0.Num;
            _auto = true;
            _et = -1;
            _ini = t;
            Ordenes.Dice($"--- {Textos.Titulo(o0)} {o0.Estrellas}* [{Textos.Extras(o0.Extras)}]");
            return;
        }
        var o = M.Activas.Find(x => x.Num == _num);
        if (o == null)
        {
            Ordenes.Dice($"terminado en {t - _ini:F0} s: cumplidos {M.Completas} perdidos {M.Fallidas} fama {M.Fama} fichas {M.Fichas}");
            _auto = false;
            Vista.Forzar = false;
            return;
        }
        var e = o.Ahora;
        if (e == null)
            return;
        if (o.Etapa != _et)
        {
            _et = o.Etapa;
            _desde = t;
            Ordenes.Dice($"  {o.Etapa} {e.Que} {e.Cosa}: {Textos.Paso(o, e)}");
        }
        if (t - _desde > 150f)
        {
            Ordenes.Dice("  ATASCADO " + Tropas.Estado());
            _auto = false;
            _cola.Clear();
            Vista.Forzar = false;
            return;
        }
        int i = 0;
        if (e.Que is Que.Usar or Que.Juntar)
            while (i < e.Puntos.Count - 1 && (e.Hechos >> i & 1) != 0)
                i++;
        if (e.Que == Que.Buscar && e.Pista > 0)
            i = 1;
        if (e.Que == Que.Entregar)
        {
            M.Hacer(Pide.Entregar, o.Num, o.Etapa, e.Meta - e.Lleva);
            return;
        }
        var p = e.Que == Que.Volver ? Expe.Tableros[0] + Vector3.right : Expe.Donde(e.Puntos[i]);
        var y = LocalPlayer.Transform.position;
        float lejos = e.Que is Que.Matar or Que.Defender ? 9f : 1.1f;
        if (e.Cosa == Cosa.Radio && e.Puntos[0].Fijo)
        {
            if (_enCv != o.Num)
            {
                _enCv = o.Num;
                var g = Expe.M.Lugares[o.Lugar];
                Entrar_(new Vector3(g.Ex, g.Ey, g.Ez));
                _cvT = t;
            }
            if (t - _cvT < 4f)
            {
                _sig = 0;
                LocalPlayer.SetPosition(p + new Vector3(.8f, 1.1f, 0));
                LocalPlayer.Rigidbody.velocity = Vector3.zero;
                return;
            }
        }
        else if (LocalPlayer.IsInCaves)
        {
            foreach (var x in Cueva(LocalPlayer.Transform.position)._entrances)
                if (x != null)
                {
                    x.OnCaveExit(LocalPlayer.GameObject);
                    break;
                }
        }
        if (Vector3.Distance(y, p) > lejos + 2.5f)
        {
            LocalPlayer.SetPosition(p + new Vector3(lejos, 1.3f, 0));
            LocalPlayer.Rigidbody.velocity = Vector3.zero;
        }
        LocalPlayer.SetLookRotation(Quaternion.LookRotation(p + Vector3.up * .4f - LocalPlayer.MainCamTr.position));
        Vista.Forzar = e.Que is Que.Usar or Que.Juntar;
        if (e.Que is Que.Matar or Que.Defender && t - _desde > 5f)
            Tropas.Tumbar();
    }

    // recorre las cuevas entrando como un jugador: carga cada una, suelta al jugador en el sitio y mira si queda parado
    private static int _cv = -1, _cvPaso;
    private static float _cvT;
    private static bool _cvFoto;
    private static Vector3 _cvP;
    private static string _cvN;

    private static Sons.Areas.CaveSystem Cueva(Vector3 e)
    {
        Sons.Areas.CaveSystem m = null;
        float d = 1e9f;
        var l = Sons.Areas.CaveEntranceManager._caveSystems;
        for (int i = 0; i < l.Count; i++)
        {
            var c = l[i];
            if (c == null || c._entrances == null)
                continue;
            foreach (var x in c._entrances)
            {
                if (x == null)
                    continue;
                float q = (x.transform.position - e).sqrMagnitude;
                if (q < d)
                {
                    d = q;
                    m = c;
                }
            }
        }
        _cvN = $"{m?.name} a {Mathf.Sqrt(d):F0} m";
        return m;
    }

    private static bool Entrar_(Vector3 e)
    {
        var c = Cueva(e);
        if (c == null)
            return false;
        foreach (var x in c._entrances)
            if (x != null)
            {
                x.OnCaveEnter(LocalPlayer.GameObject);
                return true;
            }
        return false;
    }

    internal static void Cuevas()
    {
        if (_cv < 0)
            return;
        float t = Time.unscaledTime;
        var L = Expe.M.Lugares;
        if (_cv >= L.Count)
        {
            Ordenes.Dice("cuevas: fin");
            _cv = -1;
            return;
        }
        var l = L[_cv];
        if (l.Clase != 1)
        {
            _cv++;
            return;
        }
        if (_cvPaso == 0)
        {
            _cvP = new Vector3(l.X, l.Y + 1.1f, l.Z);
            Entrar_(new Vector3(l.Ex, l.Ey, l.Ez));
            _cvPaso = 1;
            _cvT = t;
        }
        if (_cvPaso == 1)
        {
            LocalPlayer.SetPosition(_cvP);
            LocalPlayer.Rigidbody.velocity = Vector3.zero;
            if (t - _cvT > 3f)
            {
                _cvPaso = 2;
                _cvT = t;
            }
            return;
        }
        if (t - _cvT > 1.2f && !_cvFoto)
        {
            _cvFoto = true;
            var y = LocalPlayer.Transform.position;
            bool h = Physics.Raycast(_cvP, Vector3.down, out var s, 6f, ~LayerMask.GetMask("Player", "LocalPlayer", "Ignore Raycast", "Water"), QueryTriggerInteraction.Ignore);
            int al = 0;
            for (int i = 0; i < 8; i++)
            {
                float g = i * Mathf.PI / 4;
                if (!Physics.Raycast(y + Vector3.up * .5f, new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)), 2.5f, ~LayerMask.GetMask("Player", "LocalPlayer", "Ignore Raycast", "Water"), QueryTriggerInteraction.Ignore))
                    al++;
            }
            Ordenes.Dice($"{_cv + 1} {_cvN}: en cueva {LocalPlayer.IsInCaves} sitio {l.Y:F1} piso {(h ? s.point.y.ToString("F1") + " " + s.collider.name : "NADA")} jugador {y.y:F1} se movió {Vector2.Distance(new(y.x, y.z), new(l.X, l.Z)):F1} lados libres {al} agua {Physics.Raycast(y + Vector3.up * 30f, Vector3.down, 30f, LocalPlayer.WaterLevelSensor._waterLayerMask.value, QueryTriggerInteraction.Collide)}");
            ScreenCapture.CaptureScreenshot($"UserData/cv{_cv + 1}.png");
        }
        if (t - _cvT > 1.7f)
        {
            _cvFoto = false;
            _cvPaso = 0;
            _cv++;
        }
    }

    internal static bool Orden(string[] a)
    {
        var M = Expe.M;
        switch (a[0])
        {
            case "estado":
                Ordenes.Dice($"activo {Expe.Activo} mando {Expe.Mando} rango {M.Rango} fama {M.Fama} fichas {M.Fichas} capítulo {M.Capitulo} tableros {Expe.Tableros.Count}; hora {Expe.Hora():F1}");
                foreach (var o in M.Activas)
                    Ordenes.Dice($"ACTIVA {o.Num} {Textos.Titulo(o)} {o.Estrellas}* etapa {o.Etapa}/{o.Etapas.Count} {o.Ahora?.Que} {o.Ahora?.Lleva}/{o.Ahora?.Meta}: {Textos.Paso(o, o.Ahora)} en {(o.Ahora?.Puntos.Count > 0 ? $"{o.Ahora.Puntos[^1].X:F0} {o.Ahora.Puntos[^1].Z:F0}" : "-")} [{Textos.Extras(o.Extras)}]");
                foreach (var o in M.Ofertas)
                    Ordenes.Dice($"oferta {o.Num} {Textos.Titulo(o)} {o.Estrellas}* {Expe.Nombre(o.Lugar)} etapas {o.Etapas.Count} [{Textos.Extras(o.Extras)}]");
                Ordenes.Dice("tropas " + Tropas.Estado());
                return true;
            case "tablero":
                {
                    var p = LocalPlayer.Transform.position + LocalPlayer.Transform.forward * 3f;
                    p.y = Expe.Alto(p.x, p.z);
                    var g = Ponedor.Poner(Obra.Id, p, LocalPlayer.Transform.eulerAngles.y + 180f);
                    Ordenes.Dice("tablero " + g);
                    return true;
                }
            case "fama":
                M.Fama = int.Parse(a[1]);
                M.Fichas = int.Parse(a[2]);
                M.Paso(0);
                M.Cambio();
                return true;
            case "nuevo":
                {
                    var o = M.Hacer(Enum.Parse<Tipo>(a[1]), int.Parse(a[2]), a.Length > 3 ? (Extra)int.Parse(a[3]) : 0);
                    if (o == null)
                    {
                        Ordenes.Dice("no salió");
                        return true;
                    }
                    M.Activas.Clear();
                    M.Ofertas.Add(o);
                    M.Hacer(Pide.Aceptar, o.Num, 0, 0);
                    return true;
                }
            case "acepta":
                Ordenes.Dice($"{M.Hacer(Pide.Aceptar, ushort.Parse(a[1]), 0, 0)}");
                return true;
            case "deja":
                M.Hacer(Pide.Dejar, ushort.Parse(a[1]), 0, 0);
                return true;
            case "alpunto":
                {
                    var o = M.Activas[0];
                    var e = o.Ahora;
                    int i = a.Length > 1 ? int.Parse(a[1]) : e.Pista > 0 ? 1 : 0;
                    var p = e.Que is Que.Volver ? Expe.Tableros[0] : Expe.Donde(e.Puntos[i]);
                    float d = a.Length > 2 ? Ordenes.F(a[2]) : 2f;
                    LocalPlayer.SetPosition(p + new Vector3(d, 1.3f, 0));
                    LocalPlayer.Rigidbody.velocity = Vector3.zero;
                    Ordenes.Dice($"en {p}");
                    return true;
                }
            case "mirapunto":
                {
                    var e = M.Activas[0].Ahora;
                    var p = Expe.Donde(e.Puntos[a.Length > 1 ? int.Parse(a[1]) : 0]);
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(p + Vector3.up * .4f - LocalPlayer.MainCamTr.position));
                    return true;
                }
            // caza <tipo> <cuántos> <metros>: una cacería justo delante, para la foto
            case "caza":
                {
                    var y = LocalPlayer.Transform;
                    float d = Ordenes.F(a[3]);
                    var o = new Encargo { Tipo = Tipo.Caceria, Estrellas = 5, Num = (ushort)(700 + Time.frameCount % 200), Vence = 9e9 };
                    var e = new Etapa { Que = Que.Matar, Radio = 60, Texto = 2, Meta = ushort.Parse(a[2]) };
                    var p = y.position + y.forward * d;
                    e.Puntos.Add(new Punto(p.x, p.z));
                    e.Bandos.Add(new Bando(byte.Parse(a[1]), e.Meta, true));
                    o.Etapas.Add(e);
                    M.Activas.Clear();
                    M.Activas.Add(o);
                    M.Cambio();
                    return true;
                }
            case "miracaza": Tropas.Mirar(a.Length > 1 ? Ordenes.F(a[1]) : 0); return true;
            case "robar": Ordenes.Dice("robado: " + Tropas.Robar(int.Parse(a[1]))); return true;
            case "tumbar": Ordenes.Dice($"tumbados {Tropas.Tumbar()}"); return true;
            case "abre":
                Ventana.Cerrar();
                Ventana.Abrir(int.Parse(a[1]));
                return true;
            case "cerrar":
                Ventana.Cerrar();
                return true;
            case "cosa":
                {
                    var y = LocalPlayer.Transform;
                    float x = Ordenes.F(a[2]);
                    var p = y.position + y.forward * 4f + y.right * x;
                    p.y = Expe.Alto(p.x, p.z);
                    Cosas.Hacer(Enum.Parse<Cosa>(a[1]), p, 200);
                    return true;
                }
            case "obj":
                {
                    var y = LocalPlayer.Transform;
                    var g = new GameObject("x");
                    g.transform.position = y.position + y.forward * 3f + y.right * Ordenes.F(a[2]) + Vector3.up;
                    Modelos.DelJuego(g.transform, int.Parse(a[1]), default, Quaternion.identity, 1f);
                    return true;
                }
            case "auto":
                _cola.Clear();
                _auto = false;
                foreach (var x in string.Join(" ", a[1..]).Split(','))
                    _cola.Add(x.Trim());
                return true;
            case "para":
                _cola.Clear();
                _auto = false;
                Vista.Forzar = false;
                return true;
            case "vuelta":
                {
                    var o = M.Activas[0];
                    var q = LocalPlayer.Transform.position;
                    Ordenes.Dice($"radio {o.Ahora.Radio} dist {Vector3.Distance(Expe.Tableros[0], q)} hechos {o.Ahora.Hechos} punto {M.Hacer(Pide.Punto, o.Num, o.Etapa, 0)} quedan {M.Activas.Count}");
                    return true;
                }
            case "cuevas":
                _cv = 0;
                _cvPaso = 0;
                return true;
            case "consola": TheForest.DebugConsole.Instance.SendCommand(string.Join(" ", a[1..])); return true;
            case "pedido":
                {
                    var o = new Encargo { Tipo = Tipo.Encargo, Estrellas = 1, Num = 900, Vence = 9e9 };
                    o.Etapas.Add(new Etapa { Que = Que.Entregar, Item = ushort.Parse(a[1]), Meta = ushort.Parse(a[2]), Radio = 8 });
                    M.Activas.Clear();
                    M.Activas.Add(o);
                    M.Cambio();
                    return true;
                }
            case "tengo":
                Ordenes.Dice($"tengo {LocalPlayer.Inventory.AmountOf(int.Parse(a[1]))} de {a[1]}; fichas {M.Fichas}; activas {M.Activas.Count}; perdidos {M.Fallidas}");
                return true;
            case "reloj": M.Activas[0].Quedan = Ordenes.F(a[1]); return true;
            case "casa":
                LocalPlayer.SetPosition(Expe.Tableros[0] + new Vector3(Ordenes.F(a[1]), 1.2f, Ordenes.F(a[2])));
                LocalPlayer.Rigidbody.velocity = Vector3.zero;
                return true;
            case "gira":
                LocalPlayer.SetLookRotation(Quaternion.Euler(0, Ordenes.F(a[1]), 0));
                Ordenes.Dice($"en {LocalPlayer.Transform.position}");
                return true;
            case "traza": Vista.Traza = 4; return true;
            case "tipos":
                {
                    var sim = Sons.Ai.Vail.VailWorldSimulation.Instance();
                    var si = new System.Text.StringBuilder();
                    var no = new System.Text.StringBuilder();
                    for (int i = 1; i <= 62; i++)
                    {
                        Sons.Ai.Vail.VailActor pf = null;
                        try
                        {
                            pf = sim.GetPrefabForActorType((Sons.Ai.Vail.VailActorTypeId)i);
                        }
                        catch { }
                        (pf == null ? no : si).Append(' ').Append(i).Append(pf == null ? "" : ":" + pf.name);
                    }
                    Ordenes.Dice("hay" + si);
                    Ordenes.Dice("no hay" + no);
                    var l = sim._actors;
                    var m = new System.Collections.Generic.Dictionary<string, int>();
                    for (int i = 0; i < l.Count; i++)
                    {
                        var k = $"{l[i].TypeId} mascara {l[i].NavGraphMask.value} area {l[i].AreaMask}";
                        m.TryGetValue(k, out int c0);
                        m[k] = c0 + 1;
                    }
                    foreach (var k in m)
                        Ordenes.Dice($"{k.Key} x{k.Value}");
                    return true;
                }
            case "sale":
                {
                    var sim = Sons.Ai.Vail.VailWorldSimulation.Instance();
                    var t = (Sons.Ai.Vail.VailActorTypeId)int.Parse(a[1]);
                    var p = LocalPlayer.Transform.position + LocalPlayer.Transform.forward * 8f;
                    p.y = Expe.Alto(p.x, p.z) + .2f;
                    try
                    {
                        var w = sim.SpawnActor(sim.GetPrefabForActorType(t), p, Pathfinding.GraphMask.everything, null, Sons.Ai.Vail.State.World, 0, -1);
                        Ordenes.Dice($"salió {w?.UniqueId} {w?.TypeId} real {w?.IsRealActor}");
                    }
                    catch (Exception ex)
                    {
                        Ordenes.Dice("falló " + ex.Message.Split('\n')[1]);
                    }
                    return true;
                }
            case "enemigos":
                Sons.Gameplay.GameSetup.GameSetupManager.SetSetting(Sons.Gameplay.GameSetup.GameSetupManager.VailEnemySpawnKey, a[1] == "si");
                Sons.Ai.Vail.VailWorldSimulation.Instance()._shouldSpawnEnemies = a[1] == "si";
                Ordenes.Dice($"enemigos {Tropas.SeSuelen()}");
                return true;
            case "sim":
                Simula.Empieza(int.Parse(a[1]), Ordenes.F(a[2]), Ordenes.F(a[3]) / 100, Ordenes.F(a[4]));
                return true;
            case "carga":
                {
                    var d = Expe.ParaGuardar();
                    var y = M.Bytes();
                    Expe.Olvidar();
                    Expe.Entrar();
                    Expe.Recibir(d);
                    Expe.Empezar();
                    Ordenes.Dice($"guardado {d.Estado.Length} letras; igual al cargar {System.Linq.Enumerable.SequenceEqual(y, Expe.M.Bytes())}");
                    return true;
                }
            case "guardar":
                if (!Environment.CommandLine.Contains("999000001") || BoltNetwork.isRunning)
                {
                    Ordenes.Dice("no es el mundo de prueba");
                    return true;
                }
                Sons.Save.SaveGameManager.Save(Sons.Save.SaveGameManager.GetSaveFolderForId(Sons.Save.SaveGameType.SinglePlayer, 999000001), "PRUEBA ALCE", false);
                Ordenes.Dice("guardado");
                return true;
            case "nivel":
                M.Nivel[int.Parse(a[1])] = byte.Parse(a[2]);
                M.Cambio();
                return true;
            case "cuerpo":
                {
                    var f = LocalPlayer.FpCharacter;
                    Ordenes.Dice($"corre {f._runSpeed} camina {f._walkSpeed} cansa {f._runStaminaCostPerSec} vida {LocalPlayer.Vitals.GetHealth():F1} sed {LocalPlayer.Vitals.GetHydration():F1} hambre {LocalPlayer.Vitals.GetFullness():F1}");
                    return true;
                }
            case "hiere": LocalPlayer.Vitals.ApplyDamage(Ordenes.F(a[1])); return true;
            case "sitios":
                {
                    int n = 0, m = 0;
                    var mw = new MundoJuego();
                    foreach (var l in M.Lugares)
                        if (l.Clase == 0)
                        {
                            n++;
                            if (mw.Sirve(l.X, l.Z))
                                m++;
                        }
                    Ordenes.Dice($"{m} de {n} sitios sirven");
                    return true;
                }
        }
        return false;
    }
}
#endif
