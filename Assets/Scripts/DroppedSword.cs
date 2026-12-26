using System.Collections.Generic;
using UnityEngine;

public sealed class DroppedSword : MonoBehaviour
{
    public static readonly List<DroppedSword> ActiveSwords = new List<DroppedSword>();

    public bool CanPickup => !collected && gameObject.activeSelf;

    bool collected;
    Vector3 startPos, endPos;
    Quaternion startRot, endRot;
    float animAge;
    const float DropDuration = 0.28f;
    Light glint;

    void OnEnable()
    {
        if (!ActiveSwords.Contains(this))
            ActiveSwords.Add(this);
    }

    void OnDisable()
    {
        ActiveSwords.Remove(this);
    }

    public void Collect()
    {
        if (collected) return;
        collected = true;
        ActiveSwords.Remove(this);
        Destroy(gameObject);
    }

    public static DroppedSword Spawn(Vector3 guardPos, Vector3 sideDir, Transform templateSword)
    {
        Vector3 offset = sideDir.sqrMagnitude > 0.001f ? sideDir.normalized * 0.55f : Vector3.right * 0.55f;
        offset.y = 0f;
        Vector3 origin = guardPos + Vector3.up * 0.90f;
        Vector3 landXZ = guardPos + offset;

        if (Physics.Linecast(origin, new Vector3(landXZ.x, origin.y, landXZ.z), out var wallHit,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            landXZ = guardPos + offset.normalized * Mathf.Max(0.18f, wallHit.distance - 0.25f);
        }

        float groundY = guardPos.y;
        if (Physics.Raycast(new Vector3(landXZ.x, guardPos.y + 1.4f, landXZ.z), Vector3.down, out var groundHit,
            4.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            groundY = groundHit.point.y;
        }

        var go = new GameObject("DroppedSword");
        var ds = go.AddComponent<DroppedSword>();

        Transform model = templateSword ? templateSword.Find("SwordVisual") : null;
        if (model)
        {
            var blade = Instantiate(model, go.transform, false);
            blade.localPosition = Vector3.zero;
            blade.localRotation = Quaternion.identity;
            blade.gameObject.SetActive(true);
            foreach (var mesh in blade.GetComponentsInChildren<Renderer>()) mesh.enabled = true;
        }
        else if (templateSword != null)
        {
            var srcMf = templateSword.GetComponentInChildren<MeshFilter>(true);
            var srcMr = templateSword.GetComponentInChildren<MeshRenderer>(true);
            if (srcMf != null && srcMf.sharedMesh != null)
                go.AddComponent<MeshFilter>().sharedMesh = srcMf.sharedMesh;
            if (srcMr != null)
            {
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = srcMr.sharedMaterials;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        var col = go.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.center = new Vector3(0f, 0.41f, 0f);
        col.size = new Vector3(0.45f, 1.35f, 0.35f);

        var glowGo = new GameObject("Kılıç Parıltısı");
        glowGo.transform.SetParent(go.transform, false);
        glowGo.transform.localPosition = new Vector3(0f, 0.40f, -0.22f);
        var lt = glowGo.AddComponent<Light>();
        lt.type = LightType.Point;
        lt.color = new Color(1.0f, 0.85f, 0.48f);
        lt.intensity = 2.6f;
        lt.range = 2.6f;
        lt.shadows = LightShadows.None;
        ds.glint = lt;

        ds.startPos = origin;
        ds.endPos = new Vector3(landXZ.x, groundY + 0.055f, landXZ.z);
        ds.startRot = Quaternion.Euler(25f, Random.Range(0f, 360f), 15f);
        ds.endRot = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
        ds.animAge = 0f;
        go.transform.position = ds.startPos;
        go.transform.rotation = ds.startRot;

        return ds;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (animAge < DropDuration)
        {
            animAge = Mathf.Min(DropDuration, animAge + dt);
            float t = animAge / DropDuration;
            float eased = t * t;
            Vector3 p = Vector3.Lerp(startPos, endPos, eased);
            p.y += Mathf.Sin(t * Mathf.PI) * 0.22f;
            transform.position = p;
            transform.rotation = Quaternion.Slerp(startRot, endRot, t);
        }

        if (glint != null)
            glint.intensity = 2.3f + 0.55f * Mathf.Sin(Time.time * 3.4f);
    }
}
