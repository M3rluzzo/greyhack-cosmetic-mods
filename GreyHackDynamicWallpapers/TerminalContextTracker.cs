using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GreyHackDynamicWallpapers
{
    internal class ContextTracker
    {
        private class TermInfo
        {
            public Terminal Term;
            public bool Remote;
            public bool Root;
            public float LastSeen;
        }

        private class WindowInfo
        {
            public Ventana Window;
            public string Theme;
            public float OpenedAt;
        }

        private static readonly Dictionary<string, string> WindowNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "HardwareInstallation", "app_hardware" },
            { "SettingsWindow", "app_settings" },
            { "Apariencia", "app_appearance" },
            { "HtmlBrowser", "app_browser" },
            { "MailWindow", "app_mail" },
            { "MapConnections", "app_map" }
        };

        private readonly Plugin _plugin;
        private readonly Dictionary<int, TermInfo> _terms = new Dictionary<int, TermInfo>();
        private readonly Dictionary<int, WindowInfo> _windows = new Dictionary<int, WindowInfo>();
        private readonly List<int> _stale = new List<int>();

        private string _activeCmd;
        private float _cmdExpiresAt;

        public ContextTracker(Plugin plugin)
        {
            _plugin = plugin;
        }

        public void OnTerminalRemote(Terminal term, bool isRemote, string user)
        {
            int id = term.GetInstanceID();
            if (!_terms.TryGetValue(id, out var info))
            {
                info = new TermInfo { Term = term };
                _terms[id] = info;
            }

            info.Term = term;
            info.Remote = isRemote;
            info.Root = string.Equals(user, "root", StringComparison.OrdinalIgnoreCase);
            info.LastSeen = Time.unscaledTime;
        }

        public void OnCommand(string raw)
        {
            string cmd = ParseCommandName(raw);
            if (string.IsNullOrEmpty(cmd)) return;

            _activeCmd = cmd;
            _cmdExpiresAt = Time.unscaledTime + Mathf.Max(5f, _plugin.CommandThemeDuration.Value);
        }

        public void OnWindowOpened(Ventana window)
        {
            if (window is DesktopFinder || window is Terminal) return;

            string cls = window.GetType().Name;
            string theme = WindowNames.TryGetValue(cls, out var alias)
                ? alias
                : "app_" + cls.ToLowerInvariant();

            _windows[window.GetInstanceID()] = new WindowInfo
            {
                Window = window,
                Theme = theme,
                OpenedAt = Time.unscaledTime
            };
        }

        public string GetActiveTheme(Func<string, bool> hasImages)
        {
            Prune();

            WindowInfo topWindow = null;
            foreach (var w in _windows.Values)
            {
                if (!hasImages(w.Theme)) continue;
                if (topWindow == null || w.OpenedAt > topWindow.OpenedAt)
                    topWindow = w;
            }
            if (topWindow != null) return topWindow.Theme;

            if (_activeCmd != null && Time.unscaledTime >= _cmdExpiresAt)
                _activeCmd = null;

            if (_activeCmd != null)
            {
                string cmdTheme = "cmd_" + _activeCmd;
                if (hasImages(cmdTheme)) return cmdTheme;
            }

            bool anyRemote = false;
            bool anyRoot = false;
            TermInfo latest = null;

            foreach (var t in _terms.Values)
            {
                if (latest == null || t.LastSeen > latest.LastSeen) latest = t;
                if (t.Remote) anyRemote = true;
                if (t.Root) anyRoot = true;
            }

            if (((latest != null && latest.Root) || anyRoot) && hasImages("root"))
                return "root";

            if (((latest != null && latest.Remote) || anyRemote) && hasImages("remote"))
                return "remote";

            return null;
        }

        public void Reset()
        {
            _terms.Clear();
            _windows.Clear();
            _activeCmd = null;
            _cmdExpiresAt = 0f;
        }

        private void Prune()
        {
            _stale.Clear();
            foreach (var kv in _terms)
                if (kv.Value.Term == null) _stale.Add(kv.Key);
            for (int i = 0; i < _stale.Count; i++) _terms.Remove(_stale[i]);

            _stale.Clear();
            foreach (var kv in _windows)
                if (kv.Value.Window == null || !kv.Value.Window.gameObject.activeInHierarchy) _stale.Add(kv.Key);
            for (int i = 0; i < _stale.Count; i++) _windows.Remove(_stale[i]);
        }

        private static string ParseCommandName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;

            string s = raw.Trim();
            int space = s.IndexOfAny(new[] { ' ', '\t' });
            if (space > 0) s = s.Substring(0, space);

            int slash = s.LastIndexOfAny(new[] { '/', '\\' });
            if (slash >= 0 && slash + 1 < s.Length) s = s.Substring(slash + 1);

            s = s.ToLowerInvariant();
            if (s.Length == 0 || s.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                return null;

            return s;
        }
    }
}
