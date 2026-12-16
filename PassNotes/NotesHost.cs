using System;
using OnTogetherMods.Shared;
using UnityEngine;

namespace PassNotes
{
    // Runs Pass Notes: owns the session (who has the mod, the notes) and the icon, and picks how
    // the notes show. That's the notes box made from the game's chat box (ChatTwin: a box of its
    // own, or a Notes tab in the chat box), or the plain window (NotesWindow) when the Layout
    // setting asks for it or the chat box can't be found.
    internal sealed class NotesHost : MonoBehaviour
    {
        // This many errors in a row from the notes box, and the plain window takes over.
        private const int MaxErrors = 3;

        private static NotesHost _instance;
        private static Settings S => Plugin.Settings;

        // Read by the patches. True while you type a note, so the game ignores the keys.
        internal static bool HoldsKeys =>
            _instance != null && (_instance._twin.HoldsKeys || (_instance._window != null && _instance._window.HoldsKeysNow));

        // Read by the patches. True while Enter belongs to the notes even though you aren't typing
        // one yet (the Notes tab is the chat box's picked tab).
        internal static bool TakesEnter => _instance != null && _instance._useTwin && _instance._twin.TakesEnter;

        // Read by the patches: is the mouse on the notes (under is the game UI object it's over)?
        internal static bool MouseOver(GameObject under)
        {
            return _instance != null && (NotesWindow.IsMouseOver || (_instance._useTwin && _instance._twin.Owns(under)));
        }

        // From the tab patches: the game's Global or Local tab button is about to run.
        internal static void ChatTabClicked(bool local)
        {
            if (_instance != null)
            {
                try
                {
                    _instance._twin.ChatTabClicked(local);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError(e);
                }
            }
        }

        private readonly NoteNet _net = new NoteNet();
        private Notebook _book;
        private ChatTwin _twin;
        private NotesWindow _window;

        private bool _useTwin;
        private bool _buildFailed;
        private float _nextBuild;
        private int _errors;
        private bool _iconLeft;
        private bool _iconRight;

        private void Awake()
        {
            _instance = this;
            _book = new Notebook(_net)
            {
                Muted = Game.MutedOrIgnored,
                IsFriend = Game.IsFriendOrBuddy,
            };
            _book.SetSetting(S.From.Value);
            BlockFile.Load(_book.Blocks);
            _book.Blocks.Changed += () => BlockFile.Save(_book.Blocks);
            _book.Dropped += OnDropped;
            _twin = new ChatTwin(_net, _book);
            _window = gameObject.AddComponent<NotesWindow>();
            _window.Init(_net, _book);

            _net.Broadcasted += _book.Broadcasted;
            _net.Direct += _book.Packet;
            _net.MemberLeft += _book.MemberLeft;
            _net.Unreachable += _book.Unreachable;
            _net.LobbyChanged += OnLobbyChanged;
            _book.Arrived += OnArrived;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
            _net.Stop();
            try
            {
                _twin.Destroy();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
        }

        // You joined or left a session: its notes and names are forgotten.
        private void OnLobbyChanged()
        {
            _book.LobbyChanged();
            Game.ForgetNames();
            _twin.Forget();
            _window.Forget();
        }

        private static void OnDropped(ulong player, string why)
        {
            if (S.DebugLog.Value)
            {
                Plugin.Log.LogInfo($"Didn't take a note from {Steamworks.SteamFriends.GetFriendPersonaName(new Steamworks.CSteamID(player))}: {why}.");
            }
        }

        private void OnArrived(Conversation c, Note note)
        {
            if (_useTwin)
            {
                _twin.OnArrived(c, note);
            }
            else
            {
                _window.OnArrived(c, note);
            }
        }

        private void Update()
        {
            try
            {
                // The setting can change from the notes box, or the .cfg file while the game runs.
                _book.SetSetting(S.From.Value);
                _net.Update();
                _book.Update(Time.unscaledTimeAsDouble);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }

            bool inWorld = Game.InWorld;
            NotesLayout layout = S.Layout.Value;
            try
            {
                PickView(inWorld, layout);

                bool left = _iconLeft;
                bool right = _iconRight;
                _iconLeft = false;
                _iconRight = false;
                KeyCode key = S.WindowKey.Value;
                if (key != KeyCode.None && Input.GetKeyDown(key) && inWorld && !HoldsKeys && !Game.IsTyping())
                {
                    left = true;
                }
                if (left)
                {
                    if (_useTwin)
                    {
                        _twin.IconClick();
                    }
                    else if (_window.Active)
                    {
                        _window.Toggle();
                    }
                }
                if (right && inWorld)
                {
                    if (_useTwin)
                    {
                        _twin.SwitchLayout();
                    }
                    else if (layout == NotesLayout.Window)
                    {
                        // Back to the notes box, and one more go at making it.
                        S.Layout.Value = NotesLayout.Separate;
                        _buildFailed = false;
                    }
                }

                if (_useTwin)
                {
                    _twin.Update();
                }
                _errors = 0;
            }
            catch (Exception e)
            {
                TwinFailed(e);
            }
        }

        private void LateUpdate()
        {
            if (!_useTwin)
            {
                return;
            }
            try
            {
                _twin.LateUpdate();
            }
            catch (Exception e)
            {
                TwinFailed(e);
            }
        }

        // Which of the two shows the notes this frame, making the notes box when it's wanted.
        private void PickView(bool inWorld, NotesLayout layout)
        {
            if (!inWorld)
            {
                // The game's UI went with the scene, and the box with it.
                _twin.Drop();
                _buildFailed = false;
                _nextBuild = 0f;
            }
            else if (layout == NotesLayout.Window)
            {
                _twin.Destroy();
            }
            else if (!_twin.Ready)
            {
                // Nothing yet, or the game remade its UI under the box: clear out what's left.
                _twin.Destroy();
                if (!_buildFailed && Time.unscaledTime >= _nextBuild)
                {
                    _nextBuild = Time.unscaledTime + 0.5f;
                    ChatTwin.BuildResult result = _twin.TryBuild(out string why);
                    if (result == ChatTwin.BuildResult.Failed)
                    {
                        _buildFailed = true;
                        Plugin.Log.LogWarning($"Couldn't make the notes box from the game's chat box ({why}). Using the plain window instead.");
                    }
                    else if (result == ChatTwin.BuildResult.Built)
                    {
                        Plugin.Log.LogInfo($"Made the notes box from the game's chat box ({layout} layout).");
                    }
                }
            }
            _useTwin = inWorld && layout != NotesLayout.Window && _twin.Ready;
            _window.Active = inWorld && !_useTwin && (layout == NotesLayout.Window || _buildFailed);
        }

        // The notes box threw. A few times in a row and it's taken down for this visit to the
        // world, with the plain window in its place, so a game update can't leave you without notes.
        private void TwinFailed(Exception e)
        {
            Plugin.Log.LogError(e);
            if (++_errors < MaxErrors)
            {
                return;
            }
            _errors = 0;
            _buildFailed = true;
            _useTwin = false;
            Plugin.Log.LogWarning("The notes box keeps failing. Using the plain window instead until you leave this world.");
            try
            {
                _twin.Destroy();
            }
            catch (Exception again)
            {
                Plugin.Log.LogError(again);
                _twin.Drop();
            }
        }

        private void OnGUI()
        {
            // Only notes the icon: the icon row's host draws it. Clicks are acted on in Update.
            if (!S.ShowIcon.Value)
            {
                return;
            }
            int unread = _book.Unread;
            bool open = _useTwin ? _twin.NotesShowing : _window != null && _window.IsOpen;
            // A dot while a note is unread and the notes aren't showing.
            IconBar.State state = open ? IconBar.State.Open : unread > 0 ? IconBar.State.On : IconBar.State.Plain;
            string hint = unread == 1 ? "1 unread note"
                : unread > 1 ? $"{unread} unread notes"
                : "Private notes with players who have this mod";
            if (_useTwin && _twin.CanStack)
            {
                hint += _twin.Stacked ? ". Right-click: give them their own box" : ". Right-click: put them in the chat box";
            }
            switch (IconBar.Draw("PassNotes", IconBar.PassNotesOrder, Icon.Pixels, state, "Pass Notes", S.WindowKey.Value, hint))
            {
                case IconBar.Click.Left:
                    _iconLeft = true;
                    break;
                case IconBar.Click.Right:
                    _iconRight = true;
                    break;
            }
        }
    }
}
