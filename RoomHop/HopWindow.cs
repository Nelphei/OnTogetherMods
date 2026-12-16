using System;
using System.Collections.Generic;
using System.Linq;
using OnTogetherMods.Shared;
using Steamworks;
using TMPro;
using UnityEngine;

namespace RoomHop
{
    // The Room Hop window: the public sessions (like the main menu's list), the sessions your Steam
    // friends are in, hopping to one from inside the world, and joining by session code. It also
    // shows the "hopped to ... [Follow]" notes. SessionSearch finds the public sessions, FriendWatch
    // the friends' ones, and Hopper does the hopping. The Saved tab (favourite hosts, sessions
    // waiting for room, recent sessions) is in HopWindow.Saved.cs.
    internal sealed partial class HopWindow : MonoBehaviour
    {
        private const string PanelId = "RoomHop";
        private const string NotesPanelId = "RoomHop.Notes";
        private const string SearchField = "RoomHop.Search";
        private const string CodeField = "RoomHop.Code";

        private const float Width = 640f;
        private const float Pad = 10f;
        private const float HeaderHeight = 24f;
        private const float TabHeight = 26f;
        private const float RowHeight = 28f;
        private const float ListRowHeight = 30f;
        private const float ColumnsHeight = 18f;
        private const float Gap = 4f;
        private const float SectionGap = 8f;
        private const int RowsPerPage = 8;
        // A friends' session takes two lines: its name, and the friends in it.
        private const float FriendRowHeight = 44f;
        private const int FriendRowsPerPage = 5;
        private const float TickHeight = 22f;
        private const float NotesWidth = 500f;
        private const float NoteHeight = 30f;
        // The star beside a session (its host is a favourite), and how far it moves the name over.
        private const float StarWidth = 22f;

        // The list's columns, from the row's left edge.
        private const float NameWidth = 248f;
        private const float PlayersX = 252f;
        private const float PlayersWidth = 60f;
        private const float TagsX = 318f;
        private const float TagsRight = 474f;
        private const float MicX = 482f;
        private const float BarsX = 502f;
        private const float JoinWidth = 86f;
        private const float ChipHeight = 18f;

        private const float StatusSeconds = 6f;
        private const float NoticeSeconds = 6f;
        private const float HereRefresh = 1f;
        private const float HopMessageGap = 10f;
        // Opening the window searches again if the last search is older than this.
        private const float StaleSearch = 10f;
        private const int MaxSearchChars = 60;
        private const int MaxCodeChars = 40;

        private enum Tab { Sessions, Friends, Saved }

        private static readonly string[] TabNames = { "Sessions", "Friends", "Saved" };
        private static readonly string[] SortNames = { "Nearest first", "Most players", "A to Z" };
        private static readonly string[] VoiceNames = { "Voice: all", "Voice: on", "Voice: off" };

        private static readonly Color White = Color.white;
        private static readonly Color Dim = new Color(1f, 1f, 1f, 0.65f);
        private static readonly Color StatusColour = new Color32(0xFF, 0xD9, 0x66, 0xFF);
        private static readonly Color Rose = new Color32(0xF0, 0x80, 0x8C, 0xFF);
        private static readonly Color Green = new Color32(0x8E, 0xE0, 0x88, 0xFF);
        private static readonly Color Gold = new Color32(0xF2, 0xC4, 0x4E, 0xFF);
        // A star or bell that's off.
        private static readonly Color Faint = new Color(1f, 1f, 1f, 0.22f);
        private static readonly Color BarOn = new Color32(230, 230, 235, 255);
        private static readonly Color BarOff = new Color32(120, 120, 130, 160);
        // The tags' colours, from the icon palette: blue, purple, green, orange, pink.
        private static readonly Color[] TagColours =
        {
            new Color32(74, 143, 217, 255),
            new Color32(154, 114, 214, 255),
            new Color32(96, 172, 85, 255),
            new Color32(222, 130, 60, 255),
            new Color32(222, 120, 168, 255),
        };

        // A small microphone for sessions with voice chat on ('#' = lit).
        private static readonly string[] MicPixels =
        {
            "...###...",
            "..#####..",
            "..#####..",
            "..#####..",
            "..#####..",
            "#.#####.#",
            "#..###..#",
            ".#.....#.",
            "..#####..",
            "....#....",
            "....#....",
            "..#####..",
        };

        // A star for a favourite host, and a bell for "tell me when they open a session".
        private static readonly string[] StarPixels =
        {
            ".....#.....",
            "....###....",
            "....###....",
            "###########",
            ".#########.",
            "..#######..",
            "..#######..",
            ".#########.",
            ".###...###.",
            "##.......##",
        };

        private static readonly string[] BellPixels =
        {
            ".....#.....",
            "....###....",
            "...#####...",
            "..#######..",
            "..#######..",
            "..#######..",
            "..#######..",
            ".#########.",
            "###########",
            "...........",
            "....###....",
            ".....#.....",
        };

        private static HopWindow _instance;

        // Read by the patches. True while you type in the window, so the game ignores the keys. A
        // window hidden with the game's eye button (PanelStack.Hidden) gives them back.
        internal static bool HoldsKeys => _instance != null && _instance._open && _instance._typing && !PanelStack.Hidden;

        // Read by the patches. True while the mouse is over the window, so clicks don't reach the world.
        internal static bool IsMouseOver { get; private set; }

        private static Settings S => Plugin.Settings;

        private readonly SessionSearch _search = new SessionSearch();
        private readonly FriendWatch _friends = new FriendWatch();
        private readonly HopChannel _channel = new HopChannel();
        private readonly HopNotes _notes = new HopNotes();
        // When each player's last "I'm hopping" message came in.
        private readonly Dictionary<ulong, float> _lastHopFrom = new Dictionary<ulong, float>();
        private bool _open;
        private Tab _tab;
        private int _page;
        private int _friendPage;
        private string _searchText = "";
        private string _codeText = "";
        private bool _tagsOpen;
        private readonly bool[] _tagFilter = new bool[Game.TagKeys.Length];

        // The session you're in, and your own Steam ID.
        private ulong _me;
        private CSteamID _lobby = CSteamID.Nil;
        private SessionInfo _here;
        private bool _host;
        private float _nextHereRefresh;
        private float _nextSearch;

        private string _status;
        private float _statusUntil;
        private string _notice;
        private float _noticeUntil;

        private bool _typing;
        private bool _clearFocus;
        private bool _iconClicked;
        private bool _iconRightClicked;
        private bool _quitting;
        // Clicks in the window, acted on in Update (outside the GUI pass).
        private readonly List<Action> _clicks = new List<Action>();

        // The list as shown (filtered and sorted), worked out once a frame.
        private List<SessionInfo> _shown = new List<SessionInfo>();
        private int _shownFrame = -1;

        private readonly WindowCanvas _canvas = new WindowCanvas("RoomHop Window");
        private readonly WindowCanvas _notesCanvas = new WindowCanvas("RoomHop Notes");
        private readonly TextBox _noticeBox = new TextBox("RoomHop Notice", TextAlignmentOptions.Center);
        private ClickBlocker _blocker;
        private ClickBlocker _notesBlocker;
        private Rect _screenRect;
        private Rect _notesScreenRect;
        private Rect _listRect;
        private int _drawnFrame = -100;
        private int _notesDrawnFrame = -100;

        private GUIStyle _titleStyle;
        private GUIStyle _keyStyle;
        private GUIStyle _dimStyle;
        private GUIStyle _smallDimStyle;
        private GUIStyle _centredStyle;
        private GUIStyle _dimCentredStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _joinStyle;
        private GUIStyle _warnStyle;
        private GUIStyle _pickedStyle;
        private GUIStyle _toggleStyle;
        private GUIStyle _fieldStyle;
        private GUIStyle _hintStyle;
        private GUIStyle _chipStyle;
        private GUIStyle _chipTextStyle;
        private GUIStyle _tellStyle;
        private GUIStyle _goldStyle;
        private Texture2D _chipTexture;
        private Texture2D _micTexture;
        private Texture2D _starTexture;
        private Texture2D _bellTexture;

        private void Awake()
        {
            _instance = this;
            _saved.Load();
            _blocker = new ClickBlocker(PanelStack.CanvasPrefix + "RoomHop ClickBlocker");
            _notesBlocker = new ClickBlocker(PanelStack.CanvasPrefix + "RoomHop Notes ClickBlocker");
            Hopper.Said += OnSaid;
            _friends.Hopped += OnFriendHopped;
            _channel.Hopped += OnPlayerHopped;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                IsMouseOver = false;
            }
            Hopper.Said -= OnSaid;
            StopSteam();
            if (_saved.Dirty)
            {
                _saved.Save();
            }
            _blocker?.Destroy();
            _notesBlocker?.Destroy();
            _canvas.Destroy();
            _notesCanvas.Destroy();
            _noticeBox.Destroy();
            if (_chipTexture != null)
            {
                Destroy(_chipTexture);
            }
            if (_micTexture != null)
            {
                Destroy(_micTexture);
            }
            if (_starTexture != null)
            {
                Destroy(_starTexture);
            }
            if (_bellTexture != null)
            {
                Destroy(_bellTexture);
            }
        }

        private void StopSteam()
        {
            try
            {
                _channel.Stop();
                _search.Stop();
                LobbyData.Stop();
                if (!_quitting)
                {
                    Hopper.Close();
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
        }

        // When you were last in this session is only written now and then, so quitting writes it.
        private void OnApplicationQuit()
        {
            _quitting = true;
            _saved.Save();
        }

        // ---- Every frame ----

        private void Update()
        {
            try
            {
                Hopper.Update();
                _search.Update();

                if (Time.unscaledTime >= _nextHereRefresh)
                {
                    _nextHereRefresh = Time.unscaledTime + HereRefresh;
                    RefreshHere();
                }

                // Favourite hosts with their bell on are looked for with the window closed too.
                bool bells = _saved.Favourites.Any(f => f.Bell);
                if (Game.InWorld)
                {
                    bool friendsShown = _open && (_tab == Tab.Friends || _tab == Tab.Saved);
                    // The console's "rooms friends" wants a look too (HopWindow.Shell.cs).
                    bool friendsWanted = friendsShown || Time.unscaledTime < _friendsWantedUntil;
                    _friends.Update(_lobby, friendsWanted || S.FollowNotes.Value || bells, S.FollowNotes.Value);
                    _notes.Update(_lobby.m_SteamID, S.NoteSeconds.Value);
                }
                else
                {
                    // Notes are about the session you were in.
                    _notes.Clear();
                }

                bool clicked = _iconClicked;
                bool rightClicked = _iconRightClicked;
                _iconClicked = false;
                _iconRightClicked = false;
                if (clicked || (S.WindowKey.Value != KeyCode.None && Input.GetKeyDown(S.WindowKey.Value) && Game.InWorld && !Game.IsTyping()))
                {
                    Toggle();
                }
                else if (rightClicked)
                {
                    OpenFriends();
                }

                // The game takes over while it moves you, behind its connecting screen.
                if (_open && Hopper.Stage == HopStage.Joining)
                {
                    Close();
                }

                // The list is wanted while it shows, or just after the console's "rooms" asked for it.
                bool listShown = _open && (_tab == Tab.Sessions || (_tab == Tab.Saved && _saved.Favourites.Count > 0));
                listShown |= Time.unscaledTime < _listWantedUntil;
                // Not while a hop is being checked or the game is joining a session (LobbyData.Paused).
                if (Game.InWorld && (listShown || bells) && !_search.Searching && Time.unscaledTime >= _nextSearch && !LobbyData.Paused)
                {
                    int wait = listShown ? S.RefreshSeconds.Value : Mathf.Max(S.RefreshSeconds.Value, S.WatchSeconds.Value);
                    _nextSearch = Time.unscaledTime + wait;
                    _search.WantedOwners = _saved.Favourites.Select(f => f.SteamId).ToList();
                    _search.Start();
                }

                List<Action> clicks = _clicks.ToList();
                _clicks.Clear();
                foreach (Action click in clicks)
                {
                    click();
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }

            bool shown = _open && Time.frameCount - _drawnFrame <= 2;
            bool notesShown = Time.frameCount - _notesDrawnFrame <= 2;
            IsMouseOver = (shown && ClickBlocker.MouseIn(_screenRect)) || (notesShown && ClickBlocker.MouseIn(_notesScreenRect));
            _blocker?.Update(shown, _screenRect);
            _notesBlocker?.Update(notesShown, _notesScreenRect);
        }

        private void LateUpdate()
        {
            _canvas.LateUpdate();
            _notesCanvas.LateUpdate();
            _noticeBox.LateUpdate();
        }

        // Once a second.
        private void RefreshHere()
        {
            CSteamID was = _lobby;
            _lobby = Game.Lobby;
            _channel.Lobby = _lobby;
            if (_lobby == CSteamID.Nil || !Game.SteamReady)
            {
                _here = null;
                _host = false;
            }
            else
            {
                _channel.Listen();
                _me = Game.Me;
                _host = Game.IsHost;
                _here = SessionInfo.Read(_lobby, 0);
            }
            if (Game.InWorld)
            {
                UpdateSaved();
            }
            // Leaving a session also writes when you were last in it.
            if (_saved.Dirty || was != _lobby)
            {
                _saved.Save();
            }
        }

        private void Toggle()
        {
            if (_open)
            {
                Close();
                return;
            }
            _open = true;
            if (!_search.HasSearched || Time.unscaledTime - _search.FinishedAt > StaleSearch)
            {
                _nextSearch = 0f;
            }
            if (_tab == Tab.Friends)
            {
                _friends.Refresh();
            }
        }

        // The icon's right-click: straight to the Friends tab (or closes the window from there).
        private void OpenFriends()
        {
            if (_open && _tab == Tab.Friends)
            {
                Close();
                return;
            }
            _open = true;
            ShowTab(Tab.Friends);
        }

        private void ShowTab(Tab tab)
        {
            _tab = tab;
            StopTyping();
            if (tab == Tab.Friends)
            {
                _friends.Refresh();
            }
        }

        private void Close()
        {
            _open = false;
            StopTyping();
            // A hop you haven't said yes to yet goes with the window. A request already sent keeps
            // waiting (the icon's tooltip says so).
            if (Hopper.Stage == HopStage.Checking || Hopper.Stage == HopStage.Confirming)
            {
                Hopper.Cancel();
            }
        }

        private void StopTyping()
        {
            _typing = false;
            _clearFocus = true;
        }

        private void OnSaid(string text)
        {
            Status(text);
            if (!_open)
            {
                _notice = text;
                _noticeUntil = Time.unscaledTime + NoticeSeconds;
            }
        }

        private void Status(string text)
        {
            _status = text;
            _statusUntil = Time.unscaledTime + StatusSeconds;
            _undoFavourite = null;
        }

        // ---- Hopping ----

        private void StartHop(SessionInfo session)
        {
            StopTyping();
            _status = null;
            Hopper.Check(session.Id, session.Name);
        }

        // A note's Follow button: the same check and "Hop to ...?" box as any other hop, in the window.
        private void Follow(HopNotes.Note note)
        {
            _notes.Remove(note);
            StopTyping();
            _status = null;
            _open = true;
            Hopper.Check(note.Lobby, note.SessionName);
        }

        // A Steam friend who was in your session has turned up in another one (FriendWatch).
        private void OnFriendHopped(ulong friend, ulong lobby)
        {
            if (lobby != _lobby.m_SteamID)
            {
                _notes.Add(NoteKind.Hopped, friend, Game.PlayerName(new CSteamID(friend)), true, lobby);
            }
        }

        // Someone here who has Room Hop says where they're hopping (HopChannel).
        private void OnPlayerHopped(CSteamID who, ulong lobby)
        {
            if (!S.FollowNotes.Value || !Game.InWorld || lobby == _lobby.m_SteamID)
            {
                return;
            }
            // One hop per player every few seconds is plenty: each one asks Steam about a session.
            float now = Time.unscaledTime;
            if (_lastHopFrom.TryGetValue(who.m_SteamID, out float last) && now - last < HopMessageGap)
            {
                return;
            }
            _lastHopFrom[who.m_SteamID] = now;
            bool friend = SteamFriends.HasFriend(who, EFriendFlags.k_EFriendFlagImmediate);
            _notes.Add(NoteKind.Hopped, who.m_SteamID, Game.PlayerName(who), friend, lobby);
        }

        private void StartCode()
        {
            StopTyping();
            _status = null;
            string digits = new string((_codeText ?? "").Where(char.IsDigit).ToArray());
            if (digits.Length == 0 || !ulong.TryParse(digits, out ulong lobby) || lobby == 0)
            {
                Status("Paste a session code first (the long number the game's copy-code button gives)");
                return;
            }
            Hopper.Check(lobby, "");
        }

        // ---- The list ----

        private List<SessionInfo> Shown()
        {
            if (_shownFrame == Time.frameCount)
            {
                return _shown;
            }
            _shownFrame = Time.frameCount;
            string needle = (_searchText ?? "").Trim();
            IEnumerable<SessionInfo> list = _search.Results.Where(s => Matches(s, needle));
            switch (S.Sort.Value)
            {
                case SortOrder.MostPlayers:
                    list = list.OrderBy(s => s.Full).ThenByDescending(s => s.Members).ThenBy(s => s.Band);
                    break;
                case SortOrder.Name:
                    list = list.OrderBy(s => s.Full).ThenBy(s => s.PlainName, StringComparer.OrdinalIgnoreCase);
                    break;
                default:
                    // Like the game's list: nearest first, the busiest first within each, full ones last.
                    list = list.OrderBy(s => s.Full).ThenBy(s => s.Band).ThenByDescending(s => s.Members);
                    break;
            }
            _shown = list.ToList();
            return _shown;
        }

        private bool Matches(SessionInfo s, string needle)
        {
            if (needle.Length > 0 && s.PlainName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }
            for (int i = 0; i < _tagFilter.Length; i++)
            {
                if (_tagFilter[i] && !s.Tags[i])
                {
                    return false;
                }
            }
            if ((S.Voice.Value == VoiceFilter.On && !s.Voice) || (S.Voice.Value == VoiceFilter.Off && s.Voice))
            {
                return false;
            }
            if (S.HideFull.Value && s.Full && s.Id != _lobby.m_SteamID)
            {
                return false;
            }
            return !(S.HideAsk.Value && s.Ask);
        }

        // ---- Drawing ----

        private void OnGUI()
        {
            // First, so it lines up with the other mods' icons. Only shows in a world.
            if (S.ShowIcon.Value)
            {
                // A dot while a "hopped to" note is waiting with the window closed.
                bool noted = !_open && _notes.Shown.Count > 0;
                IconBar.State state = _open ? IconBar.State.Open : noted ? IconBar.State.On : IconBar.State.Plain;
                string hint = Hopper.Stage == HopStage.Asking ? "Waiting for a host to let you in"
                    : noted ? "Someone you were with hopped to another session"
                    : "Right-click: your friends' sessions";
                // Clicks are acted on in Update.
                IconBar.Click click = IconBar.Draw("RoomHop", IconBar.RoomHopOrder, Icon.Pixels, state, "Room Hop", S.WindowKey.Value, hint);
                if (click == IconBar.Click.Left)
                {
                    _iconClicked = true;
                }
                else if (click == IconBar.Click.Right)
                {
                    _iconRightClicked = true;
                }
            }

            if (_clearFocus)
            {
                GUIUtility.keyboardControl = 0;
                _clearFocus = false;
            }
            // Leaving the world mid-typing mustn't keep the keys from the game.
            if (!_open || !Game.InWorld)
            {
                _typing = false;
            }
            // Hidden while Photo Mode takes a photo, and while the game's eye button hides the UI.
            if (PanelStack.Hidden)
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
                if (Game.InWorld)
                {
                    DrawNotes();
                }
                if (_notice != null && Time.unscaledTime < _noticeUntil && Game.InWorld)
                {
                    // Below the other mods' messages (Photo Mode 40, Emote Sync 90, Desk Snap 140,
                    // Desk Swarm 190, Session Manager 240).
                    Vector2 size = _noticeBox.Measure(_notice);
                    _noticeBox.Draw(new Rect((width - size.x) / 2f, 290f, size.x, size.y), _notice);
                }
            }
            catch (Exception e) when (!(e is ExitGUIException))
            {
                Plugin.Log.LogError(e);
            }
            finally
            {
                PanelStack.End(previous);
            }
        }

        // The middle of the window: the same height on every tab, so the window doesn't jump.
        private float BodyHeight =>
            RowHeight + Gap + (_tagsOpen ? RowHeight + Gap : 0f) + ColumnsHeight + Gap +
            RowsPerPage * (ListRowHeight + Gap) + RowHeight;

        private void DrawWindow()
        {
            float height = Pad + HeaderHeight + Gap + TabHeight + SectionGap + BodyHeight + SectionGap +
                           RowHeight + Gap + RowHeight + Pad;
            Rect panel = PanelStack.Place(PanelId, PanelStack.RoomHopOrder, new Vector2(Width, height));
            float scale = Screen.height / 1080f;
            _screenRect = new Rect(panel.x * scale, panel.y * scale, panel.width * scale, panel.height * scale);
            _drawnFrame = Time.frameCount;

            HandleKeys();
            HandleClickAway(panel);

            _canvas.Back(panel);
            float x = panel.x + Pad;
            float w = panel.width - 2 * Pad;
            float y = panel.y + Pad;

            DrawHeader(new Rect(x, y, w, HeaderHeight));
            y += HeaderHeight + Gap;
            DrawTabs(new Rect(x, y, w, TabHeight));
            y += TabHeight + SectionGap;

            var body = new Rect(x, y, w, BodyHeight);
            // The "Hop to ...?" box takes the place of whichever tab is showing.
            if (Hopper.Stage == HopStage.Checking || Hopper.Stage == HopStage.Confirming)
            {
                DrawConfirm(body);
            }
            else if (_tab == Tab.Sessions)
            {
                DrawSessions(body);
            }
            else if (_tab == Tab.Friends)
            {
                DrawFriends(body);
            }
            else
            {
                DrawSaved(body);
            }
            y += BodyHeight + SectionGap;

            DrawFooter(new Rect(x, y, w, RowHeight));
            y += RowHeight + Gap;
            DrawStatus(new Rect(x, y, w, RowHeight));

            string focused = GUI.GetNameOfFocusedControl();
            _typing = focused == SearchField || focused == CodeField;
        }

        private void DrawHeader(Rect r)
        {
            const float close = 26f;
            GUI.Label(r, "<b>ROOM HOP</b>", _titleStyle);
            if (S.WindowKey.Value != KeyCode.None)
            {
                GUI.Label(new Rect(r.x, r.y, r.width - close - 8f, r.height), $"{S.WindowKey.Value} to close", _keyStyle);
            }
            if (GUI.Button(new Rect(r.xMax - close, r.y, close, r.height), "x", _buttonStyle))
            {
                _clicks.Add(Close);
            }
        }

        private void DrawTabs(Rect r)
        {
            const float tabWidth = 110f;
            for (int i = 0; i < TabNames.Length; i++)
            {
                var tab = (Tab)i;
                if (GUI.Button(new Rect(r.x + i * (tabWidth + Gap), r.y, tabWidth, r.height), TabNames[i],
                        tab == _tab ? _pickedStyle : _buttonStyle) && tab != _tab)
                {
                    _clicks.Add(() => ShowTab(tab));
                }
            }
        }

        // ---- Friends tab ----

        private void DrawFriends(Rect body)
        {
            float y = body.y;
            GUI.Label(new Rect(body.x, y, PlayersX - 4f, ColumnsHeight), "Sessions your Steam friends are in", _smallDimStyle);
            GUI.Label(new Rect(body.x + PlayersX, y, PlayersWidth, ColumnsHeight), "Players", _dimCentredStyle);
            GUI.Label(new Rect(body.x + TagsX, y, TagsRight - TagsX, ColumnsHeight), "Tags", _smallDimStyle);
            y += ColumnsHeight + Gap;

            float listHeight = FriendRowsPerPage * (FriendRowHeight + Gap);
            _listRect = new Rect(body.x, y, body.width, listHeight);
            List<FriendSession> shown = _friends.Sessions(_here, S.RefreshSeconds.Value);
            int pages = Math.Max(1, (shown.Count + FriendRowsPerPage - 1) / FriendRowsPerPage);
            _friendPage = Mathf.Clamp(_friendPage, 0, pages - 1);
            HandleWheel(pages, _friendPage, p => _friendPage = p);

            int idle = _friends.NotInSession.Count;
            if (shown.Count == 0)
            {
                string empty = !_friends.HasScanned || _friends.Waiting ? "Looking for your friends..."
                    : idle > 0 ? $"None of your friends are in a session ({idle} in the game's menus)"
                    : "None of your Steam friends are playing right now";
                GUI.Label(new Rect(body.x, y + 6f, body.width, ListRowHeight), empty, _dimStyle);
            }
            else
            {
                float rowY = y;
                foreach (FriendSession session in shown.Skip(_friendPage * FriendRowsPerPage).Take(FriendRowsPerPage))
                {
                    FriendRow(new Rect(body.x, rowY, body.width, FriendRowHeight), session);
                    rowY += FriendRowHeight + Gap;
                }
            }
            y += listHeight;

            string text = !_friends.HasScanned ? ""
                : _friends.Waiting ? "Looking for your friends..."
                : shown.Count == 0 ? ""
                : Count(shown.Count, "session") + (idle > 0 ? $", and {Count(idle, "friend")} in the game's menus" : "");
            DrawPager(new Rect(body.x, y, body.width, RowHeight), false, text, _friends.Refresh,
                _friendPage, pages, p => _friendPage = p);
            y += RowHeight + Gap + 2f;

            const string notesText = " Ask me to follow when someone I was with hops to another session";
            bool notes = GUI.Toggle(new Rect(body.x, y, body.width, TickHeight), S.FollowNotes.Value, notesText, _toggleStyle);
            if (notes != S.FollowNotes.Value)
            {
                _clicks.Add(() => S.FollowNotes.Value = notes);
            }
            y += TickHeight + Gap;

            const string tellText = " Tell players here who have Room Hop where I hop (public sessions only)";
            bool tell = GUI.Toggle(new Rect(body.x, y, body.width, TickHeight), S.TellOthers.Value, tellText, _toggleStyle);
            if (tell != S.TellOthers.Value)
            {
                _clicks.Add(() => S.TellOthers.Value = tell);
            }
        }

        private void FriendRow(Rect r, FriendSession session)
        {
            SessionInfo s = session.Info;
            Star(new Rect(r.x, r.y, StarWidth, 24f), s.Owner, s.Name);
            _canvas.Name(new Rect(r.x + StarWidth, r.y, NameWidth - StarWidth, 24f), s.StyledName, White);
            // The friends in it, by their Steam names ("‹" for "<", so nothing reads as a tag).
            _canvas.Name(new Rect(r.x + StarWidth, r.y + 23f, NameWidth - StarWidth, 19f), session.Line, Dim);
            // Nearer sessions get bars only when the session list has found this one too.
            SessionInfo listed = _search.Results.FirstOrDefault(found => found.Id == s.Id);
            RowDetails(r, s, listed != null ? listed.Band : 0);
        }

        // ---- Sessions tab ----

        private void DrawSessions(Rect body)
        {
            float y = body.y;
            DrawFilters(new Rect(body.x, y, body.width, RowHeight));
            y += RowHeight + Gap;
            if (_tagsOpen)
            {
                DrawTagFilter(new Rect(body.x, y, body.width, RowHeight));
                y += RowHeight + Gap;
            }

            GUI.Label(new Rect(body.x, y, NameWidth, ColumnsHeight), "Session", _smallDimStyle);
            GUI.Label(new Rect(body.x + PlayersX, y, PlayersWidth, ColumnsHeight), "Players", _dimCentredStyle);
            GUI.Label(new Rect(body.x + TagsX, y, TagsRight - TagsX, ColumnsHeight), "Tags", _smallDimStyle);
            y += ColumnsHeight + Gap;

            float listHeight = RowsPerPage * (ListRowHeight + Gap);
            _listRect = new Rect(body.x, y, body.width, listHeight);
            List<SessionInfo> shown = Shown();
            int pages = Math.Max(1, (shown.Count + RowsPerPage - 1) / RowsPerPage);
            _page = Mathf.Clamp(_page, 0, pages - 1);
            HandleWheel(pages, _page, p => _page = p);

            if (shown.Count == 0)
            {
                string empty = !_search.HasSearched
                    ? (_search.Failed ? "Steam didn't answer. Try Refresh." : "Looking for sessions...")
                    : _search.Results.Count == 0 ? "No public sessions right now"
                    : "No sessions match. Try fewer filters.";
                GUI.Label(new Rect(body.x, y + 6f, body.width, ListRowHeight), empty, _dimStyle);
            }
            else
            {
                float rowY = y;
                foreach (SessionInfo session in shown.Skip(_page * RowsPerPage).Take(RowsPerPage))
                {
                    SessionRow(new Rect(body.x, rowY, body.width, ListRowHeight), session);
                    rowY += ListRowHeight + Gap;
                }
            }
            y += listHeight;
            string text = _search.Searching ? "Looking for sessions..."
                : _search.Failed ? "Steam didn't answer that time"
                : !_search.HasSearched ? ""
                : $"{Count(shown.Count, "session")}, {Ago(Time.unscaledTime - _search.FinishedAt)}";
            DrawPager(new Rect(body.x, y, body.width, RowHeight), _search.Searching, text, () => _nextSearch = 0f,
                _page, pages, p => _page = p);
        }

        private void DrawFilters(Rect r)
        {
            const float searchWidth = 170f;
            const float tagsWidth = 66f;
            const float voiceWidth = 88f;
            const float sortWidth = 104f;
            const float boxHeight = 18f;
            float x = r.x;

            var field = new Rect(x, r.y, searchWidth, r.height);
            GUI.SetNextControlName(SearchField);
            string typed = GUI.TextField(field, _searchText ?? "", MaxSearchChars, _fieldStyle);
            if (typed != (_searchText ?? ""))
            {
                _searchText = typed;
                _page = 0;
            }
            if (string.IsNullOrEmpty(_searchText) && GUI.GetNameOfFocusedControl() != SearchField)
            {
                GUI.Label(field, "Search names", _hintStyle);
            }
            x += searchWidth + Gap;

            int picked = _tagFilter.Count(t => t);
            if (GUI.Button(new Rect(x, r.y, tagsWidth, r.height), picked > 0 ? $"Tags ({picked})" : "Tags",
                    _tagsOpen || picked > 0 ? _pickedStyle : _buttonStyle))
            {
                _clicks.Add(() => _tagsOpen = !_tagsOpen);
            }
            x += tagsWidth + Gap;

            if (GUI.Button(new Rect(x, r.y, voiceWidth, r.height), VoiceNames[(int)S.Voice.Value],
                    S.Voice.Value != VoiceFilter.All ? _pickedStyle : _buttonStyle))
            {
                _clicks.Add(() =>
                {
                    S.Voice.Value = (VoiceFilter)(((int)S.Voice.Value + 1) % 3);
                    _page = 0;
                });
            }
            x += voiceWidth + 10f;

            float boxY = r.y + (r.height - boxHeight) / 2f;
            const string fullText = " Hide full";
            float fullWidth = _toggleStyle.CalcSize(new GUIContent(fullText)).x;
            bool hideFull = GUI.Toggle(new Rect(x, boxY, fullWidth, boxHeight), S.HideFull.Value, fullText, _toggleStyle);
            if (hideFull != S.HideFull.Value)
            {
                _clicks.Add(() => S.HideFull.Value = hideFull);
            }
            x += fullWidth + 10f;

            const string askText = " Hide ask";
            float askWidth = _toggleStyle.CalcSize(new GUIContent(askText)).x;
            bool hideAsk = GUI.Toggle(new Rect(x, boxY, askWidth, boxHeight), S.HideAsk.Value, askText, _toggleStyle);
            if (hideAsk != S.HideAsk.Value)
            {
                _clicks.Add(() => S.HideAsk.Value = hideAsk);
            }

            if (GUI.Button(new Rect(r.xMax - sortWidth, r.y, sortWidth, r.height), SortNames[(int)S.Sort.Value], _buttonStyle))
            {
                _clicks.Add(() => S.Sort.Value = (SortOrder)(((int)S.Sort.Value + 1) % SortNames.Length));
            }
        }

        private void DrawTagFilter(Rect r)
        {
            const float clearWidth = 70f;
            int count = Game.TagNames.Length;
            float cell = (r.width - clearWidth - Gap * count) / count;
            for (int i = 0; i < count; i++)
            {
                int tag = i;
                bool on = _tagFilter[i];
                if (GUI.Button(new Rect(r.x + i * (cell + Gap), r.y, cell, r.height), Game.TagNames[i], on ? _pickedStyle : _buttonStyle))
                {
                    _clicks.Add(() =>
                    {
                        _tagFilter[tag] = !on;
                        _page = 0;
                    });
                }
            }
            if (GUI.Button(new Rect(r.xMax - clearWidth, r.y, clearWidth, r.height), "Any", _buttonStyle))
            {
                _clicks.Add(() =>
                {
                    Array.Clear(_tagFilter, 0, _tagFilter.Length);
                    _page = 0;
                });
            }
        }

        private void SessionRow(Rect r, SessionInfo s)
        {
            Star(new Rect(r.x, r.y, StarWidth, r.height), s.Owner, s.Name);
            _canvas.Name(new Rect(r.x + StarWidth, r.y, NameWidth - StarWidth, r.height), s.StyledName, White);
            RowDetails(r, s, s.Band);
        }

        // The star beside a session: gold when its host is one of your favourites (they're listed on
        // the Saved tab, wherever they open a session next). Click to star or unstar them. No star
        // for your own session, or one that doesn't say who hosts it.
        private void Star(Rect r, ulong host, string sessionName)
        {
            if (host == 0 || host == _me)
            {
                return;
            }
            Color was = GUI.color;
            GUI.color = _saved.Find(host) != null ? Gold : Faint;
            GUI.DrawTexture(new Rect(r.x + 1f, r.y + (r.height - 15f) / 2f, 16.5f, 15f), _starTexture);
            GUI.color = was;
            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                _clicks.Add(() => ToggleFavourite(host, sessionName));
            }
        }

        // A row after its name, on both lists: players, tags, voice, distance bars (band 1-3, 0 for
        // none) and the Join / Ask button.
        private void RowDetails(Rect r, SessionInfo s, int band)
        {
            GUI.Label(new Rect(r.x + PlayersX, r.y, PlayersWidth, r.height), $"{s.Members}/{s.Places}",
                s.Full ? _dimCentredStyle : _centredStyle);

            // Tags, as many as fit, then "+n".
            float cx = r.x + TagsX;
            float chipY = r.y + (r.height - ChipHeight) / 2f;
            int left = 0;
            for (int i = 0; i < s.Tags.Length; i++)
            {
                if (!s.Tags[i])
                {
                    continue;
                }
                float chipWidth = _chipTextStyle.CalcSize(new GUIContent(Game.TagNames[i])).x + 14f;
                if (left > 0 || cx + chipWidth > r.x + TagsRight - 20f)
                {
                    left++;
                    continue;
                }
                Chip(new Rect(cx, chipY, chipWidth, ChipHeight), Game.TagNames[i], TagColours[i]);
                cx += chipWidth + 4f;
            }
            if (left > 0)
            {
                GUI.Label(new Rect(cx, r.y, 24f, r.height), "+" + left, _smallDimStyle);
            }

            Color was = GUI.color;
            if (s.Voice)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.9f);
                GUI.DrawTexture(new Rect(r.x + MicX, r.y + (r.height - 18f) / 2f, 13.5f, 18f), _micTexture);
            }
            // Nearer sessions get more bars, like the game's list.
            for (int k = 0; k < 3 && band > 0; k++)
            {
                float barHeight = 6f + 4f * k;
                GUI.color = k < 4 - band ? BarOn : BarOff;
                GUI.DrawTexture(new Rect(r.x + BarsX + 6f * k, r.y + r.height / 2f + 8f - barHeight, 4f, barHeight), Texture2D.whiteTexture);
            }
            GUI.color = was;

            float buttonHeight = ListRowHeight - 2f;
            HopButton(new Rect(r.xMax - JoinWidth, r.y + (r.height - buttonHeight) / 2f, JoinWidth, buttonHeight), s);
        }

        // The button at the end of a session's row, on every tab: Join, Ask, or for a full session
        // "Tell me" (a note when there's room; "Watching" while it waits, click again to stop).
        private void HopButton(Rect button, SessionInfo s)
        {
            if (s.Id == _lobby.m_SteamID)
            {
                GUI.Label(button, "You're here", _dimCentredStyle);
                return;
            }
            if (s.Full)
            {
                bool waiting = IsWaiting(s.Id);
                if (GUI.Button(button, waiting ? "Watching" : "Tell me", waiting ? _pickedStyle : _tellStyle))
                {
                    _clicks.Add(() => ToggleWaiting(s));
                }
                return;
            }
            bool enabled = GUI.enabled;
            GUI.enabled = Hopper.Stage == HopStage.None;
            if (GUI.Button(button, s.Ask ? "Ask" : "Join", s.Ask ? _buttonStyle : _joinStyle))
            {
                _clicks.Add(() => StartHop(s));
            }
            GUI.enabled = enabled;
        }

        private void Chip(Rect rect, string text, Color colour)
        {
            Color was = GUI.backgroundColor;
            GUI.backgroundColor = colour;
            GUI.Box(rect, GUIContent.none, _chipStyle);
            GUI.backgroundColor = was;
            GUI.Label(rect, text, _chipTextStyle);
        }

        // The row under a list: Refresh (greyed out while busy), a line about the list, and the pages.
        private void DrawPager(Rect r, bool busy, string text, Action refresh, int page, int pages, Action<int> setPage)
        {
            const float refreshWidth = 80f;
            const float arrow = 34f;
            const float pageWidth = 96f;
            bool enabled = GUI.enabled;
            GUI.enabled = !busy;
            if (GUI.Button(new Rect(r.x, r.y, refreshWidth, r.height), "Refresh", _buttonStyle))
            {
                _clicks.Add(refresh);
            }
            GUI.enabled = enabled;

            float textX = r.x + refreshWidth + 10f;
            float textRight = pages > 1 ? r.xMax - 2 * arrow - pageWidth : r.xMax;
            GUI.Label(new Rect(textX, r.y, textRight - textX, r.height), text, _dimStyle);

            if (pages <= 1)
            {
                return;
            }
            float x = r.xMax - 2 * arrow - pageWidth;
            GUI.enabled = page > 0;
            if (GUI.Button(new Rect(x, r.y, arrow, r.height), "<", _buttonStyle))
            {
                _clicks.Add(() => setPage(page - 1));
            }
            GUI.enabled = enabled;
            GUI.Label(new Rect(x + arrow, r.y, pageWidth, r.height), $"Page {page + 1} of {pages}", _centredStyle);
            GUI.enabled = page < pages - 1;
            if (GUI.Button(new Rect(x + arrow + pageWidth, r.y, arrow, r.height), ">", _buttonStyle))
            {
                _clicks.Add(() => setPage(page + 1));
            }
            GUI.enabled = enabled;
        }

        // The mouse wheel over the list turns its pages (the click blocker keeps it from zooming).
        private void HandleWheel(int pages, int page, Action<int> setPage)
        {
            Event e = Event.current;
            if (e.type != EventType.ScrollWheel || !_listRect.Contains(e.mousePosition))
            {
                return;
            }
            int step = e.delta.y > 0 ? 1 : -1;
            int next = Mathf.Clamp(page + step, 0, pages - 1);
            _clicks.Add(() => setPage(next));
            e.Use();
        }

        // ---- Notes ----

        // The "hopped to ... [Follow]" notes: a small panel of its own in the stack of mod windows,
        // just under Room Hop's window.
        private void DrawNotes()
        {
            List<HopNotes.Note> notes = _notes.Shown;
            if (notes.Count == 0)
            {
                return;
            }
            const float followWidth = 76f;
            const float closeWidth = 28f;
            float height = Pad + notes.Count * NoteHeight + (notes.Count - 1) * Gap + Pad;
            Rect panel = PanelStack.Place(NotesPanelId, PanelStack.RoomHopOrder - 1, new Vector2(NotesWidth, height));
            float scale = Screen.height / 1080f;
            _notesScreenRect = new Rect(panel.x * scale, panel.y * scale, panel.width * scale, panel.height * scale);
            _notesDrawnFrame = Time.frameCount;

            _notesCanvas.Back(panel);
            float left = panel.x + Pad;
            float y = panel.y + Pad;
            bool enabled = GUI.enabled;
            foreach (HopNotes.Note note in notes)
            {
                HopNotes.Note picked = note;
                var close = new Rect(panel.xMax - Pad - closeWidth, y, closeWidth, NoteHeight);
                var follow = new Rect(close.x - Gap - followWidth, y, followWidth, NoteHeight);
                _notesCanvas.Name(new Rect(left, y, follow.x - 8f - left, NoteHeight), note.Text, White);
                if (note.Full)
                {
                    GUI.Label(follow, "Full", _dimCentredStyle);
                }
                else
                {
                    // Not while a request waits for its host or the game is moving you.
                    GUI.enabled = Hopper.Stage != HopStage.Asking && Hopper.Stage != HopStage.Joining;
                    if (GUI.Button(follow, note.Button, _joinStyle))
                    {
                        _clicks.Add(() => Follow(picked));
                    }
                    GUI.enabled = enabled;
                }
                if (GUI.Button(close, "x", _buttonStyle))
                {
                    _clicks.Add(() => _notes.Remove(picked));
                }
                y += NoteHeight + Gap;
            }
        }

        // ---- Hop? ----

        private void DrawConfirm(Rect body)
        {
            const float buttonWidth = 120f;
            float y = body.y + 6f;
            var line = new Rect(body.x, y, body.width, RowHeight);

            if (Hopper.Stage == HopStage.Checking)
            {
                string looking = string.IsNullOrEmpty(Hopper.TargetName)
                    ? "Looking up that session..."
                    : $"Looking at {Game.StyledName(Hopper.TargetName)}...";
                _canvas.Name(line, looking, White);
                if (GUI.Button(new Rect(body.xMax - buttonWidth, y + RowHeight + 8f, buttonWidth, RowHeight), "Cancel", _buttonStyle))
                {
                    _clicks.Add(Hopper.Cancel);
                }
                return;
            }

            SessionInfo target = Hopper.Target;
            if (target == null)
            {
                return;
            }
            string name = target.StyledName;
            string count = target.Members > 0 ? $"   <alpha=#A6>{target.Members}/{target.Places} players<alpha=#FF>" : "";
            _canvas.Name(line, (target.Ask ? $"Ask to join {name}?" : $"Hop to {name}?") + count, White);
            y += RowHeight + Gap;

            string hereName = _here != null ? _here.StyledName : null;
            string leave = hereName != null ? $"you'll leave {hereName}." : "you'll leave this session.";
            string second = target.Ask
                ? "Its host lets players in. If they say yes, " + leave + " You can keep playing while you wait."
                : char.ToUpperInvariant(leave[0]) + leave.Substring(1);
            _canvas.Name(new Rect(body.x, y, body.width, RowHeight), second, Dim);
            y += RowHeight + Gap;

            int others = _here != null ? Math.Max(0, _here.Members - 1) : 0;
            bool warn = _host && others > 0;
            if (warn)
            {
                string ends = hereName ?? "this session";
                _canvas.Name(new Rect(body.x, y, body.width, RowHeight),
                    $"<b>You're the host: leaving ends {ends} for the {Count(others, "other")} here.</b>", Rose);
                y += RowHeight + Gap;
            }
            if (target.Tags.Any(t => t) || target.Voice)
            {
                string tags = string.Join(", ", Game.TagNames.Where((t, i) => target.Tags[i]));
                string voice = target.Voice ? "voice chat on" : "";
                string about = string.Join(", ", new[] { tags, voice }.Where(p => p.Length > 0));
                GUI.Label(new Rect(body.x, y, body.width, RowHeight), about, _dimStyle);
                y += RowHeight + Gap;
            }

            y += 6f;
            string go = target.Ask ? (warn ? "Ask anyway" : "Ask") : (warn ? "Hop anyway" : "Hop");
            float x = body.xMax - 2 * buttonWidth - Gap;
            if (GUI.Button(new Rect(x, y, buttonWidth, RowHeight), go, warn ? _warnStyle : _joinStyle))
            {
                _clicks.Add(() =>
                {
                    StopTyping();
                    Hopper.Confirm();
                });
            }
            if (GUI.Button(new Rect(x + buttonWidth + Gap, y, buttonWidth, RowHeight), "Cancel", _buttonStyle))
            {
                _clicks.Add(Hopper.Cancel);
            }
        }

        // ---- Footer and status ----

        private void DrawFooter(Rect r)
        {
            const float fieldWidth = 160f;
            const float joinWidth = 94f;
            float fieldX = r.xMax - joinWidth - Gap - fieldWidth;
            // TextMeshPro's alpha tag has no closing tag: full alpha is set again with another one.
            string here = _here == null ? "<alpha=#A6>Not in a session<alpha=#FF>"
                : $"<alpha=#A6>You're in<alpha=#FF> {_here.StyledName}   <alpha=#A6>{_here.Members}/{_here.Places}<alpha=#FF>";
            _canvas.Name(new Rect(r.x, r.y, fieldX - r.x - 10f, r.height), here, White);

            var field = new Rect(fieldX, r.y, fieldWidth, r.height);
            GUI.SetNextControlName(CodeField);
            string typed = GUI.TextField(field, _codeText ?? "", MaxCodeChars, _fieldStyle);
            if (typed != (_codeText ?? ""))
            {
                _codeText = typed;
            }
            if (string.IsNullOrEmpty(_codeText) && GUI.GetNameOfFocusedControl() != CodeField)
            {
                GUI.Label(field, "Session code", _hintStyle);
            }
            bool enabled = GUI.enabled;
            GUI.enabled = Hopper.Stage == HopStage.None || Hopper.Stage == HopStage.Confirming;
            if (GUI.Button(new Rect(r.xMax - joinWidth, r.y, joinWidth, r.height), "Join code", _buttonStyle))
            {
                _clicks.Add(StartCode);
            }
            GUI.enabled = enabled;
        }

        private void DrawStatus(Rect r)
        {
            if (Hopper.Stage == HopStage.Asking)
            {
                const float cancelWidth = 80f;
                _canvas.Name(new Rect(r.x, r.y, r.width - cancelWidth - Gap, r.height),
                    $"Waiting for {Game.StyledName(Hopper.TargetName)}'s host to let you in...", StatusColour);
                if (GUI.Button(new Rect(r.xMax - cancelWidth, r.y, cancelWidth, r.height), "Cancel", _buttonStyle))
                {
                    _clicks.Add(Hopper.Cancel);
                }
                return;
            }
            if (_status != null && Time.unscaledTime < _statusUntil)
            {
                // Statuses can have session names in them, so they're drawn like names.
                const float undoWidth = 80f;
                FavouriteHost undo = _undoFavourite;
                _canvas.Name(undo != null ? new Rect(r.x, r.y, r.width - undoWidth - Gap, r.height) : r, _status, StatusColour);
                // A star clicked by mistake: the host may have no session to star them from again.
                if (undo != null && GUI.Button(new Rect(r.xMax - undoWidth, r.y, undoWidth, r.height), "Undo", _buttonStyle))
                {
                    _clicks.Add(() => RestoreFavourite(undo));
                }
                return;
            }
            string tip = _tab == Tab.Sessions ? "Join and Ask look at the session again, then ask you before you hop"
                : _tab == Tab.Friends ? "Friends who show as Offline or Invisible on Steam can't be seen"
                : "Hosts are saved by Steam account, so a favourite's next session shows up too";
            GUI.Label(r, tip, _dimStyle);
        }

        // Enter finishes a search or joins the code; Esc stops typing. The game doesn't see either
        // (see Patches.cs).
        private void HandleKeys()
        {
            Event e = Event.current;
            if (e.type != EventType.KeyDown || !_typing)
            {
                return;
            }
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
            {
                bool code = GUI.GetNameOfFocusedControl() == CodeField;
                _clicks.Add(code ? (Action)StartCode : StopTyping);
                e.Use();
            }
            else if (e.keyCode == KeyCode.Escape)
            {
                _clicks.Add(StopTyping);
                e.Use();
            }
        }

        // Clicking outside the window stops typing in it.
        private static void HandleClickAway(Rect panel)
        {
            Event e = Event.current;
            if (e.type == EventType.MouseDown && !panel.Contains(e.mousePosition))
            {
                GUIUtility.keyboardControl = 0;
            }
        }

        // "just now", "25 s ago", "3 min ago".
        private static string Ago(float seconds)
        {
            if (seconds < 5f)
            {
                return "just now";
            }
            return seconds < 60f ? $"{(int)seconds} s ago" : $"{(int)(seconds / 60f)} min ago";
        }

        private static string Count(int n, string thing) => n == 1 ? $"1 {thing}" : $"{n} {thing}s";

        private void MakeStyles()
        {
            _titleStyle = Label(15, White, TextAnchor.MiddleLeft);
            _titleStyle.richText = true;
            _keyStyle = Label(13, Dim, TextAnchor.MiddleRight);
            _dimStyle = Label(14, Dim, TextAnchor.MiddleLeft);
            _smallDimStyle = Label(12, Dim, TextAnchor.MiddleLeft);
            _centredStyle = Label(15, White, TextAnchor.MiddleCenter);
            _dimCentredStyle = Label(13, Dim, TextAnchor.MiddleCenter);
            _hintStyle = Label(14, new Color(1f, 1f, 1f, 0.4f), TextAnchor.MiddleLeft);
            _hintStyle.padding = new RectOffset(8, 8, 0, 0);

            _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, padding = new RectOffset(4, 4, 2, 2) };
            // The tab you're on, and filters that are on, look pressed in.
            _pickedStyle = new GUIStyle(_buttonStyle);
            _pickedStyle.normal = GUI.skin.button.onNormal;
            _pickedStyle.hover = GUI.skin.button.onHover;
            _pickedStyle.active = GUI.skin.button.onActive;
            _joinStyle = Coloured(_buttonStyle, Green);
            _warnStyle = Coloured(_buttonStyle, Rose);
            _tellStyle = Coloured(_buttonStyle, Gold);
            _goldStyle = Label(14, Gold, TextAnchor.MiddleLeft);
            _goldStyle.fontStyle = FontStyle.Bold;

            _toggleStyle = new GUIStyle(GUI.skin.toggle) { fontSize = 14, wordWrap = false };
            _fieldStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(8, 8, 4, 4),
                richText = false,
                clipping = TextClipping.Clip,
            };

            _chipTexture = Capsule();
            _chipStyle = new GUIStyle
            {
                border = new RectOffset(8, 8, 8, 8),
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
            };
            _chipStyle.normal.background = _chipTexture;
            _chipTextStyle = Label(12, White, TextAnchor.MiddleCenter);
            _micTexture = Pixels(MicPixels);
            _starTexture = Pixels(StarPixels);
            _bellTexture = Pixels(BellPixels);
        }

        private static GUIStyle Coloured(GUIStyle style, Color colour)
        {
            var coloured = new GUIStyle(style);
            coloured.normal.textColor = colour;
            coloured.hover.textColor = colour;
            coloured.active.textColor = colour;
            coloured.focused.textColor = colour;
            return coloured;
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

        // A white pill for the tag chips, tinted per tag. 17 pixels, so the 8-pixel ends leave a
        // middle column to stretch.
        private static Texture2D Capsule()
        {
            const int size = 17;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            float radius = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - radius;
                    float dy = y + 0.5f - radius;
                    float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            return texture;
        }

        // A small white picture from rows of '#' (lit) and '.' (see-through), top row first.
        private static Texture2D Pixels(string[] rows)
        {
            int height = rows.Length;
            int width = rows[0].Length;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool lit = x < rows[y].Length && rows[y][x] == '#';
                    // Textures count rows from the bottom.
                    texture.SetPixel(x, height - 1 - y, lit ? Color.white : Color.clear);
                }
            }
            texture.Apply();
            return texture;
        }
    }
}
