using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cypher.Combat;
using Cypher.Core;
using Cypher.Player;
using Cypher.Story;

namespace Cypher.Systems
{
    /// <summary>
    /// Chapter 1 night: three encounters at the fountain plaza, each framed by Zhang Xian on comms.
    ///  1. The Withdrawn - Hollowed students claw out of the paving (the lanyard reveal).
    ///  2. The older ones - a Brute and a Maw join the swarm.
    ///  3. The flood - then GRUA-FERA, Warden of the Selo, rises. Phase 2 calls reinforcements, phase 3 enrages.
    /// The Warden drops Daniel's page (CluePickup ends the chapter).
    /// </summary>
    public class NightHuntDirector : MonoBehaviour
    {
        [SerializeField] Vector3 plazaCenter = new Vector3(0f, 0f, 20f);

        readonly List<MonsterBrain> alive = new List<MonsterBrain>();
        readonly List<TerracottaGuard> fallbackAlive = new List<TerracottaGuard>();
        MonsterBrain warden;
        Transform player;
        Vector3 lastDeath;
        bool running;

        void Start()
        {
            var plazaMarker = FindAnyObjectByType<NeonPlazaMarker>();
            if (plazaMarker != null)
                plazaCenter = plazaMarker.transform.position;

            var mm = MissionManager.Instance;
            if (mm == null || mm.Step == Ch1Step.PartOneComplete)
                return; // free-roam night after the story is done

            running = true;
            mm.SetStep(Ch1Step.HuntWaves);
            if (mm.Chapter == 2)
            {
                MoveToLibraryLawn();
                StartCoroutine(RunChapter2());
            }
            else
            {
                StartCoroutine(Run());
            }
        }

        // ------------------------------------------------------------------ chapter 2: the Library lawn

        // Lawn east of the Library (E2) relative to the E22 fountain plaza: 153 m north, 232 m east.
        static readonly Vector3 LawnFromPlaza = new Vector3(232f, 0f, 153f);

        void MoveToLibraryLawn()
        {
            var marker = GameObject.Find("Ch2_LibraryLawn");
            plazaCenter = marker != null ? marker.transform.position : plazaCenter + LawnFromPlaza;
            plazaCenter = Ground(plazaCenter);
            if (!FindPlayer()) return;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.position = Ground(plazaCenter + new Vector3(-10f, 0f, -12f)) + Vector3.up * 0.2f;
            player.rotation = Quaternion.LookRotation(CombatTargets.Flat(plazaCenter - player.position).normalized + Vector3.forward * 1e-4f);
            if (cc != null) cc.enabled = true;
        }

        IEnumerator RunChapter2()
        {
            var mm = MissionManager.Instance;
            yield return new WaitForSeconds(1.2f);
            yield return Say("night");

            // ---------------------------------------------------------------- encounter 1: shields
            mm?.ShowBanner("BOUND PROCTORS", "Shields up front. Make them swing, then get behind.", 3.5f, new Color(1f, 0.8f, 0.3f));
            yield return new WaitForSeconds(1.2f);
            yield return SpawnGroup(new[] { "Proctor", "Swarmer", "SwarmerB", "Proctor" }, 0.8f);
            yield return WaitCleared();
            yield return LastKillBeat();
            yield return Say("wave1_done");

            // ---------------------------------------------------------------- encounter 2: throwers
            StartCoroutine(Say("wave2_start"));
            mm?.ShowBanner("ARCHIVISTS", "Burning pages. Close in or break line of sight.", 3.5f, new Color(1f, 0.55f, 0.2f));
            yield return SpawnGroup(new[] { "Archivist", "Archivist", "Swarmer", "SwarmerB" }, 0.8f);
            yield return WaitClearedOrTimeout(12f, 1);
            yield return SpawnGroup(new[] { "Archivist", "Leaper", "Swarmer" }, 0.8f);
            yield return WaitCleared();
            yield return LastKillBeat();
            yield return Say("wave2_done");

            // ---------------------------------------------------------------- encounter 3: everything, then the Curator
            StartCoroutine(Say("wave3_start"));
            mm?.ShowBanner("THE STACKS EMPTY", "Throwers first. Then turn the shields.", 3f, new Color(0.3f, 1f, 1f));
            yield return SpawnGroup(new[] { "Proctor", "Archivist", "Brute", "Archivist", "SwarmerB", "Leaper" }, 0.7f);
            yield return WaitClearedOrTimeout(22f, 2);

            yield return Say("boss_01");
            mm?.SetStep(Ch1Step.HuntBoss);
            mm?.ShowBanner("THE CURATOR", "Keeper of Volume Zero", 4.5f, new Color(1f, 0.75f, 0.25f));
            AudioSource.PlayClipAtPoint(ProceduralAudio.Roar(), plazaCenter, 1f);
            string bossKind = Resources.Load<GameObject>("Monsters/Curator") != null ? "Curator" : "Warden";
            warden = Spawn(bossKind, plazaCenter + Vector3.forward * 4f, 2.8f);
            CombatFeel.Instance?.Shake(0.6f);
            if (warden != null)
            {
                warden.PhaseChanged += OnWardenPhase;
                warden.Died += OnWardenDied;
                StartCoroutine(Say("boss_02"));
            }
            else
            {
                Debug.LogWarning("[MEGATRONUS] Curator prefab missing - skipping to Volume Zero.");
                OnWardenDied(null);
            }
        }

        void Update()
        {
            if (!running) return;
            var mm = MissionManager.Instance;
            if (mm == null) return;
            alive.RemoveAll(m => m == null || !m.IsAlive);
            fallbackAlive.RemoveAll(g => g == null);
            if (mm.Step == Ch1Step.HuntWaves) mm.SetTarget(plazaCenter);
            else if (mm.Step == Ch1Step.HuntBoss && warden != null) mm.SetTarget(warden.transform.position);
        }

        int Alive => alive.Count + fallbackAlive.Count;

        IEnumerator Run()
        {
            var mm = MissionManager.Instance;
            yield return new WaitForSeconds(1.2f);
            yield return Say("night");

            // Let Krypton walk into the plaza before it erupts.
            float waitUntil = Time.time + 25f;
            while (Time.time < waitUntil && DistanceToPlaza() > 16f)
                yield return null;

            // ---------------------------------------------------------------- encounter 1
            mm?.ShowBanner("THE WITHDRAWN", "They used to be students.", 3.5f, new Color(0.85f, 0.3f, 1f));
            yield return new WaitForSeconds(1.2f);
            yield return SpawnGroup(new[] { "Swarmer", "SwarmerB", "Swarmer", "SwarmerB" }, 0.7f);
            yield return WaitCleared();
            yield return LastKillBeat();
            DropLanyard(lastDeath);
            yield return Say("wave1_done");

            // ---------------------------------------------------------------- encounter 2
            StartCoroutine(Say("wave2_start"));
            mm?.ShowBanner("THE OLDER ONES", "Dodge the wind-up. Punish the recovery.", 3.5f, new Color(1f, 0.5f, 0.15f));
            yield return SpawnGroup(new[] { "Brute", "Swarmer", "SwarmerB" }, 0.9f);
            yield return WaitClearedOrTimeout(9f, 1);
            yield return SpawnGroup(new[] { "Leaper", "Swarmer" }, 0.8f);
            yield return WaitCleared();
            yield return LastKillBeat();
            yield return Say("wave2_done");

            // ---------------------------------------------------------------- encounter 3 + Warden
            StartCoroutine(Say("wave3_start"));
            mm?.ShowBanner("THE FLOOD", "Keep moving. Keep kicking.", 3f, new Color(0.3f, 1f, 1f));
            yield return SpawnGroup(new[] { "Swarmer", "SwarmerB", "Leaper", "Swarmer", "SwarmerB" }, 0.6f);
            yield return WaitClearedOrTimeout(18f, 2);

            yield return Say("boss_01");
            mm?.SetStep(Ch1Step.HuntBoss);
            mm?.ShowBanner("GRUA-FERA", "Warden of the Selo", 4.5f, new Color(1f, 0.25f, 0.6f));
            AudioSource.PlayClipAtPoint(ProceduralAudio.Roar(), plazaCenter, 1f);
            warden = Spawn("Warden", plazaCenter + Vector3.forward * 4f, 2.6f);
            CombatFeel.Instance?.Shake(0.6f);
            if (warden != null)
            {
                warden.PhaseChanged += OnWardenPhase;
                warden.Died += OnWardenDied;
                StartCoroutine(Say("boss_02"));
            }
            else
            {
                Debug.LogWarning("[MEGATRONUS] Warden prefab missing - skipping to the page.");
                OnWardenDied(null);
            }
        }

        void OnWardenPhase(int phase)
        {
            bool ch2 = MissionManager.Instance != null && MissionManager.Instance.Chapter == 2;
            if (phase == 2)
            {
                StartCoroutine(Say("boss_phase2"));
                if (ch2) MissionManager.Instance.ShowBanner("SHIELD DOWN", "It's throwing pages now. Keep moving.", 3f, new Color(1f, 0.75f, 0.25f));
                StartCoroutine(SpawnGroup(ch2 ? new[] { "Archivist", "Swarmer", "Archivist" } : new[] { "Swarmer", "SwarmerB", "Leaper" }, 0.5f));
            }
            else if (phase == 3)
            {
                StartCoroutine(Say("boss_phase3"));
                NightRain.Instance?.SetStorm(1.7f);
                StartCoroutine(SpawnGroup(ch2 ? new[] { "Proctor", "SwarmerB", "Leaper" } : new[] { "SwarmerB", "Swarmer" }, 0.5f));
            }
        }

        void OnWardenDied(MonsterBrain m)
        {
            StartCoroutine(Aftermath(m != null ? m.transform.position : plazaCenter));
        }

        IEnumerator Aftermath(Vector3 at)
        {
            var mm = MissionManager.Instance;
            CombatFeel.Instance?.SlowMo(0.2f, 2.2f);
            CombatFeel.Instance?.Shake(0.8f);
            CombatFeel.SparkBurst(at + Vector3.up * 2f, new Color(1f, 0.4f, 0.9f), 120);
            // The seal settles: every remaining creature collapses, the rain falls the right way again.
            foreach (var m in alive.ToArray())
                if (m != null && m.IsAlive)
                    m.ReceiveHit(new HitInfo { damage = 9999f, kind = HitKind.Knockdown, point = m.transform.position + Vector3.up, direction = (m.transform.position - at).normalized });
            NightRain.Instance?.SetUpward(false);
            NightRain.Instance?.SetStorm(0.6f);
            yield return new WaitForSecondsRealtime(2.4f);
            mm?.SetStep(Ch1Step.CluePickup);
            Vector3 pos = Ground(at) + Vector3.up * 0.9f;
            CluePickup.Spawn(pos);
            if (mm != null && mm.Chapter == 2)
                mm.ShowBanner("VOLUME ZERO", "The book Daniel never returned.", 4f, new Color(1f, 0.85f, 0.4f));
            else
                mm?.ShowBanner("IT DROPPED SOMETHING", "A page, still warm.", 4f, new Color(0.4f, 1f, 0.9f));
            yield return Say("boss_dead");
        }

        // ------------------------------------------------------------------ spawning

        IEnumerator SpawnGroup(string[] kinds, float stagger)
        {
            for (int i = 0; i < kinds.Length; i++)
            {
                float ang = Random.Range(0f, 360f);
                if (player != null || FindPlayer())
                {
                    // Prefer the arc in front of Krypton so the rise reads on camera.
                    Vector3 fwd = player.forward;
                    ang = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg + Random.Range(-70f, 70f);
                }
                Vector3 origin = player != null ? Vector3.Lerp(plazaCenter, player.position, 0.5f) : plazaCenter;
                Vector3 pos = origin + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * Random.Range(6f, 10f);
                Spawn(kinds[i], pos, 1.1f);
                yield return new WaitForSeconds(stagger);
            }
        }

        MonsterBrain Spawn(string kind, Vector3 near, float riseSeconds)
        {
            Vector3 pos = Ground(near);
            CombatFeel.SparkBurst(pos + Vector3.up * 0.2f, new Color(0.7f, 0.3f, 1f), 30);
            var prefab = Resources.Load<GameObject>("Monsters/" + kind);
            if (prefab == null)
            {
                SpawnFallbackGuard(pos);
                return null;
            }
            var look = FindPlayer() ? Quaternion.LookRotation(CombatTargets.Flat(player.position - pos).normalized + Vector3.forward * 1e-4f) : Quaternion.identity;
            var go = Instantiate(prefab, pos, look);
            var brain = go.GetComponent<MonsterBrain>();
            if (brain == null) return null;
            brain.Died += m => lastDeath = m.transform.position;
            brain.Rise(riseSeconds);
            alive.Add(brain);
            return brain;
        }

        void SpawnFallbackGuard(Vector3 pos)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            g.name = "TerracottaGuard";
            g.transform.position = pos + Vector3.up;
            fallbackAlive.Add(g.AddComponent<TerracottaGuard>());
            g.AddComponent<TerracottaAI>();
        }

        IEnumerator WaitCleared()
        {
            yield return new WaitForSeconds(1.5f);
            while (Alive > 0) yield return null;
        }

        IEnumerator WaitClearedOrTimeout(float seconds, int remaining)
        {
            float until = Time.time + seconds;
            yield return new WaitForSeconds(1.5f);
            while (Alive > remaining && Time.time < until) yield return null;
        }

        IEnumerator LastKillBeat()
        {
            CombatFeel.Instance?.SlowMo(0.3f, 0.9f);
            yield return new WaitForSecondsRealtime(1.1f);
        }

        IEnumerator Say(string id)
        {
            bool done = false;
            DialogueDirector.Say(id, () => done = true, phoneCall: true);
            float guard = Time.unscaledTime + 60f;
            while (!done && Time.unscaledTime < guard) yield return null;
        }

        bool FindPlayer()
        {
            if (player != null) return true;
            var k = FindAnyObjectByType<KryptonController>();
            if (k != null) player = k.transform;
            return player != null;
        }

        float DistanceToPlaza()
        {
            if (!FindPlayer()) return 0f;
            return CombatTargets.Flat(player.position - plazaCenter).magnitude;
        }

        Vector3 Ground(Vector3 p)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 60f, Vector3.down, 140f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 result = new Vector3(p.x, FindPlayer() ? player.position.y : p.y, p.z);
            foreach (var h in hits)
            {
                if (h.collider.GetComponentInParent<KryptonController>() != null) continue;
                if (h.collider.GetComponentInParent<MonsterBrain>() != null) continue;
                if (h.distance < best) { best = h.distance; result = h.point; }
            }
            return result;
        }

        static Material lanyardMat;

        void DropLanyard(Vector3 at)
        {
            var card = GameObject.CreatePrimitive(PrimitiveType.Cube);
            card.name = "Lanyard_Withdrawn2019";
            Object.Destroy(card.GetComponent<Collider>());
            card.transform.position = Ground(at) + Vector3.up * 0.03f;
            card.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            card.transform.localScale = new Vector3(0.09f, 0.13f, 0.006f);
            if (lanyardMat == null)
            {
                lanyardMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                lanyardMat.SetColor("_BaseColor", new Color(0.1f, 0.6f, 0.5f));
                lanyardMat.EnableKeyword("_EMISSION");
                lanyardMat.SetColor("_EmissionColor", new Color(0.2f, 1f, 0.8f) * 2f);
            }
            card.GetComponent<Renderer>().sharedMaterial = lanyardMat;
            var l = card.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.3f, 1f, 0.85f);
            l.range = 2f;
            l.intensity = 1.5f;
        }
    }
}
