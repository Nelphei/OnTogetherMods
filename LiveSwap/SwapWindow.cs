using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using OnTogetherMods.Shared;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LiveSwap
{
    // Watches our mods' DLLs, and shows the ones that can be swapped with a button once a new build is
    // ready. Nothing is swapped until it's clicked.
    //
    // The window is at the top of the screen instead of in the stack with the other mods' windows
    // (Shared/PanelStack.cs), because it can open by itself and shouldn't push those around. Drawn with
    // Unity's immediate-mode GUI, laid out at 1080p and scaled to the screen.
    internal sealed class SwapWindow : MonoBehaviour
    {
        private const string OurMods = "nelphei.ontogether.";

        // The mods that clean up after themselves well enough to be swapped: the last version that came
        // out before they did, or before that was checked (null for a mod that always has), and what ends
        // when they're swapped, if anything that matters does. Left out, so they wait for a restart: Outfit Slots (it has
        // to be there when the game loads your outfits) and Network Crash Fix (it changes how every
        // packet is read). Before a mod goes on this list, its OnDestroy has to undo everything but its
        // patches, and each Steam callback it makes needs a Dispose.
        private static readonly Dictionary<string, (string LastWithout, string Ends)> Swappable =
            new Dictionary<string, (string, string)>
        {
            { "nelphei.ontogether.bubbleshell", ("0.2.0", "Clears the console and its list of errors.") },
            { "nelphei.ontogether.buddyup", ("0.2.2", "You stop being buddies (and riding or walking).") },
            { "nelphei.ontogether.carddesigner", ("0.1.3", null) },
            { "nelphei.ontogether.cardtable", ("0.2.1", "You leave your Go Fish table.") },
            { "nelphei.ontogether.chatrange", ("0.2.5", null) },
            { "nelphei.ontogether.desksnap", ("0.2.6", "If you're sitting, it works again from your next sit.") },
            { "nelphei.ontogether.deskswarm", ("0.3.4", "You stop flying and leave your swarm.") },
            { "nelphei.ontogether.doomtogether", ("0.1.1", "Ends a running DOOM game. Save it first.") },
            { "nelphei.ontogether.emotesync", ("0.3.7", "Sync turns off.") },
            { "nelphei.ontogether.focusanywhere", ("0.6.2", null) },
            { "nelphei.ontogether.kittytarot", ("0.3.0", null) },
            { "nelphei.ontogether.namedesigner", ("0.3.1", null) },
            { "nelphei.ontogether.passnotes", ("0.2.0", "Forgets this session's notes.") },
            { "nelphei.ontogether.photomode", ("0.4.5", "Photo mode turns off.") },
            { "nelphei.ontogether.quickhide", ("0.1.1", null) },
            { "nelphei.ontogether.roomhop", ("0.1.2", null) },
            { "nelphei.ontogether.sessionmanager", ("0.1.3", "Forgets who was here and left.") },
            { "nelphei.ontogether.soapbox", ("0.1.1", "A running cart starts over.") },
            { "nelphei.ontogether.songplayer", ("0.2.6", "A playing song stops.") },
            { "nelphei.ontogether.teleportspots", ("0.2.5", null) },
            { "nelphei.ontogether.traceoverlay", ("0.2.5", null) },
        };

        private const float LookEvery = 1f;

        private const int WorldScene = 2;
        private const float Width = 400f;
        private const float Top = 20f;
        private const float Pad = 10f;
        private const float HeaderHeight = 24f;
        private const float RowHeight = 28f;
        private const float ButtonWidth = 90f;
        private const float AllButtonWidth = 110f;
        private const float Gap = 6f;

        private static SwapWindow _instance;

        // Read by the patches. True while the mouse is over the window, so clicks don't reach the world.
        internal static bool IsMouseOver { get; private set; }

        private static Settings S => Plugin.Settings;

        private readonly List<WatchedMod> _mods = new List<WatchedMod>();
        private float _lookAt;
        private bool _open;
        private bool _iconClicked;
        private WatchedMod _swapClicked;
        private bool _allClicked;
        private bool _swappingAll;

        // Where the window was last drawn, in screen pixels from the top-left.
        private Rect _screenRect;
        private int _drawnFrame = -100;
        private ClickBlocker _blocker;

        private GUIStyle _boxStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _nameStyle;
        private GUIStyle _detailStyle;
        private GUIStyle _statusStyle;
        private GUIStyle _swappedStyle;
        private GUIStyle _problemStyle;
        private GUIStyle _buttonStyle;

        private void Awake()
        {
            _instance = this;
            _blocker = new ClickBlocker(PanelStack.CanvasPrefix + "LiveSwap ClickBlocker");
        }

        // By now BepInEx has started every mod, so the DLLs on disk are the ones that are running.
        private void Start()
        {
            foreach (PluginInfo info in Chainloader.PluginInfos.Values.OrderBy(p => p.Metadata.Name, StringComparer.Ordinal))
            {
                string guid = info.Metadata.GUID;
                if (guid.StartsWith(OurMods, StringComparison.Ordinal) && !string.IsNullOrEmpty(info.Location))
                {
                    bool swappable = Swappable.TryGetValue(guid, out (string LastWithout, string Ends) known);
                    _mods.Add(new WatchedMod(info, swappable, known.LastWithout, known.Ends));
                }
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                IsMouseOver = false;
            }
            _blocker?.Destroy();
        }

        private void Update()
        {
            try
            {
                if (_iconClicked)
                {
                    _iconClicked = false;
                    _open = !_open;
                }
                if (_swapClicked != null)
                {
                    WatchedMod mod = _swapClicked;
                    _swapClicked = null;
                    StartCoroutine(Swapper.Run(mod));
                }
                if (_allClicked)
                {
                    _allClicked = false;
                    StartCoroutine(SwapAll());
                }
                if (Time.unscaledTime >= _lookAt)
                {
                    _lookAt = Time.unscaledTime + LookEvery;
                    foreach (WatchedMod mod in _mods)
                    {
                        if (mod.Look())
                        {
                            Plugin.Log.LogInfo($"{mod.Name}: a new build ({mod.Ready.Info.Metadata.Version}) is ready to swap in.");
                            _open |= S.OpenOnNewBuild.Value;
                        }
                    }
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

        // One after the other, so each has its icon row and console commands to itself.
        private IEnumerator SwapAll()
        {
            _swappingAll = true;
            foreach (WatchedMod mod in _mods.Where(m => m.Ready != null).ToList())
            {
                yield return Swapper.Run(mod);
            }
            _swappingAll = false;
        }

        private void OnGUI()
        {
            // First, so it lines up with the other mods' icons. Only shows in a world.
            if (S.ShowIcon.Value)
            {
                bool ready = _mods.Any(m => m.Ready != null);
                IconBar.State state = _open ? IconBar.State.Open : ready ? IconBar.State.On : IconBar.State.Plain;
                if (IconBar.Draw("LiveSwap", IconBar.LiveSwapOrder, Icon.Pixels, state, Plugin.PluginName, KeyCode.None,
                        ready ? "A new version is ready" : null) == IconBar.Click.Left)
                {
                    _iconClicked = true;   // acted on in Update
                }
            }

            // Hidden while Photo Mode takes a photo, and while the game's eye button hides the UI.
            if (!_open || PanelStack.Hidden || SceneManager.GetActiveScene().buildIndex != WorldScene)
            {
                return;
            }
            if (_boxStyle == null)
            {
                MakeStyles();
            }

            Matrix4x4 previous = PanelStack.Begin(out float screenWidth);
            try
            {
                DrawWindow(screenWidth);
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

        private void DrawWindow(float screenWidth)
        {
            const float Inner = Width - 2 * Pad;
            // Only the mods something is going on with: the rest are fine.
            List<WatchedMod> rows = _mods.Where(m => m.Ready != null || m.Reading || m.Swapping || m.Problem != null).ToList();
            var notes = rows.Select(Note).ToList();
            List<(string, GUIStyle)> below = Below(rows.Count);

            float height = Pad + HeaderHeight + Pad;
            foreach ((string text, GUIStyle style) in notes)
            {
                height += Gap + RowHeight + (text != null ? style.CalcHeight(new GUIContent(text), Inner) : 0f);
            }
            foreach ((string text, GUIStyle style) in below)
            {
                height += Gap + style.CalcHeight(new GUIContent(text), Inner);
            }

            var panel = new Rect((screenWidth - Width) / 2f, Top, Width, height);
            float scale = Screen.height / 1080f;
            _screenRect = new Rect(panel.x * scale, panel.y * scale, panel.width * scale, panel.height * scale);
            _drawnFrame = Time.frameCount;

            GUI.Box(panel, GUIContent.none, _boxStyle);
            float x = panel.x + Pad;
            float y = panel.y + Pad;

            GUI.Label(new Rect(x, y, Inner, HeaderHeight), "LIVE SWAP", _titleStyle);
            if (GUI.Button(new Rect(x + Inner - 28f, y, 28f, HeaderHeight), "X", _buttonStyle))
            {
                _iconClicked = true;   // closes it, in Update
            }
            if (!_swappingAll && rows.Count(m => m.Ready != null && !m.Swapping) > 1 &&
                GUI.Button(new Rect(x + Inner - 28f - Gap - AllButtonWidth, y, AllButtonWidth, HeaderHeight), "Swap all in", _buttonStyle))
            {
                _allClicked = true;
            }
            y += HeaderHeight;

            for (int i = 0; i < rows.Count; i++)
            {
                y += Gap;
                WatchedMod mod = rows[i];
                string name = mod.Ready != null
                    ? $"{mod.Name} {mod.Ready.Info.Metadata.Version}, from {mod.ReadyWritten:HH:mm:ss}"
                    : $"{mod.Name} {mod.Version}";
                GUI.Label(new Rect(x, y, Inner - ButtonWidth - Gap, RowHeight), name, _nameStyle);
                var right = new Rect(x + Inner - ButtonWidth, y, ButtonWidth, RowHeight);
                string status = mod.Swapping ? "Swapping..." : mod.Reading ? "Checking..." : mod.Ready != null && _swappingAll ? "Next..." : null;
                if (status != null)
                {
                    GUI.Label(right, status, _statusStyle);
                }
                else if (mod.Ready != null && GUI.Button(right, "Swap in", _buttonStyle))
                {
                    _swapClicked = mod;   // acted on in Update
                }
                y += RowHeight;

                (string text, GUIStyle style) = notes[i];
                if (text != null)
                {
                    float textHeight = style.CalcHeight(new GUIContent(text), Inner);
                    GUI.Label(new Rect(x, y, Inner, textHeight), text, style);
                    y += textHeight;
                }
            }
            foreach ((string text, GUIStyle style) in below)
            {
                y += Gap;
                float textHeight = style.CalcHeight(new GUIContent(text), Inner);
                GUI.Label(new Rect(x, y, Inner, textHeight), text, style);
                y += textHeight;
            }
        }

        // The line under a mod's row, or null.
        private (string, GUIStyle) Note(WatchedMod mod)
        {
            if (mod.Ready != null || mod.Swapping)
            {
                return (mod.Ends, _detailStyle);
            }
            const int Most = 300;
            return (mod.Problem != null && mod.Problem.Length > Most ? mod.Problem.Substring(0, Most) + "..." : mod.Problem, _problemStyle);
        }

        // The lines under the rows: the mods that were swapped, the ones with a new build on disk that
        // starts with the game's next start, and how many are being watched.
        private List<(string, GUIStyle)> Below(int rows)
        {
            var lines = new List<(string, GUIStyle)>();
            List<string> swapped = _mods.Where(m => m.Swaps > 0).OrderByDescending(m => m.SwappedAt)
                .Select(m => $"{m.Name} {m.SwappedAt:HH:mm:ss}" + (m.Swaps > 1 ? $" ({m.Swaps} times)" : "")).ToList();
            if (swapped.Count > 0)
            {
                lines.Add(("Swapped in: " + string.Join(", ", swapped), _swappedStyle));
            }
            List<string> restart = _mods.Where(m => m.WaitsForRestart && !m.TooOld).Select(m => m.Name).ToList();
            if (restart.Count > 0)
            {
                lines.Add(("New after a restart: " + string.Join(", ", restart), _detailStyle));
            }
            List<string> tooOld = _mods.Where(m => m.WaitsForRestart && m.TooOld).Select(m => $"{m.Name} {m.Version}").ToList();
            if (tooOld.Count > 0)
            {
                lines.Add(("Restart the game for these, the running version is too old to swap: " + string.Join(", ", tooOld), _detailStyle));
            }
            if (rows == 0)
            {
                int watched = _mods.Count(m => m.CanSwap);
                lines.Add((watched == 0 ? "No mod that can be swapped is running." : $"Nothing to swap in. Watching {Mods(watched)}.", _detailStyle));
                int old = _mods.Count(m => m.TooOld && !m.WaitsForRestart);
                if (old > 0)
                {
                    lines.Add(($"{Mods(old)} can be swapped after the next update.", _detailStyle));
                }
            }
            return lines;
        }

        private static string Mods(int count) => count == 1 ? "1 mod" : $"{count} mods";

        private void MakeStyles()
        {
            var dim = new Color(1f, 1f, 1f, 0.65f);
            _boxStyle = PanelStack.MakeStyle(TextAnchor.UpperLeft);
            _titleStyle = Label(15, Color.white, TextAnchor.MiddleLeft);
            _titleStyle.fontStyle = FontStyle.Bold;
            _nameStyle = Label(15, Color.white, TextAnchor.MiddleLeft);
            _detailStyle = Label(14, dim, TextAnchor.UpperLeft);
            _statusStyle = Label(14, dim, TextAnchor.MiddleCenter);
            _swappedStyle = Label(14, new Color32(0x7C, 0xD9, 0x92, 0xFF), TextAnchor.UpperLeft);
            _problemStyle = Label(14, new Color32(0xFF, 0xB0, 0x80, 0xFF), TextAnchor.UpperLeft);
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                padding = new RectOffset(6, 6, 2, 2),
            };
        }

        private static GUIStyle Label(int size, Color color, TextAnchor alignment)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                alignment = alignment,
                richText = false,
                wordWrap = true,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
            };
            style.normal.textColor = color;
            return style;
        }
    }
}
