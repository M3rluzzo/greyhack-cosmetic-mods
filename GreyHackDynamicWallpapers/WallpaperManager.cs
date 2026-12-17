using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace GreyHackDynamicWallpapers
{
    internal class WallpaperCycler : IDisposable
    {
        private class Entry
        {
            public string Id;
            public Sprite Builtin;
            public string FilePath;
        }

        private static readonly string[] StarterFolders =
        {
            "remote", "root", "cmd_ssh", "cmd_nmap", "app_settings", "app_hardware"
        };

        private readonly Plugin _plugin;
        private readonly ContextTracker _context;
        private readonly TransitionPlayer _transitions = new TransitionPlayer();
        private readonly System.Random _rng = new System.Random();

        private DesktopFinder _finder;
        private Image _desktop;

        private Sprite _ownedSprite;
        private Texture2D _ownedTex;

        private string _currentId;
        private string _lastTheme;
        private float _timer;

        public WallpaperCycler(Plugin plugin, ContextTracker context)
        {
            _plugin = plugin;
            _context = context;
        }

        public void Attach(DesktopFinder finder)
        {
            _transitions.Dispose();
            DestroyOwned();
            _context.Reset();

            _finder = finder;
            _desktop = finder.GetComponent<Image>();
            _transitions.Attach(finder, _desktop);
            _timer = 0f;
            _currentId = null;
            _lastTheme = null;

            CreateStarterFolders();
            _plugin.Log.LogInfo($"desktop attached, wallpapers dir: {GetRootDir()}");
        }

        public void OnManualApply()
        {
            _transitions.Finish();
            if (_desktop != null && _ownedSprite != null && _desktop.sprite != _ownedSprite)
            {
                DestroyOwned();
            }
            else
            {
                _ownedSprite = null;
                _ownedTex = null;
            }

            _timer = 0f;
            _currentId = null;
        }

        public void Tick(float dt)
        {
            if (_finder == null || _desktop == null)
            {
                if (_ownedSprite != null || _ownedTex != null)
                {
                    _transitions.Dispose();
                    DestroyOwned();
                    _context.Reset();
                }
                return;
            }

            _transitions.Tick(dt);

            string theme = _plugin.ThemesEnabled.Value
                ? _context.GetActiveTheme(HasThemeImages)
                : null;

            if (_plugin.NextKey.Value.IsDown())
            {
                _lastTheme = theme;
                SwapNext(theme);
                _timer = 0f;
                return;
            }

            if (!_plugin.Enabled.Value) return;

            if (!string.Equals(theme, _lastTheme, StringComparison.OrdinalIgnoreCase))
            {
                _lastTheme = theme;
                if (_plugin.SwitchOnContextChange.Value)
                {
                    SwapNext(theme);
                    _timer = 0f;
                    return;
                }
            }

            _timer += dt;
            if (_timer >= Mathf.Max(5f, _plugin.Interval.Value))
            {
                _timer = 0f;
                SwapNext(theme);
            }
        }

        public void Dispose()
        {
            _transitions.Dispose();
            DestroyOwned();
            _finder = null;
            _desktop = null;
        }

        private void SwapNext(string theme)
        {
            var pool = BuildPool(theme);
            if (pool.Count == 0) return;

            Apply(PickNext(pool));
        }

        private List<Entry> BuildPool(string theme)
        {
            List<Entry> themed = null;
            if (!string.IsNullOrEmpty(theme))
            {
                themed = ScanDir(Path.Combine(GetThemesDir(), theme));
                if (themed.Count > 0 && _plugin.ThemeMode.Value == ContextMode.Exclusive)
                    return themed;
            }

            var pool = new List<Entry>();
            var mode = _plugin.Source.Value;

            if (mode == SourceMode.DefaultOnly || mode == SourceMode.All)
            {
                var builtins = _finder.wallpapers;
                if (builtins != null)
                {
                    for (int i = 0; i < builtins.Length; i++)
                    {
                        if (builtins[i] != null)
                            pool.Add(new Entry { Id = "default:" + i, Builtin = builtins[i] });
                    }
                }
            }

            if (mode == SourceMode.CustomOnly || mode == SourceMode.All)
                pool.AddRange(ScanDir(GetRootDir()));

            if (themed != null && themed.Count > 0 && _plugin.ThemeMode.Value == ContextMode.Blend)
                pool.AddRange(themed);

            return pool;
        }

        private Entry PickNext(List<Entry> pool)
        {
            if (pool.Count == 1) return pool[0];

            if (_plugin.Order.Value == OrderMode.Sequential)
            {
                int idx = pool.FindIndex(e => string.Equals(e.Id, _currentId, StringComparison.OrdinalIgnoreCase));
                return pool[(idx + 1) % pool.Count];
            }

            int pick = _rng.Next(pool.Count);
            if (string.Equals(pool[pick].Id, _currentId, StringComparison.OrdinalIgnoreCase))
                pick = (pick + 1 + _rng.Next(pool.Count - 1)) % pool.Count;

            return pool[pick];
        }

        private void Apply(Entry entry)
        {
            Sprite nextSprite;
            Texture2D newTex = null;
            Sprite newSprite = null;

            if (entry.Builtin != null)
            {
                nextSprite = entry.Builtin;
            }
            else
            {
                byte[] data;
                try
                {
                    data = File.ReadAllBytes(entry.FilePath);
                }
                catch (Exception ex)
                {
                    _plugin.Log.LogWarning($"couldn't read {entry.FilePath}: {ex.Message}");
                    return;
                }

                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(tex, data, true))
                {
                    UnityEngine.Object.Destroy(tex);
                    _plugin.Log.LogWarning($"bad image file: {entry.FilePath}");
                    return;
                }

                newTex = tex;
                newSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                nextSprite = newSprite;
            }

            var outgoing = _desktop.sprite;
            var prevSprite = _ownedSprite;
            var prevTex = _ownedTex;

            _ownedSprite = newSprite;
            _ownedTex = newTex;
            _currentId = entry.Id;

            _transitions.Play(
                outgoing,
                nextSprite,
                _plugin.Transition.Value,
                _plugin.TransitionDuration.Value,
                ParseColor(_plugin.AccentColor.Value),
                () => Free(prevSprite, prevTex));
        }

        private void DestroyOwned()
        {
            Free(_ownedSprite, _ownedTex);
            _ownedSprite = null;
            _ownedTex = null;
        }

        private static void Free(Sprite sprite, Texture2D tex)
        {
            if (sprite != null) UnityEngine.Object.Destroy(sprite);
            if (tex != null) UnityEngine.Object.Destroy(tex);
        }

        private string GetRootDir()
        {
            string custom = _plugin.CustomFolder.Value;
            return !string.IsNullOrWhiteSpace(custom)
                ? custom.Trim()
                : Path.Combine(Application.persistentDataPath, "Wallpapers");
        }

        private string GetThemesDir() => Path.Combine(GetRootDir(), "themes");

        private void CreateStarterFolders()
        {
            if (!_plugin.CreateThemeFolders.Value) return;
            try
            {
                string dir = GetThemesDir();
                Directory.CreateDirectory(dir);
                foreach (string name in StarterFolders)
                    Directory.CreateDirectory(Path.Combine(dir, name));
            }
            catch (Exception ex)
            {
                _plugin.Log.LogWarning($"couldn't create theme dirs: {ex.Message}");
            }
        }

        private bool HasThemeImages(string theme)
        {
            string dir = Path.Combine(GetThemesDir(), theme);
            if (!Directory.Exists(dir)) return false;

            try
            {
                foreach (string f in Directory.EnumerateFiles(dir, "*.*", SearchOption.TopDirectoryOnly))
                    if (IsImage(f)) return true;
            }
            catch (Exception ex)
            {
                _plugin.Log.LogWarning($"failed scanning {dir}: {ex.Message}");
            }

            return false;
        }

        private List<Entry> ScanDir(string dir)
        {
            var list = new List<Entry>();
            if (!Directory.Exists(dir)) return list;

            try
            {
                string[] files = Directory.GetFiles(dir, "*.*", SearchOption.TopDirectoryOnly);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);

                foreach (string f in files)
                {
                    if (IsImage(f))
                        list.Add(new Entry { Id = f, FilePath = f });
                }
            }
            catch (Exception ex)
            {
                _plugin.Log.LogWarning($"failed scanning {dir}: {ex.Message}");
            }

            return list;
        }

        private static bool IsImage(string path) =>
            path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".png", StringComparison.OrdinalIgnoreCase);

        private static Color ParseColor(string hex) =>
            !string.IsNullOrWhiteSpace(hex) && ColorUtility.TryParseHtmlString(hex.Trim(), out var c)
                ? c
                : new Color(0f, 1f, 0.67f, 1f);
    }
}
