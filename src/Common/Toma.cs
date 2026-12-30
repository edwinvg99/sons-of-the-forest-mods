// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La toma del cable. En el juego el cable se engancha apuntando a un punto chiquito; en los aparatos nuevos ese punto quedaba tapado por el aparato.
// Aquí se saca a un lado, a la altura de la mano, y se le pone una cajita para que se vea dónde va.
using UnityEngine;
namespace Comun;

internal static class Toma
{
    private static Mesh _cubo, _tubo;
    private static Material _gris, _cobre, _madera;

    private static Mesh De(PrimitiveType t)
    {
        var g = GameObject.CreatePrimitive(t);
        var m = g.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(g);
        return m;
    }

    private static Material Mat(string n, Color c, float liso, float metal)
    {
        var m = new Material(Shader.Find("HDRP/Lit")) { name = "Toma_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", liso);
        m.SetFloat("_Metallic", metal);
        return m;
    }

    private static void Pieza(Transform p, Mesh m, Material mat, Vector3 q, Quaternion r, Vector3 e)
    {
        var g = new GameObject("Toma");
        var t = g.transform;
        t.SetParent(p, false);
        t.localPosition = q;
        t.localRotation = r;
        t.localScale = e;
        g.AddComponent<MeshFilter>().sharedMesh = m;
        var v = g.AddComponent<MeshRenderer>();
        v.sharedMaterial = mat;
        v.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>El cable del juego llega a «en» y se sigue conectando apuntando donde quedó la toma, a la altura de la mano.</summary>
    internal static void Subir(Transform hecho, Vector3 en)
    {
        var h = hecho.Find("WireHookPoint");
        if (h == null)
            return;
        var baja = h.localPosition - en;
        h.localPosition = en;
        var c = h.GetComponent<CapsuleCollider>();
        if (c != null)
            c.center = baja;
    }

    /// <param name="hecho">El aparato ya construido.</param><param name="ver">Donde van sus dibujos.</param>
    /// <param name="en">Dónde queda la toma, en metros desde el centro del piso.</param><param name="poste">Si lleva su propio palito hasta el piso.</param>
    internal static void Poner(Transform hecho, Transform ver, Vector3 en, bool poste, bool caja = true)
    {
        var h = hecho.Find("WireHookPoint");
        if (h == null)
            return;
        h.localPosition = en;
        h.localRotation = Quaternion.identity;
        var c = h.GetComponent<CapsuleCollider>();
        if (c != null)
        {
            c.center = Vector3.zero;
            c.radius = .14f;
            c.height = .34f;
            c.direction = 1;
        }
        if (!caja)
            return;
        if (_cubo == null)
        {
            _cubo = De(PrimitiveType.Cube);
            _tubo = De(PrimitiveType.Cylinder);
        }
        if (_gris == null)
            _gris = Mat("gris", new Color(.30f, .32f, .33f), .4f, .1f);
        if (_cobre == null)
            _cobre = Mat("cobre", new Color(.72f, .36f, .16f), .6f, .3f);
        if (_madera == null)
            _madera = Mat("madera", new Color(.24f, .17f, .11f), .1f, 0);
        if (poste)
            Pieza(ver, _tubo, _madera, new Vector3(en.x, (en.y - .22f) / 2, en.z), Quaternion.identity, new Vector3(.055f, (en.y + .22f) / 2, .055f));
        Pieza(ver, _cubo, _gris, en, Quaternion.identity, new Vector3(.13f, .17f, .11f));
        Pieza(ver, _tubo, _cobre, en + new Vector3(0, .10f, 0), Quaternion.identity, new Vector3(.055f, .03f, .055f));
        Pieza(ver, _tubo, _cobre, en - new Vector3(0, 0, 0), Quaternion.Euler(0, 0, 90), new Vector3(.06f, .074f, .06f));
        Pieza(ver, _tubo, _cobre, en, Quaternion.Euler(90, 0, 0), new Vector3(.06f, .064f, .06f));
    }
}
