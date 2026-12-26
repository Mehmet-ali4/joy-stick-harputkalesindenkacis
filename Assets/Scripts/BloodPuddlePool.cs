using UnityEngine;
using UnityEngine.Rendering;

public sealed class BloodPuddlePool : MonoBehaviour
{
    public static BloodPuddlePool Instance { get; private set; }

    public Material puddleMaterial;
    const int PoolSize = 10;
    const float GrowDuration = 0.85f;
    const float GroundLift = 0.018f;

    struct PuddleSlot
    {
        public Transform tr;
        public float age;
        public float targetScale;
        public bool active;
    }

    PuddleSlot[] slots;
    int cursor;
    bool anyGrowing;

    public int ActiveCount
    {
        get
        {
            if (slots == null) return 0;
            int count = 0;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].active) count++;
            return count;
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        slots = new PuddleSlot[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "BloodPuddle_" + i;
            go.transform.SetParent(transform, false);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                if (puddleMaterial != null) mr.sharedMaterial = puddleMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            go.SetActive(false);
            slots[i].tr = go.transform;
            slots[i].active = false;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void Spawn(Vector3 worldPos, float maxRadius = 1.45f)
    {
        var inst = Instance;
        if (inst == null || inst.slots == null || inst.slots.Length == 0) return;

        int idx = inst.cursor;
        inst.cursor = (inst.cursor + 1) % inst.slots.Length;

        float groundY = worldPos.y;
        Vector3 rayOrigin = new Vector3(worldPos.x, worldPos.y + 1.25f, worldPos.z);
        if (Physics.Raycast(rayOrigin, Vector3.down, out var hit, 4.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            groundY = hit.point.y;

        var tr = inst.slots[idx].tr;
        if (tr == null) return;
        tr.position = new Vector3(worldPos.x, groundY + GroundLift, worldPos.z);
        tr.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
        float startScale = 0.15f;
        tr.localScale = new Vector3(startScale, startScale, 1f);
        tr.gameObject.SetActive(true);

        inst.slots[idx].age = 0f;
        inst.slots[idx].targetScale = Mathf.Max(0.8f, maxRadius * 2f);
        inst.slots[idx].active = true;
        inst.anyGrowing = true;
    }

    void Update()
    {
        if (!anyGrowing || slots == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        bool stillGrowing = false;
        for (int i = 0; i < slots.Length; i++)
        {
            if (!slots[i].active || slots[i].age >= GrowDuration) continue;
            slots[i].age = Mathf.Min(GrowDuration, slots[i].age + dt);
            float t = slots[i].age / GrowDuration;
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            float s = Mathf.Lerp(0.15f, slots[i].targetScale, eased);
            if (slots[i].tr != null)
                slots[i].tr.localScale = new Vector3(s, s, 1f);
            if (slots[i].age < GrowDuration) stillGrowing = true;
        }
        anyGrowing = stillGrowing;
    }
}
