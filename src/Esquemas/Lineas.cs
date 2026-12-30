// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las líneas de cintas y máquinas de Ingeniería, guardadas como plano: un archivo por línea, para repetirla o pasársela a otra persona. Sin Ingeniería esta parte no aparece.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using RedLoader;
using UnityEngine;
using static Comun.Idioma;
namespace Esquemas;

internal sealed class PlanoLinea { internal string Ruta, Nombre; internal int Piezas; internal byte[] B; }
internal static class Lineas
{
    internal const int Largo = 28;
    internal static List<PlanoLinea> Lista = new();
    private static Dictionary<string, Delegate> _de;
    internal static string Carpeta =>
    Path.GetFullPath(Path.Combine(Application.dataPath, "..", "UserData", "Esquemas", "lineas"));

    private static T_ F<T_>(string n) where T_ : Delegate =>
        (_de ??= AppDomain.CurrentDomain.GetData("edwingg.lineas") as Dictionary<string, Delegate>) != null
        && _de.TryGetValue(n, out var d)
        ? d as T_
        : null;

    internal static bool Hay =>
        F<Func<byte[], int>>("piezas") != null; /// <summary>De cuántas piezas es la línea que se mira. 0 si no se mira ninguna.</summary>

    internal static int Mirada()
    {
        try { return F<Func<int>>("mirada")?.Invoke() ?? 0; } catch { return 0; }
    }

    internal static int Piezas(byte[] b) =>
        F<Func<byte[], int>>("piezas")?.Invoke(b) ?? 0;
    internal static byte[] Copiar() =>
    F<Func<byte[]>>("copia")?.Invoke();
    internal static int Tope =>
    F<Func<int>>("tope")?.Invoke() ?? 0;
    internal static bool Poner(PlanoLinea l) =>
    F<Func<byte[], bool>>("pon")?.Invoke(l.B) ?? false;
    internal static List<(int Item, int N)> Cuesta(PlanoLinea l) =>
    F<Func<byte[], List<(int, int)>>>("cuesta")(l.B);
    private static Color32[] Pinta(byte[] b, float giro) =>
        F<Func<byte[], float, int, int, Color32[]>>("pinta")(b, giro, Vista.An, Vista.Al);
    private static Texture2D _t;

    internal static Texture2D Dibujo(PlanoLinea l, float giro)
    {
        if (_t == null)
            _t = new Texture2D(Vista.An, Vista.Al, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        _t.SetPixels32(Pinta(l.B, giro));
        _t.Apply(false, false);
        return _t;
    }

    internal static string Limpio(string s)
    {
        s = new string((s ?? "").Where(c => !char.IsControl(c)).ToArray()).Replace('<', '‹').Replace('>', '›').Trim();
        return s.Length > Largo ? s[..Largo].Trim() : s;
    }

    internal static void Buscar()
    {
        var r = new List<PlanoLinea>();
        try
        {
            Directory.CreateDirectory(Carpeta);
            foreach (var f in new DirectoryInfo(Carpeta).GetFiles("*.json").OrderByDescending(f => f.LastWriteTimeUtc).Take(200))
                try
                {
                    if (f.Length < 4000000 && Leer(f) is { } l)
                        r.Add(l);
                }
                catch (Exception e)
                {
                    RLog.Warning($"[Esquemas] línea {f.Name}: {e.Message}");
                }
        }
        catch (Exception e)
        {
            RLog.Warning("[Esquemas] carpeta de líneas: " + e.Message);
        }
        Lista = r;
    }

    private static PlanoLinea Leer(FileInfo f)
    {
        using var d = JsonDocument.Parse(File.ReadAllText(f.FullName).TrimStart('\uFEFF'));
        var x = d.RootElement;
        if (x.ValueKind != JsonValueKind.Object
        || !x.TryGetProperty("Kind", out var k)
        || k.GetString() != "EngineeringLine")
            return null;
        var b = Convert.FromBase64String(x.GetProperty("Data").GetString() ?? "");
        int n = F<Func<byte[], int>>("piezas")(b);
        if (n == 0)
            return null;
        string no = Limpio(x.TryGetProperty("Name", out var q) ? q.GetString() : null);
        return new PlanoLinea { Ruta = f.FullName, Nombre = no.Length > 0 ? no : Limpio(Path.GetFileNameWithoutExtension(f.Name)), Piezas = n, B = b };
    }

    private static string Libre(string nombre)
    {
        var s = new string(nombre.Where(c => Array.IndexOf(Path.GetInvalidFileNameChars(), c) < 0).ToArray()).Trim(' ', '.');
        if (s.Length == 0)
            s = "linea";
        int n = 1;
        string f;
        do f = Path.Combine(Carpeta, s + (n == 1 ? "" : $" ({n})") + ".json"); while (n++ < 999 && File.Exists(f));
        return f;
    }

    private static void Escribir(PlanoLinea l)
    {
        Directory.CreateDirectory(Carpeta);
        var px = Pinta(l.B, 148);
        for (int i = 0; i < px.Length; i++)
            if (px[i].a == 0)
            {
                float k = i / Vista.An / (float)Vista.Al;
                px[i] = new Color32((byte)(16 + 18 * k), (byte)(18 + 22 * k), (byte)(34 + 44 * k), 255);
            }
        var t = new Texture2D(Vista.An, Vista.Al, TextureFormat.RGBA32, false);
        t.SetPixels32(px);
        t.Apply(false, false);
        byte[] png = ImageConversion.EncodeToPNG(t);
        UnityEngine.Object.Destroy(t);
        var va = l.Ruta + ".tmp";
        using (var s = File.Create(va)) using (var w = new Utf8JsonWriter(s))
        {
            w.WriteStartObject();
            w.WriteString("Kind", "EngineeringLine");
            w.WriteNumber("Format", 1);
            w.WriteString("Name", l.Nombre);
            w.WriteNumber("NumberOfElements", l.Piezas);
            w.WriteString("Data", Convert.ToBase64String(l.B));
            w.WriteString("Thumbnail", Convert.ToBase64String(png));
            w.WriteEndObject();
        }
        File.Move(va, l.Ruta, true);
    }

    /// <summary>Guarda la que se estaba mirando y la devuelve ya en la lista.</summary>
    internal static PlanoLinea Guardar(byte[] b)
    {
        int n = 1;
        string no;
        do no = T($"Línea {n}", $"Line {n}", $"生产线 {n}"); while (n++ < 999 && Lista.Any(x => x.Nombre == no));
        var l = new PlanoLinea { Nombre = no, Ruta = Libre(no), B = b, Piezas = F<Func<byte[], int>>("piezas")(b) };
        Escribir(l);
        Lista.Insert(0, l);
        return l;
    }

    internal static void Nombrar(PlanoLinea l, string s)
    {
        s = Limpio(s);
        if (s.Length == 0 || s == l.Nombre)
            return;
        string vieja = l.Ruta, antes = l.Nombre;
        try
        {
            l.Nombre = s;
            l.Ruta = Libre(s);
            Escribir(l);
            File.Delete(vieja);
        }
        catch (Exception e)
        {
            l.Ruta = vieja;
            l.Nombre = antes;
            RLog.Warning("[Esquemas] nombre de línea: " + e.Message);
        }
    }

    /// <summary>No se borra: pasa a la carpeta «quitadas», por si fue sin querer.</summary>
    internal static void Quitar(PlanoLinea l)
    {
        try
        {
            var d = Path.Combine(Carpeta, "quitadas");
            Directory.CreateDirectory(d);
            File.Move(l.Ruta, Path.Combine(d, Path.GetFileName(l.Ruta)), true);
            Lista.Remove(l);
        }
        catch (Exception e)
        {
            RLog.Warning("[Esquemas] quitar línea: " + e.Message);
        }
    }

    internal static void VerCarpeta()
    {
        try
        {
            Directory.CreateDirectory(Carpeta);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", "\"" + Carpeta + "\"") { UseShellExecute = true });
        }
        catch (Exception e)
        {
            RLog.Warning("[Esquemas] abrir carpeta: " + e.Message);
        }
    }
}
