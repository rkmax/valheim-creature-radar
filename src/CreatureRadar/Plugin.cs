using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace CreatureRadar;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = "rkmax.CreatureRadar";
    public const string Name = "CreatureRadar";
    public const string Version = "0.1.0";

    internal static ManualLogSource Log;

    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<KeyCode> ToggleKey;
    internal static ConfigEntry<string> Creatures;
    internal static ConfigEntry<float> Range;
    internal static ConfigEntry<int> MinStars;
    internal static ConfigEntry<bool> IncludeTamed;
    internal static ConfigEntry<bool> IncludeSummoned;
    internal static ConfigEntry<bool> IncludeUndamageable;
    internal static ConfigEntry<bool> ShowOnMap;
    internal static ConfigEntry<int> ListSize;
    internal static ConfigEntry<int> FontSize;

    /// <summary>Lower-cased names from <see cref="Creatures" />; empty means every creature.</summary>
    internal static readonly HashSet<string> Wanted = new();

    private static Plugin _instance;
    private static DateTime _configWrite;
    private Radar _radar;

    private void Awake()
    {
        _instance = this;
        Log = Logger;
        Enabled = Config.Bind("General", "Enabled", true,
            "Mark the creatures around you on the minimap and list the nearest ones on screen. ToggleKey flips it in game.");
        ToggleKey = Config.Bind("General", "ToggleKey", KeyCode.F9, "Turns the radar on and off.");
        Creatures = Config.Bind("Filter", "Creatures", "",
            "Comma-separated creatures to track, by prefab name (Troll, Lox, Fenring, Serpent) or the name the game shows " +
            "(Greydwarf brute). Empty tracks every creature that is not a player.");
        Range = Config.Bind("Filter", "Range", 200f,
            new ConfigDescription("Metres around you. The game only loads creatures in the zones near you, so a larger value finds nothing more.",
                new AcceptableValueRange<float>(20f, 500f)));
        MinStars = Config.Bind("Filter", "MinStars", 0,
            new ConfigDescription("Only creatures with at least this many stars.", new AcceptableValueRange<int>(0, 2)));
        IncludeTamed = Config.Bind("Filter", "IncludeTamed", false, "Also track tamed creatures.");
        IncludeSummoned = Config.Bind("Filter", "IncludeSummoned", false,
            "Also track summoned creatures that die on a timer, such as the Elder's roots.");
        IncludeUndamageable = Config.Bind("Filter", "IncludeUndamageable", false,
            "Also track creatures no damage can hurt, such as the shadow people. Bosses always show.");
        ShowOnMap = Config.Bind("Display", "ShowOnMap", true,
            "A temporary marker on the minimap and the large map for each tracked creature. It is never saved to your map.");
        ListSize = Config.Bind("Display", "ListSize", 3,
            new ConfigDescription("How many of the nearest creatures the on-screen list shows; 0 hides it.",
                new AcceptableValueRange<int>(0, 8)));
        FontSize = Config.Bind("Display", "FontSize", 18,
            new ConfigDescription("Font size of the on-screen list, in points.", new AcceptableValueRange<int>(10, 28)));

        Creatures.SettingChanged += (_, _) => ParseWanted();
        ParseWanted();
        _configWrite = File.Exists(Config.ConfigFilePath) ? File.GetLastWriteTimeUtc(Config.ConfigFilePath) : default;
        _radar = gameObject.AddComponent<Radar>();
    }

    private void OnDestroy()
    {
        if (_radar != null) Destroy(_radar);
    }

    /// <summary>Picks up edits to the .cfg file while the game runs.</summary>
    internal static void ReloadIfEdited()
    {
        var path = _instance.Config.ConfigFilePath;
        var write = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : default;
        if (write == _configWrite) return;
        _configWrite = write;
        _instance.Config.Reload();
        ParseWanted();
        Log.LogInfo("Config reloaded");
    }

    private static void ParseWanted()
    {
        Wanted.Clear();
        foreach (var part in Creatures.Value.Split(','))
        {
            var name = part.Trim().ToLowerInvariant();
            if (name.Length > 0) Wanted.Add(name);
        }
    }
}
