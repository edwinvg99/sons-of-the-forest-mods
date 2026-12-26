// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El altar de sangre que se construye en la base para encantar armas.
using System;
using System.Collections.Generic;
using Comun;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Planos;
namespace NocheRoja;

public class Altar : MonoBehaviour
{
    public Altar(IntPtr p) : base(p) { }
    internal static readonly List<Altar> Todos = new();
    private void OnEnable() =>
    Todos.Add(this);
    private void OnDisable() =>
    Todos.Remove(this);

    /// <summary>¿Lo tengo al frente?</summary>
    internal static bool Cerca()
    {
        var c = LocalPlayer.MainCamTr;
        if (Ventana.Abierta || c == null || LocalPlayer.IsInInventory)
            return false;
        foreach (var o in Todos)
        {
            if (o == null)
                continue;
            var d = o.transform.position + Vector3.up * .9f - c.position;
            if (d.sqrMagnitude < 9f && Vector3.Angle(c.forward, d) < 40f)
                return true;
        }
        return false;
    }

    internal static bool Junto()
    {
        var y = LocalPlayer.Transform;
        foreach (var o in Todos)
            if (o != null && (o.transform.position - y.position).sqrMagnitude < 20f)
                return true;
        return false;
    }
}
internal static class Obra
{
    internal const int Id = 21951, Calavera = 430;

    internal static void Entrar()
    {
        try
        {
            Planos.Entrar("NocheRoja", () => T("Noche roja", "Blood moon"), Hacer);
        }
        catch (Exception ex)
        {
            RLog.Error("[Noche] altar: " + ex);
        }
    }

    private static void Hacer()
    {
        Vista.Modelos_();
        var r = Copiar(Id, Mesa, "altar", T("Altar de sangre", "Blood altar"), out var nodo, out var hecho);
        var ing = nodo.Find("Ingredients");
        Borrar(ing);
        GameObject P(Transform t, string n, float x, float y, float z, float g, float e = 1f) => Modelos.Poner(t, n, new Vector3(-x, y, -z), Quaternion.Euler(0, g + 180, 0), e);
        const float A = .87f;
        GameObject Mesa_(Transform t) => P(t, "mesa", 0, 0, 0, 0);
        GameObject Est(Transform t) => P(t, "estatua", 0, 0, .62f, 180, .92f);
        GameObject L(Transform t, int i) => P(t, i == 0 ? "lapida0" : "lapida1", i == 0 ? -1.02f : 1.02f, -.05f, .52f, i == 0 ? 12 : -12, .8f);
        GameObject C(Transform t, int i) => P(t, "calavera", i == 0 ? -.34f : .34f, A, -.05f, i == 0 ? 165 : 195, .95f);
        GameObject V(Transform t, int i) => P(t, "vela", i == 0 ? -.72f : .72f, A, .08f, i * 60);
        var me = Mesa_(ing);
        var es = Est(ing);
        var l0 = L(ing, 0);
        var l1 = L(ing, 1);
        var c0 = C(ing, 0);
        var c1 = C(ing, 1);
        var v0 = V(ing, 0);
        var v1 = V(ing, 1);
        Pide(r, nodo, (Piedra, new[] { me, es, l0, l1 }), (Calavera, new[] { c0, c1 }), (Tela, new[] { v0, v1 }));
        Medida(nodo, hecho, new Vector3(2.1f, 1.8f, 1.3f));
        var ver = hecho.Find("Renderables");
        Borrar(ver);
        Mesa_(ver);
        Est(ver);
        for (int i = 0; i < 2; i++)
        {
            L(ver, i);
            C(ver, i);
            V(ver, i);
            float x = i == 0 ? -.72f : .72f;
            Modelos.Pieza(ver, "Llama", Modelos.Esfera, Modelos.Brillo(new Color(1f, .22f, .06f), 5f), new Vector3(x, A + .345f, -.08f), Quaternion.identity, new Vector3(.022f, .055f, .022f));
        }
        hecho.gameObject.AddComponent<Altar>();
        Agregar(r, () => T("Cambia almas por encantos para tus armas, refuerzos y provisiones.", "Trade souls for weapon enchantments, upgrades and supplies."));
    }
}
