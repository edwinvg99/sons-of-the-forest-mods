// SOLO PARA PRUEBAS. Invitados simulados con un cable malo: piden, reciben el estado y los premios.
#if PRUEBA
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Comun;
using UnityEngine;
namespace Expediciones;

internal static class Simula
{
    private sealed class Uno
    {
        internal uint Id;
        internal Eco E;
        internal byte[] Estado;
        internal int Premios, Bien, No, Compras;
        internal double Prox;
    }

    private static readonly List<Uno> _u = new();
    private static readonly List<(double T, uint Con, byte[] B, bool Sube)> _cable = new();
    private static readonly System.Random _az = new(5);
    private static double _fin, _pierde, _demora;
    private static int _paq, _may, _tirados;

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
        _paq = _may = _tirados = 0;
        Expe.Red.Captura = new();
        for (int i = 0; i < n; i++)
        {
            var x = new Uno { Id = (uint)(900 + i) };
            x.E = new Eco(Expe.Protocolo, b => Tira(x.Id, b, true))
            {
                AlCambiar = b => x.Estado = b,
                AlSuceder = b =>
                {
                    if (b[0] == 2)
                        x.Premios++;
                }
            };
            _u.Add(x);
        }
        _fin = Time.unscaledTimeAsDouble + segundos;
    }

    private static void Fin()
    {
        foreach (var x in _u)
            Expe.Red.Mando?.SeFue(x.Id);
        _u.Clear();
        _cable.Clear();
        Expe.Red.Captura = null;
    }

    internal static void Paso()
    {
        if (_u.Count == 0)
            return;
        double t = Time.unscaledTimeAsDouble;
        if (Expe.Red.Captura.Count > 0)
        {
            var l = Expe.Red.Captura.ToArray();
            Expe.Red.Captura.Clear();
            foreach (var (c, b) in l) Tira(c, b, false);
        }
        for (int i = 0; i < _cable.Count; i++)
        {
            var c = _cable[i];
            if (c.T > t)
                continue;
            _cable.RemoveAt(i--);
            if (c.Sube)
                Expe.Red.Mando.Llego(c.Con, c.B, t);
            else
                _u.Find(x => x.Id == c.Con)?.E.Llego(c.B);
        }
        foreach (var x in _u)
        {
            x.E.Paso(t);
            if (x.Estado == null || t < x.Prox || t > _fin - 3)
                continue;
            x.Prox = t + .3 + _az.NextDouble();
            var m = Leer(x.Estado);
            if (m == null)
                continue;
            Pide q;
            ushort n = 0;
            int a = 0, b = 0;
            if (m.Activas.Count < 2 && m.Ofertas.Count > 0)
            {
                q = Pide.Aceptar;
                n = m.Ofertas[_az.Next(m.Ofertas.Count)].Num;
            }
            else if (_az.Next(6) == 0)
            {
                q = Pide.Comprar;
                a = _az.Next(Motor.Tienda.Length);
            }
            else if (_az.Next(9) == 0)
            {
                q = Pide.Talento;
                a = _az.Next(Motor.Talentos);
            }
            else
            {
                var o = m.Activas[_az.Next(m.Activas.Count)];
                n = o.Num;
                a = o.Etapa;
                if (o.Ahora.Que == Que.Entregar)
                {
                    q = Pide.Entregar;
                    b = 3;
                }
                else if (o.Ahora.Que is Que.Matar or Que.Defender)
                    q = Pide.Dejar;
                else
                {
                    q = Pide.Punto;
                    b = _az.Next(Math.Max(1, o.Ahora.Puntos.Count));
                }
            }
            var s = new MemoryStream();
            var w = new BinaryWriter(s);
            w.Write((byte)q);
            w.Write(n);
            w.Write(a);
            w.Write(b);
            x.E.Pedir(s.ToArray(), t, r =>
            {
                if (r != null && r.Length >= 4)
                {
                    x.Bien++;
                    if (q == Pide.Comprar)
                        x.Compras++;
                }
                else
                    x.No++;
            });
        }
        if (t < _fin)
            return;
        var y = Expe.Estado();
        foreach (var x in _u)
            Ordenes.Dice($"invitado {x.Id}: igual al anfitrión {x.Estado != null && x.Estado.SequenceEqual(y)}; pedidos hechos {x.Bien}, negados {x.No}, compras {x.Compras}, premios {x.Premios}");
        Ordenes.Dice($"cumplidos {Expe.M.Completas}, paquetes {_paq}, perdidos {_tirados}, mayor {_may} B, estado {y.Length} B");
        Fin();
    }

    private static Motor Leer(byte[] b)
    {
        var r = new BinaryReader(new MemoryStream(b));
        int n = r.ReadByte();
        r.ReadBytes(n * 12);
        var m = new Motor(new MundoJuego(), Expe.M.Lugares, _az);
        return m.Leer(r.ReadBytes(b.Length)) ? m : null;
    }
}
#endif
