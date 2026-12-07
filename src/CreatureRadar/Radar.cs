using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CreatureRadar;

/// <summary>
///     Tracks the creatures the client has loaded: a moving, unsaved marker on the maps for each one and a list of the
///     nearest with an arrow towards it. Reads only what the client already receives, so nothing is asked of the server.
/// </summary>
internal sealed class Radar : MonoBehaviour
{
    private const float ScanInterval = 0.5f;
    private const float ConfigCheckInterval = 2f;
    private const Minimap.PinType PinType = Minimap.PinType.Icon3;
    private const string Dim = "#B8B8B8", Boss = "#FF6B5E";

    private sealed class Target
    {
        public Character Character;
        public string Name;
        public float Distance;
    }

    private readonly List<Target> _targets = new();
    private readonly Dictionary<Character, Minimap.PinData> _pins = new();
    private readonly List<Character> _stale = new();
    private readonly List<Fish> _fish = new();
    private readonly Dictionary<Fish, Minimap.PinData> _fishPins = new();
    private readonly List<Fish> _staleFish = new();
    private readonly List<Image> _arrows = new();
    private readonly List<TextMeshProUGUI> _rows = new();

    private Minimap _pinMap;

    /// <summary>The markers this radar placed on the current map.</summary>
    internal IEnumerable<Minimap.PinData> Pins => _pins.Values;

    /// <summary>The fish markers this radar placed on the current map.</summary>
    internal IEnumerable<Minimap.PinData> FishPins => _fishPins.Values;
    private GameObject _root;
    private float _nextScan, _nextConfigCheck;

    private void Update()
    {
        if (Time.time >= _nextConfigCheck)
        {
            _nextConfigCheck = Time.time + ConfigCheckInterval;
            Plugin.ReloadIfEdited();
        }

        var player = Player.m_localPlayer;
        if (player == null || Hud.instance == null || Minimap.instance == null)
        {
            _targets.Clear();
            ClearPins();
            return;
        }

        var key = Plugin.ToggleKey.Value;
        if (key != KeyCode.None && ZInput.GetKeyDown(key, false) && !Typing())
        {
            Plugin.Enabled.Value = !Plugin.Enabled.Value;
            Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft,
                Plugin.Enabled.Value
                    ? Text.T("Creature radar on", "Radar de criaturas activado")
                    : Text.T("Creature radar off", "Radar de criaturas desactivado"));
            _nextScan = 0f;
        }

        if (!Plugin.Enabled.Value)
        {
            _targets.Clear();
            ClearPins();
            if (_root != null) _root.SetActive(false);
            return;
        }

        if (Time.time < _nextScan) return;
        _nextScan = Time.time + ScanInterval;
        Scan(player);
        SyncPins();
    }

    private void LateUpdate()
    {
        foreach (var pair in _pins)
            if (pair.Key != null)
                pair.Value.m_pos = pair.Key.transform.position;
        foreach (var pair in _fishPins)
            if (pair.Key != null)
                pair.Value.m_pos = pair.Key.transform.position;
        DrawList();
    }

    private void OnDestroy()
    {
        ClearPins();
        if (_root != null) Destroy(_root);
    }

    private void Scan(Player player)
    {
        _targets.Clear();
        var origin = player.transform.position;
        var range = Plugin.Range.Value;
        foreach (var character in Character.GetAllCharacters())
        {
            if (character == null || character.IsPlayer() || character.IsDead()) continue;
            if (!Plugin.IncludeTamed.Value && character.IsTamed()) continue;
            // Creatures that die on a timer are summons, such as the Elder's roots.
            if (!Plugin.IncludeSummoned.Value && character.TryGetComponent<CharacterTimedDestruction>(out _)) continue;
            if (!Plugin.IncludeUndamageable.Value && !character.IsBoss() && Undamageable(character.m_damageModifiers)) continue;
            if (character.GetLevel() - 1 < Plugin.MinStars.Value) continue;
            var distance = Vector3.Distance(character.transform.position, origin);
            if (distance > range) continue;
            var name = Localization.instance.Localize(character.GetHoverName());
            if (Plugin.Wanted.Count > 0 &&
                !Plugin.Wanted.Contains(Utils.GetPrefabName(character.gameObject).ToLowerInvariant()) &&
                !Plugin.Wanted.Contains(name.ToLowerInvariant()))
                continue;
            _targets.Add(new Target { Character = character, Name = name, Distance = distance });
        }

        _targets.Sort(ByPriority);
        ScanFish(origin, range);
    }

    /// <summary>Fish are items, not characters: the game keeps the loaded ones in Fish.Instances. Map markers only.</summary>
    private void ScanFish(Vector3 origin, float range)
    {
        _fish.Clear();
        if (!Plugin.IncludeFish.Value) return;
        foreach (var updater in Fish.Instances)
        {
            if (updater is not Fish fish || fish == null || fish.IsOutOfWater()) continue;
            if (FishStars(fish) < Plugin.MinStars.Value) continue;
            if (Vector3.Distance(fish.transform.position, origin) > range) continue;
            if (Plugin.Wanted.Count > 0 &&
                !Plugin.Wanted.Contains(Utils.GetPrefabName(fish.gameObject).ToLowerInvariant()) &&
                !Plugin.Wanted.Contains(Localization.instance.Localize(fish.GetHoverName()).ToLowerInvariant()))
                continue;
            _fish.Add(fish);
        }
    }

    /// <summary>A fish's stars are its item quality minus one.</summary>
    private static int FishStars(Fish fish) =>
        fish.TryGetComponent<ItemDrop>(out var item) ? Mathf.Max(0, item.m_itemData.m_quality - 1) : 0;

    /// <summary>No damage type hurts it, such as the shadow people: scenery, nothing to hunt.</summary>
    private static bool Undamageable(HitData.DamageModifiers m)
    {
        static bool None(HitData.DamageModifier d) =>
            d == HitData.DamageModifier.Immune || d == HitData.DamageModifier.Ignore;
        return None(m.m_blunt) && None(m.m_slash) && None(m.m_pierce) && None(m.m_chop) && None(m.m_pickaxe) &&
               None(m.m_fire) && None(m.m_frost) && None(m.m_lightning) && None(m.m_poison) && None(m.m_spirit);
    }

    /// <summary>Bosses first, then more stars, then more base health; the nearer one breaks a tie.</summary>
    private static int ByPriority(Target a, Target b)
    {
        var x = a.Character;
        var y = b.Character;
        var order = y.IsBoss().CompareTo(x.IsBoss());
        if (order == 0) order = y.GetLevel().CompareTo(x.GetLevel());
        if (order == 0) order = y.m_health.CompareTo(x.m_health);
        return order != 0 ? order : a.Distance.CompareTo(b.Distance);
    }

    /// <summary>One unsaved pin per target: AddPin with save false keeps it out of the character file.</summary>
    private void SyncPins()
    {
        var map = Minimap.instance;
        // A new world or a relog builds a new Minimap and its pins go with the old one.
        if (_pinMap != map)
        {
            _pins.Clear();
            _fishPins.Clear();
            _pinMap = map;
        }

        if (!Plugin.ShowOnMap.Value)
        {
            ClearPins();
            return;
        }

        _stale.Clear();
        foreach (var character in _pins.Keys)
            if (character == null || !_targets.Exists(t => t.Character == character))
                _stale.Add(character);
        foreach (var character in _stale)
        {
            map.RemovePin(_pins[character]);
            _pins.Remove(character);
        }

        foreach (var target in _targets)
        {
            if (_pins.ContainsKey(target.Character)) continue;
            var label = target.Name + Stars(target.Character);
            _pins[target.Character] = map.AddPin(target.Character.transform.position, PinType, label, false, false);
        }

        _staleFish.Clear();
        foreach (var fish in _fishPins.Keys)
            if (fish == null || !_fish.Contains(fish))
                _staleFish.Add(fish);
        foreach (var fish in _staleFish)
        {
            map.RemovePin(_fishPins[fish]);
            _fishPins.Remove(fish);
        }

        foreach (var fish in _fish)
        {
            if (_fishPins.ContainsKey(fish)) continue;
            var stars = FishStars(fish);
            var label = Localization.instance.Localize(fish.GetHoverName()) + (stars > 0 ? " " + new string('*', stars) : "");
            _fishPins[fish] = map.AddPin(fish.transform.position, PinType, label, false, false);
        }
    }

    private void ClearPins()
    {
        if (_pinMap != null && _pinMap == Minimap.instance)
        {
            foreach (var pin in _pins.Values)
                _pinMap.RemovePin(pin);
            foreach (var pin in _fishPins.Values)
                _pinMap.RemovePin(pin);
        }
        _pins.Clear();
        _fishPins.Clear();
    }

    private void DrawList()
    {
        var player = Player.m_localPlayer;
        var camera = Utils.GetMainCamera();
        var count = Mathf.Min(Plugin.ListSize.Value, _targets.Count);
        if (player == null || camera == null || Hud.instance == null || !Plugin.Enabled.Value || Plugin.ListSize.Value == 0)
        {
            if (_root != null) _root.SetActive(false);
            return;
        }

        EnsureRoot();
        _root.SetActive(true);
        var forward = camera.transform.forward;
        forward.y = 0f;
        var size = Plugin.FontSize.Value;
        var shown = 0;
        if (count == 0)
        {
            var text = Row(0, out var arrow);
            arrow.gameObject.SetActive(false);
            text.fontSize = size;
            text.text = $"<color={Dim}>{Text.T("No creatures within", "Sin criaturas a menos de")} {Plugin.Range.Value:0} m</color>";
            text.gameObject.SetActive(true);
            shown = 1;
        }

        var origin = player.transform.position;
        for (var i = 0; i < count; i++)
        {
            var target = _targets[i];
            if (target.Character == null) continue;
            var position = target.Character.transform.position;
            var to = position - origin;
            var height = to.y;
            to.y = 0f;
            var text = Row(shown, out var arrow);
            arrow.rectTransform.sizeDelta = new Vector2(size * 1.2f, size * 1.2f);
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Vector3.SignedAngle(forward, to, Vector3.up));
            arrow.gameObject.SetActive(true);
            text.fontSize = size;
            text.rectTransform.anchoredPosition = new Vector2(0f, -shown * size * 1.5f);
            var name = target.Character.IsBoss() ? $"<color={Boss}>{target.Name}</color>" : target.Name;
            var vertical = Mathf.Abs(height) >= 8f ? $"  <color={Dim}>{(height > 0 ? Text.T("above", "arriba") : Text.T("below", "abajo"))} {Mathf.Abs(height):0} m</color>" : "";
            text.text = $"{name}{Stars(target.Character)}  {Vector3.Distance(position, origin):0} m{vertical}";
            text.gameObject.SetActive(true);
            shown++;
        }

        for (var i = shown; i < _rows.Count; i++)
        {
            _rows[i].gameObject.SetActive(false);
            _arrows[i].gameObject.SetActive(false);
        }
    }

    private static string Stars(Character character)
    {
        var level = character.GetLevel();
        return level > 1 ? " " + new string('*', level - 1) : "";
    }

    private static bool Typing() =>
        (Chat.instance != null && Chat.instance.HasFocus()) || Console.IsVisible() || TextInput.IsVisible() ||
        Minimap.InTextInput() || Menu.IsVisible();

    private TextMeshProUGUI Row(int index, out Image arrow)
    {
        while (_rows.Count <= index)
        {
            var go = new GameObject("Arrow", typeof(RectTransform));
            go.transform.SetParent(_root.transform, false);
            var image = go.AddComponent<Image>();
            // The minimap's own player arrow, so it reads as "that way" in the game's style.
            image.sprite = Minimap.instance.m_smallMarker.GetComponent<Image>().sprite;
            image.raycastTarget = false;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0f, 1f);
            image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _arrows.Add(image);

            var text = NewText("Row", _root.transform);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0f, 1f);
            text.rectTransform.pivot = new Vector2(0f, 1f);
            text.rectTransform.sizeDelta = new Vector2(600f, 0f);
            text.rectTransform.anchoredPosition = new Vector2(0f, -index * Plugin.FontSize.Value * 1.5f);
            _rows.Add(text);
        }

        arrow = _arrows[index];
        // The arrow sits centred on the row's first line.
        arrow.rectTransform.anchoredPosition = new Vector2(-Plugin.FontSize.Value,
            -index * Plugin.FontSize.Value * 1.5f - Plugin.FontSize.Value * 0.6f);
        return _rows[index];
    }

    private void EnsureRoot()
    {
        if (_root != null) return;
        _rows.Clear();
        _arrows.Clear();
        _root = new GameObject("CreatureRadar", typeof(RectTransform));
        _root.transform.SetParent(Hud.instance.m_rootObject.transform, false);
        var rect = (RectTransform)_root.transform;
        // Under the top-centre of the screen: clear of the minimap, the hotbar, the status effects and boss bars' left edge.
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(-120f, -110f);
        rect.sizeDelta = new Vector2(600f, 200f);
    }

    private static TextMeshProUGUI NewText(string name, Transform parent)
    {
        // The minimap's biome name: the game's HUD font with its outline, readable over the world.
        TMP_Text font = Minimap.instance.m_biomeNameSmall;
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.font = font.font;
        text.fontSharedMaterial = font.fontSharedMaterial;
        text.color = Color.white;
        text.fontSize = Plugin.FontSize.Value;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.richText = true;
        text.raycastTarget = false;
        return text;
    }
}
