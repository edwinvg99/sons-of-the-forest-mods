// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Lo del propio jugador: de qué cayó, la protección y la energía al revivir, y cuánta agua y comida le quedan.
using System;
using HarmonyLib;
using RedLoader;
using Sons.Ai.Vail;
using Sons.Gameplay.GameSetup;
using Sons.Player.Stats;
using TheForest.Utils;
using UnityEngine;

namespace RescueAlert;

public enum Causa : byte { Desconocida, Sed, Hambre, SedYHambre, Canibal, Mutante, Animal, Jugador, Caida, Fuego, Explosion, Ahogo, Veneno, Golpe }

internal static class Yo
{
    // Lo que hace falta: 0 bien, 1 bajo, 2 crítico, 3 en cero (el juego ya le está quitando vida).
    internal static int Sed, Hambre;
    internal static float Agua = 1f, Comida = 1f;
    internal static float Quedan = -1f;                  // segundos de vida que quedan por hambre o sed (-1: no se sabe)
    internal static bool Caido;
    internal static Causa DeQue;
    internal static float CaidoEn;
    private static float _proteger = -1f;
    private static bool _levantandose;

    internal static bool Protegido => _levantandose || Time.time < _proteger;
    internal static float ProteccionQueda => _levantandose ? Config.Proteccion.Value : _proteger - Time.time;

    internal static void Olvidar()
    {
        Sed = Hambre = 0;
        Agua = Comida = 1f;
        Quedan = -1f;
        Caido = _levantandose = false;
        _proteger = -1f;
        _faltaListo = false;
        _ritmo = 0f;
        _marcaT = -1f;
        _causaEn = _golpeEn = -99f;
        _mandado = 0;
    }

    // ------------------------------------------------------------ cada cuadro: solo mira en qué estado está
    private static float _levantaEn;
    private static bool _faltaListo, _vioCurando;

    internal static void Paso()
    {
        if (!Caido && !_faltaListo) return;
        var s = LocalPlayer.Stats;
        var v = s?._vitals;
        if (v == null) return;
        bool vivo = s._dyingState == PlayerStats.DyingState.Alive;
        float t = Time.time;
        if (!vivo && !_faltaListo) return;
        if (!_faltaListo)
        {
            if (t - CaidoEn > 1f && !v._hasDied) EmpiezaALevantarse();
            return;
        }
        // El juego tarda unos segundos en ponerlo de pie: los 2 segundos cuentan desde que ya se puede mover.
        // Si nadie lo revivió, el juego lo despierta atado en un campamento: ahí no hay prisa, lo que cuenta es quedar suelto.
        if (vivo && LocalPlayer.CurrentView == TheForest.Items.Inventory.PlayerInventory.PlayerViews.Death)
        {
            if (!Atado)
            {
                Atado = true;
                _atadoEn = t;
            }
            _levantandose = false;
            _levantaEn = t;
            return;
        }
        if (s._healing)
        {
            _vioCurando = true;
            if (t - _levantaEn < 20f) return;
        }
        if (((_vioCurando || t - _levantaEn > 1.5f) && LocalPlayer.IsInWorld) || t - _levantaEn > 20f) Listo(s);
    }

    /// <summary>Lo revivieron (o reaparece): empieza a levantarse.</summary>
    internal static void EmpiezaALevantarse()
    {
        _levantandose = Config.Proteccion.Value > 0f;
        _levantaEn = Time.time;
        _faltaListo = true;
        _vioCurando = false;
        Atado = false;
    }

    /// <summary>Despertó atado en un campamento: el cartel de la causa se queda unos segundos y se quita.</summary>
    internal static bool Atado;
    private static float _atadoEn;
    internal static bool VerCausa => Caido && (!Atado || Time.time - _atadoEn < 8f);

    private static void Listo(PlayerStats s)
    {
        _faltaListo = false;
        _levantandose = false;
        Caido = false;
        Atado = false;
        if (Config.Proteccion.Value > 0f) { _proteger = Time.time + Config.Proteccion.Value; }
        var v = s._vitals;
        if (v == null) return;
        // El juego levanta a quien cayó de sed o hambre todavía en cero: volvería a caer enseguida.
        float algo = Config.Reponer.Value;
        if (algo > 0f && DeQue is Causa.Sed or Causa.Hambre or Causa.SedYHambre)
        {
            if (v.GetHydration() < algo)
                v.SetHydration(algo);
            if (v.GetFullness() < algo)
                v.SetFullness(algo);
        }
        float min = v.Stamina._max * Config.Energia.Value / 100f;
        if (min > 0f && v.GetStamina() < min)
            v.SetStamina(min);
#if PRUEBA
        RLog.Msg($"[R] listo: energía {v.GetStamina():F1} tope {v.GetVitality():F1} vida {v.GetHealth():F1} protegido {ProteccionQueda:F2} s");
#endif
    }

    // ------------------------------------------------------------ cuatro veces por segundo: agua y comida
    private static float _ritmo, _marcaT = -1f, _marcaV, _repetir;
    private static bool _tiempoMandado;
    private static int _mandado;
    private static float _mandadoEn;
    internal static bool QuitaVida;       // el ajuste del mundo: ¿el hambre y la sed hacen daño?
    private static float _proxAjuste;

    internal static void Revisar()
    {
        var s = LocalPlayer.Stats;
        var v = s?._vitals;
        if (v == null) return;
        if (Time.unscaledTime > _proxAjuste)
        {
            _proxAjuste = Time.unscaledTime + 5f;
            try
            {
                QuitaVida = GameSetupManager.GetPlayerStatsDamageSetting()._intValue != 0;
            }
            catch
            {
                QuitaVida = true;
            }
        }
        Agua = Parte(v.Hydration);
        Comida = Parte(v.Fullness);
        int sed = Nivel(Agua, v.IsDehydrated, Sed), hambre = Nivel(Comida, v.IsStarving, Hambre);
        if (s._dyingState != PlayerStats.DyingState.Alive || Caido)
        {
            Mandar(s);
            return;
        }

        if (Config.Necesidades.Value)
        {
            if (sed > Sed && sed >= 2) Avisar(true, sed);
            if (hambre > Hambre && hambre >= 2) Avisar(false, hambre);
            if ((sed == 3 || hambre == 3) && Time.time > _repetir) Avisar(sed == 3, 3);
        }
        Sed = sed;
        Hambre = hambre;
        Quedan = sed == 3 || hambre == 3 ? CuantoQueda(s, v, sed == 3, hambre == 3) : -1f;
        if (sed < 3 && hambre < 3)
            _marcaT = -1f;
        Mandar(s);
    }

    private static float Parte(Sons.StatSystem.Stat x) =>
        x == null || x._max <= x._min
        ? 1f
        : Mathf.Clamp01((x._currentValue - x._min) / (x._max - x._min));

    // Para bajar de nivel tiene que mejorar un poco más: así no parpadea en el borde.
    private static int Nivel(float parte, bool cero, int antes)
    {
        float u = Config.Umbral.Value / 100f, c = u * 0.4f;
        if (cero)
            return 3;
        if (parte < c + (antes >= 2 ? 0.02f : 0f))
            return 2;
        return parte < u + (antes >= 1 ? 0.02f : 0f) ? 1 : 0;
    }

    private static void Avisar(bool sed, int nivel)
    {
        _repetir = Time.time + 30f;
        string t = nivel == 3 && QuitaVida
            ? sed ? T("¡TE ESTÁS MURIENDO DE SED! Toma agua ya", "YOU ARE DYING OF THIRST! Drink now") : T("¡TE ESTÁS MURIENDO DE HAMBRE! Come algo ya", "YOU ARE STARVING TO DEATH! Eat now")
            : sed ? T("Te queda muy poca agua: bebe pronto", "You are almost out of water: drink soon") : T("Te queda muy poca comida: come pronto", "You are almost out of food: eat soon");
        Dibujo.Cartel(t, nivel == 3 ? Dibujo.Rojo : Dibujo.Ambar, 5f);
    }

    /// <summary>El juego quita vida cada cierto tiempo del mundo; se mide a qué ritmo corre ese reloj y se calcula lo que falta.</summary>
    private static float CuantoQueda(PlayerStats s, Vitals v, bool sed, bool hambre)
    {
        if (!QuitaVida) return -1f;
        float falta = s._timeUntilNextStatDamageTick, t = Time.time;
        if (_marcaT > 0f && falta < _marcaV && t > _marcaT)
        {
            float r = (_marcaV - falta) / (t - _marcaT);
            _ritmo = _ritmo <= 0f ? r : Mathf.Lerp(_ritmo, r, 0.2f);
        }
        _marcaT = t;
        _marcaV = falta;
        if (_ritmo <= 0f) return -1f;
        float golpe = ((sed ? s._dehydrationDamagePerTick : 0f) + (hambre ? s._starvationDamagePerTick : 0f)) * (_duro ? s._hardSettingStatsDamageMultiplier : 1f);
        if (golpe <= 0f)
            return -1f;
        return (Mathf.Max(0f, falta) + (Mathf.Ceil(v.GetHealth() / golpe) - 1f) * s._gameSecondsBetweenStatDamageTicks) / _ritmo;
    }

    private static bool _duro
    {
        get
        {
            try
            {
                return GameSetupManager.GetPlayerStatsDamageSetting()._intValue == 2;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>Entró alguien con el mod: que sepa cómo estoy.</summary>
    internal static void Repetir()
    {
        _mandado = 0;
        if (LocalPlayer.Stats != null && Caido)
        {
            Red.Mandar(Red.Cayo, (byte)DeQue, 0);
            _tiempoMandado = false;
        }
    }

    // A los demás solo se les manda cuando cambia algo que les importa (y un repaso de vez en cuando, por si alguien entró tarde).
    private static void Mandar(PlayerStats s)
    {
        if (!Red.HayQuienEscuche) return;
        if (s._dyingState == PlayerStats.DyingState.Dying && !_tiempoMandado)
        {
            var r = s._mpRespawnTimerGui;
            if (r == null || r._startTime <= 0f) return;
            _tiempoMandado = true;
            Red.Mandar(Red.Tiempo, (byte)Mathf.Clamp(r._autoRespawnTimer - (Time.time - r._startTime), 0f, 255f), 0);
            return;
        }
        bool caido = Caido || s._dyingState != PlayerStats.DyingState.Alive;
        int que = caido ? 0 : (Sed >= 2 ? Sed : 0) * 4 + (Hambre >= 2 ? Hambre : 0);
        if (que == _mandado && (que == 0 || Time.time - _mandadoEn < 30f)) return;
        _mandado = que;
        _mandadoEn = Time.time;
        Red.Mandar(Red.Falta, (byte)(que / 4), (byte)(que % 4));
    }

    // ------------------------------------------------------------ de qué cayó
    private static Causa _causa, _contexto;
    private static float _causaEn = -99f, _golpeEn = -99f;
    private static int _contextoCuadro = -1;

    internal static void Contexto(Causa c)
    {
        _contexto = c;
        _contextoCuadro = Time.frameCount;
    }

    internal static void Golpe(Vector3 desde, bool explosion)
    {
        _golpeEn = Time.time;
        _causaEn = Time.time;
        if (_contextoCuadro == Time.frameCount)
        {
            _causa = _contexto;
            return;
        }
        _causa = explosion ? Causa.Explosion : QuienFue(desde);
    }

    /// <summary>Daño que no viene de un golpe: el hambre y la sed.</summary>
    internal static void Perdida()
    {
        if (_contextoCuadro == Time.frameCount)
        {
            _causa = _contexto;
            _causaEn = Time.time;
            return;
        }
        if (_golpeEn == Time.time) return;
        var v = LocalPlayer.Stats?._vitals;
        if (v == null)
            return;
        bool sed = v.IsDehydrated, hambre = v.IsStarving;
        if (!sed && !hambre)
            return;
        _causa = sed && hambre ? Causa.SedYHambre : sed ? Causa.Sed : Causa.Hambre;
        _causaEn = Time.time;
    }

    private static Causa QuienFue(Vector3 desde)
    {
        var yo = LocalPlayer.Transform.position;
        if (desde.sqrMagnitude < 0.01f || (desde - yo).sqrMagnitude > 200f * 200f)
            desde = yo;
        var lista = VailActorManager._instance?._activeActors;
        VailActor cual = null;
        float mejor = 7f * 7f;
        if (lista != null) for (int i = 0; i < lista.Count; i++)
        {
            var a = lista[i];
            if (a == null || a._isDead || a.TypeId is VailActorTypeId.Robby or VailActorTypeId.Virginia)
                continue;
            float d = (a.transform.position - desde).sqrMagnitude;
            if (a.ClassId == VailActorClassId.Animal)
                d *= 4f;
            if (d < mejor)
            {
                mejor = d;
                cual = a;
            }
        }
        if (Otros.HayAlguienEn(desde, 2.5f) && mejor > 2.5f * 2.5f) return Causa.Jugador;
        if (cual == null) return Causa.Golpe;
        return cual.ClassId switch { VailActorClassId.Cannibal => Causa.Canibal, VailActorClassId.Creepy => Causa.Mutante, VailActorClassId.Animal => Causa.Animal, _ => Causa.Mutante };
    }

    internal static void Cae(DeathType tipo)
    {
        if (Caido) return;
        DeQue = tipo switch
        {
            DeathType.Drowning => Causa.Ahogo,
            DeathType.Burning => Causa.Fuego,
            DeathType.Explosion => Causa.Explosion,
            DeathType.Falling => Causa.Caida,
            DeathType.Shark => Causa.Animal,
            DeathType.Mutant or DeathType.Creepy => Causa.Mutante,
            DeathType.Player => Causa.Jugador,
            _ => Time.time - _causaEn < 1.5f ? _causa : Causa.Desconocida
        };
        Caido = true;
        CaidoEn = Time.time;
        _tiempoMandado = false;
        _proteger = -1f;
        _levantandose = false;
        _faltaListo = false;
        Quedan = -1f;
        RLog.Msg("[Rescue] You went down: " + DeQue + ".");
        Red.Mandar(Red.Cayo, (byte)DeQue, 0);
    }

    internal static string Nombre(Causa c, bool mia) => c switch
    {
        Causa.Sed => T("por sed", "from thirst"),
        Causa.Hambre => T("por hambre", "from hunger"),
        Causa.SedYHambre => T("por sed y hambre", "from thirst and hunger"),
        Causa.Canibal => T("por un caníbal", "from a cannibal attack"),
        Causa.Mutante => T("por un mutante", "from a mutant attack"),
        Causa.Animal => T("por un animal", "from an animal attack"),
        Causa.Jugador => T("por un golpe de otro jugador", "from another player's hit"),
        Causa.Caida => T("por una caída", "from a fall"),
        Causa.Fuego => T("por el fuego", "from fire"),
        Causa.Explosion => T("por una explosión", "from an explosion"),
        Causa.Ahogo => mia ? T("porque te ahogaste", "from drowning") : T("porque se ahogó", "from drowning"),
        Causa.Veneno => T("por veneno", "from poison"),
        Causa.Golpe => T("por un golpe", "from a hit"),
        _ => ""
    };

    internal static string Consejo(Causa c) => Config.Reponer.Value > 0f ? c switch
    {
        Causa.Sed => T("Te levantarás con muy poca agua: bebe pronto.", "You will get up with very little water: drink soon."),
        Causa.Hambre => T("Te levantarás con muy poca comida: come pronto.", "You will get up with very little food: eat soon."),
        Causa.SedYHambre => T("Te levantarás con muy poca agua y comida: bebe y come pronto.", "You will get up with very little water and food: drink and eat soon."),
        _ => null
    } : c switch
    {
        Causa.Sed => T("Al levantarte sigues sin agua: bebe de inmediato.", "You will still be out of water when you get up: drink right away."),
        Causa.Hambre => T("Al levantarte sigues sin comida: come de inmediato.", "You will still be out of food when you get up: eat right away."),
        Causa.SedYHambre => T("Al levantarte sigues sin agua ni comida: bebe y come de inmediato.", "You will still be out of water and food when you get up: drink and eat right away."),
        _ => null
    };

    private static string T(string es, string en) => Comun.Idioma.T(es, en);

    // ------------------------------------------------------------ enganches (solo corren al recibir daño, caer o revivir)
    internal static void Instalar(HarmonyLib.Harmony h)
    {
        void Poner(Type t, string metodo, string antes, string despues = null)
        {
            try
            {
                h.Patch(AccessTools.Method(t, metodo), antes == null ? null : new HarmonyMethod(typeof(Yo), antes), despues == null ? null : new HarmonyMethod(typeof(Yo), despues));
            }
            catch (Exception ex) { RLog.Warning($"[Rescue] {metodo}: {ex.Message}"); }
        }
        Poner(typeof(PlayerStats), nameof(PlayerStats.Hit), nameof(AntesGolpe));
        Poner(typeof(Vitals), nameof(Vitals.ApplyDamage), nameof(AntesDano));
        Poner(typeof(PlayerStats), nameof(PlayerStats.StartDeathRoutine), nameof(AntesCaer));
        Poner(typeof(PlayerStats), nameof(PlayerStats.HealedMp), nameof(AntesRevivir));
        Poner(typeof(PlayerStats), nameof(PlayerStats.HitFire), nameof(EsFuego));
        Poner(typeof(PlayerStats), nameof(PlayerStats.HitPoison), nameof(EsVeneno));
        Poner(typeof(PlayerStats), nameof(PlayerStats.Explosion), nameof(EsExplosion));
        Poner(typeof(PlayerStats), nameof(PlayerStats.NearExplosion), nameof(EsExplosion));
        Poner(typeof(PlayerStats), nameof(PlayerStats.FarExplosion), nameof(EsExplosion));
        Poner(typeof(FirstPersonCharacter), nameof(FirstPersonCharacter.DoFallDamage), nameof(EsCaida));
        Poner(typeof(PlayerStats), nameof(PlayerStats.Fell), nameof(EsCaida));
    }

    private static bool AntesGolpe(ImpactType impactType, Vector3 attackerPos)
    {
        try
        {
            if (Protegido)
                return false;
            Golpe(attackerPos, impactType == ImpactType.Explosion);
        }
        catch (Exception ex)
        {
            Reloj.Fallo(ex);
        }
        return true;
    }

    private static void AntesDano(Vitals __instance, ref float value)
    {
        try
        {
            var s = LocalPlayer.Stats;
            if (value <= 0f || s == null || s._vitals == null || s._vitals.Pointer != __instance.Pointer)
                return;
            if (Protegido)
                value = 0f;
            else Perdida();
        }
        catch (Exception ex) { Reloj.Fallo(ex); }
    }

    private static void AntesCaer(DeathType deathType)
    {
        try
        {
            Cae(deathType);
        }
        catch (Exception ex)
        {
            Reloj.Fallo(ex);
        }
    }

    private static void AntesRevivir(PlayerStats __instance)
    {
        try
        {
            if (__instance._dyingState == PlayerStats.DyingState.Dying)
                EmpiezaALevantarse();
        }
        catch (Exception ex)
        {
            Reloj.Fallo(ex);
        }
    }

    private static void EsFuego() => Contexto(Causa.Fuego);
    private static void EsVeneno() => Contexto(Causa.Veneno);
    private static void EsExplosion() => Contexto(Causa.Explosion);
    private static void EsCaida() => Contexto(Causa.Caida);
}
