// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// SOLO PARA PRUEBAS (se compila con -p:Prueba=si; la versión normal no lo lleva).
// Este PC hace de anfitrión y de invitado a la vez: los paquetes se escriben y se leen de verdad, con retraso y pérdidas.
#if PRUEBA
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Il2CppInterop.Runtime.Attributes;
using RedLoader;
using Sons.Ai.Vail;
using SonsSdk.Networking;
using TheForest.Utils;
using UdpKit;
using UnityEngine;
namespace EnemyHealthBars;

internal static class Prueba
{
    private static readonly List<(float t, UdpPacket p, bool alInvitado)> _cola = new();
    private static readonly Dictionary<ulong, float> _mal = new();
    private static string _orden =>
    Path.Combine(Application.dataPath, "..", "UserData", "Barras_Orden.txt");
    internal static int Paquetes, Bytes, Perdidos, Comparados;
    internal static float PeorEspera;
    private static float _desde, _prox;
    internal static bool SinRed;
    private static float N(string x) => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture);
    internal static double Ms;
    internal static int Vueltas;

    private static UdpPacket Abrir(byte[] d)
    {
        var q = new UdpPacket(d);
        q.ReadUShort();
        if (q.ReadByte() == 0)
            q.ReadUInt();
        q.ReadInt();
        return q;
    }      // igual que HandlePacket del SDK

    internal static void Paquete(Packets.EventPacket ep)
    {
        var d = ep.Packet.DuplicateData();
        Paquetes++;
        Bytes += d.Length;
        if (SinRed || UnityEngine.Random.value < 0.12f)
        {
            Perdidos++;
            return;
        }
        var q = Abrir(d);
        q.ReadByte();
        byte tipo = q.ReadByte();
        q = Abrir(d);
        _cola.Add((Time.time + UnityEngine.Random.Range(0.04f, 0.15f), q, tipo == 1));
    }

    internal static void Paso(EventoVida red)
    {
        try
        {
            Paso2(red);
        }
        catch (Exception ex)
        {
            RLog.Error("[Barras] " + ex);
        }
    }

    private static void Paso2(EventoVida red)
    {
        float ya = Time.time;
        for (int i = 0; i < _cola.Count; i++)
            if (ya >= _cola[i].t)
            {
                var (t, p, inv) = _cola[i];
                _cola.RemoveAt(i--);
                red.Leer(p, 7u, inv);
            }
        if (ya >= _prox && VailActorManager._instance != null && LocalPlayer.IsInWorld)
        {
            _prox = ya + 0.1f;
            var la = VailActorManager._instance._activeActors;
            for (int k = 0; k < la.Count; k++)      // ¿cuánto tarda lo del invitado en ser igual a lo real?
            {
                var a = la[k];
                if (a == null
                || a._isDead
                || !DibujanteBarras.VidaDeAqui(a, out _, out _)
                || !DibujanteBarras.EsObjetivo(a, Config.MostrarAnimales.Value)
                || Vector3.Distance(a.transform.position, LocalPlayer.Transform.position) > Config.DistanciaMaxima.Value)
                    continue;
                ulong id = DibujanteBarras.IdRed(a);
                if (id == 0)
                    continue;
                Comparados++;
                bool hay = red.Vida(id, out float v, out _);
                if (hay && Mathf.Abs(v - a.GetHealth()) < 1f)
                {
                    if (_mal.Remove(id, out float d))
                        PeorEspera = Mathf.Max(PeorEspera, ya - d);
                }
                else if (!_mal.ContainsKey(id))
                    _mal[id] = ya;
            }
        }
        if (!File.Exists(_orden))
            return;
        string l;
        try
        {
            l = File.ReadAllText(_orden).Trim();
            File.Delete(_orden);
        }
        catch
        {
            return;
        }
        var c = l.Split(' ');
        var todos = new List<VailActor>();
        {
            var la = VailActorManager._instance._activeActors;
            for (int k = 0; k < la.Count; k++)
                todos.Add(la[k]);
        }
        var act = todos.Where(a => a != null && DibujanteBarras.EsObjetivo(a, false)).OrderBy(a => Vector3.Distance(a.transform.position, LocalPlayer.Transform.position)).ToList();
        switch (c[0])
        {
            case "cfg":
                if (c[1] == "numero")
                    Config.MostrarNumero.Value = c[2] == "1";
                else if (c[1] == "tam")
                    Config.Tamano.Value = N(c[2]);
                else if (c[1] == "animales")
                    Config.MostrarAnimales.Value = c[2] == "1";
                else if (c[1] == "siempre")
                    Config.SiempreVisible.Value = c[2] == "1";
                break;
            case "tiempo": Time.timeScale = N(c[1]); break;
            case "pega":
                {
                    int q = 0;
                    foreach (var a in act)
                        if (a.TypeId.ToString() == c[1] && !a._isDead && q++ == 0)
                            a.DamageActor(N(c[2]), false);
                    break;
                }
            case "borra":
                foreach (var a in act.Take(40))
                    if (Vector3.Distance(a.transform.position, LocalPlayer.Transform.position) < 60f)
                        UnityEngine.Object.Destroy(a.gameObject);
                break;
            case "danar":
                foreach (var a in act.Take(int.Parse(c[2])))
                    a.DamageActor(float.Parse(c[1]), c.Length > 3);
                break;
            case "red": SinRed = c[1] == "0"; break;
            case "mirar":
                if (act.Count > 0)
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(act[0].transform.position + Vector3.up * 1.4f - LocalPlayer.MainCamTr.position));
                break;
            case "foto":
                ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "..", "UserData", c[1] + ".png"));
                break;
            case "poner":
                VailWorldSimulation.InstantSpawnActor(Enum.Parse<VailActorTypeId>(c[1]), LocalPlayer.Transform.position + LocalPlayer.Transform.forward * N(c[2]) + LocalPlayer.Transform.right * (c.Length > 3 ? N(c[3]) : 0f) + Vector3.up, Quaternion.LookRotation(-LocalPlayer.Transform.forward), State.World, Sons.Areas.AreaMask.None, -1);
                break;
            case "cero":
                Paquetes = Bytes = Perdidos = Comparados = 0;
                PeorEspera = 0f;
                Ms = 0;
                Vueltas = 0;
                _desde = ya;
                break;
        }
        RLog.Msg($"[Barras] '{l}' isRunning {BoltNetwork.isRunning} solo {(BoltNetwork.isRunning ? BoltNetwork.IsSinglePlayer : true)} | paquetes {Paquetes} ({Bytes} B en {ya - _desde:F0} s) perdidos {Perdidos} | comparados {Comparados} peor espera {PeorEspera:F2} s pendientes {_mal.Count} | {(Vueltas > 0 ? Ms / Vueltas : 0):F3} ms por revisión");
        if (c[0] is "ver" or "cero")
            foreach (var a in act.Take(12))
            {
                ulong id = DibujanteBarras.IdRed(a);
                bool hay = red.Vida(id, out float v, out float m);
                RLog.Msg($"[Barras]   {a.TypeId} a {Vector3.Distance(a.transform.position, LocalPlayer.Transform.position):F0} m id {id:x} muerto {a._isDead} real {a.GetHealth():F1}/{a.GetMaxHealth():F0} invitado {(hay ? $"{v:F1}/{m:F0}" : "-")}");
            }
    }
}
#endif
