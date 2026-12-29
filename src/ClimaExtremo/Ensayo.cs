#if PRUEBA
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using RedLoader;
using Sons.Atmosphere;
using TheForest.World;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
namespace ClimaExtremo;

internal static class Ensayo
{
    private static Volume _v;
    private static Fog _f;
    private static readonly Dictionary<int, float> _y = new();

    internal static bool Orden(string[] a)
    {
        var w = WeatherSystem.Instance;
        var y = LocalPlayer.Transform;
        float F(int i) => Ordenes.F(a[i]);
        switch (a[0])
        {
            case "info":
                Ordenes.Dice($"lluvia {w.CurrentRainType} llueve {w.IsRaining} nieva {w.IsSnowing} viento {w._windIntensity} {w._windDirection} nubes {w.CloudStateValue} estación {SeasonsManager.ActiveSeason} temp {TemperatureManager.Instance._currentAmbientTemperature}");
                var wm = WindManager._instance;
                Ordenes.Dice($"viento mult {wm._stormIntensityMultiplier} aplicado {wm._appliedStormIntensityMultiplier} trabado {wm._lock} zona {wm._windZone.windMain} remap {wm._remap}");
                var sn = SnowHeightManager.Instance;
                Ordenes.Dice($"nieve altura {sn.CurrentSnowHeight} cantidad {sn.CurrentSnowAmount} rango {sn.CurrentSnowFadeRange} factor {sn._currentWinterFactor}");
                foreach (var o in Resources.FindObjectsOfTypeAll<Crest.OceanRenderer>())
                    Ordenes.Dice($"mar {o.name} y {o.transform.position.y} nivel {o.GetSeaLevel()} raíz {o.transform.root.name} activo {o.gameObject.activeInHierarchy}");
                Ordenes.Dice($"nivel según el juego {Sons.Physics.WaterLevelSensor.GetOceanSeaLevel()} defecto {Sons.Physics.WaterLevelSensor.DefaultWaterLevel}");
                var l = UnityEngine.Object.FindObjectsOfType<LakePolygon>(true);
                Ordenes.Dice($"lagos {l.Length}");
                foreach (var x in l.Take(14))
                    Ordenes.Dice($"  {x.name} {x.transform.position} activo {x.gameObject.activeInHierarchy} estático {x.gameObject.isStatic} hijos {x.transform.childCount} padre {x.transform.parent?.name} [{string.Join(" ", x.GetComponents<Component>().Select(c => c.GetIl2CppType().Name))}]");
                var r = UnityEngine.Object.FindObjectsOfType<RamSpline>(true);
                Ordenes.Dice($"ríos {r.Length}");
                foreach (var x in r.Take(10))
                    Ordenes.Dice($"  {x.name} {x.transform.position} activo {x.gameObject.activeInHierarchy} estático {x.gameObject.isStatic} hijos {x.transform.childCount} [{string.Join(" ", x.GetComponents<Component>().Select(c => c.GetIl2CppType().Name))}]");
                var v = UnityEngine.Object.FindObjectsOfType<Volume>(true);
                foreach (var x in v)
                    Ordenes.Dice($"volumen {x.name} global {x.isGlobal} prio {x.priority} peso {x.weight} activo {x.gameObject.activeInHierarchy} [{(x.sharedProfile == null
                    ? ""
                    : string.Join(" ", x.sharedProfile.components.ToArray().Select(c => c.GetIl2CppType().Name)))}]");
                var fo = VolumeManager.instance.stack.GetComponent(Il2CppInterop.Runtime.Il2CppType.Of<Fog>()).Cast<Fog>();
                Ordenes.Dice($"niebla {fo.enabled.value} dist {fo.meanFreePath.value} base {fo.baseHeight.value} max {fo.maximumHeight.value} volum {fo.enableVolumetricFog.value} color {fo.colorMode.value} tinte {fo.tint.value}");
                return true;
            case "viento":
                WindManager.SetAndLockIntensity(F(1));
                return true;
            case "suelta":
                WindManager.Unlock();
                return true;
            case "tormenta":
                WindManager.SetStormIntensityMultiplier(F(1));
                return true;
            case "lluvia":
                if (a[1] == "0")
                    w.AllOff();
                else
                    w.StartRaining((WeatherSystem.RainType)int.Parse(a[1]));
                return true;
            case "nubes":
                w.SetTargetStormFactor(F(1));
                return true;
            case "niebla":
                if (_v == null)
                {
                    var g = new GameObject("ClimaVolumen");
                    UnityEngine.Object.DontDestroyOnLoad(g);
                    g.layer = a.Length > 2 ? int.Parse(a[2]) : 0;
                    _v = g.AddComponent<Volume>();
                    _v.isGlobal = true;
                    _v.priority = 5000;
                    var p = ScriptableObject.CreateInstance<VolumeProfile>();
                    _v.sharedProfile = p;
                    _f = p.Add(Il2CppInterop.Runtime.Il2CppType.Of<Fog>(), false).Cast<Fog>();
                }
                _f.enabled.Override(true);
                _f.meanFreePath.Override(F(1));
                _f.maximumHeight.Override(600f);
                _f.baseHeight.Override(150f);
                _v.weight = 1;
                return true;
            case "nieve":
                {
                    var n = SnowHeightManager.Instance;
                    if (F(1) < 0)
                    {
                        n._forceEditProfile = false;
                        n._forceUpdate = true;
                        return true;
                    }
                    var p = new SnowProfile();
                    p._snowHeight = F(1);
                    p._snowAmount = F(2);
                    p._fadeRange = F(3);
                    n._editSnowProfile = p;
                    n._forceEditProfile = true;
                    n._forceUpdate = true;
                    Ordenes.Dice($"def {n._defaultSnowProfile._snowHeight} {n._defaultSnowProfile._snowAmount} {n._defaultSnowProfile._fadeRange} inv {n._winterSnowProfile._snowHeight} {n._winterSnowProfile._snowAmount} {n._winterSnowProfile._fadeRange}");
                    return true;
                }
            case "arbol2":
                {
                    var li = UnityEngine.Object.FindObjectsOfType<TreeHitByLightning>();
                    Ordenes.Dice($"árboles con rayo {li.Length}");
                    foreach (var t in li.OrderBy(t => (t.transform.position - y.position).sqrMagnitude).Take(6))
                        Ordenes.Dice($"  {t.name} a {(t.transform.position - y.position).magnitude:F0} m padre {t.transform.parent?.name} [{string.Join(" ", t.GetComponents<Component>().Select(c => c.GetIl2CppType().Name))}]");
                    var m = UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.TreeCutting.TreeCutManager>();
                    Ordenes.Dice($"cortables {m.Length} cambiadores {UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.TreeCutting.TreeSwapper>().Length} hierba quemable {UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.BurnableFoliage>().Length} fogatas {UnityEngine.Object.FindObjectsOfType<Construction.CookingFireNew>().Length}");
                    foreach (var t in m.OrderBy(t => (t.transform.position - y.position).sqrMagnitude).Take(4))
                        Ordenes.Dice($"  {t.name} a {(t.transform.position - y.position).magnitude:F0} m raíz {t.RootObject?.name}");
                    return true;
                }
            case "cae":
                {
                    var li = UnityEngine.Object.FindObjectsOfType<TreeHitByLightning>().OrderBy(t => (t.transform.position - y.position).sqrMagnitude).Skip(int.Parse(a[1])).First();
                    Ordenes.Dice($"{li.name} {li.transform.position}");
                    li.LightningHit();
                    return true;
                }
            case "tumba":
                {
                    var li = UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.TreeCutting.TreeCutManager>().OrderBy(t => (t.transform.position - y.position).sqrMagnitude).Skip(int.Parse(a[1])).First();
                    Ordenes.Dice($"{li.name} {li.transform.position}");
                    li.InstantCutForceFall(new Vector3(1, 0, 0));
                    return true;
                }
            case "ve":
                {
                    var p = new Vector3(F(1), 0, F(2));
                    p.y = Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y + 1.2f;
                    y.position = p;
                    return true;
                }
            case "temp":
                {
                    var t = TemperatureManager.Instance;
                    Ordenes.Dice($"ambiente {t._currentAmbientTemperature} da {t.GetAmbientTemperature()} jugador {LocalPlayer.Vitals.Temperature?._currentValue} frío {LocalPlayer.Vitals._isCold} factor {LocalPlayer.Vitals._coldFactor} estación {(int)SeasonsManager.ActiveSeason} {string.Join(",", Enum.GetNames(typeof(SeasonsManager.Season)))}");
                    if (a.Length > 1)
                        t.SetFromHost(F(1));
                    return true;
                }
            case "sonidos":
                Ordenes.Dice($"{w._farAwayThunderRumbles} | {w._nearThunderRumbles} | {w.ThunderEventPath} rep {w._minNearThunderRepeat}-{w._maxNearThunderRepeat} dura {w._lightningDuration}");
                return true;
            case "techo":
                {
                    Ordenes.Dice($"cueva {LocalPlayer.IsInCaves} rb {LocalPlayer.Rigidbody?.velocity} ");
                    foreach (var h in Physics.RaycastAll(y.position + Vector3.up * 1.7f, Vector3.up, 40f, ~0, QueryTriggerInteraction.Ignore))
                        Ordenes.Dice($"  {LayerMask.LayerToName(h.collider.gameObject.layer)} {h.collider.name} {h.distance}");
                    return true;
                }
            case "nieve2":
                {
                    var n = SnowHeightManager.Instance;
                    n.ApplyProfile(n._editSnowProfile);
                    return true;
                }
            case "arbol":
                {
                    void V(Transform t, int d)
                    {
                        Ordenes.Dice(new string(' ', d * 2) + t.name + " " + t.gameObject.activeSelf + " " + t.position + " [" + string.Join(" ", t.GetComponents<Component>().Select(c => c.GetIl2CppType().Name)) + "]");
                        for (int i = 0; i < t.childCount && d < 5; i++)
                            V(t.GetChild(i), d + 1);
                    }
                    V(w._lightningRoot.transform.root == w._lightningRoot.transform
                    ? w._lightningRoot.transform
                    : w._lightningRoot.transform.parent, 0);
                    return true;
                }
            case "bolt":
                {
                    w._lightningRoot.SetActive(true);
                    var s = w._lightningRoot.GetComponentInChildren<DigitalRuby.ThunderAndLightning.LightningBoltPrefabScript>(true);
                    if (s == null)
                    {
                        Ordenes.Dice("sin guion");
                        return true;
                    }
                    var p = y.position + y.forward * F(1);
                    s.Source.transform.position = p + new Vector3(15, 180, -20);
                    s.Destination.transform.position = p;
                    Ordenes.Dice($"cámara {s.Camera?.name} ancho {s.TrunkWidthRange.Minimum}-{s.TrunkWidthRange.Maximum} dura {s.DurationRange.Minimum}-{s.DurationRange.Maximum} modo {s.ManualMode} capa {s.gameObject.layer}");
                    s.Trigger();
                    return true;
                }
            case "mar":
                foreach (var o in UnityEngine.Object.FindObjectsOfType<Crest.OceanRenderer>())
                {
                    var p = o.transform.position;
                    int k = o.GetInstanceID();
                    if (!_y.ContainsKey(k))
                        _y[k] = p.y;
                    p.y = _y[k] + F(1);
                    o.transform.position = p;
                    o._hasCachedSeaLevel = false;
                }
                Sons.Physics.WaterLevelSensor._cachedOceanSeaLevel = float.NaN;
                Ordenes.Dice($"nivel {Sons.Physics.WaterLevelSensor.GetOceanSeaLevel()}");
                return true;
            case "agua":
                {
                    int n = 0;
                    foreach (var x in UnityEngine.Object.FindObjectsOfType<LakePolygon>(true))
                        Sube(x.transform, F(1), ref n);
                    foreach (var x in UnityEngine.Object.FindObjectsOfType<RamSpline>(true))
                        Sube(x.transform, F(1), ref n);
                    Ordenes.Dice($"movidos {n}");
                    return true;
                }
            case "rayo":
                {
                    var t = LightningTargeter._instance;
                    Ordenes.Dice($"blancos {t._lightningTargets.Count} prob {t._chanceToStrikeOtherTarget} raíz {w._lightningRoot?.name} activo {w._lightningRoot?.activeInHierarchy}");
                    w.TriggerLightning();
                    if (a.Length > 1)
                    {
                        var p = y.position + y.forward * F(1);
                        t._lightningStrikeEndTransform.MatchPosition(p);
                        t._lightningStrikeStartTransform.MatchPosition(p + new Vector3(20, 160, 10));
                    }
                    Ordenes.Dice($"cae en {t.GetLightningStrikeEndPosition()} desde {t.GetLightningStrikeStartPosition()}");
                    return true;
                }
            case "lagos":
                {
                    foreach (var x in UnityEngine.Object.FindObjectsOfType<LakePolygon>(true).OrderBy(x => (x.transform.position - y.position).sqrMagnitude))
                    {
                        var b = x.GetComponent<Renderer>()?.bounds ?? default;
                        Ordenes.Dice($"{x.name} centro {b.center} tam {b.size} activo {x.gameObject.activeInHierarchy} capa {LayerMask.LayerToName(x.gameObject.layer)} col {x.GetComponent<Collider>()?.GetIl2CppType().Name} estático {x.gameObject.isStatic} raíz {x.transform.root.name}");
                    }
                    return true;
                }
            case "aguas":
                {
                    var ya = new HashSet<string>();
                    foreach (var x in Resources.FindObjectsOfTypeAll<Transform>())
                    {
                        if (x.gameObject.scene.name == null
                        || x.parent != null
                        || !(x.name.Contains("Lake")
                        || x.name.Contains("Water")
                        || x.name.Contains("River")
                        || x.name.Contains("Stream")))
                            continue;
                        Ver(x, 0);
                    }
                    int wl = LayerMask.NameToLayer("Water");
                    foreach (var x in Resources.FindObjectsOfTypeAll<Renderer>())
                        if (x.gameObject.scene.name != null
                        && x.gameObject.layer == wl
                        && x.gameObject.activeInHierarchy
                        && x.bounds.size.x > 15f)
                            Ordenes.Dice($"AGUA {x.transform.parent?.name}/{x.name} c {x.bounds.center} t {x.bounds.size} [{string.Join(" ", x.GetComponents<Component>().Select(c => c.GetIl2CppType().Name))}] mat {x.sharedMaterial?.shader?.name}");
                    return true;
                    void Ver(Transform t, int d)
                    {
                        Ordenes.Dice(new string('.', d * 2) + $"{t.name} {t.gameObject.activeInHierarchy} {t.position} h{t.childCount} [{string.Join(" ", t.GetComponents<Component>().Select(c => c.GetIl2CppType().Name))}]");
                        for (int i = 0; i < t.childCount && i < 25 && d < 3; i++)
                            Ver(t.GetChild(i), d + 1);
                    }
                }
            case "lago":
                {
                    foreach (var x in Resources.FindObjectsOfTypeAll<Renderer>())
                    {
                        if (x.gameObject.scene.name == null
                        || !x.name.Contains("Lake")
                        || (x.bounds.center - y.position).magnitude > F(1))
                            continue;
                        var q = x.transform;
                        while (q.parent != null && q.parent.childCount < 12)
                            q = q.parent;
                        Ordenes.Dice("RAIZ " + (q.parent?.name));
                        Arb(q, 0);
                        break;
                    }
                    foreach (var c in Physics.OverlapSphere(y.position, F(1), 1 << LayerMask.NameToLayer("Water"), QueryTriggerInteraction.Collide))
                        Ordenes.Dice($"COL {c.transform.parent?.name}/{c.name} {c.GetIl2CppType().Name} trig {c.isTrigger} tag {c.tag} {c.bounds.center} {c.bounds.size} [{string.Join(" ", c.GetComponents<Component>().Select(z => z.GetIl2CppType().Name))}]");
                    return true;
                    void Arb(Transform t, int d)
                    {
                        var mf = t.GetComponent<MeshFilter>();
                        Ordenes.Dice(new string('.', d * 2) + $"{t.name} {t.gameObject.activeInHierarchy} capa {LayerMask.LayerToName(t.gameObject.layer)} est {t.gameObject.isStatic} {t.position} esc {t.lossyScale} [{string.Join(" ", t.GetComponents<Component>().Select(c => c.GetIl2CppType().Name))}] {(mf != null && mf.sharedMesh != null
                        ? mf.sharedMesh.vertexCount + "v lee " + mf.sharedMesh.isReadable
                        : "")} {t.GetComponent<Renderer>()?.sharedMaterial?.name} lote {t.GetComponent<Renderer>()?.isPartOfStaticBatch}");
                        for (int i = 0; i < t.childCount && d < 5; i++)
                            Arb(t.GetChild(i), d + 1);
                    }
                }
            case "guardacopia":
                if (!Environment.CommandLine.Contains("999000112") || BoltNetwork.isRunning)
                {
                    Ordenes.Dice("no es la copia");
                    return true;
                }
                Sons.Save.SaveGameManager.Save(Sons.Save.SaveGameManager.GetSaveFolderForId(Sons.Save.SaveGameType.SinglePlayer, 999000112), "COPIA CERDITOS PRUEBA", false);
                Ordenes.Dice("guardada la copia");
                return true;
            case "apunta":
            case "difiere":
                {
                    var ll2 = new Dictionary<int, (string N, Vector3 P)>();
                    foreach (var x in UnityEngine.Object.FindObjectsOfType<Construction.Structure>())
                        if (x.transform.childCount > 0)
                            ll2[x.GetInstanceID()] = (x.name, x.transform.position);
                    int q = ll2.Count;
                    foreach (var x in UnityEngine.Object.FindObjectsOfType<Sons.Crafting.Structures.ScrewStructureDestruction>())
                        ll2[x.GetInstanceID()] = ("MUEBLE " + x.name, x.transform.position);
                    if (a[0] == "apunta")
                        _nota = ll2;
                    else
                        foreach (var x in _nota)
                            if (!ll2.ContainsKey(x.Key))
                                Ordenes.Dice($"ya no está: {x.Value.N} en {x.Value.P}");
                    int tor = 0;
                    foreach (var x in UnityEngine.Object.FindObjectsOfType<Construction.Structure>())
                        if (Construction.StructureDestructionManager.IsDistorted(x))
                        {
                            tor++;
                            if (a[0] == "difiere")
                                Ordenes.Dice($"torcida {x.name}");
                        }
                    Ordenes.Dice($"piezas {q} muebles {ll2.Count - q} torcidas {tor}");
                    return true;
                }
            case "estru":
                {
                    float rr = F(1);
                    var man = UnityEngine.Object.FindObjectOfType<Construction.StructureDestructionManager>();
                    int n = 0;
                    foreach (var x in Rayos.Cerca<Construction.Structure>(y.position, rr))
                    {
                        bool h = Construction.StructureDestructionManager.TryGetStructureHealth(x, out var vv, out var mx);
                        if (n++ < 12)
                            Ordenes.Dice($"{x.name} [{x.gameObject.GetIl2CppType().Name}] vida {h} {vv}/{mx} torcida {Construction.StructureDestructionManager.IsDistorted(x)} a {(x.transform.position - y.position).magnitude:F1}");
                    }
                    int k = 0;
                    foreach (var x in Rayos.Cerca<Sons.Crafting.Structures.ScrewStructureDestruction>(y.position, rr))
                        if (k++ < 12)
                            Ordenes.Dice($"mueble {x.name} vida {x._currentHp}/{x._structureHp} puede {Sons.Crafting.Structures.ScrewStructureDestruction.StructureDestruction}");
                    Ordenes.Dice($"estructuras {n} muebles {k}; explosión {man._explosionDamageRatio} resist {man._resistanceFactor} validadores {string.Join(" ", man._validators.ToArray().Select(v => v.Cast<Il2CppSystem.Object>().GetIl2CppType().Name))}");
                    return true;
                }
            case "golpea":
                {
                    var man = UnityEngine.Object.FindObjectOfType<Construction.StructureDestructionManager>();
                    var ll = Rayos.Cerca<Construction.Structure>(y.position, F(1));
                    foreach (var x in ll.OrderBy(q => (q.transform.position - y.position).sqrMagnitude).Skip(a.Length > 5 ? int.Parse(a[5]) : 0).Take(int.Parse(a[3])))
                    {
                        Construction.StructureDestructionManager.TryGetStructureHealth(x, out var v0, out _);
                        string nom = x.name;
                        try
                        {
                            var dat = new Construction.StructureImpactProcessingData();
                            dat.Structure = x;
                            dat.StructureInfo = man.GetStructureInfo(x, true);
                            dat.ImpactData = a.Length > 4 && a[4] == "nulo"
                            ? new MeleeImpactData(null, default, F(2), x.transform.position, Efectos.Sopla, null).Cast<IImpactData>()
                            : Golpe(F(2));
                            dat.Damage = F(2);
                            float h0 = dat.StructureInfo.Health;
                            man.TryPassAllProcessors(dat);
                            Ordenes.Dice($"  dentro {h0} -> {dat.StructureInfo.Health} daño {dat.Damage} dic {man._structureHealth.ContainsKey(x)}");
                            if (x != null && dat.StructureInfo.Health > 0)
                                man._structureHealth[x] = dat.StructureInfo;
                        }
                        catch (Exception ex)
                        {
                            Ordenes.Dice(ex.ToString());
                            break;
                        }
                        if (x == null || x.transform.childCount == 0)
                        {
                            Ordenes.Dice($"{nom} {v0} -> cayó");
                            continue;
                        }
                        Construction.StructureDestructionManager.TryGetStructureHealth(x, out var v1, out var mx);
                        Ordenes.Dice($"{nom} {v0} -> {v1} de {mx} torcida {Construction.StructureDestructionManager.IsDistorted(x)}");
                    }
                    return true;
                }
            case "arboles":
                {
                    var h = new Dictionary<string, int>();
                    foreach (var c in Physics.OverlapSphere(y.position, F(1), ~0, QueryTriggerInteraction.Collide))
                    {
                        var k = $"{LayerMask.LayerToName(c.gameObject.layer)} {c.tag} {c.transform.root.name}/{c.name}";
                        h.TryGetValue(k, out int n);
                        h[k] = n + 1;
                    }
                    foreach (var k in h.OrderByDescending(x => x.Value).Take(40))
                        Ordenes.Dice($"{k.Value} {k.Key}");
                    return true;
                }
        }
        return false;
    }

    private static Dictionary<int, (string N, Vector3 P)> _nota = new();

    private static IImpactData Golpe(float d)
    {
        var arma = UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.MeleeWeapon>(true).First();
        var g = new MeleeImpactData(arma.Cast<IImpactSender>(), default, d, Vector3.forward, Vector3.forward, null);
        g.SetIsPlayer(false);
        return g.Cast<IImpactData>();
    }

    private static void Sube(Transform t, float d, ref int n)
    {
        int k = t.GetInstanceID();
        var p = t.position;
        if (!_y.ContainsKey(k))
            _y[k] = p.y;
        p.y = _y[k] + d;
        t.position = p;
        n++;
    }
}
#endif
