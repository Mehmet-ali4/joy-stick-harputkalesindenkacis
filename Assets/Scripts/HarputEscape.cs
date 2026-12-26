using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(50)]
public sealed class HarputEscape : MonoBehaviour
{
    public enum GamePhase { MainMenu, IntroVideo, Difficulty, Waking, Playing, FinaleCinematic, OutroVideo, Victory, Defeat }
    public DifficultyManager Difficulty { get; } = new DifficultyManager();
    public Transform prisonBed;
    public float WakeTime { get; private set; }
    public float NoticeAlpha => Mathf.SmoothStep(0, 1, (noticeEnd - Time.time) / .45f);
    public float HudAlpha => Mathf.SmoothStep(0, 1, ElapsedSeconds / .65f);
    static DifficultyManager.Mode? replay;
    Vector3 wakeEnd;
    Quaternion wakeLook;
    BoxCollider arrival;

    public PlayerController player;
    public TorchController torch;
    public Camera view;
    public Transform wall, sword, dungeonBars, stairBars, gate;
    public Light mortarGlow;
    public Transform[] keys;
    public Transform[] windTrails;
    public Light moon;
    public Transform courtyardEntry, stairEntry, rampartEntry, bridgeTurn;

    public CastleCollapseManager collapseManager;
    public CinematicVideoPlayer videoPlayer;
    public Transform cityArrivalTrigger;

    public GamePhase Phase { get; private set; } = GamePhase.MainMenu;
    public bool Started => (int)Phase >= (int)GamePhase.Playing;
    public bool Playing => Phase == GamePhase.Playing;
    public bool Escaped => Phase == GamePhase.Victory;
    public bool Lost => Phase == GamePhase.Defeat;
    public bool MenuControlsOpen { get; set; }

    public int KeyCount { get; private set; }
    public bool HasSword { get; private set; }
    public bool DungeonGateOpen { get; private set; }
    public bool StairGateOpen { get; private set; }
    public bool GrandGateOpen => gateOpen;
    public bool CastleAwakened => collapseManager != null && collapseManager.Awakened;
    public bool OnRamparts => player.transform.position.z >= rampartEntry.position.z;
    public bool OnMountainStairs => gateOpen && P.x < gateStart.x - 0.5f;
    public string Prompt { get; private set; }
    public string Notice => Time.time < noticeEnd ? notice : null;
    public string FermanNotice => Time.time < fermanEnd ? fermanText : null;
    public string Region => OnMountainStairs ? "HARPUT YOLU" : OnRamparts ? "SURLAR" : InDungeon ? "ZİNDAN" : InSafeZone ? "ULU CAMİ • GÜVENLİ ALAN" : "KALE İÇİ";
    public bool InDungeon => player.transform.position.z < courtyardEntry.position.z;
    public bool InMosqueSafeZone(Vector3 pos) => pos.x >= -27.5f && pos.x <= -2.2f && pos.z >= 50.5f && pos.z <= 71.0f && pos.y < 7.6f;
    public bool InSafeZone => InMosqueSafeZone(P);

    public PrisonerNPC prisoner, elder;
    public MosqueNPC imam;
    public DungeonGuardAI dungeonGuard;
    public Transform elderGrille, lockPin, escapeStone, secondStone, cellDoor;
    Transform Stone => escapeStone ? escapeStone : lockPin;
    public int StoneCount { get; private set; }
    public bool HasStone => StoneCount > 0;
    public bool HasPin => StoneCount > 0;
    public bool CellOpen { get; private set; }
    public bool Paused { get; private set; }
    public bool Speaking => Playing && Time.time < DialogueEnd;
    public string Dialogue { get; private set; }
    public float DialogueEnd { get; private set; }
    public float ElapsedSeconds => Mathf.Clamp(Difficulty.Duration - Seconds, 0, Difficulty.Duration);

    Vector3 cellStart;
    Material originalSky, sky;
    Color nightLight;
    Mesh stoneMesh;
    Material[] stoneMats;
    HarputHud hud;

    string fermanText;
    float fermanEnd;
    float menuTime;
    Vector3 camLocalRestPos;
    Quaternion camLocalRestRot;

    public void CloseDialogue() => DialogueEnd = 0f;

    public void SetPaused(bool pause)
    {
        if (pause && !Playing) return;
        Paused = pause;
        Time.timeScale = pause ? 0f : 1f;
        AudioListener.pause = pause;
        AudioManager.Instance?.SetFootsteps(false, false);
        EnableControls(!pause && Playing);
        Cursor.visible = pause;
        Cursor.lockState = pause ? CursorLockMode.None : (Playing ? CursorLockMode.Locked : CursorLockMode.None);
    }

    public void StartFromMainMenu()
    {
        if (Phase != GamePhase.MainMenu) return;
        MenuControlsOpen = false;
        Phase = GamePhase.IntroVideo;
        if (videoPlayer != null && hud != null)
            videoPlayer.PlayIfAvailable("giris.mp4", hud.canvas, hud.ActiveFont, OpenDifficulty);
        else OpenDifficulty();
    }

    void OpenDifficulty()
    {
        Phase = GamePhase.Difficulty;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ChooseDifficulty(DifficultyManager.Mode mode)
    {
        if (Phase != GamePhase.Difficulty) return;
        Difficulty.Select(mode);
        Life = Difficulty.Health;
        Seconds = Difficulty.Duration;
        boss.Init(Difficulty.BossHealth);
        Phase = GamePhase.Waking;
        WakeTime = 0;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        UpdateExteriorCulling(true);
        wakeEnd = view.transform.parent.TransformPoint(camLocalRestPos);
        wakeLook = view.transform.parent.rotation * camLocalRestRot;
        Rise(0);
    }

    void Rise(float dt)
    {
        WakeTime += dt;
        float t = Mathf.SmoothStep(0, 1, (WakeTime - .64f) / 2.66f);
        Vector3 head = prisonBed ? prisonBed.position + new Vector3(-.61f,.73f,0) : wakeEnd - Vector3.up;
        var sit = head + new Vector3(.78f, .54f, .35f);
        var pos = Vector3.Lerp(Vector3.Lerp(head, sit, t), Vector3.Lerp(sit, wakeEnd, t), t);
        var look = Quaternion.Slerp(Quaternion.Euler(-62,76,-28), wakeLook, Mathf.SmoothStep(0,1,t*1.35f));
        view.transform.SetPositionAndRotation(pos, look);
        Weather(dt);
        if (WakeTime >= 3.3f) BeginGameplay();
    }

    void BeginGameplay()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Paused = false;
        if (view != null)
        {
            view.transform.localPosition = camLocalRestPos;
            view.transform.localRotation = camLocalRestRot;
        }
        Phase = GamePhase.Playing;
        UpdateExteriorCulling(true);
        Notify("Hücrende kapı kilidini kıracak taşları bul (2 adet).");
        EnableControls(true);
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    public void ReturnToMainMenu()
    {
        replay = null;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Paused = false;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void RestartGame()
    {
        replay = Difficulty.Selected;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Paused = false;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Paused = false;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        ReturnToMainMenu();
#else
        Application.Quit();
#endif
    }

    static readonly string[] KeyPrompts = { "[E]  1. Anahtarı al", "[E]  2. Anahtarı al", "[E]  3. Anahtarı al" };
    static readonly string[] ClueTasks = { "Mühürlü fıçıları incele  •  1. ipucu", "Mühürlü fıçıları incele  •  2. ipucu", "Mühürlü fıçıları incele  •  3. ipucu" };
    static readonly string[] StepTasks = {
        "İpuçlarının sırasıyla duvar taşlarına bas  •  0 / 3",
        "İpuçlarının sırasıyla duvar taşlarına bas  •  1 / 3",
        "İpuçlarının sırasıyla duvar taşlarına bas  •  2 / 3",
        "İpuçlarının sırasıyla duvar taşlarına bas  •  3 / 3"
    };
    CameraSwitcher camSwitcher;
    GameObject[] exteriorBackdrop;
    bool exteriorShown = true;

    public StoneItem ThrowStone()
    {
        if (StoneCount <= 0) return null;
        StoneCount--;
        var go = new GameObject("Fırlatılan Taş");
        go.transform.localScale = Vector3.one * 0.78f;
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = stoneMesh;
        var mr = go.AddComponent<MeshRenderer>();
        if (stoneMats != null && stoneMats.Length > 0) mr.sharedMaterials = stoneMats;
        var sc = go.AddComponent<SphereCollider>();
        sc.radius = 0.18f;
        var glowGo = new GameObject("Taş Işığı");
        glowGo.transform.SetParent(go.transform, false);
        glowGo.transform.localPosition = Vector3.up * 0.25f;
        var glow = glowGo.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.shadows = LightShadows.None;
        glow.color = new Color(1f, 0.78f, 0.45f);
        glow.intensity = 1.8f;
        glow.range = 2.0f;

        Vector3 camPos = view.transform.position;
        Vector3 camFwd = view.transform.forward;
        Vector3 spawn = camPos + camFwd * 0.62f + Vector3.down * 0.08f;
        if (Physics.Linecast(camPos, spawn, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            spawn = camPos + camFwd * Mathf.Max(0.15f, hit.distance - 0.18f);
        go.transform.position = spawn;

        Vector3 targetPt = Physics.Raycast(camPos, camFwd, out var aimHit, 24f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            ? aimHit.point
            : camPos + camFwd * 18f;
        Vector3 throwDir = (targetPt - spawn).normalized;

        var item = go.AddComponent<StoneItem>();
        item.Launch(throwDir * 14.5f + Vector3.up * 1.35f, player.Motor);
        AudioManager.Instance?.PlayStoneThrow();
        return item;
    }

    void Tell(string title, string line, float duration)
    {
        Dialogue = "<color=#FFD181>" + title + "</color>\n" + line;
        DialogueEnd = Time.time + duration;
        noticeEnd = 0;
    }

    public BarrelPuzzleManager puzzle;
    public GuardAI[] patrol;
    public BossAI boss;
    public bool Armed => sword.gameObject.activeSelf;
    public float Life { get; private set; } = 100;
    public float Seconds { get; private set; } = 300;
    public bool Blocking => combat != null && combat.Blocking;
    public bool BossNear => boss != null && !boss.Dead && Near(boss.transform.position, 12);
    bool revealed, windy, gateOpen, key2Spawned;
    float windTimer, gust, noticeEnd;
    string notice;
    Vector3 wallStart, gateStart, dungeonStart, stairStart;
    Vector3[] origins;
    CombatSystem combat;
    Vector3 P => player.transform.position;
    public bool CombatZone(bool heavy) => !InSafeZone && (heavy ? (OnRamparts && !OnMountainStairs) :
        !InDungeon && P.z < stairEntry.position.z);

    void Start()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 120;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        hud = GetComponent<HarputHud>();
        if (collapseManager == null) collapseManager = CastleCollapseManager.Instance;
        if (videoPlayer == null) videoPlayer = GetComponent<CinematicVideoPlayer>();
        if (videoPlayer == null) videoPlayer = gameObject.AddComponent<CinematicVideoPlayer>();
        camSwitcher = view.GetComponent<CameraSwitcher>();
        camLocalRestPos = view.transform.localPosition;
        camLocalRestRot = view.transform.localRotation;

        string[] extNames = { "Yamaç 0", "Yamaç 1", "Yamaç 2", "Yamaç 3", "Harput evleri 1", "Harput evleri 2", "Harput evleri 3", "Harput evleri 4" };
        var extList = new System.Collections.Generic.List<GameObject>(extNames.Length);
        for (int i = 0; i < extNames.Length; i++)
        {
            var obj = GameObject.Find(extNames[i]);
            if (obj != null) extList.Add(obj);
        }
        exteriorBackdrop = extList.ToArray();

        originalSky = RenderSettings.skybox;
        sky = new Material(originalSky);
        RenderSettings.skybox = sky;
        nightLight = moon.color;

        cellStart = cellDoor.position;
        wallStart = wall.position;
        gateStart = gate.position;
        stairStart = stairBars.position;
        dungeonStart = dungeonBars.position;
        origins = System.Array.ConvertAll(keys, k => k.position);

        HasSword = false;
        DungeonGateOpen = false;
        StairGateOpen = false;
        if (sword != null) sword.gameObject.SetActive(false);
        combat = new CombatSystem(player, sword);
        foreach (var a in patrol) if (a != null) a.Init();
        boss.Init();
        if (dungeonGuard != null) dungeonGuard.Init();
        if (Stone != null)
        {
            var smf = Stone.GetComponent<MeshFilter>();
            var smr = Stone.GetComponent<MeshRenderer>();
            if (smf != null) stoneMesh = smf.sharedMesh;
            if (smr != null) stoneMats = smr.sharedMaterials;
        }

        Phase = GamePhase.MainMenu;
        EnableControls(false);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        UpdateExteriorCulling(true);
        UpdateMainMenuCamera(0f);
        if (cityArrivalTrigger) arrival = cityArrivalTrigger.GetComponent<BoxCollider>();
        if (replay.HasValue)
        {
            OpenDifficulty();
            ChooseDifficulty(replay.Value);
            replay = null;
        }
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (!sky) return;
        if (RenderSettings.skybox == sky) RenderSettings.skybox = originalSky;
        Destroy(sky);
    }

    void EnableControls(bool on)
    {
        player.enabled = on;
        if (camSwitcher != null) camSwitcher.enabled = on;
        torch.enabled = on;
    }

    void UpdateExteriorCulling(bool force = false)
    {
        if (exteriorBackdrop == null || exteriorBackdrop.Length == 0) return;
        bool show = (Phase == GamePhase.MainMenu || Phase == GamePhase.FinaleCinematic || Phase == GamePhase.Victory) || P.z >= 4.0f || OnMountainStairs;
        if (!force && show == exteriorShown) return;
        exteriorShown = show;
        for (int i = 0; i < exteriorBackdrop.Length; i++)
            if (exteriorBackdrop[i] != null) exteriorBackdrop[i].SetActive(show);
    }

    void UpdateMainMenuCamera(float dt)
    {
        menuTime += dt;
        float t = menuTime;
        Vector3 pos = new Vector3(-42f + Mathf.Sin(t * 0.11f) * 10f, 22f + Mathf.Sin(t * 0.17f) * 1.8f, 24f + Mathf.Cos(t * 0.11f) * 14f);
        Vector3 look = new Vector3(-8f, 8.5f, 64f);
        view.transform.position = pos;
        view.transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);

        sky.SetFloat("_Dawn", 0.34f);
        sky.SetFloat("_Alarm", 0f);
        moon.color = Color.Lerp(nightLight, new Color(1f, 0.56f, 0.28f), 0.38f);
        moon.intensity = 1.45f;
        RenderSettings.fogDensity = .008f;
        RenderSettings.fogColor = new Color(0.32f, 0.34f, 0.48f);
    }

    static void Lift(Transform t, Vector3 start, float height)
    {
        t.position = Vector3.MoveTowards(t.position, start + Vector3.up * height, Time.deltaTime * 4f);
    }

    bool Near(Vector3 point, float radius)
    {
        var d = P - point;
        return Mathf.Abs(d.y) < 2.6f && d.x * d.x + d.z * d.z < radius * radius;
    }

    public void StartFinaleCinematic()
    {
        if (Phase == GamePhase.FinaleCinematic || Phase == GamePhase.OutroVideo || Phase == GamePhase.Victory) return;
        Phase = GamePhase.FinaleCinematic;
        Paused = false;
        DialogueEnd = 0f;
        fermanEnd = 0f;
        EnableControls(false);
        AudioManager.Instance?.SetFootsteps(false, false);
        UpdateExteriorCulling(true);

        if (collapseManager != null && collapseManager.cityArrivalPoint != null)
        {
            player.PlaceSafely(collapseManager.cityArrivalPoint.position + Vector3.up * .03f);
            player.transform.rotation = Quaternion.LookRotation(new Vector3(-16f, 0f, 86f) - new Vector3(P.x, 0f, P.z));
            view.fieldOfView = 54;
            view.transform.position = collapseManager.finaleCamStart.position;
            view.transform.LookAt(collapseManager.finaleLookTarget);
            sword.gameObject.SetActive(false);
            torch.gameObject.SetActive(false);
            collapseManager.StartFinale(this, OnCollapseDone);
        }
        else
        {
            OnCollapseDone();
        }
    }

    void OnCollapseDone()
    {
        sky.SetFloat("_Dawn", 1);
        sky.SetFloat("_Alarm", 0);
        RenderSettings.fogColor = new Color(.91f,.60f,.44f);
        Phase = GamePhase.OutroVideo;
        if (videoPlayer != null && hud != null)
        {
            videoPlayer.PlayIfAvailable("cikis.mp4", hud.canvas, hud.ActiveFont, () =>
            {
                Phase = GamePhase.Victory;
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            });
        }
        else
        {
            Phase = GamePhase.Victory;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    void Update()
    {
        var k = Keyboard.current;
        bool bossActive = boss != null && !boss.Dead && (boss.Alert || BossNear);
        AudioManager.Instance?.TickAudio(InDungeon && Phase == GamePhase.Playing, OnRamparts, bossActive && Playing, InSafeZone, gust);

        if (Phase == GamePhase.MainMenu)
        {
            UpdateMainMenuCamera(Time.unscaledDeltaTime);
            if (MenuControlsOpen && k != null && k.escapeKey.wasPressedThisFrame)
                MenuControlsOpen = false;
            return;
        }
        if (Phase == GamePhase.Difficulty) { UpdateMainMenuCamera(Time.unscaledDeltaTime); return; }
        if (Phase == GamePhase.Waking) { Rise(Time.unscaledDeltaTime); return; }
        if (Phase == GamePhase.IntroVideo || Phase == GamePhase.OutroVideo)
            return;
        if (Phase == GamePhase.FinaleCinematic)
        {
            Weather(Time.deltaTime);
            return;
        }
        if (Phase == GamePhase.Victory || Phase == GamePhase.Defeat)
        {
            if (k != null && k.rKey.wasPressedThisFrame) RestartGame();
            return;
        }

        if (Paused)
        {
            if (k != null && k.escapeKey.wasPressedThisFrame) SetPaused(false);
            return;
        }
        bool suppressUse = false;
        if (Speaking)
        {
            if (k != null && (k.escapeKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame))
            {
                CloseDialogue();
                suppressUse = true;
            }
        }
        else if (k != null && k.escapeKey.wasPressedThisFrame)
        {
            SetPaused(true);
            return;
        }

        float dt = Time.deltaTime;
        if (P.y < -10.6f || (!gateOpen && P.y < -3f))
        {
            Vector3 safe = gateOpen ? (P.x < -48 ? new Vector3(-53,-7,82.65f) : new Vector3(-41,-2,97))
                : new Vector3(-5.53f,.05f,-19.3f);
            player.PlaceSafely(safe);
        }
        Seconds = Mathf.Max(0, Seconds - dt);
        UpdateExteriorCulling();
        Weather(dt);
        if (Seconds <= 0)
        {
            Phase = GamePhase.Defeat;
            EnableControls(false);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            return;
        }

        // Doors ONLY open when explicitly unlocked with [E]
        if (CellOpen) Lift(cellDoor, cellStart, 3.45f);
        if (revealed) Lift(wall, wallStart, 3.2f);
        if (DungeonGateOpen) Lift(dungeonBars, dungeonStart, 3.4f);
        if (StairGateOpen) Lift(stairBars, stairStart, 4.7f);
        if (gateOpen)
        {
            Lift(gate, gateStart, 4.8f);
            bool reachedCity = arrival ? arrival.bounds.Intersects(player.Motor.bounds)
                : cityArrivalTrigger && Vector3.Distance(P, cityArrivalTrigger.position) < 3.6f;
            if (reachedCity)
            {
                StartFinaleCinematic();
                return;
            }
        }

        if (k != null)
        {
            if (k.digit1Key.wasPressedThisFrame) Equip(false);
            if (k.digit2Key.wasPressedThisFrame && HasSword) Equip(true);
            if (k.fKey.wasPressedThisFrame)
            {
                Equip(false);
                bool next = !torch.IsTorchOn;
                torch.SetLit(next);
                if (next) AudioManager.Instance?.PlayTorchLight();
                else AudioManager.Instance?.PlayTorchExtinguish();
            }
            if (!Speaking && StoneCount > 0 && k.qKey.wasPressedThisFrame)
                ThrowStone();
        }
        var mouse = Mouse.current;
        // The managed combat helper is lost if scripts reload during Play Mode.
        combat ??= new CombatSystem(player, sword);
        bool strike = combat.Step(Armed && !InDungeon && !InSafeZone,
            mouse != null && mouse.leftButton.wasPressedThisFrame,
            mouse != null && mouse.rightButton.isPressed);
        if (strike) { AudioManager.Instance?.PlayPlayerAttack(); player.GetComponent<HarputActor>()?.Attack(); }
        Fight(dt, strike);
        if (Life <= 0)
        {
            Phase = GamePhase.Defeat;
            EnableControls(false);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            return;
        }
        for (int i = KeyCount; i < 3; i++)
        {
            if (!keys[i].gameObject.activeSelf) continue;
            keys[i].position = origins[i] + Vector3.up * (0.075f * Mathf.Sin(Time.time * 2.6f));
            keys[i].rotation = Quaternion.Euler(0, 44 * Mathf.Sin(Time.time * 1.7f), -33);
        }
        Interact(!suppressUse && k != null && k.eKey.wasPressedThisFrame);
    }

    void Equip(bool armed)
    {
        if (armed) torch.SetLit(false);
        torch.gameObject.SetActive(!armed);
        sword.gameObject.SetActive(armed);
    }

    public void Hurt(float damage, Vector3 attacker)
    {
        combat ??= new CombatSystem(player, sword);
        bool blocked = combat.Parry(attacker);
        if (blocked) AudioManager.Instance?.PlayBlock();
        else
        {
            AudioManager.Instance?.PlayHit();
            BloodSplatterPool.Spawn(view.transform.position + view.transform.forward * 0.42f + Vector3.down * 0.16f, (P - attacker).normalized, 10);
        }
        Life = Mathf.Max(0, Life - damage * Difficulty.Damage * (blocked ? 0.12f : 1f));
        if (!blocked) player.GetComponent<HarputActor>()?.React(Life <= 0);
        Notify(blocked ? "BLOK!" : "Darbe aldın!");
    }

    void Fight(float dt, bool strike)
    {
        if (strike)
        {
            GuardAI enemy = null;
            float nearest = 3.3f;
            void Aim(GuardAI a)
            {
                if (a == null) return;
                Vector3 d = a.transform.position - P;
                if (a.Dead || !CombatZone(a.Boss) || d.magnitude >= nearest || Vector3.Dot(player.transform.forward, d.normalized) < 0.43f) return;
                if (Physics.Linecast(P + Vector3.up, a.transform.position + Vector3.up, out var hit)
                    && !hit.transform.IsChildOf(a.transform)) return;
                nearest = d.magnitude;
                enemy = a;
            }
            foreach (var a in patrol) Aim(a);
            Aim(boss);
            if (enemy)
            {
                bool wasAlive = !enemy.Dead;
                enemy.Hit(30);
                AudioManager.Instance?.PlayHit();
                if (wasAlive && enemy.Dead && enemy != boss && !HasSword && DroppedSword.ActiveSwords.Count == 0)
                {
                    DroppedSword.Spawn(enemy.transform.position, enemy.transform.right, sword);
                    Notify("Nöbetçi düştü! Yere düşen kılıcı [E] ile al.");
                }
                if (enemy == boss && boss.Dead)
                {
                    origins[2] = boss.transform.position + Vector3.up * 1.15f;
                    keys[2].position = origins[2];
                    keys[2].gameObject.SetActive(true);
                    Notify("Komutan düştü! 3. Anahtarı al.");
                }
            }
        }
        foreach (var a in patrol) if (a != null) a.Tick(this, dt);
        boss.Tick(this, dt);
        if (dungeonGuard != null)
        {
            dungeonGuard.Tick(this, dt);
            if (dungeonGuard.PendingGrantSword)
            {
                dungeonGuard.PendingGrantSword = false;
                if (!HasSword)
                {
                    DroppedSword.Spawn(dungeonGuard.transform.position, dungeonGuard.transform.right, sword);
                    Notify("Zindan gardiyanı bayıldı! Yere düşen kılıcı [E] ile al.");
                }
                else Notify("Zindan gardiyanı taşla bayıltıldı!");
            }
            if (dungeonGuard.PendingNotice != null)
            {
                Notify(dungeonGuard.PendingNotice);
                dungeonGuard.PendingNotice = null;
            }
        }
    }

    enum Target { None, Pin, Lock, Elder, Prisoner, Wall, Key, CellGate, Stairs, Sentry, Barrel, Button, Imam, DroppedSword, Exit }

    void Interact(bool use)
    {
        Prompt = null;
        var eye = view.transform.parent.position;
        var camera = view.transform;
        Target selected = Target.None;
        int index = 0;
        float best = float.NegativeInfinity;
        void Consider(Target kind, Transform obj, Vector3 point, float radius, int i = 0)
        {
            if (!Near(point, radius)) return;
            Vector3 aim = point - camera.position;
            Vector3 flat = Vector3.ProjectOnPlane(point - eye, Vector3.up);
            if (flat.sqrMagnitude > 0.09f && Vector3.Dot(flat.normalized, player.transform.forward) < 0.38f) return;
            float score = Vector3.Dot(aim.normalized, camera.forward);
            if (score < 0.76f || score <= best) return;
            if (Physics.Linecast(eye, point, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(obj) && !(kind == Target.Prisoner && hit.transform == prisonerGrille)
                && !(kind == Target.Elder && hit.transform == elderGrille)) return;
            best = score;
            selected = kind;
            index = i;
        }

        bool lit = !revealed && torch.IsTorchOn && Near(wallStart, 3.6f);
        mortarGlow.intensity = Mathf.MoveTowards(mortarGlow.intensity, lit ? 1.4f + 0.25f * Mathf.Sin(Time.time * 3) : 0, Time.deltaTime * 6);
        for (int i = 0; i < StoneItem.ActiveStones.Count; i++)
        {
            var st = StoneItem.ActiveStones[i];
            if (st != null && st.CanPickup)
                Consider(Target.Pin, st.transform, st.transform.position + Vector3.up * 0.06f, 2.55f, i);
        }
        if (!CellOpen)
        {
            Consider(Target.Lock, cellDoor, cellStart, 2.45f);
        }
        else
        {
            Consider(Target.Prisoner, prisoner.transform, prisoner.transform.position + Vector3.up * 0.55f, 3.2f);
            Consider(Target.Elder, elder.transform, elder.transform.position + Vector3.up * 0.55f, 3.2f);
            if (!revealed) Consider(Target.Wall, wall, wallStart, 2.85f);
        }
        if (!HasSword)
            for (int i = 0; i < DroppedSword.ActiveSwords.Count; i++)
            {
                var ds = DroppedSword.ActiveSwords[i];
                if (ds != null && ds.CanPickup)
                    Consider(Target.DroppedSword, ds.transform, ds.transform.position + Vector3.up * 0.12f, 2.75f, i);
            }
        if (!InDungeon && imam != null)
            Consider(Target.Imam, imam.transform, imam.transform.position + Vector3.up * 0.72f, 3.6f);
        if (KeyCount < 3 && keys[KeyCount].gameObject.activeSelf &&
           (KeyCount != 0 || revealed && wall.position.y - wallStart.y > 2))
            Consider(Target.Key, keys[KeyCount], keys[KeyCount].position, 2.65f);

        // Manual locked doors — prompt always available until unlocked with [E]
        if (!DungeonGateOpen) Consider(Target.CellGate, dungeonBars, dungeonStart, 3.2f);
        if (!StairGateOpen) Consider(Target.Stairs, stairBars, stairStart - Vector3.up * 0.68f, 3.4f);
        if (!gateOpen) Consider(Target.Exit, gate, gateStart - Vector3.up * 0.44f, 3.4f);

        if (CombatZone(false) && HasStone && !HasSword)
            for (int i = 0; i < patrol.Length; i++)
                if (patrol[i] != null && patrol[i].Behind(P))
                    Consider(Target.Sentry, patrol[i].transform, patrol[i].transform.position + Vector3.up * 1.3f, 2.35f, i);
        if (KeyCount == 1 && !puzzle.IsSolved)
        {
            for (int i = 0; i < puzzle.barrels.Length; i++)
                Consider(Target.Barrel, puzzle.barrels[i], puzzle.barrels[i].position + Vector3.up, 2.6f, i);
            for (int i = 0; i < puzzle.buttons.Length; i++)
            {
                var t = puzzle.buttons[i].transform;
                Consider(Target.Button, t.parent, puzzle.FacePoint(i), 2.65f, i);
            }
        }

        switch (selected)
        {
            case Target.Pin:
                Prompt = "[E] Taşı al";
                if (use)
                {
                    if (index >= 0 && index < StoneItem.ActiveStones.Count && StoneItem.ActiveStones[index] != null)
                    {
                        StoneItem.ActiveStones[index].Collect();
                        StoneCount++;
                        Notify("Taş alındı  •  Taş: " + StoneCount);
                    }
                }
                break;
            case Target.Lock:
                Prompt = HasStone ? "[E] Kilidi Taşla Kır" : "Hücre kilitli • Yerdeki taşı bul";
                if (use && HasStone)
                {
                    CellOpen = true;
                    AudioManager.Instance?.PlayMechanismOpen();
                    Notify("Kilit taşla kırıldı! Taş envanterinde kaldı.");
                }
                break;
            case Target.Prisoner:
                Prompt = "[E] Arkadaşınla konuş";
                if (use) { prisoner.Speak(); Tell("DOST MAHKÛM", PrisonerNPC.Friend, 14); }
                break;
            case Target.Elder:
                Prompt = prisoner.Heard ? "[E] İhtiyarı dinle" : "Önce yan hücredeki arkadaşınla konuş.";
                if (use && prisoner.Heard) { elder.Speak(); Tell("İHTİYAR MAHKÛM", PrisonerNPC.Elder, 9); }
                break;
            case Target.Wall:
                if (!elder.Heard)
                {
                    Prompt = prisoner.Heard ? "Önce ihtiyarı dinle." : "Önce arkadaşınla konuş.";
                    break;
                }
                Prompt = lit ? "[E]  Süt harçlı duvarı aç" : "[F]  Meşaleyi yak, sonra [E] ile duvarı aç";
                if (use && lit)
                {
                    revealed = true;
                    AudioManager.Instance?.PlayMechanismOpen();
                }
                break;
            case Target.Key:
                Prompt = KeyPrompts[Mathf.Clamp(KeyCount, 0, 2)];
                if (use)
                {
                    keys[KeyCount++].gameObject.SetActive(false);
                    AudioManager.Instance?.PlayKeyPickup();
                    if (KeyCount == 1) Notify("1. Anahtar alındı! Zindan kapısını [E] ile aç.");
                    else if (KeyCount == 2) Notify("2. Anahtar alındı! Kuzey sur kapısını [E] ile aç.");
                    else if (KeyCount == 3)
                    {
                        collapseManager?.TriggerAwakening(this);
                        fermanText = "<color=#FFD181><b>KALE UYANDI!</b></color>\nDavullar çalıyor, kale çöküyor — Büyük kapıyı 3. Anahtarla aç ve merdivenlerden şehre kaç!";
                        fermanEnd = Time.time + 9.0f;
                    }
                }
                break;
            case Target.CellGate:
                if (KeyCount >= 1)
                {
                    Prompt = "[E] Kapıyı Anahtarla Aç";
                    if (use && !DungeonGateOpen)
                    {
                        DungeonGateOpen = true;
                        AudioManager.Instance?.PlayHeavyBarsOpen();
                        Notify("Zindan kapısı 1. Anahtarla açıldı!");
                    }
                }
                else
                {
                    Prompt = "Kilitli — 1. Anahtar Gerekli";
                    if (use) { AudioManager.Instance?.PlayButtonWrong(); Notify("Kilitli — 1. Anahtar Gerekli"); }
                }
                break;
            case Target.Stairs:
                if (KeyCount >= 2)
                {
                    Prompt = "[E] Kapıyı Anahtarla Aç";
                    if (use && !StairGateOpen)
                    {
                        StairGateOpen = true;
                        AudioManager.Instance?.PlayHeavyBarsOpen();
                        Notify("Sur kapısı 2. Anahtarla açıldı!");
                    }
                }
                else
                {
                    Prompt = "Kilitli — 2. Anahtar Gerekli";
                    if (use) { AudioManager.Instance?.PlayButtonWrong(); Notify("Kilitli — 2. Anahtar Gerekli"); }
                }
                break;
            case Target.Sentry:
                Prompt = "[E] Taşla Bayılt";
                if (use)
                {
                    AudioManager.Instance?.PlayKnockout();
                    patrol[index].Hit(100);
                    if (!HasSword && DroppedSword.ActiveSwords.Count == 0)
                    {
                        DroppedSword.Spawn(patrol[index].transform.position, patrol[index].transform.right, sword);
                        Notify("Nöbetçiyi taşla bayılttın! Yere düşen kılıcı [E] ile al.");
                    }
                    else Notify("Nöbetçiyi taşla bayılttın!");
                }
                break;
            case Target.Barrel:
                Prompt = "[E]  Mühürlü fıçıyı incele";
                if (use)
                {
                    var lines = puzzle.Inspect(index).Split('\n');
                    lines[2] = "<color=#FFD181><b>" + lines[2] + "</b></color>";
                    Tell("MÜHÜRLÜ FIÇI", string.Join("\n", lines), 8);
                }
                break;
            case Target.Button:
                Prompt = "[E]  Taşa bas  •  " + BarrelPuzzleManager.Names[index];
                if (use)
                {
                    bool wasSolved = puzzle.IsSolved;
                    Notify(puzzle.Press(index));
                    if (!wasSolved && puzzle.IsSolved && !key2Spawned)
                    {
                        key2Spawned = true;
                        keys[1].gameObject.SetActive(true);
                    }
                }
                break;
            case Target.Imam:
                Prompt = "[E] Bilge İmam'ı dinle";
                if (use && imam != null) Tell("ULU CAMİ İMAMI  •  AYET-İ KERÎME", imam.Recite(), 6.5f);
                break;
            case Target.DroppedSword:
                Prompt = "[E] Kılıcı Al";
                if (use && index >= 0 && index < DroppedSword.ActiveSwords.Count && DroppedSword.ActiveSwords[index] != null)
                {
                    DroppedSword.ActiveSwords[index].Collect();
                    HasSword = true;
                    Equip(true);
                    AudioManager.Instance?.PlayKeyPickup();
                    Notify("Kılıcı aldın!  •  [2] Kılıç  •  Sol Tık Saldır / Sağ Tık Blok");
                }
                break;
            case Target.Exit:
                if (KeyCount >= 3)
                {
                    Prompt = "[E] Kapıyı Anahtarla Aç";
                    if (use && !gateOpen)
                    {
                        gateOpen = true;
                        AudioManager.Instance?.PlayGrandGateOpen();
                        Notify("Büyük Kale Kapısı açıldı! Merdivenlerden aşağı koş!");
                    }
                }
                else
                {
                    Prompt = "Kilitli — 3. Anahtar Gerekli";
                    if (use) { AudioManager.Instance?.PlayButtonWrong(); Notify("Kilitli — 3. Anahtar Gerekli"); }
                }
                break;
        }
        if (use || Speaking || Keyboard.current?.eKey.isPressed == true) Prompt = null;
    }

    public Transform prisonerGrille;

    public string TaskText()
    {
        if (gateOpen) return "Kale yıkılıyor! Merdivenlerden aşağı koş ve Harput şehrine ulaş!";
        if (KeyCount >= 3 && !gateOpen) return "KALE UYANDI! Büyük Kale Kapısı’nı [E] ile 3. Anahtarla aç ve kaç!";

        if (InDungeon)
        {
            if (!CellOpen) return HasStone
                ? "Hücre kapısına yaklaş ve [E] ile kilidi taşla kır."
                : "Hücrende kapı kilidini kıracak taşları bul (2 adet).";
            if (dungeonGuard != null && !dungeonGuard.KnockedOut && StoneCount > 0 && !prisoner.Heard)
                return "Zindan gardiyanını [Q] taş fırlatarak bayılt (2 isabet) veya arkadaşınla konuş.";
            if (!HasSword && DroppedSword.ActiveSwords.Count > 0)
                return "Yere düşen kılıcı [E] ile al.";
            if (!prisoner.Heard) return "Yan hücredeki arkadaşınla konuş.";
            if (!elder.Heard) return "Karşı hücredeki ihtiyarın manisini dinle ve 1. Anahtarı bul.";
            if (KeyCount == 0) return revealed ? "Gizli bölmeden 1. Anahtarı al." : "Sağdaki süt beyazı çatlağı meşaleyle aydınlat.";
            return DungeonGateOpen ? "Açılan zindan kapısından avluya çık." : "Zindan çıkış kapısını [E] ile 1. Anahtarla aç.";
        }
        if (OnRamparts)
        {
            if (!boss.Dead) return Armed
                ? "Komutanı yen  •  Kırmızı uyarıda blok yap veya geri çekil."
                : "[2] Kılıcını çek ve Kale Muhafız Komutanı’nı yen.";
            return "Komutanın düşürdüğü 3. Anahtarı al.";
        }
        if (!HasSword) return DroppedSword.ActiveSwords.Count > 0 ? "Yere düşen kılıcı [E] ile al." : "Bir nöbetçiyi alt et veya kılıcını kuşan.";
        if (KeyCount < 2)
        {
            if (puzzle.IsSolved) return "Açılan son buton kapağının içindeki 2. Anahtarı al.";
            if (puzzle.NextClue >= 0) return ClueTasks[Mathf.Clamp(puzzle.NextClue, 0, 2)];
            return StepTasks[Mathf.Clamp(puzzle.Step, 0, 3)];
        }
        return StairGateOpen ? "Kuzey kapısından surlara çık." : "Kuzey sur kapısını [E] ile 2. Anahtarla aç.";
    }

    public Vector3 Waypoint()
    {
        if (gateOpen && cityArrivalTrigger != null) return cityArrivalTrigger.position + Vector3.up * 1.5f;
        if (KeyCount >= 3) return gateStart;

        if (InDungeon)
        {
            if (!CellOpen)
            {
                if (HasStone) return cellStart;
                Vector3 bestPos = Stone != null ? Stone.position : P;
                float bestDist = float.MaxValue;
                for (int i = 0; i < StoneItem.ActiveStones.Count; i++)
                {
                    var st = StoneItem.ActiveStones[i];
                    if (st == null || !st.CanPickup) continue;
                    float d = (st.transform.position - P).sqrMagnitude;
                    if (d < bestDist) { bestDist = d; bestPos = st.transform.position; }
                }
                return bestPos;
            }
            if (!prisoner.Heard) return prisoner.transform.position + Vector3.up;
            if (!HasSword && DroppedSword.ActiveSwords.Count > 0) return DroppedSword.ActiveSwords[0].transform.position + Vector3.up * 0.25f;
            if (!elder.Heard) return elder.transform.position + Vector3.up;
            if (KeyCount == 0) return revealed ? keys[0].position : wallStart;
            return DungeonGateOpen ? courtyardEntry.position + Vector3.up : dungeonStart;
        }
        if (OnRamparts)
        {
            return boss.Dead ? keys[2].position : boss.transform.position + Vector3.up;
        }
        if (!HasSword) return DroppedSword.ActiveSwords.Count > 0 ? DroppedSword.ActiveSwords[0].transform.position + Vector3.up * 0.25f : patrol[0].transform.position + Vector3.up;
        if (KeyCount < 2)
        {
            if (puzzle.IsSolved) return keys[1].position;
            if (puzzle.NextClue >= 0) return puzzle.barrels[puzzle.NextClue].position + Vector3.up;
            return puzzle.buttons[puzzle.Step].transform.position;
        }
        if (!StairGateOpen) return stairStart;
        if (P.z < stairEntry.position.z) return stairEntry.position + Vector3.up;
        return rampartEntry.position + Vector3.up;
    }

    void Notify(string message)
    {
        DialogueEnd = 0;
        notice = message;
        noticeEnd = Time.time + 2.8f;
    }

    void Weather(float dt)
    {
        float blend = Mathf.Min(1, dt * 2);
        float ending = Phase == GamePhase.FinaleCinematic ? collapseManager.FinaleProgress : 0;
        float alarm = collapseManager != null ? collapseManager.AlarmBlend * (1 - ending) : 0f;
        float density = (InDungeon && Playing) ? .012f : InSafeZone ? .009f : (OnRamparts || OnMountainStairs) ? .008f : .0095f;
        RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, density + alarm * 0.003f, blend);
        float dawn = Mathf.SmoothStep(0, 1, Mathf.Max(ending, ElapsedSeconds / Difficulty.Duration));
        sky.SetFloat("_Dawn", dawn);
        sky.SetFloat("_Alarm", alarm);
        Color baseMoon = Color.Lerp(new Color(.72f,.76f,1f), nightLight, dawn);
        moon.color = Color.Lerp(baseMoon, new Color(1.0f, 0.28f, 0.12f), alarm * 0.65f);
        Color fog = Color.Lerp(new Color(0.22f, 0.31f, 0.49f), new Color(0.93f, 0.48f, 0.28f), dawn);
        if (InDungeon && Phase == GamePhase.Playing) fog = Color.Lerp(new Color(0.13f, 0.09f, 0.08f), fog, 0.19f);
        else if (InSafeZone) fog = Color.Lerp(fog, new Color(0.24f, 0.16f, 0.10f), 0.45f);
        if (alarm > 0f) fog = Color.Lerp(fog, new Color(0.62f, 0.20f, 0.11f), alarm * 0.58f);
        RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, fog, blend);
        moon.intensity = Mathf.Lerp(moon.intensity, (InDungeon && Phase == GamePhase.Playing) ? 0.16f : 1.28f + 0.55f * dawn + alarm * 0.28f, blend);

        bool shouldWind = OnRamparts && !OnMountainStairs && Phase == GamePhase.Playing;
        if (windy != shouldWind)
        {
            windy = shouldWind;
            windTimer = Random.Range(15f, 20f);
            gust = 0;
            foreach (var trail in windTrails) if (trail != null) trail.gameObject.SetActive(windy);
        }
        if (!windy) return;
        windTimer -= dt;
        if (windTimer <= 0)
        {
            gust = 2.2f;
            windTimer = Random.Range(15f, 20f);
            bool wasLit = torch.IsTorchOn;
            torch.SetLit(false);
            if (wasLit) AudioManager.Instance?.PlayTorchExtinguish();
            Notify("Harput rüzgârı meşaleni söndürdü!");
        }
        gust = Mathf.Max(0, gust - dt);
        for (int i = 0; i < windTrails.Length; i++)
        {
            var t = windTrails[i];
            if (t == null) continue;
            Vector3 p = t.localPosition;
            p.x = Mathf.Repeat(p.x + 26 + dt * (7 + i % 5 + gust * 8), 48) - 26;
            t.localPosition = p;
        }
    }
}
