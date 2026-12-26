using UnityEngine;

public sealed class MosqueNPC : MonoBehaviour
{
    [System.Serializable]
    public struct VerseEntry
    {
        [TextArea(2, 4)] public string turkishText;
        public string surahReference;
        public AudioClip recitationClip;
    }

    public VerseEntry[] verses = DefaultVerses();
    public Transform torsoPivot;
    public Transform headPivot;
    int lastIndex = -1;
    Vector3 baseTorsoScale = Vector3.one;
    Quaternion baseHeadRot = Quaternion.identity;
    float talkUntil;

    public int LastIndex => lastIndex;

    void Awake()
    {
        if (torsoPivot != null) baseTorsoScale = torsoPivot.localScale;
        if (headPivot != null) baseHeadRot = headPivot.localRotation;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        float t = Time.time;

        if (torsoPivot != null)
        {
            float breathe = 1f + 0.015f * Mathf.Sin(t * 1.3f);
            torsoPivot.localScale = new Vector3(baseTorsoScale.x, baseTorsoScale.y * breathe, baseTorsoScale.z);
        }
        if (headPivot != null)
        {
            float mult = t < talkUntil ? 1.55f : 1.0f;
            float nod = Mathf.Sin(t * 1.25f) * 3.0f * mult;
            float roll = Mathf.Sin(t * 0.70f) * 1.8f;
            headPivot.localRotation = baseHeadRot * Quaternion.Euler(nod, 0f, roll);
        }
    }

    public static VerseEntry[] DefaultVerses()
    {
        return new VerseEntry[]
        {
            new VerseEntry
            {
                turkishText = "Şüphesiz güçlükle beraber bir kolaylık vardır. Gerçekten, güçlükle beraber bir kolaylık vardır.",
                surahReference = "İnşirah Suresi, 5-6"
            },
            new VerseEntry
            {
                turkishText = "Ey iman edenler! Sabır ve namazla Allah'tan yardım dileyin. Şüphesiz Allah sabredenlerle beraberdir.",
                surahReference = "Bakara Suresi, 153"
            },
            new VerseEntry
            {
                turkishText = "Allah, bir kimseyi ancak gücünün yettiği şeyle yükümlü kılar.",
                surahReference = "Bakara Suresi, 286"
            },
            new VerseEntry
            {
                turkishText = "Gevşemeyin, hüzünlenmeyin. Eğer gerçekten iman etmiş kimseler iseniz üstün olan sizlersiniz.",
                surahReference = "Âl-i İmrân Suresi, 139"
            },
            new VerseEntry
            {
                turkishText = "Kim Allah'a tevekkül ederse, O kendisine yeter.",
                surahReference = "Talâk Suresi, 3"
            },
            new VerseEntry
            {
                turkishText = "Sabredin; çünkü Allah sabredenlerle beraberdir.",
                surahReference = "Enfâl Suresi, 46"
            }
        };
    }

    public string Recite()
    {
        if (verses == null || verses.Length == 0)
            verses = DefaultVerses();

        int idx = Random.Range(0, verses.Length);
        if (verses.Length > 1 && idx == lastIndex)
            idx = (idx + Random.Range(1, verses.Length)) % verses.Length;

        lastIndex = idx;
        talkUntil = Time.time + 5.0f;
        VerseEntry entry = verses[idx];
        if (entry.recitationClip != null)
            AudioManager.Instance?.PlayRecitation(entry.recitationClip);

        return "“" + entry.turkishText + "”\n<color=#FFD181>— " + entry.surahReference + "</color>";
    }
}
