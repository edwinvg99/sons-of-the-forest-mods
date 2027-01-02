// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Skins de armas. Cuidando el rendimiento:
//   - Las skins quietas no gastan nada por cuadro: el juego avisa cuando pone un arma en la mano (la tuya o la de tu
//     pareja) y ahí se pinta UNA vez el material del arma.
//   - El dibujo se mezcla con la textura original una sola vez, en la tarjeta de video, y se guarda;
//     solo quedan en memoria las últimas usadas.
//   - Las que brillan llevan encima una capa de luz (una pieza calcada sobre cada pieza del arma): la capa de la skin
//     hace de plantilla y por sus huecos corre el fondo. No se repinta nada: solo cambia un número (ver Movimiento.cs).
//   - Por la red va un paquete chiquito, solo al cambiar una skin o cuando alguien entra.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Bolt;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using Sons.Inventory;
using Sons.Player;
using SonsSdk.Networking;
using TheForest.Utils;
using UdpKit;
using UnityEngine;
using Math = System.Math;
using static Comun.Idioma;

namespace WeaponSkins;

internal class Skin
{
    public byte Codigo;              // viaja por la red: nunca cambiar el de una skin que ya existe
    public string Clave, Es, En;
    public string Nombre => T(Es, En);
    public Color Color;              // si no tiene dibujo
    public bool Dibujo;
    public float Metal, Liso, Detalle, Repite = 2f;
    public bool Capas;               // dos dibujos: una capa con huecos y, por debajo, un fondo que corre y da luz
    public float Brillo, RepFondo;   // cuánta luz da; repeticiones del fondo sobre el arma
    public Vector2 VelFondo, VelCapa;
    public float Pulso;      // repeticiones por segundo; cuánto late el brillo
    public bool Chispa;              // relampaguea
    public bool Arco;                // metal que cambia de color
    public int PideArma, PideTotal;      // las de maestría: bajas con esa arma, o entre todas, para ganarla (sin el ajuste)
    public int Nivel = 1, PideMaestras;      // el nivel del arma que pide; en cuántas armas hay que tener ya la Materia oscura
    public int BajasArma =>
        Maestria.Pide(this) * Maestria.Veces;
    public int BajasTotal =>
    Maestria.Libre(this) ? 0 : PideTotal * Maestria.Veces;
    public int Maestras =>
    Maestria.Libre(this) ? 0 : PideMaestras;
    public bool Ganada => PideArma > 0 || PideTotal > 0 || PideMaestras > 0;
    public Comun.Veta Veta;
    public float FVeta, FAlto;      // el relieve: qué textura lleva, cuánto, y cuánto se levanta (o se hunde) el dibujo
    public bool SeMueve => Arco || Capas && VelFondo != Vector2.zero;
    public bool Alumbra => Brillo > 0f;
}

internal static class Skins
{
    internal static readonly Skin[] Todas =
    {
        // metales: usan el baño de solafita del propio juego, con otro color
        S(2,  "oro",      "Oro", "Gold",           new Color(1f,.74f,.30f),     .93f),
        S(3,  "cromo",    "Cromo", "Chrome",         new Color(.80f,.83f,.87f),   .95f),
        S(1,  "negro",    "Negro pulido", "Polished black",  new Color(.018f,.019f,.024f),.72f),
        S(4,  "rojo",     "Rojo carrera", "Racing red",  new Color(.60f,.012f,.02f),  .88f),
        S(5,  "azul",     "Azul eléctrico", "Electric blue",new Color(.015f,.13f,.80f),  .88f),
        S(7,  "morado",   "Morado", "Purple",        new Color(.36f,.015f,.46f),   .88f),
        S(6,  "rosa",     "Oro rosa", "Rose gold",      new Color(1f,.36f,.42f),     .90f),
        S(9,  "cobre",    "Cobre", "Copper",         new Color(.95f,.38f,.16f),   .88f),
        S(10, "esmeralda","Esmeralda", "Emerald",     new Color(.01f,.42f,.13f),   .90f),
        S(11, "turquesa", "Turquesa", "Turquoise",      new Color(.02f,.55f,.55f),   .90f),
        S(12, "perla",    "Blanco perla", "Pearl white",  new Color(.95f,.93f,.90f),   .70f),
        Tornasol(8, "arcoiris", "Tornasol", "Iridescent", new Color(.36f,.10f,.75f),  .93f),
        // con dibujo
        D(20, "bosque",   "Camuflado bosque", "Forest camo",   .1f,  .6f,  .16f, 2f),
        D(21, "invierno", "Camuflado nieve", "Snow camo",    .1f,  .6f,  .16f, 2f),
        D(22, "desierto", "Camuflado desierto", "Desert camo", .1f,  .6f,  .16f, 2f),
        D(23, "madera",   "Madera oscura", "Dark wood",      0f,   .75f, .12f, 2f),
        D(24, "oxido",    "Óxido", "Rust",              .25f, .45f, .22f, 2f),
        D(25, "carbono",  "Fibra de carbono", "Carbon fiber",   .3f,  1.25f,.04f, 5f),
        D(26, "tigre",    "Tigre", "Tiger",              .1f,  .8f,  .10f, 2f),
        C(27, "magma",    "Magma", "Magma",              .1f,  .6f,  .06f, 3f,   1.0f, 2f,   new(.07f, .13f),   default, .20f),
        C(28, "galaxia",  "Galaxia", "Galaxy",            .3f,  1.1f, .05f, 2f,   .95f, 1.5f, new(.09f, .05f),   default, .15f),
        C(29, "hielo",    "Hielo", "Ice",              .15f, 1.3f, .08f, 2f,   .9f,  1.5f, new(.24f, .12f),   default, .12f),
        C(30, "dragon",   "Escamas de dragón", "Dragon scales",  .55f, 1.15f,.06f, 3f,   1.1f, 1.5f, new(.07f, .22f),   default, .15f),
        C(33, "neon",     "Circuito neón", "Neon circuit",      .2f,  1f,   .05f, 2f,   1.35f,1.5f, new(.10f, .32f),   default, .10f),
        C(34, "digital",  "Lluvia digital", "Digital rain",     .15f, .9f,  .05f, 1.5f, 1.2f, 1.5f, new(0f, .32f),     default, 0f),
        C(35, "rayos",    "Tormenta eléctrica", "Thunderstorm", .25f, 1.1f, .05f, 2f,   1.1f, 1.5f, new(.30f, .22f),   default, .15f, true),
        D(31, "huellitas","Huellitas de Candy", "Candy's paws", .05f, .8f,  .07f, 2.5f),
        D(32, "cerezo",   "Flor de cerezo", "Cherry blossom",     .1f,  .9f,  .06f, 2.5f),
        D(36, "damasco", "Acero de Damasco", "Damascus steel", .85f, 1.05f, .05f, 2f),
        D(37, "marmol", "Mármol negro y oro", "Black marble", .25f, 1.3f, .04f, 2f),
        D(38, "leopardo", "Leopardo", "Leopard", .05f, .7f, .08f, 2f),
        D(39, "cebra", "Cebra", "Zebra", .05f, .8f, .08f, 2f),
        D(40, "serpiente", "Piel de serpiente", "Snakeskin", .2f, 1.05f, .06f, 2.5f),
        D(41, "urbano", "Camuflado urbano", "Urban camo", .1f, .6f, .12f, 2f),
        D(42, "selva", "Camuflado digital", "Digital camo", .1f, .6f, .12f, 2f),
        D(43, "cuero", "Cuero", "Leather", 0f, .7f, .10f, 2f),
        D(44, "grafiti", "Pintura salpicada", "Paint splatter", .05f, .95f, .06f, 2f),
        D(45, "olas", "Olas japonesas", "Japanese waves", .1f, .95f, .06f, 2.5f),
        D(46, "calaveras", "Calaveras", "Skulls", .1f, .75f, .06f, 2.5f),
        D(47, "mariposas", "Mariposas", "Butterflies", .05f, .9f, .06f, 2.5f),
        // con luz, quietas
        C(48, "runas", "Runas antiguas", "Ancient runes", .1f, .7f, .08f, 2f, 1.2f, 1.5f, default, default, 0f),
        C(49, "panal", "Panal de miel", "Honeycomb", .2f, 1f, .05f, 2f, 1f, 1.5f, default, default, 0f),
        C(50, "estrellas", "Constelaciones", "Constellations", .2f, 1.1f, .05f, 2f, 1.3f, 1.5f, default, default, 0f),
        C(51, "radiactivo", "Radiactivo", "Radioactive", .15f, .8f, .07f, 2f, 1.1f, 1.5f, default, default, 0f),
        C(52, "corazones", "Corazones neón", "Neon hearts", .15f, 1.1f, .05f, 2.5f, 1.2f, 1.5f, default, default, 0f),
        C(53, "cristal", "Amatista", "Amethyst", .35f, 1.35f, .04f, 2f, 1.05f, 1.5f, default, default, 0f),
        C(54, "rejilla", "Rejilla retro", "Retro grid", .15f, 1.1f, .04f, 1.5f, 1.15f, 1.5f, default, default, 0f),
        C(55, "luciernagas", "Luciérnagas", "Fireflies", .05f, .8f, .05f, 2f, 1.3f, 2f, default, default, 0f),
        C(56, "huellasluz", "Huellitas de luz", "Glowing paws", .1f, 1f, .05f, 2.5f, 1.1f, 1.5f, default, default, 0f),
        C(57, "brasas", "Brasas", "Embers", .05f, .5f, .07f, 2.5f, 1.1f, 2f, default, default, 0f),
        // con luz y movimiento
        C(58, "aurora", "Aurora boreal", "Northern lights", .25f, 1.1f, .05f, 1.5f, 1.05f, 1f, new(.10f, .07f), default, .15f),
        C(59, "oceano", "Océano", "Ocean", .2f, 1.3f, .05f, 2f, 1f, 2f, new(.14f, .20f), default, .12f),
        C(60, "veneno", "Veneno", "Venom", .15f, 1.15f, .05f, 2f, 1.1f, 2f, new(.06f, .20f), default, .18f),
        C(61, "fuegoazul", "Fuego azul", "Blue fire", .1f, .8f, .05f, 1.5f, 1.05f, 1.5f, new(.05f, .38f), default, .18f),
        C(62, "oroliquido", "Oro líquido", "Liquid gold", .5f, 1.2f, .05f, 2f, 1f, 2f, new(.10f, .14f), default, .10f),
        C(63, "venas", "Venas de sangre", "Blood veins", .1f, 1.1f, .06f, 2f, 1.15f, 1.5f, new(.09f, .16f), default, .35f),
        C(64, "meteoros", "Lluvia de meteoros", "Meteor shower", .2f, 1.1f, .05f, 1.5f, 1.5f, 1.5f, new(0f, .42f), default, 0f),
        C(65, "holograma", "Holograma", "Hologram", .4f, 1.3f, .04f, 1.5f, .8f, 1.5f, new(.12f, .22f), default, .08f, true),
        C(66, "petalos", "Pétalos al viento", "Drifting petals", .1f, .95f, .06f, 2f, 1.1f, 1.3f, new(.09f, .15f), default, 0f),
        C(67, "koi", "Peces koi", "Koi fish", .2f, 1.3f, .05f, 2f, 1f, 2.2f, new(-.10f, .06f), default, 0f),
        // de maestría: se ganan con bajas (ver Maestria.cs)
        G(C(68, "garras", "Metal vivo", "Living metal", .9f, 1.35f, .03f, 1.5f, 1.35f, 1.5f, new(.05f, .09f), default, .18f), 25, 0),
        G(C(69, "guardian", "Acero celeste", "Celestial steel", .8f, 1.2f, .03f, 2f, 1.25f, 1.5f, new(.10f, .30f), default, .14f), 60, 0),
        G(C(70, "leyenda", "Materia oscura", "Dark matter", .3f, 1.3f, .04f, 2f, 1.15f, 1.5f, new(.13f, .20f), new(.012f, .02f), .18f), 100, 0),
        G(C(71, "espectro", "Niebla espectral", "Spectral mist", .3f, 1.4f, .03f, 1.5f, 1.25f, 1.5f, new(.06f, .24f), new(0f, .02f), .25f), 0, 150),
        G(C(72, "eclipse", "Plasma oscuro", "Dark plasma", .35f, 1.45f, .03f, 1.5f, 1.35f, 1.5f, new(.14f, .22f), default, .24f), 0, 300),
        G(C(73, "tempestad", "Tempestad", "Tempest", .5f, 1.25f, .04f, 2f, 1.25f, 1.5f, new(.10f, .42f), default, .15f, true), 200, 0),
        G(C(74, "fenix", "Fénix", "Phoenix", .35f, 1.15f, .05f, 2f, 1.25f, 1.5f, new(.06f, .34f), default, .22f), 0, 500),
        G(C(75, "abismo", "Abismo", "Abyss", .2f, 1.4f, .04f, 1.5f, 1.35f, 1.5f, new(.16f, .16f), new(.02f, .03f), .2f), 0, 1000),
        G(C(76, "ascension", "Cristal vivo", "Living crystal", .55f, 1.5f, .02f, 2f, 1.35f, 1f, new(.09f, .24f), default, .16f), 0, 0, 5),
    };
    /// <summary>Las pestañas del panel. "Original" sale en todas.</summary>
    internal enum Grupo { Metales, Camuflados, Dibujos, Luz, Viva, Maestria }

    internal static Grupo GrupoDe(Skin s) =>
        s == null ? Grupo.Metales
        : s.Ganada ? Grupo.Maestria
        : s.SeMueve ? Grupo.Viva
        : s.Alumbra ? Grupo.Luz
        : !s.Dibujo ? Grupo.Metales
        : Array.IndexOf(DeCamuflado, s.Codigo) >= 0 ? Grupo.Camuflados
        : Grupo.Dibujos;

    private static readonly byte[] DeCamuflado = { 20, 21, 22, 41, 42, 26, 38, 39, 40 };      // militares y de animales
    internal class Pagina { public string Es, En; public Skin[] Skins; public string Nombre => T(Es, En); }
    internal static readonly Pagina[] Grupos = new[] { ("Metales", "Metals"), ("Camuflados", "Camo"), ("Dibujos", "Patterns"), ("Con luz", "Glowing"), ("Luz y movimiento", "Glowing & moving"), ("★ Maestría", "★ Mastery") }.Select((n, i) => new Pagina { Es = n.Item1, En = n.Item2, Skins = Todas.Where(s => (int)GrupoDe(s) == i).ToArray() }).ToArray();

    static Skins()
    {
        for (int g = 0; g < 5; g++)
        {
            var (lo, hi) = new[] { (1, 4), (1, 4), (2, 6), (4, 7), (5, 9) }[g];
            var l = Grupos[g].Skins;
            for (int i = 0; i < l.Length; i++)
                l[i].Nivel = lo + (int)((hi - lo) * i / Mathf.Max(1f, l.Length - 1f) + .35f);
        }
        void R(Comun.Veta v, float fv, float fd, params string[] cs)
        {
            foreach (var c in cs)
            {
                var s = Todas.First(x => x.Clave == c);
                s.Veta = v;
                s.FVeta = fv;
                s.FAlto = fd;
            }
        }
        R(Comun.Veta.Tela, .55f, 0, "bosque", "invierno", "desierto", "urbano", "selva");
        R(Comun.Veta.Pelo, .55f, .12f, "tigre", "leopardo", "cebra");
        R(Comun.Veta.Cuero, .8f, .25f, "cuero");
        R(Comun.Veta.Madera, .6f, .35f, "madera");
        R(Comun.Veta.Piedra, .8f, .45f, "oxido");
        R(Comun.Veta.Cepillo, .35f, .30f, "damasco");
        R(Comun.Veta.Nada, 0, .7f, "carbono");
        R(Comun.Veta.Pintura, .2f, .9f, "serpiente");
        R(Comun.Veta.Pintura, .25f, .12f, "marmol");
        R(Comun.Veta.Pintura, .5f, .28f, "huellitas", "cerezo", "grafiti", "mariposas");
        R(Comun.Veta.Pintura, .3f, .45f, "olas", "calaveras");
        R(Comun.Veta.Piedra, .9f, .9f, "magma", "brasas", "runas");
        R(Comun.Veta.Pintura, .2f, .9f, "dragon");
        R(Comun.Veta.Facetas, .55f, .5f, "hielo", "cristal");
        R(Comun.Veta.Pintura, .3f, -.5f, "neon", "corazones", "huellasluz", "petalos", "koi");
        R(Comun.Veta.Cuero, .5f, -.9f, "venas");
        R(Comun.Veta.Nada, 0, .8f, "garras");
        R(Comun.Veta.Martillo, .25f, .8f, "guardian");
        R(Comun.Veta.Piedra, .4f, .6f, "oroliquido", "veneno", "radiactivo", "espectro", "rayos");
        R(Comun.Veta.Cepillo, .4f, .4f, "digital", "holograma", "meteoros", "fuegoazul", "rejilla", "panal");
        R(Comun.Veta.Pintura, .35f, .25f, "galaxia", "estrellas", "aurora", "oceano", "eclipse", "luciernagas");
        R(Comun.Veta.Facetas, .35f, .5f, "leyenda");
        R(Comun.Veta.Cepillo, .4f, .7f, "tempestad");
        R(Comun.Veta.Pintura, .25f, .9f, "fenix");
        R(Comun.Veta.Piedra, .5f, .7f, "abismo");
        R(Comun.Veta.Nada, 0, .5f, "ascension");
        R(Comun.Veta.Martillo, .22f, 0, "oro", "cobre");
        R(Comun.Veta.Cepillo, .35f, 0, "cromo", "rosa", "arcoiris");
        R(Comun.Veta.Pintura, .22f, 0, "negro", "rojo", "azul", "morado", "perla");
        R(Comun.Veta.Facetas, .4f, 0, "esmeralda", "turquesa");
    }

    private static Skin S(byte c, string k, string n, string en, Color col, float liso) =>
        new() { Codigo = c, Clave = k, Es = n, En = en, Color = col, Metal = 1f, Liso = liso };
    private static Skin D(byte c, string k, string n, string en, float metal, float liso, float det, float rep) =>
        new() { Codigo = c, Clave = k, Es = n, En = en, Color = Color.white, Dibujo = true, Metal = metal, Liso = liso, Detalle = det, Repite = rep };

    private static Skin C(byte c, string k, string n, string en, float metal, float liso, float det, float rep, float brillo, float repFondo, Vector2 fondo, Vector2 capa, float pulso, bool chispa = false)
    {
        var s = D(c, k, n, en, metal, liso, det, rep);
        s.Capas = true;
        s.Brillo = brillo;
        s.RepFondo = repFondo;
        s.VelFondo = fondo;
        s.VelCapa = capa;
        s.Pulso = pulso;
        s.Chispa = chispa;
        return s;
    }

    private static Skin G(Skin s, int arma, int total, int maestras = 0)
    {
        s.PideMaestras = maestras;
        s.PideArma = arma;
        s.PideTotal = total;
        return s;
    }

    private static Skin Tornasol(byte c, string k, string n, string en, Color col, float liso)
    {
        var s = S(c, k, n, en, col, liso);
        s.Arco = true;
        s.Repite = 1.5f;
        s.Brillo = .42f;
        s.RepFondo = 1f;
        s.VelFondo = new(.10f, .16f);
        return s;
    }

    internal static Skin De(byte c)
    {
        foreach (var s in Todas) if (s.Codigo == c) return s;
        return null;
    }

    // ---------------------------------------------------------------- qué skin lleva cada arma
    internal static Dictionary<int, byte> Mias = new();                                  // arma -> skin
    internal static readonly Dictionary<ulong, Dictionary<int, byte>> Ajenas = new();     // jugador -> lo suyo
    private static string Archivo =>
        Path.Combine(Application.dataPath, "..", "UserData", Maestria.Todo ? "ArmasAccesorios_SkinsPrueba.json" : "ArmasAccesorios_Skins.json");

    internal static void Leer()
    {
        try
        {
            if (!File.Exists(Archivo)) return;
            Mias.Clear();
            foreach (var kv in JsonSerializer.Deserialize<Dictionary<int, string>>(File.ReadAllText(Archivo)) ?? new())
            {
                var s = Todas.FirstOrDefault(x => x.Clave == kv.Value);
                if (s != null) Mias[kv.Key] = s.Codigo;
            }
        }
        catch (Exception ex) { RLog.Warning("[Skins] reading: " + ex.Message); }
    }

    internal static void Iniciar()
    {
        Leer();
        try
        {
            Red.Evento = new Red();
            Packets.Register(Red.Evento);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Skins] net: " + ex.Message);
        }
        try
        {
            var h = new HarmonyLib.Harmony("edwingg.weaponskins");
            h.PatchAll(typeof(AlPonerEnLaMano));
            h.PatchAll(typeof(AlRehacerMateriales));
            h.PatchAll(typeof(AlMontarAccesorio));
            h.PatchAll(typeof(AlBanar));
            h.PatchAll(typeof(PaquetePerdido));
            h.PatchAll(typeof(AlDisparar));
            h.PatchAll(typeof(AlSoltarFlecha));
            h.PatchAll(typeof(AlGolpear));
            VistaScopeWorks.Iniciar(h);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Skins] hook: " + ex);
        }
        Maestria.Iniciar();
        Comun.Relieve.Listo += LlegoRelieve;
    }

    /// <summary>La que se ve. Si pide más bajas de las que hay, queda guardada y vuelve al ganarla.</summary>
    internal static byte Mia(int arma) =>
        Mias.TryGetValue(arma, out var c) && Maestria.Abierta(De(c), arma) ? c : (byte)0;
    internal static Dictionary<int, byte> Vistas =>
        Mias.Where(k => Maestria.Abierta(De(k.Value), k.Key)).ToDictionary(k => k.Key, k => k.Value);

    internal static void Cambiaron()
    {
        Repintar(MiId());
        Red.Pendiente();
    }

    /// <summary>0 = original.</summary>
    internal static void Elegir(int arma, byte skin) => Elegir(new[] { arma }, _ => skin);

    internal static void Elegir(IEnumerable<int> armas, Func<int, byte> cual)
    {
        foreach (int id in armas)
        {
            byte s = cual(id);
            if (s != 0 && !Maestria.Abierta(De(s), id))
                continue;
            if (s == 0)
                Mias.Remove(id);
            else
                Mias[id] = s;
        }
        Repintar(MiId());
        Red.Pendiente();
        try
        {
            File.WriteAllText(Archivo, JsonSerializer.Serialize(Mias.Where(k => De(k.Value) != null).ToDictionary(k => k.Key, k => De(k.Value).Clave)));
        }
        catch (Exception ex)
        {
            RLog.Warning("[Skins] saving: " + ex.Message);
        }
    }

    // ---------------------------------------------------------------- las armas que hay en manos de alguien
    internal class EnMano
    {
        public readonly List<(Renderer De, Renderer Luz)> Luces = new();
        public readonly List<Material> Metales = new();
        public GameObject Go;
        public int Arma;
        public ulong Dueno;
        public byte Puesta;
        public Sons.Weapon.RangedWeaponController Ctrl;
        public bool CtrlVisto;
        public int Partes;
        public float Solafita;
        public bool Bolsa;
    }

    internal static readonly List<EnMano> _vivas = new();

    internal static ulong MiId() => 0;      // en mi propio PC, lo mío siempre es 0

    /// <summary>El juego acaba de poner un arma en la mano de alguien (también cuando carga su modelo).</summary>
    internal static void Aparecio(GameObject go, int arma, ulong dueno)
    {
        _vivas.RemoveAll(v => v.Go == null);
        var e = _vivas.Find(v => v.Go == go);
        if (e == null) _vivas.Add(e = new EnMano { Go = go });
        e.Arma = arma;
        e.Dueno = dueno;
        Pintar(e);
    }

    internal static void Repintar(ulong? dueno = null)
    {
        _vivas.RemoveAll(v => v.Go == null);
        foreach (var e in _vivas) if (dueno == null || e.Dueno == dueno) Pintar(e);
        Bolsa.Pide();
    }

    /// <summary>Con los mods apagados las armas vuelven a su color; al prenderlos se pintan otra vez.</summary>
    internal static void Interruptor()
    {
        Aura.Olvidar();
        Inspeccion.Olvidar();
        Maestria.Olvidar();
        Repintar();
    }

    internal static void OlvidarMundo()
    {
        _vivas.Clear();
        Bolsa.Olvidar();
        Ajenas.Clear();
        _bases.Clear();
        Red.Evento?.Olvidar();
        Movimiento.Olvidar();
        Aura.Olvidar();
        Inspeccion.Olvidar();
        Maestria.Olvidar();
        Maestria.SalirMundo();
        foreach (byte c in _hechas.Select(h => h.Skin).Concat(_copias.Select(k => k.Skin)).Distinct().ToList())
            Soltar(c, true);
    }

    private static bool _quita;
    internal static bool Alta => Config.Calidad.Value > 0;

    /// <summary>Cambió la calidad: se despinta todo, se suelta lo hecho y se vuelve a pintar.</summary>
    internal static void OtraCalidad()
    {
        _quita = true;
        try
        {
            Repintar();
        }
        finally
        {
            _quita = false;
        }
        foreach (var s in Todas)
            Soltar(s.Codigo);
        Repintar();
    }

    internal static byte Cual(EnMano e)
    {
        if (_quita || !Config.Skins.Value || Comun.Interruptor.Apagados) return 0;
        if (e.Dueno == 0) return Mia(e.Arma);
        return Config.SkinsAjenas.Value && Ajenas.TryGetValue(e.Dueno, out var d) && d.TryGetValue(e.Arma, out var c)
            ? c
            : (byte)0;
    }

    internal static readonly int PMapa = Shader.PropertyToID("_BaseColorMap"), PColor = Shader.PropertyToID("_BaseColor"), PMetal = Shader.PropertyToID("_Metallic"),
        PLiso = Shader.PropertyToID("_Smoothness"), PSolafita = Shader.PropertyToID("_GoldAmount"),
        PBano = Shader.PropertyToID("_GoldAlbedo"), PBanoLiso = Shader.PropertyToID("_GoldSmoothness");
    private static readonly string[] Balas = { "Bullet", "Casing", "Shell0", "RifleShell", "Ejected", "Ammo", "Arrow", "Projectile" };

    internal static bool EsMira(Transform t, Transform tope)
    {
        for (; t != null && t != tope; t = t.parent)
        {
            string n = t.name;
            if (n.Contains("Scope") || n.Contains("sight", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }      // las miras se quedan como son: pintadas no se ve el punto

    private const string Sangre = "BloodOnItemInstance";      // el juego ya le hace una copia propia a esa arma, para la sangre: esa se pinta tal cual
    private static readonly MaterialPropertyBlock _bloque = new();

    // copias de los materiales que el juego comparte entre varias armas (una por material y skin)
    private static bool _chica;      // lo de la mochila va aparte y en pequeño
    private class Copia { public int Original; public byte Skin; public bool Chica; public Material De, Mat; }
    private static readonly List<Copia> _copias = new();

    /// <summary>Se pinta el material y no un bloque de propiedades: ScopeWorks vuelve a dibujar el arma por su cuenta y los bloques no los ve.</summary>
    internal static void Pintar(EnMano e)
    {
        byte c = Cual(e);
        var s = De(c);
        if (s == null && e.Puesta == 0) return;                       // sin skin: no se toca nada
#if PRUEBA
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        int hechas0 = _hechas.Count;
#endif
        try
        {
            e.Partes = 0;
            e.Metales.Clear();
            bool luz = s != null && s.Alumbra;
            if (!luz)
                Apagar(e);
            _pintando = e;
            _chica = e.Bolsa;
            Movimiento.Revisar();
            foreach (var r in e.Go.GetComponentsInChildren<Renderer>(true))
            {
                string nombre = r.name;
                bool bala = false;
                foreach (var b in Balas)
                    if (nombre.Contains(b))
                    {
                        bala = true;
                        break;
                    }
                if (bala && s != null && r.sharedMaterial is Material mb && !mb.name.EndsWith(Sangre)) continue;
                if (EsMira(r.transform, e.Go.transform)) continue;
                var mats = r.sharedMaterials;
                bool cambio = false, mia = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.HasProperty(PSolafita) || !m.HasProperty(PMapa))
                        continue;      // solo el material de armas del juego
                    mia = true;
                    if (m.name.EndsWith(Sangre))
                    {
                        Poner(m, s);
                        continue;
                    }
                    var vieja = _copias.Find(x => x.Mat == m);
                    var original = vieja != null ? vieja.De : m;
                    var n = s == null ? original : Copiar(original, s);
                    if (n != null && n != m)
                    {
                        mats[i] = n;
                        cambio = true;
                    }
                }
                if (cambio) r.sharedMaterials = mats;
                if (!mia) continue;
                e.Partes++;
                if (luz && !bala) Alumbrar(e, r, s);
                // si está bañada en solafita, el baño taparía la skin
                r.GetPropertyBlock(_bloque);
                if (!_bloque.HasFloat(PSolafita)) continue;
                if (s != null)
                {
                    float q = s.Dibujo ? 0f : 1f, hay = _bloque.GetFloat(PSolafita);
                    if (e.Puesta == 0 && hay > 0f)
                        e.Solafita = hay;
                    if (hay != q)
                    {
                        _bloque.SetFloat(PSolafita, q);
                        r.SetPropertyBlock(_bloque);
                    }
                }
                else
                {
                    _bloque.SetFloat(PSolafita, e.Solafita);
                    r.SetPropertyBlock(_bloque);
                }
            }
            e.Puesta = s == null ? (byte)0 : c;
            if (s == null) e.Solafita = 0f;
#if PRUEBA
            RLog.Msg($"[A] pintar {e.Arma} de {e.Dueno} con {c}: {reloj.Elapsed.TotalMilliseconds:0.00} ms, partes {e.Partes}, texturas nuevas {_hechas.Count - hechas0}");
#endif
        }
        catch (Exception ex) { RLog.Warning("[Skins] painting: " + ex.Message); }
        finally
        {
            _pintando = null;
            _chica = false;
            SoltarDibujo();
        }
    }

    private static Texture2D _suelto;
    private static byte _sueltoDe;      // el dibujo se lee una vez aunque el arma tenga varias partes

    private static void SoltarDibujo()
    {
        if (_suelto != null) UnityEngine.Object.Destroy(_suelto);
        _suelto = null;
    }

    private static EnMano _pintando;

    private static void Anotar(Material m, Skin s)
    {
        if (_pintando == null || s == null || !s.SeMueve)
            return;
        if (s.Arco)
            _pintando.Metales.Add(m);
    }

    // ---------------------------------------------------------------- la capa de luz
    private const string NombreLuz = "SkinBrillo";

    internal static void Apagar(EnMano e)
    {
        foreach (var l in e.Luces)
            if (l.Luz != null && l.Luz.gameObject.activeSelf)
            {
                l.Luz.gameObject.SetActive(false);
                VistaScopeWorks.Cambio();
            }
    }

    /// <summary>Calca una pieza del arma y le pone la luz. Va aparte: ScopeWorks no admite que sus piezas tengan más materiales que partes.</summary>
    private static void Alumbrar(EnMano e, Renderer r, Skin s)
    {
        var mat = Movimiento.De(s).Luz;
        if (mat == null) return;
#if PRUEBA
#endif
        int i = e.Luces.FindIndex(l => l.De == r && l.Luz != null);
        if (i >= 0)
        {
            var v = e.Luces[i].Luz;
            v.sharedMaterial = mat;
            if (!v.gameObject.activeSelf)
            {
                v.gameObject.SetActive(true);
                VistaScopeWorks.Cambio();
            }
            return;
        }
        var piel = r.TryCast<SkinnedMeshRenderer>();
        var malla = piel != null ? piel.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
        if (malla == null)
            return;
        var g = new GameObject(NombreLuz) { layer = r.gameObject.layer, hideFlags = HideFlags.DontSave };
        g.transform.SetParent(r.transform, false);
        Renderer n;
        if (piel != null)
        {
            var p = g.AddComponent<SkinnedMeshRenderer>();
            p.sharedMesh = malla;
            p.bones = piel.bones;
            p.rootBone = piel.rootBone;
            p.localBounds = piel.localBounds;
            n = p;
        }
        else
        {
            g.AddComponent<MeshFilter>().sharedMesh = malla;
            n = g.AddComponent<MeshRenderer>();
        }
        n.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        n.receiveShadows = false;
        n.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        n.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        n.renderingLayerMask = r.renderingLayerMask;
        n.enabled = r.enabled;
        n.sharedMaterial = mat;
        e.Luces.Add((r, n));
        VistaScopeWorks.Cambio();
#if PRUEBA
#endif
    }

    private static void Poner(Material m, Skin s)
    {
        Poner1(m, s);
        Anotar(m, s);
    }

    private static void Poner1(Material m, Skin s)
    {
        var actual = m.GetTexture(PMapa);
        if (actual == null) return;
        var puesta = _hechas.Find(x => x.Color == actual);
        Base o;
        if (puesta != null)
            o = puesta.De;
        else if (!_bases.TryGetValue(actual.GetInstanceID(), out o))
        {
            if (s == null) return;
            _bases[actual.GetInstanceID()] = o = new Base { Mapa = actual, Color = m.GetColor(PColor), Metal = m.GetFloat(PMetal), Liso = m.GetFloat(PLiso), Solafita = m.GetFloat(PSolafita), Bano = m.GetColor(PBano), BanoLiso = m.GetFloat(PBanoLiso) };
        }
        bool dib = s != null && s.Dibujo, metal = s != null && !s.Dibujo;
        m.SetTexture(PMapa, dib ? Hacer(o, s).Color : o.Mapa);
        m.SetColor(PColor, dib ? new Color(.8f, .8f, .8f, 1f) : o.Color);
        m.SetFloat(PMetal, dib ? s.Metal : o.Metal);
        m.SetFloat(PLiso, dib ? s.Liso : o.Liso);
        m.SetFloat(PSolafita, dib ? 0f : metal ? 1f : o.Solafita);
        m.SetColor(PBano, metal ? s.Color : o.Bano);
        m.SetFloat(PBanoLiso, metal ? s.Liso : o.BanoLiso);
        if (s != null && Alta && !_chica && (s.Veta != 0 || s.FAlto != 0))
            Comun.Relieve.Poner(m, Comun.Relieve.De(s.Codigo, s.Veta, s.FVeta, s.FAlto == 0 ? null : Alturas(s), s.FAlto), s.Repite);
        else if (m.HasProperty("_DetailMap") && m.GetTexture("_DetailMap") is Texture td && td.name == "Relieve")
            Comun.Relieve.Poner(m, null, 1);
    }

    /// <summary>Ya está armado el relieve de una skin: se lo pone a las armas que la llevan.</summary>
    internal static void LlegoRelieve(int c)
    {
        foreach (var k in _copias)
            if (k.Skin == c && !k.Chica && k.Mat != null)
                Poner1(k.Mat, De((byte)c));
        foreach (var e in _vivas)
            if (e.Go != null && e.Puesta == c)
                Pintar(e);
        VistaScopeWorks.Cambio();
    }

    /// <summary>Lo alto de cada punto del dibujo. En las que brillan, por donde sale la luz es lo hondo.</summary>
    private static Func<float[]> Alturas(Skin s)
    {
        if (Comun.Relieve.Pedida(s.Codigo))
            return null;
        if (_leidoDe != s.Clave || _leido == null)
        {
            if (s.Capas)
                UnityEngine.Object.Destroy(LeerCapa(s.Clave));
            else
            {
                _leido = Datos(s.Clave + ".jpg", out _leidoN, out _leidoB);
                _leidoDe = s.Clave;
            }
        }
        var d = _leido;
        int w = _leidoN, b = _leidoB;
        bool capa = s.Capas;
        _leido = null;
        _leidoDe = null;
        return () => Altos(d, w, b, capa);
    }

    private static byte[] _leido;
    private static string _leidoDe;
    private static int _leidoN, _leidoB;      // lo último que se leyó, para no abrir el mismo dibujo dos veces

    private static float[] Altos(byte[] d, int w, int b, bool capa)
    {
        const int n = Comun.Relieve.N;
        var h = new float[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int i = (y * w / n * w + x * w / n) * b;
                float l = (d[i] * .3f + d[i + 1] * .59f + d[i + 2] * .11f) / 255f;
                h[y * n + x] = !capa ? l : .75f * d[i + 3] / 255f + .25f * Math.Min(1f, l * 2f);
            }
        return h;
    }

    private static Material Copiar(Material original, Skin s)
    {
        int id = original.GetInstanceID();
        var k = _copias.Find(x => x.Original == id && x.Skin == s.Codigo && x.Chica == _chica);
        if (k != null && k.Mat != null)
        {
            Anotar(k.Mat, s);
            return k.Mat;
        }
        if (k != null) _copias.Remove(k);
        var m = new Material(original) { name = original.name + " skin " + s.Clave, hideFlags = HideFlags.DontUnloadUnusedAsset };
        Poner(m, s);
        _copias.Add(new Copia { Original = id, Skin = s.Codigo, Chica = _chica, De = original, Mat = m });
        return m;
    }

    /// <summary>El juego le acaba de cambiar algo a un arma ya puesta (rehízo sus materiales o le montó un accesorio): se vuelve a pintar.</summary>
    internal static void Cambio(Transform t, float solafita = -1f)
    {
        if (t == null) return;
        Bolsa.Cambio(t);
        foreach (var e in _vivas)
            if (e.Go != null && t.IsChildOf(e.Go.transform))
            {
                if (e.Puesta != 0 || Cual(e) != 0)
                {
                    if (solafita >= 0f)
                        e.Solafita = solafita;
                    Pintar(e);
                }
                return;
            }
    }

    // ---------------------------------------------------------------- dibujo + textura original (una vez, en la tarjeta de video)
    internal class Base
    {
        public Texture Mapa;
        public Color Color;
        public float Metal, Liso, Solafita, BanoLiso;
        public Color Bano;
    }

    private static readonly Dictionary<int, Base> _bases = new();      // cómo era cada material, por su textura

    internal class Hecha
    {
        public int Original;
        public byte Skin;
        public bool Chica;
        public Base De;
        public RenderTexture Color;
        public float Uso;
    }

    private static readonly List<Hecha> _hechas = new();
    private const int MaxGuardadas = 12;

    private static Hecha Hacer(Base de, Skin s)
    {
        var original = de.Mapa;
        int id = original != null ? original.GetInstanceID() : 0;
        var h = _hechas.Find(x => x.Original == id && x.Skin == s.Codigo && x.Chica == _chica);
        if (h != null && h.Color != null && h.Color.IsCreated())
        {
            h.Uso = Time.unscaledTime;
            return h;
        }
        if (h != null)
        {
            Borrar(h);
            _hechas.Remove(h);
        }
        int lado = QualitySettings.masterTextureLimit > 0 ? 512 : Alta ? 2048 : 1024;
        if (original != null)
            lado = Math.Min(lado, Math.Max(256, original.width * (Alta ? 2 : 1)));
        if (_chica)
            lado = Math.Min(lado, 512);
        var rt = new RenderTexture(lado, lado, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Skin " + s.Clave, useMipMap = true, autoGenerateMips = false, anisoLevel = 4, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontUnloadUnusedAsset };
        rt.Create();
        Componer(rt, original, s);
        h = new Hecha { De = de, Original = id, Skin = s.Codigo, Chica = _chica, Color = rt, Uso = Time.unscaledTime };
        _hechas.Add(h);
        if (!_chica && _hechas.Count(x => !x.Chica) > (Alta ? MaxGuardadas / 2 : MaxGuardadas))
        {
            // se suelta la skin que hace más que nadie tiene en la mano
            var enUso = new HashSet<byte>(_vivas.Where(v => v.Go != null).SelectMany(v => new[] { Cual(v), v.Puesta })) { s.Codigo };
            if (Bolsa.Abierta)
                foreach (var v in Bolsa.Armas)
                    enUso.Add(v.Puesta);
            var vieja = _hechas.Where(x => !x.Chica && !enUso.Contains(x.Skin)).OrderBy(x => x.Uso).FirstOrDefault();
            if (vieja != null)
                Soltar(vieja.Skin);
        }
        return h;
    }

    /// <summary>Dibujo de la skin + el detalle del arma encima. En las que brillan, el fondo queda en penumbra: la luz va en su propia capa.</summary>
    internal static void Componer(RenderTexture rt, Texture original, Skin s)
    {
        int lado = rt.width;
        var antes = RenderTexture.active;
        bool srgb = GL.sRGBWrite;
        GL.sRGBWrite = true;
        Texture2D suelto = null;      // desde el panel viene apagado y saldría oscura
        var todo = new Rect(0, 0, lado, lado);
        try
        {
            if (s.Capas)
            {
                var m = Movimiento.De(s);
                RenderTexture.active = rt;
                GL.PushMatrix();
                GL.LoadPixelMatrix(0, lado, lado, 0);
                try
                {
                    Graphics.DrawTexture(todo, m.Fondo, new Rect(0, 0, s.RepFondo, s.RepFondo), 0, 0, 0, 0, new Color(.16f, .16f, .16f, .5f));
                    Graphics.DrawTexture(todo, m.Capa, new Rect(0, 0, s.Repite, s.Repite), 0, 0, 0, 0, new Color(.5f, .5f, .5f, .5f));
                    if (original != null && s.Detalle > 0f)
                        Graphics.DrawTexture(todo, original, new Rect(0, 0, 1, 1), 0, 0, 0, 0, new Color(.5f, .5f, .5f, s.Detalle * .5f));
                }
                finally { GL.PopMatrix(); }
            }
            else
            {
                suelto = _suelto != null && _sueltoDe == s.Codigo ? _suelto : Dibujo(s);
                if (suelto != _suelto)
                {
                    SoltarDibujo();
                    _suelto = suelto;
                    _sueltoDe = s.Codigo;
                }
                Graphics.Blit(suelto, rt, new Vector2(s.Repite, s.Repite), Vector2.zero);
                if (original != null && s.Detalle > 0f)
                {
                    RenderTexture.active = rt;
                    GL.PushMatrix();
                    GL.LoadPixelMatrix(0, lado, lado, 0);
                    Graphics.DrawTexture(todo, original, new Rect(0, 0, 1, 1), 0, 0, 0, 0, new Color(.5f, .5f, .5f, s.Detalle * .5f));
                    GL.PopMatrix();
                }
            }
        }
        finally
        {
            GL.sRGBWrite = srgb;
            RenderTexture.active = antes;
        }
        rt.GenerateMips();
    }

    private static void Soltar(byte skin, bool bolsa = false)
    {
        Movimiento.Soltar(skin);
        Comun.Relieve.Soltar(skin);
        foreach (var k in _copias)
            if (k.Skin == skin && (bolsa || !k.Chica) && k.Mat != null)
                UnityEngine.Object.Destroy(k.Mat);
        _copias.RemoveAll(k => k.Skin == skin && (bolsa || !k.Chica));
        foreach (var x in _hechas)
            if (x.Skin == skin && (bolsa || !x.Chica))
                Borrar(x);
        _hechas.RemoveAll(x => x.Skin == skin && (bolsa || !x.Chica));
    }

    private static void Borrar(Hecha h)
    {
        if (h.Color == null)
            return;
        h.Color.Release();
        UnityEngine.Object.Destroy(h.Color);
    }

    /// <summary>El dibujo de la skin; se suelta apenas se mezcla.</summary>
    private static Texture2D Dibujo(Skin s)
    {
        var t = Leer(s.Clave + ".jpg");
        if (Alta && s.FAlto != 0 && !Comun.Relieve.Pedida(s.Codigo))
        {
            var a = t.GetRawTextureData();
            int m = t.width;
            _leidoB = t.format == TextureFormat.RGB24 ? 3 : 4;
            _leido = Comun.Relieve.Trae(a, m * m * _leidoB);
            _leidoN = m;
            _leidoDe = s.Clave;
        }
        return t;
    }

    internal static Texture2D Leer(string archivo)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, false) { hideFlags = HideFlags.DontUnloadUnusedAsset, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
        ImageConversion.LoadImage(t, Comun.Relieve.Pasa(Recurso(archivo)), false);
        return t;
    }

    /// <summary>Los puntos de un dibujo, sin dejar nada en la tarjeta. b: cuántos bytes por punto.</summary>
    private static byte[] Datos(string archivo, out int n, out int b)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
        ImageConversion.LoadImage(t, Comun.Relieve.Pasa(Recurso(archivo)), false);
        byte[] d = Comun.Relieve.Trae(t.GetRawTextureData());
        n = t.width;
        b = d.Length / (n * t.height);
        UnityEngine.Object.Destroy(t);
        return d;
    }

    /// <summary>La capa de las que brillan: su color y, en la transparencia, por dónde sale la luz. Van en dos archivos porque así pesan la cuarta parte.</summary>
    internal static Texture2D LeerCapa(string clave)
    {
        var c = Datos(clave + "_capa.jpg", out int n, out int b);
        var l = Datos(clave + "_luz.jpg", out int n2, out int b2);
        var r = new byte[Comun.Relieve.Largo(n)];
        for (int i = 0, m = n * n; i < m; i++)
        {
            int p = i * b, q = i * 4;
            r[q] = c[p];
            r[q + 1] = c[p + 1];
            r[q + 2] = c[p + 2];
            byte a = l[i * b2];
            r[q + 3] = a >= 250 ? (byte)255 : a;
        }
        Comun.Relieve.Mips(r, n);
        _leido = r;
        _leidoDe = clave;
        _leidoN = n;
        _leidoB = 4;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, true, false) { hideFlags = HideFlags.DontUnloadUnusedAsset, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        var x = Comun.Relieve.Pasa(r);
        t.LoadRawTextureData(x);
        t.Apply(false, true);
        GC.KeepAlive(x);
        return t;
    }

    private static byte[] Recurso(string n)
    {
        using var s = typeof(Skins).Assembly.GetManifestResourceStream("skins." + n);
        var b = new byte[s.Length];
        int i = 0;
        while (i < b.Length)
        {
            int k = s.Read(b, i, b.Length - i);
            if (k <= 0)
                break;
            i += k;
        }
        return b;
    }

    // ---------------------------------------------------------------- muestras y vista previa para el panel
    private static readonly Dictionary<byte, Texture2D> _muestras = new();
    private static byte[] _mini;
    private static readonly string[] OrdenMini = { "bosque", "invierno", "desierto", "madera", "oxido", "carbono", "tigre", "magma", "galaxia", "hielo", "dragon", "huellitas", "cerezo", "neon", "digital", "rayos", "arcoiris",
        "damasco", "marmol", "leopardo", "cebra", "serpiente", "urbano", "selva", "cuero", "grafiti", "olas", "calaveras", "mariposas", "runas", "panal", "estrellas", "radiactivo", "corazones", "cristal", "rejilla", "luciernagas", "huellasluz", "brasas", "aurora", "oceano", "veneno", "fuegoazul", "oroliquido", "venas", "meteoros", "holograma", "petalos", "koi", "garras", "guardian", "leyenda", "espectro", "eclipse", "tempestad", "fenix", "abismo", "ascension" };
    private const int M = 96;

    /// <summary>Color de la muestra en (x,y), 0 a 95. En las lisas, un degradado que parece metal.</summary>
    private static Color32 Punto(Skin s, int x, int y)
    {
        if (s.Dibujo || s.Arco)
        {
            _mini ??= Recurso("miniaturas.bin");
            int k = 8 + (Array.IndexOf(OrdenMini, s.Clave) * M * M + (M - 1 - y % M) * M + x % M) * 3;
            return new Color32(_mini[k], _mini[k + 1], _mini[k + 2], 255);
        }
        float f = Mathf.PingPong(x + y, 2f * M) / (2f * M), b = Mathf.Exp(-Mathf.Pow((f - .62f) / .09f, 2f)) * (.15f + .5f * s.Metal);
        var c = s.Color.gamma * (.55f + .45f * f);
        return new Color(Mathf.Clamp01(c.r + b), Mathf.Clamp01(c.g + b), Mathf.Clamp01(c.b + b), 1f);
    }

    private static int _cuadroMuestra, _cupo;

    internal static Texture2D Muestra(Skin s)
    {
        if (_muestras.TryGetValue(s.Codigo, out var t) && t != null) return t;
        if (_cuadroMuestra != Time.frameCount)
        {
            _cuadroMuestra = Time.frameCount;
            _cupo = 3;
        }
        if (_cupo-- <= 0)
            return null;      // de a pocas por cuadro: abrir el panel no da tirón
        const int alto = 56;
        var d = new byte[M * alto * 4];      // la forma de la casilla
        for (int y = 0; y < alto; y++)
            for (int x = 0; x < M; x++)
            {
                var c = Punto(s, x, y);
                int i = (y * M + x) * 4;
                d[i] = c.r;
                d[i + 1] = c.g;
                d[i + 2] = c.b;
                d[i + 3] = 255;
            }
        return _muestras[s.Codigo] = Textura(M, alto, d);
    }

    private static Texture2D _vista;
    private static int _vistaDe;
    private static byte _vistaSkin;
    private static byte[] _icono;
    private static int _iconoDe, _iw, _ih;

    /// <summary>Lee el icono del arma una vez (al elegirla en el panel) y busca dónde está el dibujo, para mostrarlo grande.</summary>
    /// <summary>Muchos iconos son casi negros y se comían el dibujo: se estira su luz y queda solo la forma.</summary>
    private static void Aclara()
    {
        var h = new int[256];
        int n = 0;
        for (int i = 0; i < _icono.Length; i += 4)
            if (_icono[i + 3] > 128)
            {
                h[(int)(_icono[i] * .3f + _icono[i + 1] * .59f + _icono[i + 2] * .11f)]++;
                n++;
            }
        if (n == 0)
            return;
        int t = 0, a = 0, b = 255;
        while (a < 255 && (t += h[a]) < n * .04f)
            a++;
        t = 0;
        while (b > a + 12 && (t += h[b]) < n * .06f)
            b--;
        _bajo = a;
        _sube = 255f / Math.Max(24, b - a);
    }

    private static float _bajo, _sube = 1;
    private static float Forma_(int i) =>
    .42f + .62f * Mathf.Clamp01((_icono[i] * .3f + _icono[i + 1] * .59f + _icono[i + 2] * .11f - _bajo) * _sube / 255f);

    private static bool LeerIcono(int arma, Texture icono)
    {
        if (icono == null) return false;
        if (_iconoDe == arma && _icono != null) return true;
        _iw = Math.Min(512, icono.width);
        _ih = Math.Max(1, _iw * icono.height / Math.Max(1, icono.width));
        var rt = RenderTexture.GetTemporary(_iw, _ih, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var antes = RenderTexture.active;
        Graphics.Blit(icono, rt);
        RenderTexture.active = rt;
        var l = new Texture2D(_iw, _ih, TextureFormat.RGBA32, false, false);
        l.ReadPixels(new Rect(0, 0, _iw, _ih), 0, 0, false);
        RenderTexture.active = antes;
        RenderTexture.ReleaseTemporary(rt);
        _icono = l.GetRawTextureData();
        UnityEngine.Object.Destroy(l);
        _iconoDe = arma;
        Aclara();
        int x0 = _iw, x1 = 0, y0 = _ih, y1 = 0;
        for (int y = 0; y < _ih; y++)
            for (int x = 0; x < _iw; x++)
                if (_icono[(y * _iw + x) * 4 + 3] > 24)
                {
                    if (x < x0)
                        x0 = x;
                    if (x > x1)
                        x1 = x;
                    if (y < y0)
                        y0 = y;
                    if (y > y1)
                        y1 = y;
                }
        if (x1 > x0 && y1 > y0)
        {
            int w = x1 - x0 + 1, h = y1 - y0 + 1;
            var r = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                Array.Copy(_icono, ((y0 + y) * _iw + x0) * 4, r, y * w * 4, w * 4);
            _icono = r;
            _iw = w;
            _ih = h;
        }
        return true;
    }

    /// <summary>El arma pintada con la skin, sobre su icono. Se arma una vez por cada combinación que mires.</summary>
    internal static void DibujarVista(Rect zona, int arma, Texture icono, byte skin, float alfa)
    {
        var s = De(skin);
        try
        {
            if (!LeerIcono(arma, icono)) return;
            if (s != null && s.Capas && Config.SkinsMovil.Value)
            {
                VistaMovil(zona, arma, s, alfa);
                return;
            }
            if (_vista == null || _vistaDe != arma || _vistaSkin != skin)
            {
                var d = (byte[])_icono.Clone();
                if (s != null)
                    for (int i = 0; i < d.Length; i += 4)
                    {
                        byte a = _icono[i + 3];
                        d[i + 3] = a;
                        if (a == 0) continue;
                        int p = i / 4;
                        float k = Forma_(i);
                        var c = Punto(s, p % _iw * M / 190, p / _iw * M / 190);
                        d[i] = (byte)Math.Min(255f, c.r * k);
                        d[i + 1] = (byte)Math.Min(255f, c.g * k);
                        d[i + 2] = (byte)Math.Min(255f, c.b * k);
                    }
                if (_vista != null) UnityEngine.Object.Destroy(_vista);
                _vista = Textura(_iw, _ih, d);
                _vistaDe = arma;
                _vistaSkin = skin;
            }
        }
        catch (Exception ex)
        {
            RLog.Warning("[Skins] preview: " + ex);
            return;
        }
        Mostrar(zona, _vista, alfa, s != null && s.Arco && Config.SkinsMovil.Value
            ? Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * .1f, 1f), .25f, 1f)
            : Color.white);
    }

    private static void Mostrar(Rect zona, Texture t, float alfa, Color tono)
    {
        float an = _iw, al = _ih, e = Math.Min(Math.Min(zona.width / an, zona.height / al), 2.2f);
        tono.a = alfa;
        var g = GUI.color;
        GUI.color = tono;
        GUI.DrawTexture(new Rect(zona.center.x - an * e / 2f, zona.center.y - al * e / 2f, an * e, al * e), t, ScaleMode.StretchToFill, true);
        GUI.color = g;
    }

    // la vitrina de las que se mueven: el dibujo corriendo y encima una plantilla con la sombra del arma (fuera del arma, el color del panel)
    private static RenderTexture _vistaRt;
    private static Texture2D _plantilla;
    private static int _plantillaDe;
    private static float _vistaMovida;

    private static void VistaMovil(Rect zona, int arma, Skin s, float alfa)
    {
        if (_plantilla == null || _plantillaDe != arma)
        {
            if (_plantilla != null)
                UnityEngine.Object.Destroy(_plantilla);
            var d = new byte[_icono.Length];
            float fr = .075f * 255f, fg = .082f * 255f, fb = .1f * 255f;
            for (int i = 0; i < d.Length; i += 4)
            {
                float a = _icono[i + 3] / 255f, k = Math.Min(1f, Forma_(i)), op = 1f - a * k, c = op > .001f ? (1f - a) / op : 0f;
                d[i] = (byte)(fr * c);
                d[i + 1] = (byte)(fg * c);
                d[i + 2] = (byte)(fb * c);
                d[i + 3] = (byte)(op * 255f);
            }
            _plantilla = Textura(_iw, _ih, d);
            _plantillaDe = arma;
        }
        if (_vistaRt == null || _vistaRt.width != _iw || _vistaRt.height != _ih)
        {
            if (_vistaRt != null)
            {
                _vistaRt.Release();
                UnityEngine.Object.Destroy(_vistaRt);
            }
            _vistaRt = new RenderTexture(_iw, _ih, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { hideFlags = HideFlags.DontUnloadUnusedAsset };
            _vistaRt.Create();
            _vistaMovida = 0f;
        }
        if (UnityEngine.Event.current.type == EventType.Repaint && Time.unscaledTime - _vistaMovida > .04f)
        {
            var m = Movimiento.De(s);
            m.Avanzar(true);
            _vistaMovida = Time.unscaledTime;
            var antes = RenderTexture.active;
            float an = _iw / 380f, al = _ih / 380f, luz = Mathf.Min(1f, .62f * m.Fuerza), rf = s.RepFondo / s.Repite;
            var todo = new Rect(0, 0, _iw, _ih);
            bool srgb = GL.sRGBWrite;
            RenderTexture.active = _vistaRt;
            GL.sRGBWrite = true;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, _iw, _ih, 0);
            try
            {
                Graphics.DrawTexture(todo, m.Fondo, new Rect(m.CorreFondo.x, m.CorreFondo.y, an * rf, al * rf), 0, 0, 0, 0, new Color(luz, luz, luz, .5f));
                Graphics.DrawTexture(todo, m.Capa, new Rect(m.CorreCapa.x, m.CorreCapa.y, an, al), 0, 0, 0, 0, new Color(.5f, .5f, .5f, .5f));
                Graphics.DrawTexture(todo, _plantilla, new Rect(0, 0, 1, 1), 0, 0, 0, 0, new Color(.5f, .5f, .5f, .5f));
            }
            finally
            {
                GL.PopMatrix();
                GL.sRGBWrite = srgb;
                RenderTexture.active = antes;
            }
        }
        Mostrar(zona, _vistaRt, alfa, Color.white);
    }

    private static Texture2D Textura(int w, int h, byte[] d)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { hideFlags = HideFlags.DontUnloadUnusedAsset };
        var a = new Il2CppStructArray<byte>(d);
        t.LoadRawTextureData(a);
        t.Apply(false, true);
        GC.KeepAlive(a);
        return t;
    }

    internal static void SoltarVista()
    {
        if (_vista != null)
            UnityEngine.Object.Destroy(_vista);
        _vista = null;
        _icono = null;
        _iconoDe = 0;
        if (_plantilla != null)
            UnityEngine.Object.Destroy(_plantilla);
        _plantilla = null;
        if (_vistaRt != null)
        {
            _vistaRt.Release();
            UnityEngine.Object.Destroy(_vistaRt);
        }
        _vistaRt = null;
        Movimiento.SoltarSobrantes();
    }

#if PRUEBA
    internal static string Info() =>
        $"vivas {_vivas.Count(v => v.Go != null)}: " + string.Join(" | ", _vivas.Where(v => v.Go != null).Select(v => $"{v.Arma} de {v.Dueno} skin {v.Puesta} partes {v.Partes}")) + $" · hechas {_hechas.Count} ({string.Join(",", _hechas.Select(h => h.Skin + ":" + h.Color.width))}) copias {_copias.Count}";
#endif
}

/// <summary>El único sitio por donde pasa toda arma que aparece en una mano, propia o ajena.</summary>
[HarmonyPatch(typeof(InventoryProps), "InitializeCallback")]
internal static class AlPonerEnLaMano
{
    private static void Finalizer(InventoryProps __instance, GameObject newObjectInstance, ItemInstance itemInstance)
    {
        try
        {
            if (newObjectInstance == null || itemInstance == null) return;
            ulong dueno = 0;
            if (LocalPlayer.Transform == null || !__instance.transform.IsChildOf(LocalPlayer.Transform.root))
            {
                var ent = __instance.GetComponentInParent<BoltEntity>();
                if (ent == null) return;
#if PRUEBA
                if (!ent.isAttached)
                    dueno = 77;
                else
#endif
                    if (!ent.isAttached)
                        return;
                    else
                        dueno = ent.networkId.PackedValue;
            }
            Skins.Aparecio(newObjectInstance, itemInstance._itemID, dueno);
        }
        catch (Exception ex) { RLog.Warning("[Skins] hand: " + ex.Message); }
    }
}

/// <summary>La sangre del juego vuelve a copiar los materiales cada vez que el arma se activa.</summary>
[HarmonyPatch(typeof(Sons.Items.BloodOnItem), "FindMaterials")]
internal static class AlRehacerMateriales
{
    private static void Postfix(Sons.Items.BloodOnItem __instance)
    {
        try
        {
            Skins.Cambio(__instance.transform);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Skins] materials: " + ex.Message);
        }
    }
}

[HarmonyPatch(typeof(Sons.Gameplay.ItemPlatingRendererUpdater), "SetPlatingFactor", new[] { typeof(float) })]
internal static class AlBanar
{
    private static void Postfix(Sons.Gameplay.ItemPlatingRendererUpdater __instance, float platingFactor)
    {
        try
        {
            Skins.Cambio(__instance.transform, platingFactor);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Skins] plating: " + ex.Message);
        }
    }
}

[HarmonyPatch(typeof(Sons.Weapon.WeaponMods), "ApplyMod")]
internal static class AlMontarAccesorio
{
    private static void Postfix(Sons.Weapon.WeaponMods __instance)
    {
        try
        {
            Skins.Cambio(__instance.transform);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Skins] attachment: " + ex.Message);
        }
    }
}

/// <summary>El SDK no tiene en cuenta que un paquete propio se pierda en internet: el juego recibiría un paquete vacío y daría error.</summary>
[HarmonyPatch(typeof(BoltConnection), "PacketLost", new[] { typeof(Packet) })]
internal static class PaquetePerdido
{
    private static bool Prefix(Packet packet) => packet != null;
}

/// <summary>Cada quien manda la lista de sus skins (unos 100 bytes) al cambiarla o al encontrarse; el anfitrión la reparte.</summary>
internal class Red : Packets.NetEvent
{
    internal static Red Evento;
    public override string Id => "ArmasAccesorios_Skins";
    private const byte Version = 1;
    private const int Tope = 60, Largo = 1 + 8 + 1 + 1 + Tope * 5;
    private readonly HashSet<uint> _conMod = new();
    private bool _anfitrion;       // quién tiene el mod
    private static float _prox;
    private static int _faltan;

    internal void Olvidar()
    {
        _conMod.Clear();
        _anfitrion = false;
        _faltan = 0;
    }

    /// <summary>Se repite un par de veces por si un paquete se pierde.</summary>
    internal static void Pendiente()
    {
        _faltan = 3;
        _prox = 0f;
    }

    private static bool _estaba;

    /// <summary>Una comparación por cuadro; lo demás, solo cuando toca mandar.</summary>
    internal void Paso()
    {
        float ya = Time.unscaledTime;
        if (ya < _prox) return;
        _prox = ya + 2f;
        bool red = BoltNetwork.isRunning && !BoltNetwork.IsSinglePlayer && LocalPlayer.Entity != null && LocalPlayer.Entity.isAttached;
        if (red && !_estaba) _faltan = 6;      // recién entramos: saludar
        _estaba = red;
        if (!red || _faltan <= 0) return;
        _faltan--;
        Mandar(LocalPlayer.Entity.networkId.PackedValue, Skins.Vistas, null, !_anfitrion);
        if (BoltNetwork.isClient && _anfitrion && _faltan > 2) _faltan = 2;
    }

    private void Mandar(ulong quien, Dictionary<int, byte> que, uint? menos, bool saludo)
    {
        if (BoltNetwork.isClient)
        {
            var p = NewPacket(Largo, GlobalTargets.OnlyServer);
            Escribir(p.Packet, quien, que, saludo);
            Send(p);
            return;
        }
        foreach (uint c in _conMod) if (c != menos) Uno(c, quien, que);
    }

    private void Uno(uint c, ulong quien, Dictionary<int, byte> que)
    {
        var p = NewPacket(Largo, c);
        Escribir(p.Packet, quien, que, false);
        Send(p);
    }

    private static void Escribir(UdpPacket p, ulong quien, Dictionary<int, byte> que, bool saludo)
    {
        p.WriteByte(Version);
        p.WriteULong(quien);
        p.WriteByte((byte)(saludo ? 1 : 0));
        int n = Math.Min(Tope, que.Count);
        p.WriteByte((byte)n);
        foreach (var kv in que)
        {
            if (n-- <= 0) break;
            p.WriteInt(kv.Key);
            p.WriteByte(kv.Value);
        }
    }

    public override void Read(UdpPacket p, BoltConnection de)
    {
        try
        {
            if (p.ReadByte() != Version) return;
            ulong quien = p.ReadULong();
            bool saludo = p.ReadByte() != 0;
            int n = Math.Min((int)p.ReadByte(), Tope);
            var d = new Dictionary<int, byte>();
            for (int i = 0; i < n; i++)
            {
                int id = p.ReadInt();
                d[id] = p.ReadByte();
            }
            if (LocalPlayer.Entity != null && quien == LocalPlayer.Entity.networkId.PackedValue) return;
            Recibir(quien, d);
            if (BoltNetwork.isClient)
            {
                _anfitrion = true;
                return;
            }
            if (de == null) return;
            uint c = de.ConnectionId;
            if (_conMod.Add(c) || saludo)
            {   // recién llega: se le cuenta lo mío y lo de los demás
                Uno(c, LocalPlayer.Entity.networkId.PackedValue, Skins.Vistas);
                foreach (var kv in Skins.Ajenas) if (kv.Key != quien) Uno(c, kv.Key, kv.Value);
            }
            Mandar(quien, d, c, false);
        }
        catch (Exception ex) { RLog.Warning("[Skins] net: " + ex.Message); }
    }

    internal static void Recibir(ulong quien, Dictionary<int, byte> d)
    {
        if (Skins.Ajenas.TryGetValue(quien, out var v)
            && v.Count == d.Count
            && v.All(k => d.TryGetValue(k.Key, out var x) && x == k.Value))
            return;
        Skins.Ajenas[quien] = d;
        Skins.Repintar(quien);
    }
#if PRUEBA
    internal void IdaYVuelta(ulong quien)
    {
        var p = NewPacket(Largo, 7u);
        Escribir(p.Packet, quien, Skins.Mias, false);
        if (p.Packet.Overflowing)
            RLog.Warning("[Skins] desbordado");
        var q = new UdpPacket(p.Packet.DuplicateData());
        q.ReadUShort();
        q.ReadByte();
        q.ReadUInt();
        q.ReadInt();
        Read(q, null);
    }
#endif
}

/// <summary>
/// ScopeWorks (si está instalado) dibuja el arma al final del cuadro con una lista de piezas que arma una sola vez. Si la capa de
/// luz nace después, por elegir la skin con el arma ya en la mano, no está en la lista y el arma la tapa. Aquí se le pide que
/// vuelva a mirar las piezas, solo cuando cambian. Sin ScopeWorks no hace nada.
/// </summary>
internal static class VistaScopeWorks
{
    private static int _version;
    private static System.Reflection.FieldInfo _pendiente;
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, System.Runtime.CompilerServices.StrongBox<int>> _vistas = new();
#if PRUEBA
    internal static bool Apagado;
    internal static int Veces;
#endif
    internal static void Cambio() => _version++;

    internal static void Iniciar(HarmonyLib.Harmony h)
    {
        try
        {
            var a = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "ScopeWorks");
            if (a == null)
                return;
            var t = AccessTools.GetTypesFromAssembly(a).FirstOrDefault(x => x.Name == "WeaponryOpticPresentation");
            if (t == null)
                return;
            var m = AccessTools.Method(t, "RefreshCore");
            _pendiente = AccessTools.Field(t, "_refreshPending");
            if (m == null || _pendiente == null)
                return;
            h.Patch(m, prefix: new HarmonyMethod(typeof(VistaScopeWorks), nameof(Antes)));
        }
        catch (Exception ex) { RLog.Warning("[Skins] ScopeWorks: " + ex.Message); }
    }

    private static void Antes(object __instance)
    {
        try
        {
            var v = _vistas.GetOrCreateValue(__instance);
            if (v.Value == _version) return;
            v.Value = _version;
#if PRUEBA
            if (Apagado) return;
            Veces++;
#endif
            _pendiente.SetValue(__instance, true);
        }
        catch { }
    }
}
