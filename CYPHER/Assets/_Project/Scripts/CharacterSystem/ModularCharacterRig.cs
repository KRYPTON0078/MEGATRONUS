using System.Collections.Generic;
using UnityEngine;

namespace Cypher.CharacterSystem
{
    /// <summary>
    /// Lives on the character prefab. On Awake it runs the assembler over its
    /// part table (staff to the RightHand socket, techwear recipes, cyber trim),
    /// producing the final entity hierarchy at runtime. Fallback chain:
    /// modular parts -> whatever body the prefab already has -> nothing breaks.
    /// </summary>
    public class ModularCharacterRig : MonoBehaviour
    {
        [SerializeField] CharacterPartTable partTable;

        readonly List<ModularCharacterAssembler.AssembledPart> live = new();
        public IReadOnlyList<ModularCharacterAssembler.AssembledPart> LiveParts => live;
        public CharacterPartTable Table => partTable;

        public void SetTable(CharacterPartTable table) => partTable = table;

        void Awake()
        {
            if (partTable == null) return;
            live.AddRange(ModularCharacterAssembler.Assemble(gameObject, partTable));

            if (GetComponent<CharacterShaderDriver>() == null)
                gameObject.AddComponent<CharacterShaderDriver>();
        }

        /// <summary>Lazy path: equips a non-preloaded part by slot id on demand.</summary>
        public bool Equip(string slotId)
        {
            var def = partTable != null ? partTable.FindBySlot(slotId) : null;
            if (def == null) return false;

            var part = ModularCharacterAssembler.EquipPart(gameObject, def);
            if (part != null) live.Add(part);
            return part != null;
        }

        public void Unequip(string slotId)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                if (live[i].def != null && live[i].def.slotId == slotId)
                {
                    ModularCharacterAssembler.Unequip(live[i]);
                    live.RemoveAt(i);
                }
            }
        }

        void OnDestroy()
        {
            foreach (var p in live)
                ModularCharacterAssembler.Unequip(p);
            live.Clear();
        }
    }
}
