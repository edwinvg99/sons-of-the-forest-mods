// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Va junto al ItemRenderable del juego: cuando el juego carga el modelo base, le pone la malla de la azada. Sirve en la mochila, la mesa, la mano y el suelo.
using System;
using Endnight.Rendering;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using Sons.Items.Core;
using UnityEngine;
namespace Agricultura;

public class AzadaVista : MonoBehaviour
{
    public AzadaVista(IntPtr p) : base(p) { }
    internal static int Puestas;

    public void Awake()
    {
        try
        {
            var r = GetComponent<AssetReferenceRenderable>();
            if (r == null)
                return;
            Action<Transform> a = Poner;
            r.AddOnRenderableLoadedListener(a, true);
        }
        catch (Exception ex) { RLog.Error("[Agro] vista: " + ex); }
    }

    private void Poner(Transform t)
    {
        try
        {
            if (t == null || t.Find("AzadaMalla") != null)
                return;
            MeshRenderer primero = null;
            var caja = new Bounds();
            bool hay = false;
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                var f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null)
                    continue;
                if (primero == null)
                {
                    primero = r;
                    caja = f.sharedMesh.bounds;
                    hay = true;
                }
            }
#if PRUEBA
            if (hay)
                RLog.Msg($"[Agro] {transform.root.name}/{transform.parent?.name}: base {t.name} malla {primero.name} caja {caja.min.ToString("F2")} a {caja.max.ToString("F2")} pieza p{primero.transform.localPosition.ToString("F2")} r{primero.transform.localEulerAngles.ToString("F0")}");
#endif
            if (!hay) return;
            var malla = Modelo.Malla(caja);
            // Pieza propia: el juego le cambia los materiales a la original (sangre, baño de oro), así que esa solo se apaga.
            var g = new GameObject("AzadaMalla") { layer = primero.gameObject.layer };
            g.transform.SetParent(primero.transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = malla;
            g.AddComponent<MeshRenderer>().sharedMaterials = Modelo.Materiales();
            g.transform.SetParent(t, true);
            var lod = t.GetComponentInChildren<LODGroup>(true);
            if (lod != null)
                lod.enabled = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                if (r.name != "AzadaMalla")
                    r.enabled = false;
            foreach (var c in t.GetComponentsInChildren<MeshCollider>(true)) c.sharedMesh = malla;
            Puestas++;
        }
        catch (Exception ex) { RLog.Error("[Agro] poner: " + ex); }
    }
}
