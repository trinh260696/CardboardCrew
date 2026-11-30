namespace CardboardCrew.Core
{
    /// <summary>
    /// Rebuilds the held state of the movement keys (WASD + arrows) from raw browser key events, so movement survives
    /// keyboard tools that rewrite keystrokes (Vietnamese UniKey/EVKey in Telex mode, and similar input tools).
    /// Recorded with UniKey: holding W arrives as one injected "ư" (no physical code) plus an instant fake keyup, with no
    /// repeats; a held D repeats as Backspace + injected "đ"/"d". Only the final keyup carries the real physical code.
    /// Rules: a key goes down on a real keydown (by physical code) or on an injected "ư"/"đ" (the characters a Telex tool
    /// makes from a W / D press); it goes up only on a real keyup with its physical code, or on Clear (window blur).
    /// Injected plain letters are ignored: a tool can send them on its own (e.g. when undoing a conversion), and
    /// treating them as presses could leave the player walking forever.
    /// </summary>
    public sealed class KeyStateTracker
    {
        // One slot per physical key, so releasing ArrowUp never cancels a W that is still held.
        const int W = 0, S = 1, A = 2, D = 3, ArrowUp = 4, ArrowDown = 5, ArrowLeft = 6, ArrowRight = 7;
        readonly bool[] _held = new bool[8];

        /// <summary>-1 (left), 0 or 1 (right).</summary>
        public int Horizontal => (_held[D] || _held[ArrowRight] ? 1 : 0) - (_held[A] || _held[ArrowLeft] ? 1 : 0);

        /// <summary>-1 (down), 0 or 1 (up).</summary>
        public int Vertical => (_held[W] || _held[ArrowUp] ? 1 : 0) - (_held[S] || _held[ArrowDown] ? 1 : 0);

        public bool AnyHeld
        {
            get
            {
                foreach (var h in _held) if (h) return true;
                return false;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _held.Length; i++) _held[i] = false;
        }

        /// <summary>One browser event: <paramref name="key"/> is KeyboardEvent.key, <paramref name="code"/> is KeyboardEvent.code ("" when injected).</summary>
        public void Feed(bool isDown, string key, string code)
        {
            if (!string.IsNullOrEmpty(code))
            {
                int k = FromCode(code);
                if (k >= 0) _held[k] = isDown;
                return;
            }
            // No physical code: an injected character. Fake keyups carry nothing; only "ư" / "đ" stand for a press.
            if (isDown)
            {
                int k = FromInjectedKey(key);
                if (k >= 0) _held[k] = true;
            }
        }

        /// <summary>Applies a batch from the web plugin: lines "d|key|code" (down), "u|key|code" (up), or "b" (window blur).</summary>
        public void FeedBatch(string batch)
        {
            if (string.IsNullOrEmpty(batch)) return;
            foreach (var line in batch.Split('\n'))
            {
                if (line.Length == 0) continue;
                if (line[0] == 'b') { Clear(); continue; }
                var parts = line.Split('|');
                if (parts.Length < 3) continue;
                Feed(parts[0] == "d", parts[1], parts[2]);
            }
        }

        static int FromCode(string code)
        {
            switch (code)
            {
                case "KeyW": return W;
                case "KeyS": return S;
                case "KeyA": return A;
                case "KeyD": return D;
                case "ArrowUp": return ArrowUp;
                case "ArrowDown": return ArrowDown;
                case "ArrowLeft": return ArrowLeft;
                case "ArrowRight": return ArrowRight;
                default: return -1;
            }
        }

        static int FromInjectedKey(string key)
        {
            switch (key)
            {
                case "ư": case "Ư": return W;   // Telex: W alone types "ư"
                case "đ": case "Đ": return D;   // Telex: a second D types "đ"
                default: return -1;
            }
        }
    }
}
