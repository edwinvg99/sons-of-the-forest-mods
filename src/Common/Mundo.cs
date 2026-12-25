// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// En qué partidas funciona un mod: si el número de la partida está anotado en UserData/<Mod>_NoUsar.txt, en ella no hace nada.
using System;
using System.IO;
using RedLoader;
using UnityEngine;
namespace Comun;

internal static class Mundo
{
    private static bool? _vale;
    /// <summary>Se decide una vez al entrar y se recuerda hasta volver al menú: el juego olvida el número en cuanto termina de cargar.</summary>
    internal static bool Vale(string mod) => _vale ??= Mirar(mod);
    internal static void Otra() => _vale = null;

    private static bool Mirar(string mod)
    {
        try
        {
            if (BoltNetwork.isClient)
                return true;
            var f = Path.Combine(Application.dataPath, "..", "UserData", mod + "_NoUsar.txt");
            if (!File.Exists(f))
                return true;
            uint yo = Sons.Gameplay.GameSetup.GameSetupManager.GetSelectedSaveId();
            foreach (var x in File.ReadAllLines(f))
                if (uint.TryParse(x.Trim(), out uint n) && n == yo)
                {
                    RLog.Msg($"[{mod}] partida {yo} anotada en {mod}_NoUsar.txt: apagado");
                    return false;
                }
        }
        catch (Exception ex) { RLog.Warning($"[{mod}] partidas: {ex.Message}"); }
        return true;
    }
}
