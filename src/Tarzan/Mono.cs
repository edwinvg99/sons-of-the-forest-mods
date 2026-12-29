// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El modo Tarzán: correr a cuatro patas, trepar y saltar de tronco en tronco.
using System;
using Comun;
using TheForest.Items.Inventory;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Tarzan;

internal enum Estado : byte { Fuera, Suelo, Tronco, Salto }
internal static class Mono
{
    internal const float Lejos = .42f;      // del tronco al cuerpo
    internal static Estado E { get; private set; }
    internal static Arbol A, Meta;
    internal static float H, Ang, HMeta, Recorrido, Trote, Racha;      // H: de los pies; Ang: por qué lado del tronco, en radianes
    private static Vector3 _de, _a, _antes, _pieAntes;
    private static float _t, _dura, _alto, _busca, _vista, _pide = -9, _aire, _vh, _va, _uso = -9;
    private static int _der, _izq;
    private static bool _sujeto, _libreSalto = true;
    internal static float Avance =>
        _dura <= 0 ? 1 : Mathf.Clamp01(_t / _dura);
    internal static Vector3 HaciaDonde =>
    (_a - _de).normalized;
    internal static float AngMeta;
    internal static float LlegoHace =>
    Time.time - _llego;
    private static float _llego = -9;
#if PRUEBA
    internal static Vector2 Eje;
    internal static bool Usa, Corre, Brinca;
    internal static float Congela = -1;
    internal static int Saltos;
    internal static float MasLejos;
#endif
    internal static string Porque;

    internal static void Olvidar()
    {
        E = Estado.Fuera;
        A = Meta = null;
        _sujeto = false;
        _quien = null;
        Ramas.Olvidar();
        Especie.Olvidar();
        Cuerpo.Olvidar();
    }

    // ---------- entrar y salir ----------
    internal static void Tecla()
    {
        if (E == Estado.Fuera)
        {
            Entrar();
            return;
        }
        if (E == Estado.Suelo)
        {
            Salir();
            return;
        }
        Soltar(Vector3.zero);
    }

    private static bool Puede()
    {
        var f = LocalPlayer.FpCharacter;
        if (f == null
        || LocalPlayer.IsInInventory
        || LocalPlayer.IsInCaves
        || LocalPlayer.InWater
        || f.Sitting
        || f.MovementLocked
        || LocalPlayer.IsGliding
        || LocalPlayer.IsInGolfCart)
        {
            Vista.Avisar(LocalPlayer.IsInCaves
            ? T("En las cuevas no hay árboles.", "No trees in caves.")
            : T("Ahora no se puede.", "Not right now."));
            return false;
        }
        return true;
    }

    /// <summary>Lleva troncos, piedras grandes o un cuerpo.</summary>
    private static bool Cargado()
    {
        var l = LocalPlayer.Inventory.HeldOnlyItemController;
        var b = LocalPlayer.CarryBody;
        return l != null && l.HasItem || b != null && b.IsCarryingBody();
    }

    internal static void Entrar()
    {
        if (E != Estado.Fuera || !Puede())
            return;
        var inv = LocalPlayer.Inventory;
        int d = inv.RightHandItem?._itemID ?? 0;
        if (Cargado())
        {
            Vista.Avisar(T("Suelta lo que cargas para usar las manos.", "Drop what you carry to free your hands."));
            return;
        }
        _der = d;
        _izq = inv.LeftHandItem?._itemID ?? 0;
        if (_der != 0 || _izq != 0)
            inv.StashHeldItems(false, false);
        _uso = Time.time;
        E = Estado.Suelo;
        _busca = 0;
        Racha = 0;
        Rapidez(true);
        Cuerpo.Preparar(LocalPlayer.Animator);
        Sonido.Va("entra", LocalPlayer.Transform.position);
        Vista.Ayuda();
        Buscar();
        var a = Junto(2.1f);
        if (a != null) Agarrar(a);
    }

    internal static void Salir(bool armas = true)
    {
        if (E == Estado.Fuera)
            return;
        Ramas.Apartar(null, 0);
        if (E != Estado.Suelo)
            Libre(Vector3.zero);
        E = Estado.Fuera;
        Meta = null;
        Rapidez(false);
        Brinco(true);
        if (armas)
        {
            var inv = LocalPlayer.Inventory;
            if (inv != null && inv.IsRightHandEmpty() && _der != 0)
                inv.TryEquip(_der, false, false, false);
            if (inv != null && inv.IsLeftHandEmpty() && _izq != 0)
                inv.TryEquip(_izq, false, false, false);
        }
        _der = _izq = 0;
    }

    private static float _base, _puse, _veces = 1;
    private static FirstPersonCharacter _quien;

    /// <summary>Otro mod también cambia la velocidad: al salir solo se devuelve si sigue como la dejamos.</summary>
    private static void Rapidez(bool va)
    {
        var f = LocalPlayer.FpCharacter;
        if (f == null)
            return;
        if (_quien != null && _quien == f && Mathf.Approximately(f._runSpeed, _puse))
            f._runSpeed = _base;
        _quien = null;
        if (!va)
            return;
        _veces = Veces;
        _quien = f;
        _base = f._runSpeed;
        f._runSpeed = _puse = _base * _veces;
    }

    /// <summary>1 es correr como siempre.</summary>
    private static float Veces => Config.Cuatro.Value ? Mathf.Clamp(Config.Carrera.Value, .5f, 1.8f) : 1;

    private static void Brinco(bool si)
    {
        if (_libreSalto == si)
            return;
        _libreSalto = si;
        LocalPlayer.FpCharacter?.SetCanJump(si);
    }

    private static void Sujetar()
    {
        var f = LocalPlayer.FpCharacter;
        f.MovementLocked = true;
        f.SetCanJump(false);
        f._allowFallDamage = false;
        f._forceGrounded = true;
        f.crouchBlock = true;
        var r = LocalPlayer.Rigidbody;
        if (!r.isKinematic)
            r.velocity = Vector3.zero;
        r.isKinematic = true;
        _sujeto = true;
    }

    private static void Libre(Vector3 v)
    {
        if (!_sujeto)
            return;
        _sujeto = false;
        var f = LocalPlayer.FpCharacter;
        if (f == null)
            return;
        f._forceGrounded = false;
        f.crouchBlock = false;
        f.MovementLocked = false;
        f._allowFallDamage = true;
        f.SetCanJump(true);
        _libreSalto = true;
        var r = LocalPlayer.Rigidbody;
        r.isKinematic = false;
        r.velocity = v;
    }

    private static void Soltar(Vector3 v)
    {
        if (A != null)
            v += Afuera(Ang) * 1.2f;
        Libre(v);
        A = null;
        E = Estado.Suelo;
        Racha = 0;
        _aire = Time.time;
    }

    // ---------- árboles ----------
    private static Vector3 Afuera(float a) =>
        new(Mathf.Cos(a), 0, Mathf.Sin(a));
    internal static Vector3 Fuera =>
    Afuera(Ang);

    internal static float Lado(Arbol a, float h, Vector3 p)
    {
        var c = a.Centro(h, out _);
        return Mathf.Atan2(p.z - c.z, p.x - c.x);
    }

    /// <summary>Dónde van los pies en ese árbol, a esa altura y por ese lado.</summary>
    internal static Vector3 Puesto(Arbol a, float h, float ang)
    {
        var c = a.Centro(h + 1f, out float r);
        return new Vector3(c.x, a.Pie.y + h, c.z) + Afuera(ang) * (r + Lejos);
    }

    private static void Buscar()
    {
        var y = LocalPlayer.Transform.position;
        if (E == Estado.Tronco && A != null)
            _pieAntes = A.Pie;
        else if (Physics.Raycast(y + Vector3.up * .5f, Vector3.down, out var s, 40f, LayerMask.GetMask("Terrain"), QueryTriggerInteraction.Ignore))
            _pieAntes = s.point;
        else
            _pieAntes = y;
        Arbol.Buscar(_pieAntes, Config.Alcance.Value + 4f);
        _busca = Time.time + .25f;
    }

    private static Arbol Junto(float d)
    {
        Arbol m = null;
        var y = LocalPlayer.Transform.position;
        var mira = LocalPlayer.MainCamTr.forward;
        foreach (var a in Arbol.Cerca)
        {
            float h = y.y - a.Pie.y;
            if (h < -1.5f || h > a.Tope - 1)
                continue;
            var c = a.Centro(h + 1, out float r);
            var v = c - y;
            v.y = 0;
            float x = v.magnitude - r;
            if (x < d && (x < .7f || Vector3.Dot(v.normalized, new Vector3(mira.x, 0, mira.z).normalized) > .5f))
            {
                d = x;
                m = a;
            }
        }
        return m;
    }

    private static void Agarrar(Arbol a)
    {
        var y = LocalPlayer.Transform.position;
        A = a;
        H = Mathf.Clamp(y.y - a.Pie.y, .15f, a.Tope - 1);
        Ang = Lado(a, H + 1, y);
        _vh = _va = 0;
        Sujetar();
        E = Estado.Salto;
        Meta = a;
        HMeta = H;
        AngMeta = Ang;
        _de = y;
        _a = Puesto(a, H, Ang);
        _t = 0;
        _dura = Mathf.Clamp((_a - _de).magnitude / 6f, .08f, .35f);
        _alto = 0;
    }

    /// <summary>El árbol que se está mirando: el más cercano al centro de la pantalla, dentro del alcance y sin nada en medio.</summary>
    private static void Escoger()
    {
        Meta = null;
        var ojo = LocalPlayer.MainCamTr.position;
        var f = LocalPlayer.MainCamTr.forward;
        var y = LocalPlayer.Transform.position;
        float alcance = Alcance, mejor = 1e9f;
        var plano = new Vector3(f.x, 0, f.z);
        float pl = plano.magnitude;
        if (pl < .05f)
            return;
        foreach (var a in Arbol.Cerca)
        {
            if (a == A)
                continue;
            var c = a.Centro(Mathf.Clamp(y.y + 1 - a.Pie.y, 0, a.Tope), out float r);
            var v = c - ojo;
            v.y = 0;
            float d = v.magnitude;
            if (d - r > alcance || d < 1.2f)
                continue;
            float an = Vector3.Angle(plano, v), tol = Mathf.Lerp(24f, 11f, d / 14f);
            if (an > tol)
                continue;
            float n = an / tol + d / alcance * .55f;
            float hy = ojo.y + f.y / pl * d - 1.55f - a.Pie.y, yo = y.y - a.Pie.y;
            float sube = E == Estado.Suelo ? 3.2f : 2.2f;
            float h = Mathf.Clamp(hy, .3f, Mathf.Min(a.Tope - 1.2f, yo + sube));
            if (h < yo - d * 1.3f - 2)
                h = yo - d * 1.3f - 2;
            if (h < .2f || h > a.Tope - 1)
                continue;
            n += Mathf.Max(0, Mathf.Min(hy, yo + sube) - h) * .09f;
            if (n >= mejor)
                continue;
            float an2 = Lado(a, h + 1, y);
            if (!Despejado(y, Puesto(a, h, an2)))
                continue;
            mejor = n;
            Meta = a;
            HMeta = h;
            AngMeta = an2;
        }
    }

    internal static float Alcance
    {
        get
        {
            float a = Config.Alcance.Value;
            return Config.Cansa.Value && LocalPlayer.Vitals.GetStamina() < 8 ? a * .5f : a;
        }
    }

    private static int _paredes;

    internal static bool Despejado(Vector3 a, Vector3 b)
    {
        if (_paredes == 0)
            _paredes = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player", "Character", "BasicTrigger", "ImpactDetect", "Held", "PickUp", "Pusher", "CharacterTrigger", "Grab", "Water");
        float al = Curva((b - a).magnitude);
        var p = a + Vector3.up;
        for (int i = 1; i <= 5; i++)
        {
            float s = i / 5f;
            var q = Vector3.Lerp(a, b, s) + Vector3.up * (1 + 4 * al * s * (1 - s));
            if (i == 5)
                q = Vector3.Lerp(p, q, .8f);
            if (Physics.Linecast(p, q, out var h, _paredes, QueryTriggerInteraction.Ignore)
            && !h.collider.CompareTag("Tree"))
            {
                Porque = h.collider.name + "/" + LayerMask.LayerToName(h.collider.gameObject.layer);
                return false;
            }
            p = q;
        }
        return true;
    }

    private static float Curva(float d) => .25f + d * .07f;

    private static bool Saltar()
    {
        if (Meta == null)
            return false;
        float d = (Puesto(Meta, HMeta, AngMeta) - LocalPlayer.Transform.position).magnitude;
        if (Config.Cansa.Value)
        {
            var v = LocalPlayer.Vitals;
            float g = 2.5f + d * .45f;
            v.SetStamina(Mathf.Max(0, v.GetStamina() - g));
        }
        Racha = E == Estado.Suelo || LlegoHace > 1.1f ? 0 : Mathf.Min(Racha + 1, 5);
        Brinco(false);
        Sujetar();
        _de = LocalPlayer.Transform.position;
        _a = Puesto(Meta, HMeta, AngMeta);
        _t = 0;
        _dura = Mathf.Clamp(d / (10.5f + Racha * .9f), .32f, 1.6f);
        _alto = Curva(d);
        E = Estado.Salto;
        A = null;
        _pide = -9;
        Sonido.Va("salta", _de);
#if PRUEBA
        Saltos++;
        MasLejos = Mathf.Max(MasLejos, d);
#endif
        return true;
    }

    private static float _alt = -9;

    /// <summary>Alt, Ctrl y Mayús se usan en combinaciones (Alt+Tab): cuentan solo si es un toque corto y sin otra tecla.</summary>
    private static bool Toque(KeyCode k)
    {
        if (k is not (KeyCode.LeftAlt or KeyCode.RightAlt or KeyCode.LeftControl or KeyCode.RightControl))
            return Input.GetKeyDown(k);
        if (Input.GetKeyDown(k))
        {
            _alt = Time.unscaledTime;
            return false;
        }
        if (_alt < 0)
            return false;
        if (Input.GetKey(k))
        {
            if (Input.GetKey(KeyCode.Tab) || !Application.isFocused)
                _alt = -9;
            return false;
        }
        bool si = Input.GetKeyUp(k) && Time.unscaledTime - _alt < .45f;
        _alt = -9;
        return si;
    }

    // ---------- cada cuadro ----------
    /// <summary>Con el modo foto puesto las teclas mueven la cámara: el cuerpo se queda donde está.</summary>
    internal static bool Foto => AppDomain.CurrentDomain.GetData("edwingg.foto") is true;

    internal static void Paso()
    {
        if (LocalPlayer.Transform == null || LocalPlayer.MainCamTr == null)
            return;
        bool libre = Cursor.lockState == CursorLockMode.Locked
        && !LocalPlayer.IsInInventory
        && Time.timeScale > 0
        && !Interruptor.Apagados
        && !Foto;
        if (libre && Toque(Config.Tecla.Value))
            Tecla();
        if (E == Estado.Fuera)
        {
            Especie.Preparar();
            Cuerpo.Mide(0);
            return;
        }
        var st = LocalPlayer.Stats;
        if (LocalPlayer.IsInCaves
        || LocalPlayer.InWater
        || st != null && (st.IsDead() || st.IsDying())
        || Interruptor.Apagados)
        {
            Salir(false);
            return;
        }
        float dt = Time.deltaTime;
        if (dt <= 0)
            return;
        if (dt > .1f)
            dt = .1f;
        float ad = 0, ws = 0;
        bool corre = false, brinca = false, sostiene = false;
        if (libre)
        {
            if (Input.GetKey(KeyCode.W))
                ws++;
            if (Input.GetKey(KeyCode.S))
                ws--;
            if (Input.GetKey(KeyCode.D))
                ad++;
            if (Input.GetKey(KeyCode.A))
                ad--;
            corre = Input.GetKey(KeyCode.LeftShift);
            brinca = Input.GetKeyDown(KeyCode.Space);
            sostiene = Input.GetKey(KeyCode.Space);
        }
#if PRUEBA
        if (Usa)
        {
            ad = Eje.x;
            ws = Eje.y;
            corre = Corre;
            brinca = Brinca;
            Brinca = false;
        }
#endif
        if (brinca) _pide = Time.time;
        if (Time.time > _busca) Buscar();
        switch (E)
        {
            case Estado.Suelo:
                EnSuelo(brinca, dt);
                break;
            case Estado.Tronco:
                EnTronco(ws, ad, corre, sostiene, dt);
                break;
            case Estado.Salto:
                EnSalto(dt);
                break;
        }
        Ramas.Apartar(Foto ? null : E == Estado.Tronco ? A : E == Estado.Salto && Avance > .5f ? Meta : null, E == Estado.Tronco ? H / A.Escala + 4 : E == Estado.Salto ? HMeta / Meta.Escala + 4 : 0);
        if (E is Estado.Tronco or Estado.Salto)
        {
            if (!LocalPlayer.Rigidbody.isKinematic)
                Sujetar();
            _antes = LocalPlayer.Transform.position;
        }
    }

    private static void EnSuelo(bool brinca, float dt)
    {
        var inv = LocalPlayer.Inventory;
        if (Time.time - _uso > 1.2f && (!inv.IsRightHandEmpty() || !inv.IsLeftHandEmpty() || Cargado()))
        {
            Salir(false);
            Vista.Avisar(T("Modo Tarzán quitado: tienes algo en la mano.", "Tarzan mode off: you are holding something."));
            return;
        }
        var f = LocalPlayer.FpCharacter;
        if (f.MovementLocked || LocalPlayer.Rigidbody.isKinematic || LocalPlayer.IsGliding)
        {
            Meta = null;
            Brinco(true);
            Cuerpo.Mide(0);
            return;
        }      // montado, sentado o planeando
        var v = LocalPlayer.Rigidbody.velocity;
        v.y = 0;
        if (f.Grounded)
        {
            Trote += v.magnitude * dt;
            _aire = Time.time;
        }
        Cuerpo.Mide(Config.Cuatro.Value && f.Grounded && (v.magnitude > 3.2f || f._isRunning && v.magnitude > .8f)
        ? 1
        : 0);
        if (_veces != Veces)
            Rapidez(true);      // lo cambió en el panel
        if (Time.time > _vista)
        {
            _vista = Time.time + .1f;
            Escoger();
            Brinco(Meta == null && Junto(1.6f) == null);
        }
        if (brinca)
        {
            var a = Junto(1.6f);
            if (a != null)
            {
                _pide = -9;
                Agarrar(a);
                return;
            }
            Escoger();
            if (Meta != null)
            {
                Saltar();
                return;
            }
        }
        if (!f.Grounded && Time.time - _pide < .3f)
        {
            var a = Junto(1.3f);
            if (a != null)
            {
                _pide = -9;
                Agarrar(a);
            }
        }      // caer junto a un tronco y agarrarse
    }

    private static void EnTronco(float ws, float ad, bool corre, bool sostiene, float dt)
    {
        var y = LocalPlayer.Transform.position;
        if ((y - _antes).sqrMagnitude > 36)
        {
            Libre(Vector3.zero);
            A = null;
            E = Estado.Suelo;
            return;
        }      // lo movió un teletransporte
        if (Time.time > _busca - .1f)
        {
            var q = Arbol.En(A.Pie);
            if (q != null)
                A = q;
            else if (Arbol.Cerca.Count > 0 || Time.time > _busca)
            {
                Porque = "sin árbol";
                Vista.Avisar(T("Ese árbol ya no aguanta.", "That tree won't hold."));
                Soltar(Vector3.zero);
                return;
            }
        }
        float vel = ws > 0 ? (corre ? 5.2f : 3.1f) : ws < 0 ? (corre ? -9f : -3.6f) : 0;
        if (ws > 0 && corre && Config.Cansa.Value)
        {
            var vt = LocalPlayer.Vitals;
            if (vt.GetStamina() < 3)
                vel = 3.1f;
            else
                vt.SetStamina(vt.GetStamina() - 5 * dt);
        }
        _vh = Mathf.MoveTowards(_vh, vel, 22 * dt);
        float sube = _vh * dt;
        if (sube > 0
        && Physics.Raycast(y + Vector3.up * 1.7f, Vector3.up, out var techo, .5f + sube, _paredes == 0 ? Physics.DefaultRaycastLayers : _paredes, QueryTriggerInteraction.Ignore)
        && !techo.collider.CompareTag("Tree")
        && techo.collider.gameObject.layer != LocalPlayer.GameObject.layer)
        {
            sube = 0;
            _vh = 0;
        }
        float antes = H;
        H = Mathf.Min(H + sube, A.Tope - 1f);
        float dh = H - antes;
        Recorrido += Mathf.Abs(dh);
        A.Centro(H + 1, out float r);
        float mira = Vector3.Dot(LocalPlayer.MainCamTr.forward, Afuera(Ang));
        float va = ad * (corre ? 3.4f : 2.3f) / (r + Lejos);
        if (mira > .2f)
            va = -va;
        _va = Mathf.MoveTowards(_va, va, 24 * dt);
        float giro = _va * dt;
        Ang += giro;
        Recorrido += Mathf.Abs(giro) * (r + Lejos);
        if (Mathf.Abs(giro) > 1e-5f && mira < .2f)
            Cuerpo.Gira(-giro * Mathf.Rad2Deg);      // la vista acompaña la vuelta al tronco
        if (H < .12f && ws < 0)
        {
            Soltar(Vector3.zero);
            return;
        }
        LocalPlayer.Transform.position = Puesto(A, H, Ang);
        LocalPlayer.Rigidbody.position = LocalPlayer.Transform.position;
        Sonido.Trepa(Recorrido, A, H, _vh < -6);
        if (Time.time > _vista)
        {
            _vista = Time.time + .06f;
            Escoger();
        }
        if (Time.time - _pide < .35f || sostiene && LlegoHace > .16f)
        {
            Escoger();
            if (Meta != null)
                Saltar();
            else if (Time.time - _pide < .05f && mira > .1f)
            {
                var f = LocalPlayer.MainCamTr.forward;
                Soltar(new Vector3(f.x, Mathf.Clamp(f.y, -.2f, .5f) + .35f, f.z) * 7f);
                Sonido.Va("salta", y);
                _pide = -9;
            }
        }
    }

    private static void EnSalto(float dt)
    {
#if PRUEBA
        if (Congela >= 0 && Avance >= Congela) dt = 0;
#endif
        _t += dt;
        float s = Avance;
        var p = Vector3.Lerp(_de, _a, s) + Vector3.up * (4 * _alto * s * (1 - s));
        LocalPlayer.Transform.position = p;
        LocalPlayer.Rigidbody.position = p;
        if (s < 1)
            return;
        A = Meta;
        H = HMeta;
        Ang = AngMeta;
        Meta = null;
        E = Estado.Tronco;
        _antes = p;
        _vh = _va = 0;
        _llego = Time.time;
        _busca = Mathf.Min(_busca, Time.time + .02f);
        Sonido.Va("agarra", p + Vector3.up);
        Cuerpo.Golpe(_alto > 0 ? 1 : .4f);
    }
}
