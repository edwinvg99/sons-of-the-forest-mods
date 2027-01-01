// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que se cocina en la olla del juego con lo que da el huerto: cada cosa sola, y las mezclas, que llenan más.
using System;
using System.Collections.Generic;
using RedLoader;
using Sons.Gameplay.Cooking;
using Sons.Items.Core;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.Localization;
using static Comun.Idioma;
using Tipo = Sons.Items.Core.StatEffect.Types;
namespace Agricultura;

internal static class Recetas
{
    private sealed class Olla
    {
        internal string Clave, Es, En;
        internal int Hash;
        internal (int Id, int N)[] De;
        internal (Tipo T, float N, int Nivel)[] Da /* con nivel (1 a 3) es un potenciador de cocina: dura horas y sale con su ícono */;
        internal Color Color;
        internal float Dura = 3, Brillo = .35f;
        internal int Icono;
        internal CookingRecipe R;
    }

    /// <summary>Para la guía: qué lleva cada comida de olla y qué da.</summary>
    internal static IEnumerable<(string Es, string En, int Icono, (int, int)[] De, string Da)> ParaGuia()
    {
        foreach (var o in _ollas)
        {
            var l = new List<string>();
            foreach (var (t, n, nivel) in o.Da)
            {
                string s = t switch { Tipo.Fullness => (Chino ? $"饱食 {n}%" : T($"llena {n}%", $"food {n}%")), Tipo.Hydration => (Chino ? $"水分 {n}%" : T($"quita sed {n}%", $"water {n}%")), Tipo.Health => (Chino ? $"治疗 {n}" : T($"cura {n}", $"heals {n}")), Tipo.Stamina => Chino ? $"体力 {n}%" : T($"energía {n}%", $"energy {n}%"), Tipo.Rest => null, Tipo.ThermalRating => T("abriga", "warmth"), Tipo.StrengthBoostModifier => T("fuerza", "strength"), Tipo.TreeChopBoostModifier => T("tala", "chopping"), _ => null };
                if (s != null)
                    l.Add(s);
            }
            string q = string.Join(", ", l);
            yield return (o.Es, o.En, o.Icono, o.De, q.Length > 0 ? char.ToUpper(q[0]) + q[1..] + "." : "");
        }
    }

    // Primero lo de una sola cosa: con lo que se tenga ya hay comida. Las mezclas llenan más.
    private static readonly Olla[] _ollas = {
        new() { Clave = "Aguapanela", Es = "Aguapanela", En = "Aguapanela", Hash = 217060001, Icono = Objetos.Panela, De = new[] { (Objetos.Panela, 1) }, Da = new[] { (Tipo.Hydration, 100f, 0), (Tipo.Fullness, 15f, 0), (Tipo.Stamina, 50f, 0), (Tipo.Rest, 50f, 0), (Tipo.ThermalRating, 30f, 3), (Tipo.ComfortRating, 20f, 2) }, Color = new(.31f, .125f, .024f, .88f), Brillo = .2f, Dura = 4 },
        new() { Clave = "PapasCocidas", Es = "Papas cocidas", En = "Boiled potatoes", Hash = 217070002, Icono = Objetos.Papa, De = new[] { (Objetos.Papa, 2) }, Da = new[] { (Tipo.Fullness, 60f, 0), (Tipo.Hydration, 15f, 0), (Tipo.Health, 10f, 0), (Tipo.Stamina, 40f, 0), (Tipo.Rest, 40f, 0) }, Color = new(.62f, .50f, .22f, .90f) },
        new() { Clave = "MazorcaCocida", Es = "Mazorca cocida", En = "Boiled corn", Hash = 217140001, Icono = Objetos.Maiz, De = new[] { (Objetos.Maiz, 2) }, Da = new[] { (Tipo.Fullness, 55f, 0), (Tipo.Hydration, 20f, 0), (Tipo.Stamina, 35f, 0), (Tipo.Rest, 35f, 0) }, Color = new(.74f, .56f, .12f, .86f) },
        new() { Clave = "FrijolesSencillos", Es = "Fríjoles sencillos", En = "Plain beans", Hash = 217110003, Icono = Objetos.Frijol, De = new[] { (Objetos.Frijol, 2) }, Da = new[] { (Tipo.Fullness, 60f, 0), (Tipo.Hydration, 20f, 0), (Tipo.Health, 10f, 0), (Tipo.Stamina, 35f, 0), (Tipo.Rest, 35f, 0), (Tipo.StrengthBoostModifier, 2f, 1) }, Color = new(.26f, .085f, .04f, .97f) },
        new() { Clave = "SopaDeTomate", Es = "Sopa de tomate", En = "Tomato soup", Hash = 217080001, Icono = Objetos.Tomate, De = new[] { (Objetos.Tomate, 3) }, Da = new[] { (Tipo.Fullness, 45f, 0), (Tipo.Hydration, 80f, 0), (Tipo.Health, 15f, 0), (Tipo.Stamina, 25f, 0), (Tipo.Rest, 25f, 0), (Tipo.ThermalRating, 20f, 2) }, Color = new(.62f, .11f, .04f, .97f) },
        new() { Clave = "CremaDeZanahoria", Es = "Crema de zanahoria", En = "Carrot cream soup", Hash = 217120001, Icono = Objetos.Zanahoria, De = new[] { (Objetos.Zanahoria, 3) }, Da = new[] { (Tipo.Fullness, 55f, 0), (Tipo.Hydration, 50f, 0), (Tipo.Health, 20f, 0), (Tipo.Stamina, 30f, 0), (Tipo.Rest, 30f, 0), (Tipo.ComfortRating, 15f, 1) }, Color = new(.80f, .31f, .04f, .98f) },
        new() { Clave = "SopaDeCebolla", Es = "Sopa de cebolla", En = "Onion soup", Hash = 217130002, Icono = Objetos.Cebolla, De = new[] { (Objetos.Cebolla, 3) }, Da = new[] { (Tipo.Fullness, 45f, 0), (Tipo.Hydration, 50f, 0), (Tipo.Health, 15f, 0), (Tipo.Stamina, 25f, 0), (Tipo.Rest, 25f, 0), (Tipo.ThermalRating, 25f, 2) }, Color = new(.60f, .42f, .16f, .90f) },
        new() { Clave = "CremaDeAhuyama", Es = "Crema de ahuyama", En = "Pumpkin cream soup", Hash = 217090001, Icono = Objetos.Ahuyama, De = new[] { (Objetos.Ahuyama, 1) }, Da = new[] { (Tipo.Fullness, 75f, 0), (Tipo.Hydration, 40f, 0), (Tipo.Health, 20f, 0), (Tipo.Stamina, 40f, 0), (Tipo.Rest, 40f, 0), (Tipo.ComfortRating, 20f, 2) }, Color = new(.78f, .38f, .05f, .98f) },
        new() { Clave = "GuarapoCaliente", Es = "Guarapo caliente", En = "Hot cane juice", Hash = 217060002, Icono = Objetos.Cana, De = new[] { (Objetos.Cana, 2) }, Da = new[] { (Tipo.Hydration, 90f, 0), (Tipo.Fullness, 10f, 0), (Tipo.Stamina, 50f, 0), (Tipo.Rest, 50f, 0), (Tipo.ThermalRating, 15f, 1) }, Color = new(.55f, .46f, .16f, .84f), Brillo = .2f },
        new() { Clave = "CaldoDeAji", Es = "Caldo de ají", En = "Chili broth", Hash = 217130003, Icono = Objetos.Aji, De = new[] { (Objetos.Aji, 2) }, Da = new[] { (Tipo.Hydration, 40f, 0), (Tipo.Fullness, 10f, 0), (Tipo.Stamina, 60f, 0), (Tipo.Rest, 60f, 0), (Tipo.ThermalRating, 45f, 3) }, Color = new(.66f, .14f, .04f, .88f), Brillo = .28f, Dura = 4 },
        new() { Clave = "SopaDeVerduras", Es = "Sopa de verduras", En = "Vegetable soup", Hash = 217150001, Icono = Objetos.Zanahoria, De = new[] { (Objetos.Papa, 1), (Objetos.Zanahoria, 1), (Objetos.Cebolla, 1) }, Da = new[] { (Tipo.Fullness, 75f, 0), (Tipo.Hydration, 60f, 0), (Tipo.Health, 25f, 0), (Tipo.Stamina, 45f, 0), (Tipo.Rest, 45f, 0), (Tipo.ComfortRating, 15f, 1) }, Color = new(.66f, .40f, .10f, .93f), Dura = 4 },
        new() { Clave = "Mazamorra", Es = "Mazamorra con panela", En = "Sweet corn porridge", Hash = 217140002, Icono = Objetos.Maiz, De = new[] { (Objetos.Maiz, 2), (Objetos.Panela, 1) }, Da = new[] { (Tipo.Fullness, 80f, 0), (Tipo.Hydration, 50f, 0), (Tipo.Stamina, 60f, 0), (Tipo.Rest, 60f, 0) }, Color = new(.82f, .70f, .40f, .96f), Dura = 4 },
        new() { Clave = "Sancocho", Es = "Sancocho", En = "Sancocho stew", Hash = 217070001, Icono = Objetos.Papa, De = new[] { (Objetos.Papa, 2), (Objetos.Maiz, 1), (433, 1) }, Da = new[] { (Tipo.Fullness, 100f, 0), (Tipo.Hydration, 60f, 0), (Tipo.Health, 40f, 0), (Tipo.Stamina, 70f, 0), (Tipo.Rest, 70f, 0), (Tipo.StrengthBoostModifier, 3f, 2), (Tipo.TreeChopBoostModifier, 10f, 2) }, Color = new(.58f, .44f, .18f, .92f), Dura = 5 },
        new() { Clave = "Frijoles", Es = "Fríjoles", En = "Bean stew", Hash = 217110001, Icono = Objetos.Frijol, De = new[] { (Objetos.Frijol, 3), (Objetos.Cebolla, 1) }, Da = new[] { (Tipo.Fullness, 85f, 0), (Tipo.Hydration, 30f, 0), (Tipo.Health, 25f, 0), (Tipo.Stamina, 50f, 0), (Tipo.Rest, 50f, 0), (Tipo.StrengthBoostModifier, 2f, 1) }, Color = new(.24f, .075f, .035f, .98f), Dura = 4 },
        new() { Clave = "FrijolesConCarne", Es = "Fríjoles con carne", En = "Beans with meat", Hash = 217110002, Icono = Objetos.Frijol, De = new[] { (Objetos.Frijol, 2), (Objetos.Zanahoria, 1), (433, 1) }, Da = new[] { (Tipo.Fullness, 100f, 0), (Tipo.Hydration, 30f, 0), (Tipo.Health, 40f, 0), (Tipo.Stamina, 70f, 0), (Tipo.Rest, 70f, 0), (Tipo.StrengthBoostModifier, 4f, 3) }, Color = new(.30f, .11f, .04f, .98f), Dura = 6 },
        new() { Clave = "CaldoPicante", Es = "Caldo picante", En = "Spicy broth", Hash = 217130001, Icono = Objetos.Aji, De = new[] { (Objetos.Papa, 2), (Objetos.Cebolla, 1), (Objetos.Aji, 1) }, Da = new[] { (Tipo.Fullness, 75f, 0), (Tipo.Hydration, 50f, 0), (Tipo.Stamina, 65f, 0), (Tipo.Rest, 65f, 0), (Tipo.ThermalRating, 45f, 3) }, Color = new(.64f, .20f, .05f, .92f), Brillo = .28f, Dura = 6 } };

    internal static void EnElMundo()
    {
        try
        {
            var db = LocalPlayer.Vitals._cookingRecipeDatabase;
            CookingRecipe molde = null;
            for (int i = 0; i < db._recipes.Count; i++)
                if (db._recipes[i].name == "FishSoup")
                    molde = db._recipes[i];
            if (molde == null)
                throw new Exception("no encuentro la sopa de pescado");
            int nuevas = 0;
            foreach (var o in _ollas)
            {
                if (o.R == null)
                {
                    var r = UnityEngine.Object.Instantiate(molde);
                    r.name = "Agro_" + o.Clave;
                    r.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    r._hashId = o.Hash;
                    r._icon = Objetos.De(o.Icono).Datos._uiData._icon;
                    r._completedColor = o.Color;
                    r._completedSpecularColor = o.Color * o.Brillo;
                    r._cookingBuffDuration = o.Dura;
                    string clave = "AGRO_" + o.Clave.ToUpperInvariant();
                    LocalizationTools.ItemsTable.AddEntry(clave, T(o.Es, o.En));
                    r._displayName = new LocalizedString(LocalizationTools.ItemsTable.TableCollectionName, clave);
                    var l = new Il2CppSystem.Collections.Generic.List<CookingRecipe.CookingIngredient>();
                    foreach (var (id, n) in o.De) l.Add(new CookingRecipe.CookingIngredient { ItemId = id, Count = n });
                    r._ingredients = l;
                    var e = new Il2CppSystem.Collections.Generic.List<StatEffect>();
                    foreach (var (t, n, b) in o.Da) e.Add(Sazon.E(t, n, b));
                    r._statEffects = e;
                    o.R = r;
                }
                if (db.FindRecipeById(o.Hash) == null)
                {
                    db._recipes.Add(o.R);
                    nuevas++;
                }
            }
            Guardables();
            RLog.Msg($"[Agro] recetas de olla: {nuevas} nuevas de {_ollas.Length}");
        }
        catch (Exception ex) { RLog.Error("[Agro] recetas de olla: " + ex); }
    }

    /// <summary>La olla que se lleva encima busca su receta en otra lista del juego, al cargar la partida y al recibirla por la red. Si no está ahí, la sopa vuelve convertida en agua.</summary>
    private static void Guardables()
    {
        var l = ItemDatabaseManager.StatRecipes;
        if (l == null)
        {
            RLog.Warning("[Agro] el juego no dio su lista de bebidas: la sopa de una olla en la mochila no se guardaría");
            return;
        }
        foreach (var o in _ollas)
            if (o.R != null && !l.Contains(o.R))
                l.Add(o.R);
    }

    /// <summary>Al salir se quitan: el juego comparte la lista entre mundos.</summary>
    internal static void Olvidar()
    {
        try
        {
            foreach (var db in Resources.FindObjectsOfTypeAll<CookingRecipeDatabase>())
                foreach (var o in _ollas)
                    if (o.R != null)
                        db._recipes.Remove(o.R);
            var l = ItemDatabaseManager.StatRecipes;
            if (l != null)
                foreach (var o in _ollas)
                    if (o.R != null)
                        l.Remove(o.R);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] recetas, al salir: " + ex.Message);
        }
    }
}
