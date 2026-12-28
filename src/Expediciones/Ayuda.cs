// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La guía de Expediciones: los encargos, la tienda, los talentos y los rangos.
using System;
using System.Linq;
using Comun;
using static Comun.Idioma;
namespace Expediciones;

internal static class Ayuda
{
    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("Expediciones", () => T("Expediciones", "Expeditions"), () => new[] { T("Cómo funciona", "How it works"), T("Tipos de encargo", "Contract types"), T("Tienda", "Shop"), T("Talentos", "Talents"), T("Rangos", "Ranks") }, Arma);
    }

    private static void Accesos_()
    {
        Accesos.Crear("Expediciones", "bitacora", () => T("Bitácora de expediciones", "Expeditions logbook"), () => Ventana.Abrir(), Config.Tecla, UnityEngine.KeyCode.O, UnityEngine.KeyCode.None);
        Accesos.Crear("Expediciones", "usar", () => T("Usar cajas, señales y el tablero", "Use crates, signals and the board"), null, Config.TeclaUsar, UnityEngine.KeyCode.E, UnityEngine.KeyCode.E, aqui: true);
    }

    private static void Arma(int i, Hojas p)
    {
        switch (i)
        {
            case 0:
                p.P(T("Bitácora", "Logbook"), T("Se abre en cualquier parte: tus encargos, la historia y la extracción.", "Opens anywhere: your contracts, the story and extraction."), 0, p.E(Config.Tecla.Value));
                p.P(T("Tablero de expediciones", "Expeditions board"), T("Está en el libro de planos, pestañas azules y moradas del final.", "In the blueprint book, blue and purple tabs at the end."), 0, null, -1, ManualPlanos.Cuesta(Obra.Id));
                p.P(Comun.Mover.Titulo, Comun.Mover.Texto);
                foreach (var g in Textos.Guia) p.P(T(g.TEs, g.TEn), T(g.Es, g.En));
                break;
            case 1:
                foreach (Tipo t in Enum.GetValues(typeof(Tipo)))
                    if (t != Tipo.Historia)
                        p.P(Textos.Tipo_(t), Textos.Resumen(new Encargo { Tipo = t }));
                p.P(Textos.Tipo_(Tipo.Historia), T("Cinco capítulos que se abren al subir de rango.", "Five chapters that unlock as your rank goes up."));
                break;
            case 2:
                foreach (var a in Motor.Tienda.OrderBy(a => a.Rango).ThenBy(a => a.Precio))
                    p.P(Textos.Objeto(a.Id) + (a.N > 1 ? $" ×{a.N}" : ""), (Comun.Idioma.Chino
                    ? $"{a.Precio} 代币 · {a.Rango} 级起，{Textos.Rango(a.Rango)}"
                    : T($"{a.Precio} fichas · desde el rango {a.Rango}, {Textos.Rango(a.Rango)}", $"{a.Precio} tokens · from rank {a.Rango}, {Textos.Rango(a.Rango)}")), a.Id);
                break;
            case 3:
                for (int t = 0; t < Motor.Talentos; t++)
                    p.P(Textos.Talento(t), Textos.TalentoHace(t) + ".");
                p.P(T("Cuánto cuestan", "Cost"), (Comun.Idioma.Chino
                ? $"共有 {Motor.NivelMax} 级：{string.Join("、", Enumerable.Range(0, Motor.NivelMax).Select(n => Motor.CuestaTalento(n)))} 代币。在任务板旁升级；对整个队伍有效。"
                : T($"Tienen {Motor.NivelMax} niveles: {string.Join(", ", Enumerable.Range(0, Motor.NivelMax).Select(n => Motor.CuestaTalento(n)))} fichas. Se mejoran junto al tablero y son para todo el grupo.", $"They have {Motor.NivelMax} levels: {string.Join(", ", Enumerable.Range(0, Motor.NivelMax).Select(n => Motor.CuestaTalento(n)))} tokens. Improve them next to the board; they apply to the whole group.")));
                break;
            default:
                for (int r = 1; r <= Motor.Rangos; r++)
                    p.P($"{r}. {Textos.Rango(r)}", r == 1
                    ? T("Donde empieza el grupo.", "Where the group starts.")
                    : (Comun.Idioma.Chino
                    ? $"{Motor.Pide(r)} 声望。"
                    : T($"{Motor.Pide(r)} de fama.", $"{Motor.Pide(r)} fame.")), 0, null, Expe.M != null && Expe.M.Rango >= r ? 1 : 0);
                break;
        }
    }
}
