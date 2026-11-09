#if UNITY_EDITOR
using UnityEditor;

namespace Cypher.EditorTools
{
    /// <summary>Chapter 2 content lives in the shared scenes; this rebuilds its creatures, then the scenes.</summary>
    public static class Chapter2Setup
    {
        [MenuItem("MEGATRONUS/Rebuild Chapter 2", priority = 2)]
        public static void Rebuild()
        {
            int monsters = MonsterBuilder.BuildAll();
            CypherChapter1Setup.RebuildPlayableDemo();
            MegatronusNotify.Done($"Chapter 2 rebuilt: {monsters} creatures (Proctor, Archivist, Curator included), Library triggers and lawn arena.");
        }
    }
}
#endif
