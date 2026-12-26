using System.Collections.Generic;
using UnityEngine;

public sealed class StoneItem : MonoBehaviour
{
    public static readonly List<StoneItem> ActiveStones = new List<StoneItem>();

    public bool isThrownClone;
    Rigidbody rb;
    bool impacted;
    bool hitGuard;
    float spawnedAt;
    float lastSoundAt;

    public bool CanPickup => !isThrownClone || Time.time - spawnedAt > 0.25f;

    void OnEnable()
    {
        if (!ActiveStones.Contains(this))
            ActiveStones.Add(this);
    }

    void OnDisable()
    {
        ActiveStones.Remove(this);
    }

    public void Launch(Vector3 velocity, Collider playerCollider)
    {
        isThrownClone = true;
        impacted = false;
        hitGuard = false;
        spawnedAt = Time.time;
        lastSoundAt = -1f;
        gameObject.layer = 0;

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = true;
            if (playerCollider != null)
                Physics.IgnoreCollision(col, playerCollider, true);
        }

        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.mass = 0.85f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.AddForce(velocity, ForceMode.VelocityChange);
        rb.AddTorque(new Vector3(4f, 2f, 5f), ForceMode.VelocityChange);
    }

    void FixedUpdate()
    {
        if (!isThrownClone || hitGuard || rb == null || rb.IsSleeping()) return;
        var dg = DungeonGuardAI.Active;
        if (dg == null || dg.KnockedOut) return;

        Vector3 gp = dg.transform.position;
        Vector3 sp = transform.position;
        float dy = sp.y - gp.y;
        float dx = sp.x - gp.x;
        float dz = sp.z - gp.z;
        if (dy >= 0.10f && dy <= 2.25f && (dx * dx + dz * dz) <= 0.68f * 0.68f)
        {
            hitGuard = true;
            Vector3 normal = new Vector3(dx, 0.2f, dz);
            if (normal.sqrMagnitude < 0.001f) normal = -dg.transform.forward;
            normal.Normalize();
            rb.AddForce(normal * 2.5f, ForceMode.VelocityChange);
            dg.HitByStone(sp, normal);
        }
    }

    void OnCollisionEnter(Collision col)
    {
        if (!isThrownClone) return;
        if (!hitGuard)
        {
            var dg = col.collider.GetComponentInParent<DungeonGuardAI>();
            if (dg != null && !dg.KnockedOut)
            {
                hitGuard = true;
                Vector3 pt = col.contactCount > 0 ? col.GetContact(0).point : transform.position;
                Vector3 nrm = col.contactCount > 0 ? col.GetContact(0).normal : Vector3.up;
                dg.HitByStone(pt, nrm);
                return;
            }
        }
        if (!impacted || (col.relativeVelocity.magnitude > 2.0f && Time.time - lastSoundAt > 0.35f))
        {
            impacted = true;
            lastSoundAt = Time.time;
            AudioManager.Instance?.PlayStoneImpact();
            if (rb != null)
                rb.angularVelocity *= 0.4f;
        }
    }

    public void Collect()
    {
        if (isThrownClone) Destroy(gameObject);
        else gameObject.SetActive(false);
    }
}
