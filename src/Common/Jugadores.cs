// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// El nombre de cada jugador, para que los avisos digan quién fue. Por la red solo viaja su número; el nombre lo da el juego.
using System.Collections.Generic;
using TheForest.Utils;
using UdpKit;

namespace Comun;

internal static class Jugadores
{
    internal const int Largo = 9;      // lo que ocupa la firma en un paquete
    private const byte Marca = 0xA7;

    internal static ulong MiId()
    {
        var e = LocalPlayer.Entity;
        return e != null && e.isAttached ? e.networkId.Packed : 0;
    }

    /// <summary>Al final del paquete: quién lo manda. Las versiones viejas no lo leen y siguen funcionando.</summary>
    internal static void Firmar(UdpPacket p, ulong id)
    {
        p.WriteByte(Marca);
        p.WriteULong(id);
    }

    /// <summary>0 si lo mandó una versión vieja, que no firma.</summary>
    internal static ulong LeerFirma(UdpPacket p)
    {
        try
        {
            return p.CanRead(Largo * 8) && p.ReadByte() == Marca ? p.ReadULong() : 0;
        }
        catch
        {
            return 0;
        }
    }

    private static IEnumerable<(ulong Id, string Nombre)> Lista()
    {
#if PRUEBA
        foreach (var f in Falsos) yield return (f.Key, f.Value);
#endif
        var hay = BoltNetwork.isRunning ? PlayerTracker.Instance?.AllPlayerEntities : null;
        if (hay == null)
            yield break;
        for (int i = 0; i < hay.Count; i++)
        {
            var e = hay[i];
            if (e == null || !e.isAttached || e.isOwner) continue;
            string n = null;
            try { n = e.GetState<IPlayerState>()?.name; } catch { }
            yield return (e.networkId.Packed, string.IsNullOrWhiteSpace(n) ? null : n.Trim());
        }
    }

    /// <summary>El nombre del jugador, o null si no se sabe.</summary>
    internal static string Nombre(ulong id)
    {
        if (id != 0)
            foreach (var j in Lista())
                if (j.Id == id)
                    return j.Nombre;
        return null;
    }

    /// <summary>"Ana", "Ana y Luis", "Ana, Luis y Sol"; null si no hay nadie más.</summary>
    internal static string Todos()
    {
        var l = new List<string>();
        foreach (var j in Lista())
            l.Add(j.Nombre ?? "otro jugador");
        if (l.Count == 0)
            return null;
        return l.Count == 1 ? l[0] : string.Join(", ", l.GetRange(0, l.Count - 1)) + " y " + l[^1];
    }
#if PRUEBA
    internal static readonly Dictionary<ulong, string> Falsos = new();
#endif
}
