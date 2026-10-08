using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Cypher.Player;

namespace Cypher.Systems
{
    /// <summary>
    /// Glowing verse fragment dropped by the boss. Picking it up unlocks
    /// Zhang Xian and ends Chapter 1 - Part 1 (returns to the RC hub).
    /// </summary>
    public class CluePickup : MonoBehaviour
    {
        bool collected;

        public static CluePickup Spawn(Vector3 pos)
        {
            var root = new GameObject("CluePickup_VerseFragment");
            root.transform.position = pos;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", new Color(0.3f, 1f, 0.9f));
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", new Color(0.2f, 1f, 0.9f) * 4f);

            // Two interlocked cubes read as a floating shard.
            for (int i = 0; i < 2; i++)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "Shard";
                cube.transform.SetParent(root.transform, false);
                cube.transform.localScale = Vector3.one * 0.45f;
                cube.transform.localRotation = Quaternion.Euler(45f, i * 45f, 45f);
                Object.Destroy(cube.GetComponent<Collider>());
                cube.GetComponent<Renderer>().sharedMaterial = mat;
            }

            var light = root.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.3f, 1f, 0.9f);
            light.range = 8f;
            light.intensity = 2.2f;

            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.6f;

            return root.AddComponent<CluePickup>();
        }

        void Update()
        {
            transform.Rotate(0f, 70f * Time.deltaTime, 0f, Space.World);
            transform.position += Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.003f);
            MissionManager.Instance?.SetTarget(transform.position);
        }

        void OnTriggerEnter(Collider other)
        {
            if (collected)
                return;
            if (other.GetComponentInParent<KryptonController>() == null)
                return;

            collected = true;
            StartCoroutine(UnlockSequence());
        }

        IEnumerator UnlockSequence()
        {
            var mm = MissionManager.Instance;
            CombatFeel.SparkBurst(transform.position, new Color(0.3f, 1f, 0.9f), 60);

            foreach (var r in GetComponentsInChildren<Renderer>())
                r.enabled = false;

            mm?.ShowBanner("ZHANG XIAN UNLOCKED",
                "\"Whoever holds the verse, holds the door.\" - She has been watching you fight. The same way she watched Daniel.",
                5f, new Color(0.8f, 0.4f, 1f));
            yield return new WaitForSeconds(5.2f);

            // Cliffhanger: a text message from an unknown number.
            mm?.ShowBanner("UNKNOWN NUMBER  --  23:47",
                "\"Library. Tomorrow night. Bring the fragment. Come alone - the Rectorate reads everything else.  - Z.X.\"",
                6f, new Color(0.95f, 0.95f, 1f));
            yield return new WaitForSeconds(6.2f);

            mm?.ShowBanner("END OF CHAPTER 1 - PART 1",
                "The Selo will bleed again tomorrow night. Essencia banked. Returning to the Residential College...",
                5f, new Color(0.3f, 1f, 1f));
            yield return new WaitForSeconds(5.2f);

            EssenceWallet.Instance?.BankAll();
            mm?.SetStep(Ch1Step.PartOneComplete);
            mm?.ClearTarget();

            if (Cypher.Core.GameState.Instance != null)
                Cypher.Core.GameState.Instance.SetPeriod(Cypher.Core.PlayPeriod.Hub);
            SceneManager.LoadScene("RC_Hub", LoadSceneMode.Single);
        }
    }
}
