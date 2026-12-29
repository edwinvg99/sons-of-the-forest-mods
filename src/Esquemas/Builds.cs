// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las construcciones que la gente comparte en sotf-mods.com (Builds): se leen de una carpeta y se ponen como un plano, y lo propio se guarda en ese mismo formato para subirlo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using RedLoader;
using UnityEngine;
using static Comun.Idioma;
namespace Esquemas;

internal sealed class Build
{
    internal string Ruta, Nombre, Autor;
    internal int Piezas;
    internal DateTime Cuando;
    internal Copia C;
    internal string Falla;
    internal Texture2D Foto;
    internal bool SinFoto;
}
internal static class Builds
{
    internal static List<Build> Lista = new();
    private static Task<List<Build>> _t;
    internal static bool Buscando =>
    _t != null;
    internal static string Carpeta =>
        Path.GetFullPath(Path.Combine(Application.dataPath, "..", "UserData", "Esquemas", "builds"));
    private static string Otra =>
    Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Mods", "BuildShare", "LocalBuildings"));

    /// <summary>Mira las carpetas sin detener el juego: hay archivos de varios megas.</summary>
    internal static void Buscar()
    {
        if (_t != null)
            return;
        try
        {
            Directory.CreateDirectory(Carpeta);
        }
        catch (Exception e)
        {
            RLog.Warning("[Esquemas] carpeta de builds: " + e.Message);
        }
        var donde = new[] { Carpeta, Otra };
        var ya = Lista;
        _t = Task.Run(() =>
        {
            var r = new List<Build>();
            var guid = new HashSet<string>();
            foreach (var d in donde)
            {
                if (!Directory.Exists(d))
                    continue;
                foreach (var f in new DirectoryInfo(d).GetFiles("*.json", SearchOption.AllDirectories).OrderByDescending(f => f.LastWriteTimeUtc).Take(200))
                {
                    if (f.Length > 40000000)
                        continue;
                    try
                    {
                        var (b, g) = Cabeza(f);
                        if (b != null && (g == null || guid.Add(g)))
                            r.Add(ya.Find(x => x.Ruta == b.Ruta && x.Cuando == b.Cuando) ?? b);
                    }
                    catch { }
                }
            }
            return r;
        });
    }

    internal static void Paso()
    {
        if (_t == null || !_t.IsCompleted)
            return;
        if (_t.IsCompletedSuccessfully)
        {
            foreach (var b in Lista)
                if (b.Foto != null && !_t.Result.Contains(b))
                    UnityEngine.Object.Destroy(b.Foto);
            Lista = _t.Result;
        }
        _t = null;
    }

    private static string Limpio(string s, int n)
    {
        s = new string((s ?? "").Where(c => !char.IsControl(c)).ToArray()).Replace('<', '‹').Replace('>', '›').Trim();
        return s.Length > n ? s[..(n - 1)] + "…" : s;
    }

    /// <summary>Solo el nombre, el autor y cuántas piezas: lo pesado no se abre hasta que se escoja.</summary>
    private static (Build, string) Cabeza(FileInfo f)
    {
        var z = File.ReadAllBytes(f.FullName);
        var s = z.AsSpan();
        if (s.Length > 3 && s[0] == 0xEF)
            s = s[3..];
        var r = new Utf8JsonReader(s);
        var b = new Build { Ruta = f.FullName, Cuando = f.LastWriteTimeUtc };
        string g = null, c = null;
        bool datos = false;
        while (r.Read())
        {
            if (r.CurrentDepth > 1)
                continue;
            if (r.TokenType == JsonTokenType.PropertyName)
            {
                c = r.GetString();
                continue;
            }
            if (c is "Data" or "Structures")
                datos = true;
            else if (r.TokenType == JsonTokenType.String)
            {
                if (c == "Name")
                    b.Nombre = r.GetString();
                else if (c == "Author")
                    b.Autor = r.GetString();
                else if (c == "Guid")
                    g = r.GetString();
            }
            else if (c == "NumberOfElements" && r.TokenType == JsonTokenType.Number)
                r.TryGetInt32(out b.Piezas);
        }
        b.Nombre = Limpio(string.IsNullOrWhiteSpace(b.Nombre) ? Path.GetFileNameWithoutExtension(f.Name) : b.Nombre, 34);
        b.Autor = Limpio(b.Autor, 24);
        return (datos ? b : null, string.IsNullOrEmpty(g) ? null : g);
    }

    /// <summary>La abre de verdad. Si no se puede, «Falla» dice por qué.</summary>
    internal static void Abrir(Build b, Vector3 mira)
    {
        if (b.C != null || b.Falla != null) return;
        try
        {
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            using var d = JsonDocument.Parse(File.ReadAllText(b.Ruta).TrimStart('\uFEFF'));
            var x = d.RootElement;
            string datos = x.TryGetProperty("Data", out var q)
            ? q.ValueKind == JsonValueKind.String ? q.GetString() : q.GetRawText()
            : x.GetRawText();
            b.C = Copia.DeBuild(datos, mira, out b.Falla);
            if (b.C != null)
            {
                b.C.Nombre = b.Nombre;
                b.Piezas = b.C.Piezas;
            }
            if (x.TryGetProperty("Thumbnail", out var fo) && fo.ValueKind == JsonValueKind.String)
                Retrato(b, fo.GetString());
            RLog.Msg($"[Esquemas] build abierto: {b.Piezas} piezas, {b.C?.Z.Length} bytes, {reloj.ElapsedMilliseconds} ms");
        }
        catch (Exception e)
        {
            b.C = null;
            b.Falla = T("Este archivo no se pudo leer.", "This file could not be read.");
            RLog.Warning("[Esquemas] build: " + e.Message);
        }
    }

    private static void Retrato(Build b, string s)
    {
        b.SinFoto = true;
        try
        {
            if (string.IsNullOrEmpty(s) || s.Length > 8000000)
                return;
            int k = s.StartsWith("data:") ? s.IndexOf(',') + 1 : 0;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            if (ImageConversion.LoadImage(t, Convert.FromBase64String(s[k..]), true) && t.width is > 8 and <= 4096)
            {
                b.Foto = t;
                b.SinFoto = false;
            }
            else
                UnityEngine.Object.Destroy(t);
        }
        catch (Exception e)
        {
            RLog.Warning("[Esquemas] foto del build: " + e.Message);
        }
    }

    /// <summary>Guarda una copia propia en el formato de la web. Devuelve el nombre del archivo.</summary>
    internal static string Exportar(Copia c, string nombre, float giro)
    {
        Directory.CreateDirectory(Carpeta);
        string f;
        int n = 0;
        do f = Path.Combine(Carpeta, nombre + (n++ == 0 ? "" : $" ({n})") + ".json"); while (File.Exists(f));
        var foto = Vista.Retrato(c.M, giro);
        using var s = File.Create(f);
        using var w = new Utf8JsonWriter(s);
        void Cero(string k)
        {
            w.WriteStartObject(k);
            w.WriteNumber("x", 0f);
            w.WriteNumber("y", 0f);
            w.WriteNumber("z", 0f);
            w.WriteEndObject();
        }
        w.WriteStartObject();
        w.WriteString("Name", nombre);
        w.WriteString("Guid", Guid.NewGuid().ToString("N"));
        w.WriteString("Author", "");
        w.WriteString("Description", "");
        Cero("Position");
        Cero("Size");
        w.WriteNumber("NumberOfElements", c.Piezas);
        w.WriteString("Data", c.M.Json());
        w.WriteString("Thumbnail", foto);
        w.WriteEndObject();
        w.Flush();
        return Path.GetFileName(f);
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
