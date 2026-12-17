using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GreyHackInputThemeFix
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "greyhack.inputthemefix";
        public const string Name = "Input Theme Fix";
        public const string Version = "1.0.0";

        internal static Plugin Instance;

        internal ConfigEntry<bool> Enabled;
        internal ConfigEntry<bool> ThemeBrowserBar;

        private Harmony _harmony;

        private void Awake()
        {
            Instance = this;

            Enabled = Config.Bind("General", "Enabled", true, "apply dropdown theme colors to textboxes and textareas");
            ThemeBrowserBar = Config.Bind("General", "ThemeBrowserAddressBar", true, "theme the browser URL bar (website forms are always left alone)");

            _harmony = Harmony.CreateAndPatchAll(typeof(Patches), Guid);
            Logger.LogInfo($"{Name} {Version} ready");
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
        }
    }

    internal static class Patches
    {
        [HarmonyPatch(typeof(Ventana), "SetColors")]
        [HarmonyPostfix]
        private static void OnSetColors(Ventana __instance, UI_Theme theme)
        {
            if (Plugin.Instance == null || !Plugin.Instance.Enabled.Value) return;
            if (__instance == null || theme == null || __instance.ignoreTheme) return;

            // leave terminal, code editor, desktop icons, and appearance previews alone
            if (__instance is Terminal
                || __instance is DesktopFinder
                || __instance is MsVisualEditor
                || __instance is Apariencia)
                return;

            if (__instance is HtmlBrowser browser)
            {
                if (Plugin.Instance.ThemeBrowserBar.Value && browser.barAddress != null)
                    ApplyTheme(browser.barAddress, theme);
                return;
            }

            var inputs = __instance.GetComponentsInChildren<TMP_InputField>(true);
            for (int i = 0; i < inputs.Length; i++)
            {
                var input = inputs[i];
                // don't touch file/folder rename labels on icons
                if (input == null || input.GetComponentInParent<IconoVentana>() != null)
                    continue;

                ApplyTheme(input, theme);
            }
        }

        private static void ApplyTheme(TMP_InputField input, UI_Theme theme)
        {
            Color bg = theme.dropdown_background;
            Color hi = theme.dropdown_highlight;
            Color txt = theme.dropdown_text;

            if (input.transition == Selectable.Transition.None)
            {
                if (input.image != null) input.image.color = bg;
            }
            else
            {
                var cb = input.colors;
                cb.normalColor = bg;
                cb.highlightedColor = hi;
                cb.pressedColor = hi;
                cb.selectedColor = hi;
                cb.disabledColor = new Color(bg.r, bg.g, bg.b, bg.a * 0.55f);
                input.colors = cb;
            }

            if (input.textComponent != null)
                input.textComponent.color = txt;

            if (input.placeholder != null)
                input.placeholder.color = new Color(txt.r, txt.g, txt.b, 0.5f);

            input.customCaretColor = true;
            input.caretColor = txt;

            Color sel = theme.buttonsHighlight;
            input.selectionColor = new Color(sel.r, sel.g, sel.b, 0.35f);
        }
    }
}
