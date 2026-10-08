using System.Collections.Generic;
using UnityEngine;

namespace Cypher.CharacterSystem
{
    /// <summary>
    /// The memory-managed data table for one character: an ordered list of part
    /// definitions the assembler turns into a live entity hierarchy.
    /// </summary>
    [CreateAssetMenu(menuName = "MEGATRONUS/Character Part Table", fileName = "CharacterPartTable")]
    public class CharacterPartTable : ScriptableObject
    {
        public string characterName = "Krypton";
        public List<CharacterPartDef> parts = new List<CharacterPartDef>();

        public CharacterPartDef FindBySlot(string slotId)
        {
            foreach (var p in parts)
                if (p != null && p.slotId == slotId)
                    return p;
            return null;
        }

        public int TotalMemoryHintKB()
        {
            int total = 0;
            foreach (var p in parts)
                if (p != null) total += p.memoryHintKB;
            return total;
        }
    }
}
