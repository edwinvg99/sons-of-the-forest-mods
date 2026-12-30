// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que cubre cada aparato del huerto, dicho mientras se escoge dónde ponerlo. El dibujo en el suelo lo hace Comun.Zona.
using System;
using UnityEngine;
using static Comun.Idioma;
namespace Agricultura;

internal static class Zonas
{
    private static int Cuenta(Vector3 p, float r, float alto, Func<Parcela, bool> cual)
    {
        int n = 0;
        foreach (var q in Huerto.M.Parcelas)
        {
            float x = q.X - p.x, z = q.Z - p.z;
            if (x * x + z * z < r * r && Mathf.Abs(q.Y - p.y) < alto && cual(q))
                n++;
        }
        return n;
    }

    private static string Parcelas_(int n) =>
        Chino ? $"{n} 个地块"
        : n == 1 ? T("1 parcela", "1 plot", "1 个地块")
        : T($"{n} parcelas", $"{n} plots");

    private static Vector3 _rio = new(9e9f, 0, 0);
    private static bool _hay;

    private static bool Rio(Vector3 p)
    {
        if ((p - _rio).sqrMagnitude > .25f)
        {
            _rio = p;
            _hay = Huerto.AguaDulce(p) || Pozos.Cerca(p) != null;
        }
        return _hay;
    }

    private static readonly Func<Parcela, bool> _mata = q => q.Tipo == Clase.Bancal, _agua = q => q.Guarda, _riega = q => q.Tipo == Clase.Aspersor, _recoge = q => q.Tipo == Clase.Cosechadora;

    internal static void Poner()
    {
        Comun.Zona.Poner(Obras.IdAspersor, Motor.Moja, p =>
        {
            string s = T("Moja", "Waters", "可浇灌") + " " + Parcelas_(Cuenta(p, Motor.Moja, 8, _mata));
            return Cuenta(p, Motor.Tubo, 8, _agua) > 0
            ? (s + "   ·   " + T("tiene agua cerca", "water in reach", "附近有水源"), true)
            : (s + "   ·   " + T("falta un bidón o depósito a menos de 16 m", "needs a barrel or tank within 16 m", "16 米内需要水桶或水箱"), false);
        });
        Comun.Zona.Poner(Obras.IdCosechadora, Motor.Moja, p =>
        {
            string s = T("Recoge", "Harvests", "可收割") + " " + Parcelas_(Cuenta(p, Motor.Moja, 3, _mata));
            return Cuenta(p, Motor.Tubo, 8, q => q.Tipo == Clase.Silo) > 0
            ? (s + "   ·   " + T("tiene silo cerca", "silo in reach", "附近有粮仓"), true)
            : (s + "   ·   " + T("falta un silo a menos de 16 m", "needs a silo within 16 m", "16 米内需要粮仓"), false);
        });
        Comun.Zona.Poner(Obras.IdBomba, Motor.Empuja, p =>
        {
            int n = Cuenta(p, Motor.Empuja, 9999, _agua);
            string s = T("Depósitos y bidones que llena", "Tanks and barrels it fills", "可注水的水箱和水桶") + ": " + n;
            return Rio(p)
            ? (s, n > 0)
            : (s + "   ·   " + T("aquí no hay agua que sacar", "no water to pump here", "这里没有可抽的水"), false);
        });
        Comun.Zona.Poner(Obras.IdControl, Motor.Manda, p =>
        {
            int n = Cuenta(p, Motor.Manda, 8, _riega);
            return (T("Aspersores que maneja", "Sprinklers it controls", "可控制的洒水器") + ": " + n, n > 0);
        });
        foreach (int id in new[] { Obras.IdDeposito, Obras.IdBidon })
            Comun.Zona.Poner(id, Motor.Tubo, p => (T("Aspersores que alimenta", "Sprinklers it feeds", "可供水的洒水器") + ": " + Cuenta(p, Motor.Tubo, 8, _riega), true));
        foreach (int id in new[] { Obras.IdSilo, Obras.IdSemillero })
            Comun.Zona.Poner(id, Motor.Tubo, p => (T("Cosechadoras que guardan aquí", "Harvesters that store here", "存入此处的收割机") + ": " + Cuenta(p, Motor.Tubo, 8, _recoge), true));
    }
}
