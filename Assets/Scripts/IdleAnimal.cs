using UnityEngine;

public sealed class IdleAnimal : MonoBehaviour
{
    public Transform bodyPivot;
    public Transform headPivot;
    public Transform tailPivot;
    public AudioSource audioSource;
    public AudioClip[] neighClips;
    public float phaseOffset;
    public float proximityRange = 7.5f;

    static float nextGlobalNeighTime;

    Vector3 baseBodyScale = Vector3.one;
    Quaternion baseHeadRot = Quaternion.identity;
    Quaternion baseTailRot = Quaternion.identity;

    HarputEscape gameRef;
    Transform playerTr;

    float nextNeighAt;
    float proxCooldownAt;
    float approachDelay;
    bool playerWasNear;

    float grazeTimer;
    bool grazing;
    float grazeBlend;
    float nextSwishAt;
    float swishUntil;
    int lastClipIdx = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        nextGlobalNeighTime = 0f;
    }

    void Awake()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource != null)
        {
            audioSource.spatialBlend = 1.0f;
            audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            audioSource.minDistance = 3.0f;
            audioSource.maxDistance = 22.0f;
            audioSource.volume = 0.55f;
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.dopplerLevel = 0f;
        }
        if (bodyPivot != null) baseBodyScale = bodyPivot.localScale;
        if (headPivot != null) baseHeadRot = headPivot.localRotation;
        if (tailPivot != null) baseTailRot = tailPivot.localRotation;
    }

    void Start()
    {
        gameRef = FindAnyObjectByType<HarputEscape>();
        playerTr = gameRef != null && gameRef.player != null ? gameRef.player.transform : null;
        if (nextGlobalNeighTime > Time.time + 60f) nextGlobalNeighTime = 0f;
        nextNeighAt = Time.time + Random.Range(15f, 28f) + phaseOffset * 1.4f;
        proxCooldownAt = Time.time + 3f;
        grazeTimer = Random.Range(3f, 9f);
        nextSwishAt = Time.time + Random.Range(2.5f, 6f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        float t = Time.time + phaseOffset;

        // Subtle breathing
        if (bodyPivot != null)
        {
            float breathe = 1f + 0.014f * Mathf.Sin(t * 1.45f);
            bodyPivot.localScale = new Vector3(
                baseBodyScale.x * (1f + (breathe - 1f) * 0.55f),
                baseBodyScale.y * breathe,
                baseBodyScale.z);
        }

        // Periodic head lowering toward manger + idle look-around
        if (headPivot != null)
        {
            grazeTimer -= dt;
            if (grazeTimer <= 0f)
            {
                grazing = !grazing;
                grazeTimer = grazing ? Random.Range(2.8f, 4.8f) : Random.Range(5.5f, 11.0f);
            }
            grazeBlend = Mathf.MoveTowards(grazeBlend, grazing ? 1f : 0f, dt * 1.15f);
            float chew = grazing ? Mathf.Sin(t * 5.2f) * 3.5f : 0f;
            float idleYaw = Mathf.Sin(t * 0.55f) * 10f * (1f - grazeBlend);
            float pitch = Mathf.Lerp(0f, 30f, grazeBlend) + chew;
            headPivot.localRotation = baseHeadRot * Quaternion.Euler(pitch, idleYaw, 0f);
        }

        // Periodic tail swish burst
        if (tailPivot != null)
        {
            if (Time.time >= nextSwishAt)
            {
                swishUntil = Time.time + 1.3f;
                nextSwishAt = Time.time + Random.Range(4.0f, 8.5f);
            }
            float swish = Time.time < swishUntil ? Mathf.Sin(t * 9.5f) * 18f : Mathf.Sin(t * 1.1f) * 3f;
            tailPivot.localRotation = baseTailRot * Quaternion.Euler(0f, 0f, swish);
        }

        // 3D neigh scheduling with shared anti-overlap
        if (AudioListener.pause || neighClips == null || neighClips.Length == 0 || audioSource == null) return;

        bool playerNear = false;
        if (playerTr != null)
        {
            Vector3 d = playerTr.position - transform.position;
            d.y = 0f;
            playerNear = d.sqrMagnitude <= proximityRange * proximityRange;
        }

        if (playerNear && !playerWasNear)
            approachDelay = 1.2f;
        playerWasNear = playerNear;

        if (approachDelay > 0f)
            approachDelay -= dt;

        if (Time.time < nextGlobalNeighTime) return;

        bool dueTimer = Time.time >= nextNeighAt;
        bool dueProx = playerNear && approachDelay <= 0f && Time.time >= proxCooldownAt;
        if (dueTimer || dueProx)
            PlayNeigh();
    }

    public bool TryNeighNow()
    {
        if (neighClips == null || neighClips.Length == 0 || audioSource == null) return false;
        if (Time.time < nextGlobalNeighTime) return false;
        PlayNeigh();
        return true;
    }

    void PlayNeigh()
    {
        int idx = Random.Range(0, neighClips.Length);
        if (neighClips.Length > 1 && idx == lastClipIdx)
            idx = (idx + 1) % neighClips.Length;
        lastClipIdx = idx;
        var clip = neighClips[idx];
        if (clip == null) return;

        audioSource.pitch = Random.Range(0.94f, 1.06f);
        audioSource.PlayOneShot(clip, 1.0f);
        nextGlobalNeighTime = Time.time + 5.5f;
        nextNeighAt = Time.time + Random.Range(15f, 28f);
        proxCooldownAt = Time.time + 14f;
    }
}
