// SOLO PARA PRUEBAS (-p:Prueba=si). Mirar y probar las construcciones.
#if PRUEBA
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using Sons.Crafting.Structures;
using SonsSdk;
using Sons.Inventory;
using TheForest.Utils;
using UnityEngine;
namespace Agricultura;

internal static partial class Prueba
{
    private static void ArbolCorto(Transform t, string s, int max)
    {
        var c = string.Join(" ", t.GetComponents<Component>().Where(x => x != null).Select(x => x.GetIl2CppType().Name).Where(x => x is not ("Transform" or "MeshFilter")));
        var mf = t.GetComponent<MeshFilter>();
        Dice($"{s}{t.name}{(t.gameObject.activeSelf ? "" : " (apagado)")} p{t.localPosition.ToString("F2")} capa {t.gameObject.layer}: {c}{(mf != null
        ? $" malla {mf.sharedMesh?.name} {mf.sharedMesh?.bounds.size.ToString("F2")}"
        : "")}");
        if (max <= 0)
            return;
        for (int i = 0; i < t.childCount; i++)
            ArbolCorto(t.GetChild(i), s + "  ", max - 1);
    }

    private static Transform Cerca(string n)
    {
        Transform r = null;
        float m = 60f;
        foreach (var x in UnityEngine.Object.FindObjectsOfType<BoltEntity>())
        {
            if (!x.name.StartsWith(n))
                continue;
            float d = Vector3.Distance(x.transform.position, LocalPlayer.Transform.position);
            if (d < m)
            {
                m = d;
                r = x.transform;
            }
        }
        return r;
    }

    private static float _rastro, _rastroProx;
    private static string _rastroAnt = "";

    private static void Rastro()
    {
        if (Time.time < _rastroProx || Fogon.Todos.Count == 0)
            return;
        _rastroProx = Time.time + .1f;
        var f = Fogon.Todos[0];
        var p = f.transform.InverseTransformPoint(LocalPlayer.Transform.position);
        string s = $"en ({p.x:F2}, {p.y:F2}, {p.z:F2}) salud {LocalPlayer.Vitals.Health._currentValue:F0} prendiendo {f.Fuegos[0]?._cookingSystem?._isLightingFire}/{f.Fuegos[1]?._cookingSystem?._isLightingFire}";
        if (s == _rastroAnt)
            return;
        _rastroAnt = s;
        Dice($"rastro {Time.time:F1} " + s);
    }

    private static bool OrdenObra(string[] a)
    {
        var y = LocalPlayer.Transform;
        var db = ScrewStructureManager._instance?._database?._recipes;
        switch (a[0])
        {
            case "planos":
                foreach (var r in db)
                {
                    if (r == null)
                        continue;
                    var b = r._builtPrefab;
                    var n = r._structureNodePrefab;
                    string f = a.Length > 1 ? a[1] : "";
                    string comp = b == null
                    ? "sin prefab"
                    : string.Join(",", b.GetComponentsInChildren<MonoBehaviour>(true).Where(x => x != null).Select(x => x.GetIl2CppType().Name).Distinct().Where(x => x.Contains("lectric") || x.Contains("Screw") || x.Contains("Fire") || x.Contains("Cook")).Take(9));
                    string l = $"plano {r._id} {r.name} '{r._displayName}' tipo {r._category} pide {string.Join("+", (r._ingredients?.ToArray() ?? new StructureCraftingRecipeIngredient[0]).Where(i => i != null).Select(i => i.Count + "x" + i.ItemId))} red {r._boltPrefabId}; construido {b?.name}: {comp}";
                    if (f == "" || l.Contains(f, StringComparison.OrdinalIgnoreCase))
                        Dice(l);
                }
                return true;
            case "plano":
                {
                    var r = ConstructionTools.GetRecipe(int.Parse(a[1]));
                    int h = a.Length > 2 ? int.Parse(a[2]) : 4;
                    Dice("== nodo");
                    ArbolCorto(r._structureNodePrefab.transform, "", h);
                    Dice("== construido");
                    if (r._builtPrefab != null)
                        ArbolCorto(r._builtPrefab.transform, "", h);
                    return true;
                }
            case "perfil":
                foreach (var e in Construction.ElementProfileDatabase._instance._profiles)
                {
                    if (e == null || !e.name.Contains(a[1], StringComparison.OrdinalIgnoreCase))
                        continue;
                    Dice($"perfil {e._id} {e.name}; sin contar {e._ignoreInElementsCount}; desarma {e._allowsDisassembling} rinde {e._disassembleItemYield} de {e._item?.name}; a plano {e._disassemblesToScrew?.name}; prefab {e._prefab?.name}");
                    if (a.Length > 2 && e._prefab != null)
                        ArbolCorto(e._prefab.transform, "", int.Parse(a[2]));
                }
                return true;
            case "receta":
                {
                    var r = ConstructionTools.GetRecipe(int.Parse(a[1]));
                    Dice($"{r.name}: libre {r._useFreeFormStructures} híbrida {r._hybridFreeFormAndScrew} usa construido {r.UsesBuiltPrefab} terminado {r.CompletedStructurePrefab?.name} ancla {r._anchor} modo {r._placeMode} capa {r._category} desc {r._isDiscovered} pág {r._recipePageId} reubica {r._relocateMode} girable {r._canBeRotated} alinea {r._alignToSurface} arriba {r._forceUp} img {r._recipeImage?.name} loc {r._localizationId} audio {r._craftCompleteAudioEvent}");
                    return true;
                }
            case "libro":
                {
                    var b = SonsSdk.ItemTools.GetHeldPrefab(552).GetComponent<Sons.Weapon.BlueprintBookController>();
                    Dice($"pestañas {string.Join(",", b._categoryStartingPage.ToArray())} de {b._tabs.Count}; descubribles {b._discoverableTabs?.Count}");
                    int i = 0;
                    foreach (var g in b._pages._pages)
                        Dice($"pág {i++}: {g._pageTitleLocalizationId} arriba {g._topRecipe?.name} abajo {g._bottomRecipe?.name} img {g._pageImage?.name} {g._pageImage?.width}x{g._pageImage?.height} {g._pageImage?.format}");
                    return true;
                }
            case "sacaimg":
                {
                    var t = Resources.FindObjectsOfTypeAll<Texture2D>().First(x => x.name == a[1]);
                    var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    Graphics.Blit(t, rt);
                    var v = RenderTexture.active;
                    RenderTexture.active = rt;
                    var n = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
                    n.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
                    n.Apply();
                    RenderTexture.active = v;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "..", "UserData", "T_" + a[1] + ".png"), UnityEngine.ImageConversion.EncodeToPNG(n));
                    Dice("imagen guardada");
                    return true;
                }
            case "veobra":
                {
                    var c = Cerca(a.Length > 1 ? a[1] : "Agro_");
                    if (c == null)
                    {
                        Dice("no hay obra cerca");
                        return true;
                    }
                    float d = a.Length > 2 ? F(a[2]) : 2.5f, al = a.Length > 3 ? F(a[3]) : .7f, g = a.Length > 4 ? F(a[4]) : 0;
                    var o = c.position + Quaternion.Euler(0, g, 0) * Vector3.forward * d;
                    if (Physics.Raycast(o + Vector3.up * 4f, Vector3.down, out var q, 9f, LayerMask.GetMask("Terrain")))
                        o = q.point;
                    LocalPlayer.SetPosition(o + Vector3.up * .05f);
                    LocalPlayer.Rigidbody.velocity = Vector3.zero;
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(c.position + Vector3.up * al - (o + Vector3.up * 1.72f)));
                    Dice($"miro {c.name} en {c.position.ToString("F2")}");
                    return true;
                }
            case "echa":
                {
                    var n = Cerca("Agro_").GetComponent<StructureCraftingNode>();
                    foreach (var l in n._craftingIngredientLinks.ToArray())
                    {
                        int id = l.Ingredient.ItemId, k = l.RemainingCount;
                        if (a.Length > 1 && a[1] != id.ToString())
                            continue;
                        if (a.Length > 2)
                            k = int.Parse(a[2]);
                        Dice($"{id} x{k}: {n.TryAddIngredient(id, k, true)}");
                        if (n == null || n._pendingDestroy)
                            break;
                    }
                    return true;
                }
            case "interruptor":     // interruptor [Agro_x x y z]: dónde sale el dibujo de encender de cada aparato, y moverlo
                foreach (var q in Aparato.Todos.Where(q => q.GetComponent<Sons.Electricity.ElectricDevice>() != null))
                    foreach (var e in q.GetComponentsInChildren<Sons.Gui.Input.LinkUiElement>(true))
                    {
                        if (a.Length > 4 && q.name.StartsWith(a[1]))
                            e.transform.position = q.transform.TransformPoint(new Vector3(F(a[2]), F(a[3]), F(a[4])));
                        Dice($"{q.name} {e.name} de {e.transform.parent?.name}/{e.transform.parent?.parent?.name} en {q.transform.InverseTransformPoint(e.transform.position):F2} activo {e.isActiveAndEnabled} {string.Join(",", e.GetComponents<Component>().Select(z => z.GetIl2CppType().Name))}");
                    }
                return true;
            case "quitaobra":
                {
                    var c = Cerca(a.Length > 1 ? a[1] : "Agro_");
                    if (c == null)
                        return true;
                    var n = c.GetComponent<StructureCraftingNode>();
                    if (n != null)
                        n.CancelStructure();
                    else
                        c.GetComponent<ScrewStructureDestruction>().DestroyStructure();
                    Dice("quitada " + c.name);
                    return true;
                }
            case "asps":
                Dice($"{Aparato.Todos.Where(q => q.Corriente || q.transform.Find(Aparato.SitioCorriente) != null).Count()} eléctricos");
                foreach (var x in Aparato.Todos.Where(q => q.Corriente || q.transform.Find(Aparato.SitioCorriente) != null))
                {
                    var d = x.GetComponent<Sons.Electricity.ElectricDevice>();
                    var g = d.PowerGrid;
                    Dice($"{x.transform.position.ToString("F1")} andando {x.Corriente} echa {x.Echa} datos {(x.P == null ? "-" : Cartel.Texto(x.P))}; giro {x.transform.Find("Renderables/TopSpinPivot").localEulerAngles.ToString("F0")}; encendido {d.IsOn}; gasta {d.PowerDrain}; red {(g == null
                    ? "ninguna"
                    : $"{g.Id} da {g.CurrentPowerOutput} de {g.CurrentPowerLoad} sobrecarga {g.IsOverloaded}")}; cable {d.Wire != null}");
                }
                return true;
            case "rastro": _rastro = Time.time + F(a[1]); return true;
            case "apaga":
                foreach (var f in Fogon.Todos)
                    for (int i = 0; i < 2; i++)
                        if (a.Length < 2 || a[1] == i.ToString())
                        {
                            var x = f.Fuegos[i]._cookingSystem;
                            x.SetLitStatus(false);
                            x.Off();
                            Dice($"apagado {i}: {!x.IsLit}");
                        }
                return true;
            case "frentea":
                {
                    var f = Fogon.Todos[0];
                    var q = f.transform.TransformPoint(new Vector3(F(a[1]), 0, F(a[2])));
                    LocalPlayer.SetPosition(q + Vector3.up * .08f);
                    var m = f.transform.TransformPoint(Fogon.Sitios[int.Parse(a[3])]);
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(m - q - Vector3.up * 1.8f));
                    return true;
                }
            case "frentefuego":
                {
                    var c = Fuego().transform.position;
                    var d = LocalPlayer.Transform.position - c;
                    d.y = 0;
                    d = d.normalized * F(a[1]);
                    var q = c + d;
                    if (Physics.Raycast(q + Vector3.up * 2f, Vector3.down, out var h, 9f, LayerMask.GetMask("Terrain")))
                        q = h.point;
                    LocalPlayer.SetPosition(q + Vector3.up * .08f);
                    LocalPlayer.Rigidbody.velocity = Vector3.zero;
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(c + Vector3.up * (a.Length > 2 ? F(a[2]) : .2f) - q - Vector3.up * 1.72f));
                    return true;
                }
            case "porque":
                {
                    var c = Fuego().CookingSurface;
                    var pt = c.GetCookingPot;
                    var b = LocalPlayer.Transform.root.GetComponentInChildren<Sons.Gameplay.GrabBag.GrabBagController>(true);
                    Dice($"superficie vale {c.IsValid()} ocupada {c._isBusy}/{c.IsBusy} olla {c.HasCookingPot} vale {pt.GetIsValid()} guardado {(pt._isValid.HasValue ? pt._isValid.Value.ToString() : "nada")} cocida {pt.IsCooked} agua {pt.HasWater} limpia {pt.HasCleanWater} foco {pt._isFocused}; bolsa {b != null} receptor {b?.ReceiverIsValid} lanzando {b?._tossedItemObject != null} {b?._itemInstanceToToss?._itemID} guardando {b?._isPuttingAway}");
                    foreach (var id in new[] { 21706, 21703, 433, 517 })
                    {
                        var it = LocalPlayer.Inventory.GetItemInstanceOfType(id) ?? new ItemInstance(id);
                        Dice($"  {id}: sirve {c.IsValidItem(id)} bolsa deja {b?.CanDoCookingInteraction(it)}");
                    }
                    return true;
                }
            case "puestos":
                foreach (var f in Fogon.Todos)
                    foreach (var x in f.Fuegos)
                        foreach (var g in x.GetComponentsInChildren<Sons.Ai.Vail.StimuliTypes.PlayerCampFireStimuli>(true))
                        {
                            string r = "";
                            for (int k = 0; k < g.transform.childCount; k++)
                                r += " " + f.transform.InverseTransformPoint(g.transform.GetChild(k).position).ToString("F2");
                            Dice($"puestos {g.gameObject.activeInHierarchy}:{r}");
                        }
                return true;
            case "nodos":
                foreach (var n in UnityEngine.Object.FindObjectsOfType<StructureCraftingNode>())
                {
                    Dice($"sin terminar {n.name} en {n.transform.position.ToString("F2")}");
                    if (a.Length > 1)
                        n.CancelStructure();
                }
                return true;
            case "barre":
                {
                    int k = 0;
                    foreach (var g in UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.PickUp>())
                        if (a.Skip(2).Contains(g._itemId.ToString())
                        && Vector3.Distance(g.transform.position, LocalPlayer.Transform.position) < F(a[1]))
                        {
                            var r = g.transform;
                            while (r.parent != null && r.GetComponent<Rigidbody>() == null)
                                r = r.parent;
                            Dice($"barrido {r.name} {g._itemId}");
                            UnityEngine.Object.Destroy(r.gameObject);
                            k++;
                        }
                    Dice($"barridos {k}");
                    return true;
                }
            case "entidades":
                foreach (var e in UnityEngine.Object.FindObjectsOfType<BoltEntity>())
                    if (e.name.StartsWith("Agro_")
                    || e.name.Contains("FireStructure")
                    || e.GetComponent<Construction.FireStructure>() != null)
                        Dice($"entidad {e.name} molde {e._prefabId} unida {e.isAttached} mía {(e.isAttached ? e.isOwner : false)} red {(e.isAttached ? e.networkId.ToString() : "-")} en {e.transform.position.ToString("F1")}");
                return true;
            case "textoslibro":
                {
                    Dice($"tabla del libro según el juego: '{Sons.Weapon.BlueprintBookController.ItemsTableReferenceKey}'");
                    {
                        var q = LocalizationTools.ItemsTable;
                        foreach (var k in new[] { "BLUEPRINT_PAGE_UTILITY", "AGRO_HOJA", "BLUEPRINT_RAIN_CATCHER" })
                            Dice($"en Items {k}: {q.GetEntry(k)?.LocalizedValue}");
                    }
                    var t = LocalizationTools.BlueprintBookTable;
                    Dice($"tabla {t?.name} {t?.GetInstanceID()} idioma {t?.LocaleIdentifier.Code} entradas {t?.Count}");
                    foreach (var k in new[] { "AGRO_HOJA", "AGRO_PLANO_21761", "AGRO_PLANO_21763", "BLUEPRINT_PAGE_UTILITY", "BLUEPRINT_PAGE_3D_PRINTER" })
                    {
                        var e = t.GetEntry(k);
                        Dice($"{k}: entrada {(e == null ? "no" : e.Value + " / " + e.LocalizedValue + " id " + e.KeyId)}; traducido '{Sons.Weapon.BlueprintBookController.GetTranslation(k)}'");
                    }
                    foreach (var id in new[] { 21761, 21763, 56 })
                    {
                        var r = ConstructionTools.GetRecipe(id);
                        Dice($"{r.name}: '{r._displayName}' clave '{r._localizationId}'");
                    }
                    return true;
                }
            case "pestanas":
                {
                    Sons.Weapon.BlueprintBookController b = null;
                    foreach (var x in UnityEngine.Object.FindObjectsOfType<Sons.Weapon.BlueprintBookController>())
                        b = x;
                    b ??= SonsSdk.ItemTools.GetHeldPrefab(552).GetComponent<Sons.Weapon.BlueprintBookController>();
                    Dice($"libro {b.name} página {b._currentPageIndex} pestaña {b._activatedTab} de {b._tabs.Count}; inicios {string.Join(",", b._categoryStartingPage.ToArray())}; descubribles {string.Join(",", b._discoverableTabs.ToArray().Select(x => x?.name))}");
                    int i = 0;
                    foreach (var g in b._tabs)
                        Dice($"  {i++} {g?.transform.parent?.name}/{g?.name} hoja {g?._tabPageIndex} puesto {g?._pageSlot} nueva {g?._forceNewCategory} raíz {g?._rootTab?.name} en {g?.transform.localPosition.ToString("F4")} {g?.gameObject.activeSelf}");
                    return true;
                }
            case "lenguetas":
                {
                    Sons.Weapon.BlueprintBookController b = null;
                    foreach (var x in UnityEngine.Object.FindObjectsOfType<Sons.Weapon.BlueprintBookController>())
                        b = x;
                    b ??= SonsSdk.ItemTools.GetHeldPrefab(552).GetComponent<Sons.Weapon.BlueprintBookController>();
                    ArbolCorto(b._tabs[22].transform, "  ", 12);
                    return true;
                }
            case "ratonlibro":
                {
                    foreach (var b in UnityEngine.Object.FindObjectsOfType<Sons.Weapon.BlueprintBookController>())
                    {
                        var v = b._virtualMouse;
                        Dice($"LIBRO hoja {b._currentPageIndex} raton {b._mouseScreenPosition.x:F0} {b._mouseScreenPosition.y:F0} pantalla {Screen.width} {Screen.height}");
                    }
                    return true;
                }
            case "agacha":
                foreach (var f in Resources.FindObjectsOfTypeAll<Construction.CookingFireNew>())
                    Dice($"agacha {f._leanToLight} {f.transform.root.name}/{f.name} escena {f.gameObject.scene.IsValid()} daño {f._fireDamage?.GetComponent<Collider>()?.bounds.size.ToString("F2")}");
                return true;
            case "rinde":
                Fogon.Rinde = F(a[1]);
                foreach (var f in Fogon.Todos)
                    foreach (var x in f.Fuegos)
                        if (x != null)
                        {
                            x._cookingSystem._fuel._drainRate = .0533333f;
                            x._cookingSystem._fuel._drainRateRaining = .1777778f;
                        }
                return true;
            case "lena":
                foreach (var c in UnityEngine.Object.FindObjectsOfType<Construction.CookingFireNew>())
                {
                    bool f = Fogon.Todos.Any(z => z != null && z.Fuegos.Any(w => w != null && w._cookingSystem == c));
                    Dice($"leña {(f ? "fogón" : "suelta")} {c.transform.position:F0} prendido {c.IsLit} queda {c._fuel.Amount:F2}/{c._fuel._fuelMax:F1} gasta {c._fuel._drainRate}/{c._fuel._drainRateRaining} próxima rama {c._fuel._nextFuelSourceCollapse:F1} fuentes {string.Join(" ", c._fuelSources.ToArray().Select(z => z._fuelAmount))} t {Time.time:F1}");
                }
                return true;
            case "gasta":
                foreach (var f in Fogon.Todos)
                {
                    f.Fuegos[int.Parse(a[1])]._cookingSystem.MpSetFuel(F(a[2]), false);
                }
                return true;
            case "fogones":
                Dice($"{Fogon.Todos.Count} fogones; fuegos en el mundo {UnityEngine.Object.FindObjectsOfType<Construction.FireStructure>(true).Length}");
                foreach (var f in Fogon.Todos)
                    for (int i = 0; i < 2; i++)
                    {
                        var x = f.Fuegos[i];
                        Dice($"  {f.transform.position.ToString("F1")} fuego {i}: {(x == null
                        ? "no"
                        : $"número {x.InstanceID} en {f.transform.InverseTransformPoint(x.transform.position).ToString("F2")} leña {x.CountFuelElements()}/{x.CountElements()} prendido {x._cookingSystem?.IsLit} completo {x.IsCompleted()}")}");
                    }
                return true;
            case "fuego":     // fuego <forma>: prueba de cómo se crea una fogata
                {
                    var e = Construction.ElementProfileDatabase._instance._profiles;
                    Construction.ElementProfile pf = null;
                    foreach (var x in e)
                        if (x != null && x.name == "FireProfile")
                            pf = x;
                    var p = y.position + y.forward * 2f;
                    if (Physics.Raycast(p + Vector3.up, Vector3.down, out var h, 5f, LayerMask.GetMask("Terrain")))
                        p = h.point;
                    var n = Construction.StructureCreationUtils.GetNewFire(p, y.rotation);
                    Dice($"creado {n.name} número {n.InstanceID} hijos {n.transform.childCount}; raíz {n.ElementRoot?.name}");
                    Construction.StructureElement r = null;
                    switch (int.Parse(a[1]))
                    {
                        case 0:
                            r = n.AddElement(pf._prefab);
                            break;
                        case 1:
                            r = n.AddElement(pf._prefab, p, y.rotation);
                            break;
                        case 2:
                            Dice("sí? " + n.TryAddElementFromPresetTemplate(pf._prefab, out r));
                            break;
                        case 3:
                            Dice("sí? " + n.TryAddElementFromFuelTemplate(pf._prefab, out r));
                            break;
                        case 6:
                            n.AddElement(pf._prefab);
                            Dice($"uno: {n.CountElements()}");
                            Dice("palo 1: " + n.TryAddElementFromFuelTemplate(pf._prefab, out r) + " " + r?.name);
                            Dice("palo 2: " + n.TryAddElementFromFuelTemplate(pf._prefab, out r) + " " + r?.name);
                            n.OnElementsChanged();
                            break;
                        case 4:
                            var m = UnityEngine.Object.FindObjectOfType<Construction.ConstructionManager>();
                            m.AddElementToStructure(n, p, y.rotation, pf.TryCast<Construction.IPlaceElementProfile>());
                            break;
                    }
                    Dice($"pieza {r?.name}; piezas {n.CountElements()} leña {n.CountFuelElements()} completo {n.IsCompleted()} cocina {n._cookingSystem?.name} número {n.InstanceID}");
                    return true;
                }
            case "arbolfuego":
                foreach (var f in UnityEngine.Object.FindObjectsOfType<Construction.FireStructure>(true))
                {
                    Dice($"{f.name} {f.transform.position.ToString("F2")} número {f.InstanceID}");
                    Arbol(f.transform);
                }
                return true;
            case "transparentes":
                {
                    int k = 0;
                    foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                    {
                        if (m.renderQueue < 2900 || !m.shader.name.Contains("Lit") || m.name.Contains("Agro"))
                            continue;
                        if (k++ > 60)
                            break;
                        Dice($"{m.name} | {m.shader.name} | {m.renderQueue} | sup {(m.HasProperty("_SurfaceType") ? m.GetFloat("_SurfaceType") : -1)} color {(m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F2") : "-")} | {string.Join(" ", m.shaderKeywords)}");
                    }
                    return true;
                }
            case "llaves":
                Dice(string.Join(" ", Dibujo.Plastico.shaderKeywords) + " | " + Dibujo.Plastico.shader.name + " " + Dibujo.Plastico.renderQueue);
                return true;
            case "plastico":
                {
                    var o = Resources.FindObjectsOfTypeAll<Material>().First(x => x.name == string.Join(" ", a.Skip(1)));
                    var n = new Material(o) { name = "Agro_prueba" };
                    foreach (var r in Resources.FindObjectsOfTypeAll<MeshRenderer>())
                        if (r.name.StartsWith("inv_") || r.sharedMaterial?.name == "Agro_prueba")
                            r.sharedMaterial = n;
                    Dice("puesto " + o.name);
                    return true;
                }
            case "difmat":
                {
                    var o = Resources.FindObjectsOfTypeAll<Material>().First(x => x.name == string.Join(" ", a.Skip(1)));
                    var n = Dibujo.Plastico;
                    var sh = o.shader;
                    Dice("difiere de " + o.name + " llaves " + string.Join(" ", o.shaderKeywords));
                    for (int i = 0; i < sh.GetPropertyCount(); i++)
                    {
                        var k = sh.GetPropertyName(i);
                        var t = sh.GetPropertyType(i);
                        if (t is UnityEngine.Rendering.ShaderPropertyType.Float or UnityEngine.Rendering.ShaderPropertyType.Range or UnityEngine.Rendering.ShaderPropertyType.Int)
                        {
                            if (o.GetFloat(k) != n.GetFloat(k))
                                Dice($"{k}: {o.GetFloat(k)} / mío {n.GetFloat(k)}");
                        }
                        else if (t == UnityEngine.Rendering.ShaderPropertyType.Texture)
                        {
                            var x = o.GetTexture(k);
                            var y2 = n.GetTexture(k);
                            if (x != null || y2 != null)
                                Dice($"{k}: {x?.name} / mío {y2?.name}");
                        }
                        else if (o.GetVector(k) != n.GetVector(k))
                            Dice($"{k}: {o.GetVector(k).ToString("F2")} / mío {n.GetVector(k).ToString("F2")}");
                    }
                    for (int i = 0; i < n.passCount; i++)
                        if (o.GetShaderPassEnabled(o.GetPassName(i)) != n.GetShaderPassEnabled(n.GetPassName(i)))
                            Dice($"paso {n.GetPassName(i)}: {o.GetShaderPassEnabled(o.GetPassName(i))} / mío {n.GetShaderPassEnabled(n.GetPassName(i))}");
                    return true;
                }
            case "aqui":
                {
                    var o = Aparato.Todos.OrderBy(q => (q.transform.position - y.position).sqrMagnitude).First(q => q.Tipo.ToString() == a[1]);
                    if (o.P != null)
                    {
                        if (a[2] == "agua")
                            o.P.Agua = F(a[3]);
                        if (a[2] == "umbral")
                            o.P.Repite = byte.Parse(a[3]);
                        Aparato.Tocar(o.P);
                    }
                    Dice($"{o.Tipo} {o.P?.Num}: {(o.P == null ? "sin datos" : Cartel.Texto(o.P))}");
                    return true;
                }
            case "rotulos":
                foreach (var o in Aparato.Todos)
                    Dice($"{o.name} {(o.transform.position - y.position).magnitude:F1} m: {(o.P == null ? "sin datos" : Cartel.Texto(o.P))} · corriente {o.Corriente} echa {o.Echa} · agua {o.P?.Agua:F3}");
                Dice($"mangueras {Tuberia.Cuantos}");
                return true;
            case "secas":
                foreach (var p in Huerto.M.Parcelas)
                    if (p.Tipo == Clase.Bancal)
                        Dice($"{p.Num}: {Cartel.Texto(p)} agua {p.Agua:F2} bajo {p.Bajo} {(new Vector3(p.X, p.Y, p.Z) - y.position).magnitude:F1} m");
                return true;
            case "distancias":
                foreach (var r in Resources.FindObjectsOfTypeAll<StructureRecipe>())
                {
                    var b = r._structureNodePrefab?.GetComponent<BoxCollider>();
                    if (b == null)
                        continue;
                    var z = b.size;
                    if (z.x < 2.2f && z.z < 2.2f && !r.name.Contains("gro"))
                        continue;
                    Dice($"{r._id} {r.name} caja {b.size.ToString("F1")} c {b.center.ToString("F1")} min {r._minPlaceDistance} mult {r._maxDistanceMultiplier} propia {r._useOverridePlacementSize} {r._overridePlacementSize} prof {r._placementDepthSizeRatio} radio {r._castRadiusFormula} capas {r._useOverrideOverlapsLayerMask} cimiento {r._autoFoundation} modo {r._placeMode} alinea {r._alignToSurface}");
                }
                return true;
            case "coloca":
                {
                    var ac = Resources.FindObjectsOfTypeAll<TheForest.Player.Actions.PlayerStructurePlaceAction>().First(x => x.gameObject.scene.IsValid());
                    var o = ac._defaultPlaceOperation;
                    Dice($"giro silueta {o.PreviewStructureNode?.transform.eulerAngles.y:F0} jugador {y.eulerAngles.y:F0} desvío {o._recipe?._initialPlacementRotationOffset.ToString("F0")}");
                    Dice($"rango {o._maxPlacementRange} umbral {o._placementBoundsThreshold} ángulo {o._placementRayAngleOffset} capas {o._invalidOverlapsLayerMask.value:x} vale {o.HasValidPlacementTarget} verde {o.ShowGhostAsValid}");
                    var n = o.PreviewStructureNode;
                    if (n != null)
                    {
                        var b = n.GetComponent<BoxCollider>();
                        foreach (var c in Physics.OverlapBox(b.transform.TransformPoint(b.center), b.size / 2, b.transform.rotation, o._invalidOverlapsLayerMask))
                            Dice($"toca {c.name} de {c.transform.root.name} capa {LayerMask.LayerToName(c.gameObject.layer)} gatillo {c.isTrigger}");
                    }
                    return true;
                }
            case "capas":
                {
                    string r = "";
                    for (int i = 0; i < 32; i++)
                        if (!Physics.GetIgnoreLayerCollision(i, y.gameObject.layer))
                            r += $"{i} {LayerMask.LayerToName(i)}, ";
                    Dice("jugador choca con " + r);
                    foreach (var id in new[] { 48, 30, 26, 60, 99 })
                    {
                        var b = ConstructionTools.GetRecipe(id)?.CompletedStructurePrefab;
                        if (b == null)
                            continue;
                        Dice($"{id} {b.name}: " + string.Join(", ", b.GetComponentsInChildren<Collider>(true).Where(q => !q.isTrigger).Select(q => $"{q.name}:{LayerMask.LayerToName(q.gameObject.layer)}").Distinct().Take(12)));
                    }
                    return true;
                }
            case "paredes":
                {
                    var c = Cerca(a[1]);
                    foreach (var b in c.GetComponentsInChildren<Collider>(true))
                        Dice($"{b.name} activo {b.enabled && b.gameObject.activeInHierarchy} capa {LayerMask.LayerToName(b.gameObject.layer)} gatillo {b.isTrigger} caja {b.bounds.center.ToString("F1")} {b.bounds.size.ToString("F1")}; jugador choca {!Physics.GetIgnoreLayerCollision(b.gameObject.layer, y.gameObject.layer)}");
                    foreach (var b in y.GetComponentsInChildren<Collider>())
                        if (!b.isTrigger)
                            Dice($"jugador {b.name} capa {LayerMask.LayerToName(b.gameObject.layer)} {b.GetIl2CppType().Name} choca prop {!Physics.GetIgnoreLayerCollision(b.gameObject.layer, LayerMask.NameToLayer("Prop"))}");
                    return true;
                }
            case "corriente":
                foreach (var x in Aparato.Todos.Where(q => q.Corriente || q.transform.Find(Aparato.SitioCorriente) != null))
                    x.GetComponent<Sons.Electricity.ElectricDevice>().SetHasPower(a[1] == "1", false);
                return true;
            case "almacen":     // almacen <Clase> [mete|saca <cultivo> <n>] | [deja|trae <cultivo> <genes> <n>] | [abre] | [avance x] | [resiembra 0|1]
                {
                    var o = Aparato.Todos.OrderBy(q => (q.transform.position - y.position).sqrMagnitude).First(q => q.Tipo.ToString() == a[1]);
                    var p = o.P;
                    string h = a.Length > 2 ? a[2] : "";
                    if (h == "mete")
                        Bolsa.Mete(p, byte.Parse(a[3]), int.Parse(a[4]));
                    if (h == "saca")
                        Bolsa.Saca_(p, byte.Parse(a[3]), int.Parse(a[4]));
                    if (h == "deja")
                        Bolsa.Deja(p, byte.Parse(a[3]), ushort.Parse(a[4]), int.Parse(a[5]));
                    if (h == "trae")
                        Bolsa.Trae(p, byte.Parse(a[3]), ushort.Parse(a[4]), int.Parse(a[5]));
                    if (h == "cual")
                        Bolsa.Cual(byte.Parse(a[3]));
                    if (h == "abre")
                    {
                        Bolsa.Cerrar();
                        Bolsa.AbrirDe(p);
                    }
                    if (h == "cierra")
                        Bolsa.Cerrar();
                    if (h == "avance")
                    {
                        p.Avance = F(a[3]);
                        Aparato.Tocar(p);
                    }
                    if (h == "resiembra")
                        p.Repite = byte.Parse(a[3]);
                    Dice($"{Cartel.Texto(p)} | {(p.Cosas == null ? "" : string.Join(",", p.Cosas))} | {p.Como} repite {p.Repite}");
                    return true;
                }
            case "estacion":
                {
                    var sm = Sons.Atmosphere.SeasonsManager.Instance;
                    var s = (Sons.Atmosphere.SeasonsManager.Season)int.Parse(a[1]);
                    Sons.Atmosphere.SeasonsManager.SetSeasonSwitchInstant(true);
                    sm.LockSeason(s);
                    sm.SetSeason(s);
                    try
                    {
                        TheForest.DebugConsole.Instance?._season(s.ToString().ToLowerInvariant());
                    }
                    catch { }
                    try
                    {
                        sm.UpdateReceiversSeason();
                    }
                    catch { }
                    Dice("estación " + Sons.Atmosphere.SeasonsManager.ActiveSeason);
                    return true;
                }
            case "matas":
                foreach (var p in Huerto.M.Parcelas)
                    if (p.Tipo == Clase.Bancal)
                        Dice($"mata {p.Num} en ({p.X:F1}, {p.Z:F1}) bajo techo {p.Bajo} cultivo {p.Cultivo} avance {p.Avance:F3} agua {p.Agua:F2} salud {p.Salud:F2} muerta {p.Muerta}");
                return true;
            case "poner":
                {
                    var ac = LocalPlayer.GameObject.GetComponentInChildren<TheForest.Player.Actions.PlayerStructurePlaceAction>(true);
                    if (ac.InPlacementMode)
                        ac.ExitPlacementMode();
                    if (a[1] != "nada")
                        ac.EnterPlacementMode(ConstructionTools.GetRecipe(int.Parse(a[1])), false, false, -LocalPlayer.Transform.forward);
                    return true;
                }
            case "zona": Dice(Comun.Zona.Estado()); return true;
            case "donde_estan":
                foreach (var p in Huerto.M.Parcelas)
                    if (p.Tipo != Clase.Bancal)
                        Dice($"{p.Tipo} ({p.X:F1}, {p.Y:F1}, {p.Z:F1}) giro {p.Giro:F0}");
                return true;
            case "textos":
                {
                    var k = typeof(Comun.Idioma);
                    var fl = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
                    k.GetField("_es", fl).SetValue(null, a[1] == "es");
                    k.GetField("_mirar", fl).SetValue(null, a[1] == "auto" ? -1f : float.MaxValue);
                    Dice("textos " + a[1]);
                    return true;
                }     // solo los del mod, sin tocar el idioma del juego
            case "cuentas":
                {
                    var l = Huerto.M.Libro;
                    Dice($"frutos {string.Join(",", l.Frutos)}; cosechas {l.Cosechas}, máquina {l.Maquina}, perdidas {l.Perdidas}, secos {l.Secos}, día {l.Dia}: {string.Join(",", l.PorDia)}");
                    return true;
                }
            case "arma":
                Dice($"colocar {a[1]}: {ConstructionTools.PlaceStructureInteractive(int.Parse(a[1]))}");
                return true;
            case "ponobra":
                {
                    var r = ConstructionTools.GetRecipe(int.Parse(a[1]));
                    var p = y.position + y.forward * F(a[2]);
                    if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var q, 9f, LayerMask.GetMask("Terrain")))
                        p = q.point;
                    StructureCraftingSystem._instance.PlaceStructureNode(r, p, Quaternion.Euler(0, y.eulerAngles.y + 180f, 0), false, default, a.Length > 3 && a[3] == "ya", false, null);
                    Dice($"puesto {r.name} en {p.ToString("F2")}");
                    return true;
                }
        }
        return false;
    }
}
#endif
