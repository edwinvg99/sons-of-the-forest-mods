// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Noches rojas con oleadas, tumbas malditas con botín, jefes con poderes y armas encantadas, compartido entre los jugadores.
using System;
using System.Linq;
using Comun;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
namespace NocheRoja;

public class NocheRojaMod : SonsMod
{
    public NocheRojaMod()
    {
#if PRUEBA
        OnUpdateCallback = () =>
        {
            Ordenes.Paso("NocheRoja", Prueba.Orden);
            Reloj.Mide("paso", Juego.Paso);
            Prueba.Paso();
            Simula.Paso();
        };
#else
        OnUpdateCallback = Juego.Paso;
#endif
    }

    protected override void OnSdkInitialized()
    {
        ClassInjector.RegisterTypeInIl2Cpp<Pantalla>();
        ClassInjector.RegisterTypeInIl2Cpp<Altar>();
        ClassInjector.RegisterTypeInIl2Cpp<Mira>();
        Config.Init();
        AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Comun.Interruptor.Crear("NocheRoja", () =>
        {
            Ventana.Cerrar();
            Vista.Olvidar();
            Zonas.Olvidar();
            Cielo.Olvidar();
            Terror.Olvidar();
            Encantos.Apagar();
        }, () =>
        {
            if (Juego.Activo)
                Cielo.Buscar();
            Encantos.Volver();
        }, "Encantos.AlEmpunar");
        Juego.Red.Registrar();
        Rotulo.Crear(2, Encantos.Letrero);
        Musica.Inicia("NocheRoja");
        SdkEvents.OnWorldExited.Subscribe(Juego.Olvidar);
        RLog.Msg("[Noche] listo");
    }

    protected override void OnSonsSceneInitialized(ESonsScene s)
    {
        if (s == ESonsScene.Game)
        {
            if (Mundo.Vale("NocheRoja"))
            {
                Obra.Entrar();
                Juego.Entrar();
            }
            else
                Planos.Fuera();
        }
        else
        {
            Juego.Olvidar();
            Mundo.Otra();
        }
    }

    protected override void OnGameStart() => Juego.Empezar();
}
#if PRUEBA
internal static class Prueba
{
    private static Sons.Ai.Vail.VailActor _blanco;
    private static float _blancoHasta;
    private static bool _dios;
    private static float _prox, _mata;
    private static float _cadaMata, _clava;

    internal static bool Orden(string[] a)
    {
        var M = Juego.M;
        var y = LocalPlayer.Transform;
        Vector3 Frente(float d, float l = 0)
        {
            var p = y.position + y.forward * d + y.right * l;
            p.y = Juego.Alto(p.x, p.z);
            return p;
        }
        switch (a[0])
        {
            case "cofres":
                foreach (var c in M.Cofres)
                {
                    var p = Juego.Donde(c.X, c.Z, .8f, true);
                    foreach (var o in UnityEngine.Object.FindObjectsOfType<Transform>())
                        if (o.name.Contains("cofre", StringComparison.OrdinalIgnoreCase)
                        && o.parent == null
                        && (o.position - p).sqrMagnitude < 900f)
                            Ordenes.Dice($"  objeto {o.name} en {o.position} techado {Juego.Techado(o.position)}");
                    Ordenes.Dice($"cofre {c.Num} pedido en ({c.X:0.0}, {c.Z:0.0}) techado ahí {Juego.Techado(new Vector3(c.X, Juego.Alto(c.X, c.Z), c.Z))}, puesto cerca de {p} techado {Juego.Techado(p)} firme {Juego.Firme(p.x, p.z)}");
                }
                return true;
            case "rompe":
                {
                    bool mio = a[1] == "yo";
                    var arma = UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.MeleeWeapon>(true).FirstOrDefault();
                    if (arma == null)
                    {
                        Ordenes.Dice("sin arma para el golpe");
                        return true;
                    }
                    var de = arma.Cast<IImpactSender>();
                    IImpactData Golpe()
                    {
                        var g = new MeleeImpactData(de, default, 60f, Vector3.forward, Vector3.forward, null);
                        g.SetIsPlayer(mio);
                        return g.Cast<IImpactData>();
                    }
                    float D(Component c) => (c.transform.position - y.position).sqrMagnitude;
                    int s0 = Tropas.Salvadas;
                    foreach (var x in UnityEngine.Object.FindObjectsOfType<Sons.Crafting.Structures.ScrewStructureDestruction>().OrderBy(D).Take(1))
                    {
                        int antes = x._structureHp;
                        string n2 = x.name;
                        try
                        {
                            x.IImpactReceiver_OnImpact(de, Golpe());
                        }
                        catch (Exception ex)
                        {
                            Ordenes.Dice("mueble: " + ex.Message);
                        }
                        Ordenes.Dice($"mueble {n2}: resistencia {antes} -> {(x == null ? 0 : x._structureHp)}");
                    }
                    var val = new Construction.AllowStructureDamageValidator();
                    val._structureDamage = true;
                    foreach (var x in UnityEngine.Object.FindObjectsOfType<Construction.Structure>().OrderBy(D).Take(1))
                    {
                        try
                        {
                            Ordenes.Dice($"estructura {x.name}: ¿se puede romper? {val.Validate(x, arma.transform, Golpe())}");
                        }
                        catch (Exception ex)
                        {
                            Ordenes.Dice("estructura: " + ex.Message);
                        }
                    }
                    Ordenes.Dice($"golpe de {(mio ? "jugador" : "enemigo")}, pelea {M.Batallas.Count > 0}, dañan {Config.Rompen.Value}: frenados {Tropas.Salvadas - s0}");
                    return true;
                }
            case "pon":
                {
                    var e = typeof(Config).GetProperty(a[1]).GetValue(null);
                    if (e is ConfigEntry<bool> b1)
                        b1.Value = a[2] == "si";
                    else if (e is ConfigEntry<int> b2)
                        b2.Value = int.Parse(a[2]);
                    else if (e is ConfigEntry<float> b3)
                        b3.Value = Ordenes.F(a[2]);
                    return true;
                }
            case "amigos":
                {
                    var l = Sons.Ai.Vail.VailActorManager.GetActiveActors();
                    for (int i = 0; i < l.Count; i++)
                    {
                        var w = l[i];
                        if (w == null || (int)w.TypeId is not (9 or 10))
                            continue;
                        if (a.Length > 1)
                        {
                            var h = w._statsManager?.GetStatsManager()?.GetStat(Il2CppInterop.Runtime.Il2CppType.Of<Sons.StatSystem.HealthStat>());
                            h?.SetCurrentValue(Ordenes.F(a[1]));
                        }
                        var h2 = w._statsManager?.GetStatsManager()?.GetStat(Il2CppInterop.Runtime.Il2CppType.Of<Sons.StatSystem.HealthStat>());
                        Ordenes.Dice($"  muerto {w._isDead} estado {w.GetState()} stat {h2 != null} valor {h2?._currentValue} máximo {h2?.GetMax()} base {h2?._baseValue} cuida {Config.Cuida.Value} a {(w.Position() - y.position).magnitude:0} m, id {w.UniqueId}");
                        Ordenes.Dice($"{w.TypeId}: vida {w.GetHealth():0}/{w.GetMaxHealth():0}");
                    }
                    return true;
                }
            case "veneno":
                Zonas.Toxico = new Color(Ordenes.F(a[1]), Ordenes.F(a[2]), Ordenes.F(a[3]));
                Zonas.ToxicoAro = Ordenes.F(a[4]);
                Zonas.ToxicoTapa = Ordenes.F(a[5]);
                Zonas.ToxicoHumo = Ordenes.F(a[6]);
                return true;
            case "cura": Encantos.Cura(Motor.Hace(Encanto.Sangre, int.Parse(a[1])).Vida); return true;
            case "suave":
                Sons.Gameplay.GameSetup.GameSetupManager.SetSetting(Sons.Gameplay.GameSetup.GameSetupManager.VailEnemyDamageKey, "Low");
                return true;
            case "sim":
                Simula.Empieza(int.Parse(a[1]), Ordenes.F(a[2]), Ordenes.F(a[3]) / 100, Ordenes.F(a[4]));
                return true;
            case "estado":
                Ordenes.Dice($"activo {Juego.Activo} mando {Juego.Mando} día {Juego.Hora() / 24:F2} nivel {M.Nivel} próxima {M.Proxima} tumbas {M.Tumbas.Count} cofres {M.Cofres.Count} altares {Juego.Altares.L.Count} almas {Encantos.Almas} reliquias {string.Join(",", Encantos.Reliquias)} vida {LocalPlayer.Vitals.GetHealth():F0} dolió {Zonas.Dolio:F0} golpes {Encantos.Golpes} salvadas {Tropas.Salvadas} vueltas {Tropas.Vueltas} cuerpos {Tropas.Cuerpos} negados {Tropas.Negados} suelen {Tropas.SeSuelen()}");
                Ordenes.Dice("tropas " + Tropas.Estado());
                return true;
            case "tumbas":
                foreach (var t in M.Tumbas)
                    Ordenes.Dice($"tumba {t.Num} {t.Calaveras} calaveras estilo {t.Estilo} {t.Estado} en {t.X:F0} {t.Z:F0} a {Motor.Lejos(t.X, t.Z, y.position.x, y.position.z):F0} m");
                return true;
            case "noche":
                {
                    double h = Juego.Hora();
                    M.Proxima = (int)(h / 24);
                    M.Nivel = a.Length > 1 ? int.Parse(a[1]) : M.Nivel;
                    TheForest.DebugConsole.Instance.SendCommand("settimeofday 20:32");
                    return true;
                }
            case "jefe":
                {
                    var b = M.Batallas[0];
                    b.Jefe = (Jefe)int.Parse(a[1]);
                    b.Oleada = (byte)(b.Oleadas - 1);
                    b.Paso = global::NocheRoja.Paso.Espera;
                    b.Reloj = 2;
                    Tropas.Tumbar(true);
                    return true;
                }
            case "tumba":
                {
                    var p = Frente(a.Length > 3 ? Ordenes.F(a[3]) : 6f, a.Length > 4 ? Ordenes.F(a[4]) : 0);
                    var t = new Tumba { Num = (ushort)(60000 + Math.Max(0, M.Tumbas.Max(z => z.Num) - 59999)), X = p.x, Z = p.z, Calaveras = byte.Parse(a[1]), Estilo = byte.Parse(a[2]) };
                    M.Tumbas.Insert(0, t);
                    M.Cambio();
                    Ordenes.Dice("tumba " + t.Num);
                    return true;
                }
            case "abre":
                Ordenes.Dice("profanar " + M.Hacer(Pide.Profanar, a.Length > 1 ? int.Parse(a[1]) : M.Tumbas[0].Num));
                return true;
            case "sinvuelta":
                Tropas.SinVuelta = a[1] == "si";
                return true;
            case "encara":
                Tropas.Encara(Ordenes.F(a[1]), a.Length > 2 ? Ordenes.F(a[2]) : 1.2f);
                return true;
            case "luna":
                if (a.Length > 1)
                {
                    Cielo.Grande = Ordenes.F(a[1]);
                    Cielo.Alta = Ordenes.F(a[2]);
                    Cielo.Brillo = Ordenes.F(a[3]);
                    Cielo.HaloLuz = Ordenes.F(a[4]);
                }
                Ordenes.Dice(Cielo.QueLuna());
                return true;
            case "lejos":
                Cielo.Lejos = Ordenes.F(a[1]);
                return true;
            case "miraluna":
                Cielo.MiraLuna(Ordenes.F(a[1]));
                return true;
            case "coloca":
                Tropas.Coloca(Ordenes.F(a[1]), Ordenes.F(a[2]), a.Length > 3 ? Ordenes.F(a[3]) : 0);
                return true;
            case "letreros":
                Pantalla.Sin = a[1] == "no";
                return true;
            case "cae":
                {
                    int n = int.Parse(a[1]);
                    if (n >= 0)
                        LocalPlayer.Stats.PlayHitReact(n);
                    LocalPlayer.AnimControl.StartKnockdown(PlayerAnimatorControl.KnockdownType.HitKnockdown);
                    Ordenes.Dice($"cae {n} en caida {LocalPlayer.AnimControl.IsMidKnockdown()} golpe {LocalPlayer.AnimControl.IsMidHitReact()}");
                    return true;
                }
            case "caido":
                Ordenes.Dice($"en caida {LocalPlayer.AnimControl.IsMidKnockdown()} golpe {LocalPlayer.AnimControl.IsMidHitReact()}");
                return true;
            case "planta":
                Tropas.Planta_ = Ordenes.F(a[1]);
                if (a.Length > 2)
                {
                    Tropas.PlantaGiro = Ordenes.F(a[2]);
                    Tropas.Coro.Clear();
                    for (int i = 3; i + 2 < a.Length; i += 3)
                        Tropas.Coro.Add((byte.Parse(a[i]), Ordenes.F(a[i + 1]), Ordenes.F(a[i + 2])));
                }
                return true;
            case "miracofre":
                {
                    if (M.Cofres.Count == 0)
                    {
                        Ordenes.Dice("sin cofre");
                        return true;
                    }
                    var c = M.Cofres[^1];
                    var p = new Vector3(c.X, Juego.Alto(c.X, c.Z), c.Z);
                    foreach (var o in UnityEngine.Object.FindObjectsOfType<Transform>())
                        if (o.name.Contains("cofre", StringComparison.OrdinalIgnoreCase)
                        && o.parent == null
                        && (o.position - p).sqrMagnitude < 900f)
                            p = o.position;
                    var q = p - Quaternion.Euler(0, Ordenes.F(a[2]), 0) * Vector3.forward * Ordenes.F(a[1]);
                    q.y = Juego.Alto(q.x, q.z) + 1.1f;
                    LocalPlayer.SetPosition(q);
                    LocalPlayer.SetLookRotation(Quaternion.Euler(Ordenes.F(a[3]), Ordenes.F(a[2]) + Ordenes.F(a[4]), 0));
                    Ordenes.Dice("cofre en " + p);
                    return true;
                }
            case "nombres":
                Tropas.Nombres();
                return true;
            case "grupos":
                Tropas.Grupos();
                return true;
            case "corre":
                Tropas.Corre(string.Join(" ", a[1..]));
                return true;
            case "saca":
                {
                    var b = M.Batallas[0];
                    b.Faltan.Clear();
                    Tropas.Deja(0);
                    for (int i = 1; i < a.Length; i++)
                        b.Faltan.Enqueue(byte.Parse(a[i]));
                    return true;
                }
            case "tiempos":
                Ordenes.Dice(Tropas.Tiempos());
                return true;
            case "clava":
                _clava = Ordenes.F(a[1]);
                return true;
            case "deja":
                Ordenes.Dice($"quedan {Tropas.Deja(int.Parse(a[1]))}");
                return true;
            case "sosten":
                Vista.Forzar = a[1] == "si";
                return true;
            case "borra":
                M.Tumbas.RemoveAll(t => t.Num >= 60000);
                M.Cambio();
                return true;
            case "tumbar":
                Ordenes.Dice($"tumbados {Tropas.Tumbar(a.Length > 1)}");
                return true;
            case "poder":
                Tropas.PoderYa();
                return true;
            case "mata":
                _cadaMata = Ordenes.F(a[1]);
                return true;
            case "termina":
                foreach (var b in M.Batallas.ToArray())
                {
                    M.Batallas.Remove(b);
                    Tropas.Termina(b, false);
                }
                foreach (var t in M.Tumbas)
                    if (t.Estado == Estado.Peleando)
                        t.Estado = Estado.Dormida;
                M.Cambio();
                return true;
            case "cofre":
                {
                    var p = Frente(4f);
                    M.Cofres.Add(new Cofre { Num = (ushort)(50000 + M.Cofres.Count), X = p.x - 2.3f, Z = p.z - 1.2f, Clase = byte.Parse(a[1]), Nivel = 3, Jefe = (Jefe)int.Parse(a[2]), Vence = Juego.Hora() + 48 });
                    M.Cambio();
                    return true;
                }
            case "altar":
                {
                    var p = Frente(3f);
                    Ordenes.Dice("altar " + Ponedor.Poner(Obra.Id, p, y.eulerAngles.y + 180f));
                    return true;
                }
            case "almas":
                Encantos.Almas = int.Parse(a[1]);
                for (int i = 1; i < 6; i++)
                    Encantos.Reliquias[i] = int.Parse(a[2]);
                return true;
            case "blanco":
                {
                    Sons.Ai.Vail.VailActor m = null;
                    float d = 1e9f;
                    var l = Sons.Ai.Vail.VailActorManager.GetActiveActors();
                    for (int i = 0; i < l.Count; i++)
                    {
                        var w = l[i];
                        if (w == null || w._isDead || !Tropas.EsEnemigo((int)w.TypeId))
                            continue;
                        float q = (w.Position() - y.position).sqrMagnitude;
                        if (q < d)
                        {
                            d = q;
                            m = w;
                        }
                    }
                    if (m == null)
                    {
                        Ordenes.Dice("sin enemigo");
                        return true;
                    }
                    var p = m.Position();
                    if (a.Length > 1)
                    {
                        var q = p + (y.position - p).normalized * Ordenes.F(a[1]);
                        q.y = Juego.Alto(q.x, q.z) + 1f;
                        LocalPlayer.SetPosition(q);
                    }
                    _blanco = m;
                    _blancoHasta = Time.time + (a.Length > 2 ? Ordenes.F(a[2]) : 6f);
                    Ordenes.Dice($"blanco {m.TypeId} vida {m.GetHealth():F1}");
                    return true;
                }
            case "teclea":
                Ventana.Teclea(a[1]);
                return true;
            case "manos":
                Encantos.Manos();
                return true;
            case "pulsa":
                Lienzo.PulsaK = int.Parse(a[1]);
                Lienzo.Pulsa = a[2];
                return true;
            case "escoge":
                Ventana.Escoge(a.Length > 1 ? int.Parse(a[1]) : 0);
                return true;
            case "mochila":
                if (a.Length > 1 && a[1] == "abre")
                    LocalPlayer.Inventory.Open();
                else if (a.Length > 1 && a[1] == "cierra")
                    LocalPlayer.Inventory.Close(false);
                else if (a.Length > 1)
                    Mochila.Simula(int.Parse(a[1]));
                else
                    Mochila.Dice_();
                return true;
            case "flecha":
                Encantos.Flechas[int.Parse(a[1])] = int.Parse(a[2]);
                Encantos.Elegir((Encanto)int.Parse(a[1]));
                return true;
            case "partes":
                {
                    var r0 = LocalPlayer.Transform.root;
                    foreach (var r in r0.GetComponentsInChildren<Renderer>(false))
                    {
                        var q = r.transform;
                        string s = q.name;
                        for (int i = 0; i < 4 && q.parent != null; i++)
                        {
                            q = q.parent;
                            s = q.name + "/" + s;
                        }
                        if (r.enabled && s.Contains(a.Length > 1 ? a[1] : "", StringComparison.OrdinalIgnoreCase))
                            Ordenes.Dice("parte " + s);
                    }
                    return true;
                }
            case "mates":
                foreach (var r in LocalPlayer.Transform.root.GetComponentsInChildren<Renderer>(false))
                {
                    var m = r.sharedMaterial;
                    if (m == null || !m.HasProperty("_GoldAmount"))
                        continue;
                    var s = m.shader;
                    string q = "";
                    for (int i = 0; i < s.GetPropertyCount(); i++)
                    {
                        string n = s.GetPropertyName(i);
                        var ty = s.GetPropertyType(i);
                        q += n + (ty == UnityEngine.Rendering.ShaderPropertyType.Texture ? "=T:" + (m.GetTexture(n)?.name ?? "-") + (m.GetTexture(n) is Texture te ? te.width.ToString() : "")
                        : ty is UnityEngine.Rendering.ShaderPropertyType.Float or UnityEngine.Rendering.ShaderPropertyType.Range ? "=" + m.GetFloat(n).ToString("0.##")
                        : "") + " ";
                    }
                    Ordenes.Dice($"{r.name} {m.name} {s.name} claves {string.Join(",", m.shaderKeywords)}: {q}");
                    return true;
                }
                return true;
            case "rotulo":
                Ordenes.Dice("rotulo " + Rotulo.Estado());
                return true;
            case "suena":
                Ordenes.Dice(Comun.Musica.Estado());
                return true;
            case "fulgor":
                if (a.Length > 1)
                    Fulgor.Brillo = Ordenes.F(a[1]);
                Ordenes.Dice(Fulgor.Estado());
                return true;
            case "vida":
                Ordenes.Dice(_blanco == null
                ? "sin blanco"
                : $"vida {_blanco.GetHealth():F1} muerto {_blanco._isDead} extra {Encantos.Subio:F1} flechas {string.Join(",", Encantos.Flechas)}");
                return true;
            case "armas?":
                {
                    var l = Sons.Items.Core.ItemDatabaseManager.Items;
                    for (int i = 0; i < l.Count; i++)
                    {
                        var d = l[i];
                        if (d == null)
                            continue;
                        bool me = d.MeleeWeaponData != null, ra = d._type.ToString().Contains("eapon");
                        if (!me && !ra)
                            continue;
                        var w = d.MeleeWeaponData;
                        Ordenes.Dice($"arma {d._id} {d.Name} {(me
                        ? $"corte daño {w.Damage} suelo {w.GroundSmashDamage} carga {w.ChargeAttackDamage} vel {w.SwingSpeed} cansado {w.SwingSpeedTired} bloquea {w.BlockDamagePercent} esfuerzo {w.StaminaCost}/{w.GroundSmashStamina}/{w.ChargeAttackStamina} peso {w.Weight} tumba {w.KnockdownCriticalPercent} corta {w.Dismember}/{w.DismemberCriticalPercent}"
                        : "")} {d._type} en lista {Encantos.Todas.Contains(d._id)}");
                    }
                    return true;
                }
            case "refuerza":
                {
                    int id = int.Parse(a[1]);
                    if (a.Length > 2)
                        Encantos.Refuerzos[id] = byte.Parse(a[2]);
                    else
                        Ordenes.Dice($"reforzar {Encantos.Reforzar(id)}");
                    Ordenes.Dice($"{id} en {Encantos.Reforzada(id)}, almas {Encantos.Almas}");
                    return true;
                }
            case "canjea":
                Ordenes.Dice($"canje {Encantos.Canjear((Jefe)int.Parse(a[1]))}; almas {Encantos.Almas} reliquias {string.Join(",", Encantos.Reliquias)}");
                return true;
            case "tienda":
                for (int i = 0; i < Motor.Tienda.Length; i++)
                {
                    var x = Motor.Tienda[i];
                    var (t0, c0) = Encantos.Cuantos(x.Id);
                    bool ok = a.Length > 1 && Encantos.Comprar(i);
                    Ordenes.Dice($"{i} {x.Id} {Modelos.Nombre(x.Id)} ×{x.N} a {x.Precio}: existe {Juego.Existe(x.Id)} lleva {t0} de {c0}; compra {ok}, ahora {Encantos.Cuantos(x.Id).Tiene}, almas {Encantos.Almas}");
                }
                return true;
            // el mismo golpe de siempre contra el enemigo más cercano, para ver cuánta vida le quita
            case "pega":
                {
                    var go = new GameObject("PruebaGolpe");
                    go.SetActive(false);
                    go.transform.SetParent(LocalPlayer.Transform, false);
                    var de = go.AddComponent<Sons.Gameplay.MeleeWeapon>();
                    UnityEngine.Object.Destroy(go, 5f);
                    var e = Sons.Ai.Vail.VailActorManager.GetActiveActors();
                    Sons.Ai.Vail.VailActor m = null;
                    float d = 1e9f;
                    for (int i = 0; i < e.Count; i++)
                    {
                        if (e[i] == null || e[i]._isDead || !Tropas.EsEnemigo((int)e[i].TypeId))
                            continue;
                        float q = (e[i].Position() - y.position).sqrMagnitude;
                        if (q < d)
                        {
                            d = q;
                            m = e[i];
                        }
                    }
                    if (m == null)
                    {
                        Ordenes.Dice("sin enemigo");
                        return true;
                    }
                    var s = de.Cast<IImpactSender>();
                    var g = new MeleeImpactData(s, default, Ordenes.F(a[1]), Vector3.forward, Vector3.forward, null);
                    g.SetIsPlayer(true);
                    var nodos = m.GetComponentsInChildren<Sons.Weapon.DamageNode>(true);
                    float h0 = m.GetHealth(), s0 = Encantos.Subio;
                    nodos[0].OnImpact(s, g.Cast<IImpactData>());
                    Ordenes.Dice($"pega {a[1]} a {m.TypeId} en {nodos[0].name}: vida {h0:F1} -> {m.GetHealth():F1}, subió {Encantos.Subio - s0:F2}, id {g.Cast<IImpactData>().GetUniqueId()}, nodos {nodos.Length}");
                    return true;
                }
            case "encanta":
                Encantos.Mias[int.Parse(a[1])] = ((Encanto)int.Parse(a[2]), byte.Parse(a[3]));
                Encantos.Volver();
                Rotulo.Otra();
                return true;
            case "ventana":
                Ventana.Cerrar();
                Ventana.Abrir(int.Parse(a[1]));
                return true;
            case "cerrar":
                Ventana.Cerrar();
                return true;
            case "zona":
                {
                    var p = Frente(Ordenes.F(a[2]));
                    Zonas.Nueva((Clase)int.Parse(a[1]), p, a.Length > 3 ? Ordenes.F(a[3]) : 3f, 1.5f, a[1] is "2" or "4" ? 7f : .4f, 5f);
                    return true;
                }
            case "cadena":
                {
                    var p = Frente(5f) + Vector3.up;
                    Zonas.Cadena(new() { p, p + y.right * 3, p + y.right * 6 + y.forward * 2 });
                    Zonas.Siega(p + y.right * -3);
                    return true;
                }
            case "golpea":
                {
                    int n = 0;
                    foreach (var v in Tropas.Todos())
                    {
                        var r = Tropas.R(v);
                        if (r == null || (r.Position() - y.position).sqrMagnitude > 2500f)
                            continue;
                        float h0 = r.GetHealth();
                        Encantos.Aplica(r, (Encanto)int.Parse(a[1]), int.Parse(a[2]));
                        Ordenes.Dice($"{v.Quien}: {h0:F0} -> {r.GetHealth():F0} de {r.GetMaxHealth():F0}");
                        if (++n >= 1)
                            break;
                    }
                    return true;
                }
            case "gancho": Enganche.Cambia(a[1] == "nuevo"); return true;
            case "sondas": Cielo.Sondas(a[1] == "si"); return true;
            case "cielo": Cielo.Prueba_ = Ordenes.F(a[1]); return true;
            case "dios": _dios = a[1] == "si"; return true;
            case "oye":
                Ordenes.Dice(Musica.Estado() + " || " + Terror.Que);
                return true;
            case "golpe":
                Musica.Golpe(a[1], 1f);
                return true;
            case "sonido":
                {
                    var i = FMOD_StudioSystem._instance.PlayOneShot(string.Join(" ", a[1..]), y.position, 1f, null);
                    i.getPlaybackState(out var es);
                    i.getDescription(out var de);
                    int ms = 0;
                    if (i.isValid())
                        de.getLength(out ms);
                    Ordenes.Dice($"sonido {a[^1]}: válido {i.isValid()} estado {es} dura {ms} ms");
                    return true;
                }
            case "enemigos":
                Sons.Gameplay.GameSetup.GameSetupManager.SetSetting(Sons.Gameplay.GameSetup.GameSetupManager.VailEnemySpawnKey, a[1] == "si");
                Sons.Ai.Vail.VailWorldSimulation.Instance()._shouldSpawnEnemies = a[1] == "si";
                Ordenes.Dice($"enemigos {Tropas.SeSuelen()}");
                return true;
            case "carga":
                {
                    var d = Juego.ParaGuardar();
                    var e = Encantos.Guardado.Save();
                    var b0 = M.Bytes();
                    Juego.Olvidar();
                    Juego.Entrar();
                    Juego.Recibir(d);
                    Encantos.Recibir(e);
                    Juego.Empezar();
                    Ordenes.Dice($"guardado {d.Estado.Length} letras y {d.Vivos.Length}; igual {b0.SequenceEqual(M.Bytes())}; armas {Encantos.Guardado.Save().Armas}");
                    return true;
                }
            case "vacia":
                {
                    var d = new DatosNoche();
                    Juego.Olvidar();
                    Juego.Entrar();
                    Juego.Recibir(d);
                    Juego.Empezar();
                    return true;
                }
            case "modo": Tropas.Modo = int.Parse(a[1]); return true;
            case "tono":
                Cielo.Expo = Ordenes.F(a[1]);
                Cielo.Filtro = new Color(Ordenes.F(a[2]), Ordenes.F(a[3]), Ordenes.F(a[4]));
                Cielo.Bruma = new Color(Ordenes.F(a[5]), Ordenes.F(a[6]), Ordenes.F(a[7]));
                Cielo.Ve = Ordenes.F(a[8]);
                if (a.Length > 9)
                {
                    Cielo.Luz = Ordenes.F(a[9]);
                    Cielo.Ambiente = Ordenes.F(a[10]);
                }
                Cielo.Retono();
                return true;
            case "tipos":
                {
                    var sim = Sons.Ai.Vail.VailWorldSimulation.Instance();
                    string no = "";
                    foreach (var q in Motor.Gente.SelectMany(g => g).Concat(new byte[] { 44, 41, 42, 45, 46, 47, 48, 16, 20, 21, 23 }))
                        if (sim.GetPrefabForActorType((Sons.Ai.Vail.VailActorTypeId)q) == null)
                            no += " " + q;
                    Ordenes.Dice("sin modelo:" + no);
                    return true;
                }
            case "mirajefe":
                {
                    foreach (var v in Tropas.Todos())
                        if (v.Jefe && Tropas.R(v) != null)
                        {
                            var p = Tropas.R(v).Position();
                            if (a.Length > 1)
                            {
                                var q = p + (y.position - p).normalized * Ordenes.F(a[1]);
                                q.y = Juego.Alto(q.x, q.z) + 1.2f;
                                LocalPlayer.SetPosition(q);
                            }
                            LocalPlayer.SetLookRotation(Quaternion.LookRotation(p + Vector3.up - LocalPlayer.MainCamTr.position));
                        }
                    return true;
                }
            case "congela": Tropas.Modo = a[1] == "si" ? 16 : 10; return true;
            case "cara":
                {
                    Sons.Ai.Vail.VailActor mejor = null;
                    float m = 1e9f;
                    foreach (var v in Tropas.Todos())
                    {
                        var r = Tropas.R(v);
                        if (r == null || r._isDead)
                            continue;
                        float d = (r.Position() - y.position).sqrMagnitude;
                        if (d < m)
                        {
                            m = d;
                            mejor = r;
                        }
                    }
                    if (mejor == null)
                        return true;
                    var p = mejor.Position();
                    var q = p + (y.position - p).normalized * 1.5f;
                    q.y = Juego.Alto(q.x, q.z) + 1f;
                    LocalPlayer.SetPosition(q);
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(p + Vector3.up * 1.1f - (q + Vector3.up * .7f)));
                    Ordenes.Dice($"frente a {mejor.TypeId} vida {mejor.GetHealth():F0} golpes {Encantos.Golpes}");
                    return true;
                }
            case "frente":
                {
                    var e = Sons.Ai.Vail.VailActorManager.GetActiveActors();
                    Sons.Ai.Vail.VailActor m = null;
                    float d = 1e9f;
                    for (int i = 0; i < e.Count; i++)
                    {
                        if (e[i] == null || e[i]._isDead || !Tropas.EsEnemigo((int)e[i].TypeId))
                            continue;
                        float q = (e[i].Position() - y.position).sqrMagnitude;
                        if (q < d)
                        {
                            d = q;
                            m = e[i];
                        }
                    }
                    if (m == null)
                    {
                        Ordenes.Dice("sin enemigo");
                        return true;
                    }
                    var c = m.Position();
                    var v = y.position - c;
                    v.y = 0;
                    var o = c + v.normalized * Ordenes.F(a[1]);
                    o.y = Juego.Alto(o.x, o.z) + 1f;
                    LocalPlayer.SetPosition(o);
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(c + Vector3.up * 1.2f - (o + Vector3.up * .7f)));
                    Ordenes.Dice($"frente a {m.TypeId} vida {m.GetHealth():F1} subió {Encantos.Subio:F2}");
                    return true;
                }
            case "barre":
                {
                    var l = Sons.Ai.Vail.VailActorManager.GetActiveActors();
                    int n = 0;
                    if (l != null && Sons.Ai.Vail.VailWorldSimulation.TryGetInstance(out var sim))
                        for (int i = l.Length - 1; i >= 0; i--)
                            if (l[i] != null && Tropas.EsEnemigo((int)l[i].TypeId))
                            {
                                var w = l[i].GetWorldSimActor();
                                if (w != null)
                                {
                                    sim.RemoveActor(w);
                                    n++;
                                }
                            }
                    Ordenes.Dice("barridos " + n);
                    return true;
                }
            case "vaya":
                {
                    var u = M.Tumbas.OrderBy(z => (z.X - y.position.x) * (z.X - y.position.x) + (z.Z - y.position.z) * (z.Z - y.position.z)).First();
                    float dd = a.Length > 1 ? Ordenes.F(a[1]) : 2.2f;
                    var q = new Vector3(u.X, 0, u.Z - dd);
                    q.y = Juego.Alto(q.x, q.z) + 1f;
                    LocalPlayer.SetPosition(q);
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(new Vector3(0, -.45f, 1)));
                    Ordenes.Dice($"tumba {u.Num} estilo {u.Estilo} estado {u.Estado}");
                    return true;
                }
            case "cual":
                {
                    var r = LocalPlayer.Inventory.RightHandItem;
                    Ordenes.Dice($"mano {r?._itemID}");
                    return true;
                }
        }
        return false;
    }

    private static float _vidaAntes = -1;

    internal static void Paso()
    {
        float t = Time.unscaledTime;
        if (Time.time < _blancoHasta && _blanco != null)
            LocalPlayer.SetLookRotation(Quaternion.LookRotation(_blanco.Position() + Vector3.up * 1.15f - LocalPlayer.MainCamTr.position));
        if (_clava > 0)
            Tropas.Clavar(_clava);
        if (Tropas.Planta_ > 0)
            Tropas.Planta();
        if (LocalPlayer.Vitals != null)
        {
            float hv = LocalPlayer.Vitals.GetHealth();
            if (_vidaAntes >= 0 && Mathf.Abs(hv - _vidaAntes) > .9f)
            {
                string q = "";
                var la = Sons.Ai.Vail.VailActorManager.GetActiveActors();
                if (la != null)
                    for (int i = 0; i < la.Count; i++)
                        if (la[i] != null && !la[i]._isDead)
                        {
                            float dd = (la[i].Position() - LocalPlayer.Transform.position).magnitude;
                            if (dd < 6)
                                q += $" {la[i].TypeId} a {dd:0.0} x{la[i]._gameSettingsDamageMultiplier}";
                        }
                Ordenes.Dice($"VIDA {_vidaAntes:0.0} -> {hv:0.0} en {t:0.00}, objetivo {LocalPlayer.Vitals._targetHealth:0.0}, zona {Zonas.Dolio:0}:{q}");
            }
            _vidaAntes = hv;
        }
        if (t < _prox || LocalPlayer.Vitals == null)
            return;
        _prox = t + .1f;
        if (_dios && LocalPlayer.Vitals.GetHealth() < 95)
            LocalPlayer.Vitals.ApplyHealing(100);
        if (_cadaMata > 0 && t > _mata)
        {
            _mata = t + _cadaMata;
            foreach (var v in Tropas.Todos())
            {
                var r = Tropas.R(v);
                if (r != null && t - v.Nacio > 4f)
                {
                    r.DamageActor(v.Jefe ? r.GetMaxHealth() * .2f : 99999f, false);
                    break;
                }
            }
        }
    }
}
#endif
