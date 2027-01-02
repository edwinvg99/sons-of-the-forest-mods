// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Une el motor con la partida: quién manda, guardar, compartir, avisar y lo que pide cada jugador.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Comun;
using RedLoader;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Ingenieria;

public class DatosInge { public string Estado, Planes; }
public class GuardadoInge : ICustomSaveable<DatosInge>
{
    public string Name =>
    "Ingenieria";
    public bool IncludeInPlayerSave =>
    false;
    public DatosInge Save() =>
    Inge.ParaGuardar();
    public void Load(DatosInge d) =>
    Inge.Recibir(d);
}
internal enum Pide : byte { Prende = 1, Grupo, Dest, Elige, Reglas, Contenido, Meter, Sacar, Cargar, Todas, Pedido, Mejora, Reves, Linea, Plano, Salida }
internal static class Inge
{
    internal const byte Protocolo = 8;
    internal static Motor M = new(new System.Random());
    internal static bool Activo;
    private static readonly GuardadoInge _g = new();
    private static bool _registrado, _sucio;
    private static DatosInge _porCargar;
    internal static readonly RedMod Canal = new("Ingenieria_Red");
    internal static bool Mando =>
    Canal.Mando != null;
    internal static readonly List<Vector3> Gente = new();

    internal static void Entrar()
    {
        Olvidar();
        if (_registrado)
            return;
        SonsSaveTools.Register(_g);
        _registrado = true;
    }

    internal static void Olvidar()
    {
        _fase = 0;
        Activo = false;
        Linea.Olvidar();
        Repetir.Olvidar();
        Bocina.Calla();
        Ruidos.Calla();
        Ventana.Olvidar();
        Planta.Olvidar();
        Puesta.Olvidar();
        Estantes.Olvidar();
        Camaras.Olvidar();
        Retrato.Olvidar();
        Recetario.Olvidar();
        Canal.Cerrar();
        _porCargar = null;
        _sucio = false;
        _van.Vaciar();
        _dichos.Clear();
        _chispas.ForEach(c =>
        {
            if (c.G != null)
                UnityEngine.Object.Destroy(c.G);
        });
        _chispas.Clear();
        M.Vaciar();
        foreach (var p in Puesta.Todas)
            if (p != null)
                p.A = null;
        if (_registrado)
        {
            SonsSaveTools.Unregister(_g);
            _registrado = false;
        }
    }

    internal static void Recibir(DatosInge d) => _porCargar = d;
    /// <summary>Las recetas dependen de si en esta partida hay minerales. El invitado lo sabe cuando le llega lo de quien aloja.</summary>
    internal static void Recetas() => M.Recetas = Recetario.Hacer();

    internal static DatosInge ParaGuardar() =>
        Activo && Mando
        ? new DatosInge { Estado = Convert.ToBase64String(M.Bytes(true)), Planes = Repetir.Guardar() }
        : _porCargar ?? new DatosInge { Estado = "" };

    internal static void Empezar()
    {
        if (!_registrado || Activo)
            return;
        M.Vaciar();
        Recetas();
        M.Cambio = () => _sucio = true;
        M.Medir = (c, v, i) => Planta.Medir(M, c, v, i);
        M.Enlazado = Estantes.Pide;
        M.Apartada = Repetir.Apartada;
        string como = "nueva";
        if (RedMod.Invitado)
        {
            Canal.Eco = new Eco(Protocolo, Canal.AlAnfitrion)
            {
                AlCambiar = b =>
                {
                    M.Leer(b);
                    foreach (var p in Puesta.Todas)
                        if (p != null)
                            p.A = null;
                },
                AlSuceder = Suceso,
                AlRapido = b => M.LeerVivo(b)
            };
            como = "invitado";
        }
        else
        {
            Canal.Mando = new Comun.Mando(Protocolo, Canal.A) { AlPedir = (c, b) => Atender(b) };
            _sucio = true;
            var d = _porCargar;
            if (d != null && !string.IsNullOrEmpty(d.Estado))
                try
                {
                    como = M.Leer(Convert.FromBase64String(d.Estado)) ? "cargada" : "no entendida";
                }
                catch (Exception ex)
                {
                    RLog.Warning("[Inge] cargar: " + ex.Message);
                }
            Repetir.Cargar(d?.Planes);
        }
        _porCargar = null;
        Activo = true;
        _entro = Time.unscaledTime;
        _dicho = false;
        RLog.Msg($"[Inge] partida {como}: {M.L.Count} aparatos, {M.Recetas.Count} recetas");
    }

    // ---------- lo que pide un jugador ----------
    internal static void Pedir(Pide q, Aparato a, Action<BinaryWriter> mas, Action<byte[]> fin)
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)q);
        w.Write(a.Num);
        mas?.Invoke(w);
        var b = m.ToArray();
        if (Mando)
        {
            var r = Atender(b);
            fin?.Invoke(r);
        }
        else if (Canal.Eco != null)
            Canal.Eco.Pedir(b, Time.unscaledTimeAsDouble, r => fin?.Invoke(r));
        else
            fin?.Invoke(null);
    }

    private static byte[] Atender(byte[] b)
    {
        try
        {
            var r = new BinaryReader(new MemoryStream(b));
            var q = (Pide)r.ReadByte();
            if (q == Pide.Plano)
            {
                r.ReadUInt16();
                return BitConverter.GetBytes(Repetir.Atender(r));
            }
            var a = M.Por(r.ReadUInt16());
            if (a == null)
                return null;
            byte[] N(int n) => BitConverter.GetBytes(n);
            switch (q)
            {
                case Pide.Prende:
                    {
                        bool v = r.ReadBoolean();
                        if (a.Tipo == Tipo.Boton)
                        {
                            M.Pulsar(a);
                            return N(1);
                        }
                        if (a.Prende != v)
                        {
                            a.Prende = v;
                            _sucio = true;
                            M.Pensar();
                        }
                        return N(1);
                    }
                case Pide.Grupo:
                    {
                        byte g = r.ReadByte();
                        if (g > Motor.MaxGrupo)
                            return null;
                        a.Grupo = g;
                        _sucio = true;
                        return N(1);
                    }
                case Pide.Dest:
                    {
                        var d = (Dest)r.ReadByte();
                        if (d > Dest.GrupoH)
                            return null;
                        a.A = d;
                        _sucio = true;
                        return N(1);
                    }
                case Pide.Elige:
                    if (a.Tipo == Tipo.Boton)
                    {
                        a.Elige = (ushort)Math.Clamp((int)r.ReadUInt16(), 1, 600);
                        _sucio = true;
                        return N(1);
                    }
                    M.Elegir(a, r.ReadUInt16());
                    return N(1);
                case Pide.Reglas:
                    {
                        int n = r.ReadByte();
                        if (n > Motor.MaxReglas)
                            return null;
                        var l = new List<Regla>();
                        while (n-- > 0)
                            l.Add(Regla.Leer(r));
                        a.Reglas.Clear();
                        a.Reglas.AddRange(l);
                        _sucio = true;
                        return N(1);
                    }
                case Pide.Pedido:
                    {
                        byte op = r.ReadByte(), i = r.ReadByte();
                        return N(M.Encargar(a, op, i, new Pedido { Da = r.ReadUInt16(), De = r.ReadUInt16(), N = r.ReadUInt16() })
                        ? 1
                        : 0);
                    }
                case Pide.Salida:
                    {
                        int k = r.ReadByte();
                        return N(M.Salida_(a, k, r.ReadUInt16()) ? 1 : 0);
                    }
                case Pide.Mejora:
                    return N(M.Mejorar(a) ? 1 : 0);
                case Pide.Reves:
                    return N(M.Invertir(a, r.ReadBoolean()));
                case Pide.Contenido:
                    return M.Contenido(a);
                case Pide.Linea:
                    return N(global::Ingenieria.Linea.Atender(a, r));
                case Pide.Todas: return M.Total(a);
                case Pide.Meter:
                    {
                        int id = r.ReadUInt16(), n = r.ReadUInt16();
                        return N(M.Meter(a, id, n));
                    }
                case Pide.Sacar:
                    {
                        bool s = r.ReadBoolean();
                        int id = r.ReadUInt16(), n = r.ReadUInt16();
                        return N(M.Sacar(a, s, id, n));
                    }
                case Pide.Cargar:
                    {
                        int id = r.ReadUInt16(), n = r.ReadUInt16();
                        return N(M.Cargar(a, id, n));
                    }
            }
        }
        catch (Exception ex) { RLog.Warning("[Inge] pedido: " + ex.Message); }
        return null;
    }

    internal static int Numero(byte[] b) => b == null || b.Length < 4 ? 0 : BitConverter.ToInt32(b, 0);

    // ---------- lo que les pasa a todos ----------
    internal static void Contar(Action<BinaryWriter> f)
    {
        var m = new MemoryStream();
        f(new BinaryWriter(m));
        var b = m.ToArray();
        Canal.Mando?.Contar(b);
        Suceso(b);
    }

    private static void Suceso(byte[] b)
    {
        try
        {
            var r = new BinaryReader(new MemoryStream(b));
            Vector3 V() => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            switch (r.ReadByte())
            {
                case 1:
                    {
                        byte que = r.ReadByte();
                        var p = V();
                        if (!Config.Avisos.Value || (p - LocalPlayer.Transform.position).sqrMagnitude > 14400)
                            break;
                        if (que < 3)
                        {
                            float t = Time.unscaledTime;
                            if (_oido.TryGetValue(que, out float h) && t < h)
                                break;
                            _oido[que] = t + 30f;
                        }
                        Avisar(que switch { 1 => T("La corriente no alcanza: algo se está quedando sin luz.", "Not enough power: something is going dark."), 2 => T("Un generador se quedó sin leña.", "A generator ran out of fuel."), _ => T("¡Alarma! Hay enemigos en la base.", "Alarm! There are enemies at the base.") }, 5f);
                        break;
                    }
                case 2: Chispa(V(), V()); break;
                case 3:
                    {
                        ulong quien = r.ReadUInt64();
                        int id = r.ReadUInt16(), n = r.ReadUInt16();
                        if (quien == Jugadores.MiId())
                            Dar(id, n);
                        break;
                    }
                case 4:
                    {
                        byte que = r.ReadByte();
                        var p = V();
                        Linea.Pasa(que, p, r.ReadUInt16());
                        break;
                    }
            }
        }
        catch (Exception ex) { RLog.Warning("[Inge] suceso: " + ex.Message); }
    }

    internal static void Avisar(string s, float d = 3.5f)
    {
        try
        {
            if (Comun.EnPantalla.Si)
                SonsTools.ShowMessage(s, d);
        }
        catch { }
    }

    private static readonly Dictionary<byte, float> _oido = new();   // varias redes cortas a la vez: un solo aviso
    private static readonly Dictionary<(byte, int), float> _dichos = new();

    private static void Aviso(byte que, int red, Aparato a)
    {
        float t = Time.unscaledTime;
        if (_dichos.TryGetValue((que, red), out float h) && t < h)
            return;
        _dichos[(que, red)] = t + 180f;
        Contar(w =>
        {
            w.Write((byte)1);
            w.Write(que);
            w.Write(a.X);
            w.Write(a.Y);
            w.Write(a.Z);
        });
    }

    private static readonly Dictionary<int, float> _falta = new();

    private static void Avisos(float t)
    {
        foreach (var r in M.Redes.Values)
        {
            if (!r.Falta || r.Pide < 1)
            {
                _falta.Remove(r.Id);
                continue;
            }
            if (!_falta.TryGetValue(r.Id, out float d))
                _falta[r.Id] = t;
            else if (t - d > 6f)
            {
                var a = M.L.FirstOrDefault(x => x.Red == r.Id);
                if (a != null)
                    Aviso(1, r.Id, a);
            }
        }
        foreach (var a in M.L)
            if (a.Tipo == Tipo.Generador && a.Como == Marcha.SinCombustible)
                Aviso(2, a.Num, a);
            else if (a.Tipo == Tipo.Sirena && a.Anda)
                Aviso(3, a.Red, a);
    }

    /// <summary>Lo recibe este jugador. Lo que no le quepa queda en el suelo.</summary>
    internal static void Dar(int id, int n)
    {
        try
        {
            int van = Carga.Dar(id, n);
            if (van >= n)
                return;
            var pf = ItemTools.GetPickupPrefab(id);
            if (pf == null)
                return;
            var y = LocalPlayer.Transform;
            for (int i = van; i < n && i < van + 30; i++)
            {
                var p = y.position + y.forward * (.9f + .05f * (i % 6)) + y.right * (i / 6 * .2f - .5f) + Vector3.up;
                if (BoltNetwork.isRunning && pf.GetComponent<BoltEntity>() != null)
                    BoltNetwork.Instantiate(pf.gameObject, p, Quaternion.identity);
                else
                    UnityEngine.Object.Instantiate(pf.gameObject, p, Quaternion.identity);
            }
        }
        catch (Exception ex)
        {
            RLog.Warning("[Inge] dar: " + ex.Message);
        }
    }

    // ---------- la bobina ----------
    internal static void Descarga(Vector3 p)
    {
        try
        {
            var l = Sons.Ai.Vail.VailActorManager.GetActiveActors();
            int n = 0;
            for (int i = l.Count - 1; i >= 0 && n < 3; i--)
            {
                var x = l[i];
                if (x == null || x.IsDead() || !Planta.EsEnemigo((int)x.TypeId))
                    continue;
                var q = x.Position() + Vector3.up;
                if ((q - p).sqrMagnitude > 64f)
                    continue;
                n++;
                x.DamageActor(18f, false);
                Contar(w =>
                {
                    w.Write((byte)2);
                    w.Write(p.x);
                    w.Write(p.y);
                    w.Write(p.z);
                    w.Write(q.x);
                    w.Write(q.y);
                    w.Write(q.z);
                });
            }
        }
        catch (Exception ex)
        {
            RLog.Warning("[Inge] bobina: " + ex.Message);
        }
    }

    private static readonly List<(GameObject G, float Hasta)> _chispas = new();

    private static void Chispa(Vector3 a, Vector3 b)
    {
        if ((a - LocalPlayer.Transform.position).sqrMagnitude > 6400)
            return;
        var g = new GameObject("IngenieriaChispa");
        for (int k = 0; k < 2; k++)
        {
            var c = new GameObject("l");
            c.transform.SetParent(g.transform, false);
            var l = c.AddComponent<LineRenderer>();
            l.sharedMaterial = Modelos.Brillo(new Color(.55f, .75f, 1f), 14f);
            l.startWidth = .045f;
            l.endWidth = .015f;
            l.positionCount = 9;
            l.useWorldSpace = true;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 9; i++)
            {
                var p = Vector3.Lerp(a, b, i / 8f);
                if (i is > 0 and < 8)
                    p += UnityEngine.Random.insideUnitSphere * .38f;
                l.SetPosition(i, p);
            }
        }
        _chispas.Add((g, Time.unscaledTime + .16f));
        Sonar("event:/SotF Events/player sounds/Weapons/stun Gun/StunGun Fire", a, .7f);
    }

    /// <summary>Un puñado de chispas cortas donde se pega algo. Duran un instante y no alumbran.</summary>
    internal static void Chispitas(Vector3 p, int n)
    {
        if ((p - LocalPlayer.Transform.position).sqrMagnitude > 1600)
            return;
        var g = new GameObject("IngenieriaChispitas");
        for (int k = 0; k < n; k++)
        {
            var c = new GameObject("l");
            c.transform.SetParent(g.transform, false);
            var l = c.AddComponent<LineRenderer>();
            l.sharedMaterial = Modelos.Brillo(new Color(.55f, .75f, 1f), 12f);
            l.startWidth = .014f;
            l.endWidth = .003f;
            l.positionCount = 2;
            l.useWorldSpace = true;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var d = UnityEngine.Random.onUnitSphere;
            d.y = Mathf.Abs(d.y) * 1.2f;
            l.SetPosition(0, p + d * .05f);
            l.SetPosition(1, p + d * UnityEngine.Random.Range(.16f, .42f));
        }
        _chispas.Add((g, Time.unscaledTime + .22f));
    }

    internal static void Sonar(string ev, Vector3 p, float v)
    {
        try
        {
            var s = FMOD_StudioSystem._instance;
            if (s == null || (p - LocalPlayer.Transform.position).sqrMagnitude > 3600)
                return;
            var i = s.PlayOneShot(ev, p, v, null);
            if (i.isValid())
                i.setVolume(v);
        }
        catch { }
    }

    private static void Sirenas()
    {
        Aparato m = null;
        var y = LocalPlayer.Transform.position;
        float d = Bocina.Alcance * Bocina.Alcance;
        foreach (var a in M.L)
            if (a.Tipo == Tipo.Sirena && a.Anda)
            {
                float x = (new Vector3(a.X, a.Y, a.Z) - y).sqrMagnitude;
                if (x < d)
                {
                    d = x;
                    m = a;
                }
            }
        if (m == null)
            Bocina.Calla();
        else
            Bocina.Suena("Ingenieria", new Vector3(m.X, m.Y + 2.7f, m.Z), Config.Volumen.Value);
    }

    // ---------- qué hay construido ----------
#if PRUEBA
    internal static bool Viejo;
#endif
    private static readonly Mudanza<Aparato> _van = new();

    private static void Mirar(float t)
    {
        if (Linea.Mudando) return;     // a media mudanza hay piezas en los dos sitios
        bool nuevos = false;
        foreach (var p in Puesta.Todas)
        {
            if (p == null || p.Tipo == Tipo.Nada || p.A != null && M.L.Contains(p.A))
                continue;
            var q = p.transform.position;
            p.A = M.En(p.Tipo, q.x, q.y, q.z);
            nuevos |= p.A == null;
        }
        var hay = new HashSet<ushort>();
        foreach (var p in Puesta.Todas) if (p != null && p.A != null) hay.Add(p.A.Num);
#if PRUEBA
        if (!Viejo)
#endif
            // lo que alguien levantó deja libre su sitio enseguida; si no, no se podría volver a pegar donde estaba
            if (t - _entro > 2f)
                foreach (var a in M.L)
                {
                    bool f = !hay.Contains(a.Num);
                    if (f == a.Fuera)
                        continue;
                    if (f)
                    {
                        bool cerca = false;
                        foreach (var g in Gente)
                            cerca |= (g - new Vector3(a.X, a.Y, a.Z)).sqrMagnitude < 400f;
                        if (!cerca)
                            continue;
                    }
                    a.Fuera = f;
                    if (f && Mando)
                    {
                        a.Red = 0;
                        a.Corriente = false;
                    }
                    M.Enlaces();
                }
        if (!Mando) return;
        for (int i = M.L.Count - 1; i >= 0; i--)
        {
            var a = M.L[i];
            if (hay.Contains(a.Num))
            {
                _van.Olvidar(a);
                continue;
            }
            var q = new Vector3(a.X, a.Y, a.Z);
            int cerca = -1;
            for (int k = 0; k < Gente.Count; k++)
                if ((Gente[k] - q).sqrMagnitude < 400f)
                    cerca = k;
            if (_van.Vence(a, Obra.Id(a.Tipo), t, cerca >= 0, cerca == 0 ? 3f : 20f))
                Repartir(M.Quitar(a), q);
        }
        if (!nuevos || t - _entro <= 1f) return;
        foreach (var p in Puesta.Todas)
        {
            if (p == null || p.Tipo == Tipo.Nada || p.A != null)
                continue;
            var q = p.transform.position;
            float g = p.transform.eulerAngles.y;
            p.A = _van.Llega(a => a.Tipo == p.Tipo);
            if (p.A != null)
            {
                M.Mudar(p.A, q.x, q.y, q.z, g);
                continue;
            }
            p.A = M.Poner(p.Tipo, q.x, q.y, q.z, g);
            if (p.A != null)
                Repetir.Lista(p.A);
            if (p.A == null && !_lleno)
            {
                _lleno = true;
                Avisar((Comun.Idioma.Chino
                ? $"最多 {Motor.MaxAparatos} 台设备：新的不会工作。"
                : T($"No caben más de {Motor.MaxAparatos} aparatos: los nuevos no funcionarán.", $"No more than {Motor.MaxAparatos} devices: new ones will not work.")), 6f);
            }
        }
    }

    private static bool _lleno;

    /// <summary>Lo que tenía adentro lo que se desarmó: a un almacén cercano; si no hay, a quien esté más cerca.</summary>
    private static void Repartir(List<(int Id, int N)> l, Vector3 p)
    {
        foreach (var (id, n0) in l)
        {
            int n = n0;
            foreach (var a in M.L.Where(a => a.EsAlmacen && (new Vector3(a.X, a.Y, a.Z) - p).sqrMagnitude < 2500f))
                n -= M.Meter(a, id, n);
            if (n <= 0)
                continue;
            ulong quien = Jugadores.MiId();
            float d = (LocalPlayer.Transform.position - p).sqrMagnitude;
            try
            {
                var t = BoltNetwork.isRunning ? PlayerTracker.Instance?.AllPlayerEntities : null;
                if (t != null)
                    for (int i = 0; i < t.Count; i++)
                    {
                        var e = t[i];
                        if (e == null || !e.isAttached || e.isOwner)
                            continue;
                        float x = (e.transform.position - p).sqrMagnitude;
                        if (x < d)
                        {
                            d = x;
                            quien = e.networkId.Packed;
                        }
                    }
            }
            catch { }
            Contar(w =>
            {
                w.Write((byte)3);
                w.Write(quien);
                w.Write((ushort)id);
                w.Write((ushort)n);
            });
        }
    }

    // ---------- el pulso ----------
    private static float _prox, _proxPublica, _proxVivo, _entro, _antes;
    private static bool _dicho;
    private static string _roto;
    internal static float Tarda;
    // el trabajo de cada medio segundo va repartido: una parte por cuadro, en orden, para que no se junte todo en uno
    private static int _fase;
    private static float _paso;

    private static void Turno(float t)
    {
        int f = _fase;
        _fase = f >= 5 ? 0 : f + 1;
        switch (f)
        {
            case 1:
                RedMod.Jugadores(Gente);
                Mirar(t);
                break;
            case 2:
                if (Mando)
                {
                    M.Pensar();
                    foreach (var a in M.L) if (a.EsRepisa) M.Muestra(a);
                }
                break;
            case 3: Estantes.Paso(M, t); break;
            case 4: Planta.Paso(M, Mando, Time.timeScale == 0 ? 0 : _paso); break;
            case 5:
                Sirenas();
                if (Mando)
                {
                    Avisos(t);
                    if (_sucio && t > _proxPublica)
                    {
                        _sucio = false;
                        _proxPublica = t + .5f;
                        Canal.Mando.Publicar(M.Bytes(false));
                    }
                    if (Canal.Mando.Invitados > 0 && t > _proxVivo)
                    {
                        _proxVivo = t + 1f;
                        foreach (var b in M.Vivo())
                            Canal.Mando.Rapido(b);
                    }
                }
                else
                    Vigilar(t);
                break;
        }
    }

    internal static void Paso()
    {
        if (!Activo || LocalPlayer.Transform == null) return;
        float t = Time.unscaledTime;
        try
        {
            Canal.Paso();
            Ventana.Paso(t);
            Linea.Paso(t);
            Retrato.Paso(t);
            Ruidos.Volumen = Config.Ruido.Value;
            Motor.Leña = Config.Leña.Value;
            Ventana.Oido(t);
            Ruidos.Paso(Time.unscaledDeltaTime);
            Puesta.Cuadro(Time.time);
            Camaras.Paso(t);
            for (int i = _chispas.Count - 1; i >= 0; i--)
                if (t > _chispas[i].Hasta)
                {
                    UnityEngine.Object.Destroy(_chispas[i].G);
                    _chispas.RemoveAt(i);
                }
            if (Mando && M.L.Count > 0 && Time.time - _antes >= .25f)
            {
                float dt = Mathf.Min(Time.time - _antes, 1f);
                _antes = Time.time;
                M.Mover(dt);
            }
            if (_fase > 0)
            {
                Turno(t);
                return;
            }
            if (t < _prox)
                return;
            _paso = Mathf.Clamp(t - _prox + .5f, .1f, 1.5f);
            _prox = t + .5f;
            if (Puesta.Todas.Count == 0 && M.L.Count == 0)
            {
                if (Hilos.Hay > 0)
                    Hilos.Olvidar();
                if (Mando)
                {
                    if (_sucio)
                    {
                        _sucio = false;
                        Canal.Mando.Publicar(M.Bytes(false));
                    }
                }
                else
                    Vigilar(t);
                return;
            }
            _fase = 1;
            Turno(t);
        }
        catch (Exception ex)
        {
            var s = ex.ToString();
            if (s != _roto)
            {
                _roto = s;
                RLog.Error("[Inge] " + s);
            }
        }
    }

    private static void Vigilar(float t)
    {
        var e = Canal.Eco;
        if (_dicho || e == null || e.Conectado || !e.OtraVersion && t - _entro < 45f)
            return;
        _dicho = true;
        Avisar(e.OtraVersion
        ? T("Quien aloja tiene otra versión de Ingeniería. Pónganse la misma.", "The host has a different version of Engineering. Use the same one.")
        : T("Quien aloja no tiene Ingeniería.", "The host does not have Engineering."), 8f);
    }
}
