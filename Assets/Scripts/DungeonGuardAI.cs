using TMPro;
using UnityEngine;

public sealed class DungeonGuardAI : MonoBehaviour
{
    public static DungeonGuardAI Active { get; private set; }

    public enum State { Patrol, Chase, KnockedOut }

    public Transform weapon;
    public Light warning;
    public TMP_Text callout;
    public Vector3 patrolStart = new Vector3(4.20f, 0f, 5.50f);
    public Vector3 patrolEnd = new Vector3(2.60f, 0f, -13.50f);

    public int StoneHits { get; private set; }
    public bool KnockedOut => StoneHits >= 2;
    public State CurrentState { get; private set; } = State.Patrol;
    public string PendingNotice { get; set; }
    public bool PendingGrantSword { get; set; }

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly Color FlashTint = new Color(1.0f, 0.22f, 0.20f, 1.0f);

    Collider bodyCol;
    Renderer bodyRen;
    MaterialPropertyBlock mpb;
    bool flashActive;

    Vector3 waypoint;
    Quaternion rest;
    Quaternion fallRot;
    Vector3 fallOrigin;
    float pauseAtEnd;
    float windup;
    float recovery;
    float chaseMemory;
    float staggerTimer;
    float flashTimer;
    float fall;
    float calloutUntil;

    void OnEnable() => Active = this;

    void OnDisable()
    {
        if (Active == this) Active = null;
    }

    public void Init()
    {
        bodyCol = GetComponent<Collider>();
        bodyRen = GetComponent<Renderer>();
        if (mpb == null) mpb = new MaterialPropertyBlock();

        transform.position = patrolStart;
        waypoint = patrolEnd;
        if (weapon != null)
        {
            weapon.gameObject.SetActive(true);
            rest = weapon.localRotation;
        }
        if (bodyCol != null) bodyCol.enabled = true;
        if (warning != null) warning.enabled = false;
        if (callout != null) callout.gameObject.SetActive(false);

        StoneHits = 0;
        CurrentState = State.Patrol;
        pauseAtEnd = 0f;
        windup = 0f;
        recovery = 0f;
        chaseMemory = 0f;
        staggerTimer = 0f;
        flashTimer = 0f;
        fall = 0f;
        PendingNotice = null;
        PendingGrantSword = false;
        ClearFlash();
    }

    void ApplyFlash()
    {
        if (bodyRen == null) return;
        mpb.SetColor(BaseColorId, FlashTint);
        mpb.SetColor(ColorId, FlashTint);
        bodyRen.SetPropertyBlock(mpb);
        flashActive = true;
    }

    void ClearFlash()
    {
        if (!flashActive || bodyRen == null) return;
        bodyRen.SetPropertyBlock(null);
        flashActive = false;
    }

    void ShowCallout(string text, float duration)
    {
        if (callout == null) return;
        callout.text = text;
        callout.gameObject.SetActive(true);
        calloutUntil = Time.time + duration;
    }

    public void HitByStone(Vector3 hitPoint, Vector3 hitNormal)
    {
        if (KnockedOut) return;

        StoneHits++;
        GetComponent<HarputActor>()?.React(KnockedOut);
        flashTimer = 0.26f;
        ApplyFlash();
        windup = 0f;
        if (warning != null) warning.enabled = false;
        if (weapon != null) weapon.localRotation = rest;

        if (StoneHits < 2)
        {
            AudioManager.Instance?.PlayHit();
            BloodSplatterPool.Spawn(hitPoint, hitNormal, 13);
            staggerTimer = 0.65f;
            MoveClamped(transform.position - transform.forward * 0.32f);
            CurrentState = State.Chase;
            chaseMemory = 4.0f;
            ShowCallout("Ah! (1/2)", 2.0f);
            PendingNotice = "Gardiyana taş isabet etti! (1/2)  •  Bir taş daha fırlat [Q]";
        }
        else
        {
            CurrentState = State.KnockedOut;
            AudioManager.Instance?.PlayKnockout();
            BloodSplatterPool.Spawn(hitPoint, hitNormal, 22);
            if (callout != null) callout.gameObject.SetActive(false);
            if (weapon != null) weapon.gameObject.SetActive(false);
            if (bodyCol != null) bodyCol.enabled = false;
            fallOrigin = transform.position;
            fallRot = transform.rotation;
            fall = 0f;
            PendingGrantSword = true;
        }
    }

    public void Tick(HarputEscape game, float dt)
    {
        if (flashTimer > 0f)
        {
            flashTimer -= dt;
            if (flashTimer <= 0f) ClearFlash();
        }

        if (KnockedOut)
        {
            if (!GetComponent<HarputActor>() && fall < 1f)
            {
                fall = Mathf.Min(1f, fall + dt * 2.2f);
                transform.rotation = fallRot * Quaternion.Euler(90f * fall * fall, 0f, 0f);
                transform.position = fallOrigin + Vector3.up * (0.24f * fall);
            }
            return;
        }

        if (callout != null)
        {
            bool show = Time.time < calloutUntil;
            if (callout.gameObject.activeSelf != show)
                callout.gameObject.SetActive(show);
        }

        if (staggerTimer > 0f)
        {
            staggerTimer -= dt;
            return;
        }

        Vector3 p = game.player.transform.position;
        Vector3 here = transform.position;
        Vector3 d = p - here;
        d.y = 0f;

        if (game.CellOpen && game.InDungeon)
        {
            float sightRange = (game.player.Crouching ? 5.2f : 7.4f) * game.Difficulty.SpeedAndSight;
            float dist = d.magnitude;
            bool inCone = dist < 1.55f * game.Difficulty.SpeedAndSight || (dist < sightRange && Vector3.Dot(transform.forward, d.normalized) > 0.38f);
            bool clearLos = inCone && !Physics.Linecast(here + Vector3.up * 1.35f, p + Vector3.up * 1.15f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            if (clearLos)
            {
                if (CurrentState != State.Chase)
                {
                    CurrentState = State.Chase;
                    ShowCallout("Dur orada!", 2.0f);
                }
                chaseMemory = 2.4f;
            }
            else if (CurrentState == State.Chase)
            {
                chaseMemory -= dt;
                if (chaseMemory <= 0f)
                    CurrentState = State.Patrol;
            }
        }
        else if (CurrentState == State.Chase)
        {
            CurrentState = State.Patrol;
        }

        recovery -= dt;
        if (windup > 0f)
        {
            windup -= dt;
            if (windup <= 0f)
            {
                if (warning != null) warning.enabled = false;
                if (weapon != null) weapon.localRotation = rest;
                if (game.InDungeon && d.magnitude < 2.25f && Vector3.Dot(transform.forward, d.normalized) > 0.2f)
                    game.Hurt(15f, here);
                recovery = 1.15f;
            }
            return;
        }

        if (CurrentState == State.Chase)
        {
            if (!HarputActor.Face(transform, d, dt, true)) return;
            if (d.magnitude < 1.85f)
            {
                if (recovery <= 0f)
                {
                    windup = 0.55f;
                    GetComponent<HarputActor>()?.Attack(windup);
                    if (warning != null) warning.enabled = true;
                    if (weapon != null) weapon.localRotation = Quaternion.Euler(-24f, 0f, 0f);
                }
                return;
            }
            MoveClamped(Vector3.MoveTowards(here, new Vector3(p.x, 0f, p.z), 2.45f * dt * game.Difficulty.SpeedAndSight));
        }
        else
        {
            if (pauseAtEnd > 0f)
            {
                pauseAtEnd -= dt;
                return;
            }
            Vector3 toWp = waypoint - here;
            toWp.y = 0f;
            if (toWp.magnitude < 0.15f)
            {
                waypoint = waypoint == patrolStart ? patrolEnd : patrolStart;
                pauseAtEnd = 1.1f;
                return;
            }
            if (!HarputActor.Face(transform, toWp, dt, false)) return;
            MoveClamped(Vector3.MoveTowards(here, waypoint, 1.42f * dt * game.Difficulty.SpeedAndSight));
        }
    }

    void MoveClamped(Vector3 next)
    {
        next.x = Mathf.Clamp(next.x, -1.05f, 7.85f);
        next.y = 0f;
        next.z = Mathf.Clamp(next.z, -22.8f, 8.2f);
        transform.position = next;
    }
}
