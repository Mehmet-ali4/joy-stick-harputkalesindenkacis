using UnityEngine;

public sealed class WaterfallAnimator : MonoBehaviour
{
    public Renderer[] waterfallSheets;
    public float[] sheetSpeeds;
    public Renderer poolSurface;
    public float poolSpeed = 0.14f;

    static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    static readonly int MainTexId = Shader.PropertyToID("_MainTex");

    Material[] sheetMats;
    Material poolMat;
    Vector2[] sheetOffsets;
    Vector2 poolOffset;

    void Start()
    {
        if (waterfallSheets != null && waterfallSheets.Length > 0)
        {
            sheetMats = new Material[waterfallSheets.Length];
            sheetOffsets = new Vector2[waterfallSheets.Length];
            for (int i = 0; i < waterfallSheets.Length; i++)
            {
                var r = waterfallSheets[i];
                if (r == null) continue;
                var m = new Material(r.sharedMaterial);
                r.material = m;
                sheetMats[i] = m;
                sheetOffsets[i] = m.HasProperty(BaseMapId) ? m.GetTextureOffset(BaseMapId) : Vector2.zero;
            }
        }
        if (poolSurface != null && poolSurface.sharedMaterial != null)
        {
            poolMat = new Material(poolSurface.sharedMaterial);
            poolSurface.material = poolMat;
            poolOffset = poolMat.HasProperty(BaseMapId) ? poolMat.GetTextureOffset(BaseMapId) : Vector2.zero;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (sheetMats != null)
        {
            for (int i = 0; i < sheetMats.Length; i++)
            {
                var m = sheetMats[i];
                if (m == null) continue;
                float spd = (sheetSpeeds != null && i < sheetSpeeds.Length) ? sheetSpeeds[i] : 1.35f;
                Vector2 off = sheetOffsets[i];
                off.y = Mathf.Repeat(off.y + dt * spd, 100f);
                off.x = Mathf.Sin(Time.time * (0.45f + i * 0.2f)) * 0.035f;
                sheetOffsets[i] = off;
                if (m.HasProperty(BaseMapId)) m.SetTextureOffset(BaseMapId, off);
                if (m.HasProperty(MainTexId)) m.SetTextureOffset(MainTexId, off);
            }
        }

        if (poolMat != null)
        {
            poolOffset.x = Mathf.Repeat(poolOffset.x + dt * poolSpeed, 100f);
            poolOffset.y = Mathf.Repeat(poolOffset.y + dt * poolSpeed * 0.65f, 100f);
            if (poolMat.HasProperty(BaseMapId)) poolMat.SetTextureOffset(BaseMapId, poolOffset);
            if (poolMat.HasProperty(MainTexId)) poolMat.SetTextureOffset(MainTexId, poolOffset);
        }
    }

    public Vector2 CurrentSheetOffset => (sheetOffsets != null && sheetOffsets.Length > 0) ? sheetOffsets[0] : Vector2.zero;

    void OnDestroy()
    {
        if (sheetMats != null)
        {
            for (int i = 0; i < sheetMats.Length; i++)
                if (sheetMats[i] != null) Destroy(sheetMats[i]);
        }
        if (poolMat != null) Destroy(poolMat);
    }
}
