using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Cypher.Story
{
    [Serializable]
    public class StoryLine
    {
        public string id;
        public string speaker;
        public string text;

        AudioClip voice;
        bool voiceLoaded;

        /// <summary>Voiced line from Resources/Voice/&lt;id&gt; (null when not generated yet).</summary>
        public AudioClip Voice
        {
            get
            {
                if (!voiceLoaded)
                {
                    voice = Resources.Load<AudioClip>("Voice/" + id);
                    voiceLoaded = true;
                }
                return voice;
            }
        }
    }

    /// <summary>
    /// Story lines from every Resources/Story/ch*.json (also the source tools/gen_voices.py voices).
    /// Sequences are id prefixes: Seq("enroll") = enroll_01, enroll_02, ...
    /// </summary>
    public static class StoryScript
    {
        [Serializable]
        class Doc
        {
            public StoryLine[] lines;
        }

        static Dictionary<string, StoryLine> byId;
        static List<StoryLine> ordered;

        static void Load()
        {
            if (byId != null)
                return;
            byId = new Dictionary<string, StoryLine>();
            ordered = new List<StoryLine>();
            var assets = Resources.LoadAll<TextAsset>("Story").OrderBy(a => a.name, StringComparer.Ordinal).ToArray();
            if (assets.Length == 0)
            {
                Debug.LogError("[MEGATRONUS] No story scripts in Resources/Story.");
                return;
            }
            foreach (var asset in assets)
            {
                var doc = JsonUtility.FromJson<Doc>(asset.text);
                foreach (var l in doc.lines ?? Array.Empty<StoryLine>())
                {
                    byId[l.id] = l;
                    ordered.Add(l);
                }
            }
        }

        /// <summary>Chapter 2+ lines are "ch2_" + the Chapter 1 id; plain ids resolve to them while that chapter is played.</summary>
        static string ChapterPrefix
        {
            get
            {
                var mm = Cypher.Systems.MissionManager.Instance;
                int ch = mm != null ? mm.Chapter : 1;
                return ch > 1 ? $"ch{ch}_" : null;
            }
        }

        public static StoryLine Get(string id)
        {
            Load();
            string p = ChapterPrefix;
            if (p != null && !id.StartsWith("ch") && byId.TryGetValue(p + id, out var chapterLine))
                return chapterLine;
            return byId.TryGetValue(id, out var l) ? l : new StoryLine { id = id, speaker = "", text = id };
        }

        public static StoryLine[] Seq(string prefix)
        {
            Load();
            string p = ChapterPrefix;
            if (p != null && !prefix.StartsWith("ch"))
            {
                var chapterSeq = ordered.Where(l => l.id.StartsWith(p + prefix + "_")).ToArray();
                if (chapterSeq.Length > 0) return chapterSeq;
            }
            return ordered.Where(l => l.id.StartsWith(prefix + "_")).ToArray();
        }

        public static StoryLine[] Lines(params string[] ids) => ids.Select(Get).ToArray();
    }
}
