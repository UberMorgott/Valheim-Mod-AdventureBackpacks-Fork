using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Components;
using AdventureBackpacks.Extensions;
using AdventureBackpacks.Features;
using HarmonyLib;

namespace AdventureBackpacks.Patches;


public static class InventoryPatches
{
    private static bool _movingItemBetweenContainers;
    private static bool _droppingOutside;
    public static bool IsDoingCrafting = false;
    private static BackpackComponent _savedBackpackData = null;

    private static readonly Queue<KeyValuePair<ItemDrop.ItemData, DateTime>> ItemsAddedQueue = new();

    private static bool IsItemFromQueue(this ItemDrop.ItemData item)
    {
        foreach (var entry in ItemsAddedQueue)
        {
            if (entry.Key.Equals(item))
            {
                AdventureBackpacks.Log.Debug($"Item {item.m_shared.m_name} Found!");
                return true;
            }
        }
        AdventureBackpacks.Log.Debug($"Item Not Found!");
        return false;
    }

    public static void ProcessItemsAddedQueue()
    {
        while (ItemsAddedQueue.Count > 0 && DateTime.Now.Subtract(ItemsAddedQueue.Peek().Value).TotalSeconds > 0.5)
        {
            AdventureBackpacks.Log.Debug($"Process Cache Removing {ItemsAddedQueue.Peek().Key.m_shared.m_name} for Date {ItemsAddedQueue.Peek().Value.ToString()} with a difference of {DateTime.Now.Subtract(ItemsAddedQueue.Peek().Value).TotalSeconds.ToString()} total seconds.");
            ItemsAddedQueue.Dequeue();
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.Changed))]
    static class InventoryChangedPatch
    {
        private static bool _propagatingInventoryChanged;

        // Mirrors Player.OnInventoryChanged so items routed straight into the equipped backpack
        // (auto-store, overflow, crafting output, container transfer) unlock recipes/trophies/tutorials.
        private static void RegisterBackpackItems(Player player, Inventory backpackInventory)
        {
            if (player == null || player.m_isLoading || backpackInventory == null)
                return;

            var allItems = backpackInventory.GetAllItems();
            if (allItems == null)
                return;

            var playerProfile = Game.instance != null ? Game.instance.GetPlayerProfile() : null;
            for (var i = 0; i < allItems.Count; i++)
            {
                var item = allItems[i];
                if (item?.m_shared == null)
                    continue;

                player.AddKnownItem(item);

                if (playerProfile != null)
                {
                    var isPickedUpTrophy = item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy && item.m_pickedUp;
                    if (!item.m_pickedUp)
                    {
                        item.m_pickedUp = true;
                        playerProfile.IncrementStat(PlayerStatType.ItemsPickedUp);
                        playerProfile.IncrementStatItemPickup(item.m_shared.m_name, item.m_stack, item.m_cheated);
                    }
                    else if (isPickedUpTrophy && playerProfile.m_playerStats != null)
                    {
                        var difficultyIndex = Achievements.GetCurrentAchievementDifficultyIndex();
                        var missingInBase = playerProfile.m_playerStats.Length > 1
                            && playerProfile.m_playerStats[1]?.m_itemPickupStats != null
                            && !playerProfile.m_playerStats[1].m_itemPickupStats.ContainsKey(item.m_shared.m_name);
                        var missingInDifficulty = difficultyIndex >= 0
                            && difficultyIndex < playerProfile.m_playerStats.Length
                            && playerProfile.m_playerStats[difficultyIndex]?.m_itemPickupStats != null
                            && !playerProfile.m_playerStats[difficultyIndex].m_itemPickupStats.ContainsKey(item.m_shared.m_name);
                        if (missingInBase || missingInDifficulty)
                        {
                            playerProfile.IncrementStat(PlayerStatType.ItemsPickedUp);
                            playerProfile.IncrementStatItemPickup(item.m_shared.m_name, item.m_stack, item.m_cheated);
                        }
                    }
                }

                var itemName = item.m_shared.m_name;
                if (itemName == "$item_hammer")
                    player.ShowTutorial("hammer");
                else if (itemName == "$item_hoe")
                    player.ShowTutorial("hoe");
                else if (itemName == "$item_bellfragment")
                    player.ShowTutorial("bellfragment");
                else if (itemName == "$item_pickaxe_antler")
                    player.ShowTutorial("pickaxe");
                else if (itemName != null && itemName.CustomStartsWith("$item_shield"))
                    player.ShowTutorial("shield");
                else if (itemName != null && itemName.CustomStartsWith("$item_mold"))
                    player.ShowTutorial("mold");
                else if (itemName == "$item_frozenking_drop")
                    player.ShowTutorial("sacrificialblood");

                if (itemName == "$item_trophy_eikthyr")
                    player.ShowTutorial("boss_trophy");

                if (itemName == "$item_wishbone")
                    player.ShowTutorial("wishbone");
                else if (itemName == "$item_copperore" || itemName == "$item_tinore")
                    player.ShowTutorial("ore");
                else if (item.m_shared.m_food > 0f || item.m_shared.m_foodStamina > 0f)
                    player.ShowTutorial("food");
                else if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trinket)
                    player.ShowTutorial("trinket");
            }
        }

        private static void PropagateOnInventoryChanged(Player player, Inventory backpackInventory)
        {
            if (player == null || player.m_isLoading || backpackInventory == null || _propagatingInventoryChanged)
                return;

            _propagatingInventoryChanged = true;
            try
            {
                RegisterBackpackItems(player, backpackInventory);
                player.OnInventoryChanged();
            }
            finally
            {
                _propagatingInventoryChanged = false;
            }
        }

        static void Postfix(Inventory __instance)
        {
            if (__instance == null || Player.m_localPlayer == null)
                return;

            var player = Player.m_localPlayer;
            // If the inventory changed belongs to a backpack...
            if (__instance.IsBackPackInventory())
            {
                AdventureBackpacks.Log.Debug($"#### Patch Inventory Changed: {__instance.m_name} (HashCode: {__instance.GetHashCode().ToString()}, Slots: {__instance.m_inventory.Count.ToString()})");

                if (player.IsBackpackEquipped())
                {
                    var backpack = player.GetEquippedBackpack();
                    if (backpack != null)
                    {
                        var bpInventory = backpack.GetInventory();
                        AdventureBackpacks.Log.Debug($"########################################");
                        AdventureBackpacks.Log.Debug($"####       Inventory.Changed       #####");
                        AdventureBackpacks.Log.Debug($"Changed Inventory: {__instance.m_name} (HashCode: {__instance.GetHashCode().ToString()})");
                        AdventureBackpacks.Log.Debug($"Backpack Item: {backpack.Item?.m_shared?.m_name}");
                        AdventureBackpacks.Log.Debug($"Backpack Inventory: {bpInventory?.m_name} (HashCode: {bpInventory?.GetHashCode().ToString()})");
                        AdventureBackpacks.Log.Debug($"########################################");

                        if (bpInventory == __instance)
                        {
                            AdventureBackpacks.Log.Debug($"#### Before Save BackpackComponent Inventory Count: {bpInventory.m_inventory.Count.ToString()}");
                            if (backpack.IsLoadingInventory)
                            {
                                AdventureBackpacks.Log.Debug($"Bypassing Save - Inventory Is Loading ----->");
                            }
                            else
                            {
                                backpack.Save(__instance);
                                PropagateOnInventoryChanged(player, __instance);
                            }
                            AdventureBackpacks.Log.Debug($"#### After Save BackpackComponent Inventory Count: {bpInventory.m_inventory.Count.ToString()}");
                        }
                        else
                        {
                            // The changed instance is not the component's current one: another mod still holds the
                            // player Container's instance, or it belongs to a carried (unequipped) backpack.
                            var backpackContainer = player.gameObject.GetComponent<Container>();
                            if (backpackContainer != null && backpackContainer.m_inventory == __instance)
                            {
                                backpack.SetInventory(__instance);
                                if (!backpack.IsLoadingInventory)
                                    PropagateOnInventoryChanged(player, __instance);
                            }
                            else
                            {
                                var allItems = player.GetInventory()?.GetAllItems();
                                ItemDrop.ItemData matchingBackpack = null;
                                if (allItems != null)
                                {
                                    foreach (var item in allItems)
                                    {
                                        if (item.IsBackpack() && item.GetBackpackComponent()?.GetInventory() == __instance)
                                        {
                                            matchingBackpack = item;
                                            break;
                                        }
                                    }
                                }
                                if (matchingBackpack != null)
                                {
                                    var comp = matchingBackpack.GetBackpackComponent();
                                    if (comp != null && !comp.IsLoadingInventory)
                                        comp.Save(__instance);
                                }
                            }
                        }
                    }
                    else
                    {
                        AdventureBackpacks.Log.Warning($"#### Player.IsBackpackEquipped() was true, but GetEquippedBackpack() returned null!");
                    }
                }
            }
        }
    }

    // Include PieceTables of tools stored in the equipped backpack so Player.UpdateKnownRecipesList unlocks pieces.
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.GetAllPieceTables))]
    static class GetAllPieceTablesPatch
    {
        static void Postfix(Inventory __instance, List<PieceTable> tables)
        {
            var player = Player.m_localPlayer;
            if (__instance == null || tables == null || player == null || __instance != player.GetInventory())
                return;

            if (!player.IsBackpackEquipped())
                return;

            var bpInventory = player.GetEquippedBackpack()?.GetInventory();
            if (bpInventory == null || bpInventory == __instance || bpInventory.m_inventory == null)
                return;

            for (var i = 0; i < bpInventory.m_inventory.Count; i++)
            {
                var item = bpInventory.m_inventory[i];
                if (item?.m_shared?.m_buildPieces != null && !tables.Contains(item.m_shared.m_buildPieces))
                    tables.Add(item.m_shared.m_buildPieces);
            }
        }
    }

    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnDropOutside))]
    [HarmonyPriority(Priority.First)]
    static class OnDropOutsideItemPatch
    {
        static void Prefix(InventoryGui __instance)
        {
            if (__instance == null || __instance.m_dragItem == null)
                return;

            if (__instance.m_dragItem.IsBackpack() && __instance.m_dragItem.m_stack == 0)
                __instance.m_dragItem.m_stack = 1;

            _droppingOutside = true;
        }

        static void Postfix()
        {
            _droppingOutside = false;
        }
    }

    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.DropItem), new[] { typeof(Inventory), typeof(ItemDrop.ItemData), typeof(int) })]
    [HarmonyPriority(Priority.First)]
    static class HumanoidDropItemPatch
    {
        static void Prefix(ItemDrop.ItemData item)
        {
            _droppingOutside = true;
        }

        static void Postfix()
        {
            _droppingOutside = false;
        }
    }


    [HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveItem), new[] { typeof(ItemDrop.ItemData) })]
    [HarmonyPriority(Priority.First)]
    static class RemoveItem1Patch
    {
        static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
        {
            if (item == null || __instance == null)
                return true;
            if (!RemoveItemPrefix(__instance, item))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveItem), new[] { typeof(ItemDrop.ItemData), typeof(int) })]
    [HarmonyPriority(Priority.First)]
    static class RemoveItem2Patch
    {
        static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
        {
            if (item == null || __instance == null)
                return true;
            if (!RemoveItemPrefix(__instance, item))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveOneItem), new[] { typeof(ItemDrop.ItemData) })]
    [HarmonyPriority(Priority.First)]
    static class RemoveItem3Patch
    {
        static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
        {
            if (item == null || __instance == null)
                return true;
            if (!RemoveItemPrefix(__instance, item))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// Returns true to run the original RemoveItem; false to block (e.g. when yard sale could not empty backpack — prevents inception).
    /// </summary>
    private static bool RemoveItemPrefix(Inventory __instance, ItemDrop.ItemData item)
    {
        if (__instance == null || Player.m_localPlayer == null)
            return true;

        if (_movingItemBetweenContainers || _droppingOutside)
            return true;

        if (IsDoingCrafting)
        {
            if (item.IsBackpack())
                _savedBackpackData = item.GetBackpackComponent();
            return true;
        }

        // Paying for a recipe or a piece never empties a backpack.
        if (CraftingContext.IsActive)
            return true;

        if (AdventureBackpacks.PerformYardSale || AdventureBackpacks.QuickDropping || AdventureBackpacks.BypassMoveProtection)
            return true;

        if (!item.TryGetBackpackItem(out _))
            return true;

        AdventureBackpacks.Log.Debug($"Checking for Backpack {item.m_shared.m_name}");
        if (IsItemFromQueue(item))
        {
            AdventureBackpacks.Log.Debug($"Exiting RemoveItem for {item.m_shared.m_name}");
            return true;
        }

        var backpack = item.GetBackpackComponent();
        if (backpack == null)
            return true;

        var inventory = backpack.GetInventory();
        if (inventory == null || inventory.m_inventory.Count == 0)
            return true;

        // Empty backpack first so we don't allow "backpack with contents" to be moved into another backpack (inception).
        // If yard sale fails (e.g. another mod blocks drop), block the remove so backpack stays put.
        if (!Backpacks.PerformYardSale(Player.m_localPlayer, item, true))
        {
            Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$adventurebackpacks_yard_sale_blocked");
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.AddItem),
        new[]
        {
            // Valheim 1.0.7: AddItem(name, stack, quality, variant, crafterID, crafterName, position,
            //                        cheated, pickedUp = false, dropIfFullInv = true)
            typeof(string), typeof(int), typeof(int), typeof(int), typeof(long), typeof(string), typeof(Vector2i),
            typeof(bool), typeof(bool), typeof(bool)
        })]
    [HarmonyPriority(Priority.First)]
    static class AddItemCraftingPatch
    {
        static void Postfix(Inventory __instance, ref ItemDrop.ItemData __result)
        {
            if (IsDoingCrafting && __instance != null)
            {
                // Upgrade: the backpack removed by DoCrafting comes back as this new item (InventoryGui.cs:1822/1887).
                if (_savedBackpackData != null && __result != null && __result.m_shared.m_name == _savedBackpackData.Item.m_shared.m_name)
                    BackpackDataStore.MoveToUpgradedItem(_savedBackpackData, __result);

                _savedBackpackData = null;
            }
        }
    }
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.AddItem), new[] { typeof(ItemDrop.ItemData) })]
    [HarmonyPriority(Priority.First)]
    static class AddItemPatch
    {
        static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
        {
            if (item == null)
                return false;

            if (item.IsBackpack())
            {
                if (__instance.HaveEmptySlot())
                {
                    var noInception = Backpacks.CheckForInception(__instance, item);
                    if (noInception)
                    {
                        if (!_movingItemBetweenContainers)
                        {
                            ItemsAddedQueue.Enqueue(new KeyValuePair<ItemDrop.ItemData, DateTime>(item, DateTime.Now));
                        }
                    }
                    __result = noInception;

                    return noInception;
                }

                return true;
            }

            var player = Player.m_localPlayer;
            if (player == null || __instance != player.GetInventory() || _movingItemBetweenContainers)
                return true;

            // A crafted item that no longer fits the inventory goes into the backpack.
            if (CraftingContext.IsActive && !StoreToBackpack.CanInventoryAccept(__instance, item, item.m_stack) &&
                CraftFromBackpack.CanCraftOutputToBackpack(player, out var craftInventory) && StoreToBackpack.TryStoreItem(item, craftInventory))
            {
                __result = true;
                return false;
            }

            if (StoreToBackpack.ShouldStoreToBackpack(player, item, out var backpackInventory) && StoreToBackpack.TryStoreItem(item, backpackInventory))
            {
                __result = true;
                return false;
            }

            return true;
        }
    }

    // Pickup, autopickup and crafting ask first whether the inventory has room; the backpack's room counts when
    // the item would go there (AddItemPatch).
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.CanAddItem), typeof(ItemDrop.ItemData), typeof(int))]
    [HarmonyPriority(Priority.First)]
    static class CanAddItemPatch
    {
        private static bool _evaluating;

        static bool Prefix(Inventory __instance, ItemDrop.ItemData item, int stack, ref bool __result)
        {
            var player = Player.m_localPlayer;
            if (_evaluating || item == null || player == null || __instance != player.GetInventory() || _movingItemBetweenContainers || item.IsBackpack())
                return true;

            _evaluating = true;
            try
            {
                if (StoreToBackpack.CanInventoryAccept(__instance, item, stack))
                    return true;

                if (CraftingContext.IsActive && CraftFromBackpack.CanCraftOutputToBackpack(player, out var craftInventory) &&
                    StoreToBackpack.CanInventoryAccept(craftInventory, item, stack))
                {
                    __result = true;
                    return false;
                }

                if (StoreToBackpack.ShouldStoreToBackpack(player, item, out _))
                {
                    __result = true;
                    return false;
                }

                return true;
            }
            finally
            {
                _evaluating = false;
            }
        }
    }

    // DoCrafting creates the crafted item by name; when the inventory is full it goes into the backpack instead.
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.AddItem), typeof(string), typeof(int), typeof(int), typeof(int), typeof(long), typeof(string), typeof(Vector2i), typeof(bool), typeof(bool), typeof(bool))]
    [HarmonyPriority(Priority.First)]
    static class AddItemCraftOutputPatch
    {
        static bool Prefix(Inventory __instance, string name, int stack, int quality, int variant, long crafterID, string crafterName, bool cheated, bool pickedUp, bool dropIfFullInv, ref ItemDrop.ItemData __result)
        {
            var player = Player.m_localPlayer;
            if (!CraftingContext.IsActive || player == null || __instance == null || __instance != player.GetInventory() || _movingItemBetweenContainers || ObjectDB.instance == null)
                return true;

            var itemData = ObjectDB.instance.GetItemPrefab(name)?.GetComponent<ItemDrop>()?.m_itemData;
            if (itemData == null || itemData.IsBackpack() || StoreToBackpack.CanInventoryAccept(__instance, itemData, stack))
                return true;

            if (!CraftFromBackpack.CanCraftOutputToBackpack(player, out var backpackInventory) || !StoreToBackpack.CanInventoryAccept(backpackInventory, itemData, stack))
                return true;

            var created = backpackInventory.AddItem(name, stack, quality, variant, crafterID, crafterName, new Vector2i(-1, -1), cheated, pickedUp, dropIfFullInv);
            if (created == null)
                return true;

            __result = created;
            return false;
        }
    }

    // Inside a CraftingContext the backpack pays its share before the inventory does, and equipped items last.
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveItem), typeof(string), typeof(int), typeof(int), typeof(bool))]
    [HarmonyPriority(600)]
    static class RemoveItemByNamePatch
    {
        static bool Prefix(Inventory __instance, string name, ref int amount, int itemQuality)
        {
            var player = Player.m_localPlayer;
            if (!CraftingContext.IsActive || player == null || __instance != player.GetInventory() || amount <= 0 || string.IsNullOrEmpty(name))
                return true;

            // CountItems left equipped items out, so they are taken last (never, when the count was right).
            CraftFromBackpack.ProtectEquippedItems(__instance, name);

            if (!CraftFromBackpack.CanCraftFromBackpack(player, out var backpackInventory))
                return true;

            amount = CraftFromBackpack.DeductBackpackCraftingItem(player, backpackInventory, name, amount, itemQuality);
            return amount > 0;
        }
    }

    // Inside a CraftingContext an equipped item is not a material, and the backpack's materials are.
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.CountItems), typeof(string), typeof(int), typeof(bool))]
    [HarmonyPriority(600)]
    static class CountItemsPatch
    {
        static void Postfix(Inventory __instance, string name, int quality, ref int __result)
        {
            var player = Player.m_localPlayer;
            if (__instance == null || !CraftingContext.IsActive || player == null || __instance != player.GetInventory())
                return;

            var equipped = 0;
            foreach (var item in __instance.GetAllItems())
            {
                if (item != null && item.m_equipped && item.m_shared != null && item.m_shared.m_name == name && (quality <= 0 || item.m_quality == quality))
                    equipped += item.m_stack;
            }

            if (equipped > 0)
                __result = Math.Max(0, __result - equipped);

            var backpackInventory = CraftingContext.ActiveBackpackInventory;
            if (CraftingContext.CanCraftFromBackpack && backpackInventory != null)
                __result += CraftFromBackpack.UsableCount(quality > 0 ? backpackInventory.CountItems(name, quality) : backpackInventory.CountItems(name));
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.HaveItem), typeof(string), typeof(bool))]
    [HarmonyPriority(600)]
    static class HaveItemPatch
    {
        static void Postfix(Inventory __instance, string name, ref bool __result)
        {
            var player = Player.m_localPlayer;
            if (__result || !CraftingContext.IsActive || player == null || __instance != player.GetInventory())
                return;

            var backpackInventory = CraftingContext.ActiveBackpackInventory;
            if (CraftingContext.CanCraftFromBackpack && backpackInventory != null && CraftFromBackpack.UsableCount(backpackInventory.CountItems(name)) > 0)
                __result = true;
        }
    }

    [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.DropItem), new[] { typeof(Inventory), typeof(ItemDrop.ItemData), typeof(int), typeof(Vector2i) })]
    [HarmonyPriority(Priority.First)]
    static class InventoryGridDropItemPatch
    {
        static bool Prefix(InventoryGrid __instance, Inventory fromInventory, ItemDrop.ItemData item, int amount, Vector2i pos, bool __runOriginal)
        {
            // Another mod already cancelled the original. Do not arm _movingItemBetweenContainers,
            // it would never be cleared and would stick for every later move.
            if (!__runOriginal)
                return false;

            var itemAt = __instance.m_inventory.GetItemAt(pos.x, pos.y);

            if (itemAt == item)
                return true;
            if (itemAt == null || !(itemAt.m_shared.m_name != item.m_shared.m_name) && (item.m_shared.m_maxQuality <= 1 || itemAt.m_quality == item.m_quality) && itemAt.m_shared.m_maxStackSize != 1 || item.m_stack != amount)
                return true;

            if (AdventureBackpacks.PerformYardSale)
                return true;

            if (itemAt.IsBackpack() && fromInventory.IsBackPackInventory())
            {
                return Backpacks.CheckForInception(fromInventory, itemAt);
            }

            if (item.IsBackpack() && __instance.m_inventory.IsBackPackInventory())
            {
                return Backpacks.CheckForInception(__instance.m_inventory, item);
            }

            _movingItemBetweenContainers = true;

            return true;
        }
    }


    [HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveAll), new[] { typeof(Inventory) })]
    [HarmonyPriority(Priority.First)]
    static class MoveAllPatch
    {
        static void Prefix(Inventory fromInventory, Inventory __instance)
        {
            AdventureBackpacks.PushBypassMoveProtection();
            if (fromInventory == null)
                return;

            if (!__instance.IsBackPackInventory())
            {
                _movingItemBetweenContainers = true;
            }
        }

        static void Finalizer()
        {
            _movingItemBetweenContainers = false;
            AdventureBackpacks.PopBypassMoveProtection();
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveItemToThis), new[] { typeof(Inventory), typeof(ItemDrop.ItemData), typeof(int), typeof(int), typeof(int) })]
    [HarmonyPriority(Priority.First)]
    static class MoveItemToThisPatch
    {
        static bool Prefix(Inventory __0, ItemDrop.ItemData __1, int __2, int __3, int __4, Inventory __instance)
        {
            var fromInventory = __0;
            var item = __1;
            if (fromInventory == null || item == null)
                return false;

            if (!__instance.IsBackPackInventory())
            {
                _movingItemBetweenContainers = true;
                return true;
            }

            return Backpacks.CheckForInception(__instance, item);
        }

        static void Postfix()
        {
            _movingItemBetweenContainers = false;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveItemToThis), new[] { typeof(Inventory), typeof(ItemDrop.ItemData) })]
    [HarmonyPriority(Priority.First)]
    static class MoveItemToThisOtherPatch
    {
        static bool Prefix(Inventory __0, ItemDrop.ItemData __1, Inventory __instance)
        {
            var fromInventory = __0;
            var item = __1;
            if (fromInventory == null || item == null)
                return false;

            if (!__instance.IsBackPackInventory())
            {
                _movingItemBetweenContainers = true;
                return true;
            }


            return Backpacks.CheckForInception(__instance, item);
        }

        static void Postfix()
        {
            _movingItemBetweenContainers = false;
        }
    }


    [HarmonyPatch(typeof(Inventory), nameof(Inventory.UpdateTotalWeight))]
    static class UpdateTotalWeightPatch
    {
        static void Postfix(Inventory __instance)
        {
            if (__instance == null || Player.m_localPlayer == null)
                return;

            var player = Player.m_localPlayer;

            if (__instance.IsBackPackInventory())
            {

                // When the equipped backpack inventory total weight is updated, the player inventory total weight should also be updated.
                if (player.IsBackpackEquipped())
                {
                    var backpack = player.GetEquippedBackpack();
                    if (backpack != null && backpack.GetInventory() == __instance)
                    {
                        AdventureBackpacks.Log.Debug($"########################################");
                        AdventureBackpacks.Log.Debug($"####       UpdateTotalWeight       #####");
                        AdventureBackpacks.Log.Debug($"Inventory Instance: {__instance.m_name}");
                        AdventureBackpacks.Log.Debug($"Backpack Name: {backpack.Item?.m_shared?.m_name}");
                        AdventureBackpacks.Log.Debug($"########################################");

                        player.GetInventory()?.UpdateTotalWeight();
                    }
                }
            }
        }

        [HarmonyPatch(typeof(Inventory), nameof(Inventory.IsTeleportable))]
        static class IsTeleportablePatch
        {
            // Valheim 1.0.7 added the allowAllItems parameter; forward the caller's value to nested inventories.
            static void Postfix(Inventory __instance, ref bool __result, bool allowAllItems)
            {
                if (__instance == null || Player.m_localPlayer == null)
                    return;

                // Get a list of all items on the player.
                List<ItemDrop.ItemData> items = __instance.GetAllItems();

                // If the inventory being checked for teleportability is the Player's inventory, see whether it contains any backpacks, and then check the backpack inventories for teleportability too
                if (__instance == Player.m_localPlayer.GetInventory())
                {
                    //am I wearing a backpack?
                    if (Player.m_localPlayer.IsBackpackEquipped())
                    {
                        var backpack = Player.m_localPlayer.GetEquippedBackpack();
                        if (backpack != null && !backpack.GetInventory().IsTeleportable(allowAllItems))
                        {
                            __result = false;
                            return;
                        }
                    }

                    // Go through all the items, match them for any of the names in backpackTypes.
                    // For each match found, check if the Inventory of that backpack is teleportable.
                    foreach (ItemDrop.ItemData item in items)
                    {
                        if (item == null)
                            continue;

                        if (item.IsBackpack())
                        {
                            if (!item.GetOrCreateBackpackComponent().GetInventory().IsTeleportable(allowAllItems))
                            {
                                // A backpack's inventory inside player inventory was not teleportable.
                                __result = false;
                                return;
                            }
                        }
                    }
                }
                // We don't need to search for backpacks inside backpacks, because those are immediately chucked out when you try to put them in anyway.
            }
        }
    }
}
