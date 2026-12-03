using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using AdventureBackpacks.API;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Assets.Effects;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Assets.Items;
using AdventureBackpacks.Assets.Items.BackpackItems;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using HarmonyLib;
using JetBrains.Annotations;

namespace AdventureBackpacks.Patches;

public class ItemDropPatches
{
    [HarmonyPatch(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.GetWeight))]
    static class ItemDataGetWeightPatch
    {
        // Vanilla returns item weight scaled by stack and quality. A backpack additionally carries the
        // weight of its own inventory, so we only need the result - no IL rewriting required.
        // Run after EpicLoot's Weightless/ReduceWeight postfixes so only the backpack's own weight is reduced, never its contents.
        [HarmonyPriority(Priority.Last)]
        [HarmonyAfter("randyknapp.mods.epicloot")]
        static void Postfix(ItemDrop.ItemData __instance, ref float __result)
        {
            if (__instance?.m_shared == null || string.IsNullOrEmpty(__instance.m_shared.m_name))
                return;

            if (!__instance.TryGetBackpackItem(out var backpack))
                return;

            var backpackItem = __instance.GetOrCreateBackpackComponent();

            var size = backpack.GetInventorySize(backpackItem.Item.m_quality);

            if (!backpackItem.IsEmptyingBackpack && backpackItem.InventoryNeedsValidating(size))
            {
                AdventureBackpacks.Log.Debug($"[GetWeight() - Item Name: {__instance.m_shared.m_name}");
                AdventureBackpacks.Log.Debug($"[GetWeight() - Backpack: {backpack.ItemName}");
                Backpacks.ValidateBackpackInventorySizing(Player.m_localPlayer, backpackItem.Item);
            }

            // GetTotalWeight() just returns the cached m_totalWeight, which Inventory keeps up to date.
            var inventoryWeight = backpackItem.GetInventory()?.GetTotalWeight() ?? 0;

            __result += inventoryWeight * backpack.WeightMultiplier.Value;
        }
    }

    // Backpack tooltip: armor line, contents weight line, the damage modifiers its status effect grants, and on the worn pack the
    // open/quickdrop keys.
    [HarmonyPatch]
    internal static class ItemDataGetTooltipPatch
    {
        // The static overload with the most parameters; its signature grows between game versions.
        [UsedImplicitly]
        private static MethodBase TargetMethod()
        {
            return typeof(ItemDrop.ItemData).GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.Name == nameof(ItemDrop.ItemData.GetTooltip) && m.ReturnType == typeof(string))
                .Where(m => m.GetParameters().Length > 0 && m.GetParameters()[0].ParameterType == typeof(ItemDrop.ItemData))
                .OrderByDescending(m => m.GetParameters().Length)
                .First();
        }

        [UsedImplicitly]
        [HarmonyPriority(Priority.Low)]
        private static void Postfix(ItemDrop.ItemData item, int qualityLevel, float worldLevel, ref string __result)
        {
            if (item == null || string.IsNullOrEmpty(__result) || !item.TryGetBackpackItem(out var backpack))
                return;

            if (!__result.Contains("$item_armor"))
                __result = InsertAfterLine(__result, $"\n$item_armor: <color=orange>{item.GetArmor(qualityLevel, worldLevel).ToString()}</color>", "$item_quality", "$item_weight");

            // Contents weight change from the synced Weight Multiplier (GetWeight postfix above); hidden at 0%.
            var contents = UnityEngine.Mathf.RoundToInt((1f - backpack.WeightMultiplier.Value) * 100f);
            if (contents != 0 && !__result.Contains("$adventurebackpacks_contents_weight"))
                __result = InsertAfterLine(__result, $"\n$adventurebackpacks_contents_weight: <color=orange>{(contents > 0 ? "−" : "+")}{Math.Abs(contents).ToString()}%</color>", "$item_weight");

            var backpackBiome = backpack.BackpackBiome?.Value ?? BackpackBiomes.None;

            var damageMods = item.m_shared.m_damageModifiers;
            if ((damageMods == null || damageMods.Count == 0) && item.m_shared.m_equipStatusEffect is SE_Stats { m_mods.Count: > 0 } stats)
                damageMods = stats.m_mods;

            if (damageMods is { Count: > 0 })
            {
                var modifiers = SE_Stats.GetDamageModifiersTooltipString(damageMods);
                if (!string.IsNullOrEmpty(modifiers) && !__result.Contains(modifiers))
                    __result = InsertAfterLine(__result, modifiers, "$item_armor");
            }

            // Show Frost resistance whenever active for this biome/quality, even when other modifiers are already listed.
            if (EffectsFactory.EffectList.TryGetValue(BackpackEffect.FrostResistance, out var frost) &&
                frost.IsEffectActive(backpackBiome, qualityLevel) &&
                !HasDamageModifierLine(__result, "$inventory_frost"))
            {
                var frostModifier = SE_Stats.GetDamageModifiersTooltipString(new List<HitData.DamageModPair> { FrostResistance.EffectMod });
                if (!string.IsNullOrEmpty(frostModifier))
                    __result = InsertAfterLastLine(__result, frostModifier, "$inventory_dmgmod", "$item_armor");
            }

            // Ashlands grants Fire resistance from Q3; evaluate against qualityLevel so Q2->Q3 upgrade previews show it.
            if (backpack is BackpackAshlands &&
                qualityLevel >= BackpackAshlands.FireResistanceQuality &&
                !HasDamageModifierLine(__result, "$inventory_fire"))
            {
                var fireModifier = SE_Stats.GetDamageModifiersTooltipString(new List<HitData.DamageModPair> { BackpackAshlands.FireResistanceMod });
                if (!string.IsNullOrEmpty(fireModifier))
                    __result = InsertAfterLastLine(__result, fireModifier, "$inventory_dmgmod", "$item_armor");
            }

            // Carry capacity bonus for the requested qualityLevel (handles unbuilt StatusEffects and upgrade previews).
            var carryBonus = backpack.CarryBonus?.Value ?? 0;
            if (carryBonus > 0 && qualityLevel > 0)
            {
                var carryLine = $"$se_max_carryweight: <color=orange>+{(carryBonus * qualityLevel).ToString()}</color>";
                var carryIndex = __result.IndexOf("$se_max_carryweight", StringComparison.Ordinal);
                if (carryIndex >= 0)
                {
                    var endOfLine = __result.IndexOf('\n', carryIndex);
                    __result = endOfLine >= 0
                        ? __result.Substring(0, carryIndex) + carryLine + __result.Substring(endOfLine)
                        : __result.Substring(0, carryIndex) + carryLine;
                }
                else
                {
                    __result = InsertAfterLastLine(__result, "\n" + carryLine, "$inventory_dmgmod", "$item_armor", "$adventurebackpacks_contents_weight", "$item_weight");
                }
            }

            AppendActiveEffects(item, backpack, backpackBiome, qualityLevel, ref __result);

            if (!item.m_equipped)
                return;

            var actionKey = BackpackPanel.IsOpen ? "$adventurebackpacks_close_backpack" : "$adventurebackpacks_open_backpack";
            __result += $"\n[<color=yellow><b>{KeyCodeName(ConfigRegistry.HotKeyOpen.Value)}</b></color>] {Localization.instance.Localize(actionKey)}";

            if (ConfigRegistry.OutwardMode.Value && ConfigRegistry.HotKeyDrop.Value != UnityEngine.KeyCode.None)
                __result += $"\n[<color=yellow><b>{KeyCodeName(ConfigRegistry.HotKeyDrop.Value)}</b></color>] {Localization.instance.Localize("$adventurebackpacks_quickdrop_backpack")}";
        }

        private static readonly Dictionary<UnityEngine.KeyCode, string> KeyCodeNames = BuildKeyCodeNames();

        private static Dictionary<UnityEngine.KeyCode, string> BuildKeyCodeNames()
        {
            var values = (UnityEngine.KeyCode[])Enum.GetValues(typeof(UnityEngine.KeyCode));
            var names = Enum.GetNames(typeof(UnityEngine.KeyCode));
            var map = new Dictionary<UnityEngine.KeyCode, string>(values.Length);
            for (var i = 0; i < values.Length; i++)
            {
                if (!map.ContainsKey(values[i]))
                    map.Add(values[i], names[i]);
            }
            return map;
        }

        private static string KeyCodeName(UnityEngine.KeyCode key) =>
            KeyCodeNames.TryGetValue(key, out var name) ? name : ((int)key).ToString();

        private static void AppendActiveEffects(ItemDrop.ItemData item, BackpackItem backpack, BackpackBiomes backpackBiome, int qualityLevel, ref string tooltip)
        {
            if (backpackBiome == BackpackBiomes.None || EffectsFactory.AllEffects == null)
                return;

            var hasSetEffectOverride = backpack is ExternalBackpack { HasSetEffectOverride: true };
            var buffLines = new StringBuilder();
            HashSet<string> addedLines = null;
            string setBlock = null;

            foreach (var effect in EffectsFactory.AllEffects)
            {
                if (effect == null || effect is FrostResistance || !effect.IsEffectActive(backpackBiome, qualityLevel))
                    continue;

                var statusEffect = ResolveStatusEffect(effect);
                if (effect.IsSetItemStatusEffect)
                {
                    if (setBlock == null &&
                        statusEffect != null &&
                        !hasSetEffectOverride &&
                        (item.m_shared.m_setStatusEffect == null || item.m_shared.m_setStatusEffect == statusEffect) &&
                        !tooltip.Contains("$item_seteffect"))
                    {
                        var setTooltip = statusEffect.GetTooltipString()?.TrimEnd('\n');
                        if (!string.IsNullOrEmpty(setTooltip))
                            setBlock = $"\n\n$item_seteffect (<color=orange>4</color> $item_parts):<color=orange>{statusEffect.m_name}</color>\n{setTooltip}";
                        else if (!string.IsNullOrEmpty(statusEffect.m_name))
                            setBlock = $"\n\n$item_seteffect (<color=orange>4</color> $item_parts):<color=orange>{statusEffect.m_name}</color>";
                    }
                    continue;
                }

                if (statusEffect != null && item.m_shared.m_setStatusEffect == statusEffect && tooltip.Contains("$item_seteffect"))
                    continue;

                var label = !string.IsNullOrEmpty(statusEffect?.m_name) ? statusEffect.m_name : effect.EffectName;
                if (string.IsNullOrEmpty(label))
                    continue;

                var line = $"\n$adventurebackpacks_effect: <color=orange>{label}</color>";
                if (tooltip.Contains(line) || (label[0] == '$' && tooltip.Contains(label)))
                    continue;

                addedLines ??= new HashSet<string>(StringComparer.Ordinal);
                if (!addedLines.Add(line))
                    continue;

                buffLines.Append(line);
            }

            if (buffLines.Length > 0)
                tooltip = InsertAfterLastLine(tooltip, buffLines.ToString(), "$se_max_carryweight", "$inventory_dmgmod", "$item_armor", "$adventurebackpacks_contents_weight", "$item_weight");

            if (setBlock != null)
                tooltip += setBlock;
        }

        private static bool HasDamageModifierLine(string text, string damageTypeToken)
        {
            var searchStart = 0;
            while (searchStart < text.Length)
            {
                var modIndex = text.IndexOf("$inventory_dmgmod", searchStart, StringComparison.Ordinal);
                if (modIndex < 0)
                    return false;

                var endOfLine = text.IndexOf('\n', modIndex);
                var lineLength = (endOfLine >= 0 ? endOfLine : text.Length) - modIndex;
                if (text.IndexOf(damageTypeToken, modIndex, lineLength, StringComparison.Ordinal) >= 0)
                    return true;

                if (endOfLine < 0)
                    return false;

                searchStart = endOfLine + 1;
            }

            return false;
        }

        private static StatusEffect ResolveStatusEffect(EffectsBase effect)
        {
            var statusEffect = effect.GetStatusEffect();
            if (statusEffect == null && ObjectDB.instance != null)
            {
                effect.LoadStatusEffect();
                statusEffect = effect.GetStatusEffect();
            }
            return statusEffect;
        }

        // Inserts text at the end of the first line holding one of the anchors, else appends it.
        private static string InsertAfterLine(string text, string insert, params string[] anchors)
        {
            foreach (var anchor in anchors)
            {
                var index = text.IndexOf(anchor, StringComparison.Ordinal);
                if (index < 0)
                    continue;

                var endOfLine = text.IndexOf('\n', index);
                return endOfLine >= 0 ? text.Insert(endOfLine, insert) : text + insert;
            }

            return text + insert;
        }

        // Inserts text at the end of the last line holding one of the anchors, else appends it.
        private static string InsertAfterLastLine(string text, string insert, params string[] anchors)
        {
            foreach (var anchor in anchors)
            {
                var index = text.LastIndexOf(anchor, StringComparison.Ordinal);
                if (index < 0)
                    continue;

                var endOfLine = text.IndexOf('\n', index);
                return endOfLine >= 0 ? text.Insert(endOfLine, insert) : text + insert;
            }

            return text + insert;
        }
    }
}
