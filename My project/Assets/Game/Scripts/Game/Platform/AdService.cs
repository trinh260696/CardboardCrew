using System;
using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>
    /// Runs rewarded / midgame ads with the CrazyGames rules: UI blocked and game paused from the request until the ad
    /// finishes or errors; audio paused only once the ad really starts; reward only on finish; the listener always resumes afterwards
    /// (the player's music / sound mute lives in the save and the music volume). Match-state guards (match not over) stay in <see cref="BoosterController"/>;
    /// the "match ended during the ad keeps time frozen" rule lives here.
    /// </summary>
    public static class AdService
    {
        static bool _busy;
        static int _token;
        static float _savedTimeScale = 1f;
        static Action<bool> _finish;
        static bool _pausedAtRequest;

        public static bool Busy => _busy;

        /// <summary><paramref name="done"/>(true) only when the ad finished; false on error, adblock or when another ad is running.</summary>
        public static void ShowRewarded(Action<bool> done) => Begin(true, done);

        /// <summary><paramref name="done"/> is always called once, whatever the outcome, so the flow never hangs.</summary>
        public static void ShowMidgame(Action done) => Begin(false, _ => done?.Invoke());

        static void Begin(bool rewarded, Action<bool> finish)
        {
            if (_busy || Platform.Current.AdblockDetected)
            {
                finish?.Invoke(false);
                return;
            }
            _busy = true;
            int id = ++_token;
            _finish = finish;
            _savedTimeScale = Time.timeScale;
            _pausedAtRequest = _savedTimeScale <= 0f; // the player's pause menu: gameplay must stay stopped afterwards
            Time.timeScale = 0f;
            UiBlocker.Show();
            Platform.Gameplay.Stop();

            Action started = () => { if (id == _token) AudioListener.pause = true; };
            Action<string> error = e =>
            {
                if (id != _token) return;
                Debug.Log("Ad error: " + e);
                End(false, true);
            };
            Action finished = () => { if (id == _token) End(true, true); };
            try
            {
                if (rewarded) Platform.Current.RequestRewarded(started, error, finished);
                else Platform.Current.RequestMidgame(started, error, finished);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (id == _token) End(false, true);
            }
        }

        static bool MatchOver()
        {
            var match = MatchController.Instance;
            return match != null && match.Rules != null && match.Rules.State != MatchState.Playing;
        }

        static void End(bool success, bool resumeGameplay)
        {
            _token++; // late callbacks of this ad are ignored
            _busy = false;
            var finish = _finish;
            _finish = null;
            AudioListener.pause = false; // mute never uses the listener, so an ended ad always resumes it
            Time.timeScale = MatchOver() ? 0f : _savedTimeScale;
            UiBlocker.Hide();
            if (resumeGameplay && !_pausedAtRequest)
            {
                var match = MatchController.Instance;
                if (match != null && match.Rules != null && match.Rules.State == MatchState.Playing) Platform.Gameplay.Start();
            }
            finish?.Invoke(success);
        }

        /// <summary>Ends the running ad as failed (owner destroyed). No-op when idle.</summary>
        public static void Cancel()
        {
            if (_busy) End(false, true);
        }

        /// <summary>Platform reset / swap: the old platform will never answer, so fail the pending ad.</summary>
        internal static void OnPlatformChanged()
        {
            if (_busy) End(false, true); // gameplay restarts on the new platform when the match is still playing
        }

        public static void ResetForTests()
        {
            if (_busy) End(false, false);
            _token++;
            _busy = false;
            _finish = null;
            UiBlocker.Hide();
        }
    }
}
