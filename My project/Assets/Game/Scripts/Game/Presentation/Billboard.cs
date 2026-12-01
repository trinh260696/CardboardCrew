using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>
    /// Keeps a flat 2D visual facing the camera in the 3D world.
    /// Default: the plane copies the camera rotation, so it leans back by the camera pitch (fine for small props).
    /// <see cref="Upright"/>: the plane stands vertically (turned only around Y) and is stretched by 1/cos(pitch), so it
    /// looks exactly as tall on screen but never leans into a wall behind it. Characters use Upright: standing 0.5 m in
    /// front of a wall, a leaning 1.1 m sprite pushed its head ~0.9 m back into the wall, which hid it.
    /// </summary>
    public sealed class Billboard : MonoBehaviour
    {
        public bool Upright;

        Camera _camera;
        bool _stretched;

        void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            var cam = _camera.transform;
            if (!Upright)
            {
                transform.rotation = cam.rotation;
                return;
            }
            var flat = new Vector3(cam.forward.x, 0f, cam.forward.z);
            transform.rotation = flat.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(flat.normalized, Vector3.up) : Quaternion.identity;
            if (_stretched) return;
            // Once: the game camera keeps its pitch. Local height and local Y position (a centred sprite's pivot) both
            // grow, so a sprite that stood on the ground still does.
            _stretched = true;
            float k = UprightStretch(cam.up);
            var s = transform.localScale;
            transform.localScale = new Vector3(s.x, s.y * k, s.z);
            var p = transform.localPosition;
            transform.localPosition = new Vector3(p.x, p.y * k, p.z);
        }

        /// <summary>Vertical stretch that makes an upright plane look as tall as a camera-facing one: 1 / cos(camera pitch).</summary>
        public static float UprightStretch(Vector3 cameraUp)
        {
            float cos = Mathf.Clamp(Vector3.Dot(cameraUp.normalized, Vector3.up), 0.2f, 1f); // never more than 5x
            return 1f / cos;
        }
    }
}
