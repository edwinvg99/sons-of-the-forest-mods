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
