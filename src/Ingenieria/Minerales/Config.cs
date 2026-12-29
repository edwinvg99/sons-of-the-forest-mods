// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los ajustes de los minerales viven con los de Ingeniería.
using RedLoader;
using UnityEngine;
using De = Ingenieria.Config;
namespace Minerales;

internal static class Config
{
    internal static ConfigEntry<KeyCode> Tecla =>
        De.Tecla;
    internal static ConfigEntry<float> Densidad =>
    De.Densidad;
    internal static ConfigEntry<int> Dias =>
    De.Dias;
    internal static ConfigEntry<int> Distancia =>
    De.Distancia;
    internal static ConfigEntry<bool> Letrero =>
        De.Letrero;
    internal static ConfigEntry<bool> Brillo =>
    De.Brillo;
    internal static ConfigEntry<bool> Tapa =>
    De.Tapa;
    internal static ConfigEntry<float> Ruido =>
    De.Ruido;
}
