using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Green screen-wide flash for the poison smoke booster; removes itself after <see cref="Seconds"/>.</summary>
    public sealed class SmokeScreen : MonoBehaviour
    {
        public const float Seconds = 0.8f;
        static Texture2D _tex;
        float _age;

        void Update()
        {
            _age += Time.unscaledDeltaTime;
            if (_age >= Seconds) Destroy(gameObject);
        }

        void OnGUI()
        {
            if (_tex == null)
            {
                _tex = new Texture2D(1, 1);
                _tex.SetPixel(0, 0, Color.white);
                _tex.Apply();
            }
            float a = 0.55f * (1f - Mathf.Clamp01(_age / Seconds));
            var old = GUI.color;
            GUI.color = new Color(0.35f, 0.85f, 0.3f, a);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _tex);
            GUI.color = old;
        }
    }
}
