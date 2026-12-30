// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Hasta dónde llega cada aparato, dicho mientras se escoge dónde ponerlo. El dibujo en el suelo lo hace Comun.Zona.
using System;
using UnityEngine;
using static Comun.Idioma;
namespace Ingenieria;

internal static class Zonas
{
    private static readonly Tipo[] _postes = { Tipo.PosteBajo, Tipo.PosteBajoDoble, Tipo.Poste, Tipo.PosteDoble, Tipo.Farol };
    private static bool EsPoste(Tipo t) => Array.IndexOf(_postes, t) >= 0;

    private static (string, bool) Une(Tipo t, Vector3 p)
    {
        int po = 0, ap = 0;
        foreach (var a in Inge.M.L)
        {
            if (a.Fuera || a.Aparte)
                continue;
            float x = a.X - p.x, z = a.Z - p.z, r = Motor.Junta(t, a.Tipo);
            if (x * x + z * z > r * r || Mathf.Abs(a.Y - p.y) > 5)
                continue;
            if (EsPoste(a.Tipo))
                po++;
            else
                ap++;
        }
        return (T("Se une a", "Links to", "可连接") + $" {po} " + (po == 1 ? T("poste", "pole", "根电线杆") : T("postes", "poles", "根电线杆")) + $"   ·   {ap} " + (ap == 1 ? T("aparato", "device", "台设备") : T("aparatos", "devices", "台设备")) + " (" + T("a menos de 5 m", "within 5 m", "5 米内") + ")", true);
    }

    internal static void Poner()
    {
        foreach (var t in _postes) Comun.Zona.Poner(Obra.Id(t), Motor.Alcance(t), p => Une(t, p));
        Comun.Zona.Poner(Obra.Id(Tipo.Sensor), Planta.VeSensor, _ => (T("Siente enemigos en toda la zona, y jugadores a 6 m", "Senses enemies in the whole area, and players within 6 m", "感应整个区域内的敌人，以及 6 米内的玩家"), true));
        Comun.Zona.Poner(Obra.Id(Tipo.Bobina), Planta.VeBobina, _ => (T("Lanza rayos a los enemigos que entren en la zona", "Zaps any enemy that enters the area", "电击进入区域的敌人"), true));
    }
}
