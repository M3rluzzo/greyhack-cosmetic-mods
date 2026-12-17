using System;
using UnityEngine;
using UnityEngine.UI;

namespace GreyHackDynamicWallpapers
{
    public enum TransitionStyle
    {
        None,
        Crossfade,
        ZoomFade,
        Slide,
        ScanlineWipe,
        CyberGlitch,
        CrtShutter,
        Random
    }

    internal class TransitionPlayer : IDisposable
    {
        private static readonly TransitionStyle[] Randomable =
        {
            TransitionStyle.Crossfade,
            TransitionStyle.ZoomFade,
            TransitionStyle.Slide,
            TransitionStyle.ScanlineWipe,
            TransitionStyle.CyberGlitch,
            TransitionStyle.CrtShutter
        };

        private readonly System.Random _rng = new System.Random();

        private Image _desktop;
        private Image _overlay;
        private RectTransform _overlayRect;
        private Image _bar;
        private RectTransform _barRect;

        private bool _playing;
        private float _elapsed;
        private float _duration;
        private TransitionStyle _style;
        private Color _accent;
        private Action _onDone;

        public void Attach(DesktopFinder finder, Image desktopImage)
        {
            Dispose();
            _desktop = desktopImage;

            // child index 0 puts the overlay right above the wallpaper and behind desktop icons/windows
            var go = new GameObject("WallpaperTransitionOverlay", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(finder.transform, false);
            go.transform.SetSiblingIndex(0);

            _overlayRect = go.GetComponent<RectTransform>();
            Stretch(_overlayRect);

            _overlay = go.GetComponent<Image>();
            _overlay.raycastTarget = false;
            _overlay.preserveAspect = _desktop.preserveAspect;
            go.SetActive(false);

            var barGo = new GameObject("WallpaperTransitionBar", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(go.transform, false);

            _barRect = barGo.GetComponent<RectTransform>();
            _bar = barGo.GetComponent<Image>();
            _bar.raycastTarget = false;
            barGo.SetActive(false);
        }

        public void Play(Sprite from, Sprite to, TransitionStyle style, float duration, Color accent, Action onDone)
        {
            Finish();
            _desktop.sprite = to;

            if (style == TransitionStyle.None || from == null || _overlay == null || duration <= 0.01f)
            {
                onDone?.Invoke();
                return;
            }

            _style = style == TransitionStyle.Random
                ? Randomable[_rng.Next(Randomable.Length)]
                : style;

            _duration = duration;
            _elapsed = 0f;
            _accent = accent;
            _onDone = onDone;
            _playing = true;

            ResetOverlay(from);
            SetupStyle(_style);
            _overlay.gameObject.SetActive(true);
            Step(0f);
        }

        public void Tick(float dt)
        {
            if (!_playing) return;
            if (_overlay == null) { Finish(); return; }

            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _duration);
            Step(t);

            if (t >= 1f) Finish();
        }

        public void Finish()
        {
            if (!_playing) return;
            _playing = false;

            if (_bar != null) _bar.gameObject.SetActive(false);
            if (_overlay != null)
            {
                _overlay.sprite = null;
                _overlay.gameObject.SetActive(false);
            }

            var cb = _onDone;
            _onDone = null;
            cb?.Invoke();
        }

        public void Dispose()
        {
            Finish();
            if (_overlay != null) UnityEngine.Object.Destroy(_overlay.gameObject);
            _overlay = null;
            _overlayRect = null;
            _bar = null;
            _barRect = null;
            _desktop = null;
        }

        private void ResetOverlay(Sprite sprite)
        {
            _overlay.sprite = sprite;
            _overlay.color = Color.white;
            _overlay.type = Image.Type.Simple;
            _overlay.fillAmount = 1f;

            Stretch(_overlayRect);
            _overlayRect.anchoredPosition = Vector2.zero;
            _overlayRect.localScale = Vector3.one;

            _bar.color = _accent;
            _bar.gameObject.SetActive(false);
        }

        private void SetupStyle(TransitionStyle style)
        {
            if (style == TransitionStyle.ScanlineWipe)
            {
                _overlay.type = Image.Type.Filled;
                _overlay.fillMethod = Image.FillMethod.Horizontal;
                _overlay.fillOrigin = (int)Image.OriginHorizontal.Right;
                _overlay.fillAmount = 1f;

                _barRect.anchorMin = new Vector2(0f, 0f);
                _barRect.anchorMax = new Vector2(0f, 1f);
                _barRect.pivot = new Vector2(0.5f, 0.5f);
                _barRect.sizeDelta = new Vector2(4f, 0f);
                _barRect.anchoredPosition = Vector2.zero;
                _bar.gameObject.SetActive(true);
            }
            else if (style == TransitionStyle.CyberGlitch)
            {
                _overlay.type = Image.Type.Filled;
                _overlay.fillMethod = Image.FillMethod.Vertical;
                _overlay.fillOrigin = (int)Image.OriginVertical.Bottom;
                _overlay.fillAmount = 1f;
            }
            else if (style == TransitionStyle.CrtShutter)
            {
                _barRect.anchorMin = new Vector2(0f, 0.5f);
                _barRect.anchorMax = new Vector2(1f, 0.5f);
                _barRect.pivot = new Vector2(0.5f, 0.5f);
                _barRect.sizeDelta = new Vector2(0f, 4f);
                _barRect.anchoredPosition = Vector2.zero;
                _bar.gameObject.SetActive(true);
            }
        }

        private void Step(float t)
        {
            float e = EaseInOut(t);

            switch (_style)
            {
                case TransitionStyle.Crossfade:
                    _overlay.color = new Color(1f, 1f, 1f, 1f - e);
                    break;

                case TransitionStyle.ZoomFade:
                    float s = Mathf.Lerp(1f, 1.06f, e);
                    _overlayRect.localScale = new Vector3(s, s, 1f);
                    _overlay.color = new Color(1f, 1f, 1f, 1f - e);
                    break;

                case TransitionStyle.Slide:
                    float w = _overlayRect.rect.width > 1f ? _overlayRect.rect.width : Screen.width;
                    _overlayRect.anchoredPosition = new Vector2(-w * e, 0f);
                    _overlay.color = new Color(1f, 1f, 1f, 1f - e * 0.85f);
                    break;

                case TransitionStyle.ScanlineWipe:
                    _overlay.fillAmount = 1f - e;
                    _barRect.anchorMin = new Vector2(e, 0f);
                    _barRect.anchorMax = new Vector2(e, 1f);
                    _barRect.anchoredPosition = Vector2.zero;
                    _bar.color = new Color(_accent.r, _accent.g, _accent.b, Mathf.Sin(t * Mathf.PI) * 0.9f);
                    break;

                case TransitionStyle.CyberGlitch:
                    int k = Mathf.FloorToInt(t * 16f);
                    float jitter = (k % 2 == 0 ? 1f : -1f) * (1f - t) * 22f * (k % 3 == 0 ? 1.4f : 0.6f);
                    _overlayRect.anchoredPosition = new Vector2(jitter, 0f);
                    _overlay.fillAmount = Mathf.Clamp01(1f - e * 1.15f);
                    _overlay.color = new Color(1f, 1f, 1f, (1f - e) * (k % 5 == 0 ? 0.65f : 1f));
                    break;

                case TransitionStyle.CrtShutter:
                    if (t < 0.55f)
                    {
                        float p = EaseInOut(t / 0.55f);
                        _overlayRect.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.012f, p), 1f);
                        _bar.color = new Color(_accent.r, _accent.g, _accent.b, p * 0.95f);
                    }
                    else
                    {
                        float p = EaseInOut((t - 0.55f) / 0.45f);
                        _overlayRect.localScale = new Vector3(1f, 0.012f, 1f);
                        _overlay.color = new Color(1f, 1f, 1f, 1f - p);
                        _bar.color = new Color(_accent.r, _accent.g, _accent.b, (1f - p) * 0.95f);
                    }
                    break;
            }
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static float EaseInOut(float t) =>
            t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }
}
