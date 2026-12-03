using System.Collections.Generic;
using CardboardCrew.Core;
using Spine.Unity;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Plays game states on a Spine skeleton through an <see cref="AnimationProfile"/>.</summary>
    [RequireComponent(typeof(SkeletonAnimation))]
    public sealed class CharacterAnimator : MonoBehaviour
    {
        public AnimationProfile Profile;

        SkeletonAnimation _skeleton;
        HashSet<string> _available;
        IReadOnlyDictionary<AnimKey, string[]> _map;
        string _current;

        public void Play(AnimKey key, bool loop)
        {
            if (!Ensure()) return;
            var name = AnimationResolver.Resolve(key, _map, _available);
            if (name == null || name == _current) return;
            _current = name;
            _skeleton.AnimationState.SetAnimation(0, name, loop);
        }

        /// <summary>True when the skeleton has an animation listed for <paramref name="key"/> itself (no fallback).</summary>
        public bool Has(AnimKey key) => Ensure() && AnimationResolver.ResolveExact(key, _map, _available) != null;

        public float DurationOf(AnimKey key)
        {
            if (!Ensure()) return 0f;
            var name = AnimationResolver.Resolve(key, _map, _available);
            var anim = name == null ? null : _skeleton.Skeleton.Data.FindAnimation(name);
            return anim != null ? anim.Duration : 0f;
        }

        /// <summary>Faces left when moving left, right when moving right; keeps the last facing when still.</summary>
        public void SetFacing(float velocityX)
        {
            if (!Ensure()) return;
            _skeleton.Skeleton.ScaleX = FacingScaleX(velocityX, ArtFacesOpposite, _skeleton.Skeleton.ScaleX);
        }

        bool ArtFacesOpposite => Profile != null && Profile.ArtFacesOpposite;

        /// <summary>
        /// Skeleton ScaleX for a horizontal velocity. Player/NPC art is mirrored when moving left; art drawn facing the
        /// other way (enemies) is mirrored when moving right. Below 0.01 m/s the current facing is kept.
        /// </summary>
        public static float FacingScaleX(float velocityX, bool artFacesOpposite, float current)
        {
            if (Mathf.Abs(velocityX) < 0.01f) return current;
            float towardMovement = velocityX < 0f ? -1f : 1f;
            return artFacesOpposite ? -towardMovement : towardMovement;
        }

        /// <summary>Facing before the first move: the same screen direction for every character (as if it had moved right).</summary>
        public static float RestingScaleX(bool artFacesOpposite) => artFacesOpposite ? -1f : 1f;

        bool Ensure()
        {
            if (_skeleton == null) _skeleton = GetComponent<SkeletonAnimation>();
            if (_skeleton == null || _skeleton.skeletonDataAsset == null) return false;
            if (!_skeleton.valid) _skeleton.Initialize(false);
            if (_skeleton.Skeleton == null) return false;
            if (_available == null)
            {
                _available = new HashSet<string>();
                foreach (var a in _skeleton.Skeleton.Data.Animations) _available.Add(a.Name);
                _map = Profile != null ? Profile.ToMap() : AnimationResolver.DefaultCandidates;
                _skeleton.Skeleton.ScaleX = RestingScaleX(ArtFacesOpposite);
            }
            return true;
        }
    }
}
