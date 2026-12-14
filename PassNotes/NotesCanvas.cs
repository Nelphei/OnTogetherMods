using System;
using System.Collections.Generic;
using OnTogetherMods.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PassNotes
{
    // The window's background, its coloured patches (the picked row, the notes' bubbles) and all
    // text that comes from players: names, drawn with TextMeshPro like the game's name tags so they
    // keep their colours and other styling, and notes, drawn as plain text (a note's tags show as
    // typed, so nobody can send giant or invisible letters). Based on RoomHop/WindowCanvas.cs.
    //
    // Unity's immediate-mode GUI (the buttons and the typing box) always draws on top of this, so
    // the window's box is drawn here, under the names, and not with GUI.Box.
    //
    // Use it like Shared/TextBox.cs: from OnGUI, call Back first, then Fill, Name and Plain on every
    // frame they should show (1080p units from the top-left, inside PanelStack.Begin). Between
    // BeginClip and EndClip, what's drawn is cut off at the edges of that area (the notes, which
    // scroll). LateUpdate hides what wasn't drawn, and everything while Photo Mode takes a photo or
    // the game's eye button hides the UI.
    internal sealed class NotesCanvas
    {
        // Extra height above and below every name's box (see Name).
        private const float TallRoom = 10f;

        // Things made once and used again every frame; the ones not asked for this frame are hidden.
        private sealed class Pool<T> where T : Component
        {
            private readonly List<T> _items = new List<T>();
            private readonly List<int> _frames = new List<int>();
            public int Next;

            public T Take(Func<T> make)
            {
                if (Next >= _items.Count)
                {
                    _items.Add(make());
                    _frames.Add(-100);
                }
                _frames[Next] = Time.frameCount;
                return _items[Next++];
            }

            public void Show(bool shown, int frame)
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    bool on = shown && frame - _frames[i] <= 1;
                    if (_items[i].gameObject.activeSelf != on)
                    {
                        _items[i].gameObject.SetActive(on);
                    }
                }
            }
        }

        private readonly string _name;
        private GameObject _root;
        private RectTransform _back;
        private RectTransform _viewport;
        private Transform _fillParent;
        private Transform _textParent;
        private Transform _clipFillParent;
        private Transform _clipTextParent;
        private TextMeshProUGUI _measure;
        private readonly Pool<Image> _fills = new Pool<Image>();
        private readonly Pool<TextMeshProUGUI> _labels = new Pool<TextMeshProUGUI>();
        private readonly Pool<Image> _clipFills = new Pool<Image>();
        private readonly Pool<TextMeshProUGUI> _clipLabels = new Pool<TextMeshProUGUI>();
        private int _backFrame = -100;
        private int _clipFrame = -100;
        private bool _clipping;
        private Vector2 _clipOrigin;
        private Sprite _boxSprite;
        private Sprite _roundSprite;
        private bool _lookedForBox;

        public NotesCanvas(string name)
        {
            _name = name;
        }

        // The window's dark box. Call first in each OnGUI pass.
        public void Back(Rect rect)
        {
            Prepare();
            // OnGUI runs several times a frame, and each pass draws the same things in the same order.
            _fills.Next = 0;
            _labels.Next = 0;
            _clipFills.Next = 0;
            _clipLabels.Next = 0;
            _clipping = false;
            Place(_back, rect);
            _backFrame = Time.frameCount;
            if (!_lookedForBox)
            {
                _lookedForBox = true;
                Image image = _back.GetComponent<Image>();
                Sprite sprite = BoxSprite();
                if (sprite != null)
                {
                    image.sprite = sprite;
                    image.type = Image.Type.Sliced;
                    image.color = Color.white;
                }
            }
        }

        // From here to EndClip, patches and plain text are cut off at the edges of `area`.
        public void BeginClip(Rect area)
        {
            Prepare();
            if (!_viewport.gameObject.activeSelf)
            {
                _viewport.gameObject.SetActive(true);
            }
            Place(_viewport, area);
            _clipOrigin = area.position;
            _clipFrame = Time.frameCount;
            _clipping = true;
        }

        public void EndClip()
        {
            _clipping = false;
        }

        // A patch of colour, under every name and note: flat, or with round corners (a bubble).
        public void Fill(Rect rect, Color colour, bool round)
        {
            Prepare();
            Image fill = _clipping
                ? _clipFills.Take(() => NewFill(_clipFillParent))
                : _fills.Take(() => NewFill(_fillParent));
            Sprite sprite = round ? RoundSprite() : null;
            if (fill.sprite != sprite)
            {
                fill.sprite = sprite;
                fill.type = round ? Image.Type.Sliced : Image.Type.Simple;
            }
            fill.color = colour;
            Place(fill.rectTransform, Local(rect));
        }

        // One line of text with a player's name in it, cut short with "..." if it's too wide.
        public void Name(Rect rect, string text, Color colour, float size, TextAlignmentOptions alignment)
        {
            TextMeshProUGUI label = NextLabel(text, colour, size);
            label.richText = true;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            // TextMeshPro, cutting a line short with "...", hides everything from the first letter
            // that's taller than the box: a bigger <size>, or a letter from a taller fallback font
            // (other alphabets, symbols, emoji). So the box gets room above and below. The text is
            // centred on the row either way, and the width still cuts long names.
            Rect local = Local(rect);
            Place(label.rectTransform, new Rect(local.x, local.y - TallRoom, local.width, local.height + 2f * TallRoom));
        }

        // Plain text (tags show as typed), wrapped at the box's width: a note, or a small line under one.
        public void Plain(Rect rect, string text, Color colour, float size, TextAlignmentOptions alignment)
        {
            TextMeshProUGUI label = NextLabel(text, colour, size);
            label.richText = false;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            Place(label.rectTransform, Local(rect));
        }

        // How much room a note's text takes when it wraps at maxWidth: never wider than maxWidth.
        public Vector2 MeasurePlain(string text, float maxWidth, float size)
        {
            Prepare();
            TMP_FontAsset font = PlayerNames.NameTagFont();
            if (font != null && _measure.font != font)
            {
                _measure.font = font;
            }
            _measure.fontSize = size;
            // The width comes back as if on one line, the height as wrapped at maxWidth.
            Vector2 preferred = _measure.GetPreferredValues(text, maxWidth, 0f);
            return new Vector2(Mathf.Min(Mathf.Ceil(preferred.x) + 1f, maxWidth), Mathf.Ceil(preferred.y));
        }

        public void LateUpdate()
        {
            if (_root == null)
            {
                return;
            }
            int frame = Time.frameCount;
            bool shown = frame - _backFrame <= 1 && !PanelStack.Hidden;
            if (_root.activeSelf != shown)
            {
                _root.SetActive(shown);
            }
            _fills.Show(shown, frame);
            _labels.Show(shown, frame);
            bool clipShown = shown && frame - _clipFrame <= 1;
            if (_viewport.gameObject.activeSelf != clipShown)
            {
                _viewport.gameObject.SetActive(clipShown);
            }
            _clipFills.Show(clipShown, frame);
            _clipLabels.Show(clipShown, frame);
        }

        public void Destroy()
        {
            if (_root != null)
            {
                Object.Destroy(_root);
            }
            if (_roundSprite != null)
            {
                Object.Destroy(_roundSprite.texture);
                Object.Destroy(_roundSprite);
            }
        }

        private TextMeshProUGUI NextLabel(string text, Color colour, float size)
        {
            Prepare();
            TextMeshProUGUI label = _clipping
                ? _clipLabels.Take(() => NewLabel("Text", _clipTextParent))
                : _labels.Take(() => NewLabel("Text", _textParent));
            if (label.text != text)
            {
                label.text = text;
            }
            label.color = colour;
            label.fontSize = size;
            TMP_FontAsset font = PlayerNames.NameTagFont();
            if (font != null && label.font != font)
            {
                label.font = font;
            }
            return label;
        }

        // Inside BeginClip, things are children of the clipped area and placed from its corner.
        private Rect Local(Rect rect)
        {
            return _clipping ? new Rect(rect.position - _clipOrigin, rect.size) : rect;
        }

        private static void Place(RectTransform t, Rect rect)
        {
            t.anchoredPosition = new Vector2(rect.x, -rect.y);
            t.sizeDelta = rect.size;
        }

        private void Prepare()
        {
            if (_root == null)
            {
                Build();
            }
            if (!_root.activeSelf && !PanelStack.Hidden)
            {
                _root.SetActive(true);
            }
        }

        private void Build()
        {
            // Named so Photo Mode leaves it alone when it hides the game's UI.
            _root = new GameObject(PanelStack.CanvasPrefix + _name);
            Object.DontDestroyOnLoad(_root);
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue - 1;
            // Laid out in 1080p units, scaled to the real screen height, like PanelStack.Begin.
            var scaler = _root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            // Later children draw on top: the box, the patches, the clipped area (its own patches,
            // then its text), then the rest of the text.
            var back = new GameObject("Box", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            back.transform.SetParent(_root.transform, false);
            _back = TopLeft(back);
            var image = back.GetComponent<Image>();
            image.raycastTarget = false;
            image.color = new Color(0f, 0f, 0f, 0.65f);

            _fillParent = Layer("Fills", _root.transform);

            var viewport = new GameObject("Clipped", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(_root.transform, false);
            _viewport = TopLeft(viewport);
            _clipFillParent = Layer("Fills", _viewport);
            _clipTextParent = Layer("Texts", _viewport);

            _textParent = Layer("Texts", _root.transform);

            // Never shown: it only works out how big a note's text is.
            _measure = NewLabel("Measure", _textParent);
            _measure.richText = false;
            _measure.alignment = TextAlignmentOptions.TopLeft;
            _measure.textWrappingMode = TextWrappingModes.Normal;
            _measure.overflowMode = TextOverflowModes.Overflow;
            _measure.text = "";
            _measure.rectTransform.sizeDelta = Vector2.zero;

            _root.SetActive(false);
        }

        // An empty holder at its parent's top-left corner, so its children are placed from there.
        private static Transform Layer(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform t = TopLeft(go);
            t.anchoredPosition = Vector2.zero;
            t.sizeDelta = Vector2.zero;
            return t;
        }

        private static Image NewFill(Transform parent)
        {
            var go = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            TopLeft(go);
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI NewLabel(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            TopLeft(go);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform TopLeft(GameObject go)
        {
            var t = (RectTransform)go.transform;
            t.anchorMin = t.anchorMax = t.pivot = new Vector2(0f, 1f);   // placed from the top-left
            return t;
        }

        // The same dark box as PanelStack.MakeStyle, from Unity's built-in GUI skin, which can only be
        // read inside OnGUI.
        private Sprite BoxSprite()
        {
            if (_boxSprite == null)
            {
                GUIStyle box = GUI.skin.box;
                Texture2D texture = box.normal.background;
                if (texture != null)
                {
                    RectOffset border = box.border;
                    _boxSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                        new Vector4(border.left, border.bottom, border.right, border.top));
                }
            }
            return _boxSprite;
        }

        // A white square with round corners, stretched from its middle and tinted per patch.
        private Sprite RoundSprite()
        {
            if (_roundSprite == null)
            {
                const int size = 32;
                const float radius = 9f;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                float half = size / 2f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                        float qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                        float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                        float distance = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - distance)));
                    }
                }
                texture.Apply();
                _roundSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(12f, 12f, 12f, 12f));
                _roundSprite.hideFlags = HideFlags.HideAndDontSave;
            }
            return _roundSprite;
        }
    }
}
