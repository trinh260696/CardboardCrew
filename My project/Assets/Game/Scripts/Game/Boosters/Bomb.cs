using CardboardCrew.Core;
using Spine.Unity;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>
    /// A placed bomb: armed until the fuse ends, then it explodes, stuns every monster in range and removes itself.
    /// Runs on scaled time, so it stands still while the game is frozen. Never touches the player or NPCs.
    /// Works without a Spine skeleton.
    /// </summary>
    public sealed class Bomb : MonoBehaviour, IBombMarker
    {
        public const float MinLifetimeAfterBlast = 0.8f;
        public string IdleAnim = "anim_1";
        public string ExplodeAnim = "explosion";

        public bool Armed { get; private set; } = true;
        public Vector3 Position => transform.position;
        public float Radius => BoosterTuning.BombRadius;

        SkeletonAnimation _skeleton;
        float _explodeAt;
        float _destroyAt = -1f;

        void Awake()
        {
            _skeleton = GetComponentInChildren<SkeletonAnimation>();
            _explodeAt = Time.time + BoosterTuning.BombFuseSeconds;
        }

        void OnEnable() { if (!ActorRegistry.Bombs.Contains(this)) ActorRegistry.Bombs.Add(this); }
        void OnDisable() => ActorRegistry.Bombs.Remove(this);

        void Start() => Play(IdleAnim, true);

        void Update()
        {
            if (Armed)
            {
                if (Time.time >= _explodeAt) Explode();
                return;
            }
            if (Time.time >= _destroyAt) Destroy(gameObject);
        }

        void Explode()
        {
            Armed = false;
            AudioService.Play(AudioEvent.BombExplode);
            float life = Mathf.Max(MinLifetimeAfterBlast, Play(ExplodeAnim, false));
            _destroyAt = Time.time + life;
            foreach (var sight in ActorRegistry.Monsters)
            {
                var m = sight as MonsterController;
                if (m == null) continue;
                float dx = m.transform.position.x - transform.position.x, dz = m.transform.position.z - transform.position.z;
                if (Mathf.Sqrt(dx * dx + dz * dz) <= Radius) m.Stun(BoosterTuning.BombStunSeconds);
            }
        }

        float Play(string anim, bool loop)
        {
            if (_skeleton == null || string.IsNullOrEmpty(anim)) return 0f;
            _skeleton.Initialize(false);
            var data = _skeleton.Skeleton != null ? _skeleton.Skeleton.Data : null;
            var a = data != null ? data.FindAnimation(anim) : null;
            if (a == null) return 0f;
            _skeleton.AnimationState.SetAnimation(0, anim, loop);
            return Mathf.Min(a.Duration, 3f);
        }
    }
}
