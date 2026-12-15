using System;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PassNotes
{
    // The pieces of the game's chat box that the notes box is made from, looked up once per visit
    // to the world. Most of them are private fields of UIManager, so a game update can move them:
    // Find then says what's missing, and Pass Notes falls back to its plain window.
    //
    // The chat box in the world scene (canvas units, 3840 x 2160; see CLAUDE.md's chat box note):
    //   Canvas/Panel_Message                  the group: stretched over the canvas, beside GameUI
    //     Panel_Message                       the box you drag, 811 x 930 (_messagePanelParent)
    //       Panel_Message                     the frame: tabs, hide button, background, drag handle.
    //                                         Off until you click the typing box or press Enter.
    //       ScrollView_Global / _Local        the lines
    //       InputField_Message                the typing box
    //     Button_ShowMessages                 the small button a hidden chat box leaves behind
    internal sealed class ChatParts
    {
        public UIManager Ui;
        public TextChannelManager Chat;

        public RectTransform Group;
        public RectTransform Container;
        public GameObject Frame;
        public GameObject GlobalPanel;
        public GameObject LocalPanel;
        public TMP_InputField Input;
        public RectTransform GlobalTab;
        public RectTransform LocalTab;
        public Image LocalTabImage;
        public TMP_Text GlobalTabText;
        public TMP_Text LocalTabText;
        public RectTransform HideButton;
        public RectTransform ShowButton;
        public TMP_Text LinePrefab;

        // These can be missing without stopping the box from working.
        public CanvasGroup ShowGroup;
        public Image InputBg;
        public GameObject GlobalBadge;
        public GameObject LocalBadge;
        public GameObject ShowBadge;

        public Color TabTextPicked = new Color32(0x6A, 0x4D, 0x52, 0xFF);
        public Color GlobalTextIdle = new Color32(0x81, 0xAE, 0x34, 0xFF);
        public Color LocalTextIdle = new Color32(0xD4, 0x79, 0x36, 0xFF);
        public Color PlaceholderActive = new Color32(0x6A, 0x4D, 0x52, 0x99);
        public Color PlaceholderIdle = new Color32(0xC5, 0xB6, 0xAE, 0xFF);

        // UIManager's "how long the mouse has been away from the chat box" timer. While you type a
        // note in the Notes tab it's kept at 0, or the game would close the chat box (and stop your
        // typing) 3 seconds after the mouse leaves it: it only knows about its own typing box.
        private static AccessTools.FieldRef<UIManager, float> _awayTimer;
        private static bool _awayTimerMissing;

        // True while the game's chat box and its own lists are still there.
        public bool Alive => Ui != null && Chat != null && Container != null && Group != null && Frame != null && Input != null;

        public void HoldChatOpen()
        {
            if (_awayTimer == null && !_awayTimerMissing)
            {
                try
                {
                    _awayTimer = AccessTools.FieldRefAccess<UIManager, float>("_messageTimer");
                }
                catch (Exception)
                {
                    _awayTimerMissing = true;
                    Plugin.Log.LogWarning("UIManager._messageTimer is gone: typing in the Notes tab may stop when the mouse leaves the chat box.");
                }
            }
            if (_awayTimer != null && Ui != null)
            {
                _awayTimer(Ui) = 0f;
            }
        }

        // The chat box's parts, or null with what's missing. "notYet" means the world is still
        // loading: try again in a moment.
        public static ChatParts Find(out string missing, out bool notYet)
        {
            missing = null;
            notYet = false;
            UIManager ui = MonoSingleton<UIManager>.I;
            TextChannelManager chat = NetworkSingleton<TextChannelManager>.I;
            if (ui == null || chat == null || chat.MainPlayer == null)
            {
                notYet = true;
                return null;
            }

            var p = new ChatParts { Ui = ui, Chat = chat };
            p.Container = Field<RectTransform>(ui, "_messagePanelParent", ref missing);
            p.Frame = Field<GameObject>(ui, "_messagePanel", ref missing);
            p.GlobalPanel = Field<GameObject>(ui, "_globalPanel", ref missing);
            p.LocalPanel = Field<GameObject>(ui, "_localPanel", ref missing);
            p.Input = Field<TMP_InputField>(ui, "_messageInputField", ref missing);
            p.GlobalTab = Field<RectTransform>(ui, "_globalButtonTransform", ref missing);
            p.LocalTab = Field<RectTransform>(ui, "_localButtonTransform", ref missing);
            p.HideButton = Field<RectTransform>(ui, "_hideButtonOnPanelTransform", ref missing);
            p.ShowButton = Field<RectTransform>(ui, "_hideButtonOnScreenTransform", ref missing);
            p.LinePrefab = Field<TMP_Text>(chat, "_textPrefab", ref missing);
            RectTransform globalText = Field<RectTransform>(ui, "_globalTextTransform", ref missing);
            RectTransform localText = Field<RectTransform>(ui, "_localTextTransform", ref missing);
            if (missing != null)
            {
                return null;
            }

            p.Group = p.Container.parent as RectTransform;
            p.GlobalTabText = globalText.GetComponent<TMP_Text>();
            p.LocalTabText = localText.GetComponent<TMP_Text>();
            p.LocalTabImage = p.LocalTab.GetComponent<Image>();
            if (p.Group == null || p.GlobalTabText == null || p.LocalTabText == null || p.LocalTabImage == null ||
                p.Input.textComponent == null || p.Input.textViewport == null ||
                p.LocalPanel.GetComponent<ScrollRect>() == null || p.LocalPanel.GetComponent<ScrollRect>().content == null ||
                p.GlobalTab.parent != p.LocalTab.parent || !p.GlobalTab.IsChildOf(p.Frame.transform) ||
                !p.HideButton.IsChildOf(p.Frame.transform) || p.Frame.transform.parent != p.Container ||
                p.ShowButton.GetComponent<Button>() == null || p.HideButton.GetComponent<Button>() == null ||
                p.LocalTab.GetComponent<Button>() == null || p.GlobalTab.GetComponent<Button>() == null)
            {
                missing = "the chat box isn't laid out the way Pass Notes expects";
                return null;
            }

            string ignored = null;
            p.ShowGroup = Field<CanvasGroup>(ui, "_messageShowButtonCanvasGroup", ref ignored);
            Transform inputBg = p.Frame.transform.Find("ImageInputFieldBg");
            p.InputBg = inputBg != null ? inputBg.GetComponent<Image>() : null;
            p.GlobalBadge = Inside(chat.GlobalCounter, p.GlobalTab);
            p.LocalBadge = Inside(chat.LocalCounter, p.LocalTab);
            p.ShowBadge = Inside(chat.HiddenCounter, p.ShowButton);

            p.TabTextPicked = Colour(ui, "_buttonTextSelectedColor", p.TabTextPicked);
            p.GlobalTextIdle = Colour(ui, "_globalTextDeselectedColor", p.GlobalTextIdle);
            p.LocalTextIdle = Colour(ui, "_localTextDeselectedColor", p.LocalTextIdle);
            p.PlaceholderActive = Colour(ui, "_messagePlaceholderActiveColor", p.PlaceholderActive);
            p.PlaceholderIdle = Colour(ui, "_messagePlaceholderDeactiveColor", p.PlaceholderIdle);
            return p;
        }

        private static GameObject Inside(GameObject part, Transform owner)
        {
            return part != null && part.transform.IsChildOf(owner) ? part : null;
        }

        private static T Field<T>(object owner, string name, ref string missing) where T : UnityEngine.Object
        {
            FieldInfo field = AccessTools.Field(owner.GetType(), name);
            T value = field != null ? field.GetValue(owner) as T : null;
            if (value == null && missing == null)
            {
                missing = $"{owner.GetType().Name}.{name}";
            }
            return value;
        }

        private static Color Colour(object owner, string name, Color fallback)
        {
            FieldInfo field = AccessTools.Field(owner.GetType(), name);
            return field != null && field.GetValue(owner) is Color colour ? colour : fallback;
        }
    }
}
