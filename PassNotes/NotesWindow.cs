using System;
using System.Collections.Generic;
using System.Linq;
using OnTogetherMods.Shared;
using TMPro;
using UnityEngine;

namespace PassNotes
{
    // The plain Pass Notes window (the Window layout): the players in your session who have the mod on
    // the left, the notes you've passed with the one you picked on the right, and a box to write the
    // next one. It's used when the Layout setting says so, and when the notes box can't be made from
    // the game's chat box (ChatTwin). NotesHost owns the session and the icon, and says when this
    // window is the one in use (Active).
    //
    // Names and notes are drawn on a TextMeshPro canvas (NotesCanvas); the buttons and the typing box
    // are Unity's immediate-mode GUI on top of it. Clicks are noted in OnGUI and acted on in Update.
    internal sealed class NotesWindow : MonoBehaviour
    {
        private const string PanelId = "PassNotes";
        private const string BoxName = "PassNotes.Box";

        // The window, in 1080p units.
        private const float Width = 540f;
        private const float Pad = 12f;
        private const float Gap = 6f;
        private const float HeaderHeight = 24f;
        private const float BodyHeight = 300f;
        private const float HintHeight = 18f;
        private const float ListWidth = 168f;
        private const float RowHeight = 28f;
        private const float DividerGap = 9f;
        private const float NameHeight = 26f;
        // The typing box: one line tall to start with, and the most lines it grows to.
        private const float FieldHeight = 30f;
        private const int MaxFieldLines = 5;
        private const float SendWidth = 62f;

        private const float NameSize = 16f;
        private const float NoteSize = 16f;
        private const float SmallSize = 12f;
        // A note's bubble: room around the text, the gap to the next one, and the widest it gets
        // as a share of the notes' area.
        private const float BubblePadX = 10f;
        private const float BubblePadY = 6f;
        private const float BubbleGap = 5f;
        private const float BubbleShare = 0.8f;
        // The "Not delivered" line under one of your notes.
        private const float FailHeight = 16f;
        private const float WheelStep = 40f;

        private const float NoticeSeconds = 6f;
        // Below the other mods' messages (Photo Mode 40, Emote Sync 90, Desk Snap 140, Desk Swarm
        // 190, Session Manager 240, Room Hop 290).
        private const float NoticeY = 340f;

        private static readonly Color White = Color.white;
        private static readonly Color Dim = new Color(1f, 1f, 1f, 0.6f);
        private static readonly Color Faint = new Color(1f, 1f, 1f, 0.12f);
        private static readonly Color Rose = new Color(0.96f, 0.56f, 0.62f);
        private static readonly Color Gold = new Color(0.96f, 0.82f, 0.38f);
        private static readonly Color PickedRow = new Color(1f, 1f, 1f, 0.16f);
        private static readonly Color HoverRow = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color MyBubble = new Color(0.22f, 0.50f, 0.56f, 0.95f);
        private static readonly Color MyWaitingBubble = new Color(0.22f, 0.50f, 0.56f, 0.5f);
        private static readonly Color MyFailedBubble = new Color(0.50f, 0.26f, 0.32f, 0.9f);
        private static readonly Color TheirBubble = new Color(1f, 1f, 1f, 0.15f);

        private static NotesWindow _instance;

        // True while you type a note, so the game ignores the keys (see NotesHost.HoldsKeys). A window
        // hidden with the game's eye button (PanelStack.Hidden) gives them back.
        internal bool HoldsKeysNow => _open && _typing && !PanelStack.Hidden;

        // True while the mouse is over the window, so clicks don't reach the world.
        internal static bool IsMouseOver { get; private set; }

        // Set by NotesHost: this window is how the notes show right now.
        internal bool Active;

        internal bool IsOpen => _open;

        private static Settings S => Plugin.Settings;

        private NoteNet _net;
        private Notebook _book;

        private bool _open;
        // Who the right side shows (0 = nobody picked).
        private ulong _picked;
        // How far the notes are scrolled up from the newest, and the people list down from the top.
        private float _scrollUp;
        private int _listScroll;

        // True from when the typing box takes the keyboard until you give it back (Esc, a click
        // outside, closing the window) or the other player can't get notes any more.
        private bool _typing;
        private bool _clearFocus;
        // Give the typing box the keyboard at the next repaint.
        private bool _focusBox;
        // The box got the keyboard from the mod, not from a click: put the caret after the draft.
        private bool _caretToEnd;
        // The window's box, in 1080p units.
        private Rect _panel;
        // The typing box's height, worked out once per draft and width.
        private readonly GUIContent _sizing = new GUIContent();
        private string _sizedDraft;
        private float _sizedWidth;
        private float _sizedHeight;
        private bool _sizedFits;

        private static readonly char[] LineBreaks = { '\n', '\r', '\t' };
        // Clicks in the window, acted on in Update (outside the GUI pass).
        private readonly List<Action> _clicks = new List<Action>();

        private string _status;
        private float _statusUntil;
        private string _notice;
        private float _noticeUntil;
        // "Sure?" shows on the Block button for this player until this time.
        private ulong _confirmBlock;
        private float _confirmUntil;

        // Names as shown, looked up at most once a second each.
        private readonly Dictionary<ulong, string> _names = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, float> _nameTimes = new Dictionary<ulong, float>();

        private readonly NotesCanvas _canvas = new NotesCanvas("PassNotes Window");
        private readonly TextBox _noticeBox = new TextBox("PassNotes Notice", TextAlignmentOptions.Center);
        private ClickBlocker _blocker;
        private Rect _screenRect;
        private int _drawnFrame = -100;

        private GUIStyle _titleStyle;
        private GUIStyle _keyStyle;
        private GUIStyle _dimStyle;
        private GUIStyle _dimRightStyle;
        private GUIStyle _dimWrapStyle;
        private GUIStyle _roseStyle;
        private GUIStyle _roseRightStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _smallButtonStyle;
        private GUIStyle _fieldStyle;
        private GUIStyle _hintStyle;
        private GUIStyle _badgeStyle;

        private void Awake()
        {
            _instance = this;
            _blocker = new ClickBlocker(PanelStack.CanvasPrefix + "PassNotes ClickBlocker");
        }

        // The session's net and notebook, which NotesHost owns and keeps running.
        internal void Init(NoteNet net, Notebook book)
        {
            _net = net;
            _book = book;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                IsMouseOver = false;
            }
            _blocker?.Destroy();
            _canvas.Destroy();
            _noticeBox.Destroy();
        }

        // ---- Every frame ----

        private void Update()
        {
            try
            {
                if (_open && (!Game.InWorld || !Active))
                {
                    Close();
                }

                List<Action> clicks = _clicks.ToList();
                _clicks.Clear();
                foreach (Action click in clicks)
                {
                    click();
                }

                // Notes you're looking at are read.
                Conversation showing = Showing();
                if (showing != null && showing.Unread > 0)
                {
                    _book.Read(showing);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }

            bool shown = _open && Time.frameCount - _drawnFrame <= 2;
            IsMouseOver = shown && ClickBlocker.MouseIn(_screenRect);
            _blocker?.Update(shown, _screenRect);
        }

        private void LateUpdate()
        {
            _canvas.LateUpdate();
            _noticeBox.LateUpdate();
        }

        // The conversation on screen right now, or null.
        private Conversation Showing()
        {
            bool shown = _open && Time.frameCount - _drawnFrame <= 2 && !PanelStack.Hidden;
            return shown && _picked != 0 ? _book.With(_picked) : null;
        }

        // You joined or left a session: its notes and names are forgotten.
        internal void Forget()
        {
            _picked = 0;
            _scrollUp = 0f;
            _listScroll = 0;
            _notice = null;
            _status = null;
            _confirmBlock = 0;
            _names.Clear();
            _nameTimes.Clear();
            if (_typing)
            {
                StopTyping();
            }
        }

        internal void OnArrived(Conversation c, Note note)
        {
            if (!Active)
            {
                return;
            }
            if (Showing() == c)
            {
                // Reading older notes: stay where you are instead of jumping to the new one.
                if (_scrollUp > 1f)
                {
                    Lay(note, MaxTextWidth, CurrentFont);
                    _scrollUp += Height(note) + BubbleGap;
                }
                return;
            }
            if (S.ShowNotice.Value)
            {
                // Who, never what: the screen may be shared or streamed.
                _notice = $"Note from {NameOf(c.With)}";
                _noticeUntil = Time.unscaledTime + NoticeSeconds;
            }
        }

        internal void Toggle()
        {
            if (_open)
            {
                Close();
            }
            else if (Game.InWorld && Active)
            {
                Open();
            }
        }

        private void Open()
        {
            _open = true;
            _notice = null;
            // Straight to the newest unread note, if there is one.
            Conversation unread = _book.Conversations
                .Where(c => c.Unread > 0 && c.Notes.Count > 0)
                .OrderByDescending(c => c.Notes[c.Notes.Count - 1].At)
                .FirstOrDefault();
            if (unread != null)
            {
                _picked = unread.With;
                _scrollUp = 0f;
            }
            else if (_book.With(_picked) == null)
            {
                _picked = _book.Conversations.Count == 1 ? _book.Conversations[0].With : 0;
                _scrollUp = 0f;
            }
        }

        private void Close()
        {
            _open = false;
            StopTyping();
        }

        private void Pick(ulong player)
        {
            if (_picked != player)
            {
                _picked = player;
                _scrollUp = 0f;
                // The box now shows another draft: start after it.
                _caretToEnd = true;
            }
            Conversation c = _book.With(player);
            // Ready to type, if there's someone to type to.
            _focusBox = c != null && c.CanSend;
        }

        private void StopTyping()
        {
            // Only take the keyboard away if the box has it: another mod's box may by now.
            _clearFocus = _typing;
            _typing = false;
            _focusBox = false;
        }

        private void SendDraft()
        {
            Conversation c = _book.With(_picked);
            if (c == null)
            {
                return;
            }
            switch (_book.Send(c.With, c.Draft))
            {
                case SendResult.Sent:
                case SendResult.Failed:
                    // A note Steam wouldn't take is in the list too, marked "Not delivered".
                    c.Draft = "";
                    _scrollUp = 0f;
                    break;
                case SendResult.TooFast:
                    Say($"Slow down a little: you can pass another in {Mathf.CeilToInt((float)_book.SendWait)} s");
                    break;
                case SendResult.Gone:
                    Say(c.Here ? "They don't have Pass Notes any more" : "They've left the session");
                    break;
                case SendResult.Blocked:
                    Say("You've blocked them. Unblock them to pass them a note");
                    break;
                case SendResult.Closed:
                    Say(c.Why == CantSend.FriendsOnly ? "They only take notes from their Steam friends and buddies" : "They aren't taking notes right now");
                    break;
            }
            _focusBox = c.CanSend;
        }

        // "Block": once to ask, again within a few seconds to block. "Unblock" at once.
        private void BlockClicked(ulong player)
        {
            string name = NameOf(player);
            if (_book.Blocks.Has(player))
            {
                _book.Unblock(player);
                Say($"Unblocked {PlayerNames.WithoutTags(name)}");
            }
            else if (_confirmBlock == player && Time.unscaledTime < _confirmUntil)
            {
                _confirmBlock = 0;
                _book.Block(player, name);
                Say($"Blocked {PlayerNames.WithoutTags(name)}. Their notes won't reach you, and they aren't told");
                StopTyping();
            }
            else
            {
                _confirmBlock = player;
                _confirmUntil = Time.unscaledTime + 4f;
            }
        }

        // Who can pass you notes: anyone here, then Steam friends and buddies, then nobody.
        private void NextSetting()
        {
            NotesFrom next = S.From.Value == NotesFrom.Anyone ? NotesFrom.FriendsAndBuddies
                : S.From.Value == NotesFrom.FriendsAndBuddies ? NotesFrom.Nobody
                : NotesFrom.Anyone;
            S.From.Value = next;
            Say(next == NotesFrom.Anyone ? "Anyone here with Pass Notes can pass you notes"
                : next == NotesFrom.FriendsAndBuddies ? "Only Steam friends and buddies can pass you notes. Anyone you write to can answer"
                : "Nobody can pass you notes. Anyone you write to can still answer");
        }

        private static string SettingLabel(NotesFrom from)
        {
            return from == NotesFrom.FriendsAndBuddies ? "Notes from: friends and buddies"
                : from == NotesFrom.Nobody ? "Notes from: nobody"
                : "Notes from: anyone";
        }

        private void Say(string status)
        {
            _status = status;
            _statusUntil = Time.unscaledTime + 4f;
        }

        // A player's name as their name tag shows it. Looking it up means searching the player list,
        // so each name is refreshed at most once a second.
        private string NameOf(ulong player)
        {
            float now = Time.unscaledTime;
            if (!_names.TryGetValue(player, out string name) || now >= _nameTimes[player])
            {
                name = Game.PlayerName(player);
                _names[player] = name;
                _nameTimes[player] = now + 1f;
            }
            return name;
        }

        // ---- Drawing ----

        private void OnGUI()
        {
            if (_clearFocus)
            {
                GUIUtility.keyboardControl = 0;
                _clearFocus = false;
            }
            // Leaving the world mid-typing mustn't keep the keys from the game.
            if (!_open || !Game.InWorld || !Active)
            {
                _typing = false;
            }
            // Hidden while Photo Mode takes a photo, and while the game's eye button hides the UI.
            if (PanelStack.Hidden || !Active || _book == null)
            {
                return;
            }
            if (_titleStyle == null)
            {
                MakeStyles();
            }

            Matrix4x4 previous = PanelStack.Begin(out float width);
            try
            {
                if (_open && Game.InWorld)
                {
                    DrawWindow();
                }
                if (_notice != null && Time.unscaledTime < _noticeUntil && Game.InWorld)
                {
                    Vector2 size = _noticeBox.Measure(_notice);
                    _noticeBox.Draw(new Rect((width - size.x) / 2f, NoticeY, size.x, size.y), _notice);
                }
            }
            catch (Exception e) when (!(e is ExitGUIException))
            {
                Plugin.Log.LogError(e);
                // A window that failed to draw mustn't keep the keys from the game.
                _typing = false;
            }
            finally
            {
                PanelStack.End(previous);
            }
        }

        private void DrawWindow()
        {
            float height = Pad + HeaderHeight + Gap + BodyHeight + Gap + HintHeight + Pad;
            Rect panel = PanelStack.Place(PanelId, PanelStack.PassNotesOrder, new Vector2(Width, height));
            float scale = Screen.height / 1080f;
            _screenRect = new Rect(panel.x * scale, panel.y * scale, panel.width * scale, panel.height * scale);
            _drawnFrame = Time.frameCount;
            _panel = panel;

            HandleKeys();

            _canvas.Back(panel);
            float x = panel.x + Pad;
            float w = panel.width - 2 * Pad;
            float y = panel.y + Pad;

            DrawHeader(new Rect(x, y, w, HeaderHeight));
            y += HeaderHeight + Gap;

            DrawPeople(new Rect(x, y, ListWidth, BodyHeight));
            _canvas.Fill(new Rect(x + ListWidth + DividerGap / 2f, y, 1f, BodyHeight), Faint, false);
            float right = x + ListWidth + DividerGap;
            DrawConversation(new Rect(right, y, x + w - right, BodyHeight));
            y += BodyHeight + Gap;

            DrawHint(new Rect(x, y, w, HintHeight));
        }

        private void DrawHeader(Rect r)
        {
            const float close = 26f;
            const float title = 112f;
            const float setting = 200f;
            GUI.Label(r, "<b>PASS NOTES</b>", _titleStyle);
            // Who can pass you notes: a click picks the next choice.
            if (GUI.Button(new Rect(r.x + title, r.y + 2f, setting, r.height - 4f), SettingLabel(S.From.Value), _smallButtonStyle))
            {
                _clicks.Add(NextSetting);
            }
            if (S.WindowKey.Value != KeyCode.None)
            {
                GUI.Label(new Rect(r.x, r.y, r.width - close - 8f, r.height), $"{S.WindowKey.Value} to close", _keyStyle);
            }
            if (GUI.Button(new Rect(r.xMax - close, r.y, close, r.height), "x", _buttonStyle))
            {
                _clicks.Add(Close);
            }
        }

        // Left side: everyone here with the mod, and anyone you passed notes with who has left.
        private void DrawPeople(Rect r)
        {
            IReadOnlyList<Conversation> people = _book.Conversations;
            if (people.Count == 0)
            {
                string nobody = _net.OthersHere == 0
                    ? "Nobody else is in this session."
                    : "Nobody else here has Pass Notes yet.\n\nBoth of you need the mod.";
                GUI.Label(r, nobody, _dimWrapStyle);
                return;
            }

            int rows = Mathf.FloorToInt(r.height / RowHeight);
            int maxScroll = Mathf.Max(0, people.Count - rows);
            _listScroll = Mathf.Clamp(_listScroll, 0, maxScroll);
            Event e = Event.current;
            if (e.type == EventType.ScrollWheel && r.Contains(e.mousePosition))
            {
                int next = Mathf.Clamp(_listScroll + (e.delta.y > 0 ? 1 : -1), 0, maxScroll);
                _clicks.Add(() => _listScroll = next);
                e.Use();
            }

            Vector2 mouse = MousePosition();
            for (int i = 0; i < rows && i + _listScroll < people.Count; i++)
            {
                Conversation c = people[i + _listScroll];
                var row = new Rect(r.x, r.y + i * RowHeight, r.width, RowHeight - 2f);
                // Always drawn, see-through or not, so every pass of OnGUI draws the same patches.
                Color back = c.With == _picked ? PickedRow : row.Contains(mouse) ? HoverRow : Color.clear;
                _canvas.Fill(row, back, true);

                float nameWidth = row.width - 16f;
                if (c.Unread > 0)
                {
                    const float badge = 22f;
                    var spot = new Rect(row.xMax - badge - 5f, row.y + (row.height - 18f) / 2f, badge, 18f);
                    _canvas.Fill(spot, Gold, true);
                    GUI.Label(spot, c.Unread > 99 ? "99" : c.Unread.ToString(), _badgeStyle);
                    nameWidth -= badge + 6f;
                }
                else if (!c.Here || c.Blocked)
                {
                    float left = c.Blocked ? 52f : 30f;
                    GUI.Label(new Rect(row.xMax - left - 6f, row.y, left, row.height), c.Blocked ? "blocked" : "left", _dimRightStyle);
                    nameWidth -= left + 6f;
                }
                _canvas.Name(new Rect(row.x + 8f, row.y, nameWidth, row.height), NameOf(c.With),
                    c.CanSend ? White : Dim, NameSize, TextAlignmentOptions.MidlineLeft);

                ulong player = c.With;
                if (GUI.Button(row, GUIContent.none, GUIStyle.none))
                {
                    _clicks.Add(() => Pick(player));
                }
            }
        }

        // Right side: the notes with the picked player, and the box to write the next one.
        private void DrawConversation(Rect r)
        {
            Conversation c = _picked != 0 ? _book.With(_picked) : null;
            if (c == null)
            {
                // No typing box, so nothing of ours to hold the keys for.
                _typing = false;
                _focusBox = false;
                if (_book.Conversations.Count > 0)
                {
                    GUI.Label(r, "Pick someone on the left to pass them a note.", _dimWrapStyle);
                }
                return;
            }

            var nameRow = new Rect(r.x, r.y, r.width, NameHeight);
            string state = null;
            switch (c.Why)
            {
                case CantSend.Left:
                    state = "left the session";
                    break;
                case CantSend.NoMod:
                    state = "no Pass Notes";
                    break;
                case CantSend.FriendsOnly:
                    state = "friends only";
                    break;
                case CantSend.Nobody:
                    state = "not taking notes";
                    break;
            }
            // Block / Unblock at the right end, "Sure?" after a first click on Block.
            const float blockWidth = 64f;
            bool confirming = _confirmBlock == c.With && Time.unscaledTime < _confirmUntil;
            string blockLabel = c.Blocked ? "Unblock" : confirming ? "Sure?" : "Block";
            ulong player = c.With;
            if (GUI.Button(new Rect(nameRow.xMax - blockWidth, nameRow.y + 3f, blockWidth, nameRow.height - 6f), blockLabel, _smallButtonStyle))
            {
                _clicks.Add(() => BlockClicked(player));
            }
            float right = blockWidth + 6f;
            float stateWidth = state == null ? 0f : 110f;
            _canvas.Name(new Rect(nameRow.x + 2f, nameRow.y, nameRow.width - stateWidth - right - 2f, nameRow.height), NameOf(c.With),
                White, NameSize + 1f, TextAlignmentOptions.MidlineLeft);
            if (state != null)
            {
                GUI.Label(new Rect(nameRow.xMax - right - stateWidth, nameRow.y, stateWidth, nameRow.height), state, _dimRightStyle);
            }
            _canvas.Fill(new Rect(r.x, nameRow.yMax + 1f, r.width, 1f), Faint, false);

            // The typing box grows upwards as the note wraps, and the notes above make room.
            float fieldWidth = r.width - SendWidth - Gap;
            float fieldHeight = BoxHeight(c.Draft, fieldWidth);
            var field = new Rect(r.x, r.yMax - fieldHeight, fieldWidth, fieldHeight);
            var notes = new Rect(r.x, nameRow.yMax + Gap, r.width, field.y - Gap - (nameRow.yMax + Gap));
            DrawNotes(notes, c);
            DrawBox(field, new Rect(field.xMax + Gap, field.yMax - FieldHeight, SendWidth, FieldHeight), c);
        }

        // How tall the typing box is for this draft: one line while it's short, a line more each
        // time the text wraps, up to MaxFieldLines. Past that the box scrolls inside, following
        // the caret.
        private float BoxHeight(string draft, float width)
        {
            if (string.IsNullOrEmpty(draft))
            {
                return FieldHeight;
            }
            if (draft != _sizedDraft || width != _sizedWidth)
            {
                _sizing.text = draft;
                float wanted = Mathf.Ceil(_fieldStyle.CalcHeight(_sizing, width));
                float most = Mathf.Max(FieldHeight, Mathf.Ceil(_fieldStyle.lineHeight * MaxFieldLines) + _fieldStyle.padding.vertical);
                _sizedHeight = Mathf.Clamp(wanted, FieldHeight, most);
                _sizedFits = wanted <= most;
                _sizedDraft = draft;
                _sizedWidth = width;
            }
            return _sizedHeight;
        }

        // True if the whole draft shows in the typing box at the height BoxHeight gives it.
        private bool DraftFits(string draft, float width)
        {
            if (string.IsNullOrEmpty(draft))
            {
                return true;
            }
            BoxHeight(draft, width);
            return _sizedFits;
        }

        // The widest a note's text gets. The window's width never changes, so neither does this.
        private static float NotesWidth => Width - 2f * Pad - ListWidth - DividerGap;

        private static float MaxTextWidth => Mathf.Floor(NotesWidth * BubbleShare) - 2f * BubblePadX;

        // Stands in for "no font yet", so a note measured before the name tags' font turned up is
        // measured again once it has.
        private static readonly object NoFont = new object();

        private static object CurrentFont => (object)PlayerNames.NameTagFont() ?? NoFont;

        // Works out a note's bubble, once per width and font.
        private void Lay(Note note, float maxText, object font)
        {
            if (note.LaidFor == maxText && ReferenceEquals(note.LaidFont, font))
            {
                return;
            }
            Vector2 size = _canvas.MeasurePlain(note.Text, maxText, NoteSize);
            note.LaidFor = maxText;
            note.LaidFont = font;
            note.BubbleWidth = size.x + 2f * BubblePadX;
            note.BubbleHeight = size.y + 2f * BubblePadY;
        }

        private static float Height(Note note)
        {
            return note.BubbleHeight + (note.Mine && note.State == NoteState.Failed ? FailHeight : 0f);
        }

        private void DrawNotes(Rect area, Conversation c)
        {
            if (c.Notes.Count == 0)
            {
                GUI.Label(area, c.CanSend
                    ? "No notes yet.\n\nOnly the two of you get what you write here. It isn't saved, and it's forgotten when you leave the session."
                    : "No notes.", _dimWrapStyle);
                return;
            }

            float maxText = MaxTextWidth;
            object font = CurrentFont;
            float total = -BubbleGap;
            foreach (Note note in c.Notes)
            {
                Lay(note, maxText, font);
                total += Height(note) + BubbleGap;
            }

            float maxScroll = Mathf.Max(0f, total - area.height);
            _scrollUp = Mathf.Clamp(_scrollUp, 0f, maxScroll);
            Event e = Event.current;
            if (e.type == EventType.ScrollWheel && area.Contains(e.mousePosition))
            {
                // Wheel down shows newer notes.
                float next = Mathf.Clamp(_scrollUp - Mathf.Sign(e.delta.y) * WheelStep, 0f, maxScroll);
                _clicks.Add(() => _scrollUp = next);
                e.Use();
            }

            _canvas.BeginClip(area);
            // The newest note sits at the bottom; a short conversation starts at the bottom too.
            float y = area.yMax + _scrollUp;
            for (int i = c.Notes.Count - 1; i >= 0; i--)
            {
                Note note = c.Notes[i];
                float height = Height(note);
                y -= height;
                if (y > area.yMax)
                {
                    y -= BubbleGap;
                    continue;   // below the area: scrolled past
                }
                if (y + height < area.y)
                {
                    break;      // above the area, and so is everything older
                }
                DrawNote(area, y, note);
                y -= BubbleGap;
            }
            _canvas.EndClip();

            if (_scrollUp > 1f)
            {
                const float jump = 70f;
                if (GUI.Button(new Rect(area.x + (area.width - jump) / 2f, area.yMax - 22f, jump, 20f), "Newest", _smallButtonStyle))
                {
                    _clicks.Add(() => _scrollUp = 0f);
                }
            }
        }

        private void DrawNote(Rect area, float y, Note note)
        {
            float x = note.Mine ? area.xMax - note.BubbleWidth : area.x;
            var bubble = new Rect(x, y, note.BubbleWidth, note.BubbleHeight);
            Color colour = !note.Mine ? TheirBubble
                : note.State == NoteState.Delivered ? MyBubble
                : note.State == NoteState.Failed ? MyFailedBubble
                : MyWaitingBubble;
            _canvas.Fill(bubble, colour, true);
            _canvas.Plain(new Rect(bubble.x + BubblePadX, bubble.y + BubblePadY, bubble.width - 2f * BubblePadX, bubble.height - 2f * BubblePadY),
                note.Text, White, NoteSize, TextAlignmentOptions.TopLeft);
            if (note.Mine && note.State == NoteState.Failed)
            {
                _canvas.Plain(new Rect(area.x, bubble.yMax, area.width - 2f, FailHeight), "Not delivered", Rose, SmallSize,
                    TextAlignmentOptions.TopRight);
            }
        }

        private void DrawBox(Rect field, Rect send, Conversation c)
        {
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && c.CanSend;

            GUI.SetNextControlName(BoxName);
            string typed = GUI.TextArea(field, c.Draft ?? "", Wire.MaxLetters, _fieldStyle);
            // A note is one line (Enter passes it), so line breaks and tabs that come in with pasted
            // text become spaces: one for one, which leaves the caret where it is.
            if (typed.IndexOfAny(LineBreaks) >= 0)
            {
                typed = typed.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');
            }
            c.Draft = typed;
            bool focused = GUI.GetNameOfFocusedControl() == BoxName;

            Event e = Event.current;
            // rawType: a click another mod's window has already used still counts.
            bool clickedAway = e.rawType == EventType.MouseDown && !_panel.Contains(e.mousePosition);
            if (!c.CanSend || clickedAway)
            {
                // They left mid-word, or you clicked outside the window: the keys go back to the game.
                if (focused)
                {
                    GUIUtility.keyboardControl = 0;
                    focused = false;
                }
                _typing = false;
                _focusBox = false;
                _caretToEnd = false;
            }
            else if (focused)
            {
                _typing = true;
                _focusBox = false;
            }
            else if ((_typing || _focusBox) && e.type == EventType.Repaint)
            {
                // Asked for (you picked someone, or just passed a note), or taken away mid-word: Unity
                // numbers its controls in the order they're drawn, so one turning up ahead of the box
                // (a new player's row, the Newest button) leaves the keyboard with the wrong control.
                GUI.FocusControl(BoxName);
                focused = GUI.GetNameOfFocusedControl() == BoxName;
                _typing = true;
                _focusBox = false;
                _caretToEnd = true;
            }
            if (focused)
            {
                var editor = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);
                if (_caretToEnd)
                {
                    // A box that gets the keyboard this way selects all its text, so the next letter would
                    // replace the draft. OnFocus now (it won't run again by itself), then the caret to the end.
                    editor.OnFocus();
                    editor.MoveTextEnd();
                    _caretToEnd = false;
                }
                // The box only grows on the next pass. When a letter wraps onto a new line, Unity has
                // already scrolled the text up a line to keep the caret in view, and it doesn't scroll
                // back until the next key or click, so the taller box would show a gap at the bottom.
                if (DraftFits(c.Draft, field.width) && editor.scrollOffset.y != 0f)
                {
                    editor.scrollOffset = new Vector2(editor.scrollOffset.x, 0f);
                }
            }

            if (string.IsNullOrEmpty(c.Draft) && !focused)
            {
                GUI.Label(field, c.CanSend ? "Write a note" : CantSendText.Hint(c.Why), _hintStyle);
            }

            GUI.enabled = enabled && c.CanSend && !string.IsNullOrWhiteSpace(c.Draft);
            if (GUI.Button(send, "Pass", _buttonStyle))
            {
                _clicks.Add(SendDraft);
            }
            GUI.enabled = enabled;
        }

        private void DrawHint(Rect r)
        {
            Conversation c = _picked != 0 ? _book.With(_picked) : null;
            if (_status != null && Time.unscaledTime < _statusUntil)
            {
                GUI.Label(r, _status, _roseStyle);
            }
            else
            {
                GUI.Label(r, _typing ? "Enter passes the note. Esc or a click outside gives the keys back."
                    : "Notes go straight to the other player, not through chat.", _dimStyle);
            }
            // How many letters are left, once it's getting close.
            int left = c == null ? Wire.MaxLetters : Wire.MaxLetters - (c.Draft ?? "").Length;
            if (left <= 40)
            {
                GUI.Label(r, $"{left} left", left <= 0 ? _roseRightStyle : _dimRightStyle);
            }
        }

        // Enter passes the note; Esc stops typing. The game doesn't see either (see Patches.cs).
        private void HandleKeys()
        {
            Event e = Event.current;
            if (e.type != EventType.KeyDown || !_typing)
            {
                return;
            }
            // Enter arrives twice: once as the key, once as the line break it would type.
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
            {
                // While an input method is still putting a word together, Enter belongs to it.
                if (string.IsNullOrEmpty(Input.compositionString))
                {
                    _clicks.Add(SendDraft);
                }
                e.Use();
            }
            else if (e.character == '\n' || e.character == '\r')
            {
                e.Use();
            }
            else if (e.keyCode == KeyCode.Escape)
            {
                _clicks.Add(StopTyping);
                e.Use();
            }
        }

        // The mouse in the window's 1080p units, the same in every pass of OnGUI this frame.
        private static Vector2 MousePosition()
        {
            float scale = 1080f / Screen.height;
            Vector3 mouse = Input.mousePosition;
            return new Vector2(mouse.x * scale, (Screen.height - mouse.y) * scale);
        }

        private void MakeStyles()
        {
            _titleStyle = Label(15, White, TextAnchor.MiddleLeft);
            _titleStyle.richText = true;
            _keyStyle = Label(13, Dim, TextAnchor.MiddleRight);
            _dimStyle = Label(13, Dim, TextAnchor.MiddleLeft);
            _dimRightStyle = Label(13, Dim, TextAnchor.MiddleRight);
            _dimWrapStyle = Label(14, Dim, TextAnchor.UpperLeft);
            _dimWrapStyle.wordWrap = true;
            _dimWrapStyle.padding = new RectOffset(6, 6, 8, 0);
            _roseStyle = Label(13, Rose, TextAnchor.MiddleLeft);
            _roseRightStyle = Label(13, Rose, TextAnchor.MiddleRight);
            _hintStyle = Label(14, new Color(1f, 1f, 1f, 0.4f), TextAnchor.MiddleLeft);
            _hintStyle.padding = new RectOffset(8, 8, 0, 0);
            _badgeStyle = Label(12, new Color(0.16f, 0.14f, 0.2f), TextAnchor.MiddleCenter);
            _badgeStyle.fontStyle = FontStyle.Bold;

            _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, padding = new RectOffset(4, 4, 2, 2) };
            _smallButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, padding = new RectOffset(4, 4, 1, 1) };
            // The typing box wraps. With this padding one line of text is about FieldHeight tall.
            _fieldStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 15,
                alignment = TextAnchor.UpperLeft,
                padding = new RectOffset(8, 8, 6, 6),
                richText = false,
                wordWrap = true,
                clipping = TextClipping.Clip,
            };
        }

        private static GUIStyle Label(int size, Color color, TextAnchor alignment)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                alignment = alignment,
                richText = false,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
            };
            style.normal.textColor = color;
            return style;
        }
    }
}
