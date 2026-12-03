using UnityEngine;
using Cypher.Combat;
using Cypher.Player;
using Cypher.Systems;

namespace Cypher.Weapons
{
    /// <summary>
    /// Equipped gun + hitscan fire. Fists (index 0) leave combat to KryptonCombat melee.
    /// Owned guns persist in PlayerPrefs; free pistol is always available.
    /// </summary>
    public class GunLoadout : MonoBehaviour
    {
        const string PrefOwned = "megatronus_guns_owned";
        const string PrefEquipped = "megatronus_gun_eq";

        [SerializeField] int equipped;
        float nextShot;
        readonly System.Collections.Generic.HashSet<string> owned = new System.Collections.Generic.HashSet<string>();

        public int EquippedIndex => equipped;
        public GunDef Equipped => GunCatalog.All[Mathf.Clamp(equipped, 0, GunCatalog.All.Length - 1)];
        public bool HasGunOut => equipped > 0 && Equipped.damage > 0f;

        public static GunLoadout EnsureOn(GameObject player)
        {
            var g = player.GetComponent<GunLoadout>();
            if (g == null) g = player.AddComponent<GunLoadout>();
            return g;
        }

        void Awake()
        {
            Load();
            Own("fists");
            Own("pistol_um");
            if (!Owns(Equipped.id)) equipped = GunCatalog.IndexOf("pistol_um");
        }

        public bool Owns(string id) => owned.Contains(id);

        public void Own(string id)
        {
            if (owned.Add(id)) Save();
        }

        public bool TryBuy(int index)
        {
            if (index < 0 || index >= GunCatalog.All.Length) return false;
            var def = GunCatalog.All[index];
            if (Owns(def.id)) { Equip(index); return true; }
            if (def.price <= 0)
            {
                Own(def.id);
                Equip(index);
                return true;
            }
            var wallet = EssenceWallet.Instance;
            if (wallet == null || !wallet.TrySpendBanked(def.price))
            {
                MissionManager.Instance?.ShowBanner("NOT ENOUGH ESSÊNCIA",
                    $"Need {def.price} banked. Bank at the RC after night raids.", 3f,
                    new Color(1f, 0.4f, 0.35f));
                return false;
            }
            Own(def.id);
            Equip(index);
            MissionManager.Instance?.ShowBanner("WEAPON ACQUIRED", def.name, 2.5f, def.tint);
            return true;
        }

        public void Equip(int index)
        {
            if (index < 0 || index >= GunCatalog.All.Length) return;
            if (!Owns(GunCatalog.All[index].id)) return;
            equipped = index;
            PlayerPrefs.SetInt(PrefEquipped, equipped);
            PlayerPrefs.Save();
        }

        void Update()
        {
            if (!HasGunOut || Time.timeScale < 0.01f) return;
            bool held = Input.GetMouseButton(0) || Input.GetKey(KeyCode.JoystickButton2);
            if (!held || Time.time < nextShot) return;
            Fire();
        }

        void Fire()
        {
            var def = Equipped;
            nextShot = Time.time + Mathf.Max(0.05f, def.fireInterval);

            Vector3 origin = transform.position + Vector3.up * 1.35f + transform.forward * 0.35f;
            Vector3 dir = transform.forward;
            var combat = GetComponent<KryptonCombat>();
            if (combat != null && combat.LockTarget != null && combat.LockTarget.IsAlive)
                dir = (combat.LockTarget.transform.position + Vector3.up * 1.1f - origin).normalized;
            else if (Camera.main != null)
            {
                dir = Camera.main.transform.forward;
                dir.y *= 0.35f;
                if (dir.sqrMagnitude > 0.001f) dir.Normalize();
            }

            var target = CombatTargets.Pick(origin, dir, def.range, 28f);
            Vector3 hitPoint = origin + dir * def.range;
            if (target != null)
            {
                hitPoint = target.transform.position + Vector3.up * 1.1f;
                target.ReceiveHit(new HitInfo
                {
                    damage = def.damage,
                    kind = def.kind,
                    point = hitPoint,
                    direction = CombatTargets.Flat(hitPoint - transform.position).normalized,
                    attacker = gameObject,
                    unblockable = def.tier >= GunTier.Premium
                });
                CombatFeel.SparkBurst(hitPoint, def.tint, 18);
            }
            else if (Physics.Raycast(origin, dir, out var hit, def.range, ~0, QueryTriggerInteraction.Ignore))
            {
                hitPoint = hit.point;
                var recv = hit.collider.GetComponentInParent<IHitReceiver>();
                if (recv != null && recv.IsAlive)
                {
                    recv.ReceiveHit(new HitInfo
                    {
                        damage = def.damage,
                        kind = def.kind,
                        point = hitPoint,
                        direction = CombatTargets.Flat(dir).normalized,
                        attacker = gameObject,
                        unblockable = def.tier >= GunTier.Premium
                    });
                }
                CombatFeel.SparkBurst(hitPoint, def.tint, 10);
            }

            Debug.DrawLine(origin, hitPoint, def.tint, 0.06f);
        }

        void Load()
        {
            owned.Clear();
            string raw = PlayerPrefs.GetString(PrefOwned, "fists,pistol_um");
            foreach (var p in raw.Split(','))
                if (!string.IsNullOrWhiteSpace(p)) owned.Add(p.Trim());
            equipped = PlayerPrefs.GetInt(PrefEquipped, GunCatalog.IndexOf("pistol_um"));
            equipped = Mathf.Clamp(equipped, 0, GunCatalog.All.Length - 1);
        }

        void Save()
        {
            PlayerPrefs.SetString(PrefOwned, string.Join(",", owned));
            PlayerPrefs.SetInt(PrefEquipped, equipped);
            PlayerPrefs.Save();
        }
    }
}
