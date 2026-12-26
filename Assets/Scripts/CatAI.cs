using TMPro;
using UnityEngine;

public sealed class CatAI : MonoBehaviour
{
    public AudioClip meowClip;
    public AudioSource audioSource;
    public Transform headPivot;
    public Transform tailPivot;
    public TMP_Text meowBubble;
    public Vector2 roamMin = new Vector2(-23.0f, 16.5f);
    public Vector2 roamMax = new Vector2(2.5f, 53.0f);
    public float walkSpeed = 1.25f;

    Vector3 targetPoint;
    float pauseTimer;
    float walkTimeout;
    float meowTimer;
    float proxCooldown;
    float bubbleUntil;
    HarputEscape gameRef;
    Camera mainCam;

    void Awake()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource != null)
        {
            audioSource.spatialBlend = 1.0f;
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.minDistance = 2.0f;
            audioSource.maxDistance = 22.0f;
        }
    }

    void Start()
    {
        gameRef = FindAnyObjectByType<HarputEscape>();
        mainCam = gameRef != null && gameRef.view != null ? gameRef.view : Camera.main;
        meowTimer = Random.Range(12f, 20f);
        if (meowBubble != null) meowBubble.gameObject.SetActive(false);
        PickNextTarget();
    }

    void PickNextTarget()
    {
        for (int attempt = 0; attempt < 18; attempt++)
        {
            Vector3 candidate = new Vector3(
                Random.Range(roamMin.x, roamMax.x),
                0f,
                Random.Range(roamMin.y, roamMax.y));
            if (Vector3.Distance(transform.position, candidate) < 2.2f) continue;
            if (!Physics.CheckSphere(candidate + Vector3.up * 0.55f, 0.35f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                targetPoint = candidate;
                walkTimeout = 10f;
                return;
            }
        }
        targetPoint = new Vector3(-7.5f, 0f, 48.0f);
        walkTimeout = 8f;
    }

    public void Meow()
    {
        if (meowClip != null && audioSource != null)
            audioSource.PlayOneShot(meowClip, 0.9f);
        if (meowBubble != null)
        {
            meowBubble.text = "Miyav!";
            meowBubble.gameObject.SetActive(true);
            bubbleUntil = Time.time + 1.8f;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (tailPivot != null)
            tailPivot.localRotation = Quaternion.Euler(-22f, Mathf.Sin(Time.time * 3.6f) * 20f, 0f);

        Camera cam = mainCam;
        if (meowBubble != null)
        {
            bool show = Time.time < bubbleUntil;
            if (meowBubble.gameObject.activeSelf != show)
                meowBubble.gameObject.SetActive(show);
        }

        meowTimer -= dt;
        proxCooldown -= dt;
        Transform playerT = gameRef != null && gameRef.player != null ? gameRef.player.transform : (cam != null ? cam.transform : null);
        if (playerT != null && proxCooldown <= 0f && Vector3.Distance(transform.position, playerT.position) < 3.2f)
        {
            Meow();
            proxCooldown = 8f;
            meowTimer = Random.Range(12f, 20f);
        }
        else if (meowTimer <= 0f)
        {
            Meow();
            meowTimer = Random.Range(12f, 20f);
        }

        if (pauseTimer > 0f)
        {
            pauseTimer -= dt;
            if (headPivot != null)
                headPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.9f) * 32f, 0f);
            if (pauseTimer <= 0f)
                PickNextTarget();
            return;
        }

        if (headPivot != null)
            headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, Quaternion.identity, dt * 5f);

        walkTimeout -= dt;
        Vector3 toTarget = targetPoint - transform.position;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;
        if (dist < 0.35f || walkTimeout <= 0f)
        {
            pauseTimer = Random.Range(3f, 6f);
            return;
        }

        Vector3 dir = toTarget / dist;
        float step = walkSpeed * dt;
        if (Physics.SphereCast(transform.position + Vector3.up * 0.35f, 0.20f, dir, out _, step + 0.35f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            pauseTimer = Random.Range(3f, 6f);
            return;
        }

        transform.forward = Vector3.Slerp(transform.forward, dir, Mathf.Min(1f, dt * 6f));
        transform.position += dir * step;
    }
}
