using BepConfig = BepInEx.Configuration;

namespace RomanNumerals;

internal class Settings
{
    private BepConfig.ConfigEntry<bool> _modEnabled;

    public event System.Action ModToggled = () => {};

    public bool ModEnabled => _modEnabled.Value;

    public Settings(BepConfig.ConfigFile config)
    {
        _modEnabled = config.Bind("", "Mod Enabled", true, "Turn all numbers into Roman numerals");
        _modEnabled.SettingChanged += (_, _) => ModToggled?.Invoke();
    }
}
