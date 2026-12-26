using UnityEngine;

// Input is sampled once per rendered frame by HarputEscape.Update.
public sealed class CombatSystem
{
    readonly PlayerController player;
    readonly Transform sword;
    readonly Quaternion rest;
    readonly Vector3 grip;
    float queuedUntil = -1;
    float readyAt;
    public const float Swing = .42f;
    public const float Contact = .19f;
    public static float Arc(float age)
    {
        if (age < .10f) return Mathf.SmoothStep(0,-1,age/.10f);
        if (age < .26f) return Mathf.SmoothStep(-1,1,(age-.10f)/.16f);
        return Mathf.SmoothStep(1,0,(age-.30f)/.12f);
    }
    public bool Blocking { get; private set; }

    public CombatSystem(PlayerController player, Transform sword)
    {
        this.player = player;
        this.sword = sword;
        rest = sword.localRotation;
        grip = sword.localPosition;
    }

    public bool Step(bool armed, bool pressed, bool defend)
    {
        if (!armed) queuedUntil = -1;
        else if (pressed) queuedUntil = Time.time + .15f;

        Blocking = armed && defend && player.Stamina >= 12;
        bool strike = !Blocking && Time.time <= queuedUntil && Time.time >= readyAt
                      && player.Spend(15, Swing);
        if (strike)
        {
            queuedUntil = -1;
            readyAt = Time.time + Swing;
        }
        float arc = Arc(Time.time - readyAt + Swing);
        float swingWeight = Mathf.SmoothStep(0,1,(Time.time-readyAt+Swing)/.075f)
                          * Mathf.SmoothStep(0,1,(readyAt-Time.time)/.1f);
        sword.localPosition = Blocking ? new Vector3(.39f,-.15f,.68f) :
            Vector3.Lerp(grip,new Vector3(.21f,-.15f,.62f) +
                new Vector3(.09f,.09f,0)*Mathf.Max(0,-arc) +
                new Vector3(-.32f,-.045f,.04f)*Mathf.Max(0,arc),swingWeight);
        sword.localRotation = Blocking ? Quaternion.Euler(8,0,88) :
            Quaternion.Slerp(rest,arc < 0 ? Quaternion.Euler(24,15,-42) : Quaternion.Euler(77,-36,68), Mathf.Abs(arc));
        return strike;
    }

    public bool Parry(Vector3 attacker)
    {
        Vector3 direction = attacker - player.transform.position;
        direction.y = 0;
        return Blocking && Vector3.Dot(player.transform.forward,direction.normalized) >= Mathf.Cos(70*Mathf.Deg2Rad)
               && player.Spend(12,.25f);
    }
}
