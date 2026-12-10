using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OutfitSlots
{
    // With more slots than rows that fit, the outfit screen's style list shows some rows at a time
    // and the mouse wheel moves through the rest, whole rows at a go. The rows that aren't showing
    // are switched off and the game's own layout group stacks the ones that are, so the list looks
    // as it does with 9 slots. Done this way because the rows can't be cut off by a mask (their
    // pictures and text have masking switched off in the scene), and nothing can be dragged (the
    // game closes the list whenever the mouse button is let go).
    //
    // Sits on the list's panel, which is only switched on while the list is open.
    internal sealed class StyleListScroll : MonoBehaviour
    {
        private const float RowsPerNotch = 3f;

        // The bar down the right edge, in the list's units: the names end 11 from the edge.
        private const float BarWidth = 6f;
        private const float BarInset = 4f;
        private const float BarEnds = 20f;   // clear of the rounded corners
        private static readonly Color BarColor = new Color(0.42f, 0.30f, 0.32f);   // the list's text colour

        private List<GameObject> _rows;
        private RectTransform _panel;
        private RectTransform _list;
        private RectTransform _thumb;
        private int _shown;
        private int _first = -1;

        // Wheel turns not yet used, in rows.
        private float _wheel;

        public static StyleListScroll Add(GameObject panel, RectTransform list, List<GameObject> rows, int shown)
        {
            var scroll = panel.AddComponent<StyleListScroll>();
            scroll._rows = rows;
            scroll._panel = panel.transform as RectTransform;
            scroll._list = list;
            scroll._shown = shown;
            scroll.MakeBar();
            scroll.SetFirst(0);
            return scroll;
        }

        // Moves the list so this slot's row is showing: near the middle, if it wasn't showing.
        public void Show(int slot)
        {
            if (slot < _first || slot >= _first + _shown)
            {
                SetFirst(slot - _shown / 2);
            }
        }

        private void Update()
        {
            float turned = Input.mouseScrollDelta.y;
            if (Mathf.Abs(turned) < 0.0001f)
            {
                return;
            }
            if (_panel == null || !RectTransformUtility.RectangleContainsScreenPoint(_panel, Input.mousePosition, CanvasCamera()))
            {
                _wheel = 0f;
                return;
            }
            // Wheel up goes towards slot 1. Small turns (touchpads) add up to whole rows.
            _wheel -= turned * RowsPerNotch;
            int rows = (int)_wheel;
            if (rows != 0)
            {
                _wheel -= rows;
                SetFirst(_first + rows);
            }
        }

        private void OnDisable()
        {
            _wheel = 0f;
        }

        private Camera CanvasCamera()
        {
            Canvas canvas = _panel.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                return null;
            }
            canvas = canvas.rootCanvas;
            return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }

        private void SetFirst(int first)
        {
            first = Mathf.Clamp(first, 0, Mathf.Max(0, _rows.Count - _shown));
            if (first == _first)
            {
                return;
            }
            _first = first;
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i] != null)
                {
                    _rows[i].SetActive(i >= first && i < first + _shown);
                }
            }
            if (_thumb != null)
            {
                // As far down the bar as the rows showing are down the list.
                float count = _rows.Count;
                _thumb.anchorMin = new Vector2(0f, 1f - (first + _shown) / count);
                _thumb.anchorMax = new Vector2(1f, 1f - first / count);
                _thumb.offsetMin = Vector2.zero;
                _thumb.offsetMax = Vector2.zero;
            }
            if (_list != null)
            {
                LayoutRebuilder.MarkLayoutForRebuild(_list);
            }
        }

        // ---- The bar ----

        // A thin bar that shows where you are in the list. It only shows: it takes no clicks.
        private void MakeBar()
        {
            if (_panel == null)
            {
                return;
            }
            RectTransform track = MakePart("OutfitSlots Scroll Track", _panel, 0.18f);
            track.anchorMin = new Vector2(1f, 0f);
            track.anchorMax = new Vector2(1f, 1f);
            track.pivot = new Vector2(1f, 0.5f);
            track.anchoredPosition = new Vector2(-BarInset, 0f);
            track.sizeDelta = new Vector2(BarWidth, -2f * BarEnds);
            _thumb = MakePart("OutfitSlots Scroll Thumb", track, 0.7f);
        }

        private static RectTransform MakePart(string name, RectTransform parent, float alpha)
        {
            var part = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            part.layer = parent.gameObject.layer;
            var rect = (RectTransform)part.transform;
            rect.SetParent(parent, false);
            Image image = part.GetComponent<Image>();
            image.color = new Color(BarColor.r, BarColor.g, BarColor.b, alpha);
            image.raycastTarget = false;
            return rect;
        }
    }
}
