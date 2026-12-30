// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Al poner una cinta, una curva, una máquina o un almacén cerca de otra pieza de la línea, el plano se pega solo: queda en fila, a la misma altura y con el giro que toca.
using System;
using System.Collections.Generic;
using Comun;
using HarmonyLib;
using RedLoader;
using TheForest.Player.Actions;
using TheForest.Utils;
using UnityEngine;
namespace Ingenieria;

internal static class Encaje
{
    private const float Alcance = 1.35f;
    private static bool _puesto, _mal, _pegado;
    private static readonly Dictionary<int, Tipo> _cual = new();
    internal static bool Pegado =>
    _pegado;

    internal static void Poner()
    {
        if (_puesto)
            return;
        _puesto = true;
        foreach (Tipo t in Enum.GetValues(typeof(Tipo)))
            if (new Aparato { Tipo = t } is { } x && (x.EsCinta || x.Guarda))
                _cual[Obra.Id(t)] = t;
        var o = AccessTools.GetDeclaredMethods(typeof(PlayerStructurePlaceAction.SinglePlaceOperation)).Find(x => x.Name.EndsWith("IPlaceOperation_Update"));
        if (o == null)
        {
            RLog.Warning("[Inge] encajar: el juego cambió");
            return;
        }
        new HarmonyLib.Harmony("edwingg.ingenieria.encaje").Patch(o, postfix: new HarmonyMethod(typeof(Encaje), nameof(Mueve)));
    }

    private static void Mueve(PlayerStructurePlaceAction.SinglePlaceOperation __instance)
    {
        if (_mal || !Inge.Activo)
            return;
        try
        {
            var o = __instance;
            bool si = false;
            if (Config.Encajar.Value && o._recipe != null && _cual.TryGetValue(o._recipe._id, out var t))
                si = Ajusta(o, t);
            if (si != _pegado)
            {
                _pegado = si;
                if (si)
                    Ruidos.Golpe("encaja", .55f);
            }
        }
        catch (Exception ex)
        {
            _mal = true;
            RLog.Error("[Inge] encajar: " + ex);
        }
    }

    private static bool Ajusta(PlayerStructurePlaceAction.SinglePlaceOperation o, Tipo t)
    {
        var v = o.PreviewStructureNode;
        if (v == null)
            return false;
        var p = o._placementTargetRoot.position;
        if ((p - LocalPlayer.Transform.position).sqrMagnitude > 100f)
            return false;
        if (!Busca(t, p, o._placementTargetRotation.rotation.eulerAngles.y, out var en, out float giro))
            return false;
        var r = Quaternion.Euler(0, giro, 0);
        o._placementTargetRoot.position = en;
        o._placementTargetRotation.rotation = r;
        v.transform.SetPositionAndRotation(en, r);
        if (!o._HasValidPlacementTarget_k__BackingField)
            o.TogglePlaceIcon(true);
        o._HasValidPlacementTarget_k__BackingField = true;
        return true;
    }

    /// <summary>Lo que queda entre la punta de la cinta y la pared del almacén: ahí va la boca.</summary>
    private const float Boca = .30f;
    private static readonly float[] _uno = { 0 };
    private static float[] Cuerpos(Tipo t) =>
    t switch { Tipo.Repisa => new[] { -.465f, .465f }, Tipo.Bodega => new[] { -.93f, 0, .93f }, _ => _uno };

    /// <summary>Los sitios de un almacén donde puede pegarse una cinta: la mitad de cada cuerpo, por delante y por detrás, y los dos costados.</summary>
    private static IEnumerable<(float X, float Z, float Fx, float Fz)> Caras(Aparato c)
    {
        var (hx, hz) = Motor.Mitad(c.Tipo);
        for (int k = 0; k < 4; k++)
        {
            float w = (c.Giro + k * 90) * Mathf.Deg2Rad, fx = Mathf.Sin(w), fz = Mathf.Cos(w), h = k % 2 == 0 ? hz : hx;
            foreach (float o in k % 2 == 0 ? Cuerpos(c.Tipo) : _uno)
                yield return (c.X + fx * h + fz * o, c.Z + fz * h - fx * o, fx, fz);
        }
    }

    private static float Rumbo(float x, float z) => Mathf.Atan2(x, z) * Mathf.Rad2Deg;

    /// <summary>El mejor sitio para esta pieza cerca de donde se apunta. Se usa también en las pruebas.</summary>
    internal static bool Busca(Tipo t, Vector3 p, float g, out Vector3 en, out float giro)
    {
        float mejor = Alcance;
        Vector3 me = p;
        float mg = g;
        float medio = Motor.Medio(t);
        var yo = new Aparato { Tipo = t };
        var l = Inge.M.L.FindAll(q => !q.Fuera);
        void Prueba(float x, float z, float y, float gi, float tope)
        {
            float an = Mathf.Abs(Mathf.DeltaAngle(gi, g));
            if (an > tope)
                return;
            float d = Mathf.Sqrt((x - p.x) * (x - p.x) + (z - p.z) * (z - p.z)) + an / 180f * .5f;
            if (d >= mejor)
                return;
            foreach (var q in l)
                if ((q.EsCinta || q.Guarda)
                && Mathf.Abs(q.Y - y) < 1
                && (q.X - x) * (q.X - x) + (q.Z - z) * (q.Z - z) < (q.EsCinta && yo.EsCinta ? .85f : .5f))
                    return;
            mejor = d;
            mg = gi;
            me = new Vector3(x, !yo.EsAlmacen && Mathf.Abs(p.y - y) < .5f ? y : p.y, z);
        }
        bool Libre(Aparato c)
        {
            if (c.De != null)
                return false;
            foreach (var q in l)
                if (q.EsCinta && Array.IndexOf(q.Hacia, c) >= 0)
                    return false;
            return true;
        }
        foreach (var c in l)
        {
            if (Mathf.Abs(c.Y - p.y) > 1.2f || (c.X - p.x) * (c.X - p.x) + (c.Z - p.z) * (c.Z - p.z) > 20f)
                continue;
            if (yo.EsAlmacen)
            {
                if (!c.EsCinta)
                    continue;
                for (int k = 0; k < c.Salidas; k++)
                    if (!c.Mete(k) && c.Hacia[k] == null || c.Tipo != Tipo.Clasificador && k == 0 && c.Hacia[k] == null)
                        Arrima(Motor.Salida(c, k), 1);
                if (Libre(c))
                    Arrima(Motor.Entrada(c), -1);     // el almacén, con una de sus caras frente a la punta
            }
            else if (c.EsCinta)
            {
                if (c.Tipo == Tipo.Clasificador)     // por cada boca libre se puede llegar o salir: manda para dónde está mirando la pieza
                {
                    for (int k = 0; k < 4; k++)
                    {
                        bool usada = c.Hacia[k] is { EsCinta: true } || c.DeLado[k] is { EsMaquina: true };
                        foreach (var q in c.Llegan)
                            for (int j = 0; j < q.Salidas; j++)
                                if (q.Hacia[j] == c && (q.EntraPor[j] == 0 ? 3 : q.EntraPor[j] - 1) == k)
                                    usada = true;
                        if (usada)
                            continue;
                        if (t != Tipo.Taladro)
                            Sigue(Motor.Salida(c, k), c.Y);
                        Antes(Motor.Llegada(c, (k + 1) % 4), c.Y);
                    }
                    continue;
                }
                if (t != Tipo.Taladro)
                    for (int k = 0; k < c.Salidas; k++)
                        if (c.Hacia[k] is not { EsCinta: true })
                            Sigue(Motor.Salida(c, k), c.Y);
                if (Libre(c))
                    Antes(Motor.Entrada(c), c.Y);
            }
            else if (!yo.EsCinta)
                continue;
            else if (c.EsMaquina)
            {
                Sigue(Motor.Salida(c, 0), c.Y);
                if (c.Tipo != Tipo.Taladro)
                    Antes(Motor.Entrada(c), c.Y);
            }
            else if (c.EsAlmacen)
            {
                // de frente a una cara del almacén, para donde ya se está apuntando y dejando sitio para la boca
                foreach (var (x, z, fx, fz) in Caras(c))
                {
                    float gi = Rumbo(fx, fz), h = Boca + medio;
                    Prueba(x + fx * h, z + fz * h, c.Y, gi, 46);
                    if (t is not (Tipo.CurvaD or Tipo.CurvaI))
                        Prueba(x + fx * h, z + fz * h, c.Y, gi + 180, 46);
                }
            }
        }
        void Sigue(Punta s, float y) => Prueba(s.X + s.Dx * medio, s.Z + s.Dz * medio, y, Rumbo(s.Dx, s.Dz), 180);
        void Antes(Punta e, float y)
        {
            float de = Rumbo(e.Dx, e.Dz);
            Prueba(e.X - e.Dx * medio, e.Z - e.Dz * medio, y, t is Tipo.CurvaD ? de - 90 : t is Tipo.CurvaI ? de + 90 : de, 180);
        }
        void Arrima(Punta s, int lado)
        {
            float w = Rumbo(s.Dx * lado, s.Dz * lado);
            var (hx, hz) = Motor.Mitad(t);
            for (int k = 0; k < 4; k++)
            {
                float gi = w + k * 90, fondo = k % 2 == 0 ? hz : hx;
                foreach (float o in k % 2 == 0 ? Cuerpos(t) : _uno)
                {
                    float dx = s.Dx * lado, dz = s.Dz * lado, q = Boca + fondo;
                    Prueba(s.X + dx * q + dz * o, s.Z + dz * q - dx * o, p.y, gi, 46);
                }
            }
        }
        en = me;
        giro = Mathf.Repeat(mg, 360);
        return mejor < Alcance;
    }
}
