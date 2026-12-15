using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PassNotes
{
    // The lines in the notes box: a conversation's notes as "time name: text", the way the game's
    // chat writes a message with the time in front, or the list of people you can write to.
    //
    // Each line is a copy of the game's own chat line (TextChannelManager._textPrefab: a text with
    // a button on it). They're kept and reused, since a conversation is redrawn whenever a note's
    // state changes.
    internal sealed partial class ChatTwin
    {
        // The chat's own text colour, and the colour of its count badges.
        private const string Cream = "F5EDE1";
        private const string Coral = "E7806D";
        private const float RefreshSeconds = 0.25f;

        private enum Act
        {
            None,
            Pick,       // a row in the list of people
            Layout,     // the list's last row: move the notes into the chat box, or back out
        }

        private sealed class Line
        {
            public GameObject Go;
            public TMP_Text Text;
            public Button Button;
            public Act Act;
            public ulong Player;
            // What it shows, so a line that hasn't changed is left alone.
            public string Shown;
            public Note Note;
            public NoteState State;
            public string Name;
            public string Colour;
        }

        // A player's name, looked up at most once a second: it means searching the player list.
        private sealed class Named
        {
            public string Closed;   // every tag closed: for a tab, or a row of the list
            public string Chat;     // as the game's chat writes it in front of a message
            public string Colour;   // the colour the game's chat gives them
            public float Until;
        }

        private readonly List<Line> _lines = new List<Line>();
        private readonly Dictionary<ulong, Named> _names = new Dictionary<ulong, Named>();
        private readonly StringBuilder _text = new StringBuilder();
        private int _used;
        private bool _linesDirty = true;
        private bool _snapBottom = true;
        private float _nextLines;

        // The lines' own copy of the chat font's material (see MakeLineMaterial).
        private Material _lineMaterial;
        private bool _underlay;
        private int _materialRefresh;

        private Named Look(ulong player)
        {
            float now = Time.unscaledTime;
            if (!_names.TryGetValue(player, out Named named))
            {
                named = new Named();
                _names[player] = named;
            }
            else if (now < named.Until)
            {
                return named;
            }
            named.Until = now + 1f;
            named.Closed = Game.PlayerName(player);
            named.Chat = Game.ChatName(player);
            named.Colour = Game.ChatColour(player);
            return named;
        }

        private string NameOf(ulong player)
        {
            return Look(player).Closed;
        }

        // Every frame the lines show.
        private void StepLines()
        {
            StepUnderlay();
            if (_linesDirty || Time.unscaledTime >= _nextLines)
            {
                _linesDirty = false;
                _nextLines = Time.unscaledTime + RefreshSeconds;
                FillLines();
            }
            if (_snapBottom)
            {
                // The newest line is at the bottom, and that's where the list rests.
                _snapBottom = false;
                _scroll.StopMovement();
                _content.anchoredPosition = new Vector2(_content.anchoredPosition.x, 0f);
            }
        }

        private void FillLines()
        {
            _used = 0;
            Conversation c = Current;
            if (c != null)
            {
                FillNotes(c);
            }
            else
            {
                FillPeople();
            }
            if (_status != null)
            {
                if (Time.unscaledTime < _statusUntil)
                {
                    Put(Dim(_status));
                }
                else
                {
                    _status = null;
                }
            }
            for (int i = _used; i < _lines.Count; i++)
            {
                SetActive(_lines[i].Go, false);
            }
        }

        private void FillNotes(Conversation c)
        {
            if (c.Notes.Count == 0)
            {
                Put(Dim("Only the two of you see these notes. Nothing is saved."));
            }
            foreach (Note note in c.Notes)
            {
                PutNote(c, note);
            }
            if (!c.Here)
            {
                Put(Dim("They've left the session."));
            }
            else if (!c.HasMod)
            {
                Put(Dim("They don't have Pass Notes any more."));
            }
        }

        private void FillPeople()
        {
            IReadOnlyList<Conversation> all = _book.Conversations;
            if (all.Count == 0)
            {
                Put(Dim(!_net.InLobby ? "You're not in a session."
                    : _net.OthersHere == 0 ? "Nobody else is in this session."
                    : "Nobody else here has Pass Notes yet. Both of you need the mod."));
            }
            else
            {
                Put(Dim("Pick someone to pass a note to:"));
                foreach (Conversation c in all)
                {
                    PutPerson(c);
                }
            }
            if (CanStack)
            {
                Line row = Put($"<color=#{Cream}CC><u>{(_stacked ? "Give notes their own box" : "Put notes in the chat box")}</u></color>", clickable: true);
                row.Act = Act.Layout;
            }
        }

        // "3:45 PM Name: text", the name in the colour the game's chat gives that player.
        private void PutNote(Conversation c, Note note)
        {
            Named who = Look(note.Mine ? _net.Me : c.With);
            Line line = Next(clickable: false);
            if (line.Note == note && line.State == note.State && line.Name == who.Chat && line.Colour == who.Colour)
            {
                return;
            }
            line.Note = note;
            line.State = note.State;
            line.Name = who.Chat;
            line.Colour = who.Colour;

            _text.Length = 0;
            _text.Append("<color=#").Append(Cream).Append("99>").Append(note.Clock.ToString("t")).Append("</color> ");
            // Written as TextChannelManager.AddMessageUI writes a chat message, so a name that
            // colours its colon and its chat text (Name Designer) does the same here.
            _text.Append("<color=#").Append(who.Colour).Append("ff>").Append(who.Chat).Append(":</color> ");
            _text.Append(Raw(note.Text));
            if (note.Mine && note.State == NoteState.Failed)
            {
                _text.Append(" <color=#").Append(Coral).Append("ff>(not delivered)</color>");
            }
            line.Shown = _text.ToString();
            line.Text.text = line.Shown;
            // Your own note is pale until the other game says it arrived.
            SetLineAlpha(line, note.Mine && note.State == NoteState.Sending ? 0.6f : 1f);
        }

        private void PutPerson(Conversation c)
        {
            Named who = Look(c.With);
            _text.Length = 0;
            _text.Append("<color=#").Append(who.Colour).Append("ff>").Append(who.Closed).Append("</color>");
            if (c.Unread > 0)
            {
                _text.Append(" <color=#").Append(Coral).Append("ff>(").Append(c.Unread).Append(" new)</color>");
            }
            if (!c.Here)
            {
                _text.Append(Dim(" (left)"));
            }
            else if (!c.HasMod)
            {
                _text.Append(Dim(" (no Pass Notes)"));
            }
            Line row = Put(_text.ToString(), clickable: true);
            row.Act = Act.Pick;
            row.Player = c.With;
        }

        private Line Put(string text, bool clickable = false)
        {
            Line line = Next(clickable);
            line.Note = null;
            if (line.Shown != text)
            {
                line.Shown = text;
                line.Text.text = text;
            }
            SetLineAlpha(line, 1f);
            return line;
        }

        private static string Dim(string text)
        {
            return "<color=#" + Cream + "B0>" + text + "</color>";
        }

        // A note is shown exactly as typed: a "<" in it is a letter, never the start of a tag.
        // Inside <noparse>, TextMeshPro reads nothing as a tag but </noparse> itself.
        private static string Raw(string text)
        {
            return text.IndexOf('<') < 0 ? text : text.Replace("<", "<noparse><</noparse>");
        }

        // TextMeshPro takes the fainter of a text's own see-through and a colour tag's, so this
        // fades the whole line, whatever colours the name brings.
        private static void SetLineAlpha(Line line, float alpha)
        {
            if (!Mathf.Approximately(line.Text.alpha, alpha))
            {
                line.Text.alpha = alpha;
            }
        }

        private Line Next(bool clickable)
        {
            Line line;
            if (_used < _lines.Count)
            {
                line = _lines[_used];
            }
            else
            {
                line = NewLine();
                _lines.Add(line);
            }
            _used++;
            SetActive(line.Go, true);
            line.Act = Act.None;
            // A note isn't a button: the mouse goes through it, to the list (to scroll) or the world.
            if (line.Button != null && line.Button.enabled != clickable)
            {
                line.Button.enabled = clickable;
            }
            if (line.Text.raycastTarget != clickable)
            {
                line.Text.raycastTarget = clickable;
            }
            return line;
        }

        private Line NewLine()
        {
            TMP_Text text = Object.Instantiate(_p.LinePrefab, _content, false);
            text.name = "PassNotes Line";
            text.richText = true;
            if (_lineMaterial != null)
            {
                text.fontSharedMaterial = _lineMaterial;
            }
            var line = new Line { Go = text.gameObject, Text = text, Button = text.GetComponent<Button>() };
            if (line.Button != null)
            {
                line.Button.onClick = new Button.ButtonClickedEvent();
                line.Button.onClick.AddListener(() => OnLine(line));
            }
            return line;
        }

        private void OnLine(Line line)
        {
            switch (line.Act)
            {
                case Act.Pick:
                    Change();
                    WakeBox();
                    Pick(line.Player);
                    break;
                case Act.Layout:
                    Click();
                    SwitchLayout();
                    break;
            }
        }

        // ---- The outline under the letters ----

        // In split screen and mini mode the game puts a dark outline ("underlay") under the chat's
        // letters while the chat box's frame is away, so they read over whatever is behind the
        // window. It does that by switching a keyword on the chat font's one material, then turning
        // its lines off and on, because lines inside a scroll view's mask each use a copy of the
        // material made when they were switched on (UIManager.SetMessageFontOutline,
        // TextChannelManager.ResetTextMaterials).
        //
        // Unity shares that copy between every text with the same material and mask depth, and only
        // remakes it once nothing uses it. Note lines on the game's material would keep the old
        // copy alive through the game's off-and-on, and the chat's outline would stop changing. So
        // the note lines get a material of their own, and do the same dance by themselves.
        private void MakeLineMaterial(ChatParts p)
        {
            Material source = p.LinePrefab.fontSharedMaterial;
            if (source == null)
            {
                return;
            }
            _lineMaterial = new Material(source) { name = "PassNotes Lines" };
            _underlay = _lineMaterial.IsKeywordEnabled("UNDERLAY_ON");
        }

        private void StepUnderlay()
        {
            if (_lineMaterial == null)
            {
                return;
            }
            bool want = false;
            OverlayManager overlay = MonoSingleton<OverlayManager>.I;
            if (overlay != null && overlay.ResolutionMode != ResolutionMode.Normal)
            {
                want = !(_stacked ? _p.Ui.IsMessagePanelActivated : _boxActive);
            }
            if (want != _underlay)
            {
                _underlay = want;
                if (want)
                {
                    _lineMaterial.EnableKeyword("UNDERLAY_ON");
                }
                else
                {
                    _lineMaterial.DisableKeyword("UNDERLAY_ON");
                }
                // Now and once more next frame, as the game does.
                _materialRefresh = 2;
            }
            if (_materialRefresh > 0)
            {
                _materialRefresh--;
                _content.gameObject.SetActive(false);
                _content.gameObject.SetActive(true);
            }
        }
    }
}
