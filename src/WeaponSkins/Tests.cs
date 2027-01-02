// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// SOLO PARA PRUEBAS (-p:Prueba=si): órdenes por UserData/Armas_Orden.txt
#if PRUEBA
using Sons.Items.Core;
using Sons.Weapon;
using Sons.Inventory;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
namespace WeaponSkins;

internal static class Prueba
{
    private static string Dir => Path.Combine(Application.dataPath, "..", "UserData");

    private static string Ruta(Transform t)
    {
        var s = t.name;
        for (int i = 0; i < 9 && t.parent != null; i++)
        {
            t = t.parent;
            s = t.name + "/" + s;
        }
        return s;
    }

    private static void Material(Material m, string pre)
    {
        var sh = m.shader;
        RLog.Msg($"[A] {pre} mat '{m.name}' shader '{sh.name}' claves {string.Join(" ", m.shaderKeywords)}");
        var l = new List<string>();
        for (int i = 0; i < sh.GetPropertyCount(); i++)
        {
            string n = sh.GetPropertyName(i);
            var ty = sh.GetPropertyType(i);
            string v = ty == UnityEngine.Rendering.ShaderPropertyType.Texture ? (m.GetTexture(n) is Texture x ? $"T:{x.name} {x.width}" : "-")
            : ty == UnityEngine.Rendering.ShaderPropertyType.Color ? m.GetColor(n).ToString()
            : ty == UnityEngine.Rendering.ShaderPropertyType.Vector ? m.GetVector(n).ToString()
            : m.GetFloat(n).ToString("0.##");
            if (v != "-" && !n.StartsWith("_Stencil"))
                l.Add(n + "=" + v);
        }
        RLog.Msg("[A]    " + string.Join(" ", l));
    }

    private static void Apunta2(ref bool __result)
    {
        if (_apunta) __result = true;
    }

    private static bool _apunta;
    private static HarmonyLib.Harmony _h;

    private static bool Apunta(ref bool __result)
    {
        if (!_apunta)
            return true;
        __result = true;
        return false;
    }

    internal static void Paso()
    {
        if (_mira != null && Time.time < _miraHasta)
        {
            var o = LocalPlayer.MainCamTr.position;
            var e = Quaternion.LookRotation(_mira.transform.position + Vector3.up * _miraAlto - o).eulerAngles;
            LocalPlayer.SetLookRotation(Quaternion.Euler(e.x, e.y, 0f));
        }
        string f = Path.Combine(Dir, "Armas_Orden.txt");
        if (!File.Exists(f))
            return;
        string l;
        try
        {
            l = File.ReadAllText(f).Trim();
            File.Delete(f);
        }
        catch
        {
            return;
        }
        var a = l.Split(' ');
        try
        {
            var inv = LocalPlayer.Inventory;
            switch (a[0])
            {
                case "tomar":
                    {
                        int id = int.Parse(a[1]);
                        if (inv.AmountOf(id, true, true) == 0)
                            inv.AddItem(id, 1, true, false, null);
                        RLog.Msg("[A] equipa " + inv.TryEquip(id, false, false, false));
                        break;
                    }
                case "foto": ScreenCapture.CaptureScreenshot(Path.Combine(Dir, a[1] + ".png")); break;
                case "banar":
                    foreach (var c in LocalPlayer.Transform.root.GetComponentsInChildren<Sons.Weapon.HeldControllerBase>(false))
                        foreach (var b in c.GetComponentsInChildren<Sons.Gameplay.ItemPlatingRendererUpdater>(true))
                        {
                            b.SetPlatingFactor(float.Parse(a[1]));
                            RLog.Msg("[A] baño " + b.name);
                        }
                    break;
                case "oro":     // cuánto baño tiene de verdad cada parte del arma en la mano: material / bloque
                    {
                        int pg = Shader.PropertyToID("_GoldAmount");
                        var bl = new MaterialPropertyBlock();
                        var sb = new System.Text.StringBuilder();
                        foreach (var c in LocalPlayer.Transform.root.GetComponentsInChildren<Sons.Weapon.HeldControllerBase>(false))
                            foreach (var r in c.GetComponentsInChildren<Renderer>(false))
                            {
                                var m = r.sharedMaterial;
                                if (m == null || !m.HasProperty(pg))
                                    continue;
                                r.GetPropertyBlock(bl);
                                sb.Append(r.name + "=" + m.GetFloat(pg) + "/" + (bl.HasFloat(pg) ? bl.GetFloat(pg).ToString() : "-") + " ");
                            }
                        RLog.Msg("[A] oro " + sb);
                        break;
                    }
                case "mod":     // mod 0|1: quita o vuelve a poner el primer accesorio
                    foreach (var c in LocalPlayer.Transform.root.GetComponentsInChildren<Sons.Weapon.WeaponMods>(false))
                    {
                        if (a[1] == "0")
                            foreach (Sons.Items.Core.WeaponMod.Slot sl in Enum.GetValues(typeof(Sons.Items.Core.WeaponMod.Slot)))
                            {
                                var md = c.GetMod(sl);
                                if (md == null)
                                    continue;
                                _quitado = md;
                                RLog.Msg("[A] quita " + md.name + " " + c.RemoveMod(md));
                                break;
                            }
                        else if (_quitado != null) RLog.Msg("[A] pone " + _quitado.name + " " + c.ApplyMod(_quitado));
                        break;
                    }
                    break;
                case "cuenta":
                    RLog.Msg($"[A] cuenta: materiales {Resources.FindObjectsOfTypeAll<Material>().Length} rt {Resources.FindObjectsOfTypeAll<RenderTexture>().Length} texturas {Resources.FindObjectsOfTypeAll<Texture2D>().Length} · " + Skins.Info());
                    break;
                case "cuadro":
                    RLog.Msg(FormattableString.Invariant($"[A] cuadro {Time.frameCount} {Time.realtimeSinceStartup:0.000}"));
                    break;
#if CONTADOR
                case "marca": RLog.Msg("[A] " + Contador.Estado()); break;
#endif
#if CONTADOR
                case "geo": RLog.Msg("[A] " + Contador.Vuelca(a[1])); break;
#endif
#if CONTADOR
                case "marcar": Contador.Relee(); break;
#endif
                case "aura": RLog.Msg("[A] " + Aura.Estado()); break;
                case "todo":
                    Maestria.Todo = a[1] == "si";
                    Skins.Repintar();
                    break;
                case "baja": Maestria.Baja(int.Parse(a[1])); break;
                case "celebra": Aura.Baja(); break;
                case "calidad": Config.Calidad.Value = int.Parse(a[1]); break;
                case "inspec": Inspeccion.Empezar(); break;
                case "guarda": inv.StashHeldItems(false); break;
                case "hora": Sons.Environment.TimeOfDayHolder.SetDirect(-1, int.Parse(a[1]), 0, 0, 0, true); break;
                case "mirar":
                    LocalPlayer.SetLookRotation(Quaternion.Euler(float.Parse(a[1]), float.Parse(a[2]), 0f));
                    break;
                case "mano":
                    foreach (var c in LocalPlayer.Transform.root.GetComponentsInChildren<Sons.Weapon.HeldControllerBase>(false))
                    {
                        RLog.Msg($"[A] controlador {c.GetIl2CppType().Name} item {c.ItemId} local {c.IsLocalPlayer()} {Ruta(c.transform)} | recubre {c.GetComponentsInChildren<Sons.Gameplay.ItemPlatingRendererUpdater>(true).Length} ident {c.GetComponentsInChildren<TheForest.Items.Inventory.HeldItemIdentifier>(true).Length}");
                        foreach (var r in c.GetComponentsInChildren<Renderer>(true))
                        {
                            RLog.Msg($"[A]  · {r.GetIl2CppType().Name} {r.name} activo {r.isVisible}/{r.gameObject.activeInHierarchy} capa {r.gameObject.layer} mats {string.Join(",", r.sharedMaterials.Select(m => m == null ? "null" : m.name + ":" + m.shader.name))}");
                        }
                    }
                    break;
                case "mats":
                    {
                        var hechos = new HashSet<string>();
                        foreach (var c in LocalPlayer.Transform.root.GetComponentsInChildren<Sons.Weapon.HeldControllerBase>(false))
                            foreach (var r in c.GetComponentsInChildren<Renderer>(true))
                                foreach (var m in r.sharedMaterials)
                                    if (m != null && hechos.Add(m.name))
                                        Material(m, r.name);
                        break;
                    }
                case "red":
                    foreach (var b in Resources.FindObjectsOfTypeAll<BoltHeldItem>())
                        RLog.Msg($"[A] bolt {b.Id} escena {b.gameObject.scene.name} {Ruta(b.transform)} rend {b.GetComponentsInChildren<Renderer>(true).Length}: {string.Join(",", b.GetComponentsInChildren<Renderer>(true).Take(3).Select(r => r.name + "=" + (r.sharedMaterial != null ? r.sharedMaterial.name : "-")))}");
                    break;
                case "ident":
                    foreach (var b in Resources.FindObjectsOfTypeAll<TheForest.Items.Inventory.HeldItemIdentifier>())
                        RLog.Msg($"[A] ident {b._itemId} escena '{b.gameObject.scene.name}' {Ruta(b.transform)}");
                    break;
                case "relieve":
                    {
                        float tam = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), fu = float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture);
                        const int N = 256;
                        var t = new Texture2D(N, N, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Repeat };
                        var d = new byte[N * N * 4];
                        float H(int x, int y)
                        {
                            float u = Mathf.Repeat(x / 32f, 1) - .5f, v = Mathf.Repeat(y / 32f, 1) - .5f;
                            return Mathf.Clamp01(1 - (u * u + v * v) * 6);
                        }
                        for (int y = 0; y < N; y++)
                            for (int x = 0; x < N; x++)
                            {
                                int i = (y * N + x) * 4;
                                float hx = H(x + 1, y) - H(x - 1, y), hy = H(x, y + 1) - H(x, y - 1);
                                d[i] = 128;
                                d[i + 1] = (byte)(Mathf.Clamp01(.5f - hy * 2) * 255);
                                d[i + 2] = 128;
                                d[i + 3] = (byte)(Mathf.Clamp01(.5f - hx * 2) * 255);
                            }
                        t.LoadRawTextureData(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(d));
                        t.Apply(false, false);
                        foreach (var r in LocalPlayer.Transform.root.GetComponentsInChildren<Renderer>(false))
                            foreach (var m in r.sharedMaterials)
                            {
                                if (m == null || !m.HasProperty("_DetailMap"))
                                    continue;
                                m.SetTexture("_DetailMap", t);
                                m.SetFloat("_EnableDetailMap", 1);
                                m.EnableKeyword("_ENABLEDETAILMAP");
                                m.EnableKeyword("_ENABLEDETAILMAP_ON");
                                m.SetVector("_DetailTilingOffset", new Vector4(tam, tam, 0, 0));
                                m.SetFloat("_DetailNormalScale", fu);
                                RLog.Msg("[A] relieve " + m.name);
                            }
                        break;
                    }
                case "skin":
                    Skins.Elegir(int.Parse(a[1]), byte.Parse(a[2]));
                    RLog.Msg("[A] " + Skins.Info());
                    break;
                case "cerca":
                    {
                        var cam = Camera.main.transform.position;
                        foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
                            if (r.gameObject.activeInHierarchy && r.enabled && (r.bounds.center - cam).magnitude < 1.6f)
                                RLog.Msg($"[A] visto {r.isVisible} {r.GetIl2CppType().Name} capa {r.gameObject.layer} forzado {r.forceRenderingOff} mat {(r.sharedMaterial != null ? r.sharedMaterial.name : "-")} {Ruta(r.transform)}");
                        foreach (var k in Camera.allCameras)
                            RLog.Msg($"[A] cámara {k.name} capas {k.cullingMask:x} activa {k.enabled}");
                        break;
                    }
                case "pases":
                    foreach (var v in Resources.FindObjectsOfTypeAll<UnityEngine.Rendering.HighDefinition.CustomPassVolume>())
                    {
                        if (v.gameObject.scene.name == null)
                            continue;
                        var n = new List<string>();
                        for (int i = 0; i < v.customPasses.Count; i++)
                        {
                            var x = v.customPasses[i];
                            var d = x?.TryCast<UnityEngine.Rendering.HighDefinition.DrawRenderersCustomPass>();
                            n.Add((x == null ? "null" : x.GetIl2CppType().FullName + " '" + x.name + "' on " + x.enabled) + (d != null
                            ? $" capas {d.layerMask.value:x} mat {(d.overrideMaterial != null ? d.overrideMaterial.name : "-")}"
                            : ""));
                        }
                        RLog.Msg($"[A] pase {v.gameObject.name} activo {v.isActiveAndEnabled} en {v.injectionPoint}: {string.Join(" ; ", n)}");
                    }
                    {
                        var vistos = new HashSet<string>();
                        foreach (var c in LocalPlayer.Transform.root.GetComponentsInChildren<MonoBehaviour>(true))
                            vistos.Add(c.GetIl2CppType().FullName);
                        RLog.Msg("[A] comps " + string.Join(" ", vistos.OrderBy(z => z)));
                    }
                    {
                        var vistos = new HashSet<string>();
                        var sl = LocalPlayer.Transform.root.GetComponentsInChildren<Renderer>(true).First(z => z.name == "Slide").transform;
                        for (var q = sl; q != null; q = q.parent)
                            foreach (var c in q.GetComponents<Component>())
                                if (c.TryCast<Transform>() == null)
                                    vistos.Add(q.name + ":" + c.GetIl2CppType().FullName);
                        RLog.Msg("[A] slide " + string.Join(" ", vistos));
                    }
                    break;
                case "cambia":
                    foreach (var c in LocalPlayer.Transform.root.GetComponentsInChildren<Sons.Weapon.HeldControllerBase>(false))
                        foreach (var r in c.GetComponentsInChildren<Renderer>())
                            if (r.sharedMaterial.HasProperty("_GoldAmount"))
                                r.sharedMaterial.SetFloat("_GoldAmount", 1f);
                    break;
                case "pareja":
                    {
                        if (_pareja == null)
                        {
                            var cam = Camera.main.transform;
                            var ad = cam.forward;
                            ad.y = 0;
                            ad.Normalize();
                            var pre = Bolt.PrefabDatabase.Find(BoltPrefabs.PlayerNetwork);
                            _pareja = UnityEngine.Object.Instantiate(pre, LocalPlayer.Transform.position + ad * 1.5f + Quaternion.Euler(0, 90, 0) * ad * .75f, Quaternion.LookRotation(Quaternion.Euler(0, -35, 0) * -ad));
                            _pareja.SetActive(true);
                        }
                        var pr = _pareja.GetComponentInChildren<Sons.Player.InventoryProps>(true);
                        if (_objeto != null)
                            UnityEngine.Object.Destroy(_objeto);
                        int id = int.Parse(a[1]);
                        var ok = pr.TryCreateHeldInstance(pr.GetPropDefinitionForItem(id, new Il2CppSystem.Nullable<EquipmentSlot>()), new Sons.Inventory.ItemInstance(id), out _objeto, new Il2CppSystem.Nullable<EquipmentSlot>(), false);
                        RLog.Msg("[A] arma de pareja " + ok);
                        break;
                    }
                case "mueve": RLog.Msg("[A] " + Movimiento.Info()); break;
                case "shaders":     // qué hay cargado que pueda brillar
                    {
                        string[] pr = { "_EmissiveColor", "_EmissiveColorMap", "_EmissionColor", "_EmissionMap", "_UnlitColorMap", "_EmissiveIntensity", "_Emission", "_EmissivePower" };
                        foreach (var sh in Resources.FindObjectsOfTypeAll<Shader>())
                        {
                            var l3 = new List<string>();
                            for (int i = 0; i < sh.GetPropertyCount(); i++)
                            {
                                var n = sh.GetPropertyName(i);
                                if (n.Contains("miss", StringComparison.OrdinalIgnoreCase)
                                || n.Contains("glow", StringComparison.OrdinalIgnoreCase)
                                || n == "_UnlitColorMap")
                                    l3.Add(n);
                            }
                            if (l3.Count > 0)
                                RLog.Msg($"[A] sh '{sh.name}' prop {sh.GetPropertyCount()} pases {sh.passCount}: {string.Join(" ", l3)}");
                        }
                        foreach (var g3 in Resources.FindObjectsOfTypeAll<Material>().Where(m => m.shader != null && (m.shader.name == "HDRP/Lit" || m.shader.name.Contains("Unlit"))).GroupBy(m => m.shader.name + " | " + string.Join(" ", m.shaderKeywords.OrderBy(k => k))))
                            RLog.Msg($"[A] mk {g3.Count()} {g3.Key} ej {g3.First().name}");
                        break;
                    }
                case "brillo":     // brillo quitar | brillo r g b peso mezcla : capa de luz de prueba sobre el arma
                    {
                        foreach (var c in LocalPlayer.Transform.root.GetComponentsInChildren<Sons.Weapon.HeldControllerBase>(false))
                        {
                            if (_brillo == null)
                            {
                                var cl = Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(z => z.name.StartsWith("SolarPanelIndicatorSegment") && z.shader.name == "HDRP/Unlit");
                                RLog.Msg("[A] base " + (cl == null ? "nada" : cl.name));
                                if (cl != null)
                                    Material(cl, "base");
                                _brillo = new Material(Shader.Find("HDRP/Unlit")) { name = "SkinBrillo prueba" };
                                foreach (var k in new[] { "_SURFACE_TYPE_TRANSPARENT", "_EMISSIVE_COLOR_MAP", "_ENABLE_FOG_ON_TRANSPARENT" })
                                    _brillo.EnableKeyword(k);
                                foreach (var (n, v) in new (string, float)[] { ("_SurfaceType", 1), ("_BlendMode", 1), ("_SrcBlend", 1), ("_DstBlend", 1), ("_AlphaSrcBlend", 0), ("_AlphaDstBlend", 1), ("_ZWrite", 0), ("_TransparentZWrite", 0), ("_ZTestTransparent", 4), ("_ZTestDepthEqualForOpaque", 4), ("_CullMode", 2), ("_CullModeForward", 2), ("_EnableFogOnTransparent", 0) }) _brillo.SetFloat(n, v);
                                _brillo.renderQueue = 3000;
                                _brillo.SetOverrideTag("RenderType", "Transparent");
                                foreach (var pa in new[] { "ShadowCaster", "DistortionVectors", "MOTIONVECTORS", "TransparentDepthPrepass", "TransparentDepthPostpass", "TransparentBackface" })
                                    _brillo.SetShaderPassEnabled(pa, false);
                                var ma = new Texture2D(64, 64, TextureFormat.RGBA32, true, false);
                                var fl = new Texture2D(64, 64, TextureFormat.RGBA32, true, false);
                                for (int y = 0; y < 64; y++)
                                    for (int x = 0; x < 64; x++)
                                    {
                                        ma.SetPixel(x, y, new Color(0, 0, 0, (x / 8 + y / 8) % 2));
                                        fl.SetPixel(x, y, new Color(x / 63f, y / 63f, 1 - x / 63f));
                                    }
                                ma.Apply(true, false);
                                fl.Apply(true, false);
                                _brillo.SetTexture("_UnlitColorMap", ma);
                                _brillo.SetTexture("_EmissiveColorMap", fl);
                                _brillo.SetColor("_UnlitColor", Color.white);
                            }
                            if (a[1] != "quitar")
                            {
                                _brillo.SetColor("_EmissiveColor", new Color(float.Parse(a[1]), float.Parse(a[2]), float.Parse(a[3])));
                                _brillo.SetFloat("_EmissiveExposureWeight", float.Parse(a[4]));
                                _brillo.SetTextureOffset("_EmissiveColorMap", new Vector2(float.Parse(a[5]), 0f));
                            }
                            var sb = new System.Text.StringBuilder();
                            foreach (var r in c.GetComponentsInChildren<Renderer>(false))
                            {
                                if (r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_GoldAmount"))
                                    continue;
                                var ms = r.sharedMaterials.Where(z => z != null && !z.name.StartsWith("SkinBrillo")).ToList();
                                int sub = r.TryCast<SkinnedMeshRenderer>() is SkinnedMeshRenderer sk
    ? sk.sharedMesh.subMeshCount
    : r.GetComponent<MeshFilter>()?.sharedMesh?.subMeshCount ?? -1;
                                sb.Append($"{r.name}:{ms.Count}/{sub} ");
                                if (a[1] != "quitar") ms.Add(_brillo);
                                r.sharedMaterials = ms.ToArray();
                            }
                            RLog.Msg("[A] partes " + sb);
                        }
                        break;
                    }
                case "costo": RLog.Msg("[A] " + Movimiento.Costo()); break;
                case "bolsa":
                    foreach (var e in Bolsa.Armas)
                        RLog.Msg($"[A] {e.Arma} {e.Go?.name} activa {e.Go?.activeInHierarchy} skin {e.Puesta} partes {e.Partes}: " + (e.Go == null
                        ? ""
                        : string.Join(", ", e.Go.GetComponentsInChildren<Renderer>(true).Select(r => r.name + "[" + string.Join("+", r.sharedMaterials.Select(m => m == null
                        ? "nulo"
                        : m.name + "/" + m.shader.name + (m.HasProperty(Skins.PSolafita) ? " oro" : "") + (m.HasProperty(Skins.PMapa) ? " mapa" : ""))) + "]"))));
                    break;
                case "ataca":
                    {
                        var c = Inspeccion.EnLaMano();
                        var ra = c.TryCast<RangedWeaponController>();
                        if (ra != null)
                        {
                            ra.TriggerStartAttack();
                            ra.FireWeapon();
                        }
                        else
                            c.TryCast<MeleeWeaponController>()?.AttackButtonDown();
                        break;
                    }
                case "apunta":      // simula el botón de apuntar para ScopeWorks
                    _apunta = a[1] == "1";
                    if (_h == null)
                    {
                        _h = new HarmonyLib.Harmony("prueba.apunta");
                        _h.Patch(typeof(RangedWeaponController).GetProperty("IsAiming").GetGetMethod(), postfix: new HarmonyLib.HarmonyMethod(typeof(Prueba).GetMethod("Apunta2", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
                        foreach (var t in AppDomain.CurrentDomain.GetAssemblies().First(z => z.GetName().Name == "ScopeWorks").GetTypes())
                        {
                            var m = t.GetMethod("SecondaryActionHeld", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public, null, Type.EmptyTypes, null);
                            if (m != null)
                            {
                                _h.Patch(m, prefix: new HarmonyLib.HarmonyMethod(typeof(Prueba).GetMethod("Apunta", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
                                RLog.Msg("[A] enganchado " + t.Name);
                            }
                        }
                    }
                    break;
                case "arreglo":
                    VistaScopeWorks.Apagado = a[1] == "0";
                    RLog.Msg("[A] arreglo " + a[1] + " veces " + VistaScopeWorks.Veces);
                    break;
                case "pizca":
                    Movimiento.Pizca = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case "golpe": Movimiento.Golpe(1f); break;
                case "bajas":
                    Maestria.Bajas[int.Parse(a[1])] = int.Parse(a[2]) - 1;
                    Maestria.Baja(int.Parse(a[1]));
                    break;
                case "poner":
                    Sons.Ai.Vail.VailWorldSimulation.InstantSpawnActor(Enum.Parse<Sons.Ai.Vail.VailActorTypeId>(a[1]), LocalPlayer.Transform.position + LocalPlayer.Transform.forward * float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture), Quaternion.identity, Sons.Ai.Vail.State.World, Sons.Areas.AreaMask.None, -1);
                    break;
                case "voy":     // voy TIPO distancia altura : me pongo a esa distancia del más cercano y lo miro
                    {
                        var t = LocalPlayer.Transform;
                        Sons.Ai.Vail.VailActor el = null;
                        float md = 1e9f;
                        var lista = Sons.Ai.Vail.VailActorManager._instance._activeActors;
                        for (int i = 0; i < lista.Count; i++)
                        {
                            var x = lista[i];
                            if (x._isDead || x.TypeId.ToString() != a[1])
                                continue;
                            float d = Vector3.Distance(x.transform.position, t.position);
                            if (d < md)
                            {
                                md = d;
                                el = x;
                            }
                        }
                        if (el == null)
                        {
                            RLog.Msg($"[A] no hay, activos {lista.Count}");
                            break;
                        }
                        float dist = float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture), al = float.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture);
                        var dir = t.position - el.transform.position;
                        dir.y = 0;
                        dir.Normalize();
                        if (dist > 0f)
                            LocalPlayer.TeleportTo(el.transform.position + dir * dist + Vector3.up * .3f);
                        _mira = el;
                        _miraAlto = al;
                        _miraHasta = Time.time + 6f;
                        RLog.Msg($"[A] {el.TypeId} estaba a {md:0.0}, vida {el.GetHealth()}");
                        break;
                    }
                case "cuerpo":
                    foreach (var r in LocalPlayer.Transform.root.GetComponentsInChildren<Renderer>(true))
                        if (r.gameObject.activeInHierarchy)
                            RLog.Msg($"[A] cuerpo {r.name} on {r.enabled} capa {r.gameObject.layer} sombra {r.shadowCastingMode} {Ruta(r.transform)}");
                    RLog.Msg($"[A] cámara {Ruta(LocalPlayer.MainCamTr)} capas {LocalPlayer.MainCam.cullingMask:x}");
                    break;
                case "lienzos":
                    foreach (var q in Resources.FindObjectsOfTypeAll<UnityEngine.Canvas>())
                        if (q.gameObject.activeInHierarchy && q.isRootCanvas)
                            RLog.Msg($"[A] lienzo {q.name} on {q.enabled} modo {q.renderMode} {Ruta(q.transform)}");
                    break;
                case "cero": Maestria.PonerCero(); break;
                case "reto": Config.Reto.Value = int.Parse(a[1]); break;
                case "calor":
                    RLog.Msg(FormattableString.Invariant($"[A] calor {Maestria.Calor:0.00} tensión {Maestria.Tension:0.00} caliente {Movimiento.Caliente:0.00} · {Movimiento.Info()}"));
                    break;
                case "tensa":
                    Maestria.Fija = a[1] == "no" ? -1f : float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case "tirar":
                    {
                        var c = LocalPlayer.Transform.root.GetComponentsInChildren<RangedWeaponController>(false).First();
                        if (a[1] == "ya")
                            c.FireWeapon();
                        else
                        {
                            c.TriggerStartAttack();
                            c._isCharging = true;
                        }
                        RLog.Msg($"[A] arco carga {c._isCharging} estado {c._attackState} munición {c.GetRangedWeapon()?.GetAmmo()?.GetRemainingAmmo()}");
                        break;
                    }
                case "da": inv.AddItem(int.Parse(a[1]), int.Parse(a[2]), true, false, null); break;
                case "bicho":   // bicho TIPO distancia : trae uno del mundo delante
                    {
                        var t = LocalPlayer.Transform;
                        var lista = Sons.Ai.Vail.VailActorManager._instance._activeActors;
                        for (int i = 0; i < lista.Count; i++)
                        {
                            var x = lista[i];
                            RLog.Msg($"[A] actor {x.TypeId} a {Vector3.Distance(x.transform.position, t.position):0} muerto {x._isDead}");
                        }
                        if (a.Length > 1)
                            for (int i = 0; i < lista.Count; i++)
                            {
                                var x = lista[i];
                                if (x._isDead || x.TypeId.ToString() != a[1])
                                    continue;
                                var q = Camera.main.transform;
                                var ad = q.forward;
                                ad.y = 0;
                                ad.Normalize();
                                x.transform.position = t.position + ad * float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture);
                                RLog.Msg($"[A] traído {x.TypeId}, vida {x.GetHealth()}");
                                break;
                            }
                        break;
                    }
                case "consola": TheForest.DebugConsole.Instance.SendCommand(string.Join(" ", a.Skip(1))); break;
                case "cfg":
                    (a[1] == "movil" ? Config.SkinsMovil : a[1] == "skins" ? Config.Skins : Config.Inspeccionar).Value = a[2] == "1";
                    break;
                case "giro":
                    Inspeccion.Empezar();
                    RLog.Msg("[A] giro " + (Inspeccion.Giro != null && Inspeccion.Giro.enabled));
                    break;
                case "arbol":
                    {
                        var t = LocalPlayer.RightHandTransform;
                        while (t != null && t.name != "Spine2")
                            t = t.parent;
                        for (int i = 0; i < t.childCount; i++)
                            RLog.Msg("[A] hijo " + t.GetChild(i).name + " x" + t.GetChild(i).childCount);
                        RLog.Msg("[A] cámara " + Ruta(LocalPlayer.MainCamTr));
                        break;
                    }
                case "insp":
                    {
                        var c = Inspeccion.EnLaMano();
                        var an = LocalPlayer.Animator;
                        if (c == null)
                        {
                            RLog.Msg("[A] sin arma");
                            break;
                        }
                        var d = c.GetItemData();
                        RLog.Msg($"[A] arma {c.ItemId} {c.GetIl2CppType().Name} quieta {c.IsItemIdle()} primera {d.HasFirstLook} vista {c.GetSeenFirstTimeEquip()} corriendo {c.IsFirstLookRunning}");
                        if (a.Length > 1 && a[1] == "prepara")
                        {
                            HeldControllerBase.SetFirstLookForce(true);
                            c.SetupFirstTimeEquip();
                            HeldControllerBase.SetFirstLookForce(false);
                        }
                        if (a.Length > 1 && a[1] == "equipa")
                        {
                            var it = c.ItemInstance;
                            inv.StashHeldItems(false, true);
                            RLog.Msg("[A] equipa " + inv.TryEquip(it, false, false, new Il2CppSystem.Nullable<EquipmentSlot>(), false, true));
                        }
                        if (a.Length > 2 && a[1] == "estado")
                            an.CrossFadeInFixedTime(a[2], .2f, a.Length > 3 ? int.Parse(a[3]) : -1);
                        break;
                    }
                case "anim":
                    {
                        var an = LocalPlayer.Animator;
                        for (int i = 0; i < an.layerCount; i++)
                        {
                            var st = an.GetCurrentAnimatorStateInfo(i);
                            string cl = "";
                            foreach (var k in an.GetCurrentAnimatorClipInfo(i))
                                cl += k.clip.name + "(" + k.clip.length.ToString("0.0") + ") ";
                            if (cl != "")
                                RLog.Msg($"[A] capa {i} {an.GetLayerName(i)} peso {an.GetLayerWeight(i):0.0} estado '{Sons.Animation.Mae.AnimationParameter.GetState(st.shortNameHash)}' hash {st.shortNameHash} t {st.normalizedTime:0.00} clips {cl}");
                        }
                        var on = new List<string>();
                        foreach (var pa in an.parameters)
                            if (pa.type == AnimatorControllerParameterType.Bool && an.GetBool(pa.nameHash))
                                on.Add(pa.name);
                        RLog.Msg("[A] bools " + string.Join(" ", on));
                        break;
                    }
                case "clips":
                    foreach (var k in LocalPlayer.Animator.runtimeAnimatorController.animationClips)
                        if (System.Text.RegularExpressions.Regex.IsMatch(k.name, a[1], System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                            RLog.Msg($"[A] clip {k.name} {k.length:0.0}");
                    break;
                case "tiene":
                    foreach (var n in a.Skip(1))
                        for (int i = 0; i < LocalPlayer.Animator.layerCount; i++)
                            if (LocalPlayer.Animator.HasState(i, Animator.StringToHash(n)))
                                RLog.Msg($"[A] estado {n} en capa {i}");
                    break;
                case "ids": RLog.Msg("[A] ids " + Panel.Instancia.Ids()); break;
                case "red2":
                    Red.Evento.IdaYVuelta(77);
                    RLog.Msg("[A] recibido " + string.Join(",", Skins.Ajenas.SelectMany(k => k.Value.Select(v => k.Key + ":" + v.Key + "=" + v.Value))));
                    break;
                case "ajena":
                    {
                        var d = new Dictionary<int, byte>(Skins.Mias);
                        d[int.Parse(a[1])] = byte.Parse(a[2]);
                        Red.Recibir(77, d);
                        break;
                    }
                case "panel": Panel.Instancia.PruebaPanel(a); break;
                case "info":
                    RLog.Msg("[A] " + Skins.Info() + " ajenas " + string.Join(",", Skins.Ajenas.Select(k => k.Key + ":" + k.Value.Count)));
                    break;
                case "vacias":
                    foreach (var c in LocalPlayer.Transform.root.GetComponentsInChildren<Sons.Weapon.HeldControllerBase>(false))
                    {
                        var m = c.GetComponentInChildren<Renderer>().sharedMaterial;
                        var sh = m.shader;
                        var l2 = new List<string>();
                        for (int i = 0; i < sh.GetPropertyCount(); i++)
                            if (sh.GetPropertyType(i) == UnityEngine.Rendering.ShaderPropertyType.Texture)
                                l2.Add(sh.GetPropertyName(i) + "=" + (m.GetTexture(sh.GetPropertyName(i))?.name ?? "-"));
                        RLog.Msg("[A] " + string.Join(" ", l2));
                    }
                    break;
                default: Ordenes?.Invoke(a); break;
            }
        }
        catch (Exception ex) { RLog.Error("[A] " + ex); }
        RLog.Msg($"[A] '{l}' hecho");
    }

    private static Sons.Ai.Vail.VailActor _mira;
    private static float _miraAlto, _miraHasta;
    internal static Action<string[]> Ordenes;
    private static GameObject _pareja;
    private static Material _brillo;
    private static GameObject _objeto;
    private static Sons.Items.Core.WeaponMod _quitado;
}
#endif
