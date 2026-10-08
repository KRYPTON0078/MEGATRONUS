#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Copies Mixamo FBX files from the user's Downloads folder into
    /// Assets/_Project/Art/Characters/Krypton, then rebuilds the prefab.
    /// </summary>
    public static class MixamoImportHelper
    {
        const string DestDir = "Assets/_Project/Art/Characters/Krypton";

        [MenuItem("MEGATRONUS/Import Mixamo FBX From Downloads", priority = 20)]
        public static void ImportFromDownloads()
        {
            string downloads = Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
                "Downloads");

            if (!Directory.Exists(downloads))
            {
                EditorUtility.DisplayDialog("MEGATRONUS", "Downloads folder not found:\n" + downloads, "OK");
                return;
            }

            if (!AssetDatabase.IsValidFolder(DestDir))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Project/Art"))
                    AssetDatabase.CreateFolder("Assets/_Project", "Art");
                if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/Characters"))
                    AssetDatabase.CreateFolder("Assets/_Project/Art", "Characters");
                AssetDatabase.CreateFolder("Assets/_Project/Art/Characters", "Krypton");
            }

            var absDest = Path.GetFullPath(DestDir);
            var files = Directory.GetFiles(downloads, "*.fbx", SearchOption.TopDirectoryOnly)
                .Concat(Directory.GetFiles(downloads, "*.FBX", SearchOption.TopDirectoryOnly))
                .Distinct()
                .ToArray();

            if (files.Length == 0)
            {
                EditorUtility.DisplayDialog("MEGATRONUS",
                    "No .fbx files found in Downloads.\n\n" +
                    "1. Open https://www.mixamo.com (log in with your Adobe account)\n" +
                    "2. Download character: FBX for Unity, With Skin\n" +
                    "3. Download anims: Idle, Walking, Running, Fast Run, Punching, Hook Punch, Falling Back Death, Dodge / Roll — Without Skin, In Place\n" +
                    "4. Run this menu again.",
                    "OK");
                return;
            }

            int copied = 0;
            foreach (var src in files)
            {
                var name = Path.GetFileName(src);
                // Prefer Mixamo-looking names; still copy all FBX from Downloads top-level if few.
                var dst = Path.Combine(absDest, name);
                File.Copy(src, dst, overwrite: true);
                copied++;
            }

            AssetDatabase.Refresh();
            KryptonHumanoidBuilder.RebuildKryptonMenu();
            EditorUtility.DisplayDialog("MEGATRONUS",
                $"Imported {copied} FBX file(s) into {DestDir}.\nKrypton rebuild attempted — check Console.",
                "OK");
        }

        [MenuItem("MEGATRONUS/Open Mixamo In Browser", priority = 21)]
        public static void OpenMixamo()
        {
            Application.OpenURL("https://www.mixamo.com/#/?page=1&type=Character");
        }
    }
}
#endif
