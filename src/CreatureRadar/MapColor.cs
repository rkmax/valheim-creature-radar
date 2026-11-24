using HarmonyLib;
using UnityEngine;

namespace CreatureRadar;

/// <summary>
///     Minimap.UpdatePins paints every pin it draws white (grey when shared) each frame, on the minimap and the large map,
///     so the radar's colour has to be applied after it runs.
/// </summary>
[HarmonyPatch(typeof(Minimap), "UpdatePins")]
internal static class MapColor
{
    private static string _parsed;
    private static Color _color = Color.white;

    private static void Postfix()
    {
        var radar = Plugin.Radar;
        if (radar == null || !TryColor(out var color)) return;
        foreach (var pin in radar.Pins)
        {
            if (pin.m_iconElement != null) pin.m_iconElement.color = color;
            var name = pin.m_NamePinData?.PinNameText;
            if (name != null) name.color = color;
        }
    }

    private static bool TryColor(out Color color)
    {
        var value = Plugin.PinColor.Value;
        if (value != _parsed)
        {
            _parsed = value;
            if (!ColorUtility.TryParseHtmlString(value.Trim(), out _color))
            {
                _color = Color.white;
                Plugin.Log.LogWarning($"PinColor '{value}' is not a #RRGGBB colour; markers stay white");
            }
        }
        color = _color;
        return color != Color.white;
    }
}
