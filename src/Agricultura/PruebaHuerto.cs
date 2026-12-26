// SOLO PARA PRUEBAS (-p:Prueba=si). Órdenes del huerto y medidas de rendimiento.
#if PRUEBA
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using RedLoader;
using Sons.Items.Core;
using TheForest.Utils;
using UnityEngine;
namespace Agricultura;

internal static partial class Prueba
{
    private static long _suma, _peor;
    private static int _cuadros;
    private static readonly List<float> _dt = new();
    private static float _mideHasta;
    private static string _mideQue;
    private static int _saltar;
    internal static List<(uint con, byte[] datos, bool mal)> Captura;
    private static long _tr;
    private static readonly Dictionary<string, (long Peor, long Suma, int N)> _tramos = new();

    /// <summary>Cuánto tarda cada parte del pulso.</summary>
    internal static void Tramo(string que)
    {
        long t = Stopwatch.GetTimestamp();
        if (que != null && _mideHasta > 0 && _saltar <= 0)
        {
            var v = _tramos.GetValueOrDefault(que);
            long d = t - _tr;
            _tramos[que] = (Math.Max(v.Peor, d), v.Suma + d, v.N + 1);
        }
        _tr = Stopwatch.GetTimestamp();
    }

    private static System.Collections.IEnumerator Mirar(int id, float dura)
    {
        var inv = LocalPlayer.Inventory;
        var an = LocalPlayer.Animator;
        int hm = Animator.StringToHash("RightHandHeldItemId");
        var r = new List<string>();
        string antes = "";
        float t0 = Time.time;
        if (id > 0)
            r.Add("equipar " + inv.TryEquip(id, false, true, false));
        else if (id == 0)
            inv.StashRightHandItem(false, false, false);
        while (Time.time - t0 < dura)
        {
            string e = $"mano {inv.RightHandItem?._itemID ?? 0} sigue {inv._equipmentSlotsNext[(int)EquipmentSlot.RightHand]?._itemID ?? 0} estado {inv._currentEquipState} anim {an.GetInteger(hm)}";
            for (int k = 1; k < an.layerCount && k < 6; k++)
            {
                var q = an.GetCurrentAnimatorStateInfo(k);
                var c = an.GetCurrentAnimatorClipInfo(k);
                e += $" | {k}:{(c.Length > 0 ? c[0].clip.name : "-")} {an.GetLayerWeight(k):F0}{(an.IsInTransition(k) ? "~" : "")}";
            }
            if (e != antes)
            {
                r.Add($"{Time.time - t0:F2} {e}");
                antes = e;
            }
            yield return null;
        }
        foreach (var x in r) Dice(x);
        Dice("fin del cambio");
    }

    private static string _cinta;
    private static int _cintaN, _cintaI;
    private static float _cintaCada, _cintaProx, _incHasta, _incMax;

    private static void Cinta()
    {
        if (_cinta != null && Time.unscaledTime >= _cintaProx)
        {
            _cintaProx = Time.unscaledTime + _cintaCada;
            ScreenCapture.CaptureScreenshot($"{_cinta}{_cintaI++}.png");
            if (_cintaI >= _cintaN)
                _cinta = null;
        }
        if (_incHasta <= 0)
            return;
        foreach (var r in RegaderaMano.Todas)
            if (r != null && r.Pieza != null)
                _incMax = Mathf.Max(_incMax, Vector3.Angle(r.Pieza.up, Vector3.up));
        if (Time.time > _incHasta)
        {
            _incHasta = 0;
            Dice($"la regadera se inclinó como mucho {_incMax:F0} grados; {RegaderaMano.Todas.Count} en mano");
        }
    }

    internal static void Pulso()
    {
        Cinta();
        Comparar();
        long a = Stopwatch.GetTimestamp();
        Huerto.Paso();
        long b = Stopwatch.GetTimestamp() - a;
        if (_mideHasta <= 0)
            return;
        if (_saltar-- > 0)
            return;
        _suma += b;
        _peor = Math.Max(_peor, b);
        _cuadros++;
        _dt.Add(Time.unscaledDeltaTime * 1000f);
        if (Time.unscaledTime < _mideHasta)
            return;
        _mideHasta = 0;
        _dt.Sort();
        double k = 1e6 / Stopwatch.Frequency;
        int n = _dt.Count;
        Dice($"MEDIDA {_mideQue}: {n} cuadros, {_dt.Average():F2} ms por cuadro ({1000f / _dt.Average():F0} FPS), mitad {_dt[n / 2]:F2}, peor 1% {_dt[(int)(n * .99f)]:F2}; el mod gasta {_suma * k / _cuadros:F1} µs de media y {_peor * k:F0} µs el peor cuadro; caras {UnityEngine.Rendering.OnDemandRendering.renderFrameInterval}");
        Dice("  por partes, media/peor en µs: " + string.Join(", ", _tramos.Select(x => $"{x.Key} {x.Value.Suma * k / x.Value.N:F0}/{x.Value.Peor * k:F0}")));
    }

    // compara <vueltas> <segundos>: enciende y apaga las parcelas muchas veces, para que el cansancio del PC no ensucie la medida
    private static int _vueltas;
    private static float _cadaV, _cambio;
    private static bool _con;
    private static readonly List<float> _c1 = new(), _c0 = new();
    private static readonly List<float> _dif = new();
    private static float _s1, _s0;
    private static int _n1, _n0;
    private static float[] _ley;

    private static void Comparar()
    {
        if (_vueltas <= 0)
            return;
        float t = Time.unscaledTime;
        if (t > _cambio - _cadaV + .3f)
        {
            float d = Time.unscaledDeltaTime * 1000f;
            if (_con)
            {
                _c1.Add(d);
                _s1 += d;
                _n1++;
            }
            else
            {
                _c0.Add(d);
                _s0 += d;
                _n0++;
            }
        }
        if (t < _cambio)
            return;
        _cambio = t + _cadaV;
        _con = !_con;
        for (int i = 0; i < 3; i++)
            Huerto.Lejanias[i] = _con ? _ley[i] : 0f;
        Huerto.Ya();
        if (!_con)
            return;
        if (_n0 > 0 && _n1 > 0)
            _dif.Add(_s1 / _n1 - _s0 / _n0);
        _s1 = _s0 = 0;
        _n1 = _n0 = 0;
        if (--_vueltas > 0)
            return;
        _c1.Sort();
        _c0.Sort();
        float m = _dif.Average(), e = MathF.Sqrt(_dif.Sum(x => (x - m) * (x - m)) / Math.Max(1, _dif.Count - 1) / _dif.Count);
        Dice($"COMPARA {_mideQue}: con {_c1.Average():F2} ms (mitad {_c1[_c1.Count / 2]:F2}, peor 1% {_c1[(int)(_c1.Count * .99f)]:F2}), sin {_c0.Average():F2} ms (mitad {_c0[_c0.Count / 2]:F2}, peor 1% {_c0[(int)(_c0.Count * .99f)]:F2}); cuesta {m:F2} ± {2 * e:F2} ms en {_dif.Count} vueltas; foco {Application.isFocused}");
    }

    private static Dictionary<string, string> _anim = new();

    private static bool OrdenHuerto(string[] a)
    {
        var y = LocalPlayer.Transform;
        switch (a[0])
        {
            case "huerto":
                Dice(Huerto.Estado());
                if (a.Length > 1)
                    Dice($"en el mundo {LocalPlayer.IsInWorld} cursor {Cursor.lockState} cámara {LocalPlayer.MainCamTr?.position.ToString("F2")} mira {LocalPlayer.MainCamTr?.forward.ToString("F2")} principal {Camera.main?.transform.position.ToString("F2")}; {Huerto.Rayos()}");
                return true;
            case "vaciar": Huerto.Vaciar(); return true;
            case "volcado":
                System.IO.File.WriteAllLines(U(a[1]), new[] { $"hora {Huerto.Hora():F3}" }.Concat(Huerto.M.Parcelas.Select(p => FormattableString.Invariant($"{p.X:F2} {p.Y:F2} {p.Z:F2} giro {p.Giro:F1} n {p.Nx:F2} {p.Nz:F2} labrado {p.Labrado} cultivo {p.Cultivo} avance {p.Avance:F4}"))));
                Dice("volcado");
                return true;
            case "usar":
                if (Huerto.Mirada != null) Huerto.Usar(Huerto.Mirada);
                Dice(Huerto.Estado());
                return true;
            case "labra":
                {
                    bool ok = false;
                    for (int i = 0; i < (a.Length > 1 ? int.Parse(a[1]) : 1); i++)
                        if (Physics.Raycast(y.position + Vector3.up * 1.5f + y.forward * 1.35f, Vector3.down, out var q, 4f, LayerMask.GetMask("Terrain")))
                            ok = Huerto.Labrar(q.point, q.normal, y.eulerAngles.y);
                    Dice($"labra: {ok}; {Huerto.Estado()}");
                    return true;
                }
            case "pista": AgriculturaMod.Pista(); return true;
            case "llenarla":
                {
                    var c = y.root.GetComponentInChildren<TheForest.Player.Actions.PlayerRefillContainerAction>(true);
                    var n = UnityEngine.Object.FindObjectsOfType<InteractableWaterNode>().OrderBy(q => (q.transform.position - y.position).sqrMagnitude).FirstOrDefault();
                    Dice($"llenar: acción {c != null}, agua {(n == null
                    ? "ninguna"
                    : (n.transform.position - y.position).magnitude.ToString("F1") + " m")}");
                    if (n != null)
                        c.RefillContainer(n, false);
                    return true;
                }
            case "cinta":
                _cinta = a[1];
                _cintaN = int.Parse(a[2]);
                _cintaCada = F(a[3]);
                _cintaI = 0;
                _cintaProx = 0;
                return true;
            case "tpon":    // tpon <id>: vacía la manta y pone los materiales de la receta que da ese objeto, sacándolos de la mochila
                {
                    int q = int.Parse(a[1]);
                    var f = SonsSdk.GameState.CraftingSystem;
                    f.StashAllCraftingResultItems();
                    f.StashAllIngredients();
                    while (LocalPlayer.Inventory.AmountOf(q) > 0 && LocalPlayer.Inventory.GetItemInstanceOfType(q) is { } viejo)
                        if (!LocalPlayer.Inventory.RemoveItem(q, 1, false, false, false, viejo))
                            break;
                    Sons.Crafting.CraftingRecipe r = null;
                    var b = f._recipeDatabase._recipes;
                    for (int i = 0; i < b.Count; i++)
                        if (b[i]._resultingItems is { Count: > 0 } z && z[0].Id == q)
                            r = b[i];
                    if (r == null)
                    {
                        Dice($"MANTA {q}: SIN RECETA");
                        return true;
                    }
                    string m = "";
                    for (int i = 0; i < r._ingredients.Count; i++)
                    {
                        int id = r._ingredients[i].ItemId, n = r._ingredients[i].Count;
                        var d = ItemDatabaseManager.ItemById(id);
                        var g = SonsSdk.ItemTools.GetIngredientLayoutItemGroup(id);
                        if (LocalPlayer.Inventory.AmountOf(id) < n)
                            LocalPlayer.Inventory.AddItem(id, n - LocalPlayer.Inventory.AmountOf(id));
                        m += $" {d._name}x{n}[clic derecho {d._uiData._rightClick}, tipo {d._type}, puestos {g?._layoutItems?.Count}, material {(d._type & Sons.Items.Core.Types.CraftingMaterial) != 0}]";
                        for (int k = 0; k < n; k++)
                        {
                            var it = LocalPlayer.Inventory.GetItemInstanceOfType(id);
                            if (it == null)
                            {
                                m += " FALTA";
                                break;
                            }
                            LocalPlayer.Inventory.RemoveItem(id, 1, false, false, false, it);
                            f.AddIngredient(it);
                        }
                    }
                    Dice($"MANTA {q} {ItemDatabaseManager.ItemById(q)._name}: tipo {ItemDatabaseManager.ItemById(q)._type};{m}");
                    return true;
                }
            case "tcog":
                {
                    var f = SonsSdk.GameState.CraftingSystem;
                    var c = f._craftingCog;
                    Dice($"  recetas posibles {f._availableRecipes.Count}: {string.Join(",", f._availableRecipes.ToArray().Select(r => r._resultingItems is { Count: > 0 } z ? z[0].Id.ToString() : r.Name))}; tuerca se ve {c.CogIsVisible()} dibujo {c._renderer?.enabled} activa {c.gameObject.activeInHierarchy}; fabrica {(a.Length > 1 ? f.TryCombineIngredients().ToString() : "-")}");
                    return true;
                }
            case "tres":
                {
                    int q = int.Parse(a[1]);
                    var g = SonsSdk.ItemTools.GetCraftingResultLayoutItemGroup(q);
                    if (g == null)
                    {
                        Dice("  SIN PUESTO DE RESULTADO");
                        return true;
                    }
                    int vis = 0;
                    string m = "";
                    var cc = LocalPlayer.Inventory._inventoryCutscene._inventoryCameraController;
                    for (int i = 0; i < g._layoutItems.Count; i++)
                    {
                        var x = g._layoutItems[i];
                        if (!x.gameObject.activeInHierarchy)
                            continue;
                        var re = x.GetComponentsInChildren<Renderer>().Where(z => z.enabled).ToArray();
                        if (re.Length > 0)
                            vis++;
                        var caja = re.Length > 0 ? re[0].bounds : default;
                        var v = cc._camera.WorldToViewportPoint(caja.center);
                        m += $" [{x.name} dibujos {re.Length} tamaño {caja.size.ToString("F2")} pantalla {v.x:F2},{v.y:F2} zonas {string.Join("+", x.GetComponentsInChildren<Collider>().Select(z => z.GetIl2CppType().Name + ":" + (z.enabled ? "sí" : "no") + ":" + z.gameObject.layer))}]";
                    }
                    Dice($"  resultado: se ven {vis};{m}; en mochila {LocalPlayer.Inventory.AmountOf(q)}");
                    return true;
                }
            case "tarbol":
                Arbol(SonsSdk.ItemTools.GetCraftingResultLayoutItemGroup(int.Parse(a[1])).transform);
                return true;
            case "tanima":
                {
                    var b = SonsSdk.GameState.CraftingSystem._recipeDatabase._recipes;
                    Dice("animaciones " + string.Join("; ", b.ToArray().GroupBy(r => r._animationStateName ?? "nada").Select(g => $"'{g.Key}': {string.Join(",", g.Select(r => r._resultingItems is { Count: > 0 } z ? z[0].Id.ToString() : r.Name).Take(9))}")));
                    return true;
                }
            case "tsin":
                {
                    var b = SonsSdk.GameState.CraftingSystem._recipeDatabase._recipes;
                    for (int i = 0; i < b.Count; i++)
                        if (b[i]._resultingItems is { Count: > 0 } z && z[0].Id == int.Parse(a[1]))
                        {
                            b[i]._animationStateName = a.Length > 2 ? a[2] : "";
                            Dice($"animación de {a[1]}: '{b[i]._animationStateName}' tiene {b[i].HasCraftAnimation}");
                        }
                    return true;
                }
            case "tagarra":
                {
                    int q = int.Parse(a[1]);
                    SonsSdk.ItemTools.GetCraftingResultLayoutItemGroup(q).StashToInventory();
                    Dice($"  agarrado: en mochila {LocalPlayer.Inventory.AmountOf(q)}");
                    return true;
                }
            case "recorre":    // recorre: con el libro en la mano, pone cada hoja y dice en cuáles falla el juego
                {
                    foreach (var b in UnityEngine.Object.FindObjectsOfType<Sons.Weapon.BlueprintBookController>())
                    {
                        int era = b._currentPageIndex, act = b._activatedTab, mal = 0;
                        Dice($"LIBRO hoja {era} pestaña {act}; hojas {b._pages._pages.Count}, pestañas {b._tabs.Count}, inicios {string.Join(",", b._categoryStartingPage.ToArray())}; bloqueadas {b._blockedPages?.Count}; creativo {b._isInCreativeMode}");
                        for (int p = -1; p <= b._pages._pages.Count; p++)
                        {
                            b._currentPageIndex = p;
                            try
                            {
                                b.Update();
                            }
                            catch (Exception ex)
                            {
                                mal++;
                                Dice($"  falla en la hoja {p}: {ex.Message.Split('\n')[0]}");
                            }
                        }
                        b._currentPageIndex = era;
                        for (int t = -1; t <= b._tabs.Count; t++)
                        {
                            b._activatedTab = t;
                            try
                            {
                                b.Update();
                            }
                            catch (Exception ex)
                            {
                                mal++;
                                Dice($"  falla con la pestaña {t}: {ex.Message.Split('\n')[0]}");
                            }
                        }
                        b._activatedTab = act;
                        Dice($"  fallas {mal}");
                    }
                    return true;
                }
            case "salta":
                foreach (var b in UnityEngine.Object.FindObjectsOfType<Sons.Weapon.BlueprintBookController>())
                {
                    b.JumpToCategory(int.Parse(a[1]));
                    Dice($"salta {a[1]}: hoja {b._currentPageIndex} pestaña {b._activatedTab}");
                }
                return true;
            case "pasa":
                foreach (var b in UnityEngine.Object.FindObjectsOfType<Sons.Weapon.BlueprintBookController>())
                {
                    if (a.Length > 1)
                        b.OnCycleBackward(null);
                    else
                        b.OnCycleForward(null);
                    Dice($"pasa: hoja {b._currentPageIndex} pestaña {b._activatedTab}");
                }
                return true;
            case "inclinada":
                _incHasta = Time.time + F(a[1]);
                _incMax = 0;
                return true;
            case "pierde":
                LocalPlayer.Inventory.RemoveItem(int.Parse(a[1]), a.Length > 2 ? int.Parse(a[2]) : 1);
                Dice($"tengo {Objetos.Tengo(int.Parse(a[1]))} de {a[1]}");
                return true;
            case "da":
                Objetos.Dar(int.Parse(a[1]), a.Length > 2 ? int.Parse(a[2]) : 1);
                Dice($"tengo {Objetos.Tengo(int.Parse(a[1]))} de {a[1]}");
                return true;
            case "objetos":
                Dice(string.Join(" ", Objetos.Lista.Select(o => $"{o.Clave} {Objetos.Tengo(o.Id)}/{o.Tope}")) + $"; {Bolsa.Estado()}");
                return true;
            case "semillas":
                for (byte i = 1; i <= Motor.Fichas.Length; i++)
                    Semillas.Sumar(i, int.Parse(a[1]) - Semillas.Hay(i));
                if (a.Length > 2)
                    Semillas.Elegida = byte.Parse(a[2]);
                Dice(Bolsa.Estado());
                return true;
            case "ventana":
                {
                    if (Bolsa.Abierta)
                        Bolsa.Cerrar();
                    var c = Enum.Parse<Clase>(a[1], true);
                    Parcela q = null;
                    float m = 1e9f;
                    foreach (var p in Huerto.M.Parcelas)
                        if (p.Tipo == c)
                        {
                            float d = (new Vector3(p.X, p.Y, p.Z) - y.position).sqrMagnitude;
                            if (d < m)
                            {
                                m = d;
                                q = p;
                            }
                        }
                    if (q == null)
                    {
                        Dice("no hay");
                        return true;
                    }
                    if (a.Length > 2)
                        q.Nutri = F(a[2]);
                    if (a.Length > 3)
                        q.Materia = F(a[3]);
                    Bolsa.AbrirDe(q);
                    Dice($"{q.Num} {Bolsa.Estado()}");
                    return true;
                }
            case "panel":
                if (Bolsa.Abierta)
                    Bolsa.Cerrar();
                else Bolsa.Abrir();
                Dice(Bolsa.Estado());
                return true;
            case "suya":    // suya <campo> <valor> ...: cambia los datos de la parcela que se mira (o los dice, sin valores)
                {
                    var p = Huerto.Mirada;
                    if (p == null)
                    {
                        Dice("no se mira ninguna");
                        return true;
                    }
                    for (int i = 1; i + 1 < a.Length; i += 2)
                        switch (a[i])
                        {
                            case "agua":
                                p.Agua = F(a[i + 1]);
                                break;
                            case "nutri":
                                p.Nutri = F(a[i + 1]);
                                break;
                            case "materia":
                                p.Materia = F(a[i + 1]);
                                break;
                            case "ph":
                                p.Ph = F(a[i + 1]);
                                break;
                            case "plaga":
                                p.Plaga = (Plaga)int.Parse(a[i + 1]);
                                break;
                            case "mal":
                                p.Mal = F(a[i + 1]);
                                break;
                            case "salud":
                                p.Salud = F(a[i + 1]);
                                break;
                            case "avance":
                                p.Avance = F(a[i + 1]);
                                break;
                            case "cultivo":
                                p.Cultivo = byte.Parse(a[i + 1]);
                                break;
                            case "genes":
                                p.Genes = (ushort)Convert.ToInt32(a[i + 1], 16);
                                break;
                            case "anterior":
                                p.Anterior = byte.Parse(a[i + 1]);
                                break;
                            case "repite":
                                p.Repite = byte.Parse(a[i + 1]);
                                break;
                        }
                    Huerto.Ya();
                    Dice($"SUYA {p.Num} {p.Tipo} c{p.Cultivo} avance {p.Avance:F2} agua {p.Agua:F2} salud {p.Salud:F2} nutri {p.Nutri:F2} materia {p.Materia:F2} ph {p.Ph:F2} plaga {p.Plaga} mal {p.Mal:F2} genes {p.Genes:X4} ant {p.Anterior}x{p.Repite}; tocaría {Huerto.Toca(p)}");
                    return true;
                }
            case "plagas":
                {
                    int k = 0;
                    foreach (var p in Huerto.M.Parcelas)
                        if (p.Tipo == Clase.Bancal)
                        {
                            p.Plaga = (Plaga)(a.Length > 1 ? int.Parse(a[1]) : k++ % 4);
                            p.Mal = .3f;
                        }
                    Huerto.Ya();
                    Dice(Bolsa.Estado());
                    return true;
                }
            case "dosis":
                Semillas.SumarDosis(int.Parse(a[1]), int.Parse(a[2]));
                Dice(Bolsa.Estado());
                return true;
            case "modo":
                Semillas.Modo = int.Parse(a[1]);
                Dice(Bolsa.Estado());
                return true;
            case "variedad":
                Semillas.Sumar(byte.Parse(a[1]), int.Parse(a[2]), (ushort)Convert.ToInt32(a[3], 16));
                Dice(Bolsa.Estado());
                return true;
            case "hoja": Bolsa.Hoja(int.Parse(a[1]), a.Length > 2 ? int.Parse(a[2]) : -1); return true;
            case "aparatos":
                foreach (var q in Aparato.Todos)
                    Dice($"{q.name} a {Vector3.Distance(q.transform.position, y.position):F1} m: " + (q.P == null
                    ? "sin datos"
                    : $"num {q.P.Num} {q.P.Tipo} agua {q.P.Agua:F2} restos {q.P.Nutri:F2} compost {q.P.Materia:F2}"));
                Dice($"{Aparato.Todos.Count} aparatos");
                return true;
            case "agua":
                foreach (var p in Huerto.M.Parcelas)
                {
                    p.Agua = F(a[1]);
                    if (a.Length > 2)
                        p.Salud = F(a[2]);
                    if (a.Length > 3)
                        p.Muerta = a[3] == "1";
                }
                Huerto.Ya();
                Dice(Huerto.Estado());
                return true;
            case "envivo":    // envivo <id> [x y z rx ry rz escala]: lo que se tiene en la mano, y moverlo para acomodarlo
                {
                    foreach (var h in y.root.GetComponentsInChildren<TheForest.Items.Inventory.HeldItemIdentifier>(false))
                    {
                        if (h._itemId != int.Parse(a[1]))
                            continue;
                        if (a.Length < 3)
                        {
                            Arbol(h.transform);
                            foreach (var r in h.GetComponentsInChildren<Renderer>(true))
                                Dice($"  {r.GetIl2CppType().Name} {r.name} capa {r.gameObject.layer} prendido {r.enabled} se ve {r.isVisible} caja {r.bounds.center.ToString("F2")} {r.bounds.size.ToString("F2")} cámara {LocalPlayer.MainCamTr.InverseTransformPoint(r.bounds.center).ToString("F2")}");
                            continue;
                        }
                        foreach (var r in h.GetComponentsInChildren<ItemRenderable>(true))
                        {
                            var o = Objetos.De(r._itemId);
                            foreach (var t in new[] { r.transform }.Concat(Enumerable.Range(0, r.transform.parent.childCount).Select(i => r.transform.parent.GetChild(i))).Distinct())
                            {
                                t.localPosition = new Vector3(F(a[2]), F(a[3]), F(a[4]));
                                if (a.Length > 7)
                                    t.localEulerAngles = new Vector3(F(a[5]), F(a[6]), F(a[7]));
                                if (a.Length > 8)
                                    t.localScale = Vector3.one * F(a[8]);
                            }
                        }
                    }
                    return true;
                }
            case "animador":    // animador: guarda los valores del animador del jugador; animador dif: dice qué cambió desde entonces
                {
                    var an = LocalPlayer.Animator;
                    var hoy = new Dictionary<string, string>();
                    foreach (var q in an.parameters)
                        hoy[q.name] = q.type switch { AnimatorControllerParameterType.Bool => an.GetBool(q.nameHash).ToString(), AnimatorControllerParameterType.Int => an.GetInteger(q.nameHash).ToString(), AnimatorControllerParameterType.Float => an.GetFloat(q.nameHash).ToString("F2"), _ => "-" };
                    if (a.Length > 1)
                        Dice("cambió: " + string.Join("; ", hoy.Where(k => _anim.GetValueOrDefault(k.Key) != k.Value).Select(k => $"{k.Key} {_anim.GetValueOrDefault(k.Key)} -> {k.Value}")));
                    _anim = hoy;
                    Dice($"{hoy.Count} valores; equipamiento {string.Join(",", ItemDatabaseManager.ItemById(426)._equippedAnimVars.Select(v => v.ToString()))} / {string.Join(",", ItemDatabaseManager.ItemById(Objetos.Regadera)._equippedAnimVars.Select(v => v.ToString()))}");
                    return true;
                }
            case "texto":
                foreach (var x in Resources.FindObjectsOfTypeAll<TMPro.TMP_Text>())
                {
                    if (x.text == null || x.text.IndexOf(a[1], StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    string ru = "";
                    for (var t = x.transform; t != null; t = t.parent)
                        ru = t.name + "/" + ru;
                    Dice($"{ru} = {x.text} activo {x.gameObject.activeInHierarchy}; {string.Join(" ", x.GetComponents<Component>().Select(c => c.GetIl2CppType().Name))}");
                }
                return true;
            case "cambia":
                Mirar(int.Parse(a[1]), a.Length > 2 ? F(a[2]) : 4f).RunCoro();
                return true;    // cambia <id|0 guardar|-1 solo mirar> [s]: cronometra el cambio de objeto en la mano
            case "inclina": Chorro.Eje = new Vector3(F(a[1]), F(a[2]), F(a[3])); return true;
            case "agualata":
                Regadera.Llenar(a.Length > 1 ? F(a[1]) : 8);
                Dice($"regadera: {Regadera.Quedan()}");
                return true;
            case "llueve":
                {
                    var w = TheForest.World.WeatherSystem.Instance;
                    if (a[1] == "si")
                        w.StartRaining(TheForest.World.WeatherSystem.RainType.Heavy);
                    else
                        w.StopRaining();
                    Dice($"llueve {w.IsRaining} nieva {w.IsSnowing}");
                    return true;
                }
            case "clima":
                {
                    var c = Huerto.Tiempo();
                    Dice($"estación {c.Estacion} ({Bolsa.Epoca(c.Estacion)}) llueve {c.Llueve}; ritmo {Huerto.M.Ritmo} sed {Huerto.M.ConSed}");
                    return true;
                }
            case "ingredientes":
                Dice("en la mesa: " + string.Join(" ", LocalPlayer.Transform.GetComponentsInChildren<Sons.Inventory.IngredientLayoutItemGroup>(true).Select(x => x._itemId).Distinct().OrderBy(x => x).Select(x => $"{x}:{Sons.Items.Core.ItemDatabaseManager.ItemById(x)?._name}")));
                return true;
            case "avanza":
                foreach (var p in Huerto.M.Parcelas)
                    p.Revisada -= F(a[1]);
                Huerto.Ya();
                Dice(Huerto.Estado());
                return true;
            case "ritmo": Huerto.M.Ritmo = F(a[1]); return true;
            case "lejanias":
                for (int i = 0; i < 3; i++)
                    Huerto.Lejanias[i] = F(a[i + 1]);
                Huerto.Ya();
                Dice("lejanías " + string.Join(" ", Huerto.Lejanias));
                return true;
            case "reloj":
                Dice($"antes {Huerto.Hora():F2}");
                Sons.Environment.TimeOfDayHolder.SetDirect(int.Parse(a[1]), int.Parse(a[2]), 0, 0, 0, true);
                Dice($"ahora {Huerto.Hora():F2}");
                return true;
            case "campo":    // campo <parcelas> <columnas> <metros adelante> [etapa fija]: un cultivo grande frente al jugador, sobre el terreno
                {
                    int n = int.Parse(a[1]), col = int.Parse(a[2]);
                    float g = y.eulerAngles.y;
                    var r = Quaternion.Euler(0, g, 0);
                    var o = y.position + y.forward * F(a[3]);
                    int puestas = 0;
                    var t = Stopwatch.StartNew();
                    for (int i = 0; i < n; i++)
                    {
                        var w = o + r * new Vector3((i % col - (col - 1) / 2f) * Motor.Paso, 0, i / col * Motor.Paso);
                        if (!Physics.Raycast(new Vector3(w.x, y.position.y + 30f, w.z), Vector3.down, out var q, 80f, LayerMask.GetMask("Terrain")))
                            continue;
                        int e = a.Length > 4 ? int.Parse(a[4]) : i % 5 - 1;
                        byte cu = a.Length > 5 ? byte.Parse(a[5]) : (byte)1;
                        if (cu == 0)
                            cu = (byte)(i % col % Motor.Fichas.Length + 1);
                        var p = new Parcela { X = q.point.x, Y = q.point.y, Z = q.point.z, Giro = g, Nx = q.normal.x, Nz = q.normal.z, Labrado = 3, Agua = a.Length > 6 ? F(a[6]) : .7, Cultivo = (byte)(e < 0 ? 0 : cu), Avance = e switch { 0 => .1, 1 => .35, 2 => .8, 3 => 1, _ => 0 }, Revisada = Huerto.Hora() };
                        Huerto.Meter(p);
                        puestas++;
                    }
                    double m1 = t.Elapsed.TotalMilliseconds;
                    Huerto.Ya();
                    Dice($"campo: {puestas} parcelas en {m1:F1} ms, dibujarlas {t.Elapsed.TotalMilliseconds - m1:F1} ms; {Huerto.Estado()}");
                    return true;
                }
            case "sondeo":    // sondeo <puntos> <radio>: intenta labrar en puntos al azar alrededor y cuenta las respuestas; al final quita lo que puso
                {
                    var az = new System.Random(5);
                    var c = y.position;
                    var cuenta = new Dictionary<string, int>();
                    var ej = new Dictionary<string, Vector3>();
                    int ya = Huerto.M.Parcelas.Count;
                    var t = Stopwatch.StartNew();
                    double peor = 0;
                    for (int i = 0; i < int.Parse(a[1]); i++)
                    {
                        double an = az.NextDouble() * 6.283, d = Math.Sqrt(az.NextDouble()) * F(a[2]);
                        if (!Physics.Raycast(new Vector3(c.x + (float)(Math.Cos(an) * d), c.y + 60f, c.z + (float)(Math.Sin(an) * d)), Vector3.down, out var q, 200f, LayerMask.GetMask("Terrain")))
                            continue;
                        double t0 = t.Elapsed.TotalMilliseconds;
                        string r = Huerto.Probar(q.point, q.normal, (float)(an * 57));
                        peor = Math.Max(peor, t.Elapsed.TotalMilliseconds - t0);
                        cuenta[r] = cuenta.GetValueOrDefault(r) + 1;
                        ej[r] = q.point;
                    }
                    Dice($"sondeo en {c.ToString("F0")}: " + string.Join("; ", cuenta.OrderByDescending(k => k.Value).Select(k => $"{k.Value} {k.Key} (ej. {ej[k.Key].ToString("F1")})")) + $"; peor {peor:F2} ms");
                    return true;
                }
            case "ladera":    // ladera <mín> <máx> <radio> <etapa>: busca un suelo con esa inclinación, pone una fila de 3 y se para enfrente
                {
                    var az = new System.Random(int.Parse(a.Length > 5 ? a[5] : "3"));
                    var c = y.position;
                    for (int i = 0; i < 4000; i++)
                    {
                        double an = az.NextDouble() * 6.283, d = Math.Sqrt(az.NextDouble()) * F(a[3]);
                        if (!Physics.Raycast(new Vector3(c.x + (float)(Math.Cos(an) * d), c.y + 60f, c.z + (float)(Math.Sin(an) * d)), Vector3.down, out var q, 200f, LayerMask.GetMask("Terrain")))
                            continue;
                        float g = Vector3.Angle(q.normal, Vector3.up);
                        if (g < F(a[1]) || g > F(a[2]))
                            continue;
                        var cruz = Vector3.Cross(Vector3.up, q.normal).normalized;
                        float giro = Mathf.Atan2(cruz.x, cruz.z) * Mathf.Rad2Deg + 90f;
                        int n0 = Huerto.M.Parcelas.Count;
                        var rs = new List<string>();
                        for (int k = -1; k <= 1; k++)
                            if (Physics.Raycast(q.point + cruz * (k * Motor.Paso) + Vector3.up * 5f, Vector3.down, out var w, 12f, LayerMask.GetMask("Terrain")))
                                rs.Add(Huerto.Probar(w.point, w.normal, giro));
                        if (Huerto.M.Parcelas.Count - n0 < 3)
                        {
                            continue;
                        }
                        int e = int.Parse(a[4]);
                        foreach (var p in Huerto.M.Parcelas.Skip(n0))
                        {
                            p.Labrado = 3;
                            if (e >= 0)
                            {
                                p.Cultivo = 1;
                                p.Avance = new[] { .15, .45, .9, 1 }[e];
                            }
                        }
                        var m = Vector3.ProjectOnPlane(cruz * .8f + new Vector3(q.normal.x, 0, q.normal.z).normalized, Vector3.up).normalized;
                        var o = q.point + m * 4.2f;
                        if (Physics.Raycast(o + Vector3.up * 8f, Vector3.down, out var s, 30f, LayerMask.GetMask("Terrain")))
                            o = s.point;
                        LocalPlayer.SetPosition(o + Vector3.up * .3f);
                        LocalPlayer.Rigidbody.velocity = Vector3.zero;
                        var v = q.point + Vector3.up * .7f - (o + Vector3.up * 1.7f);
                        LocalPlayer.SetLookRotation(Quaternion.LookRotation(v));
                        Dice($"ladera de {g:F0}° en {q.point.ToString("F1")}: {string.Join(", ", rs)}");
                        return true;
                    }
                    Dice("no encontré esa ladera");
                    return true;
                }
            case "mide":
                _mideQue = a.Length > 2 ? string.Join(" ", a.Skip(2)) : "";
                _suma = _peor = 0;
                _cuadros = 0;
                _dt.Clear();
                _tramos.Clear();
                _saltar = 5;
                _mideHasta = Time.unscaledTime + F(a[1]);
                return true;
            case "compara":
                _ley ??= (float[])Huerto.Lejanias.Clone();
                _mideQue = a.Length > 3 ? string.Join(" ", a.Skip(3)) : "";
                _c1.Clear();
                _c0.Clear();
                _dif.Clear();
                _s1 = _s0 = 0;
                _n1 = _n0 = 0;
                _cadaV = F(a[2]);
                _con = true;
                _cambio = Time.unscaledTime + _cadaV;
                _vueltas = int.Parse(a[1]);
                return true;
            case "limite":
                Dice($"límite {Application.targetFrameRate} vsync {QualitySettings.vSyncCount} pantalla {Screen.width}x{Screen.height} foco {Application.isFocused} segundo plano {Application.runInBackground}");
                return true;
            case "piso":
                {
                    var sel = Resources.FindObjectsOfTypeAll<Sons.Inventory.InventoryFakeGroundSelector>().First(x => x.gameObject.activeInHierarchy);
                    var gr = sel.transform.Find("Layouts");
                    for (int i = 0; i < gr.childCount; i++)
                        gr.GetChild(i).gameObject.SetActive(gr.GetChild(i).name == a[1]);
                    Dice("suelo " + a[1]);
                    return true;
                }
            case "matas":
                {
                    Transform raiz = SonsSdk.ItemTools.GetInventoryLayoutItemGroup(449)?.transform;
                    while (raiz != null && raiz.name != "InventorySystem")
                        raiz = raiz.parent;
                    if (raiz == null)
                        return true;
                    var vi = raiz.Find("Visuals").parent;
                    foreach (var r in raiz.Find("FakeGround").GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var mf = r.GetComponent<MeshFilter>();
                        if (mf == null || mf.sharedMesh == null)
                            continue;
                        var b = mf.sharedMesh.bounds;
                        Bounds t = default;
                        for (int e = 0; e < 8; e++)
                        {
                            var q = vi.InverseTransformPoint(r.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((e & 1) * 2 - 1, (e & 2) - 1, (e & 4) / 2 - 1))));
                            if (e == 0)
                                t = new Bounds(q, Vector3.zero);
                            else
                                t.Encapsulate(q);
                        }
                        Dice($"MATA {(r.gameObject.activeInHierarchy ? "+" : "-")}{(r.enabled ? "" : " OCULTA")} {r.transform.parent.parent.name}/{r.transform.parent.name}/{r.name} x {t.min.x:F2} a {t.max.x:F2} z {t.min.z:F2} a {t.max.z:F2} alto {t.max.y:F2}");
                    }
                    return true;
                }
            case "quien":
                {
                    static string Ruta(Transform t)
                    {
                        var r = t.name;
                        for (var q = t.parent; q != null; q = q.parent)
                            r = q.name + "/" + r;
                        return r;
                    }
                    foreach (var v in Resources.FindObjectsOfTypeAll<UnityEngine.Rendering.HighDefinition.CustomPassVolume>())
                    {
                        Dice($"VOL {Ruta(v.transform)} activo {v.isActiveAndEnabled} punto {v.injectionPoint} global {v.isGlobal}");
                        for (int i = 0; i < v.customPasses.Count; i++)
                        {
                            var c = v.customPasses[i];
                            if (c == null)
                                continue;
                            var o = new System.Text.StringBuilder($"  PASE {c.GetIl2CppType().FullName} '{c.name}' {c.enabled}");
                            foreach (var f in c.GetIl2CppType().GetFields((Il2CppSystem.Reflection.BindingFlags)62))
                            {
                                try
                                {
                                    var x = f.GetValue(c);
                                    o.Append($" {f.Name}={(x == null ? "null" : x.ToString())}");
                                }
                                catch { }
                            }
                            Dice(o.ToString());
                        }
                    }
                    Transform raiz = SonsSdk.ItemTools.GetInventoryLayoutItemGroup(449)?.transform;
                    while (raiz != null && raiz.name != "InventorySystem")
                        raiz = raiz.parent;
                    if (raiz != null)
                        foreach (var c in raiz.GetComponentsInChildren<Component>(true))
                        {
                            if (c == null)
                                continue;
                            var ty = c.GetIl2CppType().Name;
                            var ru = Ruta(c.transform);
                            if (ru.Contains("LayoutItemGroups")
                            || ru.Contains("LayoutGroups")
                            || ty == "Transform"
                            || ty == "MeshFilter")
                                continue;
                            var r = c.TryCast<Renderer>();
                            Dice($"C {(c.gameObject.activeInHierarchy ? "+" : "-")} {ty} {ru}{(r == null
                            ? ""
                            : $" | {r.enabled} {r.sharedMaterial?.name} | {r.sharedMaterial?.shader?.name} capa {c.gameObject.layer} rl {r.renderingLayerMask:x} {r.bounds.size.ToString("F2")}")}");
                        }
                    foreach (var c in Resources.FindObjectsOfTypeAll<Camera>())
                        if (c.isActiveAndEnabled)
                            Dice($"CAM {Ruta(c.transform)} máscara {c.cullingMask:x} prof {c.depth} textura {c.targetTexture?.name}");
                    return true;
                }
            case "despeja":
                {
                    if (a.Length > 1)
                    {
                        foreach (var g in Resources.FindObjectsOfTypeAll<MeshRenderer>())
                            if (g.name == "GrassRemover" && g.transform.parent != null && g.transform.parent.name == "ExtraMat")
                            {
                                g.enabled = a[1] == "1";
                                Dice($"despeje {g.enabled} {g.gameObject.activeInHierarchy} {(g.bounds.center - y.position).ToString("F2")} {g.bounds.size.ToString("F2")}");
                            }
                        return true;
                    }
                    static string Ruta(Transform t)
                    {
                        var r = t.name;
                        for (var q = t.parent; q != null; q = q.parent)
                            r = q.name + "/" + r;
                        return r;
                    }
                    foreach (var g in Resources.FindObjectsOfTypeAll<Renderer>())
                    {
                        if (g == null)
                            continue;
                        var m = g.sharedMaterial;
                        if (m == null || m.shader == null || !m.shader.name.Contains("Projector"))
                            continue;
                        var ru = Ruta(g.transform);
                        if (!ru.Contains("nventor") && (g.bounds.center - y.position).sqrMagnitude > 36)
                            continue;
                        var mf = g.GetComponent<MeshFilter>();
                        Dice($"{(g.gameObject.activeInHierarchy ? "ACTIVO" : "-")} {g.enabled} {g.GetIl2CppType().Name} {ru} | {m.name} cola {m.renderQueue} | {m.shader.name} | capa {g.gameObject.layer} rl {g.renderingLayerMask:x} | malla {(mf == null || mf.sharedMesh == null
                        ? ""
                        : mf.sharedMesh.name + mf.sharedMesh.bounds.ToString())} | {(g.bounds.center - y.position).ToString("F2")} {g.bounds.size.ToString("F2")} esc {g.transform.lossyScale.ToString("F2")} giro {g.transform.eulerAngles.ToString("F0")}");
                    }
                    foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                        if (m.shader != null && m.shader.name == "Grass Projector HLSL")
                        {
                            var o = new System.Text.StringBuilder(m.name);
                            var sh = m.shader;
                            for (int i = 0; i < sh.GetPropertyCount(); i++)
                            {
                                var n = sh.GetPropertyName(i);
                                var ty = sh.GetPropertyType(i);
                                o.Append(' ').Append(n).Append('=').Append(ty == UnityEngine.Rendering.ShaderPropertyType.Texture ? m.GetTexture(n)?.name
                                : ty == UnityEngine.Rendering.ShaderPropertyType.Color ? m.GetColor(n).ToString()
                                : ty == UnityEngine.Rendering.ShaderPropertyType.Vector ? m.GetVector(n).ToString()
                                : m.GetFloat(n).ToString());
                            }
                            Dice(o.ToString());
                        }
                    return true;
                }
            case "pasto":
                {
                    var gm = AdvancedTerrainGrass.GrassManager._instance;
                    Dice($"pasto: {(gm == null
                    ? "sin gestor"
                    : $"{gm.name} terreno {gm.TerrainPosition.ToString("F0")} {gm.TerrainSize.ToString("F0")}")}");
                    if (gm != null && a.Length > 1)
                    {
                        var t = Stopwatch.StartNew();
                        gm.RemoveGrass(y.position + y.forward * 2f, F(a[1]));
                        Dice($"quitado en {t.Elapsed.TotalMilliseconds:F2} ms");
                    }
                    return true;
                }
        }
        return false;
    }
}
#endif
