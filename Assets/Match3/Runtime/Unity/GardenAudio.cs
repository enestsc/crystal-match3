using UnityEngine;

namespace Match3Workshop.Unity
{
    // Small synthesized musical cues; no external audio assets or music licence needed.
    public sealed class GardenAudio : MonoBehaviour
    {
        private AudioSource source;
        private AudioClip[] clips;
        public bool Muted { get; set; }
        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0; source.volume = .24f;
            if (Object.FindFirstObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            clips = new[] { Tone(523.25f, .09f), Tone(659.25f, .20f), Tone(880f, .32f), Tone(1046.5f, .50f), Tone(261.63f, .26f) };
        }
        public void Play(int cue, int cascade = 1)
        {
            if (Muted || clips == null) return;
            source.pitch = 1 + Mathf.Min(5, cascade - 1) * .07f;
            source.PlayOneShot(clips[Mathf.Clamp(cue, 0, clips.Length - 1)]);
        }
        private static AudioClip Tone(float frequency, float duration)
        {
            const int rate = 22050;
            float[] samples = new float[Mathf.CeilToInt(duration * rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float envelope = Mathf.Min(1, t / .008f) * Mathf.Pow(1 - t / duration, 2);
                samples[i] = (Mathf.Sin(2 * Mathf.PI * frequency * t) + .22f * Mathf.Sin(4 * Mathf.PI * frequency * t)) * envelope * .5f;
            }
            AudioClip clip = AudioClip.Create("Garden chime", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
        private void OnDestroy()
        {
            if (clips != null) foreach (AudioClip clip in clips) if (clip != null) Destroy(clip);
        }
    }
}
