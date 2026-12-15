using KleiWidgets;
using UnityEngine;

namespace ModMenu.UI
{
    /// <summary>
    /// Keeps a scroll list's distance from the top while its content changes, so the view doesn't
    /// jump. The content's new height is only known once the game lays it out, so the position is
    /// applied again right after each layout (before the frame is drawn) for a few frames.
    /// </summary>
    internal sealed class ScrollAnchor
    {
        private const int RestoreFrames = 3;

        private readonly ScrollWidget _scroll;
        private float _offset;
        private int _framesLeft;

        public ScrollAnchor(ScrollWidget scroll)
        {
            _scroll = scroll;
            // The content widget belongs to the page, so this handler goes with it.
            scroll.ContentWidget.AddOnLayoutCompleted(_ =>
            {
                if (_framesLeft > 0)
                    Apply();
            });
        }

        private float Range => _scroll.ContentWidget.Height - _scroll.ViewPort.Height;

        /// <summary>Remembers the current distance from the top (call before changing the content).</summary>
        public void Save()
        {
            float range = Range;
            _offset = range > 0f ? range * (1f - _scroll.NormalizedPosition) : 0f;
            _framesLeft = 0;
        }

        /// <summary>Goes back to the saved distance (call after changing the content).</summary>
        public void Restore()
        {
            _framesLeft = RestoreFrames;
            Apply();
        }

        public void ToTop()
        {
            _offset = 0f;
            Restore();
        }

        /// <summary>Call once per frame.</summary>
        public void Tick()
        {
            if (_framesLeft <= 0)
                return;
            _framesLeft--;
            Apply();
        }

        private void Apply()
        {
            float range = Range;
            float offset = Mathf.Clamp(_offset, 0f, Mathf.Max(range, 0f));
            _scroll.SetVerticalNormalizedPosition(range > 0f ? 1f - offset / range : 1f);
            // The position the scroll list would set on its next update, set now.
            _scroll.ContentWidget.TopNoFitContentUpdate(-offset);
        }
    }
}
