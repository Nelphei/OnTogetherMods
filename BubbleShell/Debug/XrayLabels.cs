using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BubbleShell
{
    // The little names over x-ray shapes, in the console's font. Only in the Normal window mode: in the
    // others the world is drawn into a picture, so spots in the world don't match spots on the screen.
    internal sealed class XrayLabels
    {
        private readonly RectTransform _layer;
        private readonly List<TextMeshProUGUI> _texts = new List<TextMeshProUGUI>();
        private readonly List<string> _shown = new List<string>();
        private TMP_FontAsset _font;
        private int _scale;

        public XrayLabels(Transform parent)
        {
            _layer = ShellView.NewRect("XrayLabels", parent);
            ShellView.Stretch(_layer);
            // Behind the console and the boxes.
            _layer.SetAsFirstSibling();
        }

        public void Show(ShellView view)
        {
            Camera camera = Xray.Labels.Count > 0 && Game.NormalWindow ? Camera.main : null;
            if (view.Font != _font || view.Scale != _scale)
            {
                _font = view.Font;
                _scale = view.Scale;
                foreach (TextMeshProUGUI text in _texts)
                {
                    view.StyleText(text);
                }
            }

            int used = 0;
            if (camera != null)
            {
                foreach (Xray.Label label in Xray.Labels)
                {
                    Vector3 spot = camera.WorldToScreenPoint(label.Place);
                    if (spot.z <= 0.1f)
                    {
                        continue;   // behind the camera
                    }
                    if (used == _texts.Count)
                    {
                        Make(view);
                    }
                    TextMeshProUGUI text = _texts[used];
                    if (!text.gameObject.activeSelf)
                    {
                        text.gameObject.SetActive(true);
                    }
                    if (_shown[used] != label.Rich)
                    {
                        _shown[used] = label.Rich;
                        text.text = label.Rich;
                    }
                    text.rectTransform.anchoredPosition = new Vector2(Mathf.Round(spot.x), Mathf.Round(spot.y));
                    used++;
                }
            }
            for (int i = used; i < _texts.Count; i++)
            {
                if (_texts[i].gameObject.activeSelf)
                {
                    _texts[i].gameObject.SetActive(false);
                }
            }
        }

        private void Make(ShellView view)
        {
            TextMeshProUGUI text = ShellView.NewText("XrayLabel", _layer);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = Vector2.zero;
            text.rectTransform.sizeDelta = new Vector2(400f, 100f);
            view.StyleText(text);
            _texts.Add(text);
            _shown.Add(null);
        }
    }
}
