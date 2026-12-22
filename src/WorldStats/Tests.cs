// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// SOLO PARA PRUEBAS (-p:Prueba=si): un segundo jugador simulado que contesta con los datos propios pasados por el paquete real.
#if PRUEBA
using System;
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
    private static bool _pareja;
    private static Mundo _copia;

    private static UdpPacket Abrir(byte[] d)
    {
        var q = new UdpPacket(d);
        q.ReadUShort();
        if (q.ReadByte() == 0)
            q.ReadUInt();
        q.ReadInt();
        return q;
    }

    internal static bool Paquete(Packets.EventPacket e)
    {
        var d = e.Packet.DuplicateData();
        var q = Abrir(d);
        q.ReadByte();
        byte t = q.ReadByte();
        if (t == 1)
        {
            if (_pareja)
                Red.ProbarPedido();
            return true;
        }
        RLog.Msg($"[E] sale tipo {t}, {d.Length} bytes");
        if (t == 2 && _pareja)
        {
            ulong id = q.ReadULong();
            var j = Datos.Jugadores.First(x => x.Yo);
            var o = new Jugador { Id = 777, Vida = 61, VidaMax = j.VidaMax, Fuerza = 12, Comidas = 1234, Fabricados = j.Fabricados, FavoritaVeces = j.FavoritaVeces, Favorita = j.Favorita, Energia = 80, Comida = 35, Agua = 22, Descanso = 64, SubeFuerza = 7, Armadura = 4, Lugar = 3, Frio = true, Enfermo = true };
            var p = new UdpPacket(new byte[64]);
            Red.Escribir(p, o);
            p.Ptr = 0;
            Red.ProbarJugador(p);
        }
        if (t == 3)
        {
            _copia ??= new Mundo();
            Red.Leer(q, _copia);
            var m = Datos.M;
            RLog.Msg($"[E] mundo ida y vuelta igual: {m.Arboles == _copia.Arboles
            && m.UltimaVezHoras == _copia.UltimaVezHoras
            && m.Enojo == _copia.Enojo
            && m.Confianza == _copia.Confianza
            && m.Muertes.SequenceEqual(_copia.Muertes)} ({_copia.Muertes.Count} tipos)");
        }
        if (t == 4)
        {
            var o = new Mundo();
            Red.LeerVivos(q, o);
            var m = Datos.M;
            RLog.Msg($"[E] vivos ida y vuelta igual: {m.Vivos.SequenceEqual(o.Vivos)
            && m.Sitios.SequenceEqual(o.Sitios)
            && m.EnAldeas == o.EnAldeas
            && o.Vivos.Count > 0}");
        }
        return true;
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
                case "pareja":
                    _pareja = true;
                    if (Datos.Jugadores.All(x => x.Id != 777))
                        Datos.Jugadores.Add(new Jugador { Id = 777, Nombre = "Fantasma", Cuerpo = LocalPlayer.Transform });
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
