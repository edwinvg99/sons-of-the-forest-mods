// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Solo en las compilaciones de prueba: órdenes que llegan por un archivo, para probar los mods sin tocar el teclado.
#if PRUEBA
using System;
using System.IO;
using System.Linq;
using RedLoader;
using Sons.Items.Core;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
namespace Comun;

internal static class Ordenes
{
    private static float _prox;
    private static string _f;
    private static string _mod;
    internal static float F(string s) =>
        float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    internal static void Dice(string s) =>
    RLog.Msg($"[{_mod}] {s}");

    internal static void Paso(string mod, Func<string[], bool> propia)
    {
        if (Time.unscaledTime < _prox)
            return;
        _prox = Time.unscaledTime + .1f;
        _mod = mod;
        _f ??= Path.Combine(Application.dataPath, "..", "UserData", mod + "_Orden.txt");
        if (!File.Exists(_f))
            return;
        string s;
        try
        {
            s = File.ReadAllText(_f).Trim();
            File.Delete(_f);
        }
        catch
        {
            return;
        }
        foreach (var l in s.Split('\n'))
        {
            var a = l.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (a.Length == 0)
                continue;
            try
            {
                if (!propia(a) && !Comunes(a))
                    Dice("no conozco " + a[0]);
            }
            catch (Exception ex)
            {
                Dice("fallo " + ex);
            }
        }
    }

    private static bool Comunes(string[] a)
    {
        var inv = LocalPlayer.Inventory;
        switch (a[0])
        {
            case "guia":
                if (a.Length < 2)
                    Manual.Cerrar();
                else if (a[1] == "revisa")
                    foreach (var x in Manual.Revisar())
                        Dice(x);
                else if (a[1] == "teclas")
                    foreach (var x in Manual.Teclas())
                        Dice(x);
                else if (a[1] == "usa")
                    Manual.Usa(a[2]);
                else if (a[1] == "pon")
                    Manual.Pon(a[2], Enum.Parse<KeyCode>(a[3]));
                else
                    Dice(Manual.Ver(a[1], a.Length > 2 ? int.Parse(a[2]) : 0));
                return true;
            case "donde":
                Dice($"estoy en {LocalPlayer.Transform.position.ToString("F1")} mira {LocalPlayer.Transform.eulerAngles.y:F0}");
                return true;
            case "ir":
                {
                    var p = new Vector3(F(a[1]), F(a[2]), F(a[3]));
                    if (p.y == 0)
                        p.y = Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y + 1.2f;
                    LocalPlayer.SetPosition(p);
                    LocalPlayer.Rigidbody.velocity = Vector3.zero;
                    return true;
                }
            case "mira": LocalPlayer.SetLookRotation(Quaternion.Euler(F(a[1]), F(a[2]), 0f)); return true;
            case "a":
                {
                    var d = new Vector3(F(a[1]), F(a[2]), F(a[3])) - (LocalPlayer.MainCamTr.position);
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(d));
                    return true;
                }
            case "consola": TheForest.DebugConsole.Instance.SendCommand(string.Join(" ", a.Skip(1))); return true;
            case "hud":
                foreach (var c in Resources.FindObjectsOfTypeAll<Canvas>())
                    if (c.isRootCanvas && c.gameObject.scene.IsValid())
                        c.enabled = a[1] == "si";
                return true;
            case "foto":
                ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "..", "UserData", a[1]));
                return true;
            case "dar":
                Dice($"dar {a[1]}: {inv.AddItem(int.Parse(a[1]), a.Length > 2 ? int.Parse(a[2]) : 1)}");
                return true;
            case "quitar":
                inv.RemoveItem(int.Parse(a[1]), a.Length > 2 ? int.Parse(a[2]) : 1);
                return true;
            case "tengo":
                Dice("tengo " + string.Join(", ", a.Skip(1).Select(x => x + ":" + inv.AmountOf(int.Parse(x)))));
                return true;
            case "mano":
                Dice($"equipar {inv.TryEquip(int.Parse(a[1]), false, true, false)}");
                return true;
            case "cierra":
                inv.Close(false);
                return true;
            case "idioma": Idioma.Forzar(a[1]); return true;
            case "items":
                {
                    var l = ItemDatabaseManager.Items;
                    var r = new System.Text.StringBuilder();
                    for (int i = 0; i < l.Count; i++)
                    {
                        var d = l[i];
                        if (d == null)
                            continue;
                        r.Append(d._id).Append(';').Append(d._name).Append(';').Append((int)d._type).Append(';').Append(d._maxAmount).Append(';').Append(d._equipmentSlot).Append(';').Append(ItemTools.GetPickupPrefab(d._id) != null ? 1 : 0).Append(';').Append(ItemTools.GetHeldPrefab(d._id) != null ? 1 : 0).Append('\n');
                    }
                    File.WriteAllText(Path.Combine(Application.dataPath, "..", "UserData", "items.txt"), r.ToString());
                    Dice($"{l.Count} objetos");
                    return true;
                }
            case "costo":
                Dice(Reloj.Cuenta());
                return true;
            case "pulso":
                Dice($"cuadros por segundo {1f / Time.smoothDeltaTime:F0}");
                return true;
            case "suelta":
                foreach (var g in UnityEngine.Object.FindObjectsOfType<Collider>())
                    if ((g.transform.position - LocalPlayer.Transform.position).sqrMagnitude < F(a[1]) * F(a[1]))
                        Dice($"{g.name} capa {g.gameObject.layer} {g.isTrigger}");
                return true;
        }
        return false;
    }
}
#endif
