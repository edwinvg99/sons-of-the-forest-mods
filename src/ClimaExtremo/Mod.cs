// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Tormentas, huracanes, inundaciones, sequías, ventiscas, niebla y vendavales que cambian la isla de verdad, iguales para todos los jugadores.
using System;
using Comun;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using Sons.Gameplay.TreeCutting;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
namespace ClimaExtremo;

public class ClimaExtremoMod : SonsMod
{
    public ClimaExtremoMod()
    {
#if PRUEBA
        OnUpdateCallback = () =>
        {
            Ordenes.Paso("ClimaExtremo", a => Oye(a) || Prueba.Orden(a) || Ensayo.Orden(a));
            Reloj.Mide("paso", Clima.Paso);
        };
        OnGUICallback = Medir.Cuadro;
#else
        OnUpdateCallback = Clima.Paso;
#endif
        OnFixedUpdateCallback = Efectos.Fisico;
    }
#if PRUEBA
    private static bool Oye(string[] a)
    {
        if (a[0] != "oye") return false;
        Ordenes.Dice(Musica.Estado());
        return true;
    }
#endif
    protected override void OnSdkInitialized()
    {
        ClassInjector.RegisterTypeInIl2Cpp<Pantalla>();
        ClassInjector.RegisterTypeInIl2Cpp<Puesta>();
        Config.Init();
        AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Comun.Interruptor.Crear("ClimaExtremo", () =>
        {
            Vista.Olvidar();
            Efectos.Olvidar();
            Rayos.Olvidar();
            Tension.Olvidar();
        });
        Clima.Red.Registrar();
        Musica.Inicia("ClimaExtremo");
        SdkEvents.OnWorldExited.Subscribe(Clima.Olvidar);
        RLog.Msg("[Clima] listo");
    }

    protected override void OnSonsSceneInitialized(ESonsScene s)
    {
        if (s == ESonsScene.Game)
        {
            if (Mundo.Vale("ClimaExtremo"))
            {
                Obra.Entrar();
                Clima.Entrar();
            }
            else
                Planos.Fuera();
        }
        else
        {
            Clima.Olvidar();
            Mundo.Otra();
        }
    }

    protected override void OnGameStart()
    {
        Clima.Empezar();
        if (Clima.Activo)
            try
            {
                Efectos.Anotar();
            }
            catch (Exception ex)
            {
                RLog.Warning("[Clima] fogatas: " + ex.Message);
            }
    }
}
#if PRUEBA
internal static class Prueba
{
    private static TreeSwapper _arb;

    internal static bool Orden(string[] a)
    {
        if (Medir.Orden(a)) return true;
        var y = LocalPlayer.Transform;
        switch (a[0])
        {
            // lanza Tipo fuerza [cuánto ha pasado 0..1] [horas]
            case "lanza":
                {
                    float d = a.Length > 4 ? Ordenes.F(a[4]) : 6, q = a.Length > 3 ? Ordenes.F(a[3]) : 0;
                    var e = Clima.M.Lanzar(Enum.Parse<Fenomeno>(a[1]), int.Parse(a[2]), Clima.Hora(), d);
                    e.Inicio -= d * q;
                    return true;
                }
            case "ramas":
                Rayos.Quiebres = int.Parse(a[1]);
                Rayos.Rama = Ordenes.F(a[2]);
                Rayos.Caos = Ordenes.F(a[3]);
                Rayos.Halo = Ordenes.F(a[4]);
                return true;
            case "corta": Ordenes.Dice($"cortado {Clima.M.Cortar(Clima.Hora())}"); return true;
            case "aire":
                {
                    var x = Efectos.A;
                    var w = TheForest.World.WeatherSystem.Instance;
                    Ordenes.Dice(FormattableString.Invariant($"{Clima.Ahora?.Tipo} viento {x.Viento:F2} nube {x.Nube:F2} lluvia {x.Lluvia} nieve {x.Nieve:F2} mar {x.Mar:F2} ve {x.Ver:F0} calor {x.Calor:F2} frío {x.Frio:F2} | juego: viento {w._windIntensity:F2} llueve {w.IsRaining} {w.CurrentRainType} nieva {w.IsSnowing} temp {Sons.Atmosphere.TemperatureManager.Instance._currentAmbientTemperature:F1} nivel {Efectos.NivelDelMar:F1} techo {Efectos.Techo} | rayos {Rayos.Cayeron} árboles {Rayos.Tumbados} quemados {Rayos.Quemados} fogatas {Efectos.Apagadas}"));
                    return true;
                }
            case "plan":
                foreach (var e in Clima.M.Plan)
                    Ordenes.Dice($"{e.Num} {e.Tipo} {e.Fuerza} en {e.Inicio - Clima.Hora():F1} h dura {e.Dura:F1}");
                Ordenes.Dice($"estaciones {Clima.Estaciones.L.Count} pararrayos {Clima.Pararrayos.L.Count} sirenas {Clima.Sirenas.L.Count} pausa {Clima.M.Pausa} vividos {string.Join(" ", Clima.M.Vividos)}");
                return true;
            case "obra":
                {
                    int id = a[1] switch { "estacion" => Obra.Estacion, "pararrayos" => Obra.Rayos, _ => Obra.Alarma };
                    Ordenes.Dice(Ponedor.Poner(id, y.position + y.forward * Ordenes.F(a[2]) + y.right * Ordenes.F(a[3]), y.eulerAngles.y + 180));
                    return true;
                }
            case "bolt2":
                {
                    var p = y.position + y.forward * Ordenes.F(a[1]) + y.right * Ordenes.F(a[2]);
                    p.y = Rayos.Suelo(p.x, p.z);
                    Rayos.Cae(p, 0);
                    return true;
                }
            case "trueno":
                {
                    var p = y.position + y.forward * Ordenes.F(a[1]) + y.right * (a.Length > 2 ? Ordenes.F(a[2]) : 0);
                    p.y = Rayos.Suelo(p.x, p.z);
                    Rayos.Mandar(p);
                    return true;
                }
            case "arbol3":
                Ordenes.Dice($"tumbar {Rayos.Tumbar()}");
                return true;
            case "prende":
                Rayos.Prende(y.position + y.forward * Ordenes.F(a[1]), Ordenes.F(a[2]));
                return true;
            case "tinte":
                Efectos.Prueba_ = new Color(Ordenes.F(a[1]), Ordenes.F(a[2]), Ordenes.F(a[3]), 1);
                return true;
            case "ventana":
                Vista.Abrir(int.Parse(a[1]));
                return true;
            case "cerrar":
                Vista.Cerrar();
                return true;
            case "sirena":
                Rayos.Sirena();
                return true;
            case "fuerza":
                Efectos.Fuerza = Ordenes.F(a[1]);
                return true;
            case "arrastre":
                Efectos.Arrastre = Ordenes.F(a[1]);
                return true;
            case "cerca":
                {
                    TreeSwapper m = null;
                    float d = 1e9f;
                    foreach (var t in UnityEngine.Object.FindObjectsOfType<TreeSwapper>())
                    {
                        float x = (t.transform.position - y.position).magnitude;
                        if (x > Ordenes.F(a[1]) && x < d)
                        {
                            d = x;
                            m = t;
                        }
                    }
                    _arb = m;
                    Rayos.Ultimo = m.transform.position;
                    Rayos.Cae(m, Vector3.Cross(m.transform.position - y.position, Vector3.up));
                    Ordenes.Dice($"{m.name} a {d:F0} m");
                    return true;
                }
            case "quearbol":
                {
                    Ordenes.Dice($"{(_arb == null
                    ? "ya no está"
                    : _arb.name + " cambiado " + _arb._isSwapped + " activo " + _arb.gameObject.activeInHierarchy)}");
                    foreach (var c in Physics.OverlapSphere(Rayos.Ultimo + Vector3.up * 2, 5f))
                    {
                        var t = c.transform;
                        string n = c.name;
                        while (t.parent != null)
                        {
                            t = t.parent;
                            n = t.name + "/" + n;
                        }
                        Ordenes.Dice(n + " " + (c.attachedRigidbody != null) + " " + c.transform.up);
                    }
                    return true;
                }
            case "permite":
                Config.Provocar.Value = a[1] == "si";
                return true;
            case "libre":
                Ordenes.Dice($"techo {Efectos.BajoTecho(y.position)} construido {Rayos.Construido(y.position, Ordenes.F(a[1]))}");
                return true;
            case "alarbol":
                {
                    var d = Rayos.Ultimo - y.position;
                    Ordenes.Dice($"árbol a {d.magnitude:F0} m");
                    LocalPlayer.SetLookRotation(Quaternion.Euler(-8, Quaternion.LookRotation(new Vector3(d.x, 0, d.z)).eulerAngles.y, 0));
                    return true;
                }
            case "contra":
                LocalPlayer.SetLookRotation(Quaternion.Euler(0, Quaternion.LookRotation(Efectos.Sopla).eulerAngles.y + Ordenes.F(a[1]), 0));
                return true;
            case "carga":
                {
                    var d = Clima.ParaGuardar();
                    Clima.Olvidar();
                    Clima.Entrar();
                    Clima.Recibir(d);
                    Clima.Empezar();
                    Ordenes.Dice($"guardado {d.Estado.Length} letras; igual al cargar {d.Estado == Clima.ParaGuardar().Estado}");
                    return true;
                }
            case "sim":
                {
                    var az = new System.Random(5);
                    double t = 0;
                    int van = 0, caen = 0, mayor = 0, oyen = 0;
                    var ecos = new System.Collections.Generic.Dictionary<uint, Eco>();
                    var ms = new System.Collections.Generic.Dictionary<uint, Motor>();
                    var cola = new System.Collections.Generic.Queue<(bool Sube, uint C, byte[] B)>();
                    bool Cae()
                    {
                        van++;
                        bool x = az.NextDouble() < .15;
                        if (x)
                            caen++;
                        return x;
                    }
                    var ma = new Mando(Clima.Protocolo, (c, b) =>
                    {
                        mayor = Math.Max(mayor, b.Length);
                        if (!Cae())
                            cola.Enqueue((false, c, b));
                    });
                    byte[] ult = null;
                    for (uint i = 1; i <= 3; i++)
                    {
                        uint c = i;
                        ms[c] = new Motor(new System.Random());
                        ecos[c] = new Eco(Clima.Protocolo, b =>
                        {
                            if (!Cae())
                                cola.Enqueue((true, c, b));
                        })
                        {
                            AlCambiar = b =>
                            {
                                ms[c].Leer(b);
                            },
                            AlSuceder = b => oyen++
                        };
                    }
                    var real = new Motor(new System.Random(9));
                    double h = 100;
                    for (int k = 0; k < 2400; k++)
                    {
                        t += .1;
                        h += .05;
                        if (k % 5 == 0)
                            real.Paso(h, k / 600);
                        var y2 = real.Bytes();
                        if (ult == null || !System.Linq.Enumerable.SequenceEqual(ult, y2))
                        {
                            ult = y2;
                            ma.Publicar(y2);
                        }
                        if (k % 100 == 50)
                            ma.Contar(new byte[] { 1, 1, 1, 1 });
                        ma.Paso(t);
                        foreach (var e in ecos.Values)
                            e.Paso(t);
                        while (cola.Count > 0)
                        {
                            var (s2, c, b) = cola.Dequeue();
                            if (s2)
                                ma.Llego(c, b, t);
                            else
                                ecos[c].Llego(b);
                        }
                    }
                    int ig = 0;
                    foreach (var m in ms.Values)
                        if (System.Linq.Enumerable.SequenceEqual(m.Bytes(), real.Bytes()))
                            ig++;
                    Ordenes.Dice($"3 invitados: {ig} iguales; {van} paquetes, {caen} perdidos, el mayor {mayor} B, sucesos {oyen} de {24 * 3}; ahora {real.Actual(h)?.Tipo} vividos {string.Join(" ", real.Vividos)}");
                    return true;
                }
            case "playa":
                {
                    float mejor = 1e9f;
                    Vector3 q = default;
                    float an = 0;
                    float subo = a.Length > 1 ? Ordenes.F(a[1]) : 2;
                    for (float x = -1900; x < 1900; x += 25)
                        for (float z = -1900; z < 1900; z += 25)
                        {
                            float h0 = Rayos.Suelo(x, z);
                            if (h0 < 14 + subo || h0 > 15 + subo)
                                continue;
                            float d = (new Vector2(x, z) - new Vector2(y.position.x, y.position.z)).sqrMagnitude;
                            if (d >= mejor)
                                continue;
                            for (int k = 0; k < 8; k++)
                            {
                                var v = Quaternion.Euler(0, k * 45, 0) * Vector3.forward;
                                bool mar = true;
                                foreach (var r in new[] { 40f, 80f, 140f, 220f })
                                    if (Rayos.Suelo(x + v.x * r, z + v.z * r) > 13f)
                                        mar = false;
                                if (!mar)
                                    continue;
                                mejor = d;
                                q = new Vector3(x, h0 + 1.3f, z);
                                an = k * 45;
                                break;
                            }
                        }
                    if (mejor < 1e9f)
                    {
                        y.position = q;
                        LocalPlayer.SetLookRotation(Quaternion.Euler(0, an, 0));
                    }
                    Ordenes.Dice($"playa {q} hacia {an}");
                    return true;
                }
            case "danos":
                Ordenes.Dice($"golpes {Danos.Golpes} torcidas {Danos.Torcidas} caídas {Danos.Caidas} muebles {Danos.Muebles} | bichos {Danos.Llevados} sueltos {Danos.Sueltos} | lagos {Lagos.Vivos}/{Lagos.Cuantos} {Lagos.Dicho} sube {Efectos.A.Lago:F2} peor {Lagos.Peor:F1} ms | en agua {LocalPlayer.WaterLevelSensor.InWater} hondo {LocalPlayer.WaterLevelSensor._cachedWaterDepth:F2}");
                Lagos.Peor = 0;
                return true;
            case "cuales":
                foreach (var x in Lagos.Lista(y.position, int.Parse(a[1]))) Ordenes.Dice(x);
                return true;
            case "corre": Clima.Corre = Ordenes.F(a[1]); return true;
            case "tumbados": Ordenes.Dice($"árboles {Rayos.Tumbados} faltan {Clima.Corre:F1}"); return true;
            case "pega":
                {
                    int n = 0;
                    for (int i = 0; i < int.Parse(a[1]); i++)
                        if (Danos.Golpear())
                            n++;
                    Ordenes.Dice($"pegó {n}");
                    return true;
                }
            case "tono":
                Lagos.Tono = new Color(Ordenes.F(a[1]), Ordenes.F(a[2]), Ordenes.F(a[3]), Ordenes.F(a[4]));
                Lagos.Turno(0);
                return true;
            case "pos":
                Ordenes.Dice($"{y.position} rb {LocalPlayer.Rigidbody.velocity} suelo {LocalPlayer.FpCharacter.Grounded}");
                return true;
            case "mira":
                LocalPlayer.SetLookRotation(Quaternion.Euler(a.Length > 2 ? Ordenes.F(a[2]) : 0, Ordenes.F(a[1]), 0));
                return true;
        }
        return false;
    }
}
#endif
