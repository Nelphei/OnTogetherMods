using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BubbleShell
{
    // The netgraph box: ping, quality and traffic in numbers, with the last 30 seconds drawn under them.
    // Data in goes up from the middle line (teal), data out goes down (lilac), ping is the peach line.
    // Sits in the top-left corner, and below the console while that's open.
    internal sealed class NetGraph
    {
        private const int Samples = 150;
        private const float SampleSeconds = 0.2f;
        private const int PerSecond = 5;
        private const int Tall = 41;   // a middle line with 20 pixels above and below
        private const int Middle = Tall / 2;

        private static readonly Color32 Back = new Color32(9, 19, 22, 190);
        private static readonly Color32 Line = new Color32(95, 163, 158, 120);
        private static readonly Color32 In = new Color32(143, 227, 217, 255);
        private static readonly Color32 Out = new Color32(201, 184, 255, 255);
        private static readonly Color32 Ping = new Color32(255, 205, 168, 255);
        private const string OutColor = "#C9B8FF";

        public static bool On { get; private set; }

        private static readonly int[] BytesIn = new int[Samples];
        private static readonly int[] BytesOut = new int[Samples];
        private static readonly int[] PacketsIn = new int[Samples];
        private static readonly int[] PacketsOut = new int[Samples];
        private static readonly int[] Pings = new int[Samples];
        private static int _at;
        private static long _lastIn, _lastOut, _lastPacketsIn, _lastPacketsOut;
        private static float _next;
        private static float _nextQuality;
        private static int _ping = -1;
        private static float _quality = -1f;
        private static int _lines;
        private static int _version;

        public static void Set(bool on)
        {
            if (on == On)
            {
                return;
            }
            On = on;
            if (on)
            {
                Array.Clear(BytesIn, 0, Samples);
                Array.Clear(BytesOut, 0, Samples);
                Array.Clear(PacketsIn, 0, Samples);
                Array.Clear(PacketsOut, 0, Samples);
                Array.Clear(Pings, 0, Samples);
                NetWatch.StartTraffic();
                Remember();
                _next = Time.unscaledTime + SampleSeconds;
                _nextQuality = 0f;
                _version++;
            }
            else
            {
                NetWatch.StopTraffic();
            }
        }

        // Every frame.
        public static void Update()
        {
            if (!On)
            {
                return;
            }
            NetWatch.FollowTransport();
            float now = Time.unscaledTime;
            if (now >= _nextQuality)
            {
                _nextQuality = now + 0.5f;
                NetWatch.Quality(out _ping, out _quality, out _lines);
            }
            if (now < _next)
            {
                return;
            }
            // After a long freeze, carry on from now instead of catching up.
            _next = now - _next > 1f ? now + SampleSeconds : _next + SampleSeconds;
            _at = (_at + 1) % Samples;
            BytesIn[_at] = (int)(NetWatch.BytesIn - _lastIn);
            BytesOut[_at] = (int)(NetWatch.BytesOut - _lastOut);
            PacketsIn[_at] = (int)(NetWatch.PacketsIn - _lastPacketsIn);
            PacketsOut[_at] = (int)(NetWatch.PacketsOut - _lastPacketsOut);
            Pings[_at] = Math.Max(0, _ping);
            Remember();
            _version++;
        }

        private static void Remember()
        {
            _lastIn = NetWatch.BytesIn;
            _lastOut = NetWatch.BytesOut;
            _lastPacketsIn = NetWatch.PacketsIn;
            _lastPacketsOut = NetWatch.PacketsOut;
        }

        // The last second's total.
        private static int Second(int[] samples)
        {
            int total = 0;
            for (int i = 0; i < PerSecond; i++)
            {
                total += samples[(_at - i + Samples) % Samples];
            }
            return total;
        }

        // ---- On screen ----

        private readonly RectTransform _box;
        private readonly TextMeshProUGUI _text;
        private readonly RectTransform _pictureRect;
        private readonly Texture2D _picture;
        private readonly Color32[] _pixels = new Color32[Samples * Tall];
        private int _drawn = -1;

        public NetGraph(Transform parent)
        {
            _box = ShellView.NewRect("NetGraph", parent);
            _box.anchorMin = _box.anchorMax = _box.pivot = new Vector2(0f, 1f);
            var back = _box.gameObject.AddComponent<Image>();
            back.color = ShellView.BoxBack;
            back.raycastTarget = false;

            _text = ShellView.NewText("NetGraphText", _box);
            _text.alignment = TextAlignmentOptions.TopLeft;
            _text.textWrappingMode = TextWrappingModes.NoWrap;

            _picture = new Texture2D(Samples, Tall, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            _pictureRect = ShellView.NewRect("NetGraphPicture", _box);
            _pictureRect.gameObject.AddComponent<CanvasRenderer>();
            var image = _pictureRect.gameObject.AddComponent<RawImage>();
            image.texture = _picture;
            image.raycastTarget = false;
            _box.gameObject.SetActive(false);
        }

        // top: how far down from the top of the screen it starts, in pixels.
        public void Show(bool shown, float left, float top, ShellView view)
        {
            if (_box.gameObject.activeSelf != shown)
            {
                _box.gameObject.SetActive(shown);
            }
            if (!shown)
            {
                return;
            }
            float u = view.Scale;
            float line = view.LineHeight;
            float pad = 4f * u;
            _box.anchoredPosition = new Vector2(left, -top);
            _box.sizeDelta = new Vector2(Samples * u + 2f * pad, 3f * line + Tall * u + 2.5f * pad);

            RectTransform text = _text.rectTransform;
            text.anchorMin = new Vector2(0f, 1f);
            text.anchorMax = new Vector2(1f, 1f);
            text.pivot = new Vector2(0f, 1f);
            text.anchoredPosition = new Vector2(pad, -pad * 0.5f);
            text.sizeDelta = new Vector2(-2f * pad, 3f * line);

            _pictureRect.anchorMin = _pictureRect.anchorMax = _pictureRect.pivot = Vector2.zero;
            _pictureRect.anchoredPosition = new Vector2(pad, pad);
            _pictureRect.sizeDelta = new Vector2(Samples * u, Tall * u);

            if (_drawn != _version)
            {
                _drawn = _version;
                _text.text = Text();
                DrawPicture();
            }
        }

        // The box's text needs the console's font and size (see ShellView.Restyle).
        public TextMeshProUGUI TextPart => _text;

        public void Destroy()
        {
            if (_picture != null)
            {
                UnityEngine.Object.Destroy(_picture);
            }
        }

        private static string Text()
        {
            string ping;
            if (Game.IsHost)
            {
                ping = _lines == 0 ? "host, no guests" : $"worst ping {(_ping < 0 ? "?" : _ping.ToString())} ms";
            }
            else
            {
                ping = _ping < 0 ? "ping ?" : $"ping {_ping} ms";
            }
            string quality = _quality < 0f ? "" : $"  quality {Mathf.RoundToInt(_quality * 100f)}%";
            return Shell.Colored(Shell.WarnColor, ping) + Shell.Colored(Shell.TextColor, quality) + "\n" +
                   Shell.Colored(Shell.TextColor, Row("in", Second(BytesIn), Second(PacketsIn))) + "\n" +
                   Shell.Colored(OutColor, Row("out", Second(BytesOut), Second(PacketsOut)));
        }

        private static string Row(string name, int bytes, int packets) =>
            $"{name,-3} {NetTally.Size(bytes) + "/s",9} {packets,4} packets";

        private void DrawPicture()
        {
            for (int i = 0; i < _pixels.Length; i++)
            {
                _pixels[i] = Back;
            }
            for (int x = 0; x < Samples; x++)
            {
                _pixels[Middle * Samples + x] = Line;
            }
            // Both directions share a scale, so their bars can be compared. Never less than 200 bytes a
            // sample (1 KB/s), or a quiet line would look busy.
            int most = 200;
            int slowest = 100;
            for (int i = 0; i < Samples; i++)
            {
                most = Math.Max(most, Math.Max(BytesIn[i], BytesOut[i]));
                slowest = Math.Max(slowest, Pings[i]);
            }
            for (int x = 0; x < Samples; x++)
            {
                int i = (_at + 1 + x) % Samples;
                int up = Mathf.CeilToInt(BytesIn[i] * (float)Middle / most);
                int down = Mathf.CeilToInt(BytesOut[i] * (float)Middle / most);
                for (int y = 1; y <= up; y++)
                {
                    _pixels[(Middle + y) * Samples + x] = In;
                }
                for (int y = 1; y <= down; y++)
                {
                    _pixels[(Middle - y) * Samples + x] = Out;
                }
                if (Pings[i] > 0)
                {
                    int y = Mathf.Clamp(Mathf.RoundToInt(Pings[i] * (Tall - 1f) / slowest), 0, Tall - 1);
                    _pixels[y * Samples + x] = Ping;
                }
            }
            _picture.SetPixels32(_pixels);
            _picture.Apply();
        }
    }
}
