// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Solo para pruebas: poner una construcción del libro ya terminada.
#if PRUEBA
using Construction;
using Sons.Crafting.Structures;
using SonsSdk;
using SonsSdk.Building;
using TheForest.Utils;
using UnityEngine;
namespace Comun;

internal static class Ponedor
{
    internal static string Poner(int id, Vector3 p, float giro, float sube = 0)
    {
        var r = ConstructionTools.GetRecipe(id);
        if (r == null)
            return "sin plano";
        if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var q, 9f, LayerMask.GetMask("Terrain")))
            p = q.point;
        p.y += sube;
        StructureCraftingSystem._instance.PlaceStructureNode(r, p, Quaternion.Euler(0, giro, 0), false, default, true, false, null);
        return $"{r.name} en {p.ToString("F1")}";
    }
}
#endif
