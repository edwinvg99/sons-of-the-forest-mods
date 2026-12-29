// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Une las reglas con el juego: dónde se puede poner algo, dónde están los tableros, quién manda, guardar, avisar y dar los premios.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Comun;
using RedLoader;
using Sons.Atmosphere;
using Sons.Environment;
using Sons.Items.Core;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Expediciones;

public class DatosExpe { public string Estado, Tableros, Tropa; }
public class GuardadoExpe : ICustomSaveable<DatosExpe>
{
    public string Name =>
    "Expediciones";
    public bool IncludeInPlayerSave =>
    false;
    public DatosExpe Save() =>
    Expe.ParaGuardar();
    public void Load(DatosExpe d) =>
    Expe.Recibir(d);
}
internal sealed class MundoJuego : IMundo
{
    public double Hora() =>
        Expe.Hora();

    public int Jugadores()
    {
        RedMod.Jugadores(Expe.Gente);
        return Math.Max(1, Expe.Gente.Count);
    }

    public bool Item(int id)
    {
        try
        {
            return ItemDatabaseManager.ItemById(id) != null;
        }
        catch
        {
            return false;
        }
    }

    public (float X, float Z)? Tablero() => Expe.Tableros.Count == 0 ? null : (Expe.Tableros[0].x, Expe.Tableros[0].z);

    public bool Sirve(float x, float z)
    {
        foreach (var t in Expe.Tableros)
            if ((new Vector2(t.x, t.z) - new Vector2(x, z)).sqrMagnitude < 90f * 90f)
                return false;
        return Expe.Firme(x, z);
    }
}
internal static class Expe
{
    internal const byte Protocolo = 1;
    internal static Motor M;
    internal static bool Activo;
    internal static readonly List<Vector3> Gente = new(), Tableros = new();
    private static readonly GuardadoExpe _g = new();
    private static bool _registrado, _sucio;
    private static DatosExpe _porCargar;
    internal static readonly RedMod Red = new("Expediciones_Red");
    internal static bool Mando =>
    Red.Mando != null;
    private static List<(string Es, string En)> _nombres;
    internal static string Nombre(int i) =>
    i < _nombres.Count ? T(_nombres[i].Es, _nombres[i].En) : "";

    internal static double Hora()
    {
        var t = TimeOfDayHolder.GetTimeOfDay();
        return t.Days * 24.0 + t.Hours + t.Minutes / 60.0 + t.Seconds / 3600.0;
    }

    private static float N(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    private static List<Lugar> Sitios()
    {
        var l = new List<Lugar>();
        _nombres = new();
        using var r = new StreamReader(typeof(Expe).Assembly.GetManifestResourceStream("sitios"));
        for (string s; (s = r.ReadLine()) != null;)
        {
            var a = s.Split(';');
            if (a.Length < 9)
                continue;
            l.Add(new Lugar { Clase = byte.Parse(a[0]), X = N(a[1]), Y = N(a[2]), Z = N(a[3]), Nombre = a[4], Ex = N(a[6]), Ey = N(a[7]), Ez = N(a[8]) });
            _nombres.Add((a[4], a[5]));
        }
        return l;
    }

    // ---------- el terreno ----------
    private static int _agua;
    private static float _mar = float.NaN;

    internal static float Alto(float x, float z)
    {
        var t = Terrain.activeTerrain;
        return t == null ? 0 : t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y;
    }

    /// <summary>Suelo casi plano, sobre el mar y sin agua encima.</summary>
    internal static bool Firme(float x, float z)
    {
        var t = Terrain.activeTerrain;
        if (t == null)
            return false;
        var o = t.transform.position;
        var s = t.terrainData.size;
        float u = (x - o.x) / s.x, v = (z - o.z) / s.z;
        if (u < .02f || u > .98f || v < .02f || v > .98f)
            return false;
        if (float.IsNaN(_mar))
            try
            {
                _mar = Sons.Physics.WaterLevelSensor.GetOceanSeaLevel();
            }
            catch
            {
                _mar = 0;
            }
        float y = Alto(x, z);
        if (y < _mar + 2.5f || t.terrainData.GetSteepness(u, v) > 26f)
            return false;
        try
        {
            if (_agua == 0)
                _agua = LocalPlayer.WaterLevelSensor._waterLayerMask.value;
            if (Physics.Raycast(new Vector3(x, y + 40f, z), Vector3.down, 40.5f, _agua, QueryTriggerInteraction.Collide))
                return false;
        }
        catch { }
        return true;
    }

    private static readonly Dictionary<(float, float), Vector3> _donde = new();

    /// <summary>El sitio exacto de un punto. Cuando ya se está cerca, se busca un hueco sin piedras ni árboles alrededor; todos llegan al mismo.</summary>
    internal static Vector3 Donde(Punto p)
    {
        if (_donde.TryGetValue((p.X, p.Z), out var q))
            return q;
        var y = LocalPlayer.Transform;
        if (p.Fijo)
        {
            q = new Vector3(p.X, p.Y, p.Z);
            if (y == null || (y.position - q).sqrMagnitude > 60f * 60f)
                return q;
            if (!Physics.Raycast(q + Vector3.up * .8f, Vector3.down, out var s, 4f, ~LayerMask.GetMask("Player", "LocalPlayer", "Ignore Raycast", "Water"), QueryTriggerInteraction.Ignore))
                return q;
            return _donde[(p.X, p.Z)] = s.point;
        }
        q = new Vector3(p.X, Alto(p.X, p.Z), p.Z);
        if (y == null || (y.position - q).sqrMagnitude > 110f * 110f)
            return q;
        int k = ~(LayerMask.GetMask("Terrain", "Player", "LocalPlayer", "Ignore Raycast", "Water") | _agua);
        for (int i = 0; i < 60; i++)
        {
            float a = i * 2.4f, r = .75f * Mathf.Sqrt(i);
            var c = new Vector3(p.X + Mathf.Cos(a) * r, 0, p.Z + Mathf.Sin(a) * r);
            c.y = Alto(c.x, c.z);
            if (Physics.CheckCapsule(c + Vector3.up * 1.0f, c + Vector3.up * 2.2f, .75f, k, QueryTriggerInteraction.Ignore))
                continue;
            if (Physics.Raycast(c + Vector3.up * 6f, Vector3.down, out var h, 5.7f, k, QueryTriggerInteraction.Ignore)
            && h.point.y > c.y + .3f)
                continue;
            q = c;
            break;
        }
        return _donde[(p.X, p.Z)] = q;
    }

    /// <summary>El piso de una cueva solo existe cuando ya cargó: antes no se pone nada, para que no quede en el aire.</summary>
    internal static bool Listo(Punto p) => !p.Fijo || _donde.ContainsKey((p.X, p.Z));

    internal static bool Hostil(Vector3 p, float r)
    {
        try
        {
            var l = Sons.Ai.Vail.VailActorManager.GetActiveActors();
            if (l == null)
                return false;
            for (int i = 0; i < l.Count; i++)
            {
                var a = l[i];
                if (a == null || a.IsDead() || !Tropas.EsEnemigo((int)a.TypeId))
                    continue;
                if ((a.Position() - p).sqrMagnitude < r * r)
                    return true;
            }
        }
        catch { }
        return false;
    }

    // ---------- entrar, salir, guardar ----------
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
        Activo = false;
        Ventana.Cerrar();
        Vista.Olvidar();
        Tropas.Olvidar();
        Talentos.Olvidar();
        Ecos.Olvidar();
        Red.Cerrar();
        Tableros.Clear();
        _solo.Clear();
        _donde.Clear();
        _porCargar = null;
        _sucio = false;
        M?.Vaciar();
        if (_registrado)
        {
            SonsSaveTools.Unregister(_g);
            _registrado = false;
        }
    }

    internal static void Recibir(DatosExpe d) => _porCargar = d;

    internal static DatosExpe ParaGuardar() =>
        Activo && Mando
        ? new DatosExpe { Estado = Convert.ToBase64String(M.Bytes()), Tableros = string.Join(";", Tableros.Select(t => FormattableString.Invariant($"{t.x:F2},{t.y:F2},{t.z:F2}"))), Tropa = Tropas.Lista() }
        : _porCargar ?? new DatosExpe { Estado = "", Tableros = "" };

    internal static void Empezar()
    {
        if (!_registrado || Activo)
            return;
        M ??= new Motor(new MundoJuego(), Sitios(), new System.Random());
        M.Vaciar();
        M.Avisa = Paso_;
        M.Premia = Premiar;
        M.Cambio = () => _sucio = true;
        string como = "nueva";
        if (RedMod.Invitado)
        {
            Red.Eco = new Eco(Protocolo, Red.AlAnfitrion) { AlCambiar = Llego, AlSuceder = Suceso_ };
            como = "invitado";
        }
        else
        {
            Red.Mando = new Mando(Protocolo, Red.A)
            {
                AlPedir = (c, b) =>
                {
                    var r = new BinaryReader(new MemoryStream(b));
                    var q = (Pide)r.ReadByte();
                    ushort n = r.ReadUInt16();
                    int x = r.ReadInt32(), y = r.ReadInt32();
                    var s = M.Hacer(q, n, x, y);
                    return s == null ? null : BitConverter.GetBytes(s.Value);
                }
            };
            _sucio = true;
            var d = _porCargar;
            if (d != null && !string.IsNullOrEmpty(d.Estado))
                try
                {
                    como = M.Leer(Convert.FromBase64String(d.Estado)) ? "cargada" : "no entendida";
                    if (!string.IsNullOrEmpty(d.Tableros))
                        foreach (var t in d.Tableros.Split(';'))
                        {
                            var a = t.Split(',');
                            Tableros.Add(new Vector3(N(a[0]), N(a[1]), N(a[2])));
                        }
                }
                catch (Exception ex)
                {
                    RLog.Warning("[Expe] cargar: " + ex.Message);
                }
        }
        if (Mando && _porCargar != null)
            Tropas.Limpiar(_porCargar.Tropa);
        _porCargar = null;
        Activo = true;
        _entro = Time.unscaledTime;
        _dicho = false;
        RLog.Msg($"[Expe] partida {como}: rango {M.Rango}, {M.Activas.Count} activas, {Tableros.Count} tableros");
    }

    // ---------- lo que se comparte ----------
    internal static byte[] Estado() => Todo();

    private static byte[] Todo()
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)Tableros.Count);
        foreach (var t in Tableros)
        {
            w.Write(t.x);
            w.Write(t.y);
            w.Write(t.z);
        }
        w.Write(M.Bytes());
        return m.ToArray();
    }

    private static void Llego(byte[] b)
    {
        try
        {
            var r = new BinaryReader(new MemoryStream(b));
            int n = r.ReadByte();
            Tableros.Clear();
            for (; n > 0; n--)
                Tableros.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
            if (!M.Leer(r.ReadBytes(b.Length)))
                RLog.Warning("[Expe] no entendí el estado");
        }
        catch (Exception ex)
        {
            RLog.Warning("[Expe] estado: " + ex.Message);
        }
    }

    /// <summary>Pide algo al anfitrión, o lo hace si soy yo. La respuesta llega una sola vez; null es que no se pudo.</summary>
    internal static void Pedir(Pide q, ushort num, int a, int b, Action<int?> fin)
    {
        if (Mando)
        {
            var s = M.Hacer(q, num, a, b);
            fin?.Invoke(s);
            return;
        }
        if (Red.Eco == null || !Red.Eco.Conectado)
        {
            fin?.Invoke(null);
            return;
        }
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)q);
        w.Write(num);
        w.Write(a);
        w.Write(b);
        Red.Eco.Pedir(m.ToArray(), Time.unscaledTimeAsDouble, r => fin?.Invoke(r == null || r.Length < 4 ? null : BitConverter.ToInt32(r, 0)));
    }

    private static void Paso_(Suceso s, Encargo e, int d)
    {
        if (s == Suceso.Emboscada)
        {
            Tropas.Emboscar(e);
        }
        if (s is Suceso.Fallo or Suceso.Dejado or Suceso.Completo)
            Tropas.Soltar(e.Num, s == Suceso.Completo);
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)1);
        w.Write((byte)s);
        w.Write((byte)(e?.Tipo ?? 0));
        w.Write(e?.Capitulo ?? 0);
        w.Write(d);
        var b = m.ToArray();
        Red.Mando?.Contar(b);
        Suceso_(b);
    }

    /// <summary>Dónde están los últimos de una pelea, para señalarlos a todos. Viaja como un suceso que las versiones de antes no conocen y dejan pasar.</summary>
    internal static void Rastrear(ushort num, List<Vector3> l)
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)1);
        w.Write((byte)200);
        w.Write((byte)0);
        w.Write((byte)0);
        w.Write((int)num);
        int n = Math.Min(6, l.Count);
        w.Write((byte)n);
        for (int i = 0; i < n; i++)
        {
            w.Write(l[i].x);
            w.Write(l[i].y);
            w.Write(l[i].z);
        }
        var b = m.ToArray();
        Red.Mando?.Contar(b);
        Suceso_(b);
    }

    internal static readonly List<Vector3> Rastro = new();
    private static int _rastroDe;
    private static float _rastroHasta;
    internal static bool HayRastro(ushort num) =>
    _rastroDe == num && Time.unscaledTime < _rastroHasta;

    private static void Premiar(Encargo e, List<Cosita> l)
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)2);
        w.Write((byte)l.Count);
        foreach (var c in l)
        {
            w.Write(c.Id);
            w.Write(c.N);
        }
        var b = m.ToArray();
        Red.Mando?.Contar(b);
        Suceso_(b);
    }

    private static void Suceso_(byte[] b)
    {
        try
        {
            var r = new BinaryReader(new MemoryStream(b));
            if (r.ReadByte() == 2)
            {
                var l = new List<Cosita>();
                for (int n = r.ReadByte(); n > 0; n--)
                    l.Add(new Cosita(r.ReadUInt16(), r.ReadByte()));
                foreach (var c in l)
                    Dar(c.Id, c.N);
                Vista.Premio(l);
                return;
            }
            var s = (Suceso)r.ReadByte();
            var t = (Tipo)r.ReadByte();
            byte cap = r.ReadByte();
            int d = r.ReadInt32();
            if ((byte)s == 200)
            {
                Rastro.Clear();
                for (int n = r.ReadByte(); n > 0; n--)
                    Rastro.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                _rastroDe = d;
                _rastroHasta = Time.unscaledTime + 2.5f;
                return;
            }
            string q = t == 0 ? "" : Textos.Titulo(t, cap);
            Ecos.Suceso_(s);
            switch (s)
            {
                case Suceso.Aceptado:
                    Vista.Cartel(q, T("Encargo aceptado", "Contract accepted"));
                    break;
                case Suceso.Dejado:
                    Avisar((Comun.Idioma.Chino ? $"已放弃“{q}”。" : T($"Dejaron «{q}».", $"“{q}” was abandoned.")));
                    break;
                case Suceso.Fallo:
                    Vista.Cartel(q, T("Encargo perdido", "Contract failed"), true);
                    break;
                case Suceso.Completo:
                    Vista.Cartel(q, (Comun.Idioma.Chino
                    ? $"委托完成 · +{d} 代币"
                    : T($"Encargo cumplido · +{d} fichas", $"Contract complete · +{d} tokens")));
                    break;
                case Suceso.Rango:
                    Vista.Cartel((Comun.Idioma.Chino
                    ? $"{d} 级：{Textos.Rango(d)}"
                    : T($"Rango {d}: {Textos.Rango(d)}", $"Rank {d}: {Textos.Rango(d)}")), T("El grupo subió de rango", "The group ranked up"));
                    break;
                case Suceso.Oleada:
                    Avisar((Comun.Idioma.Chino ? $"第 {d} 波已守住。" : T($"Aguantaron la oleada {d}.", $"Wave {d} held.")));
                    break;
                case Suceso.Talento:
                    Avisar((Comun.Idioma.Chino
                    ? $"队伍提升了一项天赋：{Textos.Talento(d)}。"
                    : T($"El grupo mejoró un talento: {Textos.Talento(d)}.", $"The group improved a talent: {Textos.Talento(d)}.")));
                    break;
                case Suceso.Emboscada:
                    Avisar(T("Algo los siguió hasta aquí. ¡Cuidado!", "Something followed you here. Watch out!"), 5f);
                    break;
            }
        }
        catch (Exception ex) { RLog.Warning("[Expe] suceso: " + ex.Message); }
    }

    internal static void Dar(int id, int n)
    {
        try
        {
            var inv = LocalPlayer.Inventory;
            int van = 0;
            while (van < n && inv.AddItem(id, 1, true, false, null))
                van++;
            if (van >= n)
                return;
            var pf = ItemTools.GetPickupPrefab(id);
            if (pf == null)
                return;
            var y = LocalPlayer.Transform;
            for (int i = van; i < n && i < van + 6; i++)
            {
                if (BoltNetwork.isRunning && pf.GetComponent<BoltEntity>() != null)
                    BoltNetwork.Instantiate(pf.gameObject, y.position + y.forward * (.8f + .1f * i) + Vector3.up, Quaternion.identity);
                else
                    UnityEngine.Object.Instantiate(pf.gameObject, y.position + y.forward * (.8f + .1f * i) + Vector3.up, Quaternion.identity);
            }
        }
        catch (Exception ex) { RLog.Warning($"[Expe] dar {id}: {ex.Message}"); }
    }

    private static float _proxAviso;

    internal static void Avisar(string s, float d = 3.5f)
    {
        try
        {
            if (Comun.EnPantalla.Si)
                SonsTools.ShowMessage(s, d);
        }
        catch { }
    }

    // ---------- los tableros ----------
    private static readonly Dictionary<int, float> _solo = new();

    /// <summary>Se anota cada tablero construido. Que no esté puede ser solo que no ha cargado: se olvida si pasa un rato con alguien al lado y sigue sin haber nada.</summary>
    private static void Construidos(float t)
    {
        foreach (var o in Tablero.Todos)
        {
            if (o == null)
                continue;
            var p = o.transform.position;
            if (!Tableros.Any(q => (q - p).sqrMagnitude < 1f) && Tableros.Count < 8)
            {
                Tableros.Add(p);
                _sucio = true;
            }
        }
        var y = LocalPlayer.Transform;
        if (y == null)
            return;
        for (int i = Tableros.Count - 1; i >= 0; i--)
        {
            var p = Tableros[i];
            int k = p.GetHashCode();
            if ((p - y.position).sqrMagnitude > 20f * 20f
            || Tablero.Todos.Any(o => o != null && (o.transform.position - p).sqrMagnitude < 1f))
            {
                _solo.Remove(k);
                continue;
            }
            if (!_solo.TryGetValue(k, out float d))
                _solo[k] = t;
            else if (t - d > 25f)
            {
                Tableros.RemoveAt(i);
                _solo.Remove(k);
                _sucio = true;
            }
        }
    }

    internal static bool JuntoAlTablero(float r = 6f)
    {
        var y = LocalPlayer.Transform;
        if (y == null)
            return false;
        foreach (var t in Tableros)
            if ((t - y.position).sqrMagnitude < r * r)
                return true;
        return false;
    }

    // ---------- el pulso ----------
    private static float _proxTurno, _proxSegundo, _proxPublica, _antes, _entro;
    private static bool _dicho;
    private static string _roto;

    internal static void Paso()
    {
        if (!Activo || LocalPlayer.Transform == null)
            return;
        float t = Time.unscaledTime;
        Red.Paso();
        Ventana.Paso();
        Vista.Paso(t);
        Ecos.Paso(t);
        if (t < _proxTurno) return;
        _proxTurno = t + .2f;
        try
        {
            Vista.Turno(t);
            if (Mando)
                Tropas.Paso(t);
            if (t < _proxSegundo)
            {
                Publica(t);
                return;
            }
            float dt = Mathf.Min(5f, t - _antes);
            _antes = t;
            _proxSegundo = t + 1f;
            Talentos.Paso();
            if (Mando)
            {
                M.CuantasOfertas = (byte)Config.Ofertas.Value;
                M.ConEnemigos = Config.Enemigos.Value && Tropas.SeSuelen();
                Construidos(t);
                if (Tableros.Count > 0)
                    M.Paso(Time.timeScale > 0 ? dt : 0);
                Publica(t);
            }
            else
            {
                foreach (var e in M.Activas)
                    if (e.Quedan > 0)
                        e.Quedan = Mathf.Max(.1f, e.Quedan - dt);
                Vigilar(t);
            }
        }
        catch (Exception ex)
        {
            var s = ex.ToString();
            if (s != _roto)
            {
                _roto = s;
                RLog.Error("[Expe] " + s);
            }
        }
    }

    private static void Publica(float t)
    {
        if (!_sucio || t < _proxPublica)
            return;
        _sucio = false;
        _proxPublica = t + .4f;
        if (Red.Mando.Invitados > 0 || true)
            Red.Mando.Publicar(Todo());
    }

    private static void Vigilar(float t)
    {
        var e = Red.Eco;
        if (_dicho || e == null || e.Conectado || !e.OtraVersion && t - _entro < 45f)
            return;
        _dicho = true;
        Avisar(e.OtraVersion
        ? T("Quien aloja tiene otra versión de Expediciones. Pónganse la misma.", "The host has a different version of Expeditions. Use the same one.")
        : T("Quien aloja no tiene Expediciones: aquí no hay encargos.", "The host does not have Expeditions: there are no contracts here."), 8f);
    }
}
