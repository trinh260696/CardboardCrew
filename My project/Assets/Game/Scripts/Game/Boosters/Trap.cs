using System;
using Spine.Unity;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>
    /// A placed trap. Triggers only on monsters that are not stunned and are fooled by traps (tier 7 ignores them);
    /// the player and NPCs never set it off. After firing it plays its animation and removes itself.
    /// Works without a Spine skeleton (tests build traps from code).
    /// </summary>
    public sealed class Trap : MonoBehaviour, ITrapMarker
    {
        public const float MinLifetimeAfterFire = 0.8f;
        public const float SmokeSeconds = 0.6f;

        public TrapDefinition Definition;
        public Sprite ArrowSprite;
        public Sprite SmokeSprite;

        public bool Armed { get; private set; } = true;
        public Vector3 Position => transform.position;
        public event Action Fired;

        SkeletonAnimation _skeleton;
        float _destroyAt = -1f;
        Transform _smoke;
        float _smokeAge;

        void Awake() => _skeleton = GetComponentInChildren<SkeletonAnimation>();

        void OnEnable() { if (!ActorRegistry.Traps.Contains(this)) ActorRegistry.Traps.Add(this); }
        void OnDisable() => ActorRegistry.Traps.Remove(this);

        void Start()
        {
            if (Definition != null) Play(Definition.IdleAnim, true);
        }

        void Update()
        {
            if (Armed)
            {
                if (Definition != null) TryFire();
                return;
            }
            AnimateSmoke();
            if (_destroyAt >= 0f && Time.time >= _destroyAt) Destroy(gameObject);
        }

        static float Flat(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static bool Valid(MonsterController m) =>
            m != null && !m.IsStunned && m.TierData != null && m.TierData.FooledByTraps;

        void TryFire()
        {
            MonsterController nearest = null;
            float best = float.MaxValue;
            foreach (var sight in ActorRegistry.Monsters)
            {
                var m = sight as MonsterController;
                if (!Valid(m)) continue;
                float d = Flat(m.transform.position, transform.position);
                if (d <= Definition.Radius && d < best) { best = d; nearest = m; }
            }
            if (nearest == null) return;

            Armed = false;
            float life = Mathf.Max(MinLifetimeAfterFire, Play(Definition.FireAnim, false));
            _destroyAt = Time.time + life;
            Fired?.Invoke();
            if (Definition.Kind == CardboardCrew.Core.BoosterKind.TrapClamp)
            {
                AudioService.Play(AudioEvent.TrapClampClose);
                AudioService.Play(AudioEvent.TrapClampHit);
            }

            switch (Definition.Trigger)
            {
                case TrapTrigger.Area:
                    foreach (var sight in ActorRegistry.Monsters)
                    {
                        var m = sight as MonsterController;
                        if (Valid(m) && Flat(m.transform.position, transform.position) <= Definition.Radius)
                            m.Stun(Definition.StunSeconds);
                    }
                    if (Definition.SmokeEffect) StartSmoke();
                    break;
                case TrapTrigger.Ranged:
                    if (Definition.SpawnsArrow) SpawnArrow(nearest);
                    else nearest.Stun(Definition.StunSeconds);
                    break;
                default:
                    nearest.Stun(Definition.StunSeconds);
                    break;
            }
        }

        /// <summary>Plays <paramref name="anim"/> if the prefab has a skeleton that knows it; returns its duration (0 if not played).</summary>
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

        void SpawnArrow(MonsterController target)
        {
            var go = new GameObject("Arrow");
            go.transform.position = transform.position + Vector3.up * 0.6f;
            go.transform.localScale = Vector3.one * 0.8f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ArrowSprite != null ? ArrowSprite : FallbackSprite.Get();
            var arrow = go.AddComponent<ArrowProjectile>();
            arrow.Target = target;
            arrow.StunSeconds = Definition.StunSeconds;
        }

        void StartSmoke()
        {
            var go = new GameObject("GarlicSmoke");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 0.8f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SmokeSprite != null ? SmokeSprite : FallbackSprite.Get();
            sr.color = new Color(0.35f, 0.85f, 0.3f, 0.85f);
            go.AddComponent<Billboard>();
            _smoke = go.transform;
            _smokeAge = 0f;
            _smoke.localScale = Vector3.one * 0.2f;
        }

        void AnimateSmoke()
        {
            if (_smoke == null) return;
            _smokeAge += Time.deltaTime;
            float t = Mathf.Clamp01(_smokeAge / SmokeSeconds);
            _smoke.localScale = Vector3.one * Mathf.Lerp(0.2f, Definition.Radius * 2f, t);
            var sr = _smoke.GetComponent<SpriteRenderer>();
            if (sr != null) { var c = sr.color; c.a = 0.85f * (1f - t * 0.6f); sr.color = c; }
            if (t >= 1f) { Destroy(_smoke.gameObject); _smoke = null; }
        }
    }
}
