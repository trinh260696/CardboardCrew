using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Angled top-down camera that follows the player.</summary>
    public sealed class CameraFollow : MonoBehaviour
    {
        public Transform Target;
        public Vector3 Offset = new Vector3(0f, 9f, -7f);

        void LateUpdate()
        {
            if (Target == null) return;
            transform.position = Target.position + Offset;
            transform.LookAt(Target.position);
        }
    }
}
