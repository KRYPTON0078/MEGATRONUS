using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// Runtime-generated audio: dark ambient drone loop and distant monster
    /// roars. No external audio assets needed.
    /// </summary>
    public static class ProceduralAudio
    {
        const int SampleRate = 22050;

        static AudioClip droneCache;
        static AudioClip roarCache;

        public static AudioClip Drone()
        {
            if (droneCache != null)
                return droneCache;

            const float seconds = 8f;
            int n = (int)(SampleRate * seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                // Slow LFO so the loop breathes; frequencies chosen to loop cleanly at 8s.
                float lfo = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * t / seconds);
                float s = 0f;
                s += 0.5f * Mathf.Sin(2f * Mathf.PI * 55f * t);
                s += 0.3f * Mathf.Sin(2f * Mathf.PI * 82.5f * t + 0.7f);
                s += 0.25f * Mathf.Sin(2f * Mathf.PI * 110f * t + 1.9f);
                s += 0.08f * (Mathf.PerlinNoise(t * 3.1f, 0.37f) - 0.5f) * 2f;
                data[i] = Mathf.Clamp(s * lfo * 0.35f, -1f, 1f);
            }

            droneCache = AudioClip.Create("MegatronusDrone", n, 1, SampleRate, false);
            droneCache.SetData(data, 0);
            return droneCache;
        }

        public static AudioClip Roar()
        {
            if (roarCache != null)
                return roarCache;

            const float seconds = 2.6f;
            int n = (int)(SampleRate * seconds);
            var data = new float[n];
            var rng = new System.Random(7);
            float noiseState = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / seconds;
                // Envelope: fast attack, long growl decay.
                float env = Mathf.Clamp01(u * 12f) * Mathf.Pow(1f - u, 1.6f);
                // Pitch-falling growl.
                float freq = Mathf.Lerp(170f, 55f, u);
                float growl = Mathf.Sin(2f * Mathf.PI * freq * t + 3f * Mathf.Sin(2f * Mathf.PI * 13f * t));
                // Filtered noise breath.
                noiseState = Mathf.Lerp(noiseState, (float)(rng.NextDouble() * 2.0 - 1.0), 0.25f);
                float s = (growl * 0.7f + noiseState * 0.5f) * env;
                // Soft distortion for the "throat".
                data[i] = (float)System.Math.Tanh(s * 2.2f) * 0.8f;
            }

            roarCache = AudioClip.Create("MegatronusRoar", n, 1, SampleRate, false);
            roarCache.SetData(data, 0);
            return roarCache;
        }
    }
}
