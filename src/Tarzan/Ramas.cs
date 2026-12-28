// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Aparta el follaje del árbol donde uno está colgado, solo para uno mismo, para poder ver hacia dónde saltar.
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
namespace Tarzan;

internal static class Ramas
{
    private static GameObject _de;
    private static float _alto;
    private static readonly int _limite = Shader.PropertyToID("_BranchHeightLimit");
    private static MaterialPropertyBlock _b;

    internal static void Olvidar()
    {
        _de = null;
        _alto = 0;
    }

    /// <summary>Quita las ramas hasta esa altura del árbol. Con null, las devuelve.</summary>
    internal static void Apartar(Arbol a, float alto)
    {
        var g = a?.T == null ? null : a.T.gameObject;
        if (g != _de)
        {
            if (_de != null)
                Pon(_de, 0);
            _de = g;
            _alto = 0;
        }
        if (g == null)
            return;
        alto = Mathf.Ceil(alto);
        if (Mathf.Abs(alto - _alto) < .5f) return;
        _alto = alto;
        Pon(g, alto);
    }

    private static void Pon(GameObject g, float alto)
    {
        _b ??= new MaterialPropertyBlock();
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true))
        {
            Il2CppReferenceArray<Material> l = r.sharedMaterials;
            for (int i = 0; i < l.Length; i++)
            {
                if (l[i] == null || !l[i].HasProperty(_limite))
                    continue;
                r.GetPropertyBlock(_b, i);
                _b.SetFloat(_limite, alto);
                r.SetPropertyBlock(_b, i);
            }
        }
    }
}
