// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Carga pesada: el caballo jala hasta tres trineos de troncos del propio juego, uno detrás de otro.
// Los trineos siguen siendo los del juego (carga, guardado, Kelvin): aquí solo se decide dónde van mientras están enganchados.
// El dueño del caballo calcula el movimiento; los demás reciben la posición de cada trineo con la del caballo (Red.cs).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using Sons.Gameplay;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using static Comun.Idioma;

namespace RideableHorse;

/// <summary>Lo que viaja por la red de cada trineo: cuál es y dónde va respecto al caballo.</summary>
internal struct DatoTrineo { public ulong Id; public Vector3 Rel; public float Yaw, Pitch, Roll; }

/// <summary>Un trineo enganchado.</summary>
internal class Tiro
{
    internal LogSledController C;
    internal Transform T;
    internal Rigidbody Rb;
    internal ulong Id;
    internal Vector3 Pos;
    internal float Yaw, Pitch, Roll, Largo, Vel, ProxSuelo, Atorado;
    internal Vector3 Rel;
    internal bool Nuevo = true;
    private bool _kin, _rompe;
    private RigidbodyInterpolation _interp;
    private readonly List<GameObject> _troncos = new();
    internal readonly Lazo[] Lazos = { new(), new(), new(), new() };
    internal Transform Barra;
    internal bool Vivo => C != null && T != null && T.gameObject.activeInHierarchy;
    internal Quaternion Rot => Quaternion.Euler(Pitch, Yaw, Roll);

    internal Tiro(LogSledController c)
    {
        C = c;
        T = c.transform;
        Rb = c._rigidbody;
        Id = Convoy.IdDe(c);
        Pos = T.position;
        var e = T.eulerAngles;
        Yaw = e.y;
        Pitch = Mathf.DeltaAngle(0f, e.x);
        Roll = Mathf.DeltaAngle(0f, e.z);
        if (Mathf.Abs(Pitch) > 60f)
            Pitch = 0f;
        if (Mathf.Abs(Roll) > 60f)
            Roll = 0f;      // estaba volcado: se endereza
        _kin = Rb.isKinematic;
        _interp = Rb.interpolation;
        Rb.interpolation = RigidbodyInterpolation.None;
        Rb.isKinematic = true;
        c.SetMainInteraction(false);
        c._screwStructure?.SetIgnoreTranslationConstraint(true);
        // los troncos cargados pasan a la capa del propio trineo: si no, el caballo y el trineo de atrás chocarían con ellos
        var g = c._logsLayoutItemGroup;
        if (g != null)
            for (int i = 0; i < g.transform.childCount; i++)
            {
                var h = g.transform.GetChild(i).gameObject;
                if (h.layer == 0)
                {
                    h.layer = Convoy.CapaTroncos;
                    _troncos.Add(h);
                }
            }
    }

    internal void Poner()
    {
        if (!Rb.isKinematic) Rb.isKinematic = true;
        T.SetPositionAndRotation(Pos, Rot);
    }

    internal void Ver(bool si)
    {
        foreach (var l in Lazos)
            l.Ver(si);
        if (Barra != null)
            Barra.gameObject.SetActive(si);
    }

    internal void Romper(bool si)
    {
        if (_rompe == si) return;
        _rompe = si;
        C.SetBushBreakerActive(si);
    }

    internal void Soltar()
    {
        foreach (var l in Lazos) l.Quitar();
        if (Barra != null) UnityEngine.Object.Destroy(Barra.gameObject);
        if (C == null || T == null) return;
        foreach (var h in _troncos) if (h != null) h.layer = 0;
        Romper(false);
        C._screwStructure?.SetIgnoreTranslationConstraint(false);
        C.SetMainInteraction(true);
        Rb.interpolation = _interp;
        Rb.isKinematic = _kin;
        if (!Rb.isKinematic)
        {
            Rb.velocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Rb.WakeUp();
        }
    }
}

/// <summary>La fila de trineos de un caballo (el mío o el de otro jugador).</summary>
internal class Convoy
{
    internal const int Max = 3, CapaTrineo = 16, CapaTroncos = 17;
    private const float Cola = 1.25f, Atras = 1.5f, Primero = 2.85f, Siguiente = 2.95f, MedioLargo = 1.1f, MedioAncho = 0.72f;
    internal static readonly HashSet<IntPtr> Ocupados = new();      // para que dos caballos no jalen el mismo
    internal readonly List<Tiro> L = new();
    private Caballo _cab;
    private float _proxBusca;
    internal bool Vestido =>
    _cab != null;
    private FMOD.Studio.EventInstance _arrastre;
    private bool _suena;

    internal static ulong IdDe(LogSledController c)
    {
        try
        {
            var e = c.GetBoltEntity();
            return e != null && e.isAttached ? e.networkId.Packed : 0;
        }
        catch
        {
            return 0;
        }
    }

    internal static LogSledController Buscar(ulong id)
    {
#if PRUEBA
        if (Falsos.TryGetValue(id, out var f)) return f;
#endif
        try
        {
            var e = BoltNetwork.FindEntity(new Bolt.NetworkId { Packed = id });
            return e != null ? e.GetComponentInChildren<LogSledController>(true) : null;
        }
        catch
        {
            return null;
        }
    }
#if PRUEBA
    internal static readonly Dictionary<ulong, LogSledController> Falsos = new();
#endif

    /// <summary>0 vacío, 1 lleno, sumado entre todos.</summary>
    internal float Carga
    {
        get
        {
            float s = 0f;
            foreach (var t in L)
                if (t.Vivo)
                    s += Mathf.Clamp01(t.C.GetStorageFullFactor());
            return s;
        }
    }

    internal int Troncos
    {
        get
        {
            int n = 0;
            foreach (var t in L)
                if (t.Vivo && t.C._logsLayoutItemGroup != null)
                    n += t.C._logsLayoutItemGroup.GetCurrentCount();
            return n;
        }
    }

    private static Vector3 Gancho(Vector3 caballo, float yaw) =>
        caballo - Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * Cola;
    /// <summary>De dónde se amarraría el próximo.</summary>
    internal Vector3 Punta(Vector3 caballo, float yaw) =>
        L.Count == 0 ? Gancho(caballo, yaw) : L[^1].Pos - L[^1].Rot * Vector3.forward * Atras;

    internal Tiro Enganchar(LogSledController c, Vector3 caballo, float yaw)
    {
        Vector3 h = Punta(caballo, yaw);
        var t = new Tiro(c);
        t.Largo = Mathf.Max(L.Count == 0 ? Primero : Siguiente, Montura.Plano(h - t.Pos).magnitude);
        L.Add(t);
        Ocupados.Add(c.Pointer);
        return t;
    }

    internal void Soltar(int i)
    {
        var t = L[i];
        L.RemoveAt(i);
        if (t.C != null)
            Ocupados.Remove(t.C.Pointer);
        try
        {
            t.Soltar();
        }
        catch (Exception ex)
        {
            RLog.Warning("[RideableHorse] release sled: " + ex.Message);
        }
    }

    internal void SoltarTodos()
    {
        for (int i = L.Count - 1; i >= 0; i--)
            Soltar(i);
        if (Ocupados.Count > 0)
            Ocupados.RemoveWhere(p => p == IntPtr.Zero);
        Callar();
        Arnes(null, false);
    }

    /// <summary>Se desarmó, se quemó o se lo llevaron: ese y los que iban detrás quedan sueltos.</summary>
    internal bool Revisar()
    {
        for (int i = 0; i < L.Count; i++)
            if (!L[i].Vivo)
            {
                for (int k = L.Count - 1; k >= i; k--)
                    Soltar(k);
                return true;
            }
        return false;
    }

    // ------------------------------------------------------------ el dueño lo mueve
    internal void Mover(Vector3 caballo, float yaw, int mascara, float dt)
    {
        Vector3 h = Gancho(caballo, yaw);
        for (int i = 0; i < L.Count; i++)
        {
            var t = L[i];
            float largo = i == 0 ? Primero : Siguiente;
            t.Largo = Mathf.MoveTowards(t.Largo, largo, 2.2f * dt);
            Vector3 d = Montura.Plano(h - t.Pos);
            float dist = d.magnitude;
            Vector3 dir = dist > 0.01f ? d / dist : t.Rot * Vector3.forward, paso = Vector3.zero;
            if (dist > t.Largo)
                paso = dir * (dist - t.Largo);
            else if (dist < largo * 0.8f)
                paso = -dir * (largo * 0.8f - dist);      // jalado, o empujado si el caballo retrocede
            float mide = paso.magnitude;
            bool movio = mide > 0.0004f;
            if (movio)
            {
                // un árbol o una pared: lo rodea resbalando. Si queda muy atrás, pasa: nunca se atasca
                Vector3 p = paso / mide, frente = t.Pos + Vector3.up * 0.75f + Quaternion.Euler(0f, t.Yaw, 0f) * Vector3.forward * (Vector3.Dot(p, dir) > 0f ? 0.75f : -0.9f);
                if (dist < t.Largo + 1.4f
                    && Physics.SphereCast(frente, 0.5f, p, out RaycastHit c, mide + 0.25f, mascara, QueryTriggerInteraction.Ignore)
                    && c.normal.y < 0.55f)
                {
                    Vector3 n = Montura.Plano(c.normal).normalized, lado = Vector3.ProjectOnPlane(paso, n);
                    if (lado.magnitude < mide * 0.35f)
                        lado = Vector3.Cross(Vector3.up, n) * (Vector3.Dot(Vector3.Cross(Vector3.up, n), dir) >= 0f ? mide : -mide) * 0.6f;
                    paso = Montura.Plano(lado);
                    t.Atorado += dt;
                }
                else t.Atorado = Mathf.Max(0f, t.Atorado - dt);
                if (paso.magnitude > 30f * dt && t.Largo <= largo + 0.01f && paso.magnitude < 6f)
                    paso = paso.normalized * 30f * dt;
                t.Pos += paso;
                d = Montura.Plano(h - t.Pos);
                if (d.sqrMagnitude > 0.01f) dir = d.normalized;
            }
            t.Vel = Mathf.Lerp(t.Vel, paso.magnitude / dt, 1f - Mathf.Exp(-8f * dt));
            float meta = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, giro = Mathf.DeltaAngle(t.Yaw, meta);
            if (movio && Mathf.Abs(giro) > 0.05f)
            {
                t.Yaw += Mathf.Clamp(giro * (1f - Mathf.Exp(-9f * dt)), -200f * dt, 200f * dt);
            }
            else movio = false;
            movio |= t.Vel > 0.02f;
            if (movio || Time.time > t.ProxSuelo)
            {
                bool quieto = Asentar(t, mascara, dt);
                t.ProxSuelo = quieto && !movio ? Time.time + 0.5f : 0f;
                t.Poner();
            }
            t.Romper(t.Vel > 1.5f);
            h = t.Pos - t.Rot * Vector3.forward * Atras;
        }
        Sonar();
    }

    /// <summary>Se apoya en el terreno con sus cuatro esquinas.</summary>
    private static bool Asentar(Tiro t, int mascara, float dt)
    {
        Quaternion g = Quaternion.Euler(0f, t.Yaw, 0f);
        float[] a = _alt;
        int n = 0;
        float suma = 0f;
        for (int k = 0; k < 4; k++)
        {
            Vector3 q = t.Pos + g * new Vector3((k & 1) == 0 ? -MedioAncho : MedioAncho, 0f, k < 2 ? MedioLargo : -MedioLargo);
            if (Physics.Raycast(q + Vector3.up * 1f, Vector3.down, out RaycastHit h, 9f, mascara, QueryTriggerInteraction.Ignore))
            {
                a[k] = h.point.y;
                suma += a[k];
                n++;
            }
            else
                a[k] = float.NaN;
        }
        if (n == 0) return true;
        float m = suma / n;
        for (int k = 0; k < 4; k++) if (float.IsNaN(a[k])) a[k] = m;
        float ad = (a[0] + a[1]) * 0.5f, at = (a[2] + a[3]) * 0.5f, iz = (a[0] + a[2]) * 0.5f, de = (a[1] + a[3]) * 0.5f;
        float pitch = Mathf.Clamp(-Mathf.Atan2(ad - at, MedioLargo * 2f) * Mathf.Rad2Deg, -40f, 40f), roll = Mathf.Clamp(Mathf.Atan2(de - iz, MedioAncho * 2f) * Mathf.Rad2Deg, -25f, 25f);
        float k1 = 1f - Mathf.Exp(-14f * dt), k2 = 1f - Mathf.Exp(-9f * dt);
        bool listo = Mathf.Abs(m - t.Pos.y) < 0.01f
        && Mathf.Abs(pitch - t.Pitch) < 0.3f
        && Mathf.Abs(roll - t.Roll) < 0.3f;
        t.Pos.y = Mathf.Lerp(t.Pos.y, m, k1);
        t.Pitch = Mathf.Lerp(t.Pitch, pitch, k2);
        t.Roll = Mathf.Lerp(t.Roll, roll, k2);
        return listo;
    }

    private static readonly float[] _alt = new float[4];

    /// <summary>El caballo apareció en otro sitio: los trineos se acomodan detrás.</summary>
    internal void Alinear(Vector3 caballo, float yaw)
    {
        Vector3 f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, h = Gancho(caballo, yaw);
        for (int i = 0; i < L.Count; i++)
        {
            var t = L[i];
            t.Largo = i == 0 ? Primero : Siguiente;
            t.Pos = h - f * t.Largo;
            t.Yaw = yaw;
            t.Pitch = t.Roll = 0f;
            t.ProxSuelo = 0f;
            h = t.Pos - f * Atras;
        }
    }

    // ------------------------------------------------------------ los de otro jugador
    internal DatoTrineo[] Datos(Vector3 caballo)
    {
        if (L.Count == 0) return Ninguno;
        var r = new DatoTrineo[L.Count];
        for (int i = 0; i < r.Length; i++)
        {
            var t = L[i];
            r[i] = new DatoTrineo { Id = t.Id, Rel = t.Pos - caballo, Yaw = t.Yaw, Pitch = t.Pitch, Roll = t.Roll };
        }
        return r;
    }

    internal static readonly DatoTrineo[] Ninguno = Array.Empty<DatoTrineo>();

    /// <summary>Quedan enganchados exactamente los que dice el dueño.</summary>
    internal void Igualar(DatoTrineo[] d, Vector3 caballo)
    {
        if (L.Count == d.Length)
        {
            bool igual = true;
            for (int i = 0; i < d.Length && igual; i++)
                igual = L[i].Id == d[i].Id && L[i].Vivo;
            if (igual)
                return;
        }
        for (int i = L.Count - 1; i >= 0; i--)
            if (!L[i].Vivo || Array.FindIndex(d, x => x.Id == L[i].Id) < 0)
                Soltar(i);
        if (L.Count >= d.Length || Time.time < _proxBusca) return;
        _proxBusca = Time.time + 1f;
        foreach (var x in d)
        {
            if (x.Id == 0 || L.Exists(t => t.Id == x.Id))
                continue;
            var c = Buscar(x.Id);
            if (c == null || Ocupados.Contains(c.Pointer))
                continue;
            try
            {
                L.Add(new Tiro(c) { Id = x.Id });
                Ocupados.Add(c.Pointer);
            }
            catch (Exception ex)
            {
                _proxBusca = Time.time + 10f;
                RLog.Warning("[RideableHorse] other sled: " + ex.Message);
            }
        }
        if (L.Count > 1)
            L.Sort((a, b) => Array.FindIndex(d, x => x.Id == a.Id) - Array.FindIndex(d, x => x.Id == b.Id));
    }

    private static int Donde(DatoTrineo[] d, ulong id)
    {
        for (int i = 0; i < d.Length; i++)
            if (d[i].Id == id)
                return i;
        return -1;
    }

    internal void Seguir(DatoTrineo[] d, Vector3 caballo, float dt)
    {
        float k = 1f - Mathf.Exp(-10f * dt);
        for (int j = 0; j < L.Count; j++)
        {
            var t = L[j];
            if (!t.Vivo)
                continue;
            int i = j < d.Length && d[j].Id == t.Id ? j : Donde(d, t.Id);
            if (i < 0)
                continue;
            var x = d[i];
            if (t.Nuevo)
            {
                t.Rel = t.Pos - caballo;
                t.Nuevo = false;
            }
            if ((x.Rel - t.Rel).sqrMagnitude > 100f)
                t.Rel = x.Rel;
            t.Rel = Vector3.Lerp(t.Rel, x.Rel, k);
            Vector3 antes = t.Pos;
            t.Pos = caballo + t.Rel;
            t.Vel = Mathf.Lerp(t.Vel, (t.Pos - antes).magnitude / dt, k);
            t.Yaw = Mathf.LerpAngle(t.Yaw, x.Yaw, k);
            t.Pitch = Mathf.Lerp(t.Pitch, x.Pitch, k);
            t.Roll = Mathf.Lerp(t.Roll, x.Roll, k);
            t.Poner();
        }
        Sonar();
    }

    // ------------------------------------------------------------ sonido de arrastre (el del propio juego)
    private float _proxSonido;

    private void Sonar()
    {
        if (L.Count == 0 || Time.time < _proxSonido)
            return;
        _proxSonido = Time.time + 0.1f;
        var t = L[0];
        float v = t.Vel, vol = Config.Volumen.Value;
        try
        {
            bool debe = v > 0.4f && vol > 0.01f && t.Vivo && (LocalPlayer.Transform.position - t.Pos).sqrMagnitude < 40f * 40f;
            if (!debe)
            {
                Callar();
                return;
            }
            var def = t.C.Definition;
            if (!_suena)
            {
                _arrastre = FMOD_StudioSystem._instance.GetEvent(def.LogSledPushAudioEventPath);
                if (!_arrastre.isValid())
                {
                    _proxSonido = Time.time + 1e6f;
                    return;
                }
                _arrastre.start();
                _suena = true;
            }
            _arrastre.set3DAttributes(FMODUnity.RuntimeUtils.To3DAttributes(t.Pos));
            _arrastre.setParameterByName(PlayerLogSledAction.SpeedParamString, Mathf.Clamp(v / 4f * def.LogSledPushAudioEventMaxSpeed, def.LogSledPushAudioEventMinSpeed, def.LogSledPushAudioEventMaxSpeed));
            _arrastre.setVolume(vol);
        }
        catch (Exception ex)
        {
            _proxSonido = Time.time + 1e6f;
            RLog.Warning("[RideableHorse] sled sound: " + ex.Message);
        }
    }

    private void Callar()
    {
        if (!_suena)
            return;
        _suena = false;
        try
        {
            _arrastre.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            _arrastre.release();
        }
        catch { }
    }

    // ------------------------------------------------------------ arnés y cuerdas
    private bool _ven = true;

    private void Arnes(Caballo cab, bool si)
    {
        if (_cab != null && _cab != cab)
            _cab.Aparejo(false);
        _cab = cab;
        _cab?.Aparejo(si);
    }

    /// <summary>Después de mover los huesos del caballo.</summary>
    internal void Dibujar(Caballo cab, Vector3 caballo, Quaternion giro)
    {
        if (L.Count == 0)
        {
            if (_cab != null) Arnes(null, false);
            return;
        }
        if (cab == null || !cab.Vivo) return;
        Arnes(cab, true);
        // de lejos la cuerda mide menos de un pixel: no se calcula
        bool ver = LocalPlayer.Transform == null
            || (LocalPlayer.Transform.position - caballo).sqrMagnitude < (_ven ? 55f * 55f : 50f * 50f);
        if (ver != _ven)
        {
            _ven = ver;
            foreach (var t in L)
                t.Ver(ver);
        }
        if (!ver)
            return;
        for (int i = 0; i < L.Count; i++)
        {
            var t = L[i];
            if (!t.Vivo)
                continue;
            Quaternion r = t.Rot;
            float falta = Mathf.Max(0f, 0.12f - t.Vel * 0.05f);
            if (i > 0)
            {
                var a = L[i - 1];
                if (!a.Vivo) continue;
                Quaternion ra = a.Rot;
                for (int k = 0; k < 2; k++)
                {
                    float x = k == 0 ? -0.46f : 0.46f;
                    Vector3 p = a.Pos + ra * new Vector3(x, 0.2f, -1.42f), q = t.Pos + r * new Vector3(x, 0.2f, 0.66f);
                    t.Lazos[k].Poner(p, (p + q) * 0.5f, q, falta);
                }
                continue;
            }
            // tiros: pechera -> costado de la grupa -> balancín de madera -> frente del trineo
            Vector3 frente = t.Pos + r * new Vector3(0f, 0.24f, 0.66f), cola = caballo + giro * new Vector3(0f, 0.75f, -1.05f), hacia = cola - frente;
            Vector3 centro = frente + hacia * Mathf.Clamp01(0.55f / Mathf.Max(hacia.magnitude, 0.6f));
            centro.y -= falta * 0.7f;
            Vector3 lado = Vector3.Cross(Vector3.up, hacia).normalized;
            if (lado.sqrMagnitude < 0.5f)
                lado = r * Vector3.right;
            if (t.Barra == null)
                t.Barra = Lazo.Palo();
            t.Barra.SetPositionAndRotation(centro, Quaternion.LookRotation(lado, Vector3.up));
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1f : 1f;
                t.Lazos[k].Poner(cab.Punta(k), caballo + giro * new Vector3(s * 0.37f, 0.96f, -0.66f), centro + lado * (s * 0.43f), falta * 0.5f);
            }
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1f : 1f;
                Vector3 p = centro + lado * (s * 0.2f), q = t.Pos + r * new Vector3(s * 0.46f, 0.2f, 0.66f);
                t.Lazos[2 + k].Poner(p, (p + q) * 0.5f, q, 0f);
            }
        }
    }
}

/// <summary>Una cuerda: un tubo delgado. La malla está en el eje entre sus puntas: al moverse solo se mueve y gira el objeto, y se rehace si cambia de forma.</summary>
internal class Lazo
{
    private const int N = 13, Lados = 5;
    private const float Radio = 0.016f;
    private static Material _cuerda, _madera;
    private static Il2CppStructArray<int> _tri;
    private static Il2CppStructArray<Vector2> _uv;
    private static Mesh _palo;
    private GameObject _g;
    private Mesh _m;
    private Il2CppStructArray<Vector3> _v, _n;
    private Transform _t;
    private Vector3 _forma;
    private float _largo;

    private static Material Mat(string n, Texture2D t, Color c, float liso)
    {
        var m = new Material(Shader.Find("HDRP/Lit")) { name = "Caballo_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset, enableInstancing = true };
        if (t != null)
            m.SetTexture("_BaseColorMap", t);
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", liso);
        m.SetFloat("_Metallic", 0f);
        return m;
    }

    internal static Material Cuerda()
    {
        if (_cuerda != null)
            return _cuerda;
        const int w = 32;
        var t = new Texture2D(w, w, TextureFormat.RGBA32, true) { name = "Caballo_Cuerda", hideFlags = HideFlags.DontUnloadUnusedAsset, wrapMode = TextureWrapMode.Repeat };
        var px = new Color[w * w];
        for (int y = 0; y < w; y++)
            for (int x = 0; x < w; x++)
            {
                float f = Mathf.Repeat((x + y * 2f) / 16f, 1f), k = 0.45f + 0.55f * Mathf.Sin(f * Mathf.PI), h = 0.9f + 0.1f * Mathf.Sin(x * 12.9f + y * 78.2f);
                px[y * w + x] = new Color(0.50f * k * h, 0.38f * k * h, 0.23f * k * h, 1f);
            }      // hebras torcidas
        t.SetPixels(px);
        t.Apply(true, true);
        return _cuerda = Mat("Cuerda", t, Color.white, 0.12f);
    }

    internal static Transform Palo()
    {
        if (_madera == null) _madera = Mat("Madera", null, new Color(0.17f, 0.105f, 0.06f), 0.2f);
        if (_palo == null)
        {
            const int l = 8;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            var z = new[] { -.5f, -.485f, -.2f, 0f, .2f, .485f, .5f };
            var r = new[] { .012f, .024f, .029f, .034f, .029f, .024f, .012f };
            for (int i = 0; i < z.Length; i++)
                for (int k = 0; k <= l; k++)
                {
                    float a = k * Mathf.PI * 2f / l;
                    var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    v.Add(d * r[i] + Vector3.forward * z[i]);
                    n.Add((d + Vector3.forward * (i == 0 ? -1f : i == z.Length - 1 ? 1f : 0f)).normalized);
                }
            for (int i = 0; i < z.Length - 1; i++)
                for (int k = 0; k < l; k++)
                {
                    int a = i * (l + 1) + k, b = a + l + 1;
                    t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            _palo = new Mesh { name = "Balancin", hideFlags = HideFlags.DontUnloadUnusedAsset };
            _palo.vertices = v.ToArray();
            _palo.normals = n.ToArray();
            _palo.SetTriangles((Il2CppStructArray<int>)t.ToArray(), 0);
            _palo.RecalculateBounds();
        }
        var g = new GameObject("Balancin");
        UnityEngine.Object.DontDestroyOnLoad(g);
        g.AddComponent<MeshFilter>().sharedMesh = _palo;
        g.AddComponent<MeshRenderer>().sharedMaterial = _madera;
        return g.transform;
    }

    internal void Ver(bool si)
    {
        if (_g != null && _ve != si)
        {
            _ve = si;
            _g.SetActive(si);
        }
    }

    private bool _ve = true;

    internal void Quitar()
    {
        _ve = true;
        if (_g != null)
            UnityEngine.Object.Destroy(_g);
        if (_m != null)
            UnityEngine.Object.Destroy(_m);
        _g = null;
        _m = null;
        _largo = 0f;
    }

    internal void Poner(Vector3 a, Vector3 b, Vector3 c, float cuelga)
    {
        if (_g == null)
        {
            _g = new GameObject("CuerdaTrineo");
            _t = _g.transform;
            UnityEngine.Object.DontDestroyOnLoad(_g);
            _m = new Mesh { name = "CuerdaTrineo" };
            _m.MarkDynamic();
            _g.AddComponent<MeshFilter>().sharedMesh = _m;
            var mr = _g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Cuerda();
            mr.lightProbeUsage = LightProbeUsage.Off;
            _v = new Il2CppStructArray<Vector3>(N * (Lados + 1));
            _n = new Il2CppStructArray<Vector3>(N * (Lados + 1));
            if (_tri == null)
            {
                _tri = new Il2CppStructArray<int>((N - 1) * Lados * 6);
                _uv = new Il2CppStructArray<Vector2>(N * (Lados + 1));
                int q = 0;
                for (int i = 0; i < N; i++)
                    for (int k = 0; k <= Lados; k++)
                    {
                        _uv[i * (Lados + 1) + k] = new Vector2(k / (float)Lados, i * 1.6f);
                        if (i == N - 1 || k == Lados)
                            continue;
                        int p = i * (Lados + 1) + k, s = p + Lados + 1;
                        foreach (int x in new[] { p, s, p + 1, p + 1, s, s + 1 })
                            _tri[q++] = x;
                    }
            }
        }
        Vector3 eje = c - a;
        float largo = eje.magnitude;
        if (largo < 0.02f)
            return;
        Quaternion q0 = Quaternion.LookRotation(eje, Vector3.up);
        _t.SetPositionAndRotation(a, q0);
        Vector3 bl = Quaternion.Inverse(q0) * (b - a), forma = new(bl.x, bl.y, cuelga);
        bool nueva = _largo <= 0f;
        if (!nueva && Mathf.Abs(largo - _largo) < 0.012f && (forma - _forma).sqrMagnitude < 6e-5f) return;
        _largo = largo;
        _forma = forma;
        a = Vector3.zero;
        b = bl;
        c = Vector3.forward * largo;
        float l1 = (b - a).magnitude, l2 = (c - b).magnitude, u = l1 / Mathf.Max(l1 + l2, 0.01f);
        var vs = _v.AsSpan();
        var ns = _n.AsSpan();
        Vector3 Punto(float t)
        {
            Vector3 p = t < u
            ? Vector3.Lerp(a, b, t / Mathf.Max(u, 0.001f))
            : Vector3.Lerp(b, c, (t - u) / Mathf.Max(1f - u, 0.001f));
            p.y -= cuelga * 4f * t * (1f - t);
            return p;
        }
        for (int i = 0; i < N; i++)
        {
            float t = i / (N - 1f);
            Vector3 p = Punto(t), d = (Punto(Mathf.Min(1f, t + 0.04f)) - Punto(Mathf.Max(0f, t - 0.04f))).normalized, x = Vector3.Cross(Vector3.up, d).normalized, y = Vector3.Cross(d, x);
            if (x.sqrMagnitude < 0.5f)
            {
                x = Vector3.right;
                y = Vector3.forward;
            }
            for (int k = 0; k <= Lados; k++)
            {
                float g = k * Mathf.PI * 2f / Lados;
                Vector3 n = x * Mathf.Cos(g) + y * Mathf.Sin(g);
                int j = i * (Lados + 1) + k;
                ns[j] = n;
                vs[j] = p + n * Radio;
            }
        }
        _m.vertices = _v;
        _m.normals = _n;
        if (nueva)
        {
            _m.uv = _uv;
            _m.triangles = _tri;
        }
        _m.bounds = new Bounds(c * 0.5f, new Vector3(1.5f, 1.5f, largo + 0.2f));
    }
}

public partial class Montura
{
    private readonly Convoy _carga = new();
    internal Convoy Carga => _carga;
    private LogSledController _trineoCerca;
    private float _proxTrineo, _peso;
    private readonly Il2CppReferenceArray<Collider> _toca = new(48);
    private readonly List<Vector3> _volver = new();
    private float _volverHasta, _proxVolver;      // trineos que tenía enganchados al guardar o al alejarse

    private bool PuedeJalar =>
        BoltNetwork.isClient == false || Red.HayQuienEscuche;      // de invitado, el anfitrión también necesita el mod: él es quien mueve el trineo de verdad

    /// <summary>Busca un trineo suelto cerca de la cola (o del último enganchado). Cuatro veces por segundo y solo si estás al lado.</summary>
    private void BuscarTrineo()
    {
        if (Time.time < _proxTrineo)
            return;
        _proxTrineo = Time.time + 0.25f;
        _trineoCerca = null;
        _peso = _carga.L.Count == 0 ? 0f : _carga.L.Count * 0.35f + _carga.Carga * 0.65f;
        if (_carga.L.Count >= Convoy.Max || (!_montado && Plano(_pos - LocalPlayer.Transform.position).sqrMagnitude > 14f * 14f))
            return;
        _trineoCerca = TrineoEn(_carga.Punta(_pos, _yaw), 6.5f);
    }

    private LogSledController TrineoEn(Vector3 p, float radio)
    {
        int n = Physics.OverlapSphereNonAlloc(p, radio, _toca, 1 << Convoy.CapaTrineo, QueryTriggerInteraction.Ignore);
        LogSledController m = null;
        float mejor = 1e9f;
        for (int i = 0; i < n; i++)
        {
            var c = _toca[i].GetComponentInParent<LogSledController>();
            if (c == null
            || c == m
            || Convoy.Ocupados.Contains(c.Pointer)
            || c.IsPlayerConnected()
            || c.IsLocalPlayerConnected())
                continue;
            float d = (c.transform.position - p).sqrMagnitude;
            if (d < mejor)
            {
                mejor = d;
                m = c;
            }
        }
        return m;
    }

    internal void AccionTrineo(bool soltar)
    {
        if (!Vivo) return;
        Vector3 yo = LocalPlayer.Transform.position;
        bool cerca = _montado
            || Plano(_pos - yo).magnitude < 9f
            || _carga.L.Exists(t => t.Vivo && Plano(t.Pos - yo).magnitude < 6f);
        if (!cerca)
            return;
        _proxTrineo = 0f;
        BuscarTrineo();
        if (soltar)
        {
            if (_carga.L.Count == 0)
                return;
            int n = _carga.L.Count;
            _carga.SoltarTodos();
            _volver.Clear();
            _proxTrineo = 0f;
            Avisar(n == 1
            ? T("Trineo suelto.", "Sled released.")
            : (Comun.Idioma.Chino ? $"已解开 {n} 个雪橇。" : T($"{n} trineos sueltos.", $"{n} sleds released.")), 3f);
            return;
        }
        if (_trineoCerca == null && _carga.L.Count > 0)
        {   // un toque sin querer no debe tumbar la fila
            string q = Comun.Manual.Tecla(Config.TeclaTrineo.Value);
            bool lleno = _carga.L.Count >= Convoy.Max;
            Avisar((lleno
                ? T("Ya lleva los tres trineos.", "It already pulls three sleds.")
                : T("No hay otro trineo cerca.", "There is no other sled nearby.")) + (Comun.Idioma.Chino
                ? $" Shift + {q} 解开。"
                : T($" Mayús + {q} para soltar.", $" Shift + {q} to release.")), 4f);
            return;
        }
        if (_trineoCerca == null)
        {
            Avisar(T("No hay un trineo de troncos cerca de la cola del caballo.", "There is no log sled near your horse's tail."), 3f);
            return;
        }
        if (!PuedeJalar)
        {
            Avisar(T("Para jalar trineos, el anfitrión también necesita este mod.", "To pull sleds, the host needs this mod too."), 4f);
            return;
        }
        Enganchar(_trineoCerca);
        _trineoCerca = null;
        string k = Comun.Manual.Tecla(Config.TeclaTrineo.Value);
        int c = _carga.L.Count;
        Avisar((Comun.Idioma.Chino
            ? $"雪橇已挂上（{c}/{Convoy.Max}）· {_carga.Troncos} 根原木 · Shift + {k} 解开"
            : T($"Trineo enganchado ({c}/{Convoy.Max}) · {_carga.Troncos} troncos · Mayús + {k} para soltar", $"Sled hitched ({c}/{Convoy.Max}) · {_carga.Troncos} logs · Shift + {k} to release")), 5f);
    }

    private void Enganchar(LogSledController c)
    {
        try
        {
            _carga.Enganchar(c, _pos, _yaw);
            _proxEnvio = 0f;
            _paseando = false;
        }
        catch (Exception ex)
        {
            RLog.Warning("[RideableHorse] hitch: " + ex);
        }
    }

    /// <summary>En cada cuadro, después de mover el caballo.</summary>
    private void PasoCarga()
    {
        if (!Vivo) return;
        if (_volver.Count > 0) Reenganchar();
        BuscarTrineo();
        if (_carga.L.Count == 0) return;
        if (_carga.Revisar())
        {
            if (_carga.L.Count == 0) return;
        }
#if PRUEBA
        var sw = System.Diagnostics.Stopwatch.StartNew();
        _carga.Mover(_pos, _yaw, _mascara, Dt);
        MedirRuta((float)sw.Elapsed.TotalMilliseconds);
#else
        _carga.Mover(_pos, _yaw, _mascara, Dt);
#endif
    }

    /// <summary>Dos jugadores engancharon el mismo a la vez: se queda el de número menor.</summary>
    internal void Ceder(EstadoCaballo e)
    {
        if (_carga.L.Count == 0 || e.Dueno >= MiId()) return;
        for (int i = 0; i < _carga.L.Count; i++)
            if (_carga.L[i].Id != 0 && Array.FindIndex(e.Trineos, x => x.Id == _carga.L[i].Id) >= 0)
            {
                for (int k = _carga.L.Count - 1; k >= i; k--)
                    _carga.Soltar(k);
                return;
            }
    }

    private string TrineosTexto()
    {
        if (_carga.L.Count == 0 && _volver.Count == 0)
            return null;
        var sb = new StringBuilder();
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        if (_carga.L.Count > 0)
            foreach (var t in _carga.L)
                sb.Append(string.Format(ci, "{0:F2},{1:F2},{2:F2};", t.Pos.x, t.Pos.y, t.Pos.z));
        else
            foreach (var p in _volver)
                sb.Append(string.Format(ci, "{0:F2},{1:F2},{2:F2};", p.x, p.y, p.z));
        return sb.ToString();
    }

    private void LeerTrineos(string s)
    {
        _volver.Clear();
        if (string.IsNullOrEmpty(s))
            return;
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var x in s.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var c = x.Split(',');
            if (c.Length == 3
            && float.TryParse(c[0], System.Globalization.NumberStyles.Float, ci, out float a)
            && float.TryParse(c[1], System.Globalization.NumberStyles.Float, ci, out float b)
            && float.TryParse(c[2], System.Globalization.NumberStyles.Float, ci, out float z))
                _volver.Add(new Vector3(a, b, z));
        }
        _volverHasta = 0f;
    }

    private void Reenganchar()
    {
        if (Time.time < _proxVolver)
            return;
        _proxVolver = Time.time + 0.5f;
        if (_volverHasta <= 0f)
            _volverHasta = Time.time + 20f;
        if (Time.time > _volverHasta)
        {
            _volver.Clear();
            return;
        }
        if (!PuedeJalar) return;
        var c = TrineoEn(_volver[0], 1.2f);
        if (c == null || Plano(c.transform.position - _pos).magnitude > 18f)
            return;
        Enganchar(c);
        _volver.RemoveAt(0);
        _volverHasta = Time.time + 20f;
    }

    /// <summary>El caballo deja de existir por un rato (te alejaste): los trineos quedan quietos donde están.</summary>
    private void DejarCarga()
    {
        if (_carga.L.Count == 0)
            return;
        _volver.Clear();
        foreach (var t in _carga.L)
            if (t.Vivo)
                _volver.Add(t.Pos);
        _volverHasta = 0f;
        _carga.SoltarTodos();
    }
}
