using UnityEngine;
using Cypher.Player;

namespace Cypher.Combat
{
    /// <summary>
    /// Burning page thrown by Archivists and the Curator: flies at chest height with a slight homing
    /// turn, so sprinting sideways or dodging beats it; blocking works like any melee hit.
    /// </summary>
    public class PageProjectile : MonoBehaviour
    {
        const float Speed = 13f;
        const float TurnDegPerSec = 40f;
        const float HitRadius = 0.75f;
        const float Lifetime = 3.5f;

        float damage;
        HitKind kind;
        GameObject attacker;
        Transform target;
        PlayerHealth targetHp;
        Vector3 velocity;
        float dieAt;

        static Material pageMat;

        /// <summary>Heavy pages (the Curator's) still hurt through Estado de Aco; light ones are trash damage.</summary>
        public static void Launch(Vector3 from, Vector3 dir, float damage, GameObject attacker, Color glow, bool heavy = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "BurningPage";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from;
            go.transform.localScale = new Vector3(0.32f, 0.42f, 1f);
            if (pageMat == null)
            {
                pageMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
                if (pageMat.HasProperty("_BaseColor")) pageMat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.55f) * 2.2f);
                pageMat.SetFloat("_Cull", 0f);
            }
            go.GetComponent<Renderer>().sharedMaterial = pageMat;

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = glow;
            light.range = 3f;
            light.intensity = 2f;
            light.shadows = LightShadows.None;

            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.startWidth = 0.22f;
            trail.endWidth = 0f;
            trail.sharedMaterial = pageMat;
            trail.startColor = glow;
            trail.endColor = new Color(glow.r, glow.g, glow.b, 0f);

            var p = go.AddComponent<PageProjectile>();
            p.damage = damage;
            p.kind = heavy ? HitKind.Heavy : HitKind.Light;
            p.attacker = attacker;
            p.velocity = dir.normalized * Speed;
            p.dieAt = Time.time + Lifetime;
            var k = FindAnyObjectByType<KryptonController>();
            if (k != null)
            {
                p.target = k.transform;
                p.targetHp = k.GetComponent<PlayerHealth>();
            }
        }

        void Update()
        {
            if (Time.time > dieAt || target == null)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 aim = target.position + Vector3.up * 1.2f - transform.position;
            velocity = Vector3.RotateTowards(velocity, aim.normalized * Speed, TurnDegPerSec * Mathf.Deg2Rad * Time.deltaTime, 0f);
            transform.position += velocity * Time.deltaTime;
            transform.rotation = Quaternion.LookRotation(velocity) * Quaternion.Euler(0f, 0f, Time.time * 720f);

            if (aim.magnitude > HitRadius) return;
            if (targetHp != null && !targetHp.IsDead)
            {
                targetHp.TakeHit(new HitInfo
                {
                    damage = damage,
                    kind = kind,
                    point = transform.position,
                    direction = velocity.normalized,
                    attacker = attacker,
                });
            }
            CombatFeel.SparkBurst(transform.position, new Color(1f, 0.7f, 0.3f), 18);
            Destroy(gameObject);
        }
    }
}
