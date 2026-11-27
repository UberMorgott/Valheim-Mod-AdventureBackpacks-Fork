using System;
using AdventureBackpacks.Configuration;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AdventureBackpacks.Assets.Effects;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Assets.Items;
using AdventureBackpacks.Components;
using AdventureBackpacks.Extensions;
using BepInEx;
using UnityEngine;
using Random = System.Random;

namespace AdventureBackpacks.Assets
{
    public static class Backpacks
    {

        private static ModLogger _log = AdventureBackpacks.Log;
        private static List<string> _backpackTypes = new();


        public static List<string> BackpackTypes => _backpackTypes;

        public static void LoadBackpackTypes(List<string> backpackTypes)
        {
            _backpackTypes = backpackTypes;
        }

        internal static bool TryGetBackpackItem(this ItemDrop.ItemData itemData, out BackpackItem backpack)
        {
            backpack = null;

            if (itemData == null)
                return false;

            return TryGetBackpackItemByName(itemData.m_shared.m_name, out backpack);
        }

        internal static bool TryGetBackpackItemByName(string name, out BackpackItem backpack)
        {
            backpack = null;

            if (name.IsNullOrWhiteSpace())
                return false;

            foreach (var item in BackpackFactory.BackpackItems)
            {
                if (item.ItemName.Equals(name, StringComparison.Ordinal))
                {
                    backpack = item;
                    return true;
                }
            }
            return false;
        }

        public static void UpdateItemDataConfigValues(object sender, EventArgs e)
        {
            if (Player.m_localPlayer == null || Player.m_localPlayer.GetInventory() == null)
                return;

            var player = Player.m_localPlayer;
            //Close Inventory before making changes.  Leaving open can have undesirable effects.
            if (InventoryGui.instance != null)
                InventoryGui.instance.Hide();

            void SearchInventory(List<ItemDrop.ItemData> inventory)
            {
                if (inventory == null)
                    return;

                // Go through all the equipped items, match them for any of the names in backpackTypes.
                // If a match is found, return the backpack ItemData object.
                foreach (var item in inventory)
                {
                    if (item == null)
                        continue;

                    if (item.IsBackpack() && item.TryGetBackpackItem(out var backpack))
                    {
                        var currentBackpack = item.GetOrCreateBackpackComponent();
                        var size = backpack.GetInventorySize(currentBackpack.Item.m_quality);
                        if (currentBackpack.InventoryNeedsValidating(size))
                        {
                            ValidateBackpackInventorySizing(player, item);
                        }

                    }
                }
            }

            // Get a list of all  items.
            var inventory = Player.m_localPlayer.GetInventory();

            if (inventory != null)
            {
                SearchInventory(inventory.m_inventory);
            }

            // Get a list of all equipped items.
            var equipped = Player.m_localPlayer.GetInventory().GetEquippedItems();

            if (equipped != null)
            {
                SearchInventory(equipped);
            }

            Player.m_localPlayer.UpdateEquipmentStatusEffects();
        }

        public static Inventory NewInventoryInstance(string name, int itemMQuality = 1)
        {
            Inventory newInventory = null;
            var uiInventoryName = $"{name} $adventurebackpacks_level {itemMQuality.ToString()}";

            if (!TryGetBackpackItemByName(name, out var backpack))
                return null;
            var backpackSize = backpack.GetInventorySize(itemMQuality);

            newInventory = new Inventory(uiInventoryName, null, backpackSize.x, backpackSize.y);

            return newInventory;
        }

        public static Vector2 ValidateMinMaxChestSize(float x, float y)
        {
            if (x < 1)
                x = 1;
            if (y < 1)
                y = 1;

            return new Vector2(x, y);
        }

        public static void ValidateBackpackInventorySizing(Player player, ItemDrop.ItemData currentBackpack)
        {
            if (player == null || currentBackpack?.m_shared == null)
                return;

            AdventureBackpacks.Log.Debug($"############################################");
            AdventureBackpacks.Log.Debug($"####  ValidateBackpackInventorySizing  #####");
            AdventureBackpacks.Log.Debug($"{currentBackpack.m_shared.m_name}");
            AdventureBackpacks.Log.Debug($"############################################");
            var stackTrace = new StackTrace();

            for (int i = 1; i <= 20; i++)
            {
                if (stackTrace.FrameCount < i)
                    break;

                var callingMethod = stackTrace.GetFrame(i)?.GetMethod();
                AdventureBackpacks.Log.Debug($"[{i.ToString()}]Called by: {callingMethod?.DeclaringType?.FullName}.{callingMethod?.Name}");
            }

            if (!currentBackpack.TryGetBackpackItem(out var backpackDefinition)) return;

            if (!backpackDefinition.BackpackSize.TryGetValue(currentBackpack.m_quality, out var vectorConfig))
            {
                AdventureBackpacks.Log.Warning(
                    $"Backpack '{currentBackpack.m_shared.m_name}' has unexpected quality '{currentBackpack.m_quality.ToString()}'. " +
                    "Falling back to quality 1.");

                // pick a sensible default
                vectorConfig = backpackDefinition.BackpackSize[1];
            }

            var vectorSize = ValidateMinMaxChestSize(vectorConfig.Value.x, vectorConfig.Value.y);

            var targetWidth = (int)Math.Floor(vectorSize.x);
            var targetHeight = (int)Math.Floor(vectorSize.y);
            var backpackSize = targetWidth * targetHeight;
            AdventureBackpacks.Log.Debug($"[{currentBackpack.m_shared.m_name}]### Backpack Slot Size: {backpackSize.ToString()}");

            var backpackItem = currentBackpack.GetOrCreateBackpackComponent();
            // Already resizing this backpack: the MoveAll below raises Inventory.Changed -> UpdateTotalWeight ->
            // this backpack's ItemData.GetWeight (ItemDropPatches), which lands here again while the component
            // still holds the old inventory. Without this guard every nested call starts another MoveAll: unbounded
            // recursion that froze the game when a backpack size changed in game (ConfigurationManager).
            if (backpackItem.IsLoadingInventory)
                return;
            var currentInventory = backpackItem.GetInventory();
            if (currentInventory == null)
            {
                AdventureBackpacks.Log.Warning($"[{currentBackpack.m_shared.m_name}] ValidateBackpackInventorySizing: backpack inventory was null; skipping.");
                return;
            }

            AdventureBackpacks.Log.Debug($"[{currentBackpack.m_shared.m_name}]### Current Inventory Dimensions: {currentInventory.m_width.ToString()}x{currentInventory.m_height.ToString()}, Slot Count: {currentInventory.m_inventory.Count.ToString()}");

            if (currentInventory.m_width != targetWidth || currentInventory.m_height != targetHeight)
            {
                AdventureBackpacks.Log.Debug($"[{currentBackpack.m_shared.m_name}] Resizing backpack inventory from ({currentInventory.m_width.ToString()}x{currentInventory.m_height.ToString()}) to ({targetWidth.ToString()}x{targetHeight.ToString()})");

                if (backpackSize < currentInventory.m_inventory.Count)
                {
                    var diff = currentInventory.m_inventory.Count - backpackSize;
                    AdventureBackpacks.Log.Debug($"[{currentBackpack.m_shared.m_name}]### I need to YEET {diff.ToString()} items");
                    PerformYardSale(player, backpackItem.Item, true, diff);
                }

                backpackItem.IsLoadingInventory = true;
                var newInventory = NewInventoryInstance(backpackDefinition.ItemName, currentBackpack.m_quality);
                if (newInventory == null)
                {
                    AdventureBackpacks.Log.Warning(
                        $"[{currentBackpack.m_shared.m_name}] Could not create resized inventory instance; skipping MoveAll.");
                    backpackItem.IsLoadingInventory = false;
                }
                else
                {
                    newInventory.MoveAll(currentInventory);

                    backpackItem.IsLoadingInventory = false;
                    backpackItem.SetInventory(newInventory);
                }
            }

            if (player.IsThisBackpackEquipped(currentBackpack))
            {
                var backpackContainer = player.gameObject.GetComponent<Container>();
                if (backpackContainer != null)
                    backpackItem.UpdateContainerSizing(ref backpackContainer);
            }
            AdventureBackpacks.Log.Debug($"############################################");
            AdventureBackpacks.Log.Debug($"DONE  ValidateBackpackInventorySizing  DONE");
            AdventureBackpacks.Log.Debug($"{currentBackpack.m_shared.m_name}");
            AdventureBackpacks.Log.Debug($"############################################");

        }

        public static bool CheckForInception(Inventory instance, ItemDrop.ItemData item)
        {
            if (instance.IsBackPackInventory() && Player.m_localPlayer != null)
            {
                // If the item is a backpack...
                if (item.TryGetBackpackItem(out var backpack))
                {
                    backpack.InceptionCounter++;

                    switch (backpack.InceptionCounter)
                    {
                        case 1:
                            Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$adventurebackpacks_no_inception1");
                            break;
                        case 2:
                            Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$adventurebackpacks_no_inception2");
                            break;
                        case 5:
                            Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$adventurebackpacks_no_inception3");
                            break;
                        case 10:
                            Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$adventurebackpacks_no_inception4");

                            var interval = new Random(42);
                            var timeInterval = interval.Next(5000, 20000);
                            backpack.YardSaleTimer = new System.Timers.Timer(timeInterval);
                            backpack.YardSaleTimer.AutoReset = false;
                            backpack.YardSaleTimer.Enabled = false;
                            backpack.YardSaleTimer.Elapsed += OnYardSaleTimerElapsed;
                            backpack.YardSaleTimer.Start();
                            break;
                    }

                    // Nope!
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Empties backpack (and optionally player) by dropping items. Returns false if drop was blocked (e.g. by another mod) so caller can block remove and avoid inception.
        /// </summary>
        public static bool PerformYardSale(Player mLocalPlayer, ItemDrop.ItemData itemData, bool backpackOnly = false, int numberItems = 0)
        {
            if (mLocalPlayer == null || itemData == null || !itemData.IsBackpack())
                return true;

            // Dying moves the whole inventory into the tombstone; looting the tombstone moves it back.
            // Both keep the backpack's contents with it.
            if (mLocalPlayer.IsDead())
                return true;

            if (InventoryGui.instance != null && InventoryGui.instance.m_currentContainer != null && InventoryGui.instance.m_currentContainer.GetComponent<TombStone>() != null)
                return true;

            var backpack = itemData.GetBackpackComponent();
            if (backpack == null)
                return true;

            var dropWasBlocked = false;

            void EmptyInventory(Inventory inventory)
            {
                if (backpack.IsEmptyingBackpack)
                    return;

                AdventureBackpacks.Log.Debug($"[{itemData.m_shared.m_name}]Number of Items: {numberItems.ToString()}");
                AdventureBackpacks.Log.Debug($"[{itemData.m_shared.m_name}]Inventory Count: {inventory.m_inventory.Count.ToString()}");

                backpack.IsEmptyingBackpack = true;
                try
                {
                    if (numberItems == 0)
                    {
                        while (inventory.m_inventory.Count > 0)
                        {
                            if (inventory.m_inventory.Count == 0 || inventory.m_inventory[0] == null)
                                break;

                            var item = inventory.m_inventory[0];

                            var amount = inventory.CountItems(item.m_shared.m_name, -1);

                            var dropAmount = amount > item.m_stack ? item.m_stack : amount;
                            var totalBefore = inventory.CountItems(item.m_shared.m_name, -1);
                            mLocalPlayer.DropItem(inventory, item, dropAmount);
                            if (inventory.CountItems(item.m_shared.m_name, -1) >= totalBefore)
                            {
                                AdventureBackpacks.Log.Warning($"[{itemData.m_shared.m_name}] DropItem did not remove from inventory (another mod may have blocked it). Stopping to avoid duplication.");
                                dropWasBlocked = true;
                                break;
                            }
                        }
                    }
                    else
                    {
                        var dropped = 0;
                        while (dropped < numberItems && inventory.m_inventory.Count > 0)
                        {
                            if (inventory.m_inventory.Count == 0 || inventory.m_inventory[0] == null)
                                break;

                            var item = inventory.m_inventory[0]; // safe because of Count check

                            var amount = inventory.CountItems(item.m_shared.m_name, -1);
                            AdventureBackpacks.Log.Debug($"[{itemData.m_shared.m_name}] Number of {item.m_shared.m_name}: {amount.ToString()}");
                            AdventureBackpacks.Log.Debug($"[{itemData.m_shared.m_name}] Stack Size of {item.m_shared.m_name}: {item.m_stack.ToString()}");

                            var dropAmount = amount > item.m_stack ? item.m_stack : amount;
                            AdventureBackpacks.Log.Debug($"[{itemData.m_shared.m_name}] Drop Amount: {dropAmount.ToString()}");

                            var totalBefore = inventory.CountItems(item.m_shared.m_name, -1);
                            mLocalPlayer.DropItem(inventory, item, dropAmount);
                            if (inventory.CountItems(item.m_shared.m_name, -1) >= totalBefore)
                            {
                                AdventureBackpacks.Log.Warning($"[{itemData.m_shared.m_name}] DropItem did not remove from inventory (another mod may have blocked it). Stopping to avoid duplication.");
                                dropWasBlocked = true;
                                break;
                            }
                            dropped++;
                        }
                    }
                    AdventureBackpacks.Log.Debug($"[{itemData.m_shared.m_name}] Inventory Count (end): {inventory.m_inventory.Count.ToString()}");
                }
                finally
                {
                    backpack.IsEmptyingBackpack = false;
                }
            }

            var inventory = backpack.GetInventory();
            EmptyInventory(inventory);
            backpack.Save();

            if (dropWasBlocked)
            {
                if (!backpackOnly)
                    AdventureBackpacks.PerformYardSale = false;
                return false;
            }

            if (!backpackOnly)
            {
                var playerInventory = mLocalPlayer.GetInventory();
                EmptyInventory(playerInventory);

                mLocalPlayer.UnequipAllItems();

                EmptyInventory(playerInventory);

                Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$adventurebackpacks_no_inception5");
                AdventureBackpacks.PerformYardSale = false;
            }
            else
            {
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$adventurebackpacks_thor_saves_contents");
            }

            return true;
        }

        private static void OnYardSaleTimerElapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            (sender as System.Timers.Timer)?.Stop();
            AdventureBackpacks.PerformYardSale = true;
        }

        public static void UpdateStatusEffects(ItemDrop.ItemData itemData)
        {
            if (itemData == null)
                return;

            if (!itemData.TryGetBackpackItem(out var backpack))
                return;

            var backpackName = itemData.m_shared.m_name;

            var backpackQuality = itemData.m_quality;

            var statusEffect = ScriptableObject.CreateInstance<SE_Stats>();
            statusEffect.name = $"SE_{backpackName}_{backpackQuality.ToString()}";

            var defaultStatusName = $"{backpackName} $adventurebackpacks_level {backpackQuality.ToString()} $adventurebackpacks_effect";


            if (backpack.ShowBackpackStatusEffect.Value)
            {
                statusEffect.m_name = string.IsNullOrEmpty(backpack.CustomStatusEffectName.Value) ? defaultStatusName : backpack.CustomStatusEffectName.Value;
                statusEffect.m_startMessageType = MessageHud.MessageType.TopLeft;
                statusEffect.m_startMessage = $"$adventurebackpacks_useful_backpack";
            }

            var modifierList = new List<HitData.DamageModPair>();
            //Level-1 armor; vanilla adds m_armorPerLevel for each level above 1 (ItemDrop.ItemData.GetArmor).
            var armorPerLevel = backpack.ArmorPerLevel?.Value ?? itemData.m_shared.m_armorPerLevel;
            itemData.m_shared.m_armorPerLevel = armorPerLevel;
            itemData.m_shared.m_armor = armorPerLevel;

            //Apply Frost Resistance if configured.
            var frostResistEffect = EffectsFactory.EffectList[BackpackEffect.FrostResistance];
            if (frostResistEffect.IsEffectActive(itemData))
                modifierList.Add(FrostResistance.EffectMod);

            var trollEffect = EffectsFactory.EffectList[BackpackEffect.TrollArmor];
            //Apply Troll Armor Set if configured.
            if (trollEffect.HasActiveStatusEffect(itemData, out var trollSneakEffect))
            {
                itemData.m_shared.m_setName = "troll";
                itemData.m_shared.m_setSize = 4;
                itemData.m_shared.m_setStatusEffect = trollSneakEffect;
            }
            else
            {
                itemData.m_shared.m_setName = string.Empty;
                itemData.m_shared.m_setSize = 0;
                itemData.m_shared.m_setStatusEffect = null;
            }

            backpack.UpdateStatusEffects(backpackQuality, statusEffect, modifierList, itemData);

            itemData.m_shared.m_maxDurability = 1000f;
            statusEffect.m_mods = modifierList;
            if (backpack.ShowBackpackStatusEffect.Value)
            {
                statusEffect.m_icon = itemData.GetIcon();
            }

            itemData.m_shared.m_equipStatusEffect = statusEffect;
        }
    }
}
