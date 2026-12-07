namespace CreatureRadar;

/// <summary>Picks the English or Spanish text each time it is shown, so a language change in game applies at once.</summary>
internal static class Text
{
    internal static string T(string en, string es) =>
        Localization.instance?.GetSelectedLanguage() == "Spanish" ? es : en;
}
