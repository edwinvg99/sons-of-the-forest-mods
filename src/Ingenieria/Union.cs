// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Que la línea se vea como una sola cinta: las rectas se inclinan para llegar a la altura de la vecina, y lo que falte (hueco, giro o escalón) lo tapa un tramo a la medida.
// También alarga las patas cuando la pieza quedó más alta que el suelo. Solo se rehace cuando cambia algo de la línea.
using System;
using System.Collections.Generic;
using Comun;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using static Comun.Modelos;
namespace Ingenieria;

internal static class Union
{
    private const float Alto = .70f;

    private struct Marco
    {
        internal Vector3 P, D;

        internal Marco(float x, float y, float z, float dx, float dz)
        {
            P = new Vector3(x, y + Alto, z);
            D = new Vector3(dx, 0, dz);
        }
    }

    private static bool Seguida(Aparato a, int k) => a.Hacia[k] is { EsCinta: true } && a.EntraEn[k] < .1f;

    private static float Cota(Aparato a, Aparato b) =>
        a.Tipo == Tipo.Cinta ? b.Tipo == Tipo.Cinta ? (a.Y + b.Y) / 2 : b.Y
        : b.Tipo == Tipo.Cinta ? a.Y
        : float.NaN;

    private static bool Boca(Aparato a, Aparato o, bool atras) =>
        o is { EsMaquina: true } && Motor.EnBoca(atras ? Motor.Entrada(a) : Motor.Salida(a, 0), o, atras);

    /// <summary>A qué altura quedan la entrada y la salida de una pieza.</summary>
    private static (float En, float Sal) Alturas(Aparato a)
    {
        if (a.Tipo != Tipo.Cinta)
            return (a.Y, a.Y);
        float En(float y) => Mathf.Clamp(y, a.Y - .6f, a.Y + .6f);
        return (a.Viene != null ? En(Cota(a.Viene, a)) : Boca(a, a.De, true) ? En(a.De.Y) : a.Y, Seguida(a, 0) ? En(Cota(a, a.Hacia[0]))
        : Boca(a, a.Hacia[0], false) ? En(a.Hacia[0].Y)
        : a.Y);
    }

    /// <summary>Cambia solo si cambió esta pieza o alguna de las que toca.</summary>
    internal static int Firma(Aparato a)
    {
        var h = new HashCode();
        void Uno(Aparato x)
        {
            if (x == null)
            {
                h.Add(0);
                return;
            }
            h.Add(x.X);
            h.Add(x.Y);
            h.Add(x.Z);
            h.Add(x.Giro);
            h.Add((int)x.Tipo);
            h.Add(x.Reves);
        }
        Uno(a);
        Uno(a.Viene);
        if (!a.EsCinta)
            return h.ToHashCode() | 1;
        Uno(a.De);
        h.Add(a.EstDe != null);
        h.Add(a.Bocas);
        h.Add(a.DeBoca);
        foreach (var x in a.DeLado)
            h.Add(x == null ? 0 : x.Num);
        for (int k = 0; k < a.Salidas; k++)
        {
            var o = a.Hacia[k];
            Uno(o);
            h.Add(a.EstA[k] != null);
            if (o is not { EsCinta: true })
                continue;
            h.Add(a.EntraEn[k]);
            h.Add(a.EntraPor[k]);
            Uno(o.Viene);
            Uno(o.Hacia[0] is { EsCinta: true } z ? z : null);
        }
        return h.ToHashCode() | 1;
    }

    internal static void Hacer(Aparato a, Transform raiz, Transform ver, ref List<(Transform T, Vector3 P, Quaternion R)> patas)
    {
        var viejo = raiz.Find("Union");
        if (viejo != null)
        {
            foreach (var f in viejo.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null && f.name is "Tramo" or "Boca")
                    UnityEngine.Object.Destroy(f.sharedMesh);
            viejo.name = "UnionVieja";
            UnityEngine.Object.Destroy(viejo.gameObject);
        }
        var (en, sal) = Alturas(a);
        if (a.Tipo == Tipo.Cinta)
        {
            // gira a la altura de la banda (si girara en el suelo, la banda se correría y dejaría hueco) y las patas siguen derechas
            float d = a.Reves ? en - sal : sal - en;
            var giro = Quaternion.Euler(-Mathf.Atan2(d, 2) * Mathf.Rad2Deg, 0, 0);
            var eje = new Vector3(0, Alto, 0);
            if (patas == null)
            {
                patas = new();
                foreach (var t in ver.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Vara"
                    && t.parent == ver
                    && Mathf.Abs(t.localPosition.y - .3f) < .05f
                    && Mathf.Abs(Mathf.Abs(t.localPosition.z) - .72f) < .02f)
                        patas.Add((t, t.localPosition, t.localRotation));
            }
            ver.localRotation = giro;
            ver.localScale = new Vector3(1, 1, Mathf.Sqrt(4 + d * d) / 2);
            ver.localPosition = eje - giro * eje + new Vector3(0, (en + sal) / 2 - a.Y, 0);
            foreach (var (t, p, r) in patas) if (t != null)
            {
                var alta = raiz.InverseTransformPoint(ver.TransformPoint(p + new Vector3(0, .3f, 0)));
                t.SetPositionAndRotation(raiz.TransformPoint(alta - new Vector3(0, .3f, 0)), raiz.rotation * r);
            }
        }
        Transform u = null;
        Transform U()
        {
            if (u != null)
                return u;
            u = new GameObject("Union").transform;
            u.SetParent(raiz, false);
            return u;
        }
        // donde toca un almacén, una máquina por un lado o un soporte del juego: una boca con capucha y cortina, para que las cosas no pasen por el aire
        void Pega(Punta p, float y, bool atras, Aparato o, IEstante es)
        {
            if (o == null && es == null || o is { EsCinta: true })
                return;
            float l = atras ? -1 : 1;
            var de = new Marco(p.X, y, p.Z, p.Dx * l, p.Dz * l);
            Marco a_;
            if (o != null)
            {
                if (Motor.EnBoca(p, o, atras))
                {
                    var e = atras ? Motor.Salida(o, 0) : Motor.Entrada(o);
                    float dx = e.X - p.X, dz = e.Z - p.Z;
                    if (dx * dx + dz * dz < .0002f && Mathf.Abs(o.Y - y) < .006f)
                        return;
                    var b = new Marco(e.X, o.Y, e.Z, p.Dx * l, p.Dz * l);
                    de.P -= de.D * .03f;
                    b.P += b.D * .03f;
                    Pon("Tramo", Tramo(raiz, de, b), Obra.Goma, Obra.Verde);
                    return;
                }
                if (!Motor.Toca(p, o, atras, out var c, out _, out _)) return;
                a_ = new Marco(c.X, y, c.Z, c.Dx, c.Dz);
            }
            else
            {
                float d = Estantes.Cara(es, de.P, de.D);
                a_ = de;
                a_.P += de.D * d;
            }
            Pon("Boca", Capucha(raiz, de, a_, Baja(raiz, de.P - de.D * .24f)), Obra.Goma, Obra.Verde, Obra.Acero, Modelos.Brillo(atras ? new Color(.62f, .42f, 1f) : new Color(.30f, .58f, 1f), 2f));
        }
        void Pon(string n, Mesh m, params Material[] mt)
        {
            var g = new GameObject(n);
            g.transform.SetParent(U(), false);
            g.AddComponent<MeshFilter>().sharedMesh = m;
            g.AddComponent<MeshRenderer>().sharedMaterials = mt;
        }
        if (a.Tipo == Tipo.Clasificador)
            for (int k = 0; k < 4; k++)
                if (a.Mete(k))
                    Pega(Motor.Llegada(a, (k + 1) % 4), en, true, a.DeLado[k], k == a.DeBoca ? a.EstDe : null);
        if (a.EsCinta)
        {
            if (a.Tipo != Tipo.Clasificador)
                Pega(Motor.Entrada(a), en, true, a.De, a.EstDe);
            for (int k = 0; k < a.Salidas; k++)
                Pega(Motor.Salida(a, k), sal, false, a.Hacia[k], a.EstA[k]);
        }
        for (int k = 0; k < a.Salidas; k++)
        {
            var o = a.Hacia[k];
            if (!a.EsCinta || o is not { EsCinta: true })
                continue;
            var s = Motor.Salida(a, k);
            var p = new Marco(s.X, sal, s.Z, s.Dx, s.Dz);
            var e = Motor.Llegada(o, a.EntraPor[k]);
            Marco q;
            if (Seguida(a, k))
                q = new Marco(e.X, Alturas(o).En, e.Z, e.Dx, e.Dz);
            else
            {
                float lado = e.Dz * s.Dx - e.Dx * s.Dz;
                if (Mathf.Abs(lado) < .3f)
                    continue;
                float t = ((o.X - s.X) * e.Dz - (o.Z - s.Z) * e.Dx) / lado - .335f / Mathf.Abs(lado);
                if (t < .012f || t > .8f)
                    continue;
                var h = Alturas(o);
                q = new Marco(s.X + s.Dx * t, Mathf.Lerp(h.En, h.Sal, o.Tipo == Tipo.Cinta ? a.EntraEn[k] : 0), s.Z + s.Dz * t, s.Dx, s.Dz);
            }
            float sube = q.P.y - p.P.y;
            var plano = q.P - p.P;
            plano.y = 0;
            if (plano.magnitude < .012f && Mathf.Abs(sube) < .006f && Vector3.Angle(p.D, q.D) < 1.5f)
                continue;
            float r = Mathf.Min(.45f, .03f + Mathf.Abs(sube) * 1.6f);
            p.P -= p.D * (sube > 0 ? r : .03f);
            q.P += q.D * (sube < 0 ? r : .03f);
            var g = new GameObject("Tramo");
            g.transform.SetParent(U(), false);
            g.AddComponent<MeshFilter>().sharedMesh = Tramo(raiz, p, q);
            g.AddComponent<MeshRenderer>().sharedMaterials = new[] { Obra.Goma, Obra.Verde };
        }
        // patas hasta el suelo
        foreach (var (x, z) in Patas(a.Tipo))
        {
            float baja = Suelo(raiz, raiz.TransformPoint(new Vector3(x, .12f, z))) - .12f;
            if (baja > .03f)
                Obra.Vara(U(), Obra.Acero, new Vector3(x, .10f, z), new Vector3(x, -baja - .05f, z), .05f);
        }
    }

    private static (float, float)[] Patas(Tipo t) =>
        t switch { Tipo.Trituradora or Tipo.Compuerta => Cuatro(.28f, .50f), Tipo.Sierra => Cuatro(.28f, .64f), Tipo.Horno => Cuatro(.28f, .58f), Tipo.Ensambladora => Cuatro(.28f, .60f), Tipo.Taladro => new[] { (.28f, .70f), (-.28f, .70f) }, Tipo.Cinta => new[] { (.28f, .72f), (-.28f, .72f), (.28f, -.72f), (-.28f, -.72f) }, Tipo.Clasificador => new[] { (.345f, .345f), (-.345f, .345f), (.345f, -.345f), (-.345f, -.345f) }, Tipo.CurvaD => new[] { (-.28f, -.6f), (.28f, -.6f), (.6f, -.28f), (.6f, .28f), (-.02f, .02f) }, _ => new[] { (.28f, -.6f), (-.28f, -.6f), (-.6f, -.28f), (-.6f, .28f), (.02f, .02f) } };
    private static (float, float)[] Cuatro(float x, float z) => new[] { (x, z), (-x, z), (x, -z), (-x, -z) };

    private static float Baja(Transform yo, Vector3 p)
    {
        float d = Suelo(yo, p - Vector3.up * .15f);
        return d > 0 ? d + .20f : Alto;
    }

    private static float Suelo(Transform yo, Vector3 p)
    {
        float m = 9;
        foreach (var h in Physics.RaycastAll(p, Vector3.down, 1.6f, ~0, QueryTriggerInteraction.Ignore))
            if (h.collider != null
            && h.distance < m
            && !h.collider.transform.IsChildOf(yo)
            && h.collider.GetComponentInParent<CharacterController>() == null
            && h.collider.GetComponentInParent<Rigidbody>() == null)
                m = h.distance;
        return m < 9 ? m : 0;
    }

    /// <summary>Banda y dos barandas entre una punta y la otra.</summary>
    private static Mesh Tramo(Transform r, Marco a, Marco b)
    {
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var goma = new List<int>();
        var verde = new List<int>();
        Vector3 P(Marco m, float x, float y) => r.InverseTransformPoint(m.P + new Vector3(m.D.z, 0, -m.D.x) * x + Vector3.up * y);
        void Cara(List<int> t, Vector3 p, Vector3 q, Vector3 s, Vector3 u)
        {
            var w = Vector3.Cross(q - p, s - p).normalized;
            int i = v.Count;
            v.Add(p);
            v.Add(q);
            v.Add(s);
            v.Add(u);
            for (int k = 0; k < 4; k++)
                n.Add(w);
            t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        void Barra(List<int> t, float x0, float x1, float y0, float y1)
        {
            Vector3 a0 = P(a, x0, y0), a1 = P(a, x0, y1), a2 = P(a, x1, y1), a3 = P(a, x1, y0), b0 = P(b, x0, y0), b1 = P(b, x0, y1), b2 = P(b, x1, y1), b3 = P(b, x1, y0);
            Cara(t, a1, b1, b2, a2);
            Cara(t, a0, a3, b3, b0);
            Cara(t, a0, b0, b1, a1);
            Cara(t, a3, a2, b2, b3);
            Cara(t, a0, a1, a2, a3);
            Cara(t, b0, b3, b2, b1);
        }
        Barra(goma, -.29f, .29f, -.03f, .0012f);
        Barra(verde, -.3415f, -.2885f, -.1065f, .0265f);
        Barra(verde, .2885f, .3415f, -.1065f, .0265f);
        Vector2[] Uv()
        {
            var o = P(a, 0, 0);
            var d = P(b, 0, 0) - o;
            d.y = 0;
            d = d.sqrMagnitude < .0001f ? Vector3.forward : d.normalized;
            var u = new Vector2[v.Count];
            for (int i = 0; i < u.Length; i++)
            {
                var w = v[i] - o;
                u[i] = new Vector2((w.x * d.z - w.z * d.x + w.y) * 2, Vector3.Dot(w, d) * 2);
            }
            return u;
        }
        var m = new Mesh { name = "IngenieriaTramo" };
        m.vertices = v.ToArray();
        m.normals = n.ToArray();
        m.uv = Uv();
        m.subMeshCount = 2;
        m.SetTriangles((Il2CppStructArray<int>)goma.ToArray(), 0);
        m.SetTriangles((Il2CppStructArray<int>)verde.ToArray(), 1);
        m.RecalculateTangents();
        m.RecalculateBounds();
        return m;
    }

    /// <summary>La boca de un almacén: la cinta sigue hasta la pared por dentro de un ducto con cortina de caucho, marco y patas propias. «a» es la punta de la cinta y «b» la pared.</summary>
    private static Mesh Capucha(Transform r, Marco a, Marco b, float piso)
    {
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var uv = new List<Vector2>();
        var t = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        float largo = Vector3.Distance(a.P, b.P);
        // z: 0 es la punta de la cinta, 1 la pared; negativo, encima de la cinta (en metros)
        Vector3 P(float x, float y, float z)
        {
            var (o, d) = z <= 0 ? (a.P + a.D * z, a.D) : (Vector3.Lerp(a.P, b.P, z), Vector3.Slerp(a.D, b.D, z));
            return r.InverseTransformPoint(o + new Vector3(d.z, 0, -d.x) * x + Vector3.up * y);
        }
        void Cara(int m, Vector3 p, Vector3 q, Vector3 s, Vector3 u)
        {
            var w = Vector3.Cross(q - p, s - p).normalized;
            int i = v.Count;
            v.Add(p);
            v.Add(q);
            v.Add(s);
            v.Add(u);
            float l = Vector3.Distance(p, q), h = Vector3.Distance(q, s);
            uv.Add(Vector2.zero);
            uv.Add(new Vector2(0, l * 2));
            uv.Add(new Vector2(h * 2, l * 2));
            uv.Add(new Vector2(h * 2, 0));
            for (int k = 0; k < 4; k++)
                n.Add(w);
            t[m].AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        void Caja(int m, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            Vector3 a0 = P(x0, y0, z0), a1 = P(x0, y1, z0), a2 = P(x1, y1, z0), a3 = P(x1, y0, z0), b0 = P(x0, y0, z1), b1 = P(x0, y1, z1), b2 = P(x1, y1, z1), b3 = P(x1, y0, z1);
            Cara(m, a1, b1, b2, a2);
            Cara(m, a0, a3, b3, b0);
            Cara(m, a0, b0, b1, a1);
            Cara(m, a3, a2, b2, b3);
            Cara(m, a0, a1, a2, a3);
            Cara(m, b0, b3, b2, b1);
        }
        void Doble(int m, float x, float an, float y0, float y1, float z0, float z1)
        {
            Caja(m, -x - an, -x, y0, y1, z0, z1);
            Caja(m, x, x + an, y0, y1, z0, z1);
        }
        const float De = -.30f, Al = .50f;
        if (largo > .02f)
        {
            Caja(0, -.29f, .29f, -.03f, .0008f, -.02f, 1);
            Doble(1, .2885f, .053f, -.1065f, .0265f, -.02f, 1);
        }
        Doble(2, .345f, .022f, -.13f, Al, De, 0);
        Caja(2, -.367f, .367f, Al, Al + .022f, De, 0);
        if (largo > .01f)
        {
            Doble(2, .345f, .022f, -.13f, Al, 0, 1);
            Caja(2, -.367f, .367f, Al, Al + .022f, 0, 1);
        }     // el ducto
        Doble(1, .335f, .055f, -.15f, Al + .05f, De - .03f, De + .03f);
        Caja(1, -.39f, .39f, Al - .02f, Al + .05f, De - .03f, De + .03f);
        Caja(3, -.10f, .10f, Al + .005f, Al + .028f, De - .036f, De - .030f);     // el marco de la entrada, con su lucecita
        if (largo > .05f)
        {
            float z = 1 - .04f / largo;
            Doble(1, .335f, .085f, -.20f, Al + .08f, z, 1);
            Caja(1, -.42f, .42f, Al - .02f, Al + .08f, z, 1);
            Caja(1, -.42f, .42f, -.20f, -.11f, z, 1);
        }     // la pestaña contra la pared
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2) * .132f, z = De + .03f + (i & 1) * .008f;
            Caja(0, x - .061f, x + .061f, .075f + i % 3 * .008f, Al, z, z + .010f);
        }
        Doble(2, .345f, .045f, -piso, -.13f, De + .03f, De + .075f);     // la cortina y las patas
        var g = new Mesh { name = "IngenieriaBoca" };
        g.vertices = v.ToArray();
        g.normals = n.ToArray();
        g.uv = uv.ToArray();
        g.subMeshCount = 4;
        for (int i = 0; i < 4; i++)
            g.SetTriangles((Il2CppStructArray<int>)t[i].ToArray(), i);
        g.RecalculateTangents();
        g.RecalculateBounds();
        return g;
    }
}
