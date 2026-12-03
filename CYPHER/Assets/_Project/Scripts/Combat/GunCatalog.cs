using UnityEngine;
using Cypher.Combat;

namespace Cypher.Weapons
{
    public enum GunTier { Free, Street, Premium, Legend }

    [System.Serializable]
    public struct GunDef
    {
        public string id;
        public string name;
        public string blurb;
        public int price;          // 0 = free starter
        public float damage;
        public float range;
        public float fireInterval;
        public HitKind kind;
        public GunTier tier;
        public Color tint;
    }

    public static class GunCatalog
    {
        public static readonly GunDef[] All =
        {
            new GunDef
            {
                id = "fists", name = "Fists", blurb = "Melee only.",
                price = 0, damage = 0f, range = 0f, fireInterval = 0f,
                kind = HitKind.Light, tier = GunTier.Free,
                tint = new Color(0.7f, 0.7f, 0.7f)
            },
            new GunDef
            {
                id = "pistol_um", name = "UM Service Pistol", blurb = "Free campus issue. Weak but reliable.",
                price = 0, damage = 18f, range = 28f, fireInterval = 0.28f,
                kind = HitKind.Light, tier = GunTier.Free,
                tint = new Color(0.45f, 0.5f, 0.55f)
            },
            new GunDef
            {
                id = "smg_night", name = "Nightfeed SMG", blurb = "Spray the plaza. Cheap heat.",
                price = 40, damage = 12f, range = 22f, fireInterval = 0.09f,
                kind = HitKind.Light, tier = GunTier.Street,
                tint = new Color(0.3f, 0.85f, 1f)
            },
            new GunDef
            {
                id = "shot_selo", name = "Selo Scattergun", blurb = "Close-range knockdown.",
                price = 90, damage = 42f, range = 12f, fireInterval = 0.55f,
                kind = HitKind.Knockdown, tier = GunTier.Street,
                tint = new Color(0.85f, 0.55f, 0.2f)
            },
            new GunDef
            {
                id = "rifle_rector", name = "Rectorate Carbine", blurb = "Hard hits at range.",
                price = 180, damage = 55f, range = 45f, fireInterval = 0.22f,
                kind = HitKind.Heavy, tier = GunTier.Premium,
                tint = new Color(0.55f, 1f, 0.45f)
            },
            new GunDef
            {
                id = "rail_grua", name = "GRUA-FERA Rail", blurb = "Boss-tier finisher rounds.",
                price = 350, damage = 120f, range = 55f, fireInterval = 0.85f,
                kind = HitKind.Finisher, tier = GunTier.Legend,
                tint = new Color(1f, 0.35f, 0.55f)
            },
        };

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].id == id) return i;
            return 0;
        }
    }
}
