using System;
using UnityEngine;
using Yawa.Core.Settings;
using Yawa.Feedback.Core;
using Object = UnityEngine.Object;

namespace Yawa.Feedback
{
    /// <summary>Kodla üretilen sesleri çalar. Birkaç kaynak sırayla kullanılır ki üst üste gelen paralar birbirini kesmesin.</summary>
    public sealed class SoundPlayer
    {
        private const int SourceCount = 8;

        private readonly AudioClip?[] clips = new AudioClip?[Enum.GetValues(typeof(SoundCue)).Length];
        private readonly AudioSource[] sources = new AudioSource[SourceCount];
        private readonly GameObject speaker;
        private int nextSource;
        private int nextToPrepare;

        public SoundPlayer()
        {
            speaker = new GameObject("Yawa Sesleri");
            Object.DontDestroyOnLoad(speaker);
            if (Object.FindAnyObjectByType<AudioListener>() == null)
            {
                speaker.AddComponent<AudioListener>();
            }

            for (int index = 0; index < sources.Length; index++)
            {
                sources[index] = speaker.AddComponent<AudioSource>();
                sources[index].playOnAwake = false;
                sources[index].spatialBlend = 0f;
            }
        }

        /// <summary>Her çağrıda en çok bir sesi üretir; açılışta tek karede hepsini üretmek ekranı takar.</summary>
        public void PrepareNext()
        {
            if (nextToPrepare < clips.Length)
            {
                GetClip((SoundCue)nextToPrepare++);
            }
        }

        public void Play(SoundCue cue, float pitch, float volume = 1f)
        {
            if (!GamePreferences.IsSoundOn)
            {
                return;
            }

            AudioSource source = sources[nextSource];
            nextSource = (nextSource + 1) % sources.Length;
            source.clip = GetClip(cue);
            source.pitch = pitch;
            source.volume = volume;
            source.Play();
        }

        public void Dispose()
        {
            Object.Destroy(speaker);
            foreach (AudioClip? clip in clips)
            {
                if (clip != null)
                {
                    Object.Destroy(clip);
                }
            }
        }

        private AudioClip GetClip(SoundCue cue)
        {
            AudioClip? clip = clips[(int)cue];
            if (clip == null)
            {
                float[] samples = SoundBank.Render(cue);
                clip = AudioClip.Create(cue.ToString(), samples.Length, 1, SoundBank.SampleRate, false);
                clip.SetData(samples, 0);
                clips[(int)cue] = clip;
            }

            return clip;
        }
    }
}
