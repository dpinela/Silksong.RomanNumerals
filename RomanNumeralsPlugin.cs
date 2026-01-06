using Bep = BepInEx;
using MMHook = MonoMod.RuntimeDetour;
using HL = HarmonyLib;
using RE = System.Text.RegularExpressions;
using Reflection = System.Reflection;
using UE = UnityEngine;
using UEUI = UnityEngine.UI;

namespace RomanNumerals;

// TODO - adjust the plugin guid as needed
[Bep.BepInAutoPlugin(id: "io.github.dpinela.romannumerals")]
public partial class RomanNumeralsPlugin : Bep.BaseUnityPlugin
{
    private Settings? settings;

    private void Awake()
    {
        Instance = this;
        settings = new(Config);

        if (settings.ModEnabled)
        {
            Hook();
        }
        settings.ModToggled += () =>
        {
            if (settings.ModEnabled)
            {
                Hook();
            }
            else
            {
                Unhook();
            }
        };
    }

    private void Hook()
    {
        if (textHook != null)
        {
            return;
        }

        var flags = Reflection.BindingFlags.Public | Reflection.BindingFlags.Instance;
        var m = typeof(TMProOld.TextMeshPro).GetMethod("set_text", flags);
        textHook = new(m, ReplaceText);
        m = typeof(UEUI.Text).GetMethod("set_text", flags);
        otherTextHook = new(m, ReplaceTextUEUI);
        m = typeof(UE.TextMesh).GetMethod("set_text", flags);
        textDetour = new(m, typeof(RomanNumeralsPlugin).GetMethod(nameof(RomanNumeralsPlugin.ReplaceTextUE), Reflection.BindingFlags.NonPublic | Reflection.BindingFlags.Static));
        origTMSetText = textDetour.GenerateTrampoline<System.Action<UE.TextMesh, string?>>();
        new HL.Harmony(Id).PatchAll();
    }

    [HL.HarmonyPatch(typeof(UE.UI.SaveSlotButton), nameof(UE.UI.SaveSlotButton.Awake))]
    private static class SaveButtonPatch
    {
        private static void Postfix(UE.UI.SaveSlotButton __instance)
        {
            
            var text = __instance.slotNumberText.GetComponent<UE.UI.Text>();
            // Without this, slot numbers past II. are laid out in strange, non-horizontal
            // ways.
            text.resizeTextForBestFit = true;
            // The slot number text is normally pre-baked into the objects, so our hooks don't
            // catch it automatically; do a trivial assignment just to trigger them.
            text.text = text.text;
        }
    }

    private MMHook.Hook? textHook, otherTextHook;
    private MMHook.NativeDetour? textDetour;
    private static System.Action<UE.TextMesh, string?>? origTMSetText;
    // Look for numbers that are not part of a hex color expression.
    private static readonly RE.Regex numberPattern = new("(?<!<#)\\b\\d+");
    private static RomanNumeralsPlugin? Instance = null;
    private static bool Enabled => Instance?.settings?.ModEnabled ?? false;

    public void Unhook()
    {
        if (textHook == null)
        {
            return;
        }

        textHook.Dispose();
        textHook = null;
        otherTextHook!.Dispose();
        otherTextHook = null;
        textDetour!.Dispose();
        textDetour = null;
        origTMSetText = null;
    }

    private void ReplaceText(System.Action<TMProOld.TextMeshPro, string?> orig, TMProOld.TextMeshPro self, string? origText)
    {
        orig(self, Romanify(origText));
    }

    private void ReplaceTextUEUI(System.Action<UEUI.Text, string?> orig, UEUI.Text self, string? origText)
    {
        orig(self, Romanify(origText));
    }

    private static void ReplaceTextUE(UE.TextMesh self, string? text)
    {
        origTMSetText!(self, Romanify(text));
    }

    private static string? Romanify(string? text)
    {
        if (text == null)
        {
            return null;
        }
        return numberPattern.Replace(text, m => RomanifyNumber(m.Value));
    }

    private static string RomanifyNumber(string val)
    {
        if (!int.TryParse(val, out var x))
        {
            return val;
        }
        return RomanifyNumber(x);
    }

    private static string RomanifyNumber(int x)
    {
        if (x == 0)
        {
            return "N";
        }
        if (x < 4000)
        {
            return RomanifySmallNumber(x);
        }
        return Overline(RomanifySmallNumber(x / 1000)) + RomanifySmallNumber(x % 1000);
    }

    private static string RomanifySmallNumber(int x)
    {
        var s = new string('M', x / 1000);
        x %= 1000;
        s += hundreds[x / 100];
        x %= 100;
        s += tens[x / 10];
        x %= 10;
        s += ones[x];
        return s;
    }

    private static readonly string[] hundreds = new string[]
        {"", "C", "CC", "CCC", "CD", "D", "DC", "DCC", "DCCC", "CM"};
    private static readonly string[] tens = new string[]
        {"", "X", "XX", "XXX", "XL", "L", "LX", "LXX", "LXXX", "XC"};
    private static readonly string[] ones = new string[]
        {"", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX"};

    private static string Overline(string s)
    {
        var chars = s.ToCharArray();
        var newChars = new char[chars.Length * 2];
        for (var i = 0; i < chars.Length; i++)
        {
            newChars[2 * i] = chars[i];
            newChars[2 * i + 1] = '\u0305';
        }
        return new(newChars);
    }
}
