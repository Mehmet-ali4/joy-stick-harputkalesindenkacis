using UnityEngine;

// Animation never drives the collision root. AI and CharacterController own movement.
[DefaultExecutionOrder(120)]
public sealed class HarputActor : MonoBehaviour
{
    public Animator rig;
    public Transform handWeapon;
    public Renderer cameraBody;
    public Transform equipped;
    public Renderer[] firstPerson;
    PlayerController player;
    Transform leftFoot, rightFoot, hips;
    Quaternion leftBootBind, rightBootBind;
    Transform torch, hand;
    Vector3 torchPosition;
    Quaternion torchRotation;
    bool inHand;
    Vector3 previous;
    float busy, sole, cutStart = -10, pace;
    Transform upper, forearm;
    Quaternion facing;
    HarputEscape game;
    bool down;
    string state;
    SkinnedMeshRenderer[] skins;
    MaterialPropertyBlock tint;
    float flash;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        previous = transform.position;
        rig.applyRootMotion = false;
        game = FindAnyObjectByType<HarputEscape>();
        facing = transform.rotation;
        upper = rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
        forearm = rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
        hand = rig.GetBoneTransform(HumanBodyBones.RightHand);
        if (player)
        {
            torch = player.GetComponentInChildren<TorchController>(true).transform;
            torchPosition = torch.localPosition;
            torchRotation = torch.localRotation;
        }
        leftFoot = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
        rightFoot = rig.GetBoneTransform(HumanBodyBones.RightFoot);
        hips = rig.GetBoneTransform(HumanBodyBones.Hips);
        sole = Mathf.Max(.06f, rig.leftFeetBottomHeight);
        skins = rig.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (player)
        {
            foreach (var skin in skins)
            {
                if (!skin.name.Contains("çarık")) continue;
                var bones = skin.bones;
                var bind = skin.sharedMesh.bindposes;
                leftBootBind = bind[System.Array.IndexOf(bones,leftFoot)].rotation;
                rightBootBind = bind[System.Array.IndexOf(bones,rightFoot)].rotation;
                break;
            }
        }
        tint = new MaterialPropertyBlock();
        if (cameraBody) cameraBody.forceRenderingOff = true;
    }

    void Play(string next, float fade = .12f)
    {
        if (state == next) return;
        state = next;
        rig.CrossFadeInFixedTime(next, fade, 0, 0);
    }

    public static bool Face(Transform actor, Vector3 heading, float dt, bool chase)
    {
        heading.y = 0;
        if (heading.sqrMagnitude < .001f) return false;
        var target = Quaternion.LookRotation(heading);
        actor.rotation = Quaternion.RotateTowards(actor.rotation,target,dt*(chase ? 420f : 240f));
        return Vector3.Dot(actor.forward,heading.normalized) > .88f;
    }

    public void Attack(float lead = CombatSystem.Contact)
    {
        if (!down) cutStart = Time.time + lead - CombatSystem.Contact;
    }

    // Steer the two arm segments, retaining their animated lengths and wrist twist.
    void Cut(float age)
    {
        float mix = Mathf.SmoothStep(0,1,age/.085f)*Mathf.SmoothStep(0,1,(CombatSystem.Swing-age)/.12f);
        float arc = CombatSystem.Arc(age);
        float t = (arc+1)*.5f;
        Vector3 arm = Vector3.Slerp(new Vector3(.65f,.28f,.65f),new Vector3(-.54f,-.57f,.66f),t);
        Vector3 reach = Vector3.Slerp(new Vector3(.05f,.82f,.55f),new Vector3(-.72f,-.42f,.66f),t);
        Quaternion frame = rig.transform.rotation;
        Vector3 aim = Vector3.Lerp(new Vector3(.64f,.72f,.33f),new Vector3(-.89f,-.29f,.42f),t);
        AimBone(upper,forearm.position,frame*arm,mix);
        AimBone(forearm,hand.position,frame*reach,mix);
        AimBone(hand,hand.position+handWeapon.up,frame*aim,mix);
    }

    static void AimBone(Transform bone, Vector3 tip, Vector3 direction, float weight)
    {
        var change = Quaternion.FromToRotation(tip-bone.position,direction);
        bone.rotation = Quaternion.Slerp(Quaternion.identity,change,weight)*bone.rotation;
    }

    public void React(bool fatal)
    {
        if (down) return;
        down = fatal;
        cutStart = -10;
        rig.speed = 1;
        busy = Time.time + .4f;
        Play(fatal ? "Knockout" : "TakeHit", .07f);
        if (!player)
        {
            tint.SetColor("_BaseColor",new Color(1,.23f,.2f));
            foreach (var s in skins) s.SetPropertyBlock(tint);
            flash = .2f;
        }
    }

    void AlignBoot(Transform foot, Quaternion bind)
    {
        if (bind == default) return;
        var basis = rig.transform.rotation;
        var toe = Quaternion.Inverse(basis) * (foot.rotation * bind * Vector3.forward);
        float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(toe.y,-1,1))*Mathf.Rad2Deg,-48f,68f);
        foot.rotation = basis * Quaternion.Euler(pitch,0,0) * Quaternion.Inverse(bind);
    }

    void LateUpdate()
    {
        if (flash > 0 && (flash -= Time.deltaTime) <= 0)
            foreach (var s in skins) s.SetPropertyBlock(null);

        if (player)
        {
            bool third = cameraBody.enabled;
            foreach (var s in skins) s.enabled = third;
            foreach (var r in firstPerson) r.enabled = !third;
            bool swinging = Time.time >= cutStart && Time.time < cutStart + CombatSystem.Swing;
            handWeapon.gameObject.SetActive(third && (equipped.gameObject.activeSelf || swinging) && !down);
            if (third)
            {
                var forward = transform.forward;
                var tip = (Vector3.up + .53f * forward).normalized;
                torch.SetPositionAndRotation(hand.position + .28f * tip + .07f * forward,
                    Quaternion.FromToRotation(Vector3.up,tip));
            }
            else if (inHand) torch.SetLocalPositionAndRotation(torchPosition,torchRotation);
            inHand = third;
        }
        else if (down) handWeapon.gameObject.SetActive(false);

        Vector3 delta = transform.position - previous;
        previous = transform.position;
        delta.y = 0;
        float age = Time.time - cutStart;
        bool cutting = !down && age >= 0 && age < CombatSystem.Swing;
        if (player)
        {
            bool moveFacing = player.MovingOnGround && delta.sqrMagnitude > .0000001f && !cutting && !game.Blocking;
            if (!cameraBody.enabled) facing = transform.rotation;
            else if (!player.IsAirborne || cutting)
            {
                var look = moveFacing ? Quaternion.LookRotation(delta) : transform.rotation;
                facing = Quaternion.RotateTowards(facing,look,(cutting ? 1000 : 560)*Time.deltaTime);
            }
            rig.transform.rotation = facing;
            if (!down)
            {
                AlignBoot(leftFoot,leftBootBind);
                AlignBoot(rightFoot,rightBootBind);
            }
        }
        if (!down && Time.time >= busy && Time.deltaTime > 0)
        {
            float speed = Mathf.Min(delta.magnitude/Time.deltaTime, 8);
            pace = Mathf.Lerp(pace,speed,1-Mathf.Exp(-24*Time.deltaTime));
            bool jump = player && player.enabled && player.IsAirborne && (state=="Jump" || player.VerticalSpeed>1);
            bool moving = player ? player.MovingOnGround : pace > .15f;
            bool fast = player ? player.Sprinting : pace > (state=="Run" ? 1.74f : 1.88f);
            Play(jump ? "Jump" : !moving ? "Idle" : fast ? "Run" : "Walk");
            rig.speed = jump ? 1.32f : moving ? Mathf.Clamp(pace/(fast ? 3.55f : 1.58f),.55f,1.8f) : 1;
        }
        if (cutting) Cut(age);
        if (!rig.isInitialized || !leftFoot) return;
        float floor = Mathf.Min(leftFoot.position.y,rightFoot.position.y) - sole;
        if (down) floor = Mathf.Min(floor, hips.position.y - .14f * transform.lossyScale.y);
        float shift = transform.position.y - floor;
        rig.transform.position += Vector3.up * Mathf.Clamp(shift,-.08f,.08f);
    }
}
