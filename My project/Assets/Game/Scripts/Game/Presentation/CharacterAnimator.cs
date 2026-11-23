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
            if (!Ensure() || Mathf.Abs(velocityX) < 0.01f) return;
            _skeleton.Skeleton.ScaleX = velocityX < 0f ? -1f : 1f;
        }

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
            }
            return true;
        }
    }
}
