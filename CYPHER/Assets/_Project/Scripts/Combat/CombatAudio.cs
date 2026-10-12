using System.Collections.Generic;
using UnityEngine;

namespace Cypher.Combat
{
    /// <summary>
    /// One-shot combat and movement sounds from Resources/Sfx (Kenney CC0 packs), with pitch and
    /// volume variation so repeated hits never sound machine-gunned.
    /// </summary>
    public static class CombatAudio
    {
        static readonly Dictionary<string, AudioClip[]> banks = new Dictionary<string, AudioClip[]>();
        static AudioClip[] all;

        static AudioClip[] Bank(string prefix)
        {
            if (banks.TryGetValue(prefix, out var b)) return b;
            all ??= Resources.LoadAll<AudioClip>("Sfx");
            var list = new List<AudioClip>();
            foreach (var c in all)
                if (c != null && c.name.StartsWith(prefix)) list.Add(c);
            b = list.ToArray();
            banks[prefix] = b;
            return b;
        }

        public static void Play(string prefix, Vector3 pos, float volume = 1f, float pitch = 1f, float spread = 0.08f)
        {
            var b = Bank(prefix);
            if (b.Length == 0) return;
            var go = new GameObject("Sfx_" + prefix);
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = b[Random.Range(0, b.Length)];
            src.volume = volume * Random.Range(0.85f, 1f);
            src.pitch = pitch * Random.Range(1f - spread, 1f + spread);
            src.spatialBlend = 0.75f;
            src.minDistance = 3f;
            src.maxDistance = 40f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.Play();
            Object.Destroy(go, src.clip.length / Mathf.Max(0.1f, src.pitch) + 0.1f);
        }

        public static void Whoosh(Vector3 pos, bool heavy) => Play("cloth", pos, heavy ? 0.9f : 0.6f, heavy ? 1.15f : 1.6f, 0.12f);

        public static void Impact(Vector3 pos, HitKind kind)
        {
            switch (kind)
            {
                case HitKind.Light: Play("impactPunch_medium", pos, 0.85f, 1.05f); break;
                case HitKind.Heavy: Play("impactPunch_heavy", pos, 1f, 1f); break;
                default:
                    Play("impactPunch_heavy", pos, 1f, 0.85f);
                    Play("impactSoft_heavy", pos, 0.8f, 0.8f);
                    break;
            }
        }

        public static void Block(Vector3 pos) => Play("impactMetal_light", pos, 0.8f, 1.2f);
        public static void Parry(Vector3 pos) => Play("impactMetal_heavy", pos, 1f, 1.25f);
        public static void BodyFall(Vector3 pos) => Play("impactSoft_heavy", pos, 0.9f, 0.75f);
        public static void Slam(Vector3 pos) { Play("impactPlate_heavy", pos, 1f, 0.6f); Play("impactMining", pos, 1f, 0.5f); }
        public static void Footstep(Vector3 pos, float speed01) => Play("footstep_concrete", pos, Mathf.Lerp(0.25f, 0.55f, speed01), Mathf.Lerp(0.95f, 1.1f, speed01), 0.06f);
    }
}
