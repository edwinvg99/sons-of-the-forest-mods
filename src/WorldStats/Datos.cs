// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// De dónde sale cada dato. El anfitrión tiene los del mundo; cada jugador, los suyos: por eso se los mandan entre ellos (Red.cs).
using System;
using Math = System.Math;
using System.Collections.Generic;
using System.Linq;
using Bolt;
using RedLoader;
using Sons.Ai.Vail;
using Sons.Areas;
using Sons.Atmosphere;
using Sons.Environment;
using Sons.Gameplay.GameSetup;
using Sons.Items.Core;
using Sons.Multiplayer.Client;
using Sons.Save;
using TheForest.Utils;
using TheForest.World;
using UnityEngine;

using static Comun.Idioma;

namespace WorldStats;

internal sealed class Jugador
{
    public ulong Id;
    public string Nombre = "";
    public bool Yo, ConDatos;
    public float Llego;
    public Transform Cuerpo;
    public ushort Vida, VidaMax, Fuerza, Comidas, Fabricados, FavoritaVeces;
    public byte Energia, Comida, Agua, Descanso, SubeFuerza, Armadura, Lugar;
    public bool Frio, Enfermo;
    public int Favorita;
}

internal struct Muerte { public byte Tipo; public ushort Total, Hoy; }
internal struct Cuenta
{
    public byte Tipo;
    public ushort Total;
}     // en Sitios, Tipo es la letra (A = 1...) y suma 32 si es búnker

internal sealed class Mundo
{
    public bool Hay;
    public ushort Arboles, Aldeas, MejorDia, MejorDiaMuertes;
    public short UltimaVezHoras = -1;
    public byte Enojo, Armadura, PorDias, PorMuertes, PorArboles, PorAldeas;
    public byte Kelvin, Virginia;      // 0 no se sabe, 1 vivo, 2 muerto
    public byte Confianza = 2;
    public readonly List<Muerte> Muertes = new();
    public readonly List<Cuenta> Vivos = new(), Sitios = new();
    public byte AldeasVivas, AldeasTotal;
    public ushort EnAldeas;
}

internal static class Datos
{
    internal static readonly Mundo M = new();
    internal static readonly List<Jugador> Jugadores = new();

    internal static void Olvidar()
    {
        Jugadores.Clear();
        M.Hay = false;
        M.Muertes.Clear();
        M.Vivos.Clear();
        M.Sitios.Clear();
    }

    internal static bool Invitado
    {
        get
        {
#if PRUEBA
            if (Prueba.SoyInvitado) return true;
#endif
            return BoltNetwork.isRunning && BoltNetwork.isClient;
        }
    }

    internal static ulong MiId()
    {
        var e = LocalPlayer.Entity;
        return e != null && e.isAttached ? e.networkId.Packed : 0;
    }

    /// <summary>Con el panel abierto, una vez por segundo.</summary>
    internal static void Refrescar()
    {
        Intentar("jugadores", ActualizarJugadores);
        if (!Invitado) Intentar("mundo", LeerMundo);
        Intentar("cabecera", LeerCabecera);
    }

    private static readonly HashSet<string> _fallos = new();

    internal static void Intentar(string que, Action a)
    {
        try
        {
            a();
        }
        catch (Exception ex)
        {
            if (_fallos.Add(que))
                RLog.Warning($"[Stats] {que}: {ex}");
        }
    }

    // ------------------------------------------------------------ lo que cada PC ya sabe
    internal static string Titulo = "", Hora = "", Estacion = "", Clima = "", Temperatura = "", Modo = "", Dia = "";
    internal static bool DeDia;
    internal static readonly List<(string, string)> Ajustes = new();
    internal static int NumeroDia;

    private static void LeerCabecera()
    {
        var t = TimeOfDayHolder.GetTimeOfDay();
        NumeroDia = t.Days;
        Dia = T("Día ", "Day ") + t.Days;
        Hora = $"{t.Hours:00}:{t.Minutes:00}";
        DeDia = TimeOfDayHolder.IsDay();
        var s = SeasonsManager.Instance;
        if (s != null)
            Estacion = SeasonsManager.ActiveSeason switch { SeasonsManager.Season.Spring => T("Primavera", "Spring"), SeasonsManager.Season.Summer => T("Verano", "Summer"), SeasonsManager.Season.Fall => T("Otoño", "Fall"), _ => T("Invierno", "Winter") };
        EstacionFija = s != null && s._seasonIsLocked;
        FaltaEstacion = s != null ? DiasQueFaltan(s, t) : -1;
        var w = WeatherSystem.Instance;
        if (w != null)
            Clima = w.IsSnowing ? T("Nevando", "Snowing")
            : !w.IsRaining ? T("Sin lluvia", "No rain")
            : w.CurrentRainType switch { WeatherSystem.RainType.Light => T("Llovizna", "Light rain"), WeatherSystem.RainType.Heavy => T("Aguacero", "Heavy rain"), _ => T("Lloviendo", "Raining") };
        Temperatura = Grados(TemperatureManager.Instance.GetAmbientTemperature(LocalPlayer.Transform.position, false));
        var m = GameSetupManager.GetMode(Mode.Normal);
        Modo = m switch { Mode.Normal => T("Normal", "Normal"), Mode.Hard => T("Difícil", "Hard"), Mode.HardSurvival => T("Supervivencia difícil", "Hard Survival"), Mode.Peaceful => T("Pacífico", "Peaceful"), Mode.Creative => T("Creativo", "Creative"), _ => T("Personalizada", "Custom") };
        Ajustes.Clear();
        if (!GameSetupManager.GetSetting(GameSetupManager.VailEnemySpawnKey, true))
            Ajustes.Add((T("Enemigos", "Enemies"), T("No hay", "None")));
        else
        {
            Ajustes.Add((T("Vida de los enemigos", "Enemy health"), Nivel(GameSetupManager.VailEnemyHealthKey, T("Baja", "Low"), T("Alta", "High"))));
            Ajustes.Add((T("Daño de los enemigos", "Enemy damage"), Nivel(GameSetupManager.VailEnemyDamageKey, T("Bajo", "Low"), T("Alto", "High"))));
            Ajustes.Add((T("Agresividad", "Enemy aggression"), Nivel(GameSetupManager.VailEnemyAggressionKey, T("Baja", "Low"), T("Alta", "High"))));
        }
        string dia = GameSetupManager.GetSetting(GameSetupManager.DayLengthKey, "Default").ToLowerInvariant();
        Ajustes.Add((T("Duración del día", "Day length"), dia switch { "short" => T("Corto", "Short"), "long" => T("Largo", "Long"), "realistic" => T("Tiempo real", "Realistic"), _ => T("Normal", "Normal") }));
    }

    private static string Grados(float c) =>
        (Comun.Idioma.Chino
        ? $"{Mathf.RoundToInt(c)} °C / {Mathf.RoundToInt(c * 1.8f + 32f)} °F"
        : T($"{Mathf.RoundToInt(c)} °C", $"{Mathf.RoundToInt(c)} °C / {Mathf.RoundToInt(c * 1.8f + 32f)} °F"));

    internal static int FaltaEstacion = -1;
    internal static bool EstacionFija;
    internal static string CuentaEstacion = "";

    /// <summary>Días que le quedan a la estación; -1 si la cuenta no coincide con la estación que tiene puesta el juego.</summary>
    private static int DiasQueFaltan(SeasonsManager s, TimeOfDay t)
    {
        float a = 0, b = 0, c = 0, d = 0;
        s.GetSeasonDurations(out a, out b, out c, out d);
        float total = a + b + c + d;
        if (total <= 0f)
            return -1;
        float x = Mathf.Repeat(t.Days + s._startingDaysOffset, total);
        var dur = new[] { a, b, c, d };
        int i = 0;
        while (i < 3 && x >= dur[i])
            x -= dur[i++];
        CuentaEstacion = $"{a} {b} {c} {d} desfase {s._startingDaysOffset} ({s.GetStartingDayOffset()}) fija {s._seasonIsLocked} -> {i}, activa {(int)SeasonsManager.ActiveSeason}, van {x:F2}";
        return i == (int)SeasonsManager.ActiveSeason && !s._seasonIsLocked
            ? Mathf.Max(1, Mathf.CeilToInt(dur[i] - x))
            : -1;
    }

    private static string Nivel(string k, string bajo, string alto) =>
        GameSetupManager.GetSetting(k, "Normal").ToLowerInvariant() switch { "low" => bajo, "high" => alto, _ => T("Normal", "Normal") };

    // ------------------------------------------------------------ mundo (solo el anfitrión)
    internal static void LeerMundo()
    {
        var w = VailWorldSimulation._instance;
        if (w == null) return;
        M.Vivos.Clear();
        M.Muertes.Clear();
        var porDia = new Dictionary<int, int>();
        int hoy = TimeOfDayHolder.GetTimeOfDay().Days;
        foreach (var par in w._actorTypeStats)
        {
            var k = par.Value;
            if (k != null && k.worldCount > 0 && Clase((byte)par.Key) > 0)
                M.Vivos.Add(new Cuenta { Tipo = (byte)par.Key, Total = (ushort)Math.Min(k.worldCount, 65535) });
            if (k == null || k.playerKilledCount <= 0) continue;
            int deHoy = 0;
            if (k.playerKilledByDay != null)
                foreach (var d in k.playerKilledByDay)
                {
                    porDia[d.Key] = porDia.GetValueOrDefault(d.Key) + d.Value;
                    if (d.Key == hoy)
                        deHoy = d.Value;
                }
            M.Muertes.Add(new Muerte { Tipo = (byte)par.Key, Total = (ushort)Math.Min(k.playerKilledCount, 65535), Hoy = (ushort)deHoy });
        }
        M.Vivos.Sort((a, b) => b.Total.CompareTo(a.Total));
        LeerSitios(w);
        M.Muertes.Sort((a, b) => b.Total.CompareTo(a.Total));
        M.MejorDia = M.MejorDiaMuertes = 0;
        foreach (var d in porDia)
            if (d.Value > M.MejorDiaMuertes)
            {
                M.MejorDia = (ushort)d.Key;
                M.MejorDiaMuertes = (ushort)d.Value;
            }
        var p = w._playerWorldStats;
        int arboles = p?.CutTrees ?? 0, aldeas = p?.SeenInVillageCount ?? 0;
        M.Arboles = (ushort)arboles;
        M.Aldeas = (ushort)aldeas;
        float vistoEn = p?.LastSightedTimeHours ?? 0f, ahora = TimeOfDayHolder.GetTimeOfDay().ToHours(true, false);
        M.UltimaVezHoras = vistoEn > 0f && ahora >= vistoEn ? (short)Mathf.Min(ahora - vistoEn, 30000f) : (short)-1;
        // la misma cuenta del juego: días/30 + muertes/20 + árboles/200 + aldeas/50
        static byte B(float x) => (byte)Mathf.RoundToInt(Mathf.Clamp01(x) * 100f);
        M.PorDias = B(Mathf.Max(0, hoy - 2) / 30f);
        M.PorMuertes = B(w.GetCannibalsKilledByPlayerCount() / 20f);
        M.PorArboles = B(arboles / 200f);
        M.PorAldeas = B(aldeas / 50f);
        M.Enojo = B(w.GetCannibalAngerLevel());
        M.Armadura = B(w.GetCannibalArmorLevel());
        M.Kelvin = Vivo(w.FindRobbyActor(), GameState.IsRobbyDead());
        var v = w.FindVirginiaActor();
        M.Virginia = Vivo(v, GameState.IsVirginiaDead());
        M.Confianza = (byte)(2 + (v == null ? 0 : Mathf.Clamp(v.GetPlayerSentimentLevel(), -2, 2)));
        M.Hay = true;
    }

    /// <summary>Cuántos quedan en cada cueva y búnker, y cuántas aldeas siguen habitadas (lo mismo que cuenta la pantalla F8 del juego).</summary>
    private static void LeerSitios(VailWorldSimulation w)
    {
        M.Sitios.Clear();
        int hay = 0, total = 0, gente = 0;
        var l = w._vailZoneBases;
        if (l == null) return;
        for (int i = 0; i < l.Count; i++)
        {
            var z = l[i];
            string n = z == null ? null : z.DisplayName();
            if (string.IsNullOrEmpty(n))
                continue;
            int p = Math.Clamp(z.GetPopulation(), 0, 65535);
            if (n.StartsWith("Village", StringComparison.Ordinal))
            {
                total++;
                gente += p;
                if (p > 0) hay++;
                continue;
            }
            int bunker = n.StartsWith("Bunker", StringComparison.Ordinal) ? 32
                : n.StartsWith("Cave", StringComparison.Ordinal) ? 0
                : -1;
            if (bunker < 0)
                continue;
            int letra = (n.Length > bunker / 16 + 4 ? n[bunker / 16 + 4] : ' ') - 'A' + 1;
            if (letra is >= 1 and <= 26)
                M.Sitios.Add(new Cuenta { Tipo = (byte)(bunker + letra), Total = (ushort)p });
        }
        M.Sitios.Sort((a, b) => (a.Tipo == 5 ? 99 : a.Tipo).CompareTo(b.Tipo == 5 ? 99 : b.Tipo));
        M.AldeasVivas = (byte)Math.Min(hay, 255);
        M.AldeasTotal = (byte)Math.Min(total, 255);
        M.EnAldeas = (ushort)Math.Min(gente, 65535);
    }

    internal static string Sitio(byte t) =>
        t switch { 5 => T("Búnker de lujo", "Luxury Bunker"), 33 => T("Búnker A, mantenimiento", "Bunker A, maintenance"), 34 => T("Búnker B, mantenimiento", "Bunker B, maintenance"), 35 => T("Búnker C, mantenimiento", "Bunker C, maintenance"), 36 => T("Búnker de entretenimiento", "Entertainment Bunker"), 37 => T("Búnker de comida", "Food Bunker"), 38 => T("Búnker residencial", "Residential Bunker"), > 32 => T("Búnker ", "Bunker ") + (char)('A' + t - 33), _ => T("Cueva ", "Cave ") + (char)('A' + t - 1) };
    private static byte Vivo(WorldSimActor a, bool muerto) =>
        a == null ? (byte)(muerto ? 2 : 0) : a.IsDead() ? (byte)2 : (byte)1;

    // ------------------------------------------------------------ jugadores
    private static void ActualizarJugadores()
    {
        ulong mio = MiId();
        var yo = Jugadores.FirstOrDefault(j => j.Yo);
        if (yo == null)
        {
            yo = new Jugador { Yo = true };
            Jugadores.Insert(0, yo);
        }
        yo.Id = mio;
        yo.Cuerpo = LocalPlayer.Transform;
        string n = null;
        try
        {
            n = LocalPlayer.Entity != null && LocalPlayer.Entity.isAttached
            ? LocalPlayer.Entity.GetState<IPlayerState>()?.name
            : null;
        }
        catch { }
        yo.Nombre = string.IsNullOrWhiteSpace(n) ? "" : n;
        LeerMio(yo);
        var quedan = new HashSet<ulong> { mio };
        var todos = BoltNetwork.isRunning ? PlayerTracker.Instance?.AllPlayerEntities : null;      // la lista del propio juego: buscar objetos en la escena tardaba 77 ms
        if (todos != null)
            for (int i = 0; i < todos.Count; i++)
            {
                var e = todos[i];
                if (e == null || !e.isAttached || e.isOwner)
                    continue;
                ulong id = e.networkId.Packed;
                quedan.Add(id);
                var j = Jugadores.FirstOrDefault(x => !x.Yo && x.Id == id);
                if (j == null)
                {
                    j = new Jugador { Id = id };
                    Jugadores.Add(j);
                }
                j.Cuerpo = e.transform;
                try
                {
                    string s = e.GetState<IPlayerState>()?.name;
                    if (!string.IsNullOrWhiteSpace(s))
                        j.Nombre = s;
                }
                catch { }
            }
#if PRUEBA
        foreach (var f in Prueba.Conexiones.Values) quedan.Add(f);
#endif
        Jugadores.RemoveAll(j => !j.Yo && !quedan.Contains(j.Id));
    }

    private static float _proxCuentas;
    private static ushort _comidas, _fabricados, _favVeces;
    private static int _favorita;

    internal static void LeerMio(Jugador j)
    {
        var v = LocalPlayer.Vitals;
        if (v == null) return;
        static byte P(float f) => (byte)Mathf.RoundToInt(Mathf.Clamp01(f) * 100f);
        j.Vida = (ushort)Mathf.Max(0f, Mathf.Ceil(v.GetHealth()));
        j.VidaMax = (ushort)Mathf.Max(1f, v.GetMaxHealth());
        j.Energia = P(v.GetStaminaFactor());
        j.Comida = P(v.GetFullnessFactor());
        j.Agua = P(v.GetHydrationFactor());
        j.Descanso = P(v.GetRestFactor());
        j.Fuerza = (ushort)Mathf.Max(0, v.CurrentStrengthLevel);
        j.SubeFuerza = P(v._requiredCurrentStrengthPerLevel > 0f
        ? v._currentStrength / v._requiredCurrentStrengthPerLevel
        : 0f);
        j.Frio = v.IsCold;
        j.Enfermo = v.IsSick;
        j.Lugar = MiLugar();
        j.Armadura = MiArmadura();
        if (Time.unscaledTime > _proxCuentas)
        {
            _proxCuentas = Time.unscaledTime + 5f;
            Contar();
        }
        j.Comidas = _comidas;
        j.Fabricados = _fabricados;
        j.Favorita = _favorita;
        j.FavoritaVeces = _favVeces;
        j.ConDatos = true;
        j.Llego = Time.unscaledTime;
    }

    // El juego anota cuántas veces has consumido y fabricado cada cosa ("consumed.00000453" = 3).
    private static void Contar()
    {
        var lista = Sons.Player.PlayerState._instance?._data?._entries;
        if (lista == null) return;
        string pc = Sons.Player.PlayerState.ConsumedKeyPrefix, pf = Sons.Player.PlayerState.CraftedKeyPrefix;
        int c = 0, f = 0, mejor = 0, cual = 0;
        for (int i = 0; i < lista.Count; i++)
        {
            var e = lista[i];
            string n = e?.Name;
            if (n == null) continue;
            if (n.StartsWith(pc, StringComparison.Ordinal))
            {
                int k = e.IntValue;
                c += k;
                if (k > mejor && int.TryParse(n.AsSpan(pc.Length).TrimStart('.'), out int id))
                {
                    mejor = k;
                    cual = id;
                }
            }
            else if (n.StartsWith(pf, StringComparison.Ordinal)) f += e.IntValue;
        }
        _comidas = (ushort)Math.Min(c, 65535);
        _fabricados = (ushort)Math.Min(f, 65535);
        _favorita = cual;
        _favVeces = (ushort)Math.Min(mejor, 65535);
    }

    private static byte MiArmadura()
    {
        var a = LocalPlayer.Stats != null ? LocalPlayer.Stats.ArmourSystem : null;
        var l = a?._armourSlotData;
        if (l == null)
            return 0;
        int n = 0;
        for (int i = 0; i < l.Count; i++)
            if (l[i] != null && l[i].ArmourPiece != null && l[i].RemainingArmourpoints > 0f)
                n++;
        return (byte)n;
    }

    // ------------------------------------------------------------ dónde está
    private static byte MiLugar()
    {
        if (LocalPlayer.IsInGolfCart) return 30;
        if (LocalPlayer.IsGliding) return 31;
        int m = (int)CaveEntranceManager.CurrentAreaMask;
        if ((m & (int)AreaMask.AllCaves) != 0)
            return (AreaMask)(m & (int)AreaMask.AllCaves) switch { AreaMask.CaveA => 2, AreaMask.CaveB => 3, AreaMask.CaveC => 4, AreaMask.CaveD => 5, AreaMask.CaveF => 7, AreaMask.CaveG => 8, AreaMask.CaveH => 9, _ => 1 };
        if ((m & (int)AreaMask.AllBunkers) != 0)
            return (AreaMask)(m & (int)AreaMask.AllBunkers) switch { AreaMask.BunkerA => 11, AreaMask.BunkerB => 12, AreaMask.BunkerC => 13, AreaMask.BunkerD => 14, AreaMask.BunkerE => 15, AreaMask.BunkerF => 16, AreaMask.BunkerG => 17, _ => 10 };
        if (LocalPlayer.IsInCaves) return 1;
        return LocalPlayer.IsUnderwater ? (byte)32 : LocalPlayer.InWater ? (byte)33 : (byte)0;
    }

    internal static string Lugar(byte l) => l switch
    {
        0 => T("En la superficie", "On the surface"),
        1 => T("En una cueva", "In a cave"),
        >= 2 and <= 9 => T("En la cueva ", "In Cave ") + (char)('A' + l - 2),
        10 => T("En un búnker", "In a bunker"),
        >= 11 and <= 13 => T("En el búnker ", "In Bunker ") + (char)('A' + l - 11),
        >= 14 and <= 17 => T("En el ", "In the ") + SitioCorto(l),
        30 => T("En el carrito de golf", "In the golf cart"),
        31 => T("Planeando", "Gliding"),
        32 => T("Bajo el agua", "Underwater"),
        33 => T("En el agua", "In the water"),
        _ => ""
    };

    private static string SitioCorto(byte l)
    {
        string s = Sitio((byte)(l == 17 ? 5 : l + 22));
        return Espanol ? char.ToLowerInvariant(s[0]) + s.Substring(1) : s;
    }

    // ------------------------------------------------------------ nombres
    private static readonly Dictionary<int, string> _objetos = new();
    internal static void OtraVezNombres() =>
    _objetos.Clear();      // pudieron cambiar el idioma

    internal static string Objeto(int id)
    {
        if (id <= 0) return "";
        if (_objetos.TryGetValue(id, out var s)) return s;
        try { s = ItemDatabaseManager.ItemById(id)?.UiData?.GetTitleLocalized(); } catch { }
        return _objetos[id] = string.IsNullOrWhiteSpace(s) ? "" : s.Trim();
    }

    /// <summary>1 caníbal, 2 mutante, 3 animal, 0 otro.</summary>
    internal static int Clase(byte tipo) =>
        (int)VailTypes.GetActorClass((VailActorTypeId)tipo) is var c && c is >= 1 and <= 3 ? c : 0;

    internal static string Nombre(byte tipo) => (VailActorTypeId)tipo switch
    {
        VailActorTypeId.Rabbit => T("Conejo", "Rabbit"),
        VailActorTypeId.Squirrel => T("Ardilla", "Squirrel"),
        VailActorTypeId.Turtle => T("Tortuga marina", "Sea turtle"),
        VailActorTypeId.Shark => T("Tiburón", "Shark"),
        VailActorTypeId.Seagull => T("Gaviota", "Seagull"),
        VailActorTypeId.Eagle => T("Águila", "Eagle"),
        VailActorTypeId.Duck => T("Pato", "Duck"),
        VailActorTypeId.Moose => T("Alce", "Moose"),
        VailActorTypeId.Salmon => T("Salmón", "Salmon"),
        VailActorTypeId.Bat => T("Murciélago", "Bat"),
        VailActorTypeId.Deer => T("Ciervo", "Deer"),
        VailActorTypeId.Bluebird => T("Azulejo", "Bluebird"),
        VailActorTypeId.Hummingbird => T("Colibrí", "Hummingbird"),
        VailActorTypeId.KillerWhale => "Orca",
        VailActorTypeId.LandTurtle => T("Tortuga de tierra", "Land turtle"),
        VailActorTypeId.Raccoon => T("Mapache", "Raccoon"),
        VailActorTypeId.Skunk => T("Zorrillo", "Skunk"),
        VailActorTypeId.MuddyMale => T("Embarrado", "Muddy male"),
        VailActorTypeId.MuddyFemale => T("Embarrada", "Muddy female"),
        VailActorTypeId.HeavyMale => T("Grandote", "Heavy male"),
        VailActorTypeId.FatMale => T("Gordo", "Fat male"),
        VailActorTypeId.FatFemale => T("Gorda", "Fat female"),
        VailActorTypeId.PaintedMale => T("Pintado", "Painted male"),
        VailActorTypeId.PaintedFemale => T("Pintada", "Painted female"),
        VailActorTypeId.GoldMask => T("Máscara dorada", "Gold mask"),
        VailActorTypeId.FacelessMale => T("Sin rostro", "Faceless"),
        VailActorTypeId.Fingers => T("Dedos (Fingers)", "Fingers"),
        VailActorTypeId.Baby => T("Bebé mutante", "Mutant baby"),
        VailActorTypeId.Twins => T("Gemelas (Twins)", "Twins"),
        VailActorTypeId.MrPuffy => T("Señor Puffy", "Mr. Puffy"),
        VailActorTypeId.MissPuffy => T("Señora Puffy", "Miss Puffy"),
        VailActorTypeId.Demon => T("Demonio", "Demon"),
        VailActorTypeId.DemonBoss => T("Jefe demonio", "Demon boss"),
        VailActorTypeId.PuffyBossMale => T("Jefe Puffy", "Puffy boss (male)"),
        VailActorTypeId.PuffyBossFemale => T("Jefa Puffy", "Puffy boss (female)"),
        VailActorTypeId.BossMutant => T("Jefe final", "Final boss"),
        VailActorTypeId.CreepyVirginia => T("Virginia mutante", "Creepy Virginia"),
        VailActorTypeId.John2 => "John",
        _ => ((VailActorTypeId)tipo).ToString()
    };
}
