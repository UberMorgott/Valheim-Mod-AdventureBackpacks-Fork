using System;
using System.Collections.Generic;
using AdventureBackpacks.API;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using BepInEx.Configuration;

namespace AdventureBackpacks.Assets.Effects;

public abstract class EffectsBase
{
    public string EffectName => _effectName;
    public bool IsSetItemStatusEffect => _isSetItemStatusEffect;
    public ConfigEntry<bool> EnabledEffect;
    public Dictionary<BackpackBiomes, ConfigEntry<int>> BiomeQualityLevels;

    private string _configSection;
    private string _effectName;
    private string _description;
    private StatusEffect _statusEffect;
    private bool _isSetItemStatusEffect;
    private bool _effectSwitch = true;

    protected EffectsBase(string effectName, string effectDesc, bool IsItemSetStatusEffect = false)
    {
        _effectName = effectName;
        _description = string.IsNullOrEmpty(effectDesc) ? "Enables the effect." : effectDesc;
        _configSection = $"Effect: {effectName}";
        _isSetItemStatusEffect = IsItemSetStatusEffect;

        AdventureBackpacks.Waiter.StatusChanged += (_, _) => LoadStatusEffect();
    }

    public abstract void LoadStatusEffect();

    public virtual StatusEffect GetStatusEffect()
    {
        return _statusEffect;
    }

    public virtual void SetStatusEffect(StatusEffect statusEffect)
    {
        _statusEffect = statusEffect;
    }

    public virtual void SetStatusEffect(string effectName)
    {
        _statusEffect = _statusEffect == null && ObjectDB.instance != null ? ObjectDB.instance.GetStatusEffect(effectName.GetStableHashCode()) : _statusEffect;
    }

    public virtual bool HasActiveStatusEffect(Humanoid human, out StatusEffect statusEffect)
    {
        statusEffect = _statusEffect;
        return (statusEffect != null && IsEffectActive(human)) && !_isSetItemStatusEffect;
    }
    public virtual bool HasActiveStatusEffect(ItemDrop.ItemData item, out StatusEffect statusEffect)
    {
        statusEffect = _statusEffect;
        return statusEffect != null && IsEffectActive(item);
    }

    public virtual bool IsEffectActive(Humanoid human)
    {
        if (human is Player player)
        {
            var equippedBackpack = player.GetEquippedBackpack();

            if (equippedBackpack == null)
                return false;

            return IsEffectActive(equippedBackpack.Item);
        }
        return false;
    }

    public virtual void ToggleEffect()
    {

    }

    // Runs after vanilla Player.UpdateEnvStatusEffects (Player.cs:2208) for the local player.
    public virtual void OnUpdateEnvStatusEffects(Player player)
    {
    }


    // When true, AdventureBackpacks.Assets.Factories.EffectsFactory.ToggleEffects includes this instance each frame.
    // Override and return true only if ToggleEffect does meaningful per-frame work (input, biome edges, etc.).

    public virtual bool RequiresPerFrameToggle => false;

    public virtual void ToggleEffectSwitch()
    {
        _effectSwitch = !_effectSwitch;
    }

    public virtual void SetEffectSwitch(bool switchValue)
    {
        _effectSwitch = switchValue;
    }

    public virtual bool CurrentSwitchSetting()
    {
        return _effectSwitch;
    }


    public bool IsEffectActive(BackpackBiomes backpackBiome, int qualityLevel)
    {
        if (EnabledEffect == null || !EnabledEffect.Value || BiomeQualityLevels == null)
            return false;

        var configQualityForBiome = 0;
        foreach (var entry in BiomeQualityLevels)
        {
            if ((backpackBiome & entry.Key) != BackpackBiomes.None && entry.Value != null && entry.Value.Value > configQualityForBiome)
                configQualityForBiome = entry.Value.Value;
        }

        return configQualityForBiome > 0 && qualityLevel >= configQualityForBiome;
    }

    public virtual bool IsEffectActive(ItemDrop.ItemData itemData)
    {
        if (itemData != null && itemData.TryGetBackpackItem(out var backpack) && backpack.BackpackBiome != null)
            return IsEffectActive(backpack.BackpackBiome.Value, itemData.m_quality);

        return false;
    }

    public virtual void RegisterEffectConfiguration()
    {
        BiomeQualityLevels = new();

        ConfigRegistry.BindSynced(_configSection, "Effect Enabled", true,
            new ConfigDescription(_description,
                null,
                new ConfigurationManagerAttributes { Order = 1 }), ref EnabledEffect);

        //Waiting For Startup
        ConfigRegistry.Waiter.StatusChanged += (_, _) => AdditionalConfiguration(_configSection);
    }

    public virtual void AdditionalConfiguration(string configSection)
    {
        FillBiomeSettings();
        return;
    }
    private void FillBiomeSettings()
    {
        foreach (BackpackBiomes backpackBiome in Enum.GetValues(typeof(BackpackBiomes)))
        {
            RegisterEffectBiomeQuality(backpackBiome, 0);
        }
    }
    public void RegisterEffectBiomeQuality(BackpackBiomes biome, int defaultQuality = 0)
    {
        if (biome == BackpackBiomes.None)
            return;

        var values = (BackpackBiomes[])Enum.GetValues(typeof(BackpackBiomes));
        var names = Enum.GetNames(typeof(BackpackBiomes));
        for (var i = 0; i < values.Length; i++)
        {
            var enumKeyBit = values[i];
            if ((biome & enumKeyBit) != BackpackBiomes.None)
            {
                ConfigEntry<int> configEntry = null;

                ConfigRegistry.BindSynced(_configSection, $"Effective Quality Level: {names[i]}",
                    defaultQuality,
                    new ConfigDescription(
                        "Quality Level needed to apply effect to backpack. Zero disables effect for Biome.",
                        new AcceptableValueRange<int>(0, 5),
                        new ConfigurationManagerAttributes { Order = 2 }), ref configEntry);

                var qualityLevel = configEntry;

                if (!BiomeQualityLevels.ContainsKey(enumKeyBit) && qualityLevel != null)
                {
                    BiomeQualityLevels.Add(enumKeyBit, qualityLevel);
                    qualityLevel.SettingChanged += Backpacks.UpdateItemDataConfigValues;
                }
            }
        }
    }
}
