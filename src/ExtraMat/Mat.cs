// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que pueden usar otros mods. Los comentarios públicos van en inglés porque los leen otros creadores.
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using SonsSdk;
using UnityEngine;
namespace ExtraMat;

/// <summary>
/// Gives items from mods a spot on extra mats in the backpack. Add the item to the inventory as usual
/// (for example with ItemTools.ItemBuilder.AddInventoryItem) and call <see cref="Reserve"/> once.
/// Spots are handed out so items of different mods never overlap. Only the mats that are needed appear.
/// </summary>
public static class Mat
{
    /// <summary>Goes up only when a public method changes.</summary>
    public const int ApiVersion = 1;
    /// <summary>Largest item that fits, in meters: X is width, Y is depth.</summary>
    public static readonly Vector2 MaxSize = new(Reparto.Columnas * Reparto.Celda, Reparto.Filas * Reparto.Celda);

    internal sealed class Pedido : Casilla
    {
        internal bool Centrado, Avisado;
        internal Sons.Inventory.InventoryLayoutItemGroup Grupo;
    }

    internal static readonly Dictionary<int, Pedido> Pedidos = new();
    internal static bool Cambio;
    private static HashSet<int> _delJuego;

    /// <summary>Asks for a spot. Call it any time, before or after the item is in the inventory. Calling it again changes the size.</summary>
    /// <param name="itemId">Id of your item. Items of the base game are rejected.</param>
    /// <param name="modId">Id of your mod, the one in manifest.json.</param>
    /// <param name="width">Space from left to right, in meters, as the item lies in the backpack.</param>
    /// <param name="depth">Space from front to back, in meters.</param>
    /// <returns>False if the request is not valid; the reason goes to the log.</returns>
    public static bool Reserve(int itemId, string modId, float width = .12f, float depth = .12f)
    {
        if (string.IsNullOrWhiteSpace(modId)) return No(itemId, "modId is empty");
        _delJuego ??= typeof(ItemTools.Identifiers).GetFields().Where(f => f.IsLiteral).Select(f => (int)f.GetRawConstantValue()).ToHashSet();
        if (itemId <= 0 || _delJuego.Contains(itemId)) return No(itemId, "it is not the id of a modded item");
        if (!(width > 0
            && depth > 0
            && width <= MaxSize.x + Reparto.Holgura
            && depth <= MaxSize.y + Reparto.Holgura))
            return No(itemId, $"the size must be between 0 and {MaxSize.x:F2} x {MaxSize.y:F2} m");
        if (Pedidos.TryGetValue(itemId, out var p) && p.Mod != modId)
            return No(itemId, $"{p.Mod} already uses that id");
        int c = Reparto.Celdas(width, Reparto.Columnas), f = Reparto.Celdas(depth, Reparto.Filas);
        if (p == null)
            Pedidos[itemId] = p = new Pedido { Id = itemId, Mod = modId };
        else if (p.Columnas == c && p.Filas == f)
            return true;
        p.Columnas = c;
        p.Filas = f;
        Cambio = true;
        return true;
    }

    /// <summary>Gives the spot back. The item stays where it is until its mod moves it.</summary>
    public static bool Release(int itemId)
    {
        if (!Pedidos.Remove(itemId)) return false;
        Cambio = true;
        return true;
    }

    /// <summary>True once the item has a spot. The position is relative to the inventory, like the ones in ItemTools. It can change each time the backpack is opened: what the player carries goes first.</summary>
    public static bool TryGetSpot(int itemId, out Vector3 position)
    {
        position = default;
        if (!Pedidos.TryGetValue(itemId, out var p) || !p.Puesto)
            return false;
        position = new Vector3(p.X, 0, p.Z);
        return true;
    }

    private static bool No(int id, string motivo)
    {
        RLog.Warning($"[ExtraMat] Item {id} rejected: {motivo}.");
        return false;
    }
}
