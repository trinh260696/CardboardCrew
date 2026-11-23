using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Arrow fired by the bow trap: flies at <see cref="Speed"/> m/s to its target and stuns it on arrival.</summary>
    public sealed class ArrowProjectile : MonoBehaviour
    {
        public const float DefaultSpeed = 8f;
        public const float HitDistance = 0.3f;

        public MonsterController Target;
        public float StunSeconds;
        public float Speed = DefaultSpeed;

        void Update()
        {
            if (Target == null) { Destroy(gameObject); return; }
            var to = Target.transform.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            float step = Speed * Time.deltaTime;
            if (dist <= HitDistance + step)
            {
                Target.Stun(StunSeconds);
                Destroy(gameObject);
                return;
            }
            var dir = to / dist;
            transform.position += dir * step;
            // The sprite points up; lay it flat and aim it along the flight direction.
            transform.rotation = Quaternion.LookRotation(Vector3.down, dir);
        }
    }
}
