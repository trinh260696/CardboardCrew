using CardboardCrew.Core;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace CardboardCrew.Game
{
    /// <summary>
    /// Movement direction rebuilt from raw browser key events (see <see cref="KeyStateTracker"/>). Only active in web
    /// builds; elsewhere <see cref="Move"/> is always zero and the Input System alone drives movement.
    /// </summary>
    public static class WebKeyInput
    {
        static readonly KeyStateTracker Tracker = new KeyStateTracker();
        static int _lastFrame = -1;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void CC_Keys_Start();
        [DllImport("__Internal")] static extern string CC_Keys_Drain();
        static bool _started;
#endif

        /// <summary>Held movement keys as a vector with components in {-1, 0, 1}. Drains new browser events once per frame.</summary>
        public static Vector2 Move
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                if (!_started) { CC_Keys_Start(); _started = true; }
                if (_lastFrame != Time.frameCount)
                {
                    _lastFrame = Time.frameCount;
                    Tracker.FeedBatch(CC_Keys_Drain());
                }
#endif
                return new Vector2(Tracker.Horizontal, Tracker.Vertical);
            }
        }

        /// <summary>Per axis, keeps whichever source pushes harder, so the two sources never double up.</summary>
        public static Vector2 Combine(Vector2 a, Vector2 b) =>
            new Vector2(Mathf.Abs(a.x) >= Mathf.Abs(b.x) ? a.x : b.x, Mathf.Abs(a.y) >= Mathf.Abs(b.y) ? a.y : b.y);
    }
}
