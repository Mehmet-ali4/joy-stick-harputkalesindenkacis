using UnityEngine;

public sealed class BloodSplatterPool : MonoBehaviour
{
    public static BloodSplatterPool Instance { get; private set; }

    public ParticleSystem splatterPrefab;
    public Material dropletMaterial;

    const int PoolSize = 6;
    ParticleSystem[] pool;
    int cursor;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        pool = new ParticleSystem[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            ParticleSystem ps;
            if (splatterPrefab != null)
            {
                ps = Instantiate(splatterPrefab, transform);
                ps.name = "BloodPool_" + i;
            }
            else
            {
                ps = BuildFallback("BloodPool_" + i);
            }
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (r != null)
            {
                if (dropletMaterial != null && r.sharedMaterial == null)
                    r.sharedMaterial = dropletMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            pool[i] = ps;
        }
    }

    ParticleSystem BuildFallback(string objName)
    {
        var go = new GameObject(objName);
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 0.45f;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = 24;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.46f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.11f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.55f, 0.03f, 0.04f, 0.95f),
            new Color(0.28f, 0.01f, 0.01f, 0.95f));
        main.gravityModifier = 1.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 36f;
        shape.radius = 0.06f;

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(new Color(0.62f, 0.04f, 0.04f), 0f),
                new GradientColorKey(new Color(0.24f, 0.01f, 0.01f), 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.85f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            });
        colLife.color = grad;

        var rend = ps.GetComponent<ParticleSystemRenderer>();
        if (rend != null)
        {
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            if (dropletMaterial != null) rend.sharedMaterial = dropletMaterial;
        }
        return ps;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public int PoolCount => pool != null ? pool.Length : 0;

    public static void Spawn(Vector3 position, Vector3 direction, int count = 14)
    {
        var inst = Instance;
        if (inst == null || inst.pool == null || inst.pool.Length == 0) return;

        var ps = inst.pool[inst.cursor];
        inst.cursor = (inst.cursor + 1) % inst.pool.Length;
        if (ps == null) return;

        Vector3 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.up;
        ps.transform.position = position;
        ps.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        ps.Clear();
        ps.Emit(Mathf.Clamp(count, 1, 24));
    }
}
