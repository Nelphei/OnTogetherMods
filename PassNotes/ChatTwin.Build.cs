using System;
using System.Collections.Generic;
using OnTogetherMods.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PassNotes
{
    // Making the notes box out of copies of the game's chat box parts (see ChatParts for the layout).
    //
    // What's made, all on the game's own canvas beside the chat box:
    //   PassNotes Box      a copy of the chat box's frame (tabs, hide button, background, drag
    //                      handle) in a box of its own, for the Separate layout
    //   PassNotes Body     the lines, the typing box and its background. It sits in the box of its
    //                      own, or inside the game's chat box while the Notes tab is picked (Stacked)
    //   PassNotes Tab      the Notes tab, a copy of the Local tab, in the chat box's row of tabs
    //   PassNotes Button   a copy of the small button a hidden chat box leaves behind
    //
    // The copies come with the scene's wiring (buttons that call UIManager, texts that follow the
    // game's language), so each is made under a switched-off holder, where nothing in it wakes up,
    // rewired, and only then moved into place.
    internal sealed partial class ChatTwin
    {
        public enum BuildResult
        {
            Built,
            NotYet,     // the world is still loading: try again
            Failed,     // the chat box isn't what this was written for
        }

        // The notes' own colours, beside the chat box's green (Global) and orange (Local).
        private static readonly Color Pink = new Color32(0xF0, 0xA8, 0xB8, 0xFF);
        private static readonly Color PinkText = new Color32(0xC0, 0x56, 0x70, 0xFF);
        private static readonly Color Lilac = new Color32(0xC9, 0xB8, 0xEA, 0xFF);
        private static readonly Color LilacText = new Color32(0x84, 0x66, 0xC2, 0xFF);

        // A tab's height when it's the picked one, and when it isn't (UIManager.ButtonGlobal).
        private const float TabTall = 86.3f;
        private const float TabShort = 66.3f;
        // The pink edge round the typing box, in canvas units: half the weight of the frame's own
        // dark lines (8), about 2 pixels on a 1080p screen.
        private const float InputEdge = 4f;

        // One tab: a copy of the chat box's Global or Local tab button.
        private sealed class Tab
        {
            public RectTransform Rect;
            public Image Back;
            public TMP_Text Label;
            public GameObject Badge;
            public TMP_Text BadgeText;
            // Everything that fades with the frame but the label, whose colour also says "picked".
            public Graphic[] Fading;
            public Color IdleText;
            public bool Picked;

            private string _label;
            private int _count = -1;

            public void Show(string label, bool picked, int count)
            {
                Picked = picked;
                if (_label != label)
                {
                    _label = label;
                    Label.text = label;
                }
                if (_count != count)
                {
                    _count = count;
                    if (Badge != null)
                    {
                        Badge.SetActive(count > 0);
                        if (BadgeText != null && count > 0)
                        {
                            BadgeText.text = count > 99 ? "99" : count.ToString();
                        }
                    }
                }
            }

            // Grows or shrinks towards its height, and takes the frame's see-through.
            public void Step(float dt, float alpha, Color pickedText)
            {
                Vector2 size = Rect.sizeDelta;
                float target = Picked ? TabTall : TabShort;
                if (!Mathf.Approximately(size.y, target))
                {
                    size.y = Mathf.MoveTowards(size.y, target, 100f * dt);
                    Rect.sizeDelta = size;
                }
                Color text = Picked ? pickedText : IdleText;
                text.a = alpha;
                if (Label.color != text)
                {
                    Label.color = text;
                }
                foreach (Graphic graphic in Fading)
                {
                    SetAlpha(graphic, alpha);
                }
            }
        }

        private ChatParts _p;
        private RectTransform _holder;
        private RectTransform _body;
        private CanvasGroup _bodyGroup;
        private RectTransform _box;
        private GameObject _frame;
        private CanvasGroup _frameGroup;
        private RectTransform _button;
        private CanvasGroup _buttonGroup;
        private GameObject _buttonBadge;
        private TMP_Text _buttonBadgeText;
        private Tab _nameTab;
        private Tab _peopleTab;
        private Tab _stackTab;

        private ScrollRect _scroll;
        private RectTransform _scrollRect;
        private Image _scrollImage;
        private RectTransform _content;
        private Vector2 _scrollBaseSize;
        private Vector2 _scrollBasePos;

        private TMP_InputField _input;
        private RectTransform _inputRect;
        private Vector2 _inputBase;
        private TMP_Text _placeholder;
        private Color _typedColour;
        private Image _inputBg;
        private RectTransform _inputBgRect;
        private Vector2 _inputBgBase;
        private Color _inputBgColour;

        // True once the box is made and the game's chat box is still there.
        public bool Ready =>
            _p != null && _p.Alive && _body != null && _box != null && _frame != null && _button != null &&
            _input != null && _content != null && _stackTab != null && _stackTab.Rect != null;

        // False if the game's tab buttons couldn't be patched: the notes then keep their own box.
        public bool CanStack => TabPatches.Applied;

        public BuildResult TryBuild(out string why)
        {
            ChatParts parts = ChatParts.Find(out why, out bool notYet);
            if (parts == null)
            {
                return notYet ? BuildResult.NotYet : BuildResult.Failed;
            }
            try
            {
                Build(parts);
                _p = parts;
                _stacked = S.Layout.Value == NotesLayout.Stacked && CanStack;
                _shrunk = true;
                _tabPicked = false;
                _showList = _picked == 0 || _book.With(_picked) == null;
                _linesDirty = true;
                _snapBottom = true;
                _eyeWasHidden = PanelStack.GameUIHidden;
                return BuildResult.Built;
            }
            catch (Exception e)
            {
                why = $"{e.GetType().Name}: {e.Message}";
                Plugin.Log.LogError(e);
                DestroyObjects();
                Drop();
                return BuildResult.Failed;
            }
        }

        // Takes the box down (the Window layout was picked, or the mod is going away) and gives
        // the chat box back as the game left it.
        public void Destroy()
        {
            if (_p == null && _body == null && _box == null && _button == null && _stackTab == null && _holder == null)
            {
                return;
            }
            try
            {
                if (_p != null && _p.Alive)
                {
                    if (_input != null)
                    {
                        DropFocus();
                    }
                    if (_tabPicked)
                    {
                        LeaveTabToChat();
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            DestroyObjects();
            Drop();
        }

        // Forgets the box without touching it: the scene it was in has gone.
        public void Drop()
        {
            _p = null;
            _holder = null;
            _body = null;
            _bodyGroup = null;
            _box = null;
            _frame = null;
            _frameGroup = null;
            _button = null;
            _buttonGroup = null;
            _buttonBadge = null;
            _buttonBadgeText = null;
            _nameTab = null;
            _peopleTab = null;
            _stackTab = null;
            _scroll = null;
            _scrollRect = null;
            _scrollImage = null;
            _content = null;
            _input = null;
            _inputRect = null;
            _placeholder = null;
            _inputBg = null;
            _inputBgRect = null;
            _lines.Clear();
            _used = 0;
            if (_lineMaterial != null)
            {
                Object.Destroy(_lineMaterial);
                _lineMaterial = null;
            }
            _materialRefresh = 0;
            _watched = null;
            _watchedLast = null;

            _shrunk = true;
            _tabPicked = false;
            _boxActive = false;
            _boxAlpha = 0f;
            _dragging = false;
            _writing = false;
            _keysUntil = -1;
            _focusUntil = -1;
            _settleUntil = -1;
            _letGo = false;
            _inputExtra = 0f;
            _lineHeight = 0f;
            _hint = null;
            _bump = 0f;
        }

        private void DestroyObjects()
        {
            Kill(_holder);
            Kill(_body);
            Kill(_box);
            Kill(_button);
            if (_stackTab != null)
            {
                Kill(_stackTab.Rect);
            }
        }

        private static void Kill(Component part)
        {
            if (part != null)
            {
                Object.Destroy(part.gameObject);
            }
        }

        private void Build(ChatParts p)
        {
            int layer = p.Container.gameObject.layer;
            _holder = NewRect("PassNotes Holder", layer);
            _holder.gameObject.SetActive(false);
            _holder.SetParent(p.Group, false);

            MakeLineMaterial(p);
            BuildBody(p, layer);
            BuildBox(p, layer);
            BuildButton(p);
            BuildStackTab(p);

            // Out of the holder, still switched off: LateUpdate shows what the layout asks for.
            _box.gameObject.SetActive(false);
            _box.SetParent(p.Group, false);
            _box.anchoredPosition = ClampBox(p, StartPosition(p));
            _button.gameObject.SetActive(false);
            _button.SetParent(p.Group, false);
            _body.gameObject.SetActive(false);
            _body.SetParent(_box, false);
            _stackTab.Rect.gameObject.SetActive(false);
            _stackTab.Rect.SetParent(p.LocalTab.parent, false);
            // One tab's width further along the row than Local.
            _stackTab.Rect.anchoredPosition = p.LocalTab.anchoredPosition +
                new Vector2(p.LocalTab.anchoredPosition.x - p.GlobalTab.anchoredPosition.x, 0f);
            _stackTab.Rect.sizeDelta = new Vector2(_stackTab.Rect.sizeDelta.x, TabShort);

            Object.Destroy(_holder.gameObject);
            _holder = null;
        }

        // The lines, the typing box and its background: the part that's the same in both layouts.
        private void BuildBody(ChatParts p, int layer)
        {
            _body = NewRect("PassNotes Body", layer);
            _body.SetParent(_holder, false);
            // Laid over the chat box's own rectangle, so the copies keep the places they had in it.
            _body.anchorMin = Vector2.zero;
            _body.anchorMax = Vector2.zero;
            _body.pivot = Vector2.zero;
            _body.anchoredPosition = Vector2.zero;
            _body.sizeDelta = p.Container.sizeDelta;
            _bodyGroup = _body.gameObject.AddComponent<CanvasGroup>();

            GameObject lines = Object.Instantiate(p.LocalPanel, _body, false);
            lines.name = "PassNotes Lines";
            lines.SetActive(true);
            _scroll = lines.GetComponent<ScrollRect>();
            _scrollRect = (RectTransform)lines.transform;
            _scrollImage = lines.GetComponent<Image>();
            _content = _scroll.content;
            // The copy came with the chat's own lines.
            for (int i = _content.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(_content.GetChild(i).gameObject);
            }
            _content.anchoredPosition = new Vector2(_content.anchoredPosition.x, 0f);
            _scrollBaseSize = _scrollRect.sizeDelta;
            _scrollBasePos = _scrollRect.anchoredPosition;

            if (p.InputBg != null)
            {
                _inputBg = Object.Instantiate(p.InputBg, _body, false);
                _inputBg.name = "PassNotes InputBg";
                _inputBg.gameObject.SetActive(true);
                _inputBg.raycastTarget = false;
                _inputBgRect = _inputBg.rectTransform;
                PivotToBottom(_inputBgRect);
                _inputBgBase = _inputBgRect.sizeDelta;
                // The game fades this with the frame, so the copy may have been made see-through.
                _inputBgColour = _inputBg.color;
                _inputBgColour.a = 1f;
                // A thin pink edge, so the notes' typing box is never taken for the chat's own. It
                // fades with the background (useGraphicAlpha), and grows with it.
                UnityEngine.UI.Outline edge = _inputBg.gameObject.AddComponent<UnityEngine.UI.Outline>();
                edge.effectColor = Pink;
                edge.effectDistance = new Vector2(InputEdge, -InputEdge);
                edge.useGraphicAlpha = true;
            }

            _input = Object.Instantiate(p.Input, _body, false);
            _input.name = "PassNotes Input";
            _input.gameObject.SetActive(true);
            _inputRect = (RectTransform)_input.transform;
            PivotToBottom(_inputRect);
            _inputBase = _inputRect.sizeDelta;
            StripLocalizers(_input.gameObject);
            // A typing box makes its caret when it's first shown, and the copy makes its own: the
            // chat box's caret that came along would be left lying there.
            foreach (TMP_SelectionCaret caret in _input.GetComponentsInChildren<TMP_SelectionCaret>(true))
            {
                Object.DestroyImmediate(caret.gameObject);
            }

            // The scene wires the chat's typing box to UIManager and TaskManager. The copy gets its
            // own wiring, which calls the same game code where that's wanted (see ChatTwin.cs).
            _input.onSelect = new TMP_InputField.SelectionEvent();
            _input.onDeselect = new TMP_InputField.SelectionEvent();
            _input.onEndEdit = new TMP_InputField.SubmitEvent();
            _input.onSubmit = new TMP_InputField.SubmitEvent();
            _input.onValueChanged = new TMP_InputField.OnChangeEvent();
            _input.onSelect.AddListener(OnInputSelected);
            _input.onDeselect.AddListener(OnInputDeselected);
            _input.onSubmit.AddListener(OnInputSubmitted);
            _input.onValueChanged.AddListener(OnInputChanged);

            _input.characterLimit = Wire.MaxLetters;
            // Wraps, and Enter passes the note.
            _input.lineType = TMP_InputField.LineType.MultiLineSubmit;
            // Tags show as typed, like the note the other player gets.
            _input.richText = false;
            // Esc stops typing and keeps what you wrote.
            _input.restoreOriginalTextOnEscape = false;
            _input.onFocusSelectAll = false;
            _input.readOnly = false;
            _input.SetTextWithoutNotify("");
            _typedColour = _input.textComponent.color;
            _typedColour.a = 1f;
            _placeholder = _input.placeholder as TMP_Text;
        }

        // The frame of the box of its own: a copy of the chat box's frame, with the Global and Local
        // tabs turned into the name tab and the People tab.
        private void BuildBox(ChatParts p, int layer)
        {
            _box = NewRect("PassNotes Box", layer);
            _box.SetParent(_holder, false);
            _box.anchorMin = p.Container.anchorMin;
            _box.anchorMax = p.Container.anchorMax;
            _box.pivot = p.Container.pivot;
            _box.sizeDelta = p.Container.sizeDelta;

            _frame = Object.Instantiate(p.Frame, _box, false);
            _frame.name = "PassNotes Frame";
            Transform frame = _frame.transform;
            Transform original = p.Frame.transform;

            // Each part of the copy is found by where its original sits, before anything is taken out.
            Transform nameTab = Mirror(p.GlobalTab, original, frame);
            Transform peopleTab = Mirror(p.LocalTab, original, frame);
            Transform hide = Mirror(p.HideButton, original, frame);
            Transform inputBg = p.InputBg != null ? Mirror(p.InputBg.transform, original, frame) : null;
            if (nameTab == null || peopleTab == null || hide == null)
            {
                throw new InvalidOperationException("the copy of the chat box's frame doesn't match it");
            }

            StripLocalizers(_frame);
            // The game fades the frame's pictures and texts one by one, so the copy may have been
            // made while they were see-through. The frame's own picture is see-through on purpose.
            Graphic root = _frame.GetComponent<Graphic>();
            foreach (Graphic graphic in _frame.GetComponentsInChildren<Graphic>(true))
            {
                if (graphic != root)
                {
                    SetAlpha(graphic, 1f);
                }
            }
            _frameGroup = _frame.AddComponent<CanvasGroup>();

            Button frameButton = _frame.GetComponent<Button>();
            if (frameButton != null)
            {
                frameButton.onClick = new Button.ButtonClickedEvent();
                frameButton.onClick.AddListener(BringForward);
            }

            _nameTab = MakeTab(nameTab, p.GlobalTab, p.GlobalTabText, p.GlobalBadge, Pink, PinkText, OnNameTab);
            _peopleTab = MakeTab(peopleTab, p.LocalTab, p.LocalTabText, p.LocalBadge, Lilac, LilacText, OnPeopleTab);

            Button hideButton = hide.GetComponent<Button>();
            hideButton.onClick = new Button.ButtonClickedEvent();
            hideButton.onClick.AddListener(OnHideButton);

            // The drag handle: the scene has it move the chat box.
            foreach (EventTrigger trigger in _frame.GetComponentsInChildren<EventTrigger>(true))
            {
                trigger.triggers = new List<EventTrigger.Entry>
                {
                    Entry(EventTriggerType.BeginDrag, BeginDrag),
                    Entry(EventTriggerType.Drag, Drag),
                    Entry(EventTriggerType.EndDrag, EndDrag),
                };
            }

            // The frame moves the box too: its edges, and the tabs and hide button on it. The handle
            // alone is small, and where the game draws its own buttons over it, it can't be reached.
            BoxGrip grip = _frame.AddComponent<BoxGrip>();
            grip.Begin = BeginDrag;
            grip.Move = Drag;
            grip.End = EndDrag;

            // The typing box's background comes with the body.
            if (inputBg != null)
            {
                Object.DestroyImmediate(inputBg.gameObject);
            }
        }

        // The small button a shrunk notes box leaves at the edge of the screen, under the chat's own.
        private void BuildButton(ChatParts p)
        {
            _button = Object.Instantiate(p.ShowButton, _holder, false);
            _button.name = "PassNotes Button";
            _button.gameObject.SetActive(true);
            Transform badge = p.ShowBadge != null ? Mirror(p.ShowBadge.transform, p.ShowButton, _button) : null;

            // The scene also has a click on the chat's button wake the mini mode controls.
            foreach (EventTrigger trigger in _button.GetComponents<EventTrigger>())
            {
                Object.DestroyImmediate(trigger);
            }
            Button button = _button.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(OnNoteButton);

            _buttonGroup = _button.GetComponent<CanvasGroup>();
            if (_buttonGroup == null)
            {
                _buttonGroup = _button.gameObject.AddComponent<CanvasGroup>();
            }
            _buttonGroup.alpha = 1f;
            _buttonGroup.interactable = true;
            _buttonGroup.blocksRaycasts = true;

            Image back = _button.GetComponent<Image>();
            if (back != null)
            {
                back.color = Pink;
            }
            _buttonBadge = badge != null ? badge.gameObject : null;
            _buttonBadgeText = _buttonBadge != null ? _buttonBadge.GetComponentInChildren<TMP_Text>(true) : null;
            if (_buttonBadge != null)
            {
                _buttonBadge.SetActive(false);
            }

            // The chat's button has an arrow on it. This one gets a little folded note.
            Transform arrow = _button.Find("Image_Arrow");
            Image picture = arrow != null ? arrow.GetComponent<Image>() : null;
            if (picture != null)
            {
                picture.sprite = NoteSprite();
                picture.type = Image.Type.Simple;
                picture.preserveAspect = true;
                picture.rectTransform.localScale = Vector3.one;
                picture.rectTransform.sizeDelta = new Vector2(48f, 36f);
            }
        }

        // The Notes tab for the chat box's own row of tabs.
        private void BuildStackTab(ChatParts p)
        {
            RectTransform tab = Object.Instantiate(p.LocalTab, _holder, false);
            tab.name = "PassNotes Tab";
            tab.gameObject.SetActive(true);
            StripLocalizers(tab.gameObject);
            _stackTab = MakeTab(tab, p.LocalTab, p.LocalTabText, p.LocalBadge, Pink, PinkText, OnStackTab);
        }

        private Tab MakeTab(Transform copy, Transform original, TMP_Text originalLabel, GameObject originalBadge,
            Color back, Color idleText, UnityAction click)
        {
            Transform label = Mirror(originalLabel.transform, original, copy);
            Transform badge = originalBadge != null ? Mirror(originalBadge.transform, original, copy) : null;
            var tab = new Tab
            {
                Rect = (RectTransform)copy,
                Back = copy.GetComponent<Image>(),
                Label = label != null ? label.GetComponent<TMP_Text>() : null,
                Badge = badge != null ? badge.gameObject : null,
                IdleText = idleText,
            };
            Button button = copy.GetComponent<Button>();
            if (tab.Back == null || tab.Label == null || button == null)
            {
                throw new InvalidOperationException("a copied tab is missing its parts");
            }
            tab.BadgeText = tab.Badge != null ? tab.Badge.GetComponentInChildren<TMP_Text>(true) : null;

            var fading = new List<Graphic>();
            foreach (Graphic graphic in copy.GetComponentsInChildren<Graphic>(true))
            {
                SetAlpha(graphic, 1f);
                if (graphic != tab.Label)
                {
                    fading.Add(graphic);
                }
            }
            tab.Fading = fading.ToArray();
            tab.Back.color = back;

            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(click);

            // A name can be long: the label shrinks to fit, then ends in "...". It gets extra height,
            // because a TextMeshPro text that cuts with an ellipsis hides its whole line as soon as
            // one letter is taller than its box (a bigger <size>, another alphabet's font).
            TMP_Text text = tab.Label;
            text.richText = true;
            text.raycastTarget = false;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = 24f;
            text.enableAutoSizing = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            RectTransform textRect = text.rectTransform;
            textRect.sizeDelta = new Vector2(textRect.sizeDelta.x, textRect.sizeDelta.y + 30f);
            return tab;
        }

        // ---- Small helpers ----

        private static RectTransform NewRect(string name, int layer)
        {
            var made = new GameObject(name, typeof(RectTransform)) { layer = layer };
            return (RectTransform)made.transform;
        }

        // The part of a copy that matches this part of the original: the same child numbers, down
        // from the top. Null if the copy isn't shaped like the original.
        private static Transform Mirror(Transform part, Transform originalRoot, Transform copyRoot)
        {
            var path = new List<int>();
            for (Transform at = part; at != originalRoot; at = at.parent)
            {
                if (at == null)
                {
                    return null;
                }
                path.Add(at.GetSiblingIndex());
            }
            Transform found = copyRoot;
            for (int i = path.Count - 1; i >= 0; i--)
            {
                if (path[i] >= found.childCount)
                {
                    return null;
                }
                found = found.GetChild(path[i]);
            }
            return found;
        }

        // The game's texts follow its language setting through a LocalizeStringEvent, which would
        // write "Global", "Local" and "Enter to type..." back over the notes' own words. Found by
        // name, so the mod doesn't need Unity's localization library to build.
        private static void StripLocalizers(GameObject root)
        {
            foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour != null && behaviour.GetType().Name == "LocalizeStringEvent")
                {
                    Object.DestroyImmediate(behaviour);
                }
            }
        }

        // Moves the pivot to the bottom edge without moving the part, so it grows upwards.
        private static void PivotToBottom(RectTransform rect)
        {
            float moved = (0f - rect.pivot.y) * rect.sizeDelta.y;
            rect.pivot = new Vector2(rect.pivot.x, 0f);
            rect.anchoredPosition += new Vector2(0f, moved);
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            Color colour = graphic.color;
            if (!Mathf.Approximately(colour.a, alpha))
            {
                colour.a = alpha;
                graphic.color = colour;
            }
        }

        private static void SetActive(GameObject part, bool on)
        {
            if (part != null && part.activeSelf != on)
            {
                part.SetActive(on);
            }
        }

        private static EventTrigger.Entry Entry(EventTriggerType type, Action action)
        {
            var entry = new EventTrigger.Entry { eventID = type, callback = new EventTrigger.TriggerEvent() };
            entry.callback.AddListener(_ => action());
            return entry;
        }

        // ---- The note on the button ----

        private static Sprite _noteSprite;

        // A folded note in outline, drawn smooth like the game's own button pictures, white so the
        // picture's colour (the arrow's brown) tints it.
        private static Sprite NoteSprite()
        {
            if (_noteSprite != null)
            {
                return _noteSprite;
            }
            const int width = 64;
            const int height = 48;
            const float halfLine = 2.6f;
            var strokes = new[]
            {
                // The note's edge.
                new Vector4(6f, 6f, 58f, 6f), new Vector4(58f, 6f, 58f, 42f),
                new Vector4(58f, 42f, 6f, 42f), new Vector4(6f, 42f, 6f, 6f),
                // Its flap.
                new Vector4(6f, 42f, 32f, 21f), new Vector4(58f, 42f, 32f, 21f),
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var point = new Vector2(x + 0.5f, y + 0.5f);
                    float nearest = float.MaxValue;
                    foreach (Vector4 stroke in strokes)
                    {
                        nearest = Mathf.Min(nearest, Distance(point, new Vector2(stroke.x, stroke.y), new Vector2(stroke.z, stroke.w)));
                    }
                    float cover = Mathf.Clamp01(halfLine + 0.5f - nearest);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(cover * 255f));
                }
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "PassNotes note",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            _noteSprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
            _noteSprite.hideFlags = HideFlags.HideAndDontSave;
            return _noteSprite;
        }

        private static float Distance(Vector2 point, Vector2 from, Vector2 to)
        {
            Vector2 along = to - from;
            float t = Mathf.Clamp01(Vector2.Dot(point - from, along) / along.sqrMagnitude);
            return Vector2.Distance(point, from + along * t);
        }
    }
}
