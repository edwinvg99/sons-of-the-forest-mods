// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Apagar y prender todos los mods de una vez, sin salir de la partida. No se quita ninguno: lo que hay construido y lo que se lleva encima sigue ahí y se sigue guardando,
// pero nada corre ni se dibuja. Cada mod dice qué hay que recoger al apagarse; el resto (cuadros, dibujos y parches) lo hace el dueño del panel.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RedLoader;
using SonsSdk;
using UnityEngine;
namespace Comun;

internal static class Interruptor
{
    private const string Estado = "edwingg.apagados", Lista = "edwingg.interruptor", Otros = "edwingg.interruptor.otros", Sigue = "edwingg.interruptor.mientras";

    /// <summary>Todos los mods están apagados.</summary>
    internal static bool Apagados
    {
        get => AppDomain.CurrentDomain.GetData(Estado) is true;
        private set => AppDomain.CurrentDomain.SetData(Estado, value);
    }

    /// <summary>Si no es nulo, también se apagan los mods de otros autores, menos estos. Solo lo pide quien los tiene probados.</summary>
    internal static string[] Ajenos
    {
        get => AppDomain.CurrentDomain.GetData(Otros) as string[];
        set => AppDomain.CurrentDomain.SetData(Otros, value);
    }

    /// <summary>Lo que hay que seguir haciendo en cada cuadro aunque estén apagados.</summary>
    internal static Action Mientras
    {
        get => AppDomain.CurrentDomain.GetData(Sigue) as Action;
        set => AppDomain.CurrentDomain.SetData(Sigue, value);
    }

    /// <summary>Ahora mismo hay cosas desenganchadas.</summary>
    internal static bool Suelto => _pasos.Count + _vistas.Count + _parches.Count > 0;

    /// <summary>Lo que recoge este mod al apagarse y lo que hace al volver. «quedan»: los parches que no se quitan nunca («Clase» o «Clase.Metodo»; «*» es el mod entero), porque cuidan la partida guardada o las cosas que ya existen.</summary>
    internal static void Crear(string id, Action apaga = null, Action prende = null, params string[] quedan)
    {
        var d = AppDomain.CurrentDomain;
        if (d.GetData(Lista) is not List<object[]> l)
            d.SetData(Lista, l = new List<object[]>());
        l.RemoveAll(x => (string)x[0] == id);
        l.Add(new object[] { id, apaga, prende, quedan, typeof(Interruptor).Assembly });
    }

    // ---------- solo el dueño del panel ----------
    private static readonly List<(MelonEvent E, LemonAction A, int P)> _pasos = new();
    private static readonly List<Behaviour> _vistas = new();
    private static readonly List<(MethodBase De, Patch P, int Como)> _parches = new();
    private static Dictionary<Assembly, string[]> _toca;
    private static List<object[]> Dichos => AppDomain.CurrentDomain.GetData(Lista) as List<object[]> ?? new();
    // Lo que nunca se suelta, sea de quien sea: los paquetes perdidos, lo que se guarda y las hojas del libro de planos.
    private static readonly string[] Siempre = { "PaquetePerdido", "RedMod", "Planos" };

    private static bool Delicado(MethodBase m)
    {
        string n = (m.DeclaringType?.Name ?? "") + "." + m.Name;
        foreach (var q in new[] { "Save", "Serializ", "Bolt", "Packet", "BlueprintBook", "Localiz" })
            if (n.Contains(q, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    private static void Contar()
    {
        _toca = new();
        foreach (var m in ModBase.RegisteredMelons)
        {
            var a = m.ModAssembly;
            if (a == null || _toca.ContainsKey(a))
                continue;
            bool mio = a.GetType("Comun.Interruptor") != null;
            string n = a.GetName().Name;
            if (!mio
            && (Ajenos == null || Ajenos.Contains(n) || n is "SonsSdk" or "RedLoader" or "OptionalDependAPI"))
                continue;
            var q = Dichos.Find(x => (Assembly)x[4] == a)?[3] as string[] ?? Array.Empty<string>();
            if (!q.Contains("*"))
                _toca[a] = q;
        }
    }

    private static bool Suelta(MethodInfo m)
    {
        var t = m?.DeclaringType;
        if (t == null || !_toca.TryGetValue(t.Assembly, out var q))
            return false;
        string c = t.Name, x = c + "." + m.Name;
        return !Siempre.Contains(c) && !q.Contains(c) && !q.Contains(x);
    }

    private static IEnumerable<MelonEvent> Eventos()
    {
        yield return GlobalEvents.OnUpdate;
        yield return GlobalEvents.OnLateUpdate;
        yield return GlobalEvents.OnFixedUpdate;
        yield return GlobalEvents.OnGUI;
        yield return SdkEvents.OnInWorldUpdate;
    }

    /// <summary>Lo que los mods tienen corriendo por su cuenta. Se busca solo en los objetos que no son de ningún mundo, y solo lo activo: ahí están también los moldes de lo que se construye, inactivos, y esos no se tocan (lo que se hiciera después nacería apagado).</summary>
    private static List<Behaviour> Vistas()
    {
        var r = new List<Behaviour>();
        var t = new HashSet<IntPtr>(_toca.Keys.SelectMany(Tipos).Select(x => Il2CppInterop.Runtime.Il2CppClassPointerStore.GetNativeClassPointer(x)));
        var o = new GameObject("edwinggBusca");
        UnityEngine.Object.DontDestroyOnLoad(o);
        try
        {
            foreach (var g in o.scene.GetRootGameObjects())
            {
                if (g == null || !g.activeInHierarchy)
                    continue;
                foreach (var v in g.GetComponentsInChildren<MonoBehaviour>(false))
                    if (v != null
                    && v.enabled
                    && t.Contains(Il2CppInterop.Runtime.IL2CPP.il2cpp_object_get_class(v.Pointer)))
                        r.Add(v);
            }
        }
        catch (Exception ex)
        {
            RLog.Warning("[Panel] views: " + ex.Message);
        }
        UnityEngine.Object.Destroy(o);
        return r;
    }

    /// <summary>Se puede repetir: recoge solo lo que haya aparecido desde la última vez. «limpia» llama además a lo que cada mod recoge.</summary>
    internal static string Apagar(bool limpia)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Apagados = true;
        Contar();
        if (limpia)
            foreach (var x in Dichos.ToArray())
                try
                {
                    long t0 = sw.ElapsedMilliseconds;
                    (x[1] as Action)?.Invoke();
                    if (sw.ElapsedMilliseconds - t0 > 60)
                        RLog.Msg($"[Panel] {x[0]}: {sw.ElapsedMilliseconds - t0} ms");
                }
                catch (Exception ex)
                {
                    RLog.Warning($"[Panel] {x[0]} off: {ex}");
                }
        int a = 0, b = 0, c = 0;
        foreach (var e in Eventos())
            foreach (var s in e.GetSubscribers())
            {
                var m = s.del?.Method;
                if (m == null
                || s.unsubscribeOnFirstInvocation
                || m.DeclaringType == null
                || !_toca.ContainsKey(m.DeclaringType.Assembly)
                || m.DeclaringType == typeof(Manual))
                    continue;
                e.Unsubscribe(s.del);
                _pasos.Add((e, s.del, s.priority));
                a++;
            }
        long m1 = sw.ElapsedMilliseconds;
        foreach (var v in Vistas())
        {
            v.enabled = false;
            _vistas.Add(v);
            b++;
        }
        long antes = sw.ElapsedMilliseconds;
        foreach (var m in HarmonyLib.Harmony.GetAllPatchedMethods().ToArray())
        {
            if (m.DeclaringType == null
                || Delicado(m)
                || ModBase.RegisteredMelons.Any(x => x.ModAssembly == m.DeclaringType.Assembly))
                continue;
            var i = HarmonyLib.Harmony.GetPatchInfo(m);
            if (i == null)
                continue;
            int como = 0;
            foreach (var g in new[] { i.Prefixes, i.Postfixes, i.Finalizers })
            {
                foreach (var p in g.OrderBy(x => x.index).ToArray())
                    if (Suelta(p.PatchMethod))
                        try
                        {
                            new HarmonyLib.Harmony(p.owner).Unpatch(m, p.PatchMethod);
                            _parches.Add((m, p, como));
                            c++;
                        }
                        catch (Exception ex)
                        {
                            RLog.Warning($"[Panel] {m.DeclaringType.Name}.{m.Name}: {ex.Message}");
                        }
                como++;
            }
        }
        if (a + b + c == 0)
            return null;
        string r = $"mods off: {_toca.Count} mods, {a} loops, {b} views, {c} hooks in {sw.ElapsedMilliseconds} ms (mods {m1}, views {antes - m1})";
        RLog.Msg("[Panel] " + r);
        return r;
    }

    /// <summary>«sigue»: al salir del mundo se engancha todo otra vez, para que el próximo cargue completo, pero siguen apagados.</summary>
    internal static string Prender(bool sigue = false)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int n = 0;
        foreach (var (m, p, como) in _parches) try
            {
                var h = new HarmonyMethod(p.PatchMethod) { priority = p.priority, before = p.before, after = p.after };
                new HarmonyLib.Harmony(p.owner).Patch(m, prefix: como == 0 ? h : null, postfix: como == 1 ? h : null, finalizer: como == 2 ? h : null);
                n++;
            }
            catch (Exception ex)
            {
                RLog.Error($"[Panel] {m.DeclaringType?.Name}.{m.Name}: {ex.Message}");
            }
        int v = 0;
        foreach (var x in _vistas)
            try
            {
                if (x != null)
                {
                    x.enabled = true;
                    v++;
                }
            }
            catch { }
        if (!sigue)
            Apagados = false;
        foreach (var (e, a, p) in _pasos) e.Subscribe(a, p);
        string r = $"mods on: {_pasos.Count} loops, {v} views, {n}/{_parches.Count} hooks in {sw.ElapsedMilliseconds} ms";
        _parches.Clear();
        _vistas.Clear();
        _pasos.Clear();
        if (!sigue)
            foreach (var x in Dichos.ToArray())
                try
                {
                    (x[2] as Action)?.Invoke();
                }
                catch (Exception ex)
                {
                    RLog.Warning($"[Panel] {x[0]} on: {ex}");
                }
        RLog.Msg("[Panel] " + r);
        return r;
    }

    /// <summary>Si al entrar ya estaban apagados.</summary>
    internal static void Recordar(bool apagados) => Apagados = apagados;
    private static readonly Dictionary<Assembly, Type[]> _tipos = new();

    private static Type[] Tipos(Assembly a)
    {
        if (_tipos.TryGetValue(a, out var l))
        {
            if (l.All(t => Il2CppInterop.Runtime.Injection.ClassInjector.IsTypeRegisteredInIl2Cpp(t)))
                return l;
        }
        else
        {
            Type[] t;
            try
            {
                t = a.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                t = ex.Types.Where(x => x != null).ToArray();
            }
            _tipos[a] = l = t.Where(x => x.Name != "ManualVista" && !x.IsAbstract && EsVista(x)).ToArray();
        }
        return l.Where(t => Il2CppInterop.Runtime.Injection.ClassInjector.IsTypeRegisteredInIl2Cpp(t)).ToArray();
    }

    private static bool EsVista(Type t)
    {
        try
        {
            return typeof(MonoBehaviour).IsAssignableFrom(t);
        }
        catch
        {
            return false;
        }
    }
#if PRUEBA
    /// <summary>Para las pruebas: todo lo que hay enganchado, y qué se soltaría.</summary>
    internal static IEnumerable<string> Ver()
    {
        Contar();
        foreach (var e in Eventos())
            foreach (var s in e.GetSubscribers())
                yield return $"PASO {s.del?.Method.DeclaringType?.Assembly.GetName().Name} {s.del?.Method.DeclaringType?.Name}.{s.del?.Method.Name} {(s.del?.Method.DeclaringType is { } d && _toca.ContainsKey(d.Assembly)
                ? "se suelta"
                : "queda")}";
        foreach (var t in _toca.Keys.SelectMany(Tipos))
        {
            var l = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.From(t));
            for (int i = 0; i < l.Length; i++)
            {
                var v = l[i].TryCast<Behaviour>();
                if (v != null)
                    yield return $"VISTA {t.Assembly.GetName().Name} {t.Name} en {v.gameObject.name} escena {v.gameObject.scene.name} prendida {v.enabled} {v.gameObject.activeInHierarchy}";
            }
        }
        foreach (var m in HarmonyLib.Harmony.GetAllPatchedMethods().ToArray())
        {
            var i = HarmonyLib.Harmony.GetPatchInfo(m);
            if (i == null)
                continue;
            foreach (var (g, q) in new[] { (i.Prefixes, "antes"), (i.Postfixes, "despues"), (i.Finalizers, "final"), (i.Transpilers, "cambia") }) foreach (var p in g)
                yield return $"PARCHE {p.PatchMethod.DeclaringType?.Assembly.GetName().Name} {p.PatchMethod.DeclaringType?.Name}.{p.PatchMethod.Name} {q} {m.DeclaringType?.Name}.{m.Name} {(q != "cambia"
                && !Delicado(m)
                && Suelta(p.PatchMethod)
                && !ModBase.RegisteredMelons.Any(x => x.ModAssembly == m.DeclaringType?.Assembly)
                ? "se suelta"
                : "queda")}";
        }
    }
#endif
}
