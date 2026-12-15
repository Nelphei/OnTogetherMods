using System;
using OnTogetherMods.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PassNotes
{
    // The notes box: your notes shown the way the game shows chat, made from copies of the chat
    // box's own parts (ChatTwin.Build.cs) so it looks and behaves like it.
    //
    // Two layouts (the Layout setting; the icon's right-click and the last line of the list of
    // people switch between them):
    //   Separate   a box of its own. Like the chat box: its frame shows while you use it and fades
    //              3 seconds after the mouse leaves, its handle drags it, and its hide button
    //              shrinks it to a small note button at the edge of the screen, under the chat's.
    //   Stacked    a Notes tab in the game's chat box, beside Global and Local. The chat box's own
    //              frame, handle and hide button do the rest.
    //
    // Either way the note button carries the count of unread notes, and since it's on the game's
    // own canvas beside the chat's button, it stays when the eye button hides the UI and in mini
    // mode, which mod windows don't.
    //
    // Nothing here sends anything through the game's chat: the typing box is a copy with its own
    // wiring, and what you type in it only ever goes to Notebook.Send.
    internal sealed partial class ChatTwin
    {
        // The chat box's own timings (UIManager._uiFadeDuration, _dissapearDuration).
        private const float FadeSeconds = 0.2f;
        private const float AwaySeconds = 3f;
        // From the chat's small button down to the note button.
        private const float ButtonGap = 85f;
        // The typing box grows from one line to this many, then scrolls inside.
        private const int MaxInputLines = 5;

        private static readonly char[] LineBreaks = { '\n', '\r', '\t', '\v' };

        private static Settings S => Plugin.Settings;

        private readonly NoteNet _net;
        private readonly Notebook _book;

        // The layout in use.
        private bool _stacked;
        // Separate: only the note button shows.
        private bool _shrunk = true;
        // Stacked: the Notes tab is the chat box's picked tab.
        private bool _tabPicked;
        // The list of people shows, not a conversation.
        private bool _showList = true;
        // Whose notes show (0 = nobody picked).
        private ulong _picked;

        // Separate: the frame is showing, how see-through it is, and how long the mouse has been away.
        private bool _boxActive;
        private float _boxAlpha;
        private float _awayTime;
        private bool _dragging;
        private Vector2 _dragFrom;

        // The typing box has told the game "the player is typing" and not yet taken it back.
        private bool _writing;
        // The game's keys stay switched off through this frame (see HoldsKeys).
        private int _keysUntil = -1;
        // Give the typing box the keyboard, tried until this frame.
        private int _focusUntil = -1;
        private bool _quietFocus;
        // Once the typing box has the keyboard, put the caret after what's already written.
        private bool _caretToEnd;
        // The typing box was just given the keyboard: it takes a frame or two to say it has it.
        private int _settleUntil = -1;
        // The typing box was clicked with nobody to write to: give the keyboard back.
        private bool _letGo;
        private bool _settingText;
        private float _inputExtra;
        private float _lineHeight;
        private string _hint;

        private bool _eyeWasHidden;
        // The note button's little bounce when a note arrives (1 at the start, 0 when done).
        private float _bump;

        private string _status;
        private float _statusUntil;

        // Stacked, with the Notes tab picked: the chat's newest line, to count what you're missing.
        private Transform _watched;
        private Transform _watchedLast;

        public ChatTwin(NoteNet net, Notebook book)
        {
            _net = net;
            _book = book;
        }

        public bool Stacked => _stacked;

        // True while your notes are on screen.
        public bool NotesShowing => Ready && BodyOn && !Game.PhotoModeOn;

        // True from when the typing box takes the keyboard until the frame after it lets go. The
        // box lets go in the middle of the frame you press Enter or Esc in, and without the extra
        // frame the game would act on the same key: Enter would open public chat, Esc the menu.
        public bool HoldsKeys => _p != null && Time.frameCount <= _keysUntil;

        // True while the Notes tab is the chat box's picked tab. Enter then starts a note, and the
        // game mustn't hear it: it would hand the keyboard to its own typing box, which is hidden.
        public bool TakesEnter
        {
            get
            {
                if (!Ready || !_stacked || !_tabPicked || _p.Ui.IsMessagePanelHidden)
                {
                    return false;
                }
                TaskManager tasks = MonoSingleton<TaskManager>.I;
                return tasks != null && !tasks.IsUI;
            }
        }

        // Is this game UI object (the one under the mouse) part of the notes?
        public bool Owns(GameObject under)
        {
            if (under == null || !Ready)
            {
                return false;
            }
            Transform t = under.transform;
            return t.IsChildOf(_body) || t.IsChildOf(_box) || t.IsChildOf(_button) || t.IsChildOf(_stackTab.Rect);
        }

        private bool BodyOn => _stacked ? _tabPicked && !_p.Ui.IsMessagePanelHidden : !_shrunk;

        // The conversation in the box (on screen or not), or null while the list of people shows.
        private Conversation Current => !_showList && _picked != 0 ? _book.With(_picked) : null;

        // ---- From NotesHost ----

        // The icon, or the WindowKey: show the notes, or put them away.
        public void IconClick()
        {
            if (!Ready)
            {
                return;
            }
            if (_stacked)
            {
                if (!_tabPicked || _p.Ui.IsMessagePanelHidden)
                {
                    EnterTab(wake: true);
                }
                else
                {
                    LeaveTabToChat();
                }
            }
            else if (_shrunk)
            {
                Open();
            }
            else
            {
                Shrink();
            }
        }

        // The icon's right-click, or the last line of the list of people. Update acts on it.
        public void SwitchLayout()
        {
            if (!Ready)
            {
                return;
            }
            if (!_stacked && !CanStack)
            {
                Say("The chat box has changed, so the notes keep their own box.");
                return;
            }
            S.Layout.Value = _stacked ? NotesLayout.Separate : NotesLayout.Stacked;
        }

        public void OnArrived(Conversation c, Note note)
        {
            _linesDirty = true;
            if (!Ready || !BodyOn || Current != c)
            {
                _bump = 1f;
            }
        }

        // You joined or left a session: its notes and names are forgotten.
        public void Forget()
        {
            _picked = 0;
            _showList = true;
            _showBlocked = false;
            _confirmBlock = 0;
            _status = null;
            _names.Clear();
            _linesDirty = true;
            if (Ready)
            {
                DropFocus();
                SetInputText("");
            }
        }

        // The game's Global or Local tab button is about to run (the tab patches). With the Notes
        // tab picked, let go of it, and make the game's own code do its whole switch to that tab:
        // it only acts when it thinks the other tab is the picked one.
        public void ChatTabClicked(bool local)
        {
            if (!Ready || !_stacked || !_tabPicked)
            {
                return;
            }
            _tabPicked = false;
            DropFocus();
            if (!_p.Ui.IsMessagePanelHidden)
            {
                SetActive(_p.Input.gameObject, true);
            }
            _p.Chat.Islocal = !local;
        }

        public void Update()
        {
            if (!Ready)
            {
                return;
            }
            bool wantStacked = S.Layout.Value == NotesLayout.Stacked && CanStack;
            if (wantStacked != _stacked)
            {
                ApplyLayout(wantStacked);
            }

            // The eye button shrinks the chat box to its small button (UIManager.ButtonHideUI), and
            // the notes box goes the same way. In the chat box, the game has already done it.
            bool eyeHidden = PanelStack.GameUIHidden;
            if (eyeHidden && !_eyeWasHidden && !_stacked && !_shrunk)
            {
                Shrink();
            }
            _eyeWasHidden = eyeHidden;

            if (_picked != 0 && _book.With(_picked) == null)
            {
                // They left without a note passed either way.
                _picked = 0;
            }
            if (_picked == 0 && !_showList)
            {
                _showList = true;
                _linesDirty = true;
                SetInputText("");
            }

            if (_letGo)
            {
                _letGo = false;
                DropFocus();
            }
            // A clicked button stays Unity's "selected" object, and Unity presses the selected
            // button again at Enter or Space: jumping would shrink the box or flip a tab.
            EventSystem events = EventSystem.current;
            GameObject selected = events != null ? events.currentSelectedGameObject : null;
            if (selected != null && selected != _input.gameObject && !events.alreadySelecting && Owns(selected))
            {
                events.SetSelectedGameObject(null);
            }
            bool typing = _input.isFocused;
            if (typing)
            {
                Typing();
                if (_caretToEnd)
                {
                    _caretToEnd = false;
                    _input.MoveTextEnd(false);
                }
            }

            // Enter starts typing in the chat box, and with the Notes tab picked, in the notes. Not on
            // the frame the typing box let go, when the same Enter passed a note.
            Conversation c = Current;
            if (!typing && Time.frameCount > _keysUntil && c != null && c.CanSend && TakesEnter &&
                Input.GetKeyDown(KeyCode.Return) && !Game.PhotoModeOn && !Game.IsTyping())
            {
                AskForFocus(quiet: false);
            }

            if (Time.frameCount <= _focusUntil)
            {
                if (typing || !BodyOn)
                {
                    _focusUntil = -1;
                }
                else
                {
                    FocusInput();
                }
            }

            // Notes you're looking at are read.
            if (BodyOn && c != null && c.Unread > 0 && !Game.PhotoModeOn)
            {
                _book.Read(c);
            }
        }

        // ---- Showing and hiding ----

        private void ApplyLayout(bool stacked)
        {
            bool showing = BodyOn;
            DropFocus();
            if (_stacked && _tabPicked)
            {
                LeaveTabToChat();
            }
            _stacked = stacked;
            _dragging = false;
            if (stacked)
            {
                _shrunk = true;
                _boxActive = false;
                _boxAlpha = 0f;
                if (showing)
                {
                    EnterTab(wake: true);
                }
            }
            else
            {
                _shrunk = !showing;
                if (showing)
                {
                    WakeBox();
                }
            }
            _linesDirty = true;
            _snapBottom = true;
        }

        // Separate: from the note button to the box.
        private void Open()
        {
            _shrunk = false;
            PickForOpen();
            WakeBox();
            BringForward();
        }

        // Separate: from the box to the note button.
        private void Shrink()
        {
            DropFocus();
            _shrunk = true;
            _boxActive = false;
            _boxAlpha = 0f;
            _focusUntil = -1;
            EndDrag();
        }

        private void WakeBox()
        {
            _boxActive = true;
            _awayTime = 0f;
        }

        private void BringForward()
        {
            if (_box != null)
            {
                _box.SetAsLastSibling();
            }
        }

        // Stacked: pick the Notes tab, bringing the chat box back first if it's hidden.
        private void EnterTab(bool wake)
        {
            UIManager ui = _p.Ui;
            if (ui.IsMessagePanelHidden)
            {
                ui.ButtonHide();
            }
            _tabPicked = true;
            PickForOpen();
            if (wake)
            {
                // Shows the chat box's frame, as clicking its typing box does.
                ui.PutForwardMessagePanel();
                ui.OsSelectMessageInput();
            }
        }

        // Stacked: back to the chat box's own tab, the one it was on.
        private void LeaveTabToChat()
        {
            if (!_tabPicked)
            {
                return;
            }
            ChatParts p = _p;
            if (!p.Ui.IsMessagePanelHidden && CanStack)
            {
                // The game's own tab button, which ChatTabClicked turns into a whole switch.
                if (p.Chat.Islocal)
                {
                    p.Ui.ButtonLocal();
                }
                else
                {
                    p.Ui.ButtonGlobal();
                }
            }
            if (!_tabPicked)
            {
                return;
            }
            // The chat box is hidden (the game shows the right lines when it comes back), or the tab
            // buttons aren't patched: put its tabs back by hand.
            _tabPicked = false;
            DropFocus();
            bool local = p.Chat.Islocal;
            SetTabHeight(p.GlobalTab, local ? TabShort : TabTall);
            SetTabHeight(p.LocalTab, local ? TabTall : TabShort);
            Tint(p.GlobalTabText, local ? p.GlobalTextIdle : p.TabTextPicked);
            Tint(p.LocalTabText, local ? p.TabTextPicked : p.LocalTextIdle);
            if (!p.Ui.IsMessagePanelHidden)
            {
                SetActive(p.Input.gameObject, true);
                SetActive(p.GlobalPanel, !local);
                SetActive(p.LocalPanel, local);
            }
        }

        // Which conversation shows when the notes open: the one with the newest unread note, else
        // the one you were in, else the only one there is, else the list of people.
        private void PickForOpen()
        {
            Conversation newest = null;
            foreach (Conversation c in _book.Conversations)
            {
                if (c.Unread > 0 && c.Notes.Count > 0 &&
                    (newest == null || c.Notes[c.Notes.Count - 1].At > newest.Notes[newest.Notes.Count - 1].At))
                {
                    newest = c;
                }
            }
            if (newest != null)
            {
                _picked = newest.With;
                _showList = false;
            }
            else if (_picked == 0 || _book.With(_picked) == null)
            {
                _picked = _book.Conversations.Count == 1 ? _book.Conversations[0].With : 0;
                _showList = _picked == 0;
            }
            ShowDraft();
            _linesDirty = true;
            _snapBottom = true;
        }

        private void Pick(ulong player)
        {
            _picked = player;
            _showList = false;
            _showBlocked = false;
            _linesDirty = true;
            _snapBottom = true;
            ShowDraft();
            Conversation c = _book.With(player);
            if (c != null && c.CanSend)
            {
                // Ready to type.
                AskForFocus(quiet: true);
            }
        }

        private void ShowList(bool list)
        {
            if (!list && (_picked == 0 || _book.With(_picked) == null))
            {
                list = true;
            }
            _showList = list;
            _showBlocked = false;
            _linesDirty = true;
            _snapBottom = true;
            ShowDraft();
        }

        // ---- Clicks ----

        private void OnNoteButton()
        {
            Click();
            if (_stacked)
            {
                EnterTab(wake: true);
            }
            else
            {
                Open();
            }
        }

        private void OnHideButton()
        {
            Click();
            Shrink();
        }

        private void OnNameTab()
        {
            Change();
            WakeBox();
            ShowList(false);
        }

        private void OnPeopleTab()
        {
            Change();
            WakeBox();
            ShowList(true);
        }

        // The Notes tab in the chat box: picks it, and once picked, swaps between the conversation
        // and the list of people.
        private void OnStackTab()
        {
            Change();
            _p.Ui.PutForwardMessagePanel();
            if (!_tabPicked)
            {
                EnterTab(wake: false);
            }
            else
            {
                ShowList(!_showList);
            }
        }

        private void Click()
        {
            if (_p != null && _p.Ui != null)
            {
                _p.Ui.PlayUIClick();
            }
        }

        private void Change()
        {
            if (_p != null && _p.Ui != null)
            {
                _p.Ui.PlayUIChange();
            }
        }

        // ---- Dragging the box (like UIManager.BeginDragMessage / MessageDrag / EndDragMessage) ----

        private void BeginDrag()
        {
            if (_stacked || _shrunk || !GroupPoint(out _dragFrom))
            {
                return;
            }
            _dragging = true;
            _box.localRotation = Quaternion.Euler(0f, 0f, 2f);
            WakeBox();
        }

        private void Drag()
        {
            if (!_dragging || !GroupPoint(out Vector2 at))
            {
                return;
            }
            _box.anchoredPosition = ClampBox(_p, _box.anchoredPosition + (at - _dragFrom));
            _dragFrom = at;
        }

        private void EndDrag()
        {
            if (!_dragging)
            {
                return;
            }
            _dragging = false;
            if (_box == null)
            {
                return;
            }
            _box.localRotation = Quaternion.identity;
            Vector2 at = _box.anchoredPosition;
            S.BoxX.Value = Mathf.Round(at.x);
            S.BoxY.Value = Mathf.Round(at.y);
        }

        // The mouse, in the canvas's own units.
        private bool GroupPoint(out Vector2 point)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_p.Group, Input.mousePosition, null, out point);
        }

        // The top of the game's row of buttons in the bottom middle of the screen (timer, to-do
        // list, planner, journal, sticky notes: GameUI/MainUI/Panel_ProductivityButtons, 700 x 186
        // at 140 up from the bottom middle), in canvas units.
        private const float MiddleButtonsTop = 233f;

        // Beside the chat box, unless you've put it somewhere, and clear of the middle buttons:
        // GameUI is drawn over this part of the canvas, so whatever lies under one of its buttons
        // can't be clicked. Level with the chat box, the drag handle and the end of the typing box
        // lay under the to-do button.
        private static Vector2 StartPosition(ChatParts p)
        {
            if (S.BoxX.Value >= 0f && S.BoxY.Value >= 0f)
            {
                return new Vector2(S.BoxX.Value, S.BoxY.Value);
            }
            Vector2 at = p.Container.anchoredPosition + new Vector2(p.Container.sizeDelta.x + 110f, 0f);
            float clear = MiddleButtonsTop + 22f + p.Container.pivot.y * p.Container.sizeDelta.y;
            at.y = Mathf.Max(at.y, clear);
            return at;
        }

        // Keeps the whole box on the screen, with room for its tabs above and its hide button beside.
        private static Vector2 ClampBox(ChatParts p, Vector2 at)
        {
            Rect screen = p.Group.rect;
            Vector2 size = p.Container.sizeDelta;
            Vector2 pivot = p.Container.pivot;
            float minX = pivot.x * size.x;
            float minY = pivot.y * size.y;
            float maxX = Mathf.Max(minX, screen.width - (1f - pivot.x) * size.x - 90f);
            float maxY = Mathf.Max(minY, screen.height - (1f - pivot.y) * size.y - 115f);
            return new Vector2(Mathf.Clamp(at.x, minX, maxX), Mathf.Clamp(at.y, minY, maxY));
        }

        // The box and a little way around it, where the chat box's own corner marks would be.
        private bool MouseNearBox()
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_box, Input.mousePosition, null, out Vector2 at))
            {
                return false;
            }
            Rect box = _box.rect;
            return at.x >= box.xMin - 8f && at.x <= box.xMax + 85f && at.y >= box.yMin - 8f && at.y <= box.yMax + 120f;
        }

        // ---- Typing ----

        private void OnInputSelected(string text)
        {
            _settleUntil = Time.frameCount + 2;
            Conversation c = Current;
            if (c == null || !c.CanSend)
            {
                // Nobody to write to. The click still brings the frame out, as a click on the chat's
                // typing box does, and the keyboard goes straight back (Update).
                _letGo = true;
                if (!_quietFocus)
                {
                    Click();
                }
                _quietFocus = false;
                ShowFrame();
                return;
            }
            _writing = true;
            _keysUntil = Time.frameCount + 1;
            TaskManager tasks = MonoSingleton<TaskManager>.I;
            if (tasks != null)
            {
                if (_quietFocus)
                {
                    // TaskManager.OnWritingActive without its click sound: the mod put the keyboard
                    // here (you'd just passed a note, or picked someone), you didn't click.
                    InputManager keys = MonoSingleton<InputManager>.I;
                    if (keys != null)
                    {
                        keys.CloseOnWriting();
                    }
                    tasks.IsWriting = true;
                }
                else
                {
                    tasks.OnWritingActive();
                }
            }
            _quietFocus = false;
            ShowFrame();
        }

        private void ShowFrame()
        {
            if (_stacked)
            {
                // What the scene has the chat's own typing box do: frame on, chat box to the front.
                _p.Ui.PutForwardMessagePanel();
                _p.Ui.OsSelectMessageInput();
            }
            else
            {
                WakeBox();
            }
        }

        private void OnInputDeselected(string text)
        {
            _keysUntil = Time.frameCount + 1;
            if (_writing)
            {
                _writing = false;
                TaskManager tasks = MonoSingleton<TaskManager>.I;
                if (tasks != null)
                {
                    tasks.OnWritingDeactive();
                }
            }
        }

        private void OnInputChanged(string text)
        {
            if (_settingText)
            {
                return;
            }
            // A note is one line (Enter passes it), so line breaks and tabs that come in with pasted
            // text become spaces: one for one, which leaves the caret where it is.
            if (text.IndexOfAny(LineBreaks) >= 0)
            {
                text = text.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ').Replace('\v', ' ');
                SetInputText(text);
            }
            Conversation c = Current;
            if (c != null)
            {
                c.Draft = text;
            }
        }

        // Enter in the typing box.
        private void OnInputSubmitted(string text)
        {
            _keysUntil = Time.frameCount + 2;
            Conversation c = Current;
            // Esc stops typing and never passes the note, whatever the typing box makes of it.
            if (c == null || Input.GetKey(KeyCode.Escape))
            {
                return;
            }
            SendResult result = _book.Send(c.With, _input.text);
            if (result == SendResult.Empty)
            {
                // Enter with nothing written stops typing, as it does in the chat box (CheckWriting
                // gives the keys back).
                return;
            }
            switch (result)
            {
                case SendResult.Sent:
                case SendResult.Failed:
                    // A note Steam wouldn't take is in the list too, marked "not delivered".
                    c.Draft = "";
                    SetInputText("");
                    _snapBottom = true;
                    break;
                case SendResult.TooFast:
                    Say($"Slow down a little: you can pass another in {Mathf.CeilToInt((float)_book.SendWait)} s.");
                    break;
                case SendResult.Gone:
                    Say(c.Here ? "They don't have Pass Notes any more." : "They've left the session.");
                    break;
                case SendResult.Blocked:
                    Say("You've blocked them. Unblock them to pass them a note.");
                    break;
                case SendResult.Closed:
                    Say(c.Why == CantSend.FriendsOnly ? "They only take notes from their Steam friends and buddies." : "They aren't taking notes right now.");
                    break;
            }
            _linesDirty = true;
            // The typing box lets go of the keyboard after Enter. Take it back, to carry on writing.
            if (c.CanSend)
            {
                AskForFocus(quiet: true);
            }
        }

        // Every frame the typing box has the keyboard.
        private void Typing()
        {
            _keysUntil = Time.frameCount + 1;
            if (_stacked)
            {
                // The game closes the chat box when the mouse has been away from it for 3 seconds,
                // unless its own typing box has the keyboard. It doesn't know about this one.
                _p.HoldChatOpen();
            }
        }

        private void AskForFocus(bool quiet)
        {
            _quietFocus = quiet;
            _focusUntil = Time.frameCount + 3;
            _keysUntil = Mathf.Max(_keysUntil, Time.frameCount + 1);
        }

        private void FocusInput()
        {
            EventSystem events = EventSystem.current;
            if (events == null || events.alreadySelecting || !_input.gameObject.activeInHierarchy)
            {
                return;
            }
            if (events.currentSelectedGameObject != _input.gameObject)
            {
                // OnInputSelected runs inside this, and reads _quietFocus.
                _input.Select();
            }
            _quietFocus = false;
            _input.ActivateInputField();
            _caretToEnd = true;
            _settleUntil = Time.frameCount + 2;
            _keysUntil = Mathf.Max(_keysUntil, Time.frameCount + 2);
        }

        // Takes the keyboard back from the typing box, and makes sure the game hears typing ended.
        private void DropFocus()
        {
            _focusUntil = -1;
            EventSystem events = EventSystem.current;
            if (events != null && _input != null && events.currentSelectedGameObject == _input.gameObject && !events.alreadySelecting)
            {
                events.SetSelectedGameObject(null);
            }
            StopWriting(events);
        }

        // The typing box tells the game "typing ended" when the keyboard leaves it (OnInputDeselected).
        // Two cases never get there. A box that's switched off while it has the keyboard isn't
        // told. And Enter and Esc make the box stop taking letters while it stays the "selected"
        // object, so the game would count you as typing for ever (the game's chat clears its own
        // box's selection for the same reason, in TextChannelManager).
        private void CheckWriting()
        {
            if (!_writing)
            {
                return;
            }
            EventSystem events = EventSystem.current;
            bool ours = events != null && events.currentSelectedGameObject == _input.gameObject;
            if (ours && _input.gameObject.activeInHierarchy &&
                (_input.isFocused || Time.frameCount <= _settleUntil || Time.frameCount <= _focusUntil))
            {
                return;
            }
            if (ours && !events.alreadySelecting)
            {
                events.SetSelectedGameObject(null);
            }
            StopWriting(events);
        }

        private void StopWriting(EventSystem events)
        {
            if (!_writing)
            {
                return;
            }
            _writing = false;
            _keysUntil = Time.frameCount + 1;
            // Unless the keyboard has gone to another typing box, which has told the game itself.
            GameObject selected = events != null ? events.currentSelectedGameObject : null;
            if (selected == null || (_input != null && selected == _input.gameObject))
            {
                TaskManager tasks = MonoSingleton<TaskManager>.I;
                if (tasks != null)
                {
                    tasks.OnWritingDeactive();
                }
            }
        }

        private void ShowDraft()
        {
            Conversation c = Current;
            SetInputText(c != null ? c.Draft ?? "" : "");
        }

        private void SetInputText(string text)
        {
            if (_input == null)
            {
                return;
            }
            _settingText = true;
            try
            {
                _input.SetTextWithoutNotify(text);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Couldn't set the typing box's text: {e.Message}");
            }
            finally
            {
                _settingText = false;
            }
        }

        // The typing box grows upwards a line at a time as a long note wraps, and the lines above
        // make room. The number of lines is read from the text as it was last drawn, so the box
        // grows a frame after the words do.
        private void FitInput()
        {
            TMP_TextInfo drawn = _input.textComponent.textInfo;
            int lines = 1;
            if (drawn != null && !string.IsNullOrEmpty(_input.text))
            {
                lines = Mathf.Clamp(drawn.lineCount, 1, MaxInputLines);
                if (lines > 1 && _lineHeight <= 0f && drawn.lineInfo != null && drawn.lineInfo.Length > 1)
                {
                    _lineHeight = Mathf.Abs(drawn.lineInfo[0].baseline - drawn.lineInfo[1].baseline);
                    if (_lineHeight < 1f)
                    {
                        _lineHeight = _input.textComponent.fontSize * 1.2f;
                    }
                }
            }
            float extra = lines > 1 ? Mathf.Round(_lineHeight * (lines - 1)) : 0f;
            if (Mathf.Approximately(extra, _inputExtra))
            {
                return;
            }
            _inputExtra = extra;
            var taller = new Vector2(0f, extra);
            _inputRect.sizeDelta = _inputBase + taller;
            if (_inputBgRect != null)
            {
                _inputBgRect.sizeDelta = _inputBgBase + taller;
            }
            _scrollRect.sizeDelta = _scrollBaseSize - taller;
            _scrollRect.anchoredPosition = _scrollBasePos + taller / 2f;
        }

        private void Say(string status)
        {
            _status = status;
            _statusUntil = Time.unscaledTime + 4f;
            _linesDirty = true;
        }

        // ---- Every frame, after the game's own updates ----

        public void LateUpdate()
        {
            if (!Ready)
            {
                return;
            }
            ChatParts p = _p;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool photo = Game.PhotoModeOn;
            bool chatHidden = p.Ui.IsMessagePanelHidden;
            int unread = _book.Unread;

            CheckWriting();
            if (_input.isFocused)
            {
                Typing();
            }
            if (_dragging && !Input.GetMouseButton(0))
            {
                EndDrag();
            }

            // The box of its own. Photo Mode can show the chat box in photos, and your notes stay
            // out of them, whichever layout they're in.
            bool boxOn = !_stacked && !_shrunk && !photo;
            SetActive(_box.gameObject, boxOn);
            if (boxOn && !_dragging)
            {
                Vector2 at = ClampBox(p, _box.anchoredPosition);
                if (at != _box.anchoredPosition)
                {
                    _box.anchoredPosition = at;
                }
            }

            // The lines and the typing box, in the box of its own or in the chat box.
            RectTransform home = _stacked ? p.Container : _box;
            if (_body.parent != home)
            {
                _body.SetParent(home, false);
                _body.anchoredPosition = Vector2.zero;
                _body.localRotation = Quaternion.identity;
                _body.localScale = Vector3.one;
            }
            bool bodyOn = BodyOn;
            SetActive(_body.gameObject, bodyOn);
            _bodyGroup.alpha = photo ? 0f : 1f;
            _bodyGroup.blocksRaycasts = !photo;
            _bodyGroup.interactable = !photo;
            if (_stacked && bodyOn)
            {
                // The game shows its own lines and typing box again whenever the chat box comes
                // back, and its "bring to the front" puts its own parts on top.
                SetActive(p.GlobalPanel, false);
                SetActive(p.LocalPanel, false);
                SetActive(p.Input.gameObject, false);
                if (_body.GetSiblingIndex() != _body.parent.childCount - 1)
                {
                    _body.SetAsLastSibling();
                }
            }

            // The frame: the chat box's own while stacked, else the copy.
            bool frameOn;
            float frameAlpha;
            if (_stacked)
            {
                frameOn = p.Frame.activeInHierarchy;
                frameAlpha = frameOn ? p.LocalTabImage.color.a : 0f;
                SetActive(_frame, false);
            }
            else
            {
                StepBox(dt);
                frameOn = _boxActive;
                frameAlpha = _boxAlpha;
                SetActive(_frame, boxOn && _boxAlpha > 0.001f);
                _frameGroup.alpha = _boxAlpha;
            }

            // The typing box follows the frame, as the chat's does: its background fades with it,
            // and without it the words are pale, to show over the world.
            if (_inputBg != null)
            {
                Color back = _inputBgColour;
                back.a = frameAlpha;
                _inputBg.color = back;
            }
            Conversation c = Current;
            bool canType = c != null && c.CanSend;
            _input.readOnly = !canType;
            _input.textComponent.color = Color.Lerp(p.PlaceholderIdle, _typedColour, frameAlpha);
            if (_placeholder != null)
            {
                _placeholder.color = Color.Lerp(p.PlaceholderIdle, p.PlaceholderActive, frameAlpha);
                string hint = c == null ? "Pick someone to write to" : canType ? "Write a note..." : CantSendText.Hint(c.Why);
                if (_hint != hint)
                {
                    _hint = hint;
                    _placeholder.text = hint;
                }
            }
            // The wheel scrolls the lines while the frame shows. Without it, clicks go through them.
            if (_scrollImage != null)
            {
                _scrollImage.raycastTarget = frameOn;
            }

            if (bodyOn)
            {
                FitInput();
                StepLines();
            }
            WatchChat(_stacked && bodyOn);
            StepTabs(dt, frameAlpha, unread, photo);
            StepButton(dt, photo, chatHidden, unread);
        }

        // Separate: the frame shows while you type, drag, or keep the mouse on the box, and fades
        // 3 seconds after the mouse leaves or at a click elsewhere (UIManager.Update does the same
        // for the chat box).
        private void StepBox(float dt)
        {
            if (_shrunk)
            {
                _boxActive = false;
                _boxAlpha = 0f;
                return;
            }
            bool typing = _input.isFocused || Time.frameCount <= _keysUntil || Time.frameCount <= _focusUntil;
            TaskManager tasks = MonoSingleton<TaskManager>.I;
            if (_boxActive && !_dragging && tasks != null && tasks.IsUI)
            {
                // A game menu is open.
                SleepBox();
            }
            else if (_boxActive && !typing && !_dragging)
            {
                if (MouseNearBox())
                {
                    _awayTime = 0f;
                }
                else
                {
                    _awayTime += dt;
                    if (_awayTime > AwaySeconds || Input.GetMouseButtonDown(0))
                    {
                        SleepBox();
                    }
                }
            }
            else
            {
                _awayTime = 0f;
            }
            _boxAlpha = Mathf.MoveTowards(_boxAlpha, _boxActive ? 1f : 0f, dt / FadeSeconds);
        }

        private void SleepBox()
        {
            _boxActive = false;
            _awayTime = 0f;
            DropFocus();
        }

        // With the Notes tab picked, the game still counts one of its own tabs as the one you're
        // looking at, and puts no count on it when a message comes in. This counts those, on that
        // tab's own badge, which the game clears when you click the tab.
        private void WatchChat(bool watching)
        {
            if (!watching)
            {
                _watched = null;
                _watchedLast = null;
                return;
            }
            TextChannelManager chat = _p.Chat;
            bool local = chat.Islocal;
            Transform content = local ? _p.Ui.TextContentLocalTransform : _p.Ui.TextContentGlobalTransform;
            Transform last = content != null && content.childCount > 0 ? content.GetChild(content.childCount - 1) : null;
            if (content != _watched)
            {
                _watched = content;
                _watchedLast = last;
                return;
            }
            if (last == _watchedLast)
            {
                return;
            }
            _watchedLast = last;
            GameObject badge = local ? _p.LocalBadge : _p.GlobalBadge;
            if (last == null || badge == null)
            {
                return;
            }
            int count;
            if (local)
            {
                count = chat.LocalNotificationCount = Mathf.Min(chat.LocalNotificationCount + 1, 99);
            }
            else
            {
                count = chat.GlobalNotificationCount = Mathf.Min(chat.GlobalNotificationCount + 1, 99);
            }
            badge.SetActive(true);
            TMP_Text number = badge.GetComponentInChildren<TMP_Text>(true);
            if (number != null)
            {
                number.text = count.ToString();
            }
        }

        private void StepTabs(float dt, float frameAlpha, int unread, bool photo)
        {
            ChatParts p = _p;
            Conversation c = Current;
            string who = c != null ? NameOf(c.With) : "Notes";

            if (!_stacked)
            {
                // The name tab keeps the last player's name while the list shows: it's the way back.
                Conversation last = _picked != 0 ? _book.With(_picked) : null;
                _nameTab.Show(last != null ? NameOf(last.With) : "Notes", !_showList, _showList && last != null ? last.Unread : 0);
                _peopleTab.Show("People", _showList, _showList ? 0 : unread);
                _nameTab.Step(dt, 1f, p.TabTextPicked);
                _peopleTab.Step(dt, 1f, p.TabTextPicked);
            }

            // The Notes tab can carry a player's name, so it stays out of photos too.
            SetActive(_stackTab.Rect.gameObject, _stacked && !photo);
            if (!_stacked)
            {
                return;
            }
            _stackTab.Show(_tabPicked ? who : "Notes", _tabPicked, unread);
            _stackTab.Step(dt, frameAlpha, p.TabTextPicked);
            if (_tabPicked)
            {
                // The game's two tabs both look "not picked" while the Notes tab is.
                Shorten(p.GlobalTab, dt);
                Shorten(p.LocalTab, dt);
                Tint(p.GlobalTabText, p.GlobalTextIdle);
                Tint(p.LocalTabText, p.LocalTextIdle);
            }
        }

        private static void Shorten(RectTransform tab, float dt)
        {
            Vector2 size = tab.sizeDelta;
            if (size.y > TabShort)
            {
                size.y = Mathf.MoveTowards(size.y, TabShort, 100f * dt);
                tab.sizeDelta = size;
            }
        }

        private static void SetTabHeight(RectTransform tab, float height)
        {
            tab.sizeDelta = new Vector2(tab.sizeDelta.x, height);
        }

        // The colour, keeping how see-through the game has faded the text.
        private static void Tint(TMP_Text text, Color colour)
        {
            colour.a = text.color.a;
            if (text.color != colour)
            {
                text.color = colour;
            }
        }

        // The note button: there while the notes box is shrunk, or, in the chat box, while the chat
        // box is hidden and a note is unread.
        private void StepButton(float dt, bool photo, bool chatHidden, int unread)
        {
            bool show = !photo && (_stacked ? chatHidden && unread > 0 : _shrunk);
            SetActive(_button.gameObject, show);
            if (!show)
            {
                _bump = 0f;
                return;
            }
            // One step under where the chat's own small button goes, which is at the height of the
            // chat box's hide button (UIManager.ButtonHide), whether that button is there or not: the
            // note button doesn't jump when the chat box is hidden or shown. Above it instead when
            // the chat box sits at the bottom of the screen.
            float chatY = _p.Group.InverseTransformPoint(_p.HideButton.position).y - _p.Group.rect.yMin;
            float y = chatY - ButtonGap < 60f ? chatY + ButtonGap : chatY - ButtonGap;
            _button.anchoredPosition = new Vector2(_p.ShowButton.anchoredPosition.x, y);

            // In mini mode with the UI hidden completely, the game only shows the chat's button
            // while the mouse is on the mini picture, and this one goes with it, unless a note is
            // waiting to be read.
            float alpha = 1f;
            if (PanelStack.GameUIHidden && _p.ShowGroup != null && !(unread > 0 && S.AlertWhenHidden.Value))
            {
                alpha = _p.ShowGroup.alpha;
            }
            _buttonGroup.alpha = alpha;
            _buttonGroup.blocksRaycasts = alpha > 0.5f;

            if (_buttonBadge != null)
            {
                SetActive(_buttonBadge, unread > 0);
                if (unread > 0 && _buttonBadgeText != null)
                {
                    string count = unread > 99 ? "99" : unread.ToString();
                    if (_buttonBadgeText.text != count)
                    {
                        _buttonBadgeText.text = count;
                    }
                }
            }

            _bump = Mathf.MoveTowards(_bump, 0f, dt / 0.45f);
            float scale = 1f + 0.22f * Mathf.Sin(_bump * Mathf.PI);
            _button.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
