using System;
using System.Collections.Generic;
using System.Timers;
using AdventureBackpacks.API;
using BepInEx.Configuration;
using UnityEngine;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Features;

namespace AdventureBackpacks.Assets.Items;

internal interface IBackpackItem : IAssetItem
{
}
internal abstract class BackpackItem : AssetItem, IBackpackItem, IDisposable
{
    private static ConfigRegistry _config;
    private static ModLogger _logger;
    private string _configSection;
    private string _englishSection;
    private string _localizedCategory;

    public System.Timers.Timer InceptionTimer;
    public System.Timers.Timer YardSaleTimer;

    public int InceptionCounter
    {
        get => _inceptionCounter;
        set
        {
            _inceptionCounter = value;
            if (value <= 0) return;
            InceptionTimer.Stop();
            InceptionTimer.Start();
        }
    }


    private int _inceptionCounter;

    //Config Settings
    internal Dictionary<int, ConfigEntry<Vector2>> BackpackSize;
    internal ConfigEntry<float> WeightMultiplier;
    internal ConfigEntry<int> CarryBonus;
    internal ConfigEntry<float> HeatResistance;
    internal ConfigEntry<int> ArmorPerLevel;
    internal ConfigEntry<float> SpeedMod;
    internal ConfigEntry<bool> ScaleSpeedModByQuality;
    internal ConfigEntry<bool> EnableFreezing;
    internal ConfigEntry<bool> ShowBackpackStatusEffect;
    internal ConfigEntry<string> CustomStatusEffectName;
    internal ConfigEntry<BackpackBiomes> BackpackBiome;
    internal ConfigEntry<ModelStyle> ModelStyle;

    protected string EnglishSection => _englishSection;
    protected string LocalizedCategory => _localizedCategory;

    internal ConfigRegistry Config => _config;
    internal ModLogger Log => _logger;


    protected BackpackItem(ABAPI.BackpackDefinition definition, GameObject goItem)
        : base(goItem, definition.ItemName)
    {
        _configSection = string.IsNullOrEmpty(definition.ConfigSection) ? $"Backpack: {definition.ItemName}" : definition.ConfigSection;
        SetupLocalization();
        SetupBackpackDef();
    }

    protected BackpackItem(ABAPI.BackpackDefinition definition)
        : base(definition.AssetBundle, definition.PrefabName, definition.ItemName)
    {
        _configSection = string.IsNullOrEmpty(definition.ConfigSection) ? $"Backpack: {definition.ItemName}" : definition.ConfigSection;
        SetupLocalization();
        SetupBackpackDef();
    }

    protected BackpackItem(string assetName, string prefabName, string itemName, string configSection = "", bool externalLocalize = false) : base(assetName, prefabName, itemName)
    {
        _configSection = string.IsNullOrEmpty(configSection) ? $"Backpack: {itemName}" : configSection;
        _englishSection = ConfigRegistry.ToEnglish(_configSection);

        if (externalLocalize)
            _localizedCategory = Localization.m_instance.Localize(_configSection);
        else
            _localizedCategory = Localization.instance.Localize(_configSection);

        // The mod's own packs are worn like vanilla capes and get their shader.
        RegisterShaderSwap(ShaderSwap.Creature);
        SetupBackpackDef();
    }

    internal void SetupLocalization()
    {
        _englishSection = ConfigRegistry.ToEnglish(_configSection);
        _localizedCategory = Localization.m_instance.Localize(_configSection);
        if (_localizedCategory.Equals(_configSection, StringComparison.Ordinal))
            _localizedCategory = Localization.instance.Localize(_configSection);
    }

    private void SetupBackpackDef()
    {
        Recipe.SectionName = _configSection;
        BackpackSize = new();
        InceptionTimer = new System.Timers.Timer(10000);
        InceptionTimer.AutoReset = false;
        InceptionTimer.Enabled = false;
        InceptionTimer.Elapsed += InceptionCounterReset;

    }

    private void InceptionCounterReset(object source, ElapsedEventArgs e)
    {
        InceptionCounter = 0;
        Log.Message("Odin walks away.");
    }

    internal static void SetConfig(ConfigRegistry configSync)
    {
        _config = configSync;
    }

    internal static void SetLogger(ModLogger logger)
    {
        _logger = logger;
    }

    internal abstract void RegisterConfigSettings();

    internal virtual Vector2i GetInventorySize(int quality)
    {
        //Blacksmithing from Blaxxun is allowing items to go higher than my original intent.
        //If quantity entering here is higher than 4, let's Clamp it at 4.
        quality = Mathf.Clamp(quality, 1, 4);

        return new Vector2i(Mathf.Clamp((int)BackpackSize[quality].Value.x, 1, 256), Mathf.Clamp((int)BackpackSize[quality].Value.y, 1, 256));
    }

    internal abstract void UpdateStatusEffects(int quality, SE_Stats statusEffect, List<HitData.DamageModPair> modifierList, ItemDrop.ItemData itemData);

    internal virtual void RegisterBackpackSize(int quality = 1, int x = 6, int y = 3)
    {
        ConfigEntry<Vector2> newSize = null;
        ConfigRegistry.BindSynced(_englishSection, $"Backpack Size - Level {quality.ToString()}", new Vector2(x, y),
            new ConfigDescription("Backpack size (width, height).\nMax width is 8 unless you want to break things.",
                null,
                new ConfigurationManagerAttributes { Category = _localizedCategory, Order = 3 }), ref newSize);
        BackpackSize.Add(quality, newSize);

        BackpackSize[quality]!.SettingChanged += Backpacks.UpdateItemDataConfigValues;
    }

    internal virtual void RegisterWeightMultiplier(float defaultValue = 0.5f)
    {
        ConfigRegistry.BindSynced(_englishSection, "Weight Multiplier", defaultValue,
            new ConfigDescription("The weight of items stored in the backpack gets multiplied by this value. Setting to 100% or 1.0 disables weight reduction.",
                new AcceptableValueRange<float>(0f, 1f), // range between 0f and 1f will make it display as a percentage slider
                new ConfigurationManagerAttributes { Category = _localizedCategory, Order = 4 }), ref WeightMultiplier);

        WeightMultiplier!.SettingChanged += Backpacks.UpdateItemDataConfigValues;
    }

    internal virtual void RegisterBackpackBiome(BackpackBiomes defaultValue = BackpackBiomes.None)
    {
        ConfigRegistry.BindSynced(_englishSection, "Backpack Biome", defaultValue,
            new ConfigDescription("The Biome this bag will draw it's effects from.",
                null,
                new ConfigurationManagerAttributes { Category = _localizedCategory, Order = 5 }), ref BackpackBiome);
        BackpackBiome.SettingChanged += Backpacks.UpdateItemDataConfigValues;
    }

    internal virtual void RegisterCarryBonus(int defaultValue = 0)
    {
        ConfigRegistry.BindSynced(_englishSection, "Carry Bonus", defaultValue,
            new ConfigDescription("Increases your carry capacity by this much (multiplied by item level) while wearing the backpack.",
                new AcceptableValueRange<int>(0, 300),
                new ConfigurationManagerAttributes { Category = _localizedCategory, Order = 6 }), ref CarryBonus);

        CarryBonus!.SettingChanged += Backpacks.UpdateItemDataConfigValues;
    }

    internal virtual void RegisterStatusEffectInfo(bool defaultShowStatus = true, string defaultEffectName = "")
    {
        ConfigRegistry.BindSynced(_englishSection, "Show Status Effect", defaultShowStatus,
            new ConfigDescription("Toggles the visibility of the Backpack Status Effect",
                null,
                new ConfigurationManagerAttributes { Category = _localizedCategory, Order = 1 }), ref ShowBackpackStatusEffect);

        ShowBackpackStatusEffect!.SettingChanged += Backpacks.UpdateItemDataConfigValues;

        ConfigRegistry.BindSynced(_englishSection, "Custom Effect Name", defaultEffectName,
            new ConfigDescription("Set your own effect name. Leave Empty to use Default Effect name",
                null,
                new ConfigurationManagerAttributes { Category = _localizedCategory, Order = 2 }), ref CustomStatusEffectName);

        CustomStatusEffectName!.SettingChanged += Backpacks.UpdateItemDataConfigValues;
    }

    internal virtual void RegisterHeatResistance(float defaultValue = 0.1f)
    {
        ConfigRegistry.BindSynced(_englishSection, "Heat Resistance", defaultValue,
            new ConfigDescription("Heat resistance per item level. Reduces lava damage and delays boiling water damage. Does nothing against burning.",
                new AcceptableValueRange<float>(0f, 0.25f),
                new ConfigurationManagerAttributes { Category = _localizedCategory, Order = 11 }), ref HeatResistance);

        HeatResistance!.SettingChanged += Backpacks.UpdateItemDataConfigValues;
    }

    internal virtual void RegisterArmorPerLevel(int defaultValue = 1)
    {
        ConfigRegistry.BindSynced(_englishSection, "Armor Per Level", defaultValue,
            new ConfigDescription("The armor value per quality level provided by the backpack.",
                new AcceptableValueRange<int>(0, 50),
                new ConfigurationManagerAttributes { Category = _localizedCategory, Order = 7 }), ref ArmorPerLevel);

        ArmorPerLevel!.SettingChanged += (_, _) => ResetPrefabArmor();
        ArmorPerLevel.SettingChanged += Backpacks.UpdateItemDataConfigValues;
        ResetPrefabArmor();
    }

    internal virtual void RegisterSpeedMod(float defaultValue = -0.15f, bool defaultScale = true)
    {
        ConfigRegistry.BindSynced(_englishSection, "Speed Modifier", defaultValue,
            new ConfigDescription("Wearing the backpack slows you down by this much.",
                new AcceptableValueRange<float>(-1f, -0f),
                new ConfigurationManagerAttributes { Category = _localizedCategory, Order = 8 }), ref SpeedMod);

        SpeedMod!.SettingChanged += Backpacks.UpdateItemDataConfigValues;

        ConfigRegistry.BindSynced(_englishSection, "Scale Speed Modifier By Level", defaultScale,
            new ConfigDescription("When enabled, the speed modifier is reduced as the backpack is upgraded (divided by quality level). When disabled, the speed modifier remains constant across all quality levels.",
                null,
                new ConfigurationManagerAttributes { Category = _localizedCategory, Order = 9 }), ref ScaleSpeedModByQuality);

        ScaleSpeedModByQuality!.SettingChanged += Backpacks.UpdateItemDataConfigValues;
    }

    internal float GetSpeedModifier(int quality)
    {
        if (SpeedMod == null)
            return 0f;

        if (ScaleSpeedModByQuality == null || ScaleSpeedModByQuality.Value)
            return quality > 0 ? SpeedMod.Value / quality : SpeedMod.Value;

        return SpeedMod.Value;
    }

    internal virtual void RegisterEnableFreezing(bool defaultValue = true)
    {
        ConfigRegistry.BindSynced(_englishSection, "Prevent freezing/cold?", defaultValue,
            new ConfigDescription("Wearing the backpack protects you against freezing/cold, just like capes.",
                null,
                new ConfigurationManagerAttributes { Category = _localizedCategory, Order = 10 }), ref EnableFreezing);

        EnableFreezing!.SettingChanged += Backpacks.UpdateItemDataConfigValues;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
            return;

        InceptionTimer?.Dispose();
        YardSaleTimer?.Dispose();
    }
}
