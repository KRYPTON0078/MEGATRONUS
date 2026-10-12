using System.Collections.Generic;
using UnityEngine;

namespace Cypher.Combat
{
    /// <summary>Measured strike timings per Animator state, baked by the editor from the clips themselves.</summary>
    public class ClipTimingTable : ScriptableObject
    {
        [System.Serializable]
        public struct Entry
        {
            public string state;
            public float length;
            /// <summary>Seconds into the clip where the striking limb reaches furthest.</summary>
            public float hit;
            public HumanBodyBones limb;
            /// <summary>Horizontal reach of that limb from the hips at the hit frame (metres, character scale).</summary>
            public float reach;
        }

        public List<Entry> entries = new List<Entry>();

        public bool TryGet(string state, out Entry e)
        {
            foreach (var x in entries)
                if (x.state == state) { e = x; return true; }
            e = default;
            return false;
        }
    }
}
