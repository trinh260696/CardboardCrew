using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Keeps a flat 2D visual facing the camera in the 3D world.</summary>
    public sealed class Billboard : MonoBehaviour
    {
        Camera _camera;

        void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            transform.rotation = _camera.transform.rotation;
        }
    }
}
