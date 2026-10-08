using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cypher.Core;
using Cypher.Player;

namespace Cypher.Systems
{
    /// <summary>
    /// Runs the Chapter 1 night hunt: two waves of guards rising from the
    /// ground around the neon plaza, then the Grua-Fera boss, then the clue
    /// that unlocks Zhang Xian and ends Part 1.
    /// </summary>
    public class NightHuntDirector : MonoBehaviour
    {
        [SerializeField] Vector3 plazaCenter = new Vector3(0f, 0f, 20f);
        [SerializeField] int[] waveSizes = { 3, 4 };

        readonly List<TerracottaGuard> alive = new List<TerracottaGuard>();
        int wave = -1;
        int pendingSpawns;
        GruaFera boss;
        bool running;

        static Material guardMat;

        void Start()
        {
            boss = FindAnyObjectByType<GruaFera>(FindObjectsInactive.Include);

            // Prefer the globe-anchored plaza marker (exact UM) over the default local offset.
            var plazaMarker = FindAnyObjectByType<NeonPlazaMarker>();
            if (plazaMarker != null)
                plazaCenter = plazaMarker.transform.position;

            var mm = MissionManager.Instance;
            if (mm == null || mm.Step == Ch1Step.PartOneComplete)
                return; // free-roam night after the story is done

            running = true;
            mm.SetStep(Ch1Step.HuntWaves);
            mm.ShowBanner("THE SELO BLEEDS", "Something is rising near the neon plaza...", 4f, new Color(0.6f, 0.3f, 1f));
            StartCoroutine(BeginAfter(3f));
        }

        IEnumerator BeginAfter(float s)
        {
            yield return new WaitForSeconds(s);
            NextWave();
        }

        void Update()
        {
            if (!running)
                return;

            var mm = MissionManager.Instance;
            if (mm == null)
                return;

            alive.RemoveAll(g => g == null);

            switch (mm.Step)
            {
                case Ch1Step.HuntWaves:
                    mm.SetTarget(plazaCenter);
                    if (alive.Count == 0 && pendingSpawns == 0 && wave >= 0)
                    {
                        if (wave + 1 < waveSizes.Length)
                        {
                            NextWave();
                        }
                        else
                        {
                            StartBossPhase();
                        }
                    }
                    break;

                case Ch1Step.HuntBoss:
                    if (boss != null)
                        mm.SetTarget(boss.transform.position);
                    break;
            }
        }

        void NextWave()
        {
            wave++;
            var mm = MissionManager.Instance;
            mm?.ShowBanner($"WAVE {wave + 1}", "Terracotta guards are awake. Fight!", 3f, new Color(1f, 0.6f, 0.2f));

            int count = waveSizes[Mathf.Clamp(wave, 0, waveSizes.Length - 1)];
            for (int i = 0; i < count; i++)
            {
                float ang = (360f / count) * i + wave * 40f;
                Vector3 pos = plazaCenter + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * Random.Range(6f, 10f);
                StartCoroutine(SpawnGuardRising(pos));
            }
        }

        IEnumerator SpawnGuardRising(Vector3 groundPos)
        {
            pendingSpawns++;
            var g = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            g.name = "TerracottaGuard";
            g.transform.position = groundPos + Vector3.down * 2.2f + Vector3.up * 1f;
            g.GetComponent<Renderer>().sharedMaterial = GuardMaterial();

            CombatFeel.SparkBurst(groundPos, new Color(0.7f, 0.3f, 1f), 25);

            // Rise from the ground.
            float t = 0f;
            Vector3 from = g.transform.position;
            Vector3 to = groundPos + Vector3.up * 1f;
            while (t < 1f && g != null)
            {
                t += Time.deltaTime / 1.1f;
                g.transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            pendingSpawns--;
            if (g == null)
                yield break;

            var guard = g.AddComponent<TerracottaGuard>();
            g.AddComponent<TerracottaAI>();
            alive.Add(guard);
        }

        void StartBossPhase()
        {
            var mm = MissionManager.Instance;
            mm?.SetStep(Ch1Step.HuntBoss);
            mm?.ShowBanner("GRUA-FERA", "The construction titan answers the Essencia. SLAY IT.", 4.5f, new Color(1f, 0.25f, 0.15f));

            AudioSource.PlayClipAtPoint(ProceduralAudio.Roar(),
                Camera.main != null ? Camera.main.transform.position + Vector3.forward * 5f : plazaCenter, 1f);

            if (boss != null)
            {
                boss.gameObject.SetActive(true);
                boss.Activate();
                boss.Died += OnBossDied;
            }
            else
            {
                // Safety: no boss placed - skip straight to the clue.
                OnBossDied();
            }
        }

        void OnBossDied()
        {
            var mm = MissionManager.Instance;
            mm?.SetStep(Ch1Step.CluePickup);

            Vector3 pos = boss != null ? boss.transform.position : plazaCenter;
            pos.y = 0.9f;
            CluePickup.Spawn(pos);
            mm?.ShowBanner("IT DROPPED SOMETHING", "A fragment of burning verse. Pick it up.", 4f, new Color(0.4f, 1f, 0.9f));
        }

        static Material GuardMaterial()
        {
            if (guardMat != null)
                return guardMat;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            guardMat = new Material(shader);
            if (guardMat.HasProperty("_BaseColor"))
                guardMat.SetColor("_BaseColor", new Color(0.75f, 0.42f, 0.28f));
            guardMat.EnableKeyword("_EMISSION");
            if (guardMat.HasProperty("_EmissionColor"))
                guardMat.SetColor("_EmissionColor", new Color(1f, 0.4f, 0.1f) * 1.2f);
            return guardMat;
        }
    }
}
