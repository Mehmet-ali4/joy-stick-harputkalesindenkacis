using UnityEngine;

public sealed class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Volumes")]
    [Range(0f, 1f)] public float musicVolume = 0.35f;
    [Range(0f, 1f)] public float ambienceVolume = 0.25f;
    [Range(0f, 1f)] public float sfxVolume = 0.85f;

    [Header("Music (Loop)")]
    public AudioClip dungeonMusic;
    public AudioClip courtyardMusic;
    public AudioClip bossMusic;

    [Header("Ambience (Loop)")]
    public AudioClip windAmbience;

    [Header("SFX")]
    public AudioClip swordSwing;
    public AudioClip[] attackGrunts;
    public AudioClip bossSword;
    public AudioClip blockSuccess;
    public AudioClip hitTaken;
    public AudioClip stoneKnockout;
    public AudioClip torchLight;
    public AudioClip torchExtinguish;
    public AudioClip buttonPress;
    public AudioClip buttonWrong;
    public AudioClip keyPickup;
    public AudioClip mechanismOpen;
    public AudioClip heavyBarsOpen;
    public AudioClip grandGateOpen;
    public AudioClip walkLoop;
    public AudioClip runLoop;
    public AudioClip stoneThrowClip;
    public AudioClip stoneThrowImpact;

    AudioSource musicA;
    AudioSource musicB;
    AudioSource activeMusic;
    AudioSource fadingMusic;
    AudioSource ambienceSource;
    AudioSource sfxSource;
    AudioSource voiceSource;
    AudioSource footstepSource;
    AudioSource landSource;
    float landStopAt;

    int lastGrunt = -1;

    public AudioClip CurrentMusic => activeMusic != null ? activeMusic.clip : null;
    public AudioSource AmbienceSource => ambienceSource;
    public AudioSource FootstepSource => footstepSource;

    AudioSource MakeSource(string childName, bool loop)
    {
        var go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        src.volume = 0f;
        return src;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        musicA = MakeSource("Music A", true);
        musicB = MakeSource("Music B", true);
        activeMusic = musicA;
        fadingMusic = musicB;
        ambienceSource = MakeSource("Ambience", true);
        sfxSource = MakeSource("SFX", false);
        sfxSource.volume = 1f;
        voiceSource = MakeSource("Voice", false);
        voiceSource.volume = 1f;
        footstepSource = MakeSource("Footsteps", true);
        footstepSource.volume = 0f;
        landSource = MakeSource("Landing", false);
        landSource.volume = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        if (dungeonMusic != null)
        {
            activeMusic.clip = dungeonMusic;
            activeMusic.volume = musicVolume;
            activeMusic.Play();
        }
        if (windAmbience != null)
        {
            ambienceSource.clip = windAmbience;
            ambienceSource.volume = 0f;
            ambienceSource.Play();
        }
    }

    public void TickAudio(bool inDungeon, bool onRamparts, bool bossActive, bool inSafeZone, float gust)
    {
        float dt = Time.deltaTime;
        AudioClip target = bossActive ? bossMusic : inDungeon ? dungeonMusic : courtyardMusic;
        float targetVol = inSafeZone && !bossActive ? musicVolume * 0.55f : musicVolume;

        if (target != null && target != activeMusic.clip)
        {
            AudioSource prev = activeMusic;
            activeMusic = fadingMusic;
            fadingMusic = prev;

            if (activeMusic.clip != target || !activeMusic.isPlaying)
            {
                activeMusic.clip = target;
                activeMusic.volume = 0f;
                activeMusic.Play();
            }
        }

        float fadeRate = dt * 0.45f;
        if (activeMusic != null && activeMusic.isPlaying)
            activeMusic.volume = Mathf.MoveTowards(activeMusic.volume, targetVol, fadeRate);
        if (fadingMusic != null && fadingMusic.isPlaying)
        {
            fadingMusic.volume = Mathf.MoveTowards(fadingMusic.volume, 0f, fadeRate);
            if (fadingMusic.volume <= 0.001f)
                fadingMusic.Stop();
        }

        if (landStopAt > 0f && Time.time >= landStopAt)
        {
            if (landSource != null && landSource.isPlaying) landSource.Stop();
            landStopAt = 0f;
        }
        if (ambienceSource != null && windAmbience != null)
        {
            if (!ambienceSource.isPlaying)
            {
                ambienceSource.clip = windAmbience;
                ambienceSource.Play();
            }
            float ambTarget = inDungeon
                ? 0f
                : onRamparts
                    ? (ambienceVolume + (gust > 0f ? 0.28f : 0.04f))
                    : (inSafeZone ? ambienceVolume * 0.35f : ambienceVolume);
            ambienceSource.volume = Mathf.MoveTowards(ambienceSource.volume, Mathf.Clamp01(ambTarget), dt * 0.6f);
            ambienceSource.pitch = 1f + (gust > 0f ? 0.10f : 0f);
        }
    }

    void PlaySfx(AudioClip clip, float scale = 1f)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * scale));
    }

    public void PlayPlayerAttack()
    {
        PlaySfx(swordSwing, 1f);
        if (attackGrunts != null && attackGrunts.Length > 0)
        {
            int idx = Random.Range(0, attackGrunts.Length);
            if (attackGrunts.Length > 1 && idx == lastGrunt)
                idx = (idx + Random.Range(1, attackGrunts.Length)) % attackGrunts.Length;
            lastGrunt = idx;
            PlaySfx(attackGrunts[idx], 0.65f);
        }
    }

    public void PlayBossSwing() => PlaySfx(bossSword, 1f);
    public void PlayBlock() => PlaySfx(blockSuccess, 1f);
    public void PlayHit() => PlaySfx(hitTaken, 1f);
    public void PlayKnockout() => PlaySfx(stoneKnockout, 1.05f);
    public void PlayTorchLight() => PlaySfx(torchLight, 1f);
    public void PlayTorchExtinguish() => PlaySfx(torchExtinguish, 1f);
    public void PlayButtonPress() => PlaySfx(buttonPress, 1f);
    public void PlayButtonWrong() => PlaySfx(buttonWrong, 1f);
    public void PlayKeyPickup() => PlaySfx(keyPickup, 1f);
    public void PlayMechanismOpen() => PlaySfx(mechanismOpen, 1f);
    public void PlayHeavyBarsOpen() => PlaySfx(heavyBarsOpen, 1f);
    public void PlayGrandGateOpen() => PlaySfx(grandGateOpen, 1f);
    public void PlayStoneThrow() => PlaySfx(stoneThrowClip, 0.85f);
    public void PlayStoneImpact() => PlaySfx(stoneThrowImpact != null ? stoneThrowImpact : buttonPress, 0.95f);

    public void PlayLand()
    {
        if (landSource == null || walkLoop == null || Time.timeScale <= 0f) return;
        landSource.Stop();
        landSource.clip = walkLoop;
        landSource.time = 0f;
        landSource.pitch = 0.78f;
        landSource.volume = Mathf.Clamp01(sfxVolume * 0.56f);
        landSource.Play();
        landStopAt = Time.time + 0.19f;
    }

    public void SetFootsteps(bool movingOnGround, bool sprinting, bool crouching = false)
    {
        if (footstepSource == null) return;
        if (!movingOnGround || Time.timeScale <= 0f)
        {
            if (footstepSource.isPlaying) footstepSource.Stop();
            return;
        }
        AudioClip target = sprinting && runLoop != null ? runLoop : walkLoop;
        if (target == null) return;
        if (footstepSource.clip != target || !footstepSource.isPlaying)
        {
            footstepSource.clip = target;
            footstepSource.time = (target == runLoop && target.length > 1f) ? 0.24f : 0f;
            footstepSource.Play();
        }
        footstepSource.volume = Mathf.Clamp01(sfxVolume * (sprinting ? 0.56f : crouching ? 0.25f : 0.44f));
        footstepSource.pitch = sprinting ? 1.05f : crouching ? 0.84f : 1.0f;
    }

    public void PlayRecitation(AudioClip clip)
    {
        if (clip == null || voiceSource == null) return;
        voiceSource.Stop();
        voiceSource.clip = clip;
        voiceSource.volume = 0.9f;
        voiceSource.Play();
    }
}
