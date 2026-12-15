using UnityEngine;
using UnityEngine.Audio;

namespace RogueLikeGame.UI
{
    public sealed class PrototypeSoundBank : ScriptableObject
    {
        public const int Takes = 3;
        [SerializeField] private AudioMixerGroup[] _groups = null;
        [SerializeField] private AudioClip[] _clips = null;
        public int ClipCount => _clips?.Length ?? 0;
        public AudioMixerGroup Group(int index) => _groups[index];
        public AudioClip Clip(Sound sound, int take = 0)
        {
            int index = (int)sound * Takes + take;
            return _clips != null && (uint)index < (uint)_clips.Length ? _clips[index] : null;
        }

#if UNITY_EDITOR
        public void Populate(AudioMixerGroup[] groups, AudioClip[] clips)
        {
            _groups = groups;
            _clips = clips;
        }
#endif
    }
}
