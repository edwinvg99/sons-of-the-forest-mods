// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Nombres y explicaciones, en español y en inglés.
using UnityEngine;
using static Comun.Idioma;
namespace NocheRoja;

internal static class Textos
{
    internal static string De(Jefe j) =>
        j switch { Jefe.Ponzona => T("Ponzoña", "Venom"), Jefe.Relampago => T("Relámpago", "Lightning"), Jefe.Llamadora => T("La Llamadora", "The Caller"), Jefe.Brasa => T("Brasa", "Ember"), Jefe.Devorador => T("El Devorador", "The Devourer"), _ => "" };

    internal static string Poder(Jefe j) => j switch
    {
        Jefe.Ponzona => T("Deja nubes de veneno donde estás parado. No te quedes quieto.", "Leaves poison clouds where you stand. Keep moving."),
        Jefe.Relampago => T("Corre más que nadie y marca el suelo: ahí cae un rayo.", "Faster than anyone. It marks the ground, and lightning strikes there."),
        Jefe.Llamadora => T("Llama refuerzos de las tumbas mientras siga viva.", "Calls reinforcements from the graves while it lives."),
        Jefe.Brasa => T("Prende el suelo a tu alrededor. Sal del círculo.", "Sets the ground around you on fire. Get out of the circle."),
        Jefe.Devorador => T("Se cura con cada mordida y golpea el suelo con todo su peso.", "Heals with every bite and slams the ground with all its weight."),
        _ => ""
    };

    internal static string Reliquia(Jefe j) =>
        j switch { Jefe.Ponzona => T("Colmillo", "Fang"), Jefe.Relampago => T("Chispa", "Spark"), Jefe.Llamadora => T("Campanilla", "Bell"), Jefe.Brasa => T("Carbón vivo", "Live coal"), Jefe.Devorador => T("Corazón", "Heart"), _ => "" };
    internal static string De(Encanto e) =>
        e switch { Encanto.Veneno => T("Veneno", "Poison"), Encanto.Rayo => T("Rayo en cadena", "Chain lightning"), Encanto.Segador => T("Segador", "Reaper"), Encanto.Fuego => T("Fuego", "Fire"), Encanto.Sangre => T("Sangre", "Blood"), Encanto.Explosion => T("Explosiva", "Explosive"), Encanto.Hielo => T("Hielo", "Frost"), _ => T("Sin encantar", "Not enchanted") };

    internal static string Hace(Encanto e, int n)
    {
        var h = Motor.Hace(e, n);
        return e switch
        {
            Encanto.Veneno => (Comun.Idioma.Chino
                ? $"{h.Dura:F0} 秒内造成 {h.Dano:F0} 伤害"
                : T($"{h.Dano:F0} de daño en {h.Dura:F0} segundos", $"{h.Dano:F0} damage over {h.Dura:F0} seconds")),
            Encanto.Rayo => (Comun.Idioma.Chino
                ? $"{h.Dano:F0} 伤害，再跳跃到 {h.Saltos} 个敌人"
                : T($"{h.Dano:F0} de daño y salta a {h.Saltos} más", $"{h.Dano:F0} damage, jumps to {h.Saltos} more")),
            Encanto.Segador => (Comun.Idioma.Chino
                ? $"直接解决生命低于 {h.Vida * 100:F0}% 的敌人"
                : T($"Remata al que baje del {h.Vida * 100:F0} % de vida", $"Finishes anyone below {h.Vida * 100:F0}% health")),
            Encanto.Fuego => (Comun.Idioma.Chino
                ? $"{h.Dano:F0} 伤害，燃烧 {h.Dura:F0} 秒"
                : T($"{h.Dano:F0} de daño y arde {h.Dura:F0} segundos", $"{h.Dano:F0} damage, burns for {h.Dura:F0} seconds")),
            Encanto.Sangre => (Comun.Idioma.Chino
                ? $"每次命中恢复 {h.Vida:0.#} 生命"
                : T($"Recuperas {h.Vida:0.#} de vida por golpe", $"Restores {h.Vida:0.#} health per hit")),
            Encanto.Explosion => (Comun.Idioma.Chino
                ? $"落点爆炸，{h.Vida:0.#} 米内最多 {h.Dano:F0} 伤害"
                : T($"Estalla donde caiga: hasta {h.Dano:F0} de daño a {h.Vida:0.#} m", $"Bursts where it lands: up to {h.Dano:F0} damage within {h.Vida:0.#} m")),
            Encanto.Hielo => (Comun.Idioma.Chino
                ? $"{h.Dano:F0} 伤害，减速 {h.Dura:F0} 秒"
                : T($"{h.Dano:F0} de daño y queda lento {h.Dura:F0} segundos", $"{h.Dano:F0} damage and slows for {h.Dura:F0} seconds")),
            _ => ""
        };
    }

    internal static Color Color_(byte k) =>
        k switch { 1 => new(.50f, .86f, .30f), 2 => new(.45f, .72f, 1f), 3 => new(.80f, .62f, .95f), 4 => new(1f, .52f, .18f), 5 => new(.95f, .24f, .24f), 6 => new(1f, .78f, .35f), 7 => new(.55f, .95f, 1f), _ => new(.7f, .68f, .62f) };
    /// <summary>Las miras que agrega otro mod vienen sin traducir.</summary>
    internal static string Cosa(int id) =>
        id switch { 350 => T("Mira de punto rojo", "Red dot sight"), 384 => T("Mira holográfica", "Holographic sight"), 470 => T("Mira de precisión", "Precision scope"), _ => Comun.Modelos.Nombre(id) };
    internal static string Romano(int n) => n switch { 1 => "I", 2 => "II", 3 => "III", _ => "" };
    internal static string Tumba(int c) =>
        c switch { 1 => T("Tumba inquieta", "Restless grave"), 2 => T("Tumba maldita", "Cursed grave"), _ => T("Cripta del condenado", "Crypt of the damned") };
    internal static string Botin(int c) =>
        c switch { 1 => T("Munición y medicinas", "Ammo and medicine"), 2 => T("Mucha munición, explosivos y quizá un accesorio", "Lots of ammo, explosives and maybe an attachment"), _ => T("Un accesorio de arma seguro, explosivos y una reliquia", "A guaranteed weapon attachment, explosives and a relic") };

    /// <summary>Hacia dónde queda. En el juego el norte es +Z.</summary>
    internal static string Rumbo(float dx, float dz)
    {
        string[] n = { T("norte", "north"), T("noreste", "northeast"), T("este", "east"), T("sureste", "southeast"), T("sur", "south"), T("suroeste", "southwest"), T("oeste", "west"), T("noroeste", "northwest") };
        float a = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
        return n[((int)Mathf.Round(a / 45f) + 8) % 8];
    }

    internal static string Metros(float d) => d < 1000 ? $"{d:F0} m" : $"{d / 1000:F1} km";
}
