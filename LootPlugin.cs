using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

/// <summary>Shops show everything they are allowed to sell, and loot is more often something new.</summary>
[BepInPlugin("de.mrkoby07.bhl.dropsandshops", "BHL Drops and Shops", "1.0.0")]
public class LootPlugin : BaseUnityPlugin
{
    /// <summary>Items that are finished in the game, but in no shop, drop or conversation.</summary>
    private static readonly string[] Forgotten = { "Jeweled Armlet", "Chaos Edge" };

    public static ConfigEntry<bool> Everything, Legendaries, PreferNew;
    public static ConfigEntry<float> Chance, Restock;

    private static ManualLogSource log;
    private void Awake()
    {
        log = Logger;
        Everything = Config.Bind("Shops", "Show everything", true, "Shops always have everything up to your level, without luck. Off: the game's own random choice.");
        Legendaries = Config.Bind("Shops", "Sell legendaries", true, "The last shop sells every legendary item.");
        Restock = Config.Bind("Shops", "Minutes until new goods", 5f, new ConfigDescription("5 is the game's own time.", new AcceptableValueRange<float>(0, 30)));
        PreferNew = Config.Bind("Loot", "Prefer new items", true, "Loot is something you don't own yet, as long as there is something left.");
        Chance = Config.Bind("Loot", "Equipment from enemies", 3f, new ConfigDescription("How much more often enemies drop equipment. 1 is the game's own chance, about 2 in 100.", new AcceptableValueRange<float>(1, 50)));

        var harmony = new Harmony(Info.Metadata.GUID);
        harmony.Patch(AccessTools.Method("Database:Awake"), postfix: Hook(nameof(AddForgotten)));
        harmony.Patch(AccessTools.Method("Database:randomizeMerchant"), postfix: Hook(nameof(Stock)));
        harmony.Patch(AccessTools.Method("MotherBrain_Map:generateMerchantInventory"), prefix: Hook(nameof(BeforeVisit)));
        harmony.Patch(AccessTools.Method("Target:Start"), postfix: Hook(nameof(RaiseChance)));
        foreach (var method in LootMethods()) harmony.Patch(method, prefix: Hook(nameof(BeforeLoot)), finalizer: Hook(nameof(AfterLoot)));
    }

    private static HarmonyMethod Hook(string name)
    {
        return new HarmonyMethod(typeof(LootPlugin), name);
    }

    /// <summary>Every place where the game picks a random item: picked up, opened or stolen, and the arena's reward.</summary>
    public static IEnumerable<MethodBase> LootMethods()
    {
        yield return AccessTools.Method("MotherBrain_Ground:Pickups");
        yield return AccessTools.Method("MotherBrain_Ground:executeFriendlyCommand");
        yield return AccessTools.Method("Target:steal");
        // The reward is given inside a coroutine, whose steps are a hidden class of their own.
        var reward = AccessTools.TypeByName("MotherBrain_Ground").GetNestedTypes(AccessTools.all).First(t => t.Name.StartsWith("$executeResponse$"));
        yield return AccessTools.Method(reward.GetNestedTypes(AccessTools.all).First(), "MoveNext");
    }

    private static Array Tiers(object database)
    {
        return (Array)Traverse.Create(database).Field("itemTiers").Field("tiers").GetValue();
    }

    /// <summary>Puts the forgotten items into their tier, so that shops and loot know them.</summary>
    public static void AddForgotten(object __instance)
    {
        var items = (Array)Traverse.Create(__instance).Field("items").GetValue();
        var tiers = Tiers(__instance).Cast<object>().Select(t => Traverse.Create(t).Field("member")).ToArray();
        for (var i = 0; i < items.Length; i++)
        {
            var item = Traverse.Create(items.GetValue(i));
            if (!Forgotten.Contains(item.Field("itemName").GetValue<string>()) || tiers.Any(t => t.GetValue<int[]>().Contains(i))) continue;
            var tier = tiers[Convert.ToInt32(item.Field("priceTier").GetValue())];
            tier.SetValue(tier.GetValue<int[]>().Concat(new[] { i }).ToArray());
        }
    }

    /// <summary>Adds to what the game chose, and never takes anything away. So other mods can do the same.</summary>
    public static void Stock(object __instance, int whichMerchant)
    {
        var database = Traverse.Create(__instance);
        var items = (Array)database.Field("items").GetValue();
        var shops = (Array)database.Field("merchants").Field("merchants").GetValue();
        var shop = Traverse.Create(shops.GetValue(whichMerchant));
        var stock = shop.Field("inventory").GetValue<int[]>();
        var limit = shop.Field("merchandiseTier").GetValue<int>();
        var tiers = Tiers(__instance);

        var level = database.Field("LVL").GetValue<int>();
        var own = 0;
        for (var i = 0; i < tiers.Length; i++)
            if (level >= Traverse.Create(tiers.GetValue(i)).Field("levelRange").GetValue<Vector2>().x) own = i;
        var last = shops.Cast<object>().Max(s => Traverse.Create(s).Field("merchandiseTier").GetValue<int>());

        for (var i = 0; i < tiers.Length; i++)
        {
            var strongest = i == tiers.Length - 1;
            if (!(strongest ? Legendaries.Value && limit == last : Everything.Value && i <= own && i < limit)) continue;
            foreach (var number in Traverse.Create(tiers.GetValue(i)).Field("member").GetValue<int[]>())
            {
                var item = Traverse.Create(items.GetValue(number));
                if (!item.Field("notOnMerchants").GetValue<bool>() && Sells(shop, item.Field("itemType").GetValue().ToString())) stock[number] = 1;
            }
        }
        log.LogInfo("Shop " + whichMerchant + " now sells " + stock.Count(n => n > 0) + " different items");
    }

    // A shop that never has a kind of item keeps not having it. Zero still means 1 in 101 in the game's dice.
    private static bool Sells(Traverse shop, string type)
    {
        var chance = shop.Field(type == "trinket" ? "trinketChance" : type.EndsWith("Armor") ? "armorChance" : "weaponChance").GetValue<Vector3>();
        return Mathf.Max(chance.x, Mathf.Max(chance.y, chance.z)) > 0;
    }

    public static void BeforeVisit(object __instance)
    {
        foreach (var shop in (Array)Traverse.Create(__instance).Field("DB").Field("merchants").Field("merchants").GetValue())
        {
            Traverse.Create(shop).Field("timeToRestock").SetValue(Restock.Value * 60);
            var timer = Traverse.Create(shop).Field("timer");
            if (timer.GetValue<float>() > Restock.Value * 60) timer.SetValue(Restock.Value * 60);
        }
    }

    /// <summary>Raises the chance of equipment. The game rolls 0 to 100 and compares, so "1" really is 2 in 101.</summary>
    public static void RaiseChance(object __instance)
    {
        var target = Traverse.Create(__instance);
        if (target.Field("container").GetValue<bool>()) return;
        foreach (var entry in (Array)target.Field("drops").GetValue())
        {
            var drop = Traverse.Create(entry);
            var type = drop.Field("dropType").GetValue().ToString();
            if (type != "item" && type != "itemTier" && type != "levelAppropriateLoot") continue;
            var chance = drop.Field("chance");
            if (chance.GetValue<float>() < 100) chance.SetValue(Mathf.Min(100, (chance.GetValue<float>() + 1) * Chance.Value - 1));
        }
    }

    /// <summary>
    /// While the game picks an item, its lists only hold what the player doesn't own.
    /// They are put back right after, even if something goes wrong in between.
    /// </summary>
    public static void BeforeLoot(object __instance, MethodBase __originalMethod, out int[][] __state)
    {
        __state = null;
        if (!PreferNew.Value) return;
        // Picking up is checked every frame, but the game only looks five times a second.
        if (__originalMethod.Name == "Pickups" && Traverse.Create(__instance).Field("pickupPulse").GetValue<float>() > Time.deltaTime) return;

        var database = FindObjectOfType(AccessTools.TypeByName("Database"));
        if (database) __state = OnlyNew(database);
    }

    public static int[][] OnlyNew(object database)
    {
        var quantity = AccessTools.Field(AccessTools.TypeByName("Item"), "quantity");
        var items = (Array)Traverse.Create(database).Field("items").GetValue();
        var tiers = Tiers(database);
        var before = new int[tiers.Length][];
        for (var i = 0; i < tiers.Length; i++)
        {
            var member = Traverse.Create(tiers.GetValue(i)).Field("member");
            before[i] = member.GetValue<int[]>();
            var missing = before[i].Where(n => (int)quantity.GetValue(items.GetValue(n)) == 0).ToArray();
            if (missing.Length > 0) member.SetValue(missing);
        }
        return before;
    }

    public static void AfterLoot(int[][] __state)
    {
        if (__state == null) return;
        var tiers = Tiers(FindObjectOfType(AccessTools.TypeByName("Database")));
        for (var i = 0; i < tiers.Length; i++) Traverse.Create(tiers.GetValue(i)).Field("member").SetValue(__state[i]);
    }
}
