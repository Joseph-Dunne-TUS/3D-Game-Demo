using UnityEngine;

internal static class AudioSlice
{
    internal static void Play(AudioSource source, AudioClip clip, Vector2 segment, float volume, float pitch)
    {
        if (source == null || clip == null)
            return;

        source.Stop();
        source.clip = clip;
        source.pitch = Mathf.Max(0.1f, pitch);
        source.volume = volume;
        float start = Mathf.Clamp(segment.x, 0f, Mathf.Max(0f, clip.length - 0.01f));
        float length = segment.y > 0f ? Mathf.Min(segment.y, clip.length - start) : clip.length - start;
        source.timeSamples = Mathf.Clamp(Mathf.RoundToInt(start * clip.frequency), 0, clip.samples - 1);
        double dspStart = AudioSettings.dspTime + 0.03;
        source.PlayScheduled(dspStart);
        source.SetScheduledEndTime(dspStart + length / source.pitch);
    }
}
