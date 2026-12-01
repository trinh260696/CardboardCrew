using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Spins a UI element around Z in unscaled time, so it keeps turning while the game is paused.</summary>
    public sealed class UiSpin : MonoBehaviour
    {
        public float DegreesPerSecond = 30f;

        void Update() => transform.Rotate(0f, 0f, -DegreesPerSecond * Time.unscaledDeltaTime);
    }
}
