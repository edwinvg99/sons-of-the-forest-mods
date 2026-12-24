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

    // ¿la barra queda por encima de la cabeza? Se mide en pantalla, cuadro a cuadro, por tipo de enemigo
    private static readonly Dictionary<string, string> _peor = new();
    private static float _vig;
    private static readonly Dictionary<string, float[]> _med = new();
    private static readonly Dictionary<int, Transform[]> _hue = new();

    internal static void Medir(VailActor a, float altura, float barraY, Camera cam, float dist)
    {
        if (_vig <= 0f)
            return;
        if (Time.time > _vig)
        {
            _vig = 0f;
            foreach (var kv in _med)
            {
                var v = kv.Value;
                RLog.Msg($"[Barras] mide {kv.Key}: {v[0]:F0} cuadros, tapa {v[1] * 100f / v[0]:F0} %, peor {v[2]:F0} px dentro del cuerpo, altura barra {v[3]:F2}-{v[4]:F2}, cuerpo real {v[5]:F2}-{v[6]:F2}, dist {v[7]:F0} {(_peor.TryGetValue(kv.Key, out var pp) ? pp : "")}");
            }
            return;
        }
        if (!_hue.TryGetValue(a.GetInstanceID(), out var h))
        {
            var l = new List<Transform>();
            foreach (var r in a.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var b = r.bones;
                for (int i = 0; i < b.Length; i++)
                    if (b[i] != null
                    && !l.Contains(b[i])
                    && (a.TypeId is VailActorTypeId.BossMutant or VailActorTypeId.Legsy or VailActorTypeId.Holey
                    || !System.Text.RegularExpressions.Regex.IsMatch(b[i].name.ToLower(), "finger|hand|arm|elbow|wrist|foot|leg|knee|toe|ball")))
                        l.Add(b[i]);
            }
            _hue[a.GetInstanceID()] = h = l.ToArray();
        }
        if (h.Length == 0)
            return;
        float top = float.MinValue, arr = float.MinValue;
        string alto = "";
        foreach (var t in h)
        {
            if (t == null)
                continue;
            var p = t.position;
            if (p.y > top)
                alto = t.name;
            top = Mathf.Max(top, p.y);
            var q = cam.WorldToScreenPoint(p + Vector3.up * 0.12f);
            if (q.z > 0f)
                arr = Mathf.Max(arr, q.y);
        }
        string k = a.TypeId.ToString();
        if (!_med.TryGetValue(k, out var m))
            _med[k] = m = new[] { 0f, 0f, 0f, 99f, -99f, 99f, -99f, 0f };
        float real = top - a.transform.position.y;
        m[0]++;
        if (barraY < arr)
        {
            m[1]++;
            if (arr - barraY > m[2])
                _peor[k] = alto;
            m[2] = Mathf.Max(m[2], arr - barraY);
        }
        m[3] = Mathf.Min(m[3], altura);
        m[4] = Mathf.Max(m[4], altura);
        m[5] = Mathf.Min(m[5], real);
        m[6] = Mathf.Max(m[6], real);
        m[7] = dist;
    }

    private static double _hs, _hm;
    private static int _hn, _hc;

    internal static void Hueso(double ms)
    {
        _hs += ms;
        _hn++;
        if (ms > _hm)
            _hm = ms;
        if (ms > 0.2)
            _hc++;
    }

    private static void Paso2(EventoVida red)
    {
        float ya = Time.time;
        if (LocalPlayer.IsInWorld && LocalPlayer.Vitals != null)
            LocalPlayer.Vitals.SetHealth(100f);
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
            case "huesos":
                foreach (var a in act.Take(8))
                {
                    var nb = new Dictionary<string, float>();
                    foreach (var r in a.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        var b = r.bones;
                        for (int i = 0; i < b.Length; i++)
                            if (b[i] != null)
                                nb[b[i].name] = b[i].position.y - a.transform.position.y;
                    }
                    RLog.Msg($"[Barras] huesos {a.TypeId} {nb.Count}: CAB {string.Join(" ", nb.Where(x => x.Key.ToLower().Contains("head") || x.Key.ToLower().Contains("neck")).Select(x => x.Key + "=" + x.Value.ToString("F2")))} | ALTOS {string.Join(" ", nb.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key + "=" + x.Value.ToString("F2")))}");
                }
                break;
            case "hueso":
                RLog.Msg($"[Barras] mide huesos: {_hn} veces, media {_hs / Math.Max(1, _hn) * 1000:F1} us, peor {_hm:F2} ms, mas de 0.2 ms {_hc} veces");
                _hs = _hm = 0;
                _hn = _hc = 0;
                break;
            case "tipos": RLog.Msg("[Barras] tipos " + string.Join(" ", Enum.GetNames<VailActorTypeId>())); break;
            case "vigila":
                _vig = ya + N(c[1]);
                _med.Clear();
                _peor.Clear();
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
