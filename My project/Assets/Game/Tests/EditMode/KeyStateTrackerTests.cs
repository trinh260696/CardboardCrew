using CardboardCrew.Core;
using NUnit.Framework;

namespace CardboardCrew.Tests
{
    /// <summary>
    /// Browser key events as recorded on a Windows machine with UniKey (Telex) switched on. Holding W arrives as an
    /// injected "ư" (no physical code) plus an instant fake keyup; held D repeats as Backspace + "đ"/"d" injections.
    /// Only the final keyup carries the real physical code.
    /// </summary>
    public class KeyStateTrackerTests
    {
        static void Down(KeyStateTracker t, string key, string code) => t.Feed(true, key, code);
        static void Up(KeyStateTracker t, string key, string code) => t.Feed(false, key, code);

        [Test]
        public void PlainKeys_PressAndRelease()
        {
            var t = new KeyStateTracker();
            Down(t, "a", "KeyA");
            Assert.AreEqual(-1, t.Horizontal);
            Up(t, "a", "KeyA");
            Assert.AreEqual(0, t.Horizontal);
            Down(t, "ArrowUp", "ArrowUp");
            Assert.AreEqual(1, t.Vertical);
            Up(t, "ArrowUp", "ArrowUp");
            Assert.AreEqual(0, t.Vertical);
        }

        [Test]
        public void Unikey_HeldW_StaysDownUntilRealKeyup()
        {
            var t = new KeyStateTracker();
            Down(t, "ư", "");
            Up(t, "Unidentified", "");
            Assert.AreEqual(1, t.Vertical, "fake keyup must not release W");
            Up(t, "w", "KeyW");
            Assert.AreEqual(0, t.Vertical);
        }

        [Test]
        public void Unikey_HeldD_RepeatsWithBackspaceInjections_StayDown()
        {
            var t = new KeyStateTracker();
            Down(t, "d", "KeyD");
            for (int i = 0; i < 6; i++)
            {
                Down(t, "Backspace", "Backspace"); Up(t, "Backspace", "Backspace");
                Down(t, i % 2 == 0 ? "đ" : "d", ""); Up(t, "Unidentified", "");
                Assert.AreEqual(1, t.Horizontal, $"repeat {i}");
            }
            Up(t, "d", "KeyD");
            Assert.AreEqual(0, t.Horizontal);
        }

        [Test]
        public void UppercaseAndShiftedInjections_Map()
        {
            var t = new KeyStateTracker();
            Down(t, "Ư", "");
            Down(t, "Đ", "");
            Assert.AreEqual(1, t.Vertical);
            Assert.AreEqual(1, t.Horizontal);
        }

        [Test]
        public void OppositeKeys_Cancel()
        {
            var t = new KeyStateTracker();
            Down(t, "a", "KeyA");
            Down(t, "ArrowRight", "ArrowRight");
            Assert.AreEqual(0, t.Horizontal);
        }

        [Test]
        public void Clear_ReleasesEverything()
        {
            var t = new KeyStateTracker();
            Down(t, "ư", "");
            Down(t, "s", "KeyS");
            t.Clear();
            Assert.AreEqual(0, t.Vertical);
            Assert.AreEqual(0, t.Horizontal);
        }

        [Test]
        public void UnrelatedKeys_Ignored()
        {
            var t = new KeyStateTracker();
            Down(t, "e", "KeyE");
            Down(t, "â", "");
            Down(t, "Backspace", "Backspace");
            Assert.AreEqual(0, t.Vertical);
            Assert.AreEqual(0, t.Horizontal);
        }

        [Test]
        public void InjectedPlainLetters_NeverStartMovement()
        {
            // A Telex tool can send raw letters on its own (undoing a conversion, or after the real keyup).
            var t = new KeyStateTracker();
            Down(t, "d", "KeyD");
            Up(t, "d", "KeyD");
            foreach (var k in new[] { "w", "a", "s", "d", "W", "A", "S", "D" }) Down(t, k, "");
            Assert.IsFalse(t.AnyHeld, "no key may stay held without a real keydown or ư/đ");
        }

        [Test]
        public void Unikey_DoubleTapD_SecondPressArrivesAsInjectedD()
        {
            var t = new KeyStateTracker();
            Down(t, "d", "KeyD"); Up(t, "d", "KeyD");
            Down(t, "Backspace", "Backspace"); Up(t, "Backspace", "Backspace");
            Down(t, "đ", ""); Up(t, "Unidentified", "");
            Assert.AreEqual(1, t.Horizontal, "the swallowed second press still moves");
            Up(t, "d", "KeyD");
            Assert.AreEqual(0, t.Horizontal);
        }

        [Test]
        public void ArrowAndLetter_AreSeparateKeys()
        {
            var t = new KeyStateTracker();
            Down(t, "ư", "");                   // W held under UniKey (no repeats)
            Down(t, "ArrowUp", "ArrowUp");
            Up(t, "ArrowUp", "ArrowUp");
            Assert.AreEqual(1, t.Vertical, "releasing ArrowUp must not cancel the held W");
            Up(t, "w", "KeyW");
            Assert.AreEqual(0, t.Vertical);
        }

        [Test]
        public void Combine_KeepsStrongerSourcePerAxis_NoDoubling()
        {
            var r = CardboardCrew.Game.WebKeyInput.Combine(new UnityEngine.Vector2(0f, 1f), new UnityEngine.Vector2(1f, 1f));
            Assert.AreEqual(new UnityEngine.Vector2(1f, 1f), r);
            r = CardboardCrew.Game.WebKeyInput.Combine(new UnityEngine.Vector2(-0.4f, 0f), new UnityEngine.Vector2(0f, 0f));
            Assert.AreEqual(new UnityEngine.Vector2(-0.4f, 0f), r);
        }

        [Test]
        public void ParseBatch_ReadsEncodedEvents()
        {
            var t = new KeyStateTracker();
            // jslib batch format: one event per line, "d|key|code" or "u|key|code"; "b" = window blur.
            t.FeedBatch("d|ư|\nu|Unidentified|\nd|d|KeyD\n");
            Assert.AreEqual(1, t.Vertical);
            Assert.AreEqual(1, t.Horizontal);
            t.FeedBatch("b\n");
            Assert.AreEqual(0, t.Vertical);
            Assert.AreEqual(0, t.Horizontal);
        }
    }
}
