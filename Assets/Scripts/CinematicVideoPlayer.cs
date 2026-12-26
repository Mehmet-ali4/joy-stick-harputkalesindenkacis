using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

public sealed class CinematicVideoPlayer : MonoBehaviour
{
    public bool IsPlaying { get; private set; }

    VideoPlayer player;
    RenderTexture rt;
    GameObject overlayRoot;
    Action onDone;
    float prepareDeadline;
    bool waitingPrepare;

    public void PlayIfAvailable(string fileName, Canvas targetCanvas, TMP_FontAsset font, Action onComplete)
    {
        Cleanup();
        string fullPath = Application.streamingAssetsPath.TrimEnd('/') + "/" + fileName;

#if !UNITY_WEBGL || UNITY_EDITOR
        if (!File.Exists(fullPath))
        {
            onComplete?.Invoke();
            return;
        }
        string url = new Uri(fullPath).AbsoluteUri;
#else
        string url = fullPath;
#endif
        onDone = onComplete;
        IsPlaying = true;
        waitingPrepare = true;
        prepareDeadline = Time.unscaledTime + 12f;

        // Build full-screen black backdrop + video RawImage + skip button
        overlayRoot = new GameObject("VideoOverlay", typeof(RectTransform));
        var rootRt = overlayRoot.GetComponent<RectTransform>();
        rootRt.SetParent(targetCanvas.transform, false);
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.sizeDelta = Vector2.zero;
        rootRt.localScale = Vector3.one;

        var bg = overlayRoot.AddComponent<Image>();
        bg.color = Color.black;
        bg.raycastTarget = true;

        var rawGo = new GameObject("VideoSurface", typeof(RectTransform));
        var rawRt = rawGo.GetComponent<RectTransform>();
        rawRt.SetParent(rootRt, false);
        rawRt.anchorMin = Vector2.zero;
        rawRt.anchorMax = Vector2.one;
        rawRt.sizeDelta = Vector2.zero;
        rawRt.localScale = Vector3.one;
        var rawImg = rawGo.AddComponent<RawImage>();
        rawImg.color = Color.white;
        rawImg.raycastTarget = false;

        int w = Mathf.Clamp(Screen.width, 640, 1920);
        int h = Mathf.Clamp(Screen.height, 360, 1080);
        rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
        rt.Create();
        rawImg.texture = rt;

        // Skip button at bottom right
        var btnGo = new GameObject("Btn_VideoGec", typeof(RectTransform));
        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.SetParent(rootRt, false);
        btnRt.anchorMin = new Vector2(1f, 0f);
        btnRt.anchorMax = new Vector2(1f, 0f);
        btnRt.pivot = new Vector2(1f, 0f);
        btnRt.sizeDelta = new Vector2(230f, 58f);
        btnRt.anchoredPosition = new Vector2(-40f, 36f);
        btnRt.localScale = Vector3.one;
        var btnImg = btnGo.AddComponent<Image>();
        btnImg.color = new Color(0.05f, 0.06f, 0.09f, 0.85f);
        btnImg.raycastTarget = true;
        var ol = btnGo.AddComponent<Outline>();
        ol.effectColor = new Color(0.88f, 0.69f, 0.34f, 0.7f);
        ol.effectDistance = new Vector2(1.5f, -1.5f);
        var btn = btnGo.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        btn.onClick.AddListener(Skip);

        var lblGo = new GameObject("Etiket", typeof(RectTransform));
        var lblRt = lblGo.GetComponent<RectTransform>();
        lblRt.SetParent(btnRt, false);
        lblRt.anchorMin = Vector2.zero;
        lblRt.anchorMax = Vector2.one;
        lblRt.sizeDelta = Vector2.zero;
        lblRt.localScale = Vector3.one;
        var lbl = lblGo.AddComponent<TextMeshProUGUI>();
        if (font != null) lbl.font = font;
        lbl.text = "[Space] Geç";
        lbl.fontSize = 23;
        lbl.fontStyle = FontStyles.Bold;
        lbl.color = new Color(1f, 0.88f, 0.62f);
        lbl.alignment = TextAlignmentOptions.Center;
        lbl.raycastTarget = false;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.isLooping = false;
        player.source = VideoSource.Url;
        player.url = url;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = rt;
        player.audioOutputMode = VideoAudioOutputMode.Direct;
        player.aspectRatio = VideoAspectRatio.FitInside;
        player.prepareCompleted += OnPrepared;
        player.loopPointReached += OnFinished;
        player.errorReceived += OnError;
        player.Prepare();
    }

    void OnPrepared(VideoPlayer vp)
    {
        if (!IsPlaying) return;
        waitingPrepare = false;
        vp.Play();
    }

    void OnFinished(VideoPlayer vp)
    {
        Finish();
    }

    void OnError(VideoPlayer vp, string msg)
    {
        Finish();
    }

    public void Skip()
    {
        if (!IsPlaying) return;
        Finish();
    }

    void Update()
    {
        if (!IsPlaying) return;
        if (waitingPrepare && Time.unscaledTime >= prepareDeadline)
        {
            Finish();
            return;
        }
        var k = Keyboard.current;
        if (k != null && (k.spaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame))
            Finish();
    }

    void Finish()
    {
        var cb = onDone;
        onDone = null;
        Cleanup();
        cb?.Invoke();
    }

    void Cleanup()
    {
        IsPlaying = false;
        waitingPrepare = false;
        if (player != null)
        {
            player.prepareCompleted -= OnPrepared;
            player.loopPointReached -= OnFinished;
            player.errorReceived -= OnError;
            player.Stop();
            player.targetTexture = null;
            Destroy(player);
            player = null;
        }
        if (overlayRoot != null)
        {
            Destroy(overlayRoot);
            overlayRoot = null;
        }
        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
            rt = null;
        }
    }

    void OnDestroy()
    {
        Cleanup();
    }
}
