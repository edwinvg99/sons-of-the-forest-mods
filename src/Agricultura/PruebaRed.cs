// SOLO PARA PRUEBAS (-p:Prueba=si). El huerto compartido dentro del juego: menús para alojar la partida de prueba, invitados simulados, y jugar yo como invitado.
#if PRUEBA
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using TheForest.Utils;
using UdpKit;
using UnityEngine;
namespace Agricultura;

internal static partial class Prueba
{
    private sealed class Sim
    {
        internal uint Con;
        internal Motor M = new();
        internal Invitado I;
        internal int Frutos, Semillas, Hechos, Tarde, Sin, Pedidos;
        internal double Entro, Listo = -1, Prox;
    }

    private static readonly List<Sim> _sim = new();
    private static readonly List<(double Cuando, uint Con, bool AlAnf, byte[] Crudo)> _cable = new();
    private static readonly System.Random _r = new(11);
    private static double _pierde, _demora, _actuaHasta, _simDesde;
    private static long _paq, _bytes, _malos, _perdidos, _mayor, _ticks;
    private static int _pasosSim, _dioAnf, _anfHechos;
    private static Action<Parcela, Que> _alCambiar;
    private static int _cosechasAnf;

    /// <summary>Lo que de verdad viajaría: el paquete del juego, con su encabezado. Aquí se pierde, se demora y se vuelve a leer con el lector de verdad.</summary>
    private static byte[] Crudo(byte[] b, uint con, bool alAnf)
    {
        var g = Captura;
        Captura = new();
        if (alAnf)
            Red.Evento.AlAnfitrion(b);
        else
            Red.Evento.A(con, b);
        var d = Captura[0];
        Captura = g;
        if (d.mal)
            _malos++;
        return d.datos;
    }

    private static UdpPacket Abrir(byte[] d)
    {
        var q = new UdpPacket((Il2CppStructArray<byte>)d);
        q.ReadUShort();
        if (q.ReadByte() == 0)
            q.ReadUInt();
        q.ReadInt();
        return q;
    }

    private static byte[] Datos(UdpPacket q)
    {
        int n = q.ReadUShort();
        var b = new byte[n];
        for (int i = 0; i < n; i++)
            b[i] = q.ReadByte();
        return b;
    }

    private static void Tira(byte[] crudo, uint con, bool alAnf)
    {
        _paq++;
        _bytes += crudo.Length;
        _mayor = Math.Max(_mayor, crudo.Length);
        if (_r.NextDouble() < _pierde)
        {
            _perdidos++;
            return;
        }
        _cable.Add((Time.unscaledTimeAsDouble + _demora * (.5 + _r.NextDouble()), con, alAnf, crudo));
        if (_r.NextDouble() < .03)
            _cable.Add((Time.unscaledTimeAsDouble + _demora * 3, con, alAnf, crudo));
    }

    private static Sim EntraSim(uint con)
    {
        var s = new Sim { Con = con, Entro = Time.unscaledTimeAsDouble };
        s.I = new Invitado(s.M, Huerto.Hora, Huerto.Tiempo, b => Tira(Crudo(b, con, true), con, true), new System.Random((int)con));
        _sim.Add(s);
        s.I.AlContar = (q, p, d) =>
        {
            if (q == 255)
                _resum++;
            else
                _cont++;
        };
        return s;
    }

    private static int _cont, _resum;
    private static bool Iguales(Parcela a, Parcela b) =>
        (a.Cosas ?? Array.Empty<byte>()).AsSpan().SequenceEqual(b.Cosas ?? Array.Empty<byte>());
    private static readonly Dictionary<Clase, int> _entro = new(), _salio = new(), _habia = new();
    private static uint _maq0, _secos0;
    private static int Hay(Clase c) =>
    Huerto.M.Parcelas.Where(p => p.Tipo == c).Sum(p => Motor.Dentro_(p));

    private static string Compara(Sim s)
    {
        string cual = "";
        int falta = 0, dif = 0;
        foreach (var p in Huerto.M.Parcelas)
        {
            var q = s.M.PorNum(p.Num);
            if (q == null)
            {
                falta++;
                continue;
            }
            if (q.X != p.X
            || q.Z != p.Z
            || q.Labrado != p.Labrado
            || q.Cultivo != p.Cultivo
            || q.Muerta != p.Muerta
            || Math.Abs(q.Avance - p.Avance) > .03
            || Math.Abs(q.Agua - p.Agua) > .05
            || q.Plaga != p.Plaga
            || q.Genes != p.Genes
            || q.Tipo != p.Tipo
            || Math.Abs(q.Nutri - p.Nutri) > .05
            || Math.Abs(q.Ph - p.Ph) > .06
            || q.Repite != p.Repite
            || !Iguales(q, p))
            {
                dif++;
                cual += $" [{p.Num} {p.Tipo} agua {p.Agua:F2}/{q.Agua:F2} etapa {p.Avance:F2}/{q.Avance:F2} cultivo {p.Cultivo}/{q.Cultivo} plaga {p.Plaga}/{q.Plaga} muerta {p.Muerta}/{q.Muerta} suelo {p.Nutri:F2}/{q.Nutri:F2} ph {p.Ph:F2}/{q.Ph:F2} repite {p.Repite}/{q.Repite} cosas {Iguales(q, p)}]";
            }
        }
        return falta == 0 && dif == 0 && s.M.Parcelas.Count == Huerto.M.Parcelas.Count
            ? "igual"
            : $"le faltan {falta}, distintas {dif}, tiene {s.M.Parcelas.Count}{cual}";
    }

    internal static void PasoRed()
    {
        if (_oculto != null)
            PasoInvitado();
        if (_sim.Count == 0 || !Huerto.Activo)
            return;
        long t0 = Stopwatch.GetTimestamp();
        double t = Time.unscaledTimeAsDouble;
        _pasosSim++;
        if (Captura.Count > 0)
        {
            var l = Captura;
            Captura = new();
            foreach (var c in l)
            {
                if (c.mal)
                    _malos++;
                Tira(c.datos, c.con, false);
            }
        }
        for (int i = 0; i < _cable.Count; i++)
        {
            var c = _cable[i];
            if (c.Cuando > t)
                continue;
            _cable.RemoveAt(i--);
            if (c.AlAnf)
                Red.Evento.Leer(Abrir(c.Crudo), c.Con, false);
            else
            {
                var s = _sim.FirstOrDefault(x => x.Con == c.Con);
                s?.I.Llego(Datos(Abrir(c.Crudo)));
            }
        }
        foreach (var s in _sim)
        {
            s.I.Paso(t);
            if (s.Listo < 0 && s.I.Conectado && s.M.Parcelas.Count >= Huerto.M.Parcelas.Count)
                s.Listo = t;
            if (t > _actuaHasta || !s.I.Conectado || t < s.Prox || s.M.Parcelas.Count == 0)
                continue;
            s.Prox = t + .15 + _r.NextDouble() * .4;
            var p = s.M.Parcelas.Where(x => x.Madura).OrderBy(x => x.Num).FirstOrDefault() ?? s.M.Parcelas[_r.Next(s.M.Parcelas.Count)];    // todos corren a la misma parcela madura
            if (_r.Next(3) == 0)
            {
                var ap = s.M.Parcelas.Where(x => x.Tipo != Clase.Bancal && (x.Almacena || _r.Next(3) == 0)).ToList();
                if (ap.Count > 0)
                    p = ap[_r.Next(ap.Count)];
            }
            byte dato = (byte)_r.Next(1, Motor.Fichas.Length + 1);
            int dado = _r.Next(10);
            Que q;
            byte cu = 0;
            ushort ge = 0;
            var cl = p.Tipo;
            if (p.Tipo == Clase.Compostera)
            {
                q = dado < 6 ? Que.Echar : Que.Sacar;
                dato = (byte)_r.Next(1, 6);
            }
            else if (p.Tipo == Clase.Control)
            {
                q = Que.Ajustar;
                dato = (byte)_r.Next(3);
            }
            else if (p.Tipo == Clase.Cosechadora)
            {
                q = Que.Ajustar;
                dato = (byte)_r.Next(2);
            }
            else if (p.Almacena)
            {
                q = dado < 6 ? Que.Meter : Que.Retirar;
                dato = (byte)_r.Next(1, 7);
                cu = (byte)_r.Next(1, 10);
                ge = p.Tipo == Clase.Semillero ? Genes.Limpios((ushort)(_r.Next(3) * 17)) : (ushort)0;
                if (q == Que.Retirar && p.Tipo == Clase.Secadero && dado > 7)
                    cu = 0;
            }
            else if (p.EsAparato && !p.Guarda)
                continue;
            else if (p.Guarda)
            {
                q = dado < 5 ? Que.Tomar : Que.Verter;
                dato = (byte)_r.Next(1, 9);
            }
            else if (p.Lista && !p.Muerta && p.Plaga == Plaga.Maleza)
                q = Que.Desyerbar;
            else if (p.Lista && !p.Muerta && p.Plaga != 0)
            {
                q = Que.Tratar;
                dato = (byte)p.Plaga;
            }
            else if (p.Lista && !p.Muerta && dado == 0)
            {
                q = Que.Abonar;
                dato = (byte)_r.Next(1, 4);
            }
            else
                q = !p.Lista ? Que.Labrar
                : p.Cultivo == 0 ? Que.Sembrar
                : p.Muerta ? Que.Limpiar
                : p.Madura ? Que.Cosechar
                : Que.Regar;
            if (q == Que.Regar && p.Agua > .9)
                continue;
            s.Pedidos++;
            s.I.Pedir(q, p.Num, dato, null, t, r =>
            {
                if (r == null)
                {
                    s.Sin++;
                    return;
                }
                if (!r.Value.Bien)
                {
                    s.Tarde++;
                    return;
                }
                s.Hechos++;
                _que[q] = _que.GetValueOrDefault(q) + 1;
                if (q == Que.Tomar)
                    _tomado += r.Value.Frutos;
                if (q == Que.Verter)
                    _vertido += r.Value.Frutos;
                if (q == Que.Sacar)
                    _sacado += r.Value.Frutos;
                int por = cl == Clase.Secadero && cu > 0 ? Motor.Porciones(cu) : 1;
                if (q == Que.Meter)
                    _entro[cl] = _entro.GetValueOrDefault(cl) + r.Value.Frutos * por;
                if (q == Que.Retirar)
                    _salio[cl] = _salio.GetValueOrDefault(cl) + r.Value.Frutos * por;
                if (q == Que.Cosechar)
                {
                    s.Frutos += r.Value.Frutos;
                    s.Semillas += r.Value.Semillas;
                }
            }, q == Que.Sembrar ? (ushort)_r.Next(4096)
            : q is Que.Meter or Que.Retirar ? Mensaje.Junta(cu, ge)
            : (ushort)0);
        }
        _ticks += Stopwatch.GetTimestamp() - t0;
    }

    // ---------- yo como invitado: el anfitrión queda escondido, con su propio huerto, y todo pasa por la red simulada ----------
    private static Anfitrion _oculto;
    private static Motor _suyo;
    private const uint Yo = 77;

    private static void PasoInvitado()
    {
        double t = Time.unscaledTimeAsDouble;
        if (Captura.Count > 0)
        {
            var l = Captura;
            Captura = new();
            foreach (var c in l)
                Tira(c.datos, Yo, true);
        }
        for (int i = 0; i < _cable.Count; i++)
        {
            var c = _cable[i];
            if (c.Cuando > t)
                continue;
            _cable.RemoveAt(i--);
            if (c.AlAnf)
                _oculto.Llego(Yo, Datos(Abrir(c.Crudo)), t);
            else
                Red.Evento.Leer(Abrir(c.Crudo), 0, true);
        }
        var h = Huerto.Hora();
        var k = Huerto.Tiempo();
        foreach (var p in _suyo.Parcelas)
            _suyo.Crecer(p, h, k);
        _oculto.Paso(t);
    }

    private static readonly Dictionary<Que, int> _que = new();
    private static int _tomado, _vertido, _sacado;
    private static double _agua0;
    private static GameObject _amigo, _enMano;

    private static bool OrdenRed(string l)
    {
        var a = l.Split(' ');
        switch (a[0])
        {
            case "botones":
                foreach (var b in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>())
                    Dice($"botón {b.name} '{string.Join(" | ", b.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(x => x.text?.Trim()))}'");
                return true;
            case "boton":
                {
                    string e = l[6..].Trim();
                    foreach (var b in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>())
                    {
                        string n = $"{b.name} '{string.Join(" | ", b.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(x => x.text?.Trim()))}'";
                        if (!Regex.IsMatch(n, e) || !b.interactable)
                            continue;
                        b.onClick.Invoke();
                        Dice("pulsado " + n);
                        return true;
                    }
                    Dice("no está: " + e);
                    return true;
                }
            case "ranura":
                {
                    var son = UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>().Where(b => b.name == "BlackBackground"
                    && b.transform.parent != null
                    && b.transform.parent.name.StartsWith("SavedSlot")
                    && b.transform.parent.GetComponentsInChildren<TMPro.TMP_Text>(true).Any(t => t.text != null
                    && t.text.Trim().Equals(a.Length > 1 ? "LOS 3 CERDITOS HUERTO" : "PRUEBA HUERTO", StringComparison.OrdinalIgnoreCase))).ToList();
                    Dice($"ranuras de prueba: {son.Count}");
                    if (son.Count == 1)
                        son[0].onClick.Invoke();
                    return true;
                }
            case "prefabs":
                {
                    var d = Bolt.PrefabDatabase._lookup;
                    int max = 0, n = 0;
                    foreach (var k in d.Keys)
                    {
                        n++;
                        if (k.Value < 21000 || k.Value > 21800)
                            max = Math.Max(max, k.Value);
                    }
                    Dice($"{n} cosas de red, el número más alto del juego es {max}");
                    foreach (var x in a.Skip(1))
                    {
                        var it = Sons.Items.Core.ItemDatabaseManager.ItemById(int.Parse(x));
                        var e = it._pickupPrefab.GetComponent<BoltEntity>();
                        var g = e == null ? null : Bolt.PrefabDatabase.Find(e.prefabId);
                        Dice($"  {x} {it.Name}: suelto {it._pickupPrefab.name} número {e?._prefabId} tipo {e?._serializerGuid} → el juego encuentra {g?.name}");
                    }
                    return true;
                }
            case "amigo":    // amigo <delante> : un muñeco de otro jugador frente a mí;  amigotiene <objeto> [manos]: se lo pone en la mano como lo haría la red
                {
                    var y = LocalPlayer.Transform;
                    if (_amigo != null)
                        UnityEngine.Object.Destroy(_amigo);
                    _amigo = UnityEngine.Object.Instantiate(Bolt.PrefabDatabase.Find(BoltPrefabs.PlayerNetwork), y.position + y.forward * F(a[1]), Quaternion.LookRotation(-y.forward));
                    _amigo.SetActive(true);
                    foreach (var b in _amigo.GetComponentsInChildren<Rigidbody>(true))
                        b.isKinematic = true;
                    foreach (var c in _amigo.GetComponentsInChildren<Collider>(true))
                        c.enabled = false;
                    Dice($"muñeco {_amigo.name}");
                    return true;
                }
            case "amigotiene":
                {
                    var cs = _amigo.GetComponentInChildren<Sons.Multiplayer.Client.CoopPlayerRemoteSetup>(true);
                    int id = int.Parse(a[1]);
                    if (a.Length > 2)
                        Red.Manos(cs._inventoryProps);
                    Dice($"sabe cómo sostener {id}: {cs.GetPropDefinitionForItem(id) != null}; el hacha {cs.GetPropDefinitionForItem(431) != null}; definiciones {cs._inventoryProps._propDefinitions.Count}");
                    var ip = cs._inventoryProps;
                    if (_enMano != null)
                        UnityEngine.Object.Destroy(_enMano);
                    _enMano = null;
                    var d = cs.GetPropDefinitionForItem(id);
                    if (d == null)
                        return true;
                    bool ok = ip.TryCreateHeldInstance(d, new Sons.Inventory.ItemInstance(id), out _enMano, new Il2CppSystem.Nullable<Sons.Items.Core.EquipmentSlot>(), true);
                    if (_enMano != null)
                        _enMano.SetActive(true);
                    var an = cs._playerAnimator;
                    foreach (var v in Sons.Items.Core.ItemDatabaseManager.ItemById(id)._equippedAnimVars)
                        an.SetBool(v.ToString(), true);
                    an.SetInteger("RightHandHeldItemId", id);
                    an.SetFloat("RightHandHeldItemIdFloat", id);
                    Dice($"  puesto {ok}: {_enMano?.name} en {_enMano?.transform.parent?.name}; variables {string.Join(",", Sons.Items.Core.ItemDatabaseManager.ItemById(id)._equippedAnimVars.Select(v => v.ToString()))}; piezas {string.Join(" ", _enMano?.GetComponentsInChildren<Renderer>().Select(r => r.name + ":" + r.sharedMaterial?.name + (r.enabled ? "" : "(apagada)")) ?? new string[0])}");
                    return true;
                }
            case "red":
                Dice($"red: anfitrión {BoltNetwork.isServer} invitado {BoltNetwork.isClient} corre {BoltNetwork.isRunning}; huerto activo {Huerto.Activo} anf {Huerto.Anf != null} inv {Huerto.Inv != null}; {Huerto.M.Parcelas.Count} parcelas; paquete registrado {Red.Evento.Id}");
                return true;
            case "simula":    // simula <invitados> <segundos jugando> <pierde %> <demora s>
                {
                    Captura = new();
                    _sim.Clear();
                    _cable.Clear();
                    foreach (var c in Huerto.Anf.Conocidos.ToList())
                        Huerto.Anf.SeFue(c);
                    _paq = _bytes = _malos = _perdidos = _mayor = _ticks = 0;
                    _pasosSim = 0;
                    _pierde = F(a[3]) / 100;
                    _demora = F(a[4]);
                    _simDesde = Time.unscaledTimeAsDouble;
                    _actuaHasta = _simDesde + F(a[2]);
                    _cosechasAnf = _dioAnf = _anfHechos = _tomado = _vertido = _sacado = 0;
                    _que.Clear();
                    _entro.Clear();
                    _salio.Clear();
                    foreach (var k in new[] { Clase.Silo, Clase.Secadero, Clase.Semillero })
                        _habia[k] = Hay(k);
                    _maq0 = Huerto.M.Libro.Maquina;
                    _secos0 = Huerto.M.Libro.Secos;
                    _agua0 = Huerto.M.Parcelas.Where(p => p.Tipo == Clase.Bidon).Sum(p => p.Agua) * Motor.Riegos;
                    _alCambiar ??= Huerto.Anf.AlCambiar;
                    Huerto.Anf.AlCambiar = (p, q) =>
                    {
                        if (q == Que.Cosechar)
                            _cosechasAnf++;
                        _alCambiar(p, q);
                    };
                    for (uint i = 0; i < int.Parse(a[1]); i++)
                        EntraSim(1000 + i);
                    Dice($"simulando {_sim.Count} invitados");
                    return true;
                }
            case "simentra":
                EntraSim(uint.Parse(a[1]));
                return true;
            case "simsale":
                {
                    uint c = uint.Parse(a[1]);
                    _sim.RemoveAll(s => s.Con == c);
                    Huerto.Anf.SeFue(c);
                    return true;
                }
            case "simdice":
                {
                    double d = Time.unscaledTimeAsDouble - _simDesde;
                    Dice($"red simulada: {d:F0} s, {_paq} paquetes ({_paq / d:F1}/s), {_bytes / d:F0} bytes/s entre todos, mayor {_mayor}, perdidos {_perdidos}, desbordados {_malos}; la simulación gasta {_ticks * 1e6 / Stopwatch.Frequency / Math.Max(1, _pasosSim):F0} µs por cuadro; cosechas {_cosechasAnf}; anfitrión ve {Huerto.Estado()}");
                    Dice($"  hecho: {string.Join(", ", _que.Select(k => k.Key + " " + k.Value))}; agua del bidón al empezar {_agua0:F2}, sacaron {_tomado}, echaron {_vertido}, queda {Huerto.M.Parcelas.Where(p => p.Tipo == Clase.Bidon).Sum(p => p.Agua) * Motor.Riegos:F2}; compost sacado {_sacado}");
                    foreach (var k in _habia.Keys)
                    {
                        int debe = _habia[k] + _entro.GetValueOrDefault(k) - _salio.GetValueOrDefault(k) + (k == Clase.Silo ? (int)(Huerto.M.Libro.Maquina - _maq0) : 0);
                        Dice($"  {k}: había {_habia[k]}, entró {_entro.GetValueOrDefault(k)}, salió {_salio.GetValueOrDefault(k)}, máquina {(k == Clase.Silo ? Huerto.M.Libro.Maquina - _maq0 : 0)}; debe haber {debe} y hay {Hay(k)} → {(debe == Hay(k) ? "cuadra" : "NO CUADRA")}");
                    }
                    Dice($"  Kelvin contado {_cont} veces, resúmenes {_resum}; {Kelvin.Estado()}");
                    foreach (var s in _sim)
                        Dice($"  invitado {s.Con}: listo en {(s.Listo < 0 ? "nunca" : (s.Listo - s.Entro).ToString("F1") + " s")}; pedidos {s.Pedidos} hechos {s.Hechos} otro se adelantó {s.Tarde} sin respuesta {s.Sin} esperando {s.I.Esperando}; frutos {s.Frutos} semillas {s.Semillas}; huerto {Compara(s)}");
                    return true;
                }
            case "simfin":
                _sim.Clear();
                _cable.Clear();
                if (Huerto.Anf != null)
                {
                    foreach (var c in Huerto.Anf.Conocidos.ToList())
                        Huerto.Anf.SeFue(c);
                    if (_alCambiar != null)
                        Huerto.Anf.AlCambiar = _alCambiar;
                }
                _alCambiar = null;
                _oculto = null;
                Captura = null;
                Dice("simulación terminada");
                return true;
            case "invitado":    // invitado <pierde %> <demora s>: desde ahora juego como invitado del huerto que había
                {
                    string g = Huerto.M.Guardar(Huerto.Hora(), Huerto.Tiempo());
                    _suyo = new Motor { Ritmo = Huerto.M.Ritmo, ConSed = Huerto.M.ConSed };
                    _suyo.Cargar(g, Huerto.Hora());
                    Captura = new();
                    _cable.Clear();
                    _pierde = F(a[1]) / 100;
                    _demora = F(a[2]);
                    _oculto = new Anfitrion(_suyo, Huerto.Hora, Huerto.Tiempo, (c, b) => Tira(Crudo(b, c, false), Yo, false), new System.Random(3));
                    Huerto.ComoInvitado();
                    Dice($"soy invitado; el anfitrión tiene {_suyo.Parcelas.Count} parcelas");
                    return true;
                }
            case "invdice":
                {
                    int falta = _suyo.Parcelas.Count(p =>
                    {
                        var q = Huerto.M.PorNum(p.Num);
                        return q == null
    || q.Labrado != p.Labrado
    || q.Cultivo != p.Cultivo
    || q.Muerta != p.Muerta
    || Math.Abs(q.Avance - p.Avance) > .03
    || Math.Abs(q.Agua - p.Agua) > .05
    || q.Plaga != p.Plaga
    || q.Genes != p.Genes
    || q.Tipo != p.Tipo
    || Math.Abs(q.Nutri - p.Nutri) > .05
    || q.Repite != p.Repite
    || !Iguales(q, p);
                    });
                    Dice($"como invitado: conectado {Huerto.Inv?.Conectado} esperando {Huerto.Inv?.Esperando}; veo {Huerto.M.Parcelas.Count} de {_suyo.Parcelas.Count}, distintas {falta}; lo que guardaría mi partida: '{Huerto.ParaGuardar()}'; {Huerto.Estado()}");
                    return true;
                }
            case "otro":
                {
                    var p = Huerto.Mirada;
                    if (p == null)
                    {
                        Dice("no miro ninguna");
                        return true;
                    }
                    var r = _oculto.Hacer((Que)byte.Parse(a[1]), p.Num, a.Length > 2 ? byte.Parse(a[2]) : (byte)0, null);
                    Dice($"otro jugador hizo {(Que)byte.Parse(a[1])}: {r.Bien}");
                    return true;
                }
        }
        return false;
    }
}
#endif
