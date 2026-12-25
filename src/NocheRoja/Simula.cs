// SOLO PARA PRUEBAS. Invitados simulados con un cable malo: piden, golpean y reciben el estado, las almas y los avisos.
#if PRUEBA
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Comun;
using UnityEngine;
namespace NocheRoja;

internal static class Simula
{
    private sealed class Uno
    {
        internal uint Id;
        internal Eco E;
        internal byte[] Estado;
        internal readonly List<byte[]> Oyo = new();
        internal int Bien, No, Golpes, Rapidos;
        internal double Prox;
    }

    private static readonly List<Uno> _u = new();
    private static readonly List<(double T, uint Con, byte[] B, bool Sube)> _cable = new();
    private static readonly System.Random _az = new(5);
    private static double _fin, _pierde, _demora;
    private static int _paq, _may, _tirados;
    private static readonly List<byte[]> _conto = new();
    internal static byte[] Publicado = Array.Empty<byte>();
    private static int _tumbas;

    internal static void Conto(byte[] b)
    {
        if (_u.Count > 0) _conto.Add(b);
    }

    private static void Tira(uint c, byte[] b, bool sube)
    {
        _paq++;
        _may = Math.Max(_may, b.Length);
        if (_az.NextDouble() < _pierde)
        {
            _tirados++;
            return;
        }
        _cable.Add((Time.unscaledTimeAsDouble + _demora * (.5 + _az.NextDouble()), c, b, sube));
    }

    internal static void Empieza(int n, double segundos, double pierde, double demora)
    {
        Fin();
        _pierde = pierde;
        _demora = demora;
        _paq = _may = _tirados = _tumbas = 0;
        _conto.Clear();
        Juego.Red.Captura = new();
        for (int i = 0; i < n; i++)
        {
            var x = new Uno { Id = (uint)(900 + i) };
            x.E = new Eco(Juego.Protocolo, b => Tira(x.Id, b, true)) { AlCambiar = b => x.Estado = b, AlSuceder = b => x.Oyo.Add(b), AlRapido = _ => x.Rapidos++ };
            _u.Add(x);
        }
        _fin = Time.unscaledTimeAsDouble + segundos;
    }

    private static void Fin()
    {
        foreach (var x in _u)
            Juego.Red.Mando?.SeFue(x.Id);
        _u.Clear();
        _cable.Clear();
        Juego.Red.Captura = null;
    }

    private static int Almas(IEnumerable<byte[]> l) => l.Where(b => b[0] == 2).Sum(b => BitConverter.ToUInt16(b, 1));

    internal static void Paso()
    {
        if (_u.Count == 0)
            return;
        double t = Time.unscaledTimeAsDouble;
        if (Juego.Red.Captura.Count > 0)
        {
            var l = Juego.Red.Captura.ToArray();
            Juego.Red.Captura.Clear();
            foreach (var (c, b) in l) Tira(c, b, false);
        }
        for (int i = 0; i < _cable.Count; i++)
        {
            var c = _cable[i];
            if (c.T > t)
                continue;
            _cable.RemoveAt(i--);
            if (c.Sube)
                Juego.Red.Mando.Llego(c.Con, c.B, t);
            else
                _u.Find(x => x.Id == c.Con)?.E.Llego(c.B);
        }
        foreach (var x in _u)
        {
            x.E.Paso(t);
            if (x.Estado == null || t < x.Prox || t > _fin - 8)
                continue;
            x.Prox = t + .4 + _az.NextDouble();
            var v = Tropas.Todos().Where(k => Tropas.R(k) != null).ToList();
            var s = new MemoryStream();
            var w = new BinaryWriter(s);
            if (v.Count > 0 && _az.Next(3) > 0)
            {
                ulong id = Tropas.IdRed(Tropas.R(v[_az.Next(v.Count)]));
                if (id == 0)
                    continue;
                w.Write((byte)Pide.Golpe);
                w.Write(id);
                w.Write((byte)_az.Next(1, 6));
                w.Write((byte)3);
                x.E.Pedir(s.ToArray(), t, null);
                x.Golpes++;
                continue;
            }
            var u = Juego.M.Tumbas.Where(k => k.Num >= 60000).ToList();
            if (u.Count == 0)
                continue;
            w.Write((byte)Pide.Profanar);
            w.Write((int)u[u.Count - 1].Num);
            x.E.Pedir(s.ToArray(), t, r =>
            {
                if (r != null && r.Length >= 4)
                {
                    x.Bien++;
                    _tumbas++;
                }
                else
                    x.No++;
            });
        }
        if (t < _fin)
            return;
        int almas = Almas(_conto);
        foreach (var x in _u)
            Ordenes.Dice($"invitado {x.Id}: estado igual {x.Estado != null && x.Estado.SequenceEqual(Publicado)}; avisos {x.Oyo.Count}/{_conto.Count} todo desde que entró y en orden {x.Oyo.Count <= _conto.Count
            && x.Oyo.Zip(_conto.Skip(_conto.Count - x.Oyo.Count)).All(z => z.First.SequenceEqual(z.Second))}; almas {Almas(x.Oyo)}/{almas}; tumbas abiertas {x.Bien}, negadas {x.No}, golpes {x.Golpes}, vida del jefe {x.Rapidos}");
        Ordenes.Dice($"tumbas abiertas en total {_tumbas}, paquetes {_paq}, perdidos {_tirados}, mayor {_may} B, estado {Publicado.Length} B");
        Fin();
    }
}
#endif
