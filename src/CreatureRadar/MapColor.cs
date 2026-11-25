using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace CreatureRadar;

/// <summary>
///     Minimap.UpdatePins paints every pin it draws white (grey when shared) each frame, on the minimap and the large map,
///     so the radar's colours have to be applied after it runs.
/// </summary>
[HarmonyPatch(typeof(Minimap), "UpdatePins")]
internal static class MapColor
{
    private static readonly Setting Creatures = new("PinColor"), Fish = new("FishColor");

    private static void Postfix()
    {
        var radar = Plugin.Radar;
        if (radar == null) return;
        Paint(radar.Pins, Creatures.Get(Plugin.PinColor.Value));
        Paint(radar.FishPins, Fish.Get(Plugin.FishColor.Value));
    }

    private static void Paint(IEnumerable<Minimap.PinData> pins, Color color)
    {
        if (color == Color.white) return;
        foreach (var pin in pins)
        {
            if (pin.m_iconElement != null) pin.m_iconElement.color = color;
            var name = pin.m_NamePinData?.PinNameText;
            if (name != null) name.color = color;
        }
    }

    /// <summary>Parses a #RRGGBB config value once per change; an invalid one leaves the markers white.</summary>
    private sealed class Setting
    {
        private readonly string _key;
        private string _parsed;
        private Color _color = Color.white;

        public Setting(string key) => _key = key;

        public Color Get(string value)
        {
            if (value == _parsed) return _color;
            _parsed = value;
            if (!ColorUtility.TryParseHtmlString(value.Trim(), out _color))
            {
                _color = Color.white;
                Plugin.Log.LogWarning($"{_key} '{value}' is not a #RRGGBB colour; markers stay white");
            }
            return _color;
        }
    }
}
