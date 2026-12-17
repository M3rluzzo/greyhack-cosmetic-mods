using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace GreyHackDynamicWallpapers
{
    public enum SourceMode { DefaultOnly, CustomOnly, All }
    public enum OrderMode { Sequential, Random }
    public enum ContextMode { Exclusive, Blend }

    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "greyhack.dynamicwallpapers";
        public const string Name = "Dynamic Wallpapers";
        public const string Version = "1.0.0";

        internal static Plugin Instance;
        internal ManualLogSource Log => Logger;

        internal ConfigEntry<bool> Enabled;
        internal ConfigEntry<float> Interval;
        internal ConfigEntry<SourceMode> Source;
        internal ConfigEntry<OrderMode> Order;
        internal ConfigEntry<KeyboardShortcut> NextKey;
        internal ConfigEntry<string> CustomFolder;

        internal ConfigEntry<bool> ThemesEnabled;
        internal ConfigEntry<ContextMode> ThemeMode;
        internal ConfigEntry<bool> SwitchOnContextChange;
        internal ConfigEntry<float> CommandThemeDuration;
        internal ConfigEntry<bool> CreateThemeFolders;

        internal ConfigEntry<TransitionStyle> Transition;
        internal ConfigEntry<float> TransitionDuration;
        internal ConfigEntry<string> AccentColor;

        internal ContextTracker Context;
        internal WallpaperCycler Cycler;

        private Harmony _harmony;

        private void Awake()
        {
            Instance = this;

            Enabled = Config.Bind("General", "Enabled", true, "toggle automatic cycling");
            Interval = Config.Bind("General", "IntervalSeconds", 120f, new ConfigDescription("seconds between swaps", new AcceptableValueRange<float>(5f, 86400f)));
            Source = Config.Bind("General", "SourceMode", SourceMode.All, "DefaultOnly, CustomOnly, or All");
            Order = Config.Bind("General", "OrderMode", OrderMode.Random, "Sequential or Random");
            NextKey = Config.Bind("General", "NextWallpaperKey", new KeyboardShortcut(KeyCode.N, KeyCode.LeftControl, KeyCode.LeftAlt), "skip to next wallpaper");
            CustomFolder = Config.Bind("General", "CustomFolderOverride", "", "leave empty to use the game's Wallpapers folder");

            ThemesEnabled = Config.Bind("Themes", "Enabled", true, "enable folder-based context themes (themes/remote, themes/cmd_*, themes/app_*)");
            ThemeMode = Config.Bind("Themes", "Mode", ContextMode.Exclusive, "Exclusive = only theme images while active, Blend = mix with base pool");
            SwitchOnContextChange = Config.Bind("Themes", "SwitchImmediately", true, "swap right away when entering/leaving a themed context");
            CommandThemeDuration = Config.Bind("Themes", "CommandDurationSeconds", 60f, new ConfigDescription("how long a cmd_* theme stays active", new AcceptableValueRange<float>(5f, 3600f)));
            CreateThemeFolders = Config.Bind("Themes", "AutoCreateFolders", true, "create starter folders under Wallpapers/themes on launch");

            Transition = Config.Bind("Transitions", "Style", TransitionStyle.ScanlineWipe, "None, Crossfade, ZoomFade, Slide, ScanlineWipe, CyberGlitch, CrtShutter, Random");
            TransitionDuration = Config.Bind("Transitions", "DurationSeconds", 0.65f, new ConfigDescription("transition length in seconds", new AcceptableValueRange<float>(0.15f, 3f)));
            AccentColor = Config.Bind("Transitions", "AccentColorHex", "#00FFAA", "bar color for ScanlineWipe and CrtShutter");

            Context = new ContextTracker(this);
            Cycler = new WallpaperCycler(this, Context);

            _harmony = Harmony.CreateAndPatchAll(typeof(Patches), Guid);
            Logger.LogInfo($"{Name} {Version} ready");
        }

        private void Update()
        {
            Cycler.Tick(Time.unscaledDeltaTime);
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
            Cycler?.Dispose();
        }
    }
}
