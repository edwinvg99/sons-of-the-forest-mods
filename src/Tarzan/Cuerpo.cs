// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La postura: las manos y los pies van agarrados de verdad al tronco o apoyados en el suelo. Se calcula encima de la animación del juego.
using System;
using TheForest.Utils;
using UnityEngine;
namespace Tarzan;
/// <summary>Lo que hay que saber para dibujar a alguien en modo Tarzán, sea yo u otro jugador.</summary>
internal struct Gesto
{
    internal Estado E;
    internal Vector3 Eje;
    internal float R, Ang, H, Cuatro, Trote, Avance, Yaw;
    internal Vector3 Va;
    internal bool Der, Izq, Yo;
    internal float Apunta;
    internal Vector3 Mano;
}
internal sealed class Miembro
{
    internal Transform A, B, C;
    internal float L1, L2;
    internal Vector3 Dedos, Palma;
    internal bool Hay =>
    C != null;
}
internal sealed class Postura
{
    internal Transform Raiz, Cadera, Lomo, Cabeza;
    internal Miembro ManoI, ManoD, PieI, PieD;
    internal bool Lista;

    internal bool Preparar(Animator an)
    {
        Lista = false;
        if (an == null)
            return false;
        Raiz = an.transform;
        Cadera = Halla(Raiz, "Hips");
        Lomo = Cadera == null ? null : Halla(Cadera, "Spine2");
        if (Lomo == null)
            return false;
        Cabeza = Halla(Lomo, "Head");
        if (Cabeza == null)
            return false;
        ManoI = M(Halla(Lomo, "LeftArm"), "LeftForeArm", "LeftHand");
        ManoD = M(Halla(Lomo, "RightArm"), "RightForeArm", "RightHand");
        PieI = M(Halla(Cadera, "LeftUpLeg"), "LeftLeg", "LeftFoot");
        PieD = M(Halla(Cadera, "RightUpLeg"), "RightLeg", "RightFoot");
        return Lista = ManoI.Hay && ManoD.Hay && PieI.Hay && PieD.Hay;
    }

    private static Transform Halla(Transform t, string n)
    {
        if (t == null)
            return null;
        for (int i = 0; i < t.childCount; i++)
            if (t.GetChild(i).name == n)
                return t.GetChild(i);
        for (int i = 0; i < t.childCount; i++)
        {
            var q = Halla(t.GetChild(i), n);
            if (q != null)
                return q;
        }
        return null;
    }
#if PRUEBA
    internal static string Huesos(Transform r)
    {
        string s = "";
        foreach (var n in new[] { "LeftForeArm", "LeftHand", "LeftHandMiddle1", "LeftHandIndex1", "LeftHandPinky1", "LeftHandRing1", "RightHand", "LeftFoot" })
        {
            var t = Halla(r, n);
            s += n + "=" + (t == null ? "no" : t.parent.name + " " + t.position.ToString("F2")) + " | ";
        }
        var m = Halla(r, "LeftHand");
        if (m != null)
            for (int i = 0; i < m.childCount; i++)
                s += m.GetChild(i).name + ",";
        return s;
    }
#endif
    private static Miembro M(Transform a, string b, string c)
    {
        var m = new Miembro { A = a, B = Halla(a, b) };
        m.C = Halla(m.B, c);
        if (m.C == null)
            return m;
        m.L1 = (m.B.position - a.position).magnitude;
        m.L2 = (m.C.position - m.B.position).magnitude;
        var me = Halla(m.C, c + "Middle1");
        var i = Halla(m.C, c + "Index1");
        var p = Halla(m.C, c + "Pinky1") ?? Halla(m.C, c + "Ring1");
        if (me != null && i != null && p != null)
        {
            var g = Quaternion.Inverse(m.C.rotation);
            m.Dedos = (g * (me.position - m.C.position)).normalized;
            m.Palma = Vector3.Cross(g * (i.position - p.position), m.Dedos).normalized * (c[0] == 'L' ? 1 : -1);
        }
        return m;
    }

    /// <summary>Dobla el miembro para que la punta llegue a «q», con el codo o la rodilla hacia «codo». «f» es cuánto manda sobre la animación.</summary>
    internal static void Llega(Miembro m, Vector3 q, Vector3 codo, float f = 1)
    {
        if (f <= 0)
            return;
        var a = m.A.position;
        if (f < 1)
            q = Vector3.Lerp(m.C.position, q, f);
        var v = q - a;
        float d = Mathf.Clamp(v.magnitude, .08f, m.L1 + m.L2 - .004f);
        v = v.normalized;
        float co = Mathf.Clamp((m.L1 * m.L1 + d * d - m.L2 * m.L2) / (2 * m.L1 * d), -1, 1), si = Mathf.Sqrt(1 - co * co);
        var n = codo - v * Vector3.Dot(codo, v);
        n = n.sqrMagnitude < 1e-4f ? Vector3.Cross(v, Vector3.right).normalized : n.normalized;
        var g = m.C.rotation;
        m.A.rotation = Quaternion.FromToRotation(m.B.position - a, v * co + n * si) * m.A.rotation;
        m.B.rotation = Quaternion.FromToRotation(m.C.position - m.B.position, a + v * d - m.B.position) * m.B.rotation;
        m.C.rotation = g;
    }

    /// <summary>Gira la mano: los dedos hacia «dedos» y la palma contra «contra».</summary>
    internal static void Palmea(Miembro m, Vector3 dedos, Vector3 contra, float f = 1)
    {
        if (m.Palma == Vector3.zero || f <= 0)
            return;
        var g = Quaternion.LookRotation(dedos, -contra) * Quaternion.Inverse(Quaternion.LookRotation(m.Dedos, -m.Palma));
        m.C.rotation = Quaternion.Slerp(m.C.rotation, g, f);
    }

    private static float Sube(float u, float paso, out float aire)
    {
        float k = Mathf.Floor(u), x = u - k;
        if (x < .5f)
        {
            aire = 0;
            return k * paso;
        }
        x = (x - .5f) * 2;
        aire = Mathf.Sin(x * Mathf.PI);
        return (k + x * x * (3 - 2 * x)) * paso;
    }

    internal void Poner(Gesto g)
    {
        if (!Lista || Raiz == null) return;
        if (g.E != Estado.Salto) _saltando = false;
        if (g.E == Estado.Tronco)
            EnTronco(g);
        else if (g.E == Estado.Salto)
        {
            if (g.Yo)
                EnSalto(g);
            else
                Zancada(g);
        }
        else if (g.Cuatro > .01f)
            ACuatro(g);
    }

    private void EnTronco(Gesto g)
    {
        var fuera = new Vector3(Mathf.Cos(g.Ang), 0, Mathf.Sin(g.Ang));
        var der = Vector3.Cross(Vector3.up, -fuera);
        const float paso = 1.0f;
        float u = g.H / paso;
        Vector3 En(float lado, float y, float aire)
        {
            float a = Mathf.Clamp(lado / (g.R + .02f), -1.45f, 1.45f);
            var n = fuera * Mathf.Cos(a) + der * Mathf.Sin(a);
            return new Vector3(g.Eje.x, y, g.Eje.z) + n * (g.R + aire);
        }
        float pie = g.Eje.y;
        Raiz.rotation = Quaternion.LookRotation(-fuera);
        void Mano(Miembro m, float s, float fase, float peso)
        {
            float y = Sube(u + fase, paso, out float ai) - (u + fase) * paso;
            float yy = pie + 1.72f + y * 1f;
            var q = En(s * .16f, yy, .075f + ai * .10f);
            Llega(m, q, der * s * .8f - Vector3.up * .7f + fuera * .2f, peso);
            Palmea(m, (Vector3.up * .8f - der * s * .5f).normalized, (new Vector3(g.Eje.x, yy, g.Eje.z) - q).normalized, peso);
        }
        void Pie(Miembro m, float s, float fase)
        {
            float y = Sube(u + fase, paso, out float ai) - (u + fase) * paso;
            Llega(m, En(s * .17f, pie + .42f + y * .75f, .09f + ai * .10f), der * s * .75f - fuera * .3f + Vector3.up * .5f);
        }
        Mano(ManoI, -1, 0, g.Izq ? 0 : 1);
        Mano(ManoD, 1, .5f, g.Der ? 0 : 1);
        Pie(PieI, -1, .5f);
        Pie(PieD, 1, 0);
        if (g.Apunta > 0)
        {
            bool d = Vector3.Dot(g.Mano - Lomo.position, der) > 0;
            var m = d ? ManoD : ManoI;
            if (!(d ? g.Der : g.Izq))
            {
                Llega(m, g.Mano, Vector3.down + der * (d ? .5f : -.5f), g.Apunta);
                var v = (m.C.position - m.A.position).normalized;
                Palmea(m, v, Vector3.down, g.Apunta);
            }
        }
    }

    private void EnSalto(Gesto g)
    {
        var v = g.Va;
        var pl = new Vector3(v.x, 0, v.z).normalized;
        if (pl == Vector3.zero)
            pl = Raiz.forward;
        var der = Vector3.Cross(Vector3.up, pl);
        float a = Mathf.Clamp01(g.Avance * 4), fin = Mathf.Clamp01((g.Avance - .6f) / .4f);
        Raiz.rotation = Quaternion.LookRotation(pl);
        var h = Lomo.position;
        for (int s = -1; s <= 1; s += 2)
        {
            if (s < 0 ? g.Izq : g.Der)
                continue;
            var m = s < 0 ? ManoI : ManoD;
            float l = m.L1 + m.L2;
            var q = m.A.position + (pl * .82f + Vector3.up * Mathf.Lerp(.05f, .38f, fin) + der * s * Mathf.Lerp(.30f, .02f, fin)).normalized * l * Mathf.Lerp(.86f, .96f, a);
            Llega(m, q, der * s * .6f - Vector3.up, a);
            Palmea(m, (pl + Vector3.up * .5f * fin).normalized, (Vector3.down * (1 - fin) + pl * fin * .8f - der * s * .2f).normalized, a);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            var m = s < 0 ? PieI : PieD;
            float l = m.L1 + m.L2;
            var q = m.A.position + (Vector3.down * Mathf.Lerp(.75f, .55f, fin) + pl * Mathf.Lerp(-.55f, .55f, fin) + der * s * .15f).normalized * l * Mathf.Lerp(.92f, .62f, fin);
            Llega(m, q, pl + der * s * .3f, a);
        }
    }

    private bool _saltando;
    private float _lado = 1;

    /// <summary>El salto visto de afuera: un brazo busca el tronco, el otro queda atrás, una pierna adelante y la otra estirada. Al llegar se juntan las dos manos y los dos pies al frente.</summary>
    private void Zancada(Gesto g)
    {
        if (!_saltando)
        {
            _saltando = true;
            _lado = -_lado;
        }
        float L = g.Der && !g.Izq ? -1 : g.Izq && !g.Der ? 1 : _lado;
        var pl = new Vector3(g.Va.x, 0, g.Va.z).normalized;
        if (pl == Vector3.zero)
            pl = Raiz.forward;
        var der = Vector3.Cross(Vector3.up, pl);
        var up = Vector3.up;
        float a = Mathf.Clamp01(g.Avance * 5);
        a = a * a * (3 - 2 * a);
        float fin = Mathf.Clamp01((g.Avance - .68f) / .32f);
        fin = fin * fin * (3 - 2 * fin);
        float z = a * (1 - fin);
        Raiz.rotation = Quaternion.LookRotation(pl);
        Cadera.rotation = Quaternion.AngleAxis(20 * z, der) * Cadera.rotation;
        Lomo.rotation = Quaternion.AngleAxis(-26 * L * z, up) * Quaternion.AngleAxis(6 * z, der) * Lomo.rotation;
        Cabeza.rotation = Quaternion.AngleAxis(-22 * z, der) * Quaternion.AngleAxis(24 * L * z, up) * Cabeza.rotation;
        for (int s = -1; s <= 1; s += 2)
        {
            if (s < 0 ? g.Izq : g.Der)
                continue;
            var m = s < 0 ? ManoI : ManoD;
            float l = m.L1 + m.L2;
            bool ade = s == L;
            var ida = ade
            ? (pl * .90f + up * .34f + der * s * .06f).normalized * .97f
            : (-pl * .62f + der * s * .62f - up * .34f).normalized * .84f;
            var fuera = (pl * .82f + up * .38f + der * s * .05f).normalized * .94f;
            Llega(m, m.A.position + Vector3.Lerp(ida, fuera, fin) * l, Vector3.Lerp(ade ? der * s * .5f - up : -pl + up * .5f, der * s * .6f - up, fin), a);
            Palmea(m, Vector3.Lerp(ade ? pl + up * .45f : -pl * .3f + der * s * .7f - up * .5f, pl + up * .5f, fin).normalized, Vector3.Lerp(ade ? pl * .5f - up : -up - pl * .2f, pl * .8f - der * s * .2f, fin).normalized, a);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            var m = s < 0 ? PieI : PieD;
            float l = m.L1 + m.L2;
            bool ade = s != L;
            var ida = ade
            ? (pl * .74f - up * .66f + der * s * .08f).normalized * .84f
            : (-pl * .90f - up * .46f + der * s * .10f).normalized * .88f;
            var fuera = (pl * .55f - up * .55f + der * s * .15f).normalized * .62f;
            var pie = m.C.localRotation;
            Llega(m, m.A.position + Vector3.Lerp(ida, fuera, fin) * l, Vector3.Lerp(ade ? pl + up * .8f : pl * .5f - up, pl + der * s * .3f, fin), a);
            m.C.localRotation = pie;      // el tobillo sigue a la pierna
        }
    }

    private void ACuatro(Gesto g)
    {
        float w = g.Cuatro;
        var pl = Quaternion.Euler(0, g.Yaw, 0) * Vector3.forward;
        var der = Vector3.Cross(Vector3.up, pl);
        float suelo = Raiz.position.y, f = g.Trote / 2.6f;
        Cadera.position += (Vector3.down * .42f - pl * (g.Yo ? .12f : .35f) + Vector3.up * (.05f * Mathf.Sin(f * 6.283f))) * w;
        Cadera.rotation = Quaternion.AngleAxis((78 + 7 * Mathf.Sin(f * 6.283f + 1)) * w, der) * Cadera.rotation;
        void Pisa(Miembro m, float s, float fase, float ade, float lado, float alto, bool mano)
        {
            float x = f + fase;
            x -= Mathf.Floor(x);
            float z, y;
            if (x < .45f)
            {
                z = Mathf.Lerp(.34f, -.34f, x / .45f);
                y = 0;
            }
            else
            {
                float t = (x - .45f) / .55f;
                z = Mathf.Lerp(-.34f, .34f, t * t * (3 - 2 * t));
                y = Mathf.Sin((g.Yo && mano ? Mathf.Pow(t, 1.7f) : t) * Mathf.PI) * alto;
            }
            var b = Raiz.position;
            var q = new Vector3(b.x, suelo, b.z) + pl * (ade + z) + der * s * lado + Vector3.up * (y + (mano ? .06f : .11f));
            Llega(m, q, mano ? -pl * .7f + der * s * .5f : pl + der * s * .25f, w);
            if (mano)
                Palmea(m, (pl - Vector3.up * (y > 0 ? .4f : 0)).normalized, Vector3.down, w);
        }
        float ma = g.Yo ? .74f : .34f, pa = g.Yo ? -.22f : -.45f, al = g.Yo ? .84f : .30f;
        Pisa(ManoI, -1, 0, ma, .19f, al, true);
        Pisa(ManoD, 1, .16f, ma, .19f, al, true);
        Pisa(PieI, -1, .5f, pa, .15f, .20f, false);
        Pisa(PieD, 1, .64f, pa, .15f, .20f, false);
    }
}
internal static class Cuerpo
{
    private static readonly Postura _yo = new();
    private static float _cuatro, _quiere, _apunta, _golpe, _golpeV;
    private static Transform _cam;
    internal static bool Corre =>
    _quiere > 0;

    internal static void Preparar(Animator an)
    {
        if (!_yo.Preparar(an) && !_dicho)
        {
            _dicho = true;
            RedLoader.RLog.Warning("[Tarzan] unexpected bones");
        }
        if (_yo.Lista && !_girado)
            Ojos();
    }

    /// <summary>Dónde van los ojos respecto a la cabeza, medido de pie. El juego mueve la cámara leyendo la cabeza ya agachada del cuadro anterior, y no sirve de base.</summary>
    private static void Ojos() =>
        _ojos = Quaternion.Inverse(LocalPlayer.Transform.rotation) * (LocalPlayer.MainCamTr.position - _yo.Cabeza.position);
    private static Vector3 _ojos;
    private static bool _dicho;

    internal static void Olvidar()
    {
        _yo.Lista = false;
        _girado = false;
        _cuatro = _quiere = _apunta = 0;
        _cam = null;
    }

    internal static void Mide(float v) => _quiere = v;
    internal static void Golpe(float v) => _golpeV -= 1.5f * v;

    internal static void Gira(float g)
    {
        var q = LocalPlayer.GetLookRotation().eulerAngles;
        LocalPlayer.SetLookRotation(Quaternion.Euler(q.x, q.y + g, 0));
    }

    /// <summary>Antes de que el juego mueva la cámara, se le quita lo que se le sumó el cuadro pasado.</summary>
#if PRUEBA
    internal static Vector4? Fuera;
    internal static bool ComoOtro;
    private static float _y0, _y1;

    private static void Ver()
    {
        if (Fuera == null)
            return;
        var f = Fuera.Value;
        var q = LocalPlayer.Transform.position + Vector3.up * f.w;
        float g = f.y * Mathf.Deg2Rad + (Mono.A != null ? Mono.Ang : -LocalPlayer.Transform.eulerAngles.y * Mathf.Deg2Rad);
        var p = q + new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)) * f.x + Vector3.up * f.z;
        _cam.position = p;
        _cam.rotation = Quaternion.LookRotation(q - p);
    }
#endif
    internal static void Devolver()
    {
#if PRUEBA
        if (_girado && Mono.E == Estado.Suelo && Time.frameCount % 12 == 0 && _cuatro > 0)
            RedLoader.RLog.Msg($"[Tarzan] w {_cuatro:F2} antes {_y0:F2} puse {_y1:F2} quedó {_cam.position.y - LocalPlayer.Transform.position.y:F2} suelo {LocalPlayer.Transform.position.y:F2}");
#endif
        if (!_girado)
            return;
        _girado = false;
        if (_yo.Raiz != null)
        {
            _yo.Raiz.localRotation = _recto;
            _yo.Cadera.localPosition = _pCad;
            _yo.Cadera.localRotation = _qCad;
        }
        if (_cam != null)
        {
            _cam.localPosition = _pCam;
            _cam.localRotation = _qCam;
        }
    }

    private static bool _girado, _posado;
    private static Quaternion _recto, _qCam, _qCad;
    private static Vector3 _pCam, _pCad;

    internal static void Paso()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        if (Mono.E != Estado.Suelo)
            _quiere = 0;
        _cuatro = Mathf.MoveTowards(_cuatro, _quiere, dt * 4.5f);
        if (Mono.E == Estado.Fuera && _cuatro <= 0)
            return;
        if (!_yo.Lista || _yo.Raiz == null)
        {
            Preparar(LocalPlayer.Animator);
            if (!_yo.Lista)
                return;
        }
        _golpeV += (-_golpe * 160 - _golpeV * 14) * dt;
        _golpe += _golpeV * dt;
        var c = LocalPlayer.MainCamTr;
        var inv = LocalPlayer.Inventory;
        float w = _cuatro * _cuatro * (3 - 2 * _cuatro);
        var g = new Gesto { E = Mono.E, Cuatro = w, Trote = Mono.Trote, Avance = Mono.Avance, Yaw = LocalPlayer.Transform.eulerAngles.y, Va = Mono.E == Estado.Salto ? Mono.HaciaDonde : Vector3.zero, Der = !inv.IsRightHandEmpty(), Izq = !inv.IsLeftHandEmpty(), Yo = !Mono.Foto };
#if PRUEBA
        if (ComoOtro || Fuera != null) g.Yo = false;
#endif
        bool ap = false;
        if (Mono.E == Estado.Tronco && Mono.A != null)
        {
            g.Eje = Mono.A.Centro(Mono.H + 1.5f, out g.R);
            g.Eje.y = LocalPlayer.Transform.position.y;
            g.Ang = Mono.Ang;
            g.H = Mono.H;
            ap = Mono.Meta != null && Vector3.Dot(c.forward, Mono.Fuera) > -.5f;
        }
        _apunta = Mathf.MoveTowards(_apunta, ap ? 1 : 0, dt * 6);
        g.Apunta = _apunta;
        float l = Vector3.Dot(c.right, Vector3.Cross(Vector3.up, -Mono.Fuera)) > 0 ? 1 : -1;
        g.Mano = c.position + c.forward * .52f + c.right * .24f - c.up * .20f;
        float baja = w * (.64f + .035f * Mathf.Sin(Mono.Trote / 2.6f * 6.283f));
        var mas = Vector3.down * baja + Vector3.up * _golpe;
        if (w > 0)
            mas += Quaternion.Euler(0, g.Yaw, 0) * Vector3.forward * (-.04f * w);
        // la cámara cuelga del cuerpo: se gira el cuerpo y se deja la cámara donde estaba
        if (Mono.E == Estado.Suelo && w <= 0)
        {
            if (!_posado) Ojos();
            _posado = false;
            return;
        }
        _posado = true;
        _cam = c;
        var p = c.localPosition;
        var q = c.localRotation;
        var pw = _yo.Cabeza.position + LocalPlayer.Transform.rotation * _ojos + mas;
        var qw = c.rotation;
        _recto = _yo.Raiz.localRotation;
        _pCad = _yo.Cadera.localPosition;
        _qCad = _yo.Cadera.localRotation;
        _girado = true;
        _yo.Poner(g);
        c.SetPositionAndRotation(pw, qw);
#if PRUEBA
        _y0 = pw.y - mas.y - LocalPlayer.Transform.position.y;
        _y1 = pw.y - LocalPlayer.Transform.position.y;
#endif
        _pCam = p;
        _qCam = q;
#if PRUEBA
        Ver();
#endif
    }
}
