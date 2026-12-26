using UnityEngine;

public class GuardAI : MonoBehaviour
{
    public Transform weapon;
    public Light warning;
    public Vector3 patrolEnd;
    public int Health { get; private set; }
    public bool Dead => Health <= 0;
    public bool Winding => windup > 0;
    public bool Alert => alert && !Dead;
    public virtual bool Boss => false;
    protected virtual int MaxHealth => 60;
    protected virtual float Telegraph => .55f;
    protected virtual float Damage => 14;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly Color FlashTint = new Color(1.0f, 0.22f, 0.20f, 1.0f);

    Collider bodyCollider;
    Renderer bodyRenderer;
    MaterialPropertyBlock mpb;
    bool flashActive;
    float flashTimer;

    Vector3 start, target;
    Quaternion rest;
    float windup, recovery, fall;
    bool alert;
    float turnCooldown;

    public int FullHealth { get; private set; }
    HarputActor actor;

    public void Init(float healthFactor = 1)
    {
        Health = FullHealth = Mathf.RoundToInt(MaxHealth * healthFactor);
        actor = GetComponent<HarputActor>();
        start = transform.position;
        target = patrolEnd;
        rest = weapon.localRotation;
        bodyCollider = GetComponent<Collider>();
        bodyRenderer = GetComponent<Renderer>();
        if (mpb == null) mpb = new MaterialPropertyBlock();
        flashTimer = 0f;
        ClearFlash();
    }

    void ClearFlash()
    {
        if (!flashActive || bodyRenderer == null) return;
        bodyRenderer.SetPropertyBlock(null);
        flashActive = false;
    }

    public bool Behind(Vector3 p) => !Boss && !alert && !Dead &&
        Vector3.Dot(transform.forward, (p - transform.position).normalized) < -.42f;

    public void Hit(int amount)
    {
        if (Dead) return;
        Health = Mathf.Max(0, Health - amount);
        actor?.React(Dead);
        alert = true;
        BloodSplatterPool.Spawn(transform.position + Vector3.up * 1.25f, -transform.forward, Dead ? 22 : 14);
        if (bodyRenderer != null)
        {
            mpb.SetColor(BaseColorId, FlashTint);
            mpb.SetColor(ColorId, FlashTint);
            bodyRenderer.SetPropertyBlock(mpb);
            flashActive = true;
            flashTimer = 0.22f;
        }
        if (!Dead) return;
        BloodPuddlePool.Spawn(transform.position, Boss ? 1.75f : 1.35f);
        warning.enabled = false;
        weapon.gameObject.SetActive(false);
        if (bodyCollider != null) bodyCollider.enabled = false;
        start = transform.position;
        rest = transform.rotation;
    }

    public void Tick(HarputEscape game, float dt)
    {
        if (flashTimer > 0f)
        {
            flashTimer -= dt;
            if (flashTimer <= 0f) ClearFlash();
        }
        if (Dead)
        {
            if (!actor && fall < 1f)
            {
                fall = Mathf.Min(1, fall + dt * 2);
                transform.rotation = rest * Quaternion.Euler(90 * fall * fall, 0, 0);
                transform.position = start + Vector3.up * (.24f * fall);
            }
            return;
        }
        Vector3 p=game.player.transform.position, here=transform.position;
        Vector3 d=p-here;
        d.y=0;
        if (game.InMosqueSafeZone(p))
        {
            alert = false;
            if (windup > 0)
            {
                windup = 0;
                warning.enabled = false;
                weapon.localRotation = rest;
            }
        }
        bool visible=game.CombatZone(Boss) && !game.InMosqueSafeZone(p) && !Physics.Linecast(here+Vector3.up,p+Vector3.up,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float range=Boss?3.45f:2.3f;
        if (!visible || d.magnitude>(Boss?11:8)*game.Difficulty.SpeedAndSight) alert=false;
        else if (Boss || (d.magnitude<5*game.Difficulty.SpeedAndSight && Vector3.Dot(d.normalized,transform.forward)>.35f)) alert=true;
        recovery-=dt;
        turnCooldown-=dt;
        if (windup>0)
        {
            windup-=dt;
            if (windup<=0)
            {
                warning.enabled=false;
                weapon.localRotation=rest;
                if (Boss) AudioManager.Instance?.PlayBossSwing();
                if (visible && d.magnitude<range && Vector3.Dot(transform.forward,d.normalized)>.25f)
                    game.Hurt(Damage, here);
                recovery=Boss?1.35f:1;
            }
            return;
        }
        if (!alert && Boss) target=start;
        else if (!alert && Vector3.Distance(here,target)<.1f) target=target==start?patrolEnd:start;
        var heading=alert?d:target-here;
        heading.y=0;
        if (heading.sqrMagnitude<.001f) return;
        if (!HarputActor.Face(transform, heading, dt, alert)) return;
        if (alert && d.magnitude<range-.35f)
        {
            if (recovery<=0)
            {
                windup=Telegraph;
                actor?.Attack(Telegraph);
                warning.enabled=true;
                weapon.localRotation=Quaternion.Euler(-24,0,0);
            }
            return;
        }
        float step=dt*game.Difficulty.SpeedAndSight*(alert?2.4f:1.12f)*(game.CastleAwakened?1.35f:1f);
        Vector3 next=Vector3.MoveTowards(here,here+heading,step);
        if (!game.InMosqueSafeZone(next) && !Physics.SphereCast(here+Vector3.up,.32f,heading.normalized,out _,step+.04f))
            transform.position=next;
        else if (!alert && turnCooldown <= 0)
        {
            target=target==start?patrolEnd:start;
            turnCooldown=1.2f;
        }
    }
}
