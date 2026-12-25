// SOLO PARA PRUEBAS: órdenes "kelvin ..."
#if PRUEBA
using System;
using System.Linq;
using RedLoader;
using Sons.Gameplay;
using TheForest.Utils;
using UnityEngine;
namespace Agricultura;

internal static partial class Prueba
{
    private static Robby _kv;
    private static GameObject _km;
    private static float _kHasta, _kProx;

    private static void KEstado()
    {
        var r = _kv;
        var an = r._robbyAnimator;
        string cap = "";
        for (int i = 0; i < an.layerCount; i++)
        {
            var ci = an.GetCurrentAnimatorClipInfo(i);
            if (ci.Length > 0)
                cap += $" {i}:{ci[0].clip.name}({an.GetLayerWeight(i):F1})";
        }
        var p = r.transform.position;
        Dice($"kelvin en {p.ToString("F1")} a {Vector3.Distance(p, LocalPlayer.Transform.position):F1} m de mí, a {(_km == null ? -1 : Vector3.Distance(p, _km.transform.position)):F1} m de la marca; estado {r._actor.GetState()} herido {r._injuredState} espera {r._waitingForOrders} pad {r._localPadState} override {r._activeOverride?.name}/{r._currentOrderOverride?.name} sigue {r._followTransform?.name} orden {r._orderData?.name}; {cap}");
    }

    private static bool _kparche;

    public static bool KArranco(Vector3 location, bool force)
    {
        Dice($"arrancó en {location.ToString("F1")} fuerza {force}");
        return false;
    }

    private static bool OrdenKelvin(string l)
    {
        var a = l.Split(' ');
        if (a[0] != "kelvin")
            return false;
        if (_kv == null)
            _kv = UnityEngine.Object.FindObjectOfType<Robby>();
        if (_kv == null)
        {
            Dice("no hay Kelvin");
            return true;
        }
        switch (a[1])
        {
            case "estado":
                KEstado();
                Dice("encargo: " + Kelvin.Estado());
                break;
            case "huerto":
                _kv.ServerGiveOrders(Robby.OrderType.StayHere, 200 + int.Parse(a[2]), int.Parse(a[3]), LocalPlayer.Transform);
                break;
            case "sigue": _kHasta = Time.time + F(a[2]); break;
            case "traer":
                {
                    var q = LocalPlayer.Transform.position + LocalPlayer.Transform.forward * (a.Length > 2 ? F(a[2]) : 3f);
                    _kv._actor.SnapToNavMesh(q, 0);
                    _kv._actor.transform.position = q;
                    KEstado();
                    break;
                }
            case "marca":
                {
                    if (_km == null)
                        _km = new GameObject("marca");
                    var q = LocalPlayer.Transform.position + LocalPlayer.Transform.forward * F(a[2]) + LocalPlayer.Transform.right * F(a[3]);
                    q.y = Huerto.Piso(q, q.y);
                    _km.transform.position = q;
                    if (a.Length > 4)
                        _kv.ServerGiveOrders(Robby.OrderType.Follow, 0, 0, _km.transform);
                    Dice("marca en " + q.ToString("F1"));
                    break;
                }
            case "surte":
                foreach (var p in Huerto.M.Parcelas)
                {
                    if (p.Tipo is Clase.Bidon or Clase.Deposito)
                        p.Agua = a.Length > 2 ? float.Parse(a[2]) : 1;
                    if (p.Tipo == Clase.Semillero)
                        for (byte i = 1; i <= Motor.Fichas.Length; i++)
                            Huerto.M.Meter(p, i, 6);
                }
                Huerto.Ya();
                break;
            case "junto":
                {
                    var k = _kv.transform.position;
                    float d = a.Length > 2 ? float.Parse(a[2]) : 1.6f;
                    var b = k + Vector3.right * -d;
                    if (Physics.Raycast(b + Vector3.up * 5, Vector3.down, out var q, 20f, LayerMask.GetMask("Terrain")))
                        b.y = q.point.y + 1f;
                    LocalPlayer.SetPosition(b);
                    LocalPlayer.Rigidbody.velocity = Vector3.zero;
                    Dice($"junto a {d}; condiciones {_kv.CheckInteractConditions()}");
                    break;
                }
            case "mirame":
                Dice($"condiciones {_kv.CheckInteractConditions()}; a {Vector3.Distance(_kv.transform.position, LocalPlayer.Transform.position):F1} m");
                break;
            case "invitado":
                _kv.ClientSendOrders(Robby.OrderType.StayHere, 200 + int.Parse(a[2]), int.Parse(a[3]));
                Dice("enviada como invitado");
                break;
            case "corta":
                Dice(string.Join(",", Enum.GetNames(typeof(Sons.Ai.Vail.InterruptReason))));
                Dice("antes " + _kv._actor.GetThoughtMessage(true) + " prioridad " + _kv._actor.CurrentThoughtPriority);
                if (a[2] == "fin")
                    _kv._actor.EndCurrentAction();
                else
                    _kv._actor.InterruptCurrentAction((Sons.Ai.Vail.InterruptReason)int.Parse(a[2]));
                break;
            case "puntos":
                foreach (var (n, c) in new (string, MonoBehaviour)[] { ("clear", _kv._clearStimuliInstance), ("tree", _kv._clearTreeStimuliInstance), ("repair", _kv._repairStimuliInstance), ("maintain", _kv._maintainAreaStimuliInstance), ("drop", _kv._dropStimuliInstance), ("follow", _kv._followStimuliInstance) }) Dice($"{n}: {(c == null
                ? "nada"
                : $"{c.name} en {c.transform.position.ToString("F1")} prendido {c.enabled}/{c.gameObject.activeSelf}")}");
                foreach (var o in _kv._orderData._clearAreaOrders)
                    Dice($"despejar {o._itemName} radio {o._clearRadius} override {o._controllerOverride?.name}");
                foreach (var o in _kv._orderData._stayOrders)
                    Dice($"quedarse {o._itemName} override {o._controllerOverride?.name} necesita {o._needsStimuli} {o._maxStimuliRange}");
                foreach (var o in _kv._orderData._maintainOrders)
                    Dice($"mantener {o._itemName} override {o._controllerOverride?.name}");
                break;
            case "trabaja":
                {
                    if (!_kparche)
                    {
                        _kparche = true;
                        new HarmonyLib.Harmony("agro.kelvin").Patch(HarmonyLib.AccessTools.Method(typeof(Robby), "Sons_Ai_Vail_IRobbyCallbacks_OnBushCleared"), prefix: new HarmonyLib.HarmonyMethod(typeof(Prueba), nameof(KArranco)));
                    }
                    var q = LocalPlayer.Transform.position + LocalPlayer.Transform.forward * F(a[2]) + LocalPlayer.Transform.right * F(a[3]);
                    q.y = Huerto.Piso(q, q.y);
                    if (_km == null)
                        _km = new GameObject("marca");
                    _km.transform.position = q;
                    _kv.SetControllerOverride(_kv._orderData._clearAreaOrders[0]._controllerOverride);
                    var st = _kv._clearStimuliInstance;
                    st.transform.position = q;
                    st.SetPosition(q);
                    st.enabled = true;
                    st.gameObject.SetActive(true);
                    Dice("punto de trabajo en " + q.ToString("F1"));
                    break;
                }
            case "orden":
                _kv.ServerGiveOrders((Robby.OrderType)int.Parse(a[2]), int.Parse(a[3]), int.Parse(a[4]), LocalPlayer.Transform);
                break;
            case "anim":
                {
                    int h = Animator.StringToHash(a[2]);
                    var an = _kv._robbyAnimator;
                    string en = "";
                    for (int i = 0; i < an.layerCount; i++)
                        if (an.HasState(i, h))
                            en += i + " ";
                    Dice($"{a[2]}: capas {en}");
                    if (en != "")
                        an.CrossFadeInFixedTime(h, .25f, a.Length > 3 ? int.Parse(a[3]) : int.Parse(en.Split(' ')[0]));
                    break;
                }
            case "estados":
                {
                    var an = _kv._robbyAnimator;
                    foreach (var pr in typeof(Sons.Animation.AnimationHashes).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                    {
                        if (pr.PropertyType != typeof(int))
                            continue;
                        int h = (int)pr.GetValue(null);
                        string en = "";
                        for (int i = 0; i < an.layerCount; i++)
                            if (an.HasState(i, h))
                                en += i + " ";
                        if (en != "")
                            Dice("  tiene " + pr.Name + " " + en);
                    }
                    for (int i = 0; i < an.layerCount; i++)
                        Dice($"capa {i} {an.GetLayerName(i)}");
                    Dice("pars " + string.Join(",", an.parameters.Select(x => x.name)));
                    Dice("clips " + string.Join(",", an.runtimeAnimatorController.animationClips.Select(x => x.name).Distinct().Where(x => a.Length < 3 || x.IndexOf(a[2], StringComparison.OrdinalIgnoreCase) >= 0)));
                    break;
                }
        }
        return true;
    }

    internal static void PasoKelvin()
    {
        if (_kv == null || Time.time > _kHasta || Time.time < _kProx)
            return;
        _kProx = Time.time + 1f;
        var ci = _kv._robbyAnimator.GetCurrentAnimatorClipInfo(0);
        var c2 = _kv._robbyAnimator.GetCurrentAnimatorClipInfo(2);
        Dice($"k {_kv.transform.position.ToString("F1")} {(ci.Length > 0 ? ci[0].clip.name : "")} {(c2.Length > 0 ? c2[0].clip.name : "")} | {Kelvin.Estado()} | {_kv._currentOrderOverride?.name} {_kv._actor.GetThoughtMessage(true)}");
    }
}
#endif
