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
    /// Chapter 1 script, loaded from Resources/Story/ch1.json (also the source tools/gen_voices.py voices).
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
            var asset = Resources.Load<TextAsset>("Story/ch1");
            if (asset == null)
            {
                Debug.LogError("[MEGATRONUS] Resources/Story/ch1.json missing.");
                return;
            }
            var doc = JsonUtility.FromJson<Doc>(asset.text);
            foreach (var l in doc.lines ?? Array.Empty<StoryLine>())
            {
                byId[l.id] = l;
                ordered.Add(l);
            }
        }

        public static StoryLine Get(string id)
        {
            Load();
            return byId.TryGetValue(id, out var l) ? l : new StoryLine { id = id, speaker = "", text = id };
        }

        public static StoryLine[] Seq(string prefix)
        {
            Load();
            return ordered.Where(l => l.id.StartsWith(prefix + "_")).ToArray();
        }

        public static StoryLine[] Lines(params string[] ids) => ids.Select(Get).ToArray();
    }
}
