using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[RequireComponent(typeof(HarputEscape))]
public sealed class HarputHud : MonoBehaviour
{
    public Canvas canvas;
    public Font source;
    public TMP_FontAsset ActiveFont => font;

    HarputEscape g;
    TMP_FontAsset font;

    TMP_Text task, gameClock, dawnCaption, lifeValue, staminaValue;
    TMP_Text prompt, notice, equipment, controls, story, storyHint, boss, marker, corner;
    TMP_Text fermanText, endTitle, endBody;
    GameObject statusRoot, clockRoot, pauseRoot, crosshair;
    GameObject mainMenuRoot, menuControlsRoot, fermanRoot, letterboxRoot, endRoot;
    Image life, lifeGhost, stamina, enemy;
    RectTransform hourHand, minuteHand;
    Texture2D heartTex, boltTex, dialTex;
    Sprite heartSprite, boltSprite, dialSprite;

    float shownLife = 100f, ghostLife = 100f, shownStamina = 100f;
    float helpUntil, inventoryUntil;
    int prevLife = -1, prevStamina = -1, prevClockMins = -1, prevBossHp = -1;
    int prevStoneCount = -1, prevKeyCount = -1, prevMarkerDist = -1, prevMarkerEdge = -1, prevEndMode = -1;
    bool prevBossWind, prevArmed, prevTorchOn, prevHasSword, prevMarkerLeft;
    string prevTask, prevRegion, prevPrompt, prevNotice, prevDialogue, prevFerman;

    static readonly Color Ink = new Color(0.025f, 0.042f, 0.068f, 0.92f);
    static readonly Color PanelDark = new Color(0.032f, 0.044f, 0.066f, 0.94f);
    static readonly Color BorderGold = new Color(0.88f, 0.69f, 0.34f, 0.62f);
    static readonly Color BorderCrimson = new Color(0.95f, 0.28f, 0.18f, 0.90f);
    static readonly Color BorderSoft = new Color(0.95f, 0.76f, 0.42f, 0.32f);
    static readonly Color Ruby = new Color(0.86f, 0.16f, 0.16f, 1f);
    static readonly Color RubyGhost = new Color(1.00f, 0.78f, 0.56f, 0.85f);
    static readonly Color Emerald = new Color(0.14f, 0.85f, 0.73f, 1f);
    static readonly Color LowStamina = new Color(0.96f, 0.52f, 0.14f, 1f);
    const string Gold = "#FFD181";
    GameObject menuCard, difficultyRoot;
    RectTransform upperLid, lowerLid;
    CanvasGroup messages, fade;
    TMP_Text guardSpeech;
    public Transform[] inscriptions;
    public string[] inscriptionText;
    TMP_Text[] signs;
    CatAI cat;
    TMP_Text meow;

    void PlaceSign(TMP_Text label, Vector3 position, bool visible)
    {
        var cam = g.view;
        var p = cam.WorldToScreenPoint(position);
        float distance = Vector3.Distance(cam.transform.position,position);
        visible &= p.z > 0 && distance < 12;
        if (visible && Physics.Linecast(cam.transform.position,position,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            visible = (hit.point-position).sqrMagnitude < .12f;
        label.gameObject.SetActive(visible);
        if (!visible) return;
        label.rectTransform.position = p;
        label.fontSize = Mathf.Clamp(110f/distance,18,46);
    }

    RectTransform Rect(string title, Transform parent, float x, float y, float w, float h)
    {
        var t = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
        t.SetParent(parent, false);
        t.localScale = Vector3.one;
        t.sizeDelta = new Vector2(w, h);
        t.anchoredPosition = new Vector2(x, y);
        return t;
    }

    Image BoxPanel(string title, Transform parent, float x, float y, float w, float h, Color bg, Color borderColor, float borderThick = 1.6f)
    {
        var t = Rect(title, parent, x, y, w, h);
        var img = t.gameObject.AddComponent<Image>();
        img.color = bg;
        img.raycastTarget = false;
        Frame(t,borderColor,borderThick);
        return img;
    }

    void Frame(RectTransform parent, Color color, float thickness)
    {
        for (int i=0;i<4;i++)
        {
            bool vertical = i<2;
            float end = i%2;
            var t = Rect("Kenar",parent,0,0,vertical?thickness:0,vertical?0:thickness);
            t.anchorMin = vertical ? new Vector2(end,0) : new Vector2(0,end);
            t.anchorMax = vertical ? new Vector2(end,1) : new Vector2(1,end);
            t.pivot = vertical ? new Vector2(end,.5f) : new Vector2(.5f,end);
            t.anchoredPosition = Vector2.zero;
            var line = t.gameObject.AddComponent<Image>();
            line.color = color;
            line.raycastTarget = false;
        }
    }

    TMP_Text MakeText(string title, Transform parent, float x, float y, float w, float h, int size, TextAlignmentOptions align = TextAlignmentOptions.Center, bool autoSize = false)
    {
        var l = Rect(title, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        l.font = font;
        l.fontSize = size;
        l.enableAutoSizing = autoSize;
        if (autoSize)
        {
            l.fontSizeMax = size;
            l.fontSizeMin = Mathf.Round(size * 0.78f);
        }
        l.characterSpacing = 0.2f;
        l.lineSpacing = 4f;
        l.extraPadding = true;
        l.isOrthographic = true;
        l.textWrappingMode = TextWrappingModes.Normal;
        l.alignment = align;
        l.raycastTarget = false;
        return l;
    }

    TMP_Text Label(string title, float x, float y, float w, float h, int size, bool autoSize = false)
    {
        var bg = BoxPanel(title, canvas.transform, x, y, w, h, Ink, BorderSoft, 1.5f);
        return MakeText("Metin", bg.transform, 0, 0, w - 40, h - 18, size, TextAlignmentOptions.Center, autoSize);
    }

    Image SimpleBar(TMP_Text label, float width, float y = -28)
    {
        var bg = Rect("Can", label.transform.parent, 0, y, width, 12);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.color = new Color(0.26f, 0.08f, 0.09f);
        bgImg.raycastTarget = false;
        var fill = Rect("Kalan", bg, -width / 2, 0, width, 12);
        fill.pivot = new Vector2(0, 0.5f);
        fill.anchoredPosition = Vector2.left * width / 2;
        var img = fill.gameObject.AddComponent<Image>();
        img.color = new Color(0.94f, 0.18f, 0.14f);
        img.raycastTarget = false;
        return img;
    }

    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude;
    }

    Sprite CreateIcon(int size, out Texture2D tex, System.Func<float, float, float> alphaFn)
    {
        tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float a = Mathf.Clamp01(alphaFn(nx, ny));
                byte ab = (byte)Mathf.RoundToInt(a * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, ab);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    void BuildIcons()
    {
        // High-resolution 256x256 smooth anti-aliased icons (zero pixelation!)
        heartSprite = CreateIcon(256, out heartTex, (x, y) =>
        {
            float sx = Mathf.Abs(x) * 1.18f;
            float sy = y * 1.18f + 0.08f;
            float l = Mathf.Sqrt((sx - 0.36f) * (sx - 0.36f) + (sy - 0.24f) * (sy - 0.24f)) - 0.42f;
            float d = l;
            if (sy < 0.24f)
            {
                float tri = SegDist(new Vector2(sx, sy), new Vector2(0f, -0.78f), new Vector2(0.75f, 0.14f));
                float inside = (sx * (0.14f - (-0.78f)) - (sy + 0.78f) * 0.75f) <= 0f ? -1f : 1f;
                d = Mathf.Min(d, inside * tri);
            }
            return Mathf.Clamp01(0.5f - d * 36f);
        });

        boltSprite = CreateIcon(256, out boltTex, (x, y) =>
        {
            Vector2 p = new Vector2(x, y);
            float d1 = SegDist(p, new Vector2(0.16f, 0.76f), new Vector2(-0.30f, 0.04f)) - 0.12f;
            float d2 = SegDist(p, new Vector2(-0.30f, 0.04f), new Vector2(0.24f, 0.08f)) - 0.10f;
            float d3 = SegDist(p, new Vector2(0.24f, 0.08f), new Vector2(-0.18f, -0.76f)) - 0.11f;
            float d = Mathf.Min(d1, Mathf.Min(d2, d3));
            return Mathf.Clamp01(0.5f - d * 40f);
        });

        dialSprite = CreateIcon(256, out dialTex, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float ring = 0.5f - (Mathf.Abs(r - 0.86f) - 0.065f) * 44f;
            float dot = 0.5f - (r - 0.08f) * 44f;
            float a = Mathf.Max(ring, dot);
            for (int i = 0; i < 12; i++)
            {
                float ang = i * 30f * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Sin(ang), Mathf.Cos(ang));
                float inner = (i % 3 == 0) ? 0.60f : 0.68f;
                float tick = SegDist(new Vector2(x, y), dir * inner, dir * 0.78f) - (i % 3 == 0 ? 0.038f : 0.024f);
                a = Mathf.Max(a, 0.5f - tick * 44f);
            }
            return a;
        });
    }

    void BuildStatusCluster()
    {
        var card = BoxPanel("Durum", canvas.transform, -754f, 450f, 376f, 148f, PanelDark, BorderGold, 2f);
        statusRoot = card.gameObject;
        BoxPanel("İç Çerçeve", card.transform, 0, 0, 364f, 136f, new Color(0, 0, 0, 0), BorderSoft, 1f);

        var hBadge = BoxPanel("Can Rozet", card.transform, -154f, 33f, 42f, 42f, new Color(0.24f, 0.06f, 0.07f, 0.95f), BorderGold, 1.4f);
        var hIcon = Rect("Kalp", hBadge.transform, 0, 0, 28f, 28f).gameObject.AddComponent<Image>();
        hIcon.sprite = heartSprite;
        hIcon.color = new Color(0.98f, 0.30f, 0.28f);
        hIcon.raycastTarget = false;

        var hTrack = BoxPanel("Can Çubuğu", card.transform, -8f, 33f, 224f, 22f, new Color(0.11f, 0.04f, 0.05f, 0.98f), BorderGold, 1.4f);
        var hGhost = Rect("Hasar İzi", hTrack.transform, -108f, 0, 216f, 14f);
        hGhost.pivot = new Vector2(0, 0.5f);
        hGhost.anchoredPosition = Vector2.left * 108f;
        lifeGhost = hGhost.gameObject.AddComponent<Image>();
        lifeGhost.color = RubyGhost;
        lifeGhost.raycastTarget = false;

        var hFill = Rect("Kalan Can", hTrack.transform, -108f, 0, 216f, 14f);
        hFill.pivot = new Vector2(0, 0.5f);
        hFill.anchoredPosition = Vector2.left * 108f;
        life = hFill.gameObject.AddComponent<Image>();
        life.color = Ruby;
        life.raycastTarget = false;

        var hSheen = Rect("Parıltı", hTrack.transform, 0, 4f, 216f, 4f).gameObject.AddComponent<Image>();
        hSheen.color = new Color(1f, 1f, 1f, 0.14f);
        hSheen.raycastTarget = false;

        lifeValue = MakeText("Can Değer", card.transform, 142f, 33f, 70f, 36f, 25, TextAlignmentOptions.Center);
        lifeValue.fontStyle = FontStyles.Bold;
        lifeValue.color = new Color(1f, 0.92f, 0.88f);

        var sBadge = BoxPanel("Güç Rozet", card.transform, -154f, -33f, 42f, 42f, new Color(0.05f, 0.16f, 0.18f, 0.95f), BorderGold, 1.4f);
        var sIcon = Rect("Şimşek", sBadge.transform, 0, 0, 28f, 28f).gameObject.AddComponent<Image>();
        sIcon.sprite = boltSprite;
        sIcon.color = new Color(0.26f, 0.96f, 0.86f);
        sIcon.raycastTarget = false;

        var sTrack = BoxPanel("Dayanıklılık Çubuğu", card.transform, -8f, -33f, 224f, 22f, new Color(0.04f, 0.10f, 0.12f, 0.98f), BorderGold, 1.4f);
        var sFill = Rect("Kalan Güç", sTrack.transform, -108f, 0, 216f, 14f);
        sFill.pivot = new Vector2(0, 0.5f);
        sFill.anchoredPosition = Vector2.left * 108f;
        stamina = sFill.gameObject.AddComponent<Image>();
        stamina.color = Emerald;
        stamina.raycastTarget = false;

        var sSheen = Rect("Parıltı", sTrack.transform, 0, 4f, 216f, 4f).gameObject.AddComponent<Image>();
        sSheen.color = new Color(1f, 1f, 1f, 0.14f);
        sSheen.raycastTarget = false;

        staminaValue = MakeText("Güç Değer", card.transform, 142f, -33f, 70f, 36f, 25, TextAlignmentOptions.Center);
        staminaValue.fontStyle = FontStyles.Bold;
        staminaValue.color = new Color(0.86f, 0.99f, 0.96f);

        var cCard = BoxPanel("Saat Paneli", canvas.transform, 568f, 450f, 196f, 148f, PanelDark, BorderGold, 2f);
        clockRoot = cCard.gameObject;
        BoxPanel("İç Çerçeve", cCard.transform, 0, 0, 184f, 136f, new Color(0, 0, 0, 0), BorderSoft, 1f);

        var dialRect = Rect("Kadran", cCard.transform, 0, 38f, 50f, 50f);
        var dialImg = dialRect.gameObject.AddComponent<Image>();
        dialImg.sprite = dialSprite;
        dialImg.color = new Color(1f, 0.84f, 0.48f);
        dialImg.raycastTarget = false;

        hourHand = Rect("Akrep", dialRect, 0, 0, 3.5f, 12f);
        hourHand.pivot = new Vector2(0.5f, 0.1f);
        var hhImg = hourHand.gameObject.AddComponent<Image>();
        hhImg.color = new Color(1f, 0.86f, 0.52f);
        hhImg.raycastTarget = false;

        minuteHand = Rect("Yelkovan", dialRect, 0, 0, 2.5f, 18f);
        minuteHand.pivot = new Vector2(0.5f, 0.1f);
        var mhImg = minuteHand.gameObject.AddComponent<Image>();
        mhImg.color = new Color(1f, 0.46f, 0.24f);
        mhImg.raycastTarget = false;

        gameClock = MakeText("Saat", cCard.transform, 0, -8f, 176f, 38f, 30);
        gameClock.fontStyle = FontStyles.Bold;
        gameClock.color = new Color(1f, 0.91f, 0.69f);

        dawnCaption = MakeText("Şafak Alt", cCard.transform, 0, -46f, 180f, 32f, 21);
        dawnCaption.fontStyle = FontStyles.Bold;
        dawnCaption.color = new Color(0.92f, 0.87f, 0.76f);
        dawnCaption.text = "Şafak 06:00";
    }

    Button MakeStyledButton(Transform parent, string objName, string text, float x, float y, float w, float h, int fontSize, UnityEngine.Events.UnityAction onClick, bool primary = false)
    {
        var r = Rect(objName, parent, x, y, w, h);
        var img = r.gameObject.AddComponent<Image>();
        img.color = primary ? new Color(0.28f, 0.18f, 0.08f, 0.96f) : new Color(0.10f, 0.12f, 0.17f, 0.96f);
        img.raycastTarget = true;

        Frame(r,primary ? new Color(1,.77f,.38f) : BorderGold,primary?3:2);

        var btn = r.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = img.color;
        img.color = Color.white;
        colors.highlightedColor = primary ? new Color(0.42f, 0.27f, 0.11f, 1f) : new Color(0.22f, 0.19f, 0.13f, 1f);
        colors.pressedColor = new Color(0.50f, 0.34f, 0.13f, 1f);
        colors.selectedColor = colors.highlightedColor;
        btn.colors = colors;
        btn.onClick.AddListener(onClick);

        var lbl = MakeText("Etiket", r, 0, 0, w - 24f, h - 10f, fontSize);
        lbl.text = text;
        lbl.fontStyle = FontStyles.Bold;
        lbl.color = new Color(1f, 0.94f, 0.80f);
        lbl.raycastTarget = false;
        return btn;
    }

    void BuildMainMenu()
    {
        var bgRect = Rect("MainMenu", canvas.transform, 0, 0, 1920f, 1080f);
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        var bgImg = bgRect.gameObject.AddComponent<Image>();
        bgImg.color = new Color(0.01f, 0.02f, 0.04f, 0.32f);
        bgImg.raycastTarget = false;
        mainMenuRoot = bgRect.gameObject;

        var card = BoxPanel("AnaMenuKutu", bgRect, -385f, 0f, 680f, 560f, Ink, BorderGold, 2f);
        menuCard = card.gameObject;
        card.raycastTarget = true;
        BoxPanel("İç Çerçeve", card.transform, 0, 0, 658f, 538f, Color.clear, BorderSoft, 1f);

        var title = MakeText("Başlık", card.transform, 0, 178f, 648f, 100f, 42);
        title.fontStyle = FontStyles.Bold;
        title.text = "HARPUT'TAN KAÇIŞ • 1122";
        title.color = new Color(1f, 0.94f, 0.82f);

        var sub = MakeText("AltBaşlık", card.transform, 0, 112f, 560f, 44f, 24);
        sub.fontStyle = FontStyles.Bold;
        sub.text = "Ş A F A K   S Ö K M E D E N";
        sub.color = new Color(1f, 0.82f, 0.48f);

        var desc = MakeText("Açıklama", card.transform, 0, 54f, 600f, 74f, 22);
        desc.color = new Color(0.84f, 0.86f, 0.90f);
        desc.text = "Zindandan kurtul, üç anahtarı bul ve şafak sökmeden\nHarput Kalesi'nin surlarından şehre in.";

        MakeStyledButton(card.transform, "Btn_OyunaBasla", "Oyuna Başla", 0f, -46f, 420f, 68f, 28, () => g.StartFromMainMenu(), true);
        MakeStyledButton(card.transform, "Btn_Kontroller", "Kontroller", 0f, -130f, 420f, 64f, 26, () => g.MenuControlsOpen = !g.MenuControlsOpen);
        MakeStyledButton(card.transform, "Btn_Cikis", "Çıkış", 0f, -210f, 420f, 60f, 25, g.QuitGame);
        menuControlsRoot = ControlCard(bgRect, true).gameObject;
    }

    RectTransform ControlCard(Transform parent, bool menu)
    {
        var card = BoxPanel("Kontroller", parent, 0, 0, 866, 890, PanelDark, BorderGold, 2).rectTransform;
        MakeText("Başlık",card,0,389,720,58,34).text = "<b><color=#FFD181>HARPUT   /   KONTROLLER</color></b>";
        string[] keys = { "W A S D","Shift","Ctrl","Space","E","Q","Sol Tık","Sağ Tık","1 / 2","V","F","G","ESC","K" };
        string[] actions = { "Hareket","Koş","Eğil","Zıpla","Etkileşim / Konuş / Kapı Aç / Kılıcı Al",
            "Taş Fırlat (2 İsabetle Bayılt)","Saldır","Blok","Meşale / Kılıç","1./3. Şahıs Kamera",
            "Meşale Yak","Envanter","Duraklat / Diyalog Kapat","Kontroller" };
        for (int i = 0; i < keys.Length; i++)
        {
            float y = 321 - i * 49;
            var badge = BoxPanel("Tuş",card,-288,y,154,38,new Color(.18f,.13f,.08f),BorderSoft,1);
            MakeText("Kısayol",badge.transform,0,0,150,36,23).text = "<b><color=#FFD181>[" + keys[i] + "]</color></b>";
            MakeText("Eylem",card,100,y,552,43,25,TextAlignmentOptions.Left).text = actions[i];
        }
        if (menu) MakeStyledButton(card,"Btn_GeriDon","Geri Dön",0,-385,268,55,24,()=>g.MenuControlsOpen=false,true);
        else MakeText("Kapat",card,0,-385,500,52,24).text = "[K]  Kapat";
        card.gameObject.SetActive(false);
        return card;
    }

    void BuildDifficulty()
    {
        var root = Rect("Zorluk", canvas.transform,0,0,0,0);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.gameObject.AddComponent<Image>().color = new Color(.015f,.025f,.045f,.64f);
        difficultyRoot = root.gameObject;
        MakeText("Başlık",root,0,300,980,74,48).text = "<b>ZORLUK SEÇİMİ</b>";
        string[] names = { "KOLAY", "ORTA", "ZOR" };
        string[] detail = { "125 can\n%35 daha az hasar\n%20 daha yavaş muhafızlar",
            "100 can\nStandart hasar ve hız\nStandart görüş mesafesi",
            "90 can\n%40 daha fazla hasar\n%20 daha hızlı muhafızlar" };
        for (int i=0; i<3; i++)
        {
            var mode = (DifficultyManager.Mode)i;
            bool normal = i==1;
            var c = MakeStyledButton(root, names[i], "", (i-1)*463,0,430,444,24,()=>g.ChooseDifficulty(mode),normal);
            MakeText("Seviye",c.transform,0,135,406,68,40).text = "<b><color=#FFD181>"+names[i]+"</color></b>";
            MakeText("Süre",c.transform,0,66,400,48,26).text = "<b>Şafağa " + (6-i) + " dakika</b>";
            MakeText("Özellik",c.transform,0,-30,408,135,24).text = detail[i];
            MakeText("Bilgi",c.transform,0,-147,404,68,22).text = "<color=#FFD181>" +
                (normal ? "ÖNERİLEN" : i==0 ? "Görüş mesafesi %20 kısa" : "Görüş mesafesi %20 uzun\nKomutan canı +%30") + "</color>";
        }
        difficultyRoot.SetActive(false);
        upperLid = Lid(1);
        lowerLid = Lid(0);
    }

    RectTransform Lid(int y)
    {
        var t = Rect("Göz kapağı",canvas.transform,0,0,0,0);
        t.anchorMin = new Vector2(0,y);
        t.anchorMax = new Vector2(1,y);
        t.pivot = new Vector2(.5f,y);
        t.gameObject.AddComponent<Image>().color = Color.black;
        return t;
    }

    void BuildPauseMenu()
    {
        var bgRect = Rect("PauseMenu", canvas.transform, 0, 0, 1920f, 1080f);
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        var bgImg = bgRect.gameObject.AddComponent<Image>();
        bgImg.color = new Color(0.01f, 0.02f, 0.04f, 0.74f);
        bgImg.raycastTarget = true;
        pauseRoot = bgRect.gameObject;

        var card = BoxPanel("Kutu", bgRect, 0, 0, 620f, 500f, PanelDark, BorderGold, 2.5f);
        card.raycastTarget = true;
        BoxPanel("İç Çerçeve", card.transform, 0, 0, 600f, 480f, new Color(0, 0, 0, 0), BorderSoft, 1.2f);

        var title = MakeText("Başlık", card.transform, 0, 168f, 560f, 120f, 24);
        title.text = "<color=#FFD181>1 1 2 2   •   H A R P U T   K A L E S İ</color>\n<size=42><b>OYUN DURAKLATILDI</b></size>";

        MakeStyledButton(card.transform, "Btn_DevamEt", "Devam Et", 0f, 38f, 440f, 68f, 27, () => g.SetPaused(false), true);
        MakeStyledButton(card.transform, "Btn_YenidenBaslat", "Yeniden Başlat", 0f, -52f, 440f, 66f, 26, () => g.RestartGame());
        MakeStyledButton(card.transform, "Btn_OyundanCik", "Oyundan Çık", 0f, -142f, 440f, 66f, 26, () => g.QuitGame());

        pauseRoot.SetActive(false);
    }

    void BuildFermanBanner()
    {
        var panel = BoxPanel("FermanUyari", canvas.transform, 0f, 268f, 1260f, 124f, new Color(0.14f, 0.03f, 0.02f, 0.94f), BorderCrimson, 2.6f);
        fermanRoot = panel.gameObject;
        BoxPanel("İç Çerçeve", panel.transform, 0, 0, 1244f, 108f, new Color(0, 0, 0, 0), BorderGold, 1.2f);
        fermanText = MakeText("Metin", panel.transform, 0, 0, 1200f, 96f, 24);
        fermanText.color = new Color(1f, 0.92f, 0.78f);
        fermanRoot.SetActive(false);
    }

    void BuildLetterbox()
    {
        var root = Rect("Letterbox", canvas.transform, 0, 0, 1920f, 1080f);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.sizeDelta = Vector2.zero;
        letterboxRoot = root.gameObject;

        var top = Rect("UstBant", root, 0, 0, 0, 112f);
        top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.pivot = new Vector2(0.5f, 1);
        var ti = top.gameObject.AddComponent<Image>(); ti.color = Color.black; ti.raycastTarget = false;

        var bot = Rect("AltBant", root, 0, 0, 0, 112f);
        bot.anchorMin = new Vector2(0, 0); bot.anchorMax = new Vector2(1, 0); bot.pivot = new Vector2(0.5f, 0);
        var bi = bot.gameObject.AddComponent<Image>(); bi.color = Color.black; bi.raycastTarget = false;

        var sub = MakeText("Altyazi", bot, 0, 56f, 1600f, 70f, 25);
        sub.fontStyle = FontStyles.Italic;
        sub.color = new Color(1f, 0.90f, 0.72f);
        sub.text = "Harput Kalesi ardında çökerken şafak sökmeye başladı...";
        letterboxRoot.SetActive(false);
    }

    void BuildEndScreen()
    {
        var bgRect = Rect("EndScreen", canvas.transform, 0, 0, 1920f, 1080f);
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        var bgImg = bgRect.gameObject.AddComponent<Image>();
        bgImg.color = new Color(.02f,.027f,.045f,.24f);
        bgImg.raycastTarget = true;
        endRoot = bgRect.gameObject;

        var card = BoxPanel("BitisKutu", bgRect, 0, 0, 780f, 470f, PanelDark, BorderGold, 2.5f);
        card.raycastTarget = true;
        BoxPanel("İç Çerçeve", card.transform, 0, 0, 758f, 448f, new Color(0, 0, 0, 0), BorderSoft, 1.2f);

        endTitle = MakeText("Başlık", card.transform, 0, 146f, 700f, 78f, 38);
        endTitle.fontStyle = FontStyles.Bold;
        endTitle.color = new Color(1f, 0.85f, 0.50f);

        endBody = MakeText("Özet", card.transform, 0, 22f, 700f, 150f, 24);
        endBody.color = new Color(0.92f, 0.92f, 0.94f);

        MakeStyledButton(card.transform, "Btn_TekrarOyna", "Tekrar Oyna", -165f, -142f, 290f, 66f, 25, () => g.RestartGame(), true);
        MakeStyledButton(card.transform, "Btn_AnaMenu", "Ana Menü", 165f, -142f, 290f, 66f, 25, () => g.ReturnToMainMenu());
        endRoot.SetActive(false);
    }

    void EnsureEventSystemAndRaycaster()
    {
        if (canvas.GetComponent<GraphicRaycaster>() == null)
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        if (EventSystem.current == null && FindAnyObjectByType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }
    }

    void Start()
    {
        g = GetComponent<HarputEscape>();
        EnsureEventSystemAndRaycaster();

        // Explicit crisp Overlay Canvas setup
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = false;
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        font = TMP_FontAsset.CreateFontAsset(source, 72, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048);
        font.TryAddCharacters("QWXqwxABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZabcçdefgğhıijklmnoöprsştuüvyzÂâÎîÛû0123456789•’'\"“”—-;:,.!?()[]/|<>+%= ");
        if (font.atlasTextures != null)
        {
            for (int i = 0; i < font.atlasTextures.Length; i++)
            {
                if (font.atlasTextures[i] == null) continue;
                font.atlasTextures[i].filterMode = FilterMode.Bilinear;
                font.atlasTextures[i].anisoLevel = 1;
            }
        }

        Shader sdfShader = Shader.Find("TextMeshPro/Mobile/Distance Field");
        if (sdfShader == null) sdfShader = Shader.Find("TextMeshPro/Distance Field");
        if (sdfShader != null && font.material != null)
        {
            font.material.shader = sdfShader;
            ShaderUtilities.GetShaderPropertyIDs();
            font.material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.0f);
            font.material.DisableKeyword("OUTLINE_ON");
            font.material.DisableKeyword("UNDERLAY_ON");
            ShaderUtilities.UpdateShaderRatios(font.material);
        }

        signs = new TMP_Text[inscriptions?.Length ?? 0];
        for (int i=0;i<signs.Length;i++)
        {
            var sign = signs[i] = MakeText("Kitabe",canvas.transform,0,0,332,80,28);
            sign.text = inscriptionText[i];
            sign.fontStyle = FontStyles.Bold;
            sign.color = new Color(1,.86f,.55f);
        }
        cat = FindAnyObjectByType<CatAI>();
        if (cat)
        {
            meow = MakeText("Kedi",canvas.transform,0,0,228,55,24);
            cat.meowBubble = meow;
            meow.gameObject.SetActive(false);
        }
        BuildIcons();
        BuildStatusCluster();

        task = Label("Görev", 0, 450f, 854f, 142f, 23, true);
        corner = Label("Yardım", 813f, 472f, 232f, 76f, 24);
        corner.fontStyle = FontStyles.Bold;
        boss = Label("Komutan", 0, 326f, 760f, 100f, 27);
        enemy = SimpleBar(boss, 680f, -28f);
        marker = Label("Yön", 0, 0, 142f, 60f, 25);
        marker.fontStyle = FontStyles.Bold;
        var strip = BoxPanel("Etkileşim", canvas.transform, 0, 0, 454, 76, new Color(.02f,.03f,.05f,.81f),BorderGold,1.4f);
        var sr = strip.rectTransform;
        sr.anchorMin = sr.anchorMax = sr.pivot = new Vector2(.5f,0);
        sr.anchoredPosition = new Vector2(0,36);
        prompt = MakeText("Metin",sr,0,0,428,68,25,TextAlignmentOptions.Center,true);
        notice = Label("Bildirim", 0, -210, 1110, 80, 26, true);
        messages = notice.transform.parent.gameObject.AddComponent<CanvasGroup>();
        guardSpeech = MakeText("Gardiyan",canvas.transform,0,0,320,52,26);
        guardSpeech.fontStyle = FontStyles.Bold;
        guardSpeech.gameObject.SetActive(false);
        if (g.dungeonGuard) g.dungeonGuard.callout = guardSpeech;
        story = Label("Diyalog", 0, -284f, 1500f, 278f, 26, true);
        story.rectTransform.anchoredPosition = new Vector2(0, 12f);
        story.rectTransform.sizeDelta = new Vector2(1456f, 222f);
        storyHint = MakeText("Kapat İpucu", story.transform.parent, 565f, -110f, 340f, 36f, 22, TextAlignmentOptions.Right);
        storyHint.fontStyle = FontStyles.Bold;
        storyHint.color = new Color(0.90f, 0.81f, 0.63f);
        storyHint.text = "[ESC / E]  Kapat";

        equipment = Label("Envanter", 0, -317, 1240, 78, 25);
        controls = ControlCard(canvas.transform,false).GetComponentInChildren<TMP_Text>(true);
        var chRect = Rect("Nişangâh", canvas.transform, 0, 0, 6f, 6f);
        var chImg = chRect.gameObject.AddComponent<Image>();
        chImg.color = new Color(1f, 0.90f, 0.68f, 0.72f);
        chImg.raycastTarget = false;
        crosshair = chRect.gameObject;

        foreach (var graphic in canvas.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        BuildFermanBanner();
        BuildLetterbox();
        BuildPauseMenu();
        BuildMainMenu();
        BuildDifficulty();
        BuildEndScreen();
        fade = canvas.gameObject.AddComponent<CanvasGroup>();
        corner.text = "[K]   Kontroller";
        inventoryUntil = 0f;
        Show(equipment, false);
        shownLife = ghostLife = g.Life;
        shownStamina = g.player.Stamina;
    }

    void OnDestroy()
    {
        if (heartSprite != null) Destroy(heartSprite);
        if (boltSprite != null) Destroy(boltSprite);
        if (dialSprite != null) Destroy(dialSprite);
        if (heartTex != null) Destroy(heartTex);
        if (boltTex != null) Destroy(boltTex);
        if (dialTex != null) Destroy(dialTex);
        if (!font) return;
        foreach (var a in font.atlasTextures) Destroy(a);
        Destroy(font.material);
        Destroy(font);
    }

    static void Show(TMP_Text t, bool show) => t.transform.parent.gameObject.SetActive(show);
    static string Slot(bool active, string s) => active ? "<color=" + Gold + ">" + s + "</color>" : s;
    static string FormatMMSS(float secs)
    {
        int total = Mathf.Max(0, Mathf.RoundToInt(secs));
        return $"{total / 60:00}:{total % 60:00}";
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        var screenRect = ((RectTransform)canvas.transform).rect;
        var strip = (RectTransform)prompt.transform.parent;
        float margin = 36f / Mathf.Max(.25f,canvas.scaleFactor);
        strip.anchoredPosition = new Vector2(0,Mathf.Min(margin,screenRect.height*.1f));
        float leftEdge = screenRect.xMin, right = screenRect.xMax;
        float top = screenRect.yMax-90;
        statusRoot.GetComponent<RectTransform>().anchoredPosition = new Vector2(leftEdge+206, top);
        clockRoot.GetComponent<RectTransform>().anchoredPosition = new Vector2(right-116, top);
        ((RectTransform)corner.transform.parent).anchoredPosition = new Vector2(right-352,top+22);
        var quest = (RectTransform)task.transform.parent;
        quest.anchoredPosition = new Vector2(0,top);
        float width = Mathf.Clamp(screenRect.width-970,510,854);
        quest.sizeDelta = new Vector2(width,142);
        task.rectTransform.sizeDelta = new Vector2(width-40,124);
        ((RectTransform)boss.transform.parent).anchoredPosition = new Vector2(0,top-135);
        var phase = g.Phase;

        if (mainMenuRoot != null) mainMenuRoot.SetActive(phase == HarputEscape.GamePhase.MainMenu);
        menuCard.SetActive(!g.MenuControlsOpen);
        menuControlsRoot.SetActive(g.MenuControlsOpen);
        difficultyRoot.SetActive(phase == HarputEscape.GamePhase.Difficulty);
        bool waking = phase == HarputEscape.GamePhase.Waking;
        upperLid.gameObject.SetActive(waking);
        lowerLid.gameObject.SetActive(waking);
        if (waking)
        {
            float t = g.WakeTime;
            float open = Mathf.SmoothStep(0,1,(t-.12f)/.74f) - .82f * Mathf.Exp(-Mathf.Pow((t-1.06f)/.13f,2));
            upperLid.sizeDelta = lowerLid.sizeDelta = new Vector2(0, (((RectTransform)canvas.transform).rect.height*.5f+1)*(1-open));
        }
        fade.alpha = g.Playing && !g.Paused ? g.HudAlpha : 1;
        messages.alpha = g.NoticeAlpha;
        if (letterboxRoot != null) letterboxRoot.SetActive(phase == HarputEscape.GamePhase.FinaleCinematic);

        bool playing = phase == HarputEscape.GamePhase.Playing;
        bool isEnd = phase == HarputEscape.GamePhase.Victory || phase == HarputEscape.GamePhase.Defeat;
        if (endRoot != null) endRoot.SetActive(isEnd);

        if (isEnd)
        {
            int mode = phase == HarputEscape.GamePhase.Victory ? 2 : (g.Seconds <= 0 ? 1 : 3);
            if (mode != prevEndMode)
            {
                prevEndMode = mode;
                if (mode == 2)
                {
                    endTitle.text = "KAÇIŞ TAMAMLANDI • 1122";
                    endBody.text = "<color=#FFD181>Kaçış Süresi</color>    " + FormatMMSS(g.ElapsedSeconds)
                        + "\n<color=#FFD181>Şafağa Kalan</color>    " + FormatMMSS(g.Seconds)
                        + "\n<color=#FFD181>Seçilen Zorluk</color>    " + g.Difficulty.Label;
                }
                else if (mode == 1)
                {
                    endTitle.text = "ŞAFAK SÖKTÜ";
                    endBody.text = "Güneş doğdu! Kral ordusuyla Harput Kalesi'ne ulaştı, kaçamadın...";
                }
                else
                {
                    endTitle.text = "YENİLDİN";
                    endBody.text = "Muhafızlara yenik düştün. Tekrar dene ve şafak sökmeden kaç!";
                }
            }
        }
        else prevEndMode = -1;

        if (playing && !g.Paused && Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
            helpUntil = Time.time < helpUntil ? 0f : Time.time + 5f;
        if (playing && !g.Paused && Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
            inventoryUntil = Time.time < inventoryUntil ? 0f : Time.time + 5f;

        bool paused = playing && g.Paused;
        bool speaking = playing && g.Speaking && !paused;
        bool help = playing && !paused && !speaking && Time.time < helpUntil;
        bool showWorld = playing && !paused && !help && !speaking;
        for (int i=0;i<signs.Length;i++)
            PlaceSign(signs[i],inscriptions[i].position,showWorld && inscriptions[i].gameObject.activeInHierarchy);
        if (cat && meow.gameObject.activeSelf) PlaceSign(meow,cat.transform.position+Vector3.up*.78f,showWorld);
        if (guardSpeech.gameObject.activeSelf) PlaceSign(guardSpeech,g.dungeonGuard.transform.position+Vector3.up*2.35f,showWorld);

        if (pauseRoot != null) pauseRoot.SetActive(paused);
        Show(controls, help);
        if (help && controls.transform.parent.GetSiblingIndex()!=canvas.transform.childCount-1) controls.transform.parent.SetAsLastSibling();
        Show(corner, playing && !paused);
        Show(task, playing && !paused);
        if (statusRoot != null) statusRoot.SetActive(playing && !paused);
        if (clockRoot != null) clockRoot.SetActive(playing && !paused);
        Show(equipment, playing && !paused && !help && !speaking && Time.time < inventoryUntil);
        Show(prompt, !speaking && playing && !paused && !help && g.Prompt != null);
        Show(notice, playing && !paused && !help && g.Notice != null);
        Show(story, speaking && !help);
        if (fermanRoot != null)
        {
            string fm = g.FermanNotice;
            bool showFm = playing && !paused && fm != null;
            fermanRoot.SetActive(showFm);
            if (showFm && fm != prevFerman) { prevFerman = fm; fermanText.text = fm; }
        }
        if (speaking && g.Dialogue != prevDialogue)
        {
            prevDialogue = g.Dialogue;
            story.text = prevDialogue;
        }
        Show(boss, playing && !paused && g.BossNear);
        Show(marker, false);
        if (crosshair != null) crosshair.SetActive(playing && !paused && !help && !speaking);

        if (!playing) return;
        if (prevLife < 0) shownLife = ghostLife = g.Life;

        shownLife = Mathf.Lerp(shownLife, g.Life, 1f - Mathf.Exp(-10f * dt));
        ghostLife = ghostLife > shownLife ? Mathf.MoveTowards(ghostLife, shownLife, 38f * dt) : shownLife;
        shownStamina = Mathf.Lerp(shownStamina, g.player.Stamina, 1f - Mathf.Exp(-12f * dt));

        life.transform.localScale = new Vector3(Mathf.Clamp01(shownLife / g.Difficulty.Health), 1f, 1f);
        lifeGhost.transform.localScale = new Vector3(Mathf.Clamp01(ghostLife / g.Difficulty.Health), 1f, 1f);
        int curLife = Mathf.CeilToInt(g.Life);
        if (curLife != prevLife) { prevLife = curLife; lifeValue.text = curLife.ToString(); }

        stamina.transform.localScale = new Vector3(Mathf.Clamp01(shownStamina / 100f), 1f, 1f);
        stamina.color = Color.Lerp(LowStamina, Emerald, Mathf.Clamp01((shownStamina - 15f) / 30f));
        int curStam = Mathf.CeilToInt(g.player.Stamina);
        if (curStam != prevStamina) { prevStamina = curStam; staminaValue.text = curStam.ToString(); }

        float elapsed = g.ElapsedSeconds;
        int mins = Mathf.Clamp(Mathf.FloorToInt(elapsed * 60f / g.Difficulty.Duration + .0001f), 0,60);
        if (mins != prevClockMins)
        {
            prevClockMins = mins;
            gameClock.text = mins >= 60 ? "06:00" : $"05:{mins:00}";
        }
        float frac = elapsed / g.Difficulty.Duration;
        minuteHand.localRotation = Quaternion.Euler(0f, 0f, -frac * 360f);
        hourHand.localRotation = Quaternion.Euler(0f, 0f, -(150f + frac * 30f));

        string curRegion = g.Region;
        string curTask = g.TaskText();
        if (curTask != prevTask || curRegion != prevRegion)
        {
            prevTask = curTask;
            prevRegion = curRegion;
            task.text = "<size=24><b><color=" + Gold + ">Güncel Görev   •   " + curRegion + "</color></b></size>\n<size=24>" + curTask + "</size>";
        }

        if (g.boss.Health != prevBossHp || g.boss.Winding != prevBossWind)
        {
            prevBossHp = g.boss.Health;
            prevBossWind = g.boss.Winding;
            boss.text = (prevBossWind ? "<color=#FF6655>Kale Muhafız Komutanı</color>" : "Kale Muhafız Komutanı") + "    " + prevBossHp + " / " + g.boss.FullHealth + "\n";
            enemy.transform.localScale = new Vector3((float)prevBossHp / g.boss.FullHealth, 1f, 1f);
        }

        bool curArmed = g.Armed, curTorch = g.torch.IsTorchOn, curSword = g.HasSword;
        int curStones = g.StoneCount, curKeys = g.KeyCount;
        if (curArmed != prevArmed || curTorch != prevTorchOn || curSword != prevHasSword || curStones != prevStoneCount || curKeys != prevKeyCount)
        {
            prevArmed = curArmed; prevTorchOn = curTorch; prevHasSword = curSword; prevStoneCount = curStones; prevKeyCount = curKeys;
            equipment.text = Slot(!curArmed, "[1] Meşale" + (curTorch ? " •" : "")) + "    |    " +
                Slot(curArmed, curSword ? "[2] Kılıç" : "<color=#8E99A8>[2] Kılıç</color>") + "    |    " +
                (curStones > 0 ? "<color=#FFD181>Taş: " + curStones + "</color>" : "<color=#8E99A8>Taş: 0</color>") + "    |    Anahtar " + curKeys + "/3";
        }

        if (g.Prompt != prevPrompt) { prevPrompt = g.Prompt; prompt.text = prevPrompt; }
        if (g.Notice != prevNotice) { prevNotice = g.Notice; notice.text = prevNotice; }

        if (paused || speaking || g.InDungeon || help || g.Prompt != null || g.BossNear) return;
        Vector3 goal = g.Waypoint(), point = g.view.WorldToViewportPoint(goal);
        float dist = Vector3.Distance(goal, g.player.transform.position);
        if (dist < 1.8f) return;
        Show(marker, true);
        bool edge = point.z < 0 || point.x < 0.06f || point.x > 0.94f;
        bool left = point.z < 0 ? point.x > 0.5f : point.x < 0.5f;
        var screen = ((RectTransform)canvas.transform).rect;
        ((RectTransform)marker.transform.parent).anchoredPosition = new Vector2(
            edge ? (left ? -1 : 1) * (screen.width / 2 - 80) : (point.x - 0.5f) * screen.width,
            edge ? 0 : Mathf.Clamp((point.y - 0.5f) * screen.height + 134, -320, 250));
        int dInt = Mathf.RoundToInt(dist);
        int eInt = edge ? 1 : 0;
        if (dInt != prevMarkerDist || eInt != prevMarkerEdge || left != prevMarkerLeft)
        {
            prevMarkerDist = dInt; prevMarkerEdge = eInt; prevMarkerLeft = left;
            marker.text = Slot(true, (edge ? (left ? "<  " : ">  ") : "") + dInt + " m");
        }
    }
}
