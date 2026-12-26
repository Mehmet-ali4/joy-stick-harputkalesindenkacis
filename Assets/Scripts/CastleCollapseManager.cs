using System;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class CastleCollapseManager : MonoBehaviour
{
    public static CastleCollapseManager Instance { get; private set; }

    public Transform[] collapseTargets;
    public Light[] flareLights;
    public Transform cityArrivalPoint;
    public Transform finaleCamStart;
    public Transform finaleCamEnd;
    public Transform finaleLookTarget;
    public Material debrisStoneMat;
    public Material dustMat;
    public Material sparkMat;

    public bool Awakened { get; private set; }
    public bool FinaleActive { get; private set; }
    public float AlarmBlend { get; private set; }
    public Vector3 ShakePos { get; private set; }
    public Vector3 ShakeEuler { get; private set; }
    public float FinaleProgress { get; private set; }

    public AudioSource AlarmSource => alarmSource;
    public AudioSource RumbleSource => rumbleSource;

    AudioClip drumAlarmClip;
    AudioClip collapseRumbleClip;
    AudioSource alarmSource;
    AudioSource rumbleSource;

    Vector3[] origPos;
    Quaternion[] origRot;
    float[] targetDelay;
    float[] targetDrop;
    Vector3[] targetTiltAxis;
    float[] targetTiltAngle;

    float[] origLightIntensity;
    Color[] origLightColor;

    struct DebrisSlot
    {
        public GameObject go;
        public Rigidbody rb;
        public float disableAt;
    }

    const int DebrisPoolSize = 10;
    DebrisSlot[] debrisPool;
    int debrisCursor;
    bool debrisIgnoredPlayer;

    ParticleSystem dustPs;
    ParticleSystem sparkPs;

    HarputEscape gameRef;
    Action finaleCallback;
    float shockTimer;
    float shockBurst;
    float debrisTimer;
    float finaleTimer;
    float finaleBurstTimer;
    const float FinaleDuration = 4.6f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        drumAlarmClip = BuildDrumAlarmClip();
        collapseRumbleClip = BuildCollapseRumbleClip();

        alarmSource = MakeAudioChild("AlarmDrums", drumAlarmClip, true, 0.55f);
        rumbleSource = MakeAudioChild("CollapseRumble", collapseRumbleClip, true, 0.78f);

        // Cache collapse targets
        if (collapseTargets != null && collapseTargets.Length > 0)
        {
            int n = collapseTargets.Length;
            origPos = new Vector3[n];
            origRot = new Quaternion[n];
            targetDelay = new float[n];
            targetDrop = new float[n];
            targetTiltAxis = new Vector3[n];
            targetTiltAngle = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (collapseTargets[i] == null) continue;
                origPos[i] = collapseTargets[i].position;
                origRot[i] = collapseTargets[i].rotation;
            }
        }

        // Cache flare lights
        if (flareLights != null && flareLights.Length > 0)
        {
            origLightIntensity = new float[flareLights.Length];
            origLightColor = new Color[flareLights.Length];
            for (int i = 0; i < flareLights.Length; i++)
            {
                if (flareLights[i] == null) continue;
                origLightIntensity[i] = flareLights[i].intensity;
                origLightColor[i] = flareLights[i].color;
            }
        }

        // Pre-allocate pooled falling stone debris cubes
        debrisPool = new DebrisSlot[DebrisPoolSize];
        for (int i = 0; i < DebrisPoolSize; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "CollapseDebris_" + i;
            go.transform.SetParent(transform, false);
            float sx = UnityEngine.Random.Range(0.45f, 0.95f);
            float sy = UnityEngine.Random.Range(0.38f, 0.72f);
            float sz = UnityEngine.Random.Range(0.45f, 0.88f);
            go.transform.localScale = new Vector3(sx, sy, sz);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                if (debrisStoneMat != null) mr.sharedMaterial = debrisStoneMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 40f;
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            go.SetActive(false);
            debrisPool[i] = new DebrisSlot { go = go, rb = rb, disableAt = 0f };
        }

        dustPs = BuildParticleChild("CollapseDust", 60, new Color(0.56f, 0.50f, 0.44f, 0.55f),
            new Vector2(2.6f, 6.2f), new Vector2(1.4f, 3.2f), new Vector2(1.8f, 4.2f), -0.08f, dustMat);
        sparkPs = BuildParticleChild("CollapseSparks", 50, new Color(1.0f, 0.55f, 0.16f, 0.95f),
            new Vector2(0.18f, 0.42f), new Vector2(0.9f, 2.1f), new Vector2(4.0f, 9.5f), -0.15f, sparkMat);
    }

    AudioSource MakeAudioChild(string childName, AudioClip clip, bool loop, float vol)
    {
        var go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = loop;
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.volume = vol;
        return src;
    }

    ParticleSystem BuildParticleChild(string childName, int maxP, Color color, Vector2 sizeRange, Vector2 lifeRange, Vector2 speedRange, float grav, Material mat)
    {
        var go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = maxP;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeRange.x, sizeRange.y);
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeRange.x, lifeRange.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedRange.x, speedRange.y);
        main.startColor = color;
        main.gravityModifier = grav;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.enabled = false;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 2.8f;
        var psr = go.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            if (mat != null) psr.sharedMaterial = mat;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
        }
        return ps;
    }

    AudioClip BuildDrumAlarmClip()
    {
        int sr = 44100;
        float dur = 2.0f;
        int len = Mathf.RoundToInt(sr * dur);
        float[] data = new float[len];
        float[] beats = { 0.00f, 0.32f, 0.65f, 1.00f, 1.32f, 1.50f };
        float[] amps =  { 0.90f, 0.55f, 0.85f, 0.95f, 0.50f, 0.65f };
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            // Deep ominous medieval horn/war drone
            float drone = Mathf.Sin(2f * Mathf.PI * 58f * t) * 0.14f + Mathf.Sin(2f * Mathf.PI * 87f * t) * 0.08f;
            float drum = 0f;
            for (int b = 0; b < beats.Length; b++)
            {
                float dt = t - beats[b];
                if (dt >= 0f && dt < 0.34f)
                {
                    float env = Mathf.Exp(-dt * 10.5f);
                    float freq = Mathf.Lerp(118f, 44f, Mathf.Clamp01(dt * 4.5f));
                    drum += Mathf.Sin(2f * Mathf.PI * freq * dt) * env * amps[b];
                    drum += (UnityEngine.Random.value * 2f - 1f) * Mathf.Exp(-dt * 32f) * 0.22f * amps[b];
                }
            }
            data[i] = Mathf.Clamp((drone + drum) * 0.72f, -1f, 1f);
        }
        var clip = AudioClip.Create("HarputWarDrums", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip BuildCollapseRumbleClip()
    {
        int sr = 44100;
        float dur = 3.0f;
        int len = Mathf.RoundToInt(sr * dur);
        float[] data = new float[len];
        float lp = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float white = UnityEngine.Random.value * 2f - 1f;
            lp = lp * 0.985f + white * 0.015f;
            float rumble = lp * 5.2f + Mathf.Sin(2f * Mathf.PI * 36f * t) * 0.22f;
            // Periodic masonry crack spikes
            float crack = 0f;
            float p1 = Mathf.Repeat(t, 0.92f);
            if (p1 < 0.14f) crack += white * Mathf.Exp(-p1 * 24f) * 0.55f;
            data[i] = Mathf.Clamp((rumble + crack) * 0.78f, -1f, 1f);
        }
        var clip = AudioClip.Create("HarputCollapseRumble", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    void EnsurePlayerIgnored(HarputEscape game)
    {
        if (debrisIgnoredPlayer || game == null || game.player == null || game.player.Motor == null) return;
        var pCol = game.player.Motor;
        for (int i = 0; i < debrisPool.Length; i++)
        {
            var dc = debrisPool[i].go.GetComponent<Collider>();
            if (dc != null) Physics.IgnoreCollision(dc, pCol, true);
        }
        debrisIgnoredPlayer = true;
    }

    public void TriggerAwakening(HarputEscape game)
    {
        if (Awakened) return;
        gameRef = game;
        Awakened = true;
        EnsurePlayerIgnored(game);

        shockBurst = 0.75f;
        shockTimer = 2.4f;
        debrisTimer = 0.8f;

        if (alarmSource != null && !alarmSource.isPlaying)
        {
            alarmSource.volume = 0.55f;
            alarmSource.Play();
        }
        AudioManager.Instance?.PlayHeavyBarsOpen();

        if (flareLights != null)
        {
            for (int i = 0; i < flareLights.Length; i++)
            {
                if (flareLights[i] == null) continue;
                flareLights[i].color = Color.Lerp(origLightColor[i], new Color(1.0f, 0.42f, 0.14f), 0.55f);
                flareLights[i].intensity = origLightIntensity[i] * 1.65f;
            }
        }
    }

    public void StartFinale(HarputEscape game, Action onFinaleDone)
    {
        gameRef = game;
        if (!Awakened) TriggerAwakening(game);
        if (FinaleActive) return;

        FinaleActive = true;
        finaleTimer = 0f;
        FinaleProgress = 0f;
        finaleBurstTimer = 0f;
        finaleCallback = onFinaleDone;

        if (rumbleSource != null && !rumbleSource.isPlaying)
        {
            rumbleSource.volume = 0.82f;
            rumbleSource.Play();
        }

        if (collapseTargets != null)
        {
            for (int i = 0; i < collapseTargets.Length; i++)
            {
                if (collapseTargets[i] == null) continue;
                bool isBigTower = collapseTargets[i].name.Contains("Burç") || collapseTargets[i].name.Contains("YıkılanKule") || collapseTargets[i].name.Contains("Minare");
                targetDelay[i] = isBigTower ? UnityEngine.Random.Range(.15f,.65f) : UnityEngine.Random.Range(.4f,1.05f);
                targetDrop[i] = isBigTower ? UnityEngine.Random.Range(13f, 21f) : UnityEngine.Random.Range(10f, 18f);
                targetTiltAxis[i] = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)).normalized;
                if (targetTiltAxis[i].sqrMagnitude < 0.01f) targetTiltAxis[i] = Vector3.forward;
                targetTiltAngle[i] = UnityEngine.Random.Range(16f, 34f);
            }
        }
    }

    void SpawnDebrisNear(Vector3 center, float spread)
    {
        if (debrisPool == null || debrisPool.Length == 0) return;
        var slot = debrisPool[debrisCursor];
        debrisCursor = (debrisCursor + 1) % debrisPool.Length;
        Vector3 spawn = center + new Vector3(
            UnityEngine.Random.Range(-spread, spread),
            UnityEngine.Random.Range(8.5f, 12.5f),
            UnityEngine.Random.Range(-spread, spread));
        slot.go.transform.position = spawn;
        slot.go.transform.rotation = UnityEngine.Random.rotation;
        slot.go.SetActive(true);
        slot.rb.linearVelocity = new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), -2.0f, UnityEngine.Random.Range(-1.2f, 1.2f));
        slot.rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 3.5f;
        slot.disableAt = Time.time + 5.0f;
        debrisPool[(debrisCursor + DebrisPoolSize - 1) % DebrisPoolSize] = slot;

        EmitDustBurst(spawn - Vector3.up * 3.5f, 10);
    }

    void EmitDustBurst(Vector3 pos, int count)
    {
        if (dustPs == null) return;
        dustPs.transform.position = pos;
        dustPs.Emit(count);
    }

    void EmitSparkBurst(Vector3 pos, int count)
    {
        if (sparkPs == null) return;
        sparkPs.transform.position = pos;
        sparkPs.Emit(count);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // Auto-expire pooled debris
        if (debrisPool != null)
        {
            for (int i = 0; i < debrisPool.Length; i++)
            {
                if (debrisPool[i].go != null && debrisPool[i].go.activeSelf && Time.time >= debrisPool[i].disableAt)
                    debrisPool[i].go.SetActive(false);
            }
        }

        if (!Awakened)
        {
            ShakePos = Vector3.zero;
            ShakeEuler = Vector3.zero;
            return;
        }

        AlarmBlend = Mathf.MoveTowards(AlarmBlend, 1f, dt * 0.55f);

        // Flicker flared rampart lights
        if (flareLights != null)
        {
            float flicker = 1f + 0.22f * Mathf.Sin(Time.time * 13.5f) * Mathf.Cos(Time.time * 5.7f);
            for (int i = 0; i < flareLights.Length; i++)
                if (flareLights[i] != null)
                    flareLights[i].intensity = origLightIntensity[i] * 1.65f * flicker;
        }

        if (FinaleActive)
        {
            finaleTimer += dt;
            FinaleProgress = Mathf.Clamp01(finaleTimer / FinaleDuration);

            // Fade down drum alarm under massive collapse rumble
            if (alarmSource != null)
                alarmSource.volume = Mathf.MoveTowards(alarmSource.volume, 0.22f, dt * 0.15f);

            ShakePos = ShakeEuler = Vector3.zero;

            // Smoothly orbit/pan camera from safe city plaza up toward collapsing castle
            if (gameRef != null && gameRef.view != null && finaleCamStart != null && finaleCamEnd != null && finaleLookTarget != null)
            {
                float ease = Mathf.SmoothStep(0f, 1f, FinaleProgress);
                gameRef.view.transform.position = Vector3.Lerp(finaleCamStart.position, finaleCamEnd.position, ease) + ShakePos;
                Quaternion look = Quaternion.LookRotation(finaleLookTarget.position - gameRef.view.transform.position, Vector3.up);
                gameRef.view.transform.rotation = look * Quaternion.Euler(ShakeEuler);
            }

            // Progressively jitter, tilt and collapse towers/crowns/merlons
            if (collapseTargets != null)
            {
                for (int i = 0; i < collapseTargets.Length; i++)
                {
                    var t = collapseTargets[i];
                    if (t == null) continue;
                    float localT = Mathf.Clamp01((finaleTimer - targetDelay[i]) / 3.4f);
                    if (localT <= 0f)
                    {
                        float vib = 0.04f;
                        t.position = origPos[i] + new Vector3(Mathf.Sin(Time.time * 38f + i) * vib, 0f, Mathf.Cos(Time.time * 42f + i) * vib);
                        continue;
                    }
                    float fall = localT * localT;
                    t.position = origPos[i] + Vector3.down * (targetDrop[i] * fall);
                    t.rotation = Quaternion.AngleAxis(targetTiltAngle[i] * fall, targetTiltAxis[i]) * origRot[i];
                }
            }

            // Massive dust clouds & fiery sparks rising from castle ridge
            finaleBurstTimer -= dt;
            if (finaleBurstTimer <= 0f)
            {
                finaleBurstTimer = 0.24f;
                Vector3[] burstPts = {
                    new Vector3(-14.2f, 8.5f, 99.0f),
                    new Vector3(-29.0f, 9.5f, 73.0f),
                    new Vector3(-17.0f, 14.0f, 64.0f),
                    new Vector3(-16.0f, 9.0f, 86.0f)
                };
                var bp = burstPts[UnityEngine.Random.Range(0, burstPts.Length)];
                EmitDustBurst(bp, 14);
                EmitSparkBurst(bp + Vector3.up * 1.5f, 10);
            }

            if (finaleTimer >= FinaleDuration)
            {
                FinaleActive = false;
                Awakened = false;
                ShakePos = Vector3.zero;
                ShakeEuler = Vector3.zero;
                if (rumbleSource != null) rumbleSource.Stop();
                if (alarmSource != null) alarmSource.Stop();
                var cb = finaleCallback;
                finaleCallback = null;
                cb?.Invoke();
            }
            return;
        }

        // Ongoing awakening tremor + periodic shockwaves + falling debris near player
        shockTimer -= dt;
        if (shockTimer <= 0f)
        {
            shockBurst = 0.55f;
            shockTimer = UnityEngine.Random.Range(2.2f, 3.2f);
        }
        shockBurst = Mathf.Max(0f, shockBurst - dt);
        float curAmp = 0.022f + (shockBurst > 0f ? 0.11f * (shockBurst / 0.55f) : 0f);
        ShakePos = new Vector3(
            (Mathf.PerlinNoise(Time.time * 24f, 0.5f) - 0.5f) * 2f * curAmp,
            (Mathf.PerlinNoise(0.9f, Time.time * 26f) - 0.5f) * 2f * curAmp,
            0f);
        ShakeEuler = new Vector3(
            (Mathf.PerlinNoise(Time.time * 18f, 3.2f) - 0.5f) * 2f * curAmp * 9f,
            0f,
            (Mathf.PerlinNoise(Time.time * 16f, 6.4f) - 0.5f) * 2f * curAmp * 7f);

        debrisTimer -= dt;
        if (debrisTimer <= 0f && gameRef != null && gameRef.player != null)
        {
            debrisTimer = UnityEngine.Random.Range(1.3f, 2.3f);
            Vector3 ahead = gameRef.player.transform.position + gameRef.player.transform.forward * 4.5f;
            SpawnDebrisNear(ahead, 5.5f);
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (drumAlarmClip != null) Destroy(drumAlarmClip);
        if (collapseRumbleClip != null) Destroy(collapseRumbleClip);
    }
}
