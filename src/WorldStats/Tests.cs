// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// SOLO PARA PRUEBAS (-p:Prueba=si): un segundo jugador simulado que contesta con los datos propios pasados por el paquete real.
#if PRUEBA
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using RedLoader;
using SonsSdk.Networking;
using TheForest.Utils;
using UdpKit;
using UnityEngine;
namespace WorldStats;

internal static class Prueba
{
    private static string Dir =>
        Path.Combine(Application.dataPath, "..", "UserData");
    private static string Orden =>
    Path.Combine(Dir, "Estadisticas_Orden.txt");
    internal static List<(uint con, byte[] datos)> Captura;
    internal static bool SoyInvitado;
    internal static readonly Dictionary<uint, ulong> Conexiones = new();

    private static UdpPacket Abrir(byte[] d)
    {
        var q = new UdpPacket((Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)d);
        q.ReadUShort();
        if (q.ReadByte() == 0)
            q.ReadUInt();
        q.ReadInt();
        return q;
    }

    private static Jugador Fingido(ulong id, ushort vida) =>
        new() { Id = id, Vida = vida, VidaMax = 140, Fuerza = 12, Comidas = 1234, Fabricados = 77, FavoritaVeces = 9, Favorita = 453, Energia = 80, Comida = 35, Agua = 22, Descanso = 64, SubeFuerza = 7, Armadura = 4, Lugar = 3, Frio = true, Enfermo = true };

    private static void Contar(string que)
    {
        foreach (var c in Captura)
        {
            var q = Abrir(c.datos);
            q.ReadByte();
            byte t = q.ReadByte();
            string x = "";
            if (t == 2) x = $" de {q.ReadULong()} vida {q.ReadUShort()}";
            if (t == 3)
            {
                var o = new Mundo();
                Red.Leer(q, o);
                var m = Datos.M;
                x = $" mundo igual {m.Arboles == o.Arboles
                && m.UltimaVezHoras == o.UltimaVezHoras
                && m.Enojo == o.Enojo
                && m.Confianza == o.Confianza
                && m.Muertes.SequenceEqual(o.Muertes)} ({o.Muertes.Count} tipos)";
            }
            if (t == 4)
            {
                var o = new Mundo();
                Red.LeerVivos(q, o);
                var m = Datos.M;
                x = $" vivos igual {m.Vivos.SequenceEqual(o.Vivos) && m.Sitios.SequenceEqual(o.Sitios) && m.EnAldeas == o.EnAldeas} ({o.Vivos.Count})";
            }
            RLog.Msg($"[E]    sale a {(c.con == 0 ? "anfitrión" : c.con.ToString())}: tipo {t}{x}, {c.datos.Length} bytes");
        }
        RLog.Msg($"[E] {que}: {Captura.Count} paquetes | {Red.Resumen}");
        Captura.Clear();
    }

    internal static void Paso()
    {
        if (!File.Exists(Orden))
            return;
        string l;
        try
        {
            l = File.ReadAllText(Orden).Trim();
            File.Delete(Orden);
        }
        catch
        {
            return;
        }
        var a = l.Split(' ');
        try
        {
            switch (a[0])
            {
                case "abrir":
                    Panel.Abrir();
                    break;
                case "cerrar":
                    Panel.Cerrar();
                    break;
                case "foto":
                    ScreenCapture.CaptureScreenshot(Path.Combine(Dir, a[1] + ".png"));
                    break;
                case "red":
                    Captura = a[1] == "1" ? new() : null;
                    if (a[1] == "0")
                    {
                        SoyInvitado = false;
                        Conexiones.Clear();
                    }
                    Red.Olvidar();
                    break;      // red 1: no sale nada de verdad, se anota
                case "con":
                    Conexiones[uint.Parse(a[1])] = ulong.Parse(a[2]);
                    if (Datos.Jugadores.All(x => x.Id != ulong.Parse(a[2])))
                        Datos.Jugadores.Add(new Jugador { Id = ulong.Parse(a[2]), Nombre = "Fantasma " + a[2], Cuerpo = LocalPlayer.Transform });
                    break;
                case "llega":
                    {
                        var d = Red.Bytes(byte.Parse(a[2]), a.Length > 3 ? Fingido(ulong.Parse(a[3]), ushort.Parse(a[4])) : null);
                        Red.Leer(Abrir(d), a[1] == "0" ? null : uint.Parse(a[1]));
                        Contar(l);
                        break;
                    }      // llega conexión tipo [id vida]
                case "invitado":
                    SoyInvitado = a[1] == "1";
                    Red.Olvidar();
                    break;
                case "saluda":
                    Red.Repetir();
                    Red.Saludar();
                    Contar(l);
                    break;
                case "pide":
                    Red.Pedir();
                    Contar(l);
                    break;
                case "repite": Red.Repetir(); break;
                case "tengo":
                    RLog.Msg("[E] tengo " + string.Join(", ", Datos.Jugadores.Select(x => $"{x.Id}: datos {x.ConDatos} vida {x.Vida}")));
                    break;
                case "ver":
                    {
                        Datos.Refrescar();
                        var m = Datos.M;
                        var j = Datos.Jugadores[0];
                        RLog.Msg($"[E] {Datos.Dia} {Datos.Hora} {Datos.Estacion} {Datos.Clima} {Datos.Temperatura} {Datos.Modo} | {string.Join(", ", Datos.Ajustes)}");
                        RLog.Msg("[E] estacion: " + Datos.CuentaEstacion + " faltan " + Datos.FaltaEstacion);
                        RLog.Msg($"[E] vivos {string.Join(" ", m.Vivos.Select(x => Datos.Nombre(x.Tipo) + " " + x.Total))} | sitios {string.Join(", ", m.Sitios.Select(x => Datos.Sitio(x.Tipo) + " " + x.Total))} | aldeas {m.AldeasVivas}/{m.AldeasTotal} con {m.EnAldeas}");
                        RLog.Msg("[E] zonas: " + string.Join(", ", Sons.Ai.Vail.VailWorldSimulation._instance._vailZoneBases.ToArray().Select(z => z.DisplayName() + "=" + z.GetPopulation())));
                        RLog.Msg($"[E] arboles {m.Arboles} aldeas {m.Aldeas} visto {m.UltimaVezHoras} h enojo {m.Enojo} ({m.PorDias}+{m.PorMuertes}+{m.PorArboles}+{m.PorAldeas}) armadura {m.Armadura} kelvin {m.Kelvin} virginia {m.Virginia} {m.Confianza} mejor {m.MejorDia}:{m.MejorDiaMuertes}");
                        RLog.Msg($"[E] {j.Nombre} vida {j.Vida}/{j.VidaMax} e {j.Energia} c {j.Comida} a {j.Agua} d {j.Descanso} fuerza {j.Fuerza}+{j.SubeFuerza} arm {j.Armadura} lugar {j.Lugar} comidas {j.Comidas} fav {j.Favorita} {Datos.Objeto(j.Favorita)} x{j.FavoritaVeces} fab {j.Fabricados}");
                        RLog.Msg("[E] " + string.Join(", ", m.Muertes.Select(x => $"{Datos.Nombre(x.Tipo)}[{Datos.Clase(x.Tipo)}] {x.Total}/{x.Hoy}")));
                        break;
                    }
                case "teclas":
                    foreach (var x in Resources.FindObjectsOfTypeAll<UnityEngine.InputSystem.InputActionAsset>())
                        for (int i = 0; i < x.m_ActionMaps.Length; i++)
                            foreach (var b in x.m_ActionMaps[i].m_Bindings)
                                if (b.path != null && b.path.Contains("/f", StringComparison.OrdinalIgnoreCase) && b.path.Length < 16)
                                    RLog.Msg($"[E] {b.action} {b.path}");
                    break;
                case "escala":
                    Panel.Escala = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case "ver3": Panel.Pestana(int.Parse(a[1])); break;
                case "f8": TheForest.DebugConsole.Instance.ToggleVailStats(); break;
                case "soltar": Sons.Atmosphere.SeasonsManager.Instance._seasonIsLocked = false; break;
                case "virginia":
                    {
                        var w = Sons.Ai.Vail.VailWorldSimulation._instance;
                        var v = w.FindVirginiaActor();
                        RLog.Msg($"[E] factor {w.GetVirginiaSentimentFactor(Il2CppInterop.Runtime.Il2CppType.Of<Sons.Ai.Vail.StimuliTypes.PlayerStimuli>())} actor {v?.GetSentimentFactor(Il2CppInterop.Runtime.Il2CppType.Of<Sons.Ai.Vail.StimuliTypes.PlayerStimuli>())} nivel {v?.GetPlayerSentimentLevel()}");
                        break;
                    }
                case "lista":
                    {
                        var t = PlayerTracker.Instance;
                        RLog.Msg($"[E] AllPlayers {t?.AllPlayers?.Count} entidades {t?.AllPlayerEntities?.Count} remotos {UnityEngine.Object.FindObjectsOfType<Sons.Multiplayer.Client.CoopPlayerRemoteSetup>().Length}");
                        break;
                    }
                case "costo":
                    {
                        var w = System.Diagnostics.Stopwatch.StartNew();
                        for (int i = 0; i < 20; i++)
                            Datos.Refrescar();
                        RLog.Msg($"[E] refrescar: {w.Elapsed.TotalMilliseconds / 20:F2} ms");
                        break;
                    }
            }
        }
        catch (Exception ex) { RLog.Error("[E] " + ex); }
        RLog.Msg($"[E] '{l}' hecho, abierto {Panel.Abierto}");
    }
}
#endif
