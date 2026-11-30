namespace CardboardCrew.Core
{
    /// <summary>
    /// Rebuilds the held state of the movement keys (WASD + arrows) from raw browser key events, so movement survives
    /// keyboard tools that rewrite keystrokes (Vietnamese UniKey/EVKey in Telex mode, and similar input tools).
    /// Such a tool swallows the real keydown and injects a character with no physical code ("ư" for W, "đ"/"d" for
    /// held D, Backspace between repeats) followed by a fake keyup. Rules:
    /// a key goes down on a real keydown (by physical code) or on an injected character that maps to it;
    /// it goes up only on a keyup that carries its real physical code (fake keyups have no code) or on Clear (blur).
    /// </summary>
    public sealed class KeyStateTracker
    {
        const int Up = 0, Down = 1, Left = 2, Right = 3;
        readonly bool[] _held = new bool[4];

        /// <summary>-1 (left), 0 or 1 (right).</summary>
        public int Horizontal => (_held[Right] ? 1 : 0) - (_held[Left] ? 1 : 0);

        /// <summary>-1 (down), 0 or 1 (up).</summary>
        public int Vertical => (_held[Up] ? 1 : 0) - (_held[Down] ? 1 : 0);

        public bool AnyHeld => _held[Up] || _held[Down] || _held[Left] || _held[Right];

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
            // No physical code: an injected character. Only a keydown can tell us anything; fake keyups are ignored.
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
                case "KeyW": case "ArrowUp": return Up;
                case "KeyS": case "ArrowDown": return Down;
                case "KeyA": case "ArrowLeft": return Left;
                case "KeyD": case "ArrowRight": return Right;
                default: return -1;
            }
        }

        // Characters a Telex tool injects while a movement key is held. Vowel compositions such as "â" are
        // deliberately not mapped: they can come from other keys and would cause phantom movement.
        static int FromInjectedKey(string key)
        {
            switch (key)
            {
                case "w": case "W": case "ư": case "Ư": return Up;
                case "s": case "S": return Down;
                case "a": case "A": return Left;
                case "d": case "D": case "đ": case "Đ": return Right;
                default: return -1;
            }
        }
    }
}
