using UnityEngine;

public sealed class BarrelPuzzleManager : MonoBehaviour
{
    public Transform[] barrels;
    public Light[] buttons;
    public Transform lid;
    public Transform secretDoorHinge;
    public GameObject nicheLight;
    public Collider secretDoorCollider;
    public static readonly string[] Names = { "HİLAL", "KILIÇ", "KULE", "KALKAN" };
    static readonly string[] Clues = {
        "Gece iner dağlara,\nAy doğar bu surlara.\nI. Sembol HİLAL'dir,\nBak kale duvarına.",
        "Kale içi dar olur,\nYiğide dost yâr olur.\nII. Sembol KILIÇ'tır,\nBulanlara yol olur.",
        "Harput bakar ovaya,\nRüzgâr eser havaya.\nIII. Sembol KULE'dir,\nKapı açar dışarıya."
    };
    readonly bool[] seen = new bool[3];
    bool isSolved;
    float doorAngle;
    public Transform[] plates;
    public Renderer[] reliefs;
    readonly float[] pulse = new float[4], depth = new float[4];
    Vector3[] rest;
    MaterialPropertyBlock glow;
    static readonly int Emission = Shader.PropertyToID("_EmissionColor");

    void Awake()
    {
        glow = new MaterialPropertyBlock();
        if (plates != null) rest = System.Array.ConvertAll(plates, p => p ? p.localPosition : Vector3.zero);
    }

    public Vector3 FacePoint(int i)
    {
        if (plates != null && i < plates.Length && plates[i])
            return plates[i].position - plates[i].forward * .05f;
        return buttons[i].transform.parent.position;
    }

    void AnimateButtons()
    {
        if (rest == null || glow == null || reliefs == null) return;
        for (int i = 0; i < rest.Length; ++i)
        {
            if (!plates[i] || i >= reliefs.Length || !reliefs[i]) continue;
            float target = i < Step || pulse[i] > 0 ? 1 : 0;
            pulse[i] -= Time.deltaTime;
            if (depth[i] == target) continue;
            float x = depth[i] = Mathf.MoveTowards(depth[i],target,Time.deltaTime*7);
            plates[i].localPosition = rest[i] + Vector3.forward * (.028f*x);
            glow.SetColor(Emission, new Color(2.5f,1.15f,.24f)*x);
            reliefs[i].SetPropertyBlock(glow);
            buttons[i].intensity = .48f + 1.15f*x;
        }
    }
    public int NextClue => System.Array.IndexOf(seen, false);
    public int Step { get; private set; }
    public bool IsSolved => isSolved;
    public bool Open => isSolved;
    public float DoorAngle => doorAngle;

    public string Inspect(int i)
    {
        seen[i] = true;
        return Clues[i];
    }

    public string Press(int i)
    {
        if (isSolved) return "Mekanizma zaten açık.";
        AudioManager.Instance?.PlayButtonPress();
        Step = i == Step ? Step + 1 : 0;
        pulse[i] = .33f;
        if (Step == 0)
        {
            AudioManager.Instance?.PlayButtonWrong();
            return "Yanlış sıra! Tüm duvar butonları sıfırlandı.";
        }
        if (Step < 3) return Names[i] + "   •   " + Step + " / 3";
        isSolved = true;
        if (lid != null && lid.gameObject.activeSelf) lid.gameObject.SetActive(false);
        if (nicheLight != null) nicheLight.SetActive(true);
        AudioManager.Instance?.PlayMechanismOpen();
        return "Mekanizma açıldı! 2. Anahtar kapağın içinde belirdi.";
    }

    void Update()
    {
        AnimateButtons();
        if (!isSolved || secretDoorHinge == null) return;
        doorAngle = Mathf.MoveTowards(doorAngle, 112f, Time.deltaTime * 150f);
        secretDoorHinge.localRotation = Quaternion.Euler(0f, doorAngle, 0f);
        if (secretDoorCollider != null && secretDoorCollider.enabled && doorAngle >= 40f)
            secretDoorCollider.enabled = false;
    }
}
