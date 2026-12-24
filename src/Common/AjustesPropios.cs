// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// La página de ajustes de RedLoader (Pausa > Mods) no muestra las teclas ni las listas de opciones: aquí se le agregan,
// para que cada mod se pueda configurar completo sin ayuda de ningún otro.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using RedLoader;
using SonsSdk;
using SonsSdk.Attributes;
using SUI;
using TMPro;
using UnityEngine;

namespace Comun;

internal static class AjustesPropios
{
    public static void Crear(SonsMod mod, Type config)
    {
        SettingsRegistry.CreateSettings(mod, null, config);
        try
        {
            Completar(mod.ID, config);
        }
        catch (Exception ex)
        {
            RLog.Warning($"[{mod.ID}] extra settings rows: {ex}");
        }
    }

    private static string _restaurar = "Revert";

    private static void Completar(string id, Type config)
    {
        var pagina = SettingsRegistry.GetEntry(id);
        if (pagina == null) return;
        // El mismo texto que el botón de las demás filas (puede venir traducido).
        foreach (var x in pagina.ConfigEntries)
        {
            var bs = x.UiElement.Root.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            if (bs.Length == 0)
                continue;
            var tx = bs[bs.Length - 1].GetComponentInChildren<TMP_Text>(true);
            if (tx != null && tx.text?.Trim() is "Restaurar")
                _restaurar = "Restaurar";
            break;
        }
        int lugar = 0;
        foreach (var p in config.GetProperties(BindingFlags.Static | BindingFlags.Public))
        {
            if (p.GetCustomAttribute<SettingsUiInclude>() == null || p.GetValue(null) is not ConfigEntry e) continue;
            int ya = pagina.ConfigEntries.FindIndex(x => x.ConfigEntry == e);
            if (ya >= 0)
            {
                lugar = ya + 1;
                continue;
            }
            SUiElement control = e is ConfigEntry<KeyCode> t ? FilaTecla(t) : e.BoxedValue is Enum ? FilaLista(e) : null;
            if (control == null) continue;
            var fila = Envolver(control, e);
            pagina.Container.Add(fila);
            pagina.ConfigEntries.Insert(lugar++, new SettingsRegistry.SettingsConfigEntry(e, fila, control));
        }
    }

    private static SContainerOptions Envolver(SUiElement control, ConfigEntry e) =>
        SUI.SUI.SContainer.Horizontal(0f, "CE").PHeight(65f).Add(control).Add(SUI.SUI.SContainer.PWidth(100f)
            .Add(SUI.SUI.SBgButton.Text(_restaurar).UpperCase().FontSize(_restaurar == "Revert" ? 16 : 13).FontColor("#c3ba8b").Background("#796C4E").Ppu(3f).Notify(e.ResetToDefault).Dock(EDockType.Fill).Margin(7f, 0f, 7f, 7f)));

    // ------------------------------------------------------------ listas
    private static SUiElement FilaLista(ConfigEntry e)
    {
        var tipo = e.BoxedValue.GetType();
        var valores = Enum.GetValues(tipo).Cast<object>().ToArray();
        var nombres = valores.Select(v => Legible(v.ToString())).ToArray();
        var ver = new Observable<string>(Legible(e.BoxedValue.ToString()));
        ver.OnValueChanged += s =>
        {
            int i = Array.IndexOf(nombres, s);
            if (i >= 0 && !Equals(valores[i], e.BoxedValue))
                e.BoxedValue = valores[i];
        };
        e.OnValueChangedUntyped.Subscribe((_, n) => ver.Value = Legible(n.ToString()));
        var c = SUI.SUI.SOptions.Text(e.DisplayName).Options(nombres).Value(ver.Value).Bind(ver).FlexWidth(1f);
        if (!string.IsNullOrEmpty(e.Description)) c.Tooltip(e.Description);
        return c;
    }

    private static readonly Dictionary<string, string> Tildes = new() { ["Otono"] = "Otoño", ["Dia"] = "Día", ["dia"] = "día" };

    private static string Legible(string s)     // SiempreAtardecer → Siempre atardecer
    {
        if (s is "Warm" or "Neutral" or "Cool")
            return Idioma.T(s switch { "Warm" => "Cálida", "Cool" => "Fría", _ => "Neutra" }, s);
        var b = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            if (i > 0 && char.IsUpper(s[i]))
                b.Append(' ').Append(char.ToLower(s[i]));
            else
                b.Append(s[i]);
        }
        return string.Join(" ", b.ToString().Split(' ').Select(p => Tildes.TryGetValue(p, out var t) ? t : p));
    }

    // ------------------------------------------------------------ teclas
    private static int _turno;

    private static SUiElement FilaTecla(ConfigEntry<KeyCode> e)
    {
        // Igual que las demás filas: nombre a la izquierda, control a la derecha.
        var nombre = SUI.SUI.SLabel.Text(e.DisplayName).FontAutoSize(false).FontSize(20).UpperCase().FontColor(new Color(0.834f, 0.7804f, 0.7804f)).Alignment(TextAlignmentOptions.MidlineLeft).Dock(EDockType.Fill);
        var c = SUI.SUI.SBgButton.Text(Rotulo(e)).FontSize(20).FontColor("#ffffff").Background("#191A23").Ppu(3f).Pivot(1f, 0.5f).Anchor(AnchorType.MiddleRight).Size(420f, 50f).Position(-10f, 0f);
        e.OnValueChanged.Subscribe((_, _) => c.Text(Rotulo(e)));
        c.Notify(() =>
        {
            c.Text(Idioma.T("Pulsa una tecla (Esc: igual)", "Press a key (Esc: cancel)"));
            Esperar(e, c, ++_turno).RunCoro();
        });
        if (!string.IsNullOrEmpty(e.Description)) nombre.Tooltip(e.Description);
        return SUI.SUI.SContainer.FlexWidth(1f).Add(nombre).Add(c);
    }

    private static string Rotulo(ConfigEntry<KeyCode> e) => e.Value.ToString();

    private static IEnumerator Esperar(ConfigEntry<KeyCode> e, SBgButtonOptions c, int turno)
    {
        yield return null;
        for (float hasta = Time.unscaledTime + 10f; turno == _turno && Time.unscaledTime < hasta;)
        {
            KeyCode k = Input.anyKeyDown ? Pulsada() : KeyCode.None;
            if (k == KeyCode.Escape) break;
            if (k != KeyCode.None)
            {
                e.Value = k;
                break;
            }
            yield return null;
        }
        c.Text(Rotulo(e));
    }

    private static KeyCode Pulsada()
    {
        // Solo teclado y botones laterales del mouse: los normales y el mando los usa el propio menú.
        for (int i = 8; i < 330; i++)
            if (i is not (>= 323 and <= 325) && Input.GetKeyDown((KeyCode)i))
                return (KeyCode)i;
        return KeyCode.None;
    }
}
