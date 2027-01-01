// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using System;
using RedLoader;
using Sons.Inventory;
using Sons.Items.Core;
using UnityEngine;
namespace Agricultura;
/// <summary>Va junto al ItemRenderable del juego: cuando el juego carga la pieza original, le pone la forma de la nuestra. El aspecto de la arepa (cruda, asada, quemada) lo cambia el propio juego.</summary>
public class ComidaVista : MonoBehaviour
{
    public ComidaVista(IntPtr p) : base(p) { }

    public void Awake()
    {
        try
        {
            var r = GetComponent<Endnight.Rendering.AssetReferenceRenderable>();
            if (r == null)
                return;
            Action<Transform> a = Poner;
            r.AddOnRenderableLoadedListener(a, true);
        }
        catch (Exception ex)
        {
            RLog.Error("[Agro] vista de comida: " + ex);
        }
    }

    private void Poner(Transform t)
    {
        try
        {
            if (t == null)
                return;
            if (t.parent == transform.parent)
            {
                t.localPosition = transform.localPosition;
                t.localRotation = transform.localRotation;
            }    // en la mochila el juego la pone al lado, no adentro
            var ir = GetComponent<ItemRenderable>();
            var o = ir == null ? null : Objetos.De(ir._itemId);
            var puesto = GetComponentInParent<InventoryLayoutItem>();
            if (o?.Lata != null)
            {
                var c = Latas.Vestir(t, o.Lata);
                if (c == null)
                {
                    RLog.Warning("[Agro] no pude vestir " + o.Clave);
                    return;
                }
                if (puesto != null)
                    puesto.ForceNewVisuals(t);
                Prueba(t, c);
                return;
            }
            var malla = Dibujo.Malla(o == null ? "arepa" : o.Monton != null && puesto != null ? o.Monton : o.Malla);
            MeshRenderer primero = null;
            MeshRenderer cuerpo = null;
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name == "Flask")
                    cuerpo = r;     // la cantimplora trae la tapa primero, y esa gira al abrirse: lo nuestro va en el cuerpo
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                var f = r.GetComponent<MeshFilter>();
                if (f == null)
                    continue;
                if (primero == null && (cuerpo == null || r == cuerpo))
                {
                    primero = r;
                    f.sharedMesh = malla;
                    if (r.transform != t)
                    {
                        r.transform.localPosition = Vector3.zero;
                        r.transform.localRotation = Quaternion.identity;
                        r.transform.localScale = Vector3.one;
                    }
                }
                else
                {
                    r.enabled = false;
                    if (cuerpo != null)
                        f.sharedMesh = null;
                }
            }     // la tapa la vuelve a prender la animación: se le quita la forma
            if (primero == null)
                return;
            var lod = t.GetComponentInChildren<LODGroup>(true);
            if (lod != null)
                lod.enabled = false;
            foreach (var c in t.GetComponentsInChildren<MeshCollider>(true))
                c.sharedMesh = malla;
            if (o != null)
            {
                foreach (var r in t.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    r.enabled = false;
                bool otra = primero.sharedMaterial != o.Mat;
                primero.sharedMaterial = o.Mat;
                if (otra && puesto != null)
                    puesto.ForceNewVisuals(t);
                Prueba(t, primero);
                return;
            }     // el juego recicla las piezas: sin pedirle que olvide el aspecto anterior, al pasar el cursor volvía el de otro objeto
            var m = primero.sharedMaterial;
            bool nuestra = m != null && m.name.StartsWith("Agro_");
            if (!nuestra)
                primero.sharedMaterial = Arepa.Cruda;
            // si cambió de estado con el cursor encima, la mochila le devuelve el aspecto viejo al quitarlo: aquí se corrige y se le pide que olvide el anterior
            var acceso = puesto != null ? null : GetComponentInParent<QuickSelectLayoutItem>();
            var va = Arepa.Aspecto(puesto != null ? puesto.ItemInstance : acceso != null ? acceso.ItemInstance : null);
            if (va != null && !primero.sharedMaterial.name.StartsWith(va.name))
            {
                primero.sharedMaterial = va;
                if (nuestra && puesto != null)
                    puesto.ForceNewVisuals(t);
            }
            Prueba(t, primero);
        }
        catch (Exception ex) { RLog.Error("[Agro] poner comida: " + ex); }
    }

    [System.Diagnostics.Conditional("PRUEBA")]
    private void Prueba(Transform t, MeshRenderer r) =>
        RLog.Msg($"[Agro] vista en {transform.root.name}/{transform.parent?.name}: base {t.name}, pieza {r.name} e{r.transform.lossyScale.x:F2}, {r.sharedMaterial?.name}");
}
