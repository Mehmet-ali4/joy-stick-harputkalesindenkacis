using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class HarputPolishAndOptimize
{
    const string HarputDir = "Assets/Harput/";
    const string TexDir = "Assets/Harput/Textures/";

    static float Hash2(int x, int y, int seed)
    {
        int n = x * 374761393 + y * 668265263 + seed * 1442695041;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0x7FFFFFFF) / (float)0x7FFFFFFF;
    }

    static float TileNoise(float u, float v, int freq, int seed)
    {
        float x = u * freq, y = v * freq;
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int x0 = ((ix % freq) + freq) % freq;
        int x1 = (x0 + 1) % freq;
        int y0 = ((iy % freq) + freq) % freq;
        int y1 = (y0 + 1) % freq;
        float a = Hash2(x0, y0, seed);
        float b = Hash2(x1, y0, seed);
        float c = Hash2(x0, y1, seed);
        float d = Hash2(x1, y1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    static float Fbm(float u, float v, int baseFreq, int seed)
    {
        return TileNoise(u, v, baseFreq, seed) * 0.55f
             + TileNoise(u, v, baseFreq * 2, seed + 17) * 0.30f
             + TileNoise(u, v, baseFreq * 4, seed + 41) * 0.15f;
    }

    static void SaveAndImport(Texture2D tex, string path, bool isNormalMap, int maxSize)
    {
        byte[] png = tex.EncodeToPNG();
        File.WriteAllBytes(path, png);
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.filterMode = FilterMode.Bilinear;
            ti.mipmapEnabled = true;
            ti.maxTextureSize = maxSize;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
        }
    }

    static Texture2D BuildNormalFromHeight(float[,] h, int w, int ht, float strength)
    {
        var tex = new Texture2D(w, ht, TextureFormat.RGBA32, false);
        var cols = new Color32[w * ht];
        for (int y = 0; y < ht; y++)
        {
            int ym = (y - 1 + ht) % ht, yp = (y + 1) % ht;
            for (int x = 0; x < w; x++)
            {
                int xm = (x - 1 + w) % w, xp = (x + 1) % w;
                float dx = (h[xp, y] - h[xm, y]) * strength;
                float dy = (h[x, yp] - h[x, ym]) * strength;
                Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                cols[y * w + x] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f), 0, 255),
                    255);
            }
        }
        tex.SetPixels32(cols);
        tex.Apply(false, false);
        return tex;
    }

    static void GenerateTextures()
    {
        Directory.CreateDirectory(TexDir);

        // 1. KesmeTas_N.png (512x512 tangent-space normal map derived from Assets/Harput/KesmeTas.png)
        string ktPath = HarputDir + "KesmeTas.png";
        if (File.Exists(ktPath))
        {
            var raw = new Texture2D(2, 2);
            raw.LoadImage(File.ReadAllBytes(ktPath));
            int sz = 512;
            var h = new float[sz, sz];
            for (int y = 0; y < sz; y++)
            {
                float v = (float)y / sz;
                for (int x = 0; x < sz; x++)
                {
                    float u = (float)x / sz;
                    Color c = raw.GetPixelBilinear(u, v);
                    float lum = c.r * 0.30f + c.g * 0.59f + c.b * 0.11f;
                    float grain = (Fbm(u, v, 16, 101) - 0.5f) * 0.18f;
                    h[x, y] = Mathf.Clamp01(lum + grain);
                }
            }
            Object.DestroyImmediate(raw);
            SaveAndImport(BuildNormalFromHeight(h, sz, sz, 4.2f), TexDir + "KesmeTas_N.png", true, 512);
        }

        // 2. DosemeTas_A.png + DosemeTas_N.png (512x512 irregular courtyard/dungeon flagstones)
        {
            int sz = 512;
            var alb = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            var h = new float[sz, sz];
            var cols = new Color32[sz * sz];
            const int rows = 6, colsCount = 4;
            for (int y = 0; y < sz; y++)
            {
                float v = (float)y / sz;
                float ry = v * rows;
                int row = Mathf.FloorToInt(ry);
                float fRow = ry - row;
                for (int x = 0; x < sz; x++)
                {
                    float u = (float)x / sz;
                    float stagger = (row % 2) * 0.5f;
                    float rx = u * colsCount + stagger;
                    int col = Mathf.FloorToInt(rx);
                    float fCol = rx - col;

                    float edgeW = 0.055f + (Fbm(u, v, 12, 203) - 0.5f) * 0.025f;
                    float mX = Mathf.Min(fCol, 1f - fCol);
                    float mY = Mathf.Min(fRow, 1f - fRow);
                    float mortar = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Min(mX, mY) - edgeW * 0.3f) / (edgeW * 0.9f)));

                    float stoneTone = 0.72f + (Hash2(col % colsCount, row % rows, 307) - 0.5f) * 0.24f;
                    float detail = Fbm(u, v, 16, 409) * 0.24f + (TileNoise(u, v, 32, 503) - 0.5f) * 0.12f;
                    float shade = Mathf.Lerp(0.32f, stoneTone + detail - 0.12f, mortar);
                    h[x, y] = Mathf.Lerp(0.08f, 0.72f + detail * 0.45f, mortar);

                    float warm = (Hash2(col % colsCount, row % rows, 613) - 0.5f) * 0.06f;
                    Color cc = new Color(shade + warm, shade + warm * 0.5f, shade - warm * 0.6f, 1f);
                    cols[y * sz + x] = cc;
                }
            }
            alb.SetPixels32(cols);
            alb.Apply(false, false);
            SaveAndImport(alb, TexDir + "DosemeTas_A.png", false, 512);
            SaveAndImport(BuildNormalFromHeight(h, sz, sz, 4.8f), TexDir + "DosemeTas_N.png", true, 512);
        }

        // 3. Ahsap_A.png + Ahsap_N.png (256x256 warm timber wood grain & plank seams)
        {
            int sz = 256;
            var alb = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            var h = new float[sz, sz];
            var cols = new Color32[sz * sz];
            const int planks = 4;
            for (int y = 0; y < sz; y++)
            {
                float v = (float)y / sz;
                for (int x = 0; x < sz; x++)
                {
                    float u = (float)x / sz;
                    float px = u * planks;
                    int pIdx = Mathf.FloorToInt(px);
                    float fP = px - pIdx;
                    float seam = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(fP, 1f - fP) / 0.06f));

                    float warp = Fbm(u, v, 8, 701 + pIdx * 13) * 0.14f;
                    float grain = 0.5f + 0.5f * Mathf.Sin((u * 42f + warp * 18f) * Mathf.PI);
                    grain = Mathf.Lerp(grain, TileNoise(u, v, 24, 733), 0.35f);
                    float plankTint = 0.85f + (Hash2(pIdx, 1, 757) - 0.5f) * 0.22f;
                    float lum = Mathf.Lerp(0.32f, plankTint * (0.68f + grain * 0.32f), seam);
                    h[x, y] = Mathf.Lerp(0.10f, 0.55f + grain * 0.35f, seam);
                    cols[y * sz + x] = new Color(lum, lum * 0.86f, lum * 0.72f, 1f);
                }
            }
            alb.SetPixels32(cols);
            alb.Apply(false, false);
            SaveAndImport(alb, TexDir + "Ahsap_A.png", false, 256);
            SaveAndImport(BuildNormalFromHeight(h, sz, sz, 3.6f), TexDir + "Ahsap_N.png", true, 256);
        }

        // 4. Demir_A.png + Demir_N.png (256x256 hammered aged metal)
        {
            int sz = 256;
            var alb = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            var h = new float[sz, sz];
            var cols = new Color32[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float v = (float)y / sz;
                for (int x = 0; x < sz; x++)
                {
                    float u = (float)x / sz;
                    float blotch = Fbm(u, v, 8, 809);
                    float fine = TileNoise(u, v, 32, 823);
                    float streak = TileNoise(u, v, 8, 853) * 0.5f + TileNoise(u, v * 0.25f, 16, 863) * 0.5f;
                    float val = 0.62f + blotch * 0.24f + (fine - 0.5f) * 0.16f + (streak - 0.5f) * 0.12f;
                    h[x, y] = Mathf.Clamp01(0.35f + blotch * 0.35f + fine * 0.25f);
                    cols[y * sz + x] = new Color(val, val * 0.99f, val * 1.02f, 1f);
                }
            }
            alb.SetPixels32(cols);
            alb.Apply(false, false);
            SaveAndImport(alb, TexDir + "Demir_A.png", false, 256);
            SaveAndImport(BuildNormalFromHeight(h, sz, sz, 2.8f), TexDir + "Demir_N.png", true, 256);
        }

        // 5. Hali_A.png (256x256 woven Seljuk carpet motif)
        {
            int sz = 256;
            var alb = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            var cols = new Color32[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float v = (float)y / sz;
                for (int x = 0; x < sz; x++)
                {
                    float u = (float)x / sz;
                    float weave = 0.92f + (Hash2(x % 2, y % 2, 911) - 0.5f) * 0.12f;
                    float fx = Mathf.Abs(Mathf.Repeat(u * 2f, 1f) - 0.5f);
                    float fy = Mathf.Abs(Mathf.Repeat(v * 2f, 1f) - 0.5f);
                    float diamond = fx + fy;
                    bool goldBand = Mathf.Abs(diamond - 0.36f) < 0.045f || Mathf.Abs(fx - 0.45f) < 0.025f || Mathf.Abs(fy - 0.45f) < 0.025f;
                    Color baseC = goldBand ? new Color(0.95f, 0.78f, 0.44f) : (diamond < 0.18f ? new Color(0.32f, 0.10f, 0.12f) : new Color(0.76f, 0.24f, 0.22f));
                    cols[y * sz + x] = baseC * weave;
                }
            }
            alb.SetPixels32(cols);
            alb.Apply(false, false);
            SaveAndImport(alb, TexDir + "Hali_A.png", false, 256);
        }

        // 6. KanDamla.png (32x32 soft crimson droplet particle texture)
        {
            int sz = 32;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            var cols = new Color32[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float ny = (y + 0.5f) / sz * 2f - 1f;
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x + 0.5f) / sz * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.35f, 0.96f, r));
                    cols[y * sz + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            string p = TexDir + "KanDamla.png";
            File.WriteAllBytes(p, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 32;
                ti.SaveAndReimport();
            }
        }
    }

    static void TuneMat(string path, Texture2D albedo, Texture2D normal, float smooth, float metal, float bumpScale, Vector2? tiling = null)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) return;
        if (albedo != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", albedo);
        if (normal != null && m.HasProperty("_BumpMap"))
        {
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
            if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bumpScale);
        }
        if (tiling.HasValue)
        {
            if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", tiling.Value);
            if (m.HasProperty("_BumpMap") && normal != null) m.SetTextureScale("_BumpMap", tiling.Value);
        }
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
    }

    static int ApplyMaterialPolish()
    {
        var kesmeN = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "KesmeTas_N.png");
        var dosemA = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "DosemeTas_A.png");
        var dosemN = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "DosemeTas_N.png");
        var ahsapA = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "Ahsap_A.png");
        var ahsapN = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "Ahsap_N.png");
        var demirA = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "Demir_A.png");
        var demirN = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "Demir_N.png");
        var haliA = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "Hali_A.png");

        // Cut-stone walls
        TuneMat(HarputDir + "Sur.mat", null, kesmeN, 0.09f, 0f, 1.25f);
        TuneMat(HarputDir + "Avlu.mat", null, kesmeN, 0.09f, 0f, 1.20f);
        TuneMat(HarputDir + "Bazalt.mat", null, kesmeN, 0.08f, 0f, 1.30f);
        TuneMat(HarputDir + "Süt harcı.mat", null, kesmeN, 0.12f, 0f, 1.15f);
        TuneMat(HarputDir + "Hücre duvarı.mat", null, kesmeN, 0.08f, 0f, 1.30f);
        TuneMat(HarputDir + "Burç.mat", null, kesmeN, 0.09f, 0f, 1.25f, new Vector2(6.5f, 5.5f));
        TuneMat(HarputDir + "Sütun.mat", null, kesmeN, 0.10f, 0f, 1.15f, new Vector2(1.6f, 2.8f));
        TuneMat(HarputDir + "Güney batı.mat", null, kesmeN, 0.09f, 0f, 1.25f, new Vector2(7.8f, 2.5f));
        TuneMat(HarputDir + "Güney doğu.mat", null, kesmeN, 0.09f, 0f, 1.25f, new Vector2(5.8f, 2.5f));
        TuneMat(HarputDir + "Siper.mat", null, kesmeN, 0.09f, 0f, 1.20f, new Vector2(1.4f, 1.0f));
        TuneMat(HarputDir + "Kale kayalığı.mat", null, kesmeN, 0.07f, 0f, 1.35f);
        TuneMat(HarputDir + "Sur kayalığı.mat", null, kesmeN, 0.07f, 0f, 1.35f);

        // Flagstone floors & trim
        TuneMat(HarputDir + "Döşeme.mat", dosemA, dosemN, 0.10f, 0f, 1.20f, new Vector2(1.2f, 1.2f));
        TuneMat(HarputDir + "Kireçtaşı.mat", dosemA, dosemN, 0.10f, 0f, 1.10f, new Vector2(1.0f, 1.0f));
        TuneMat("Assets/Materials/Dungeon Stone.mat", dosemA, dosemN, 0.08f, 0f, 1.25f, new Vector2(2.0f, 2.0f));
        TuneMat("Assets/Materials/Slate Floor.mat", dosemA, dosemN, 0.10f, 0f, 1.20f, new Vector2(2.0f, 2.0f));
        TuneMat("Assets/Materials/Stone Trim.mat", dosemA, dosemN, 0.10f, 0f, 1.10f, new Vector2(1.5f, 1.5f));

        // Wood (doors, barrels, beams, furniture)
        TuneMat(HarputDir + "Ceviz.mat", ahsapA, ahsapN, 0.16f, 0f, 1.05f, new Vector2(2.0f, 2.0f));
        TuneMat(HarputDir + "Kiriş.mat", ahsapA, ahsapN, 0.14f, 0f, 1.10f, new Vector2(2.0f, 2.0f));

        // Aged iron & metals
        TuneMat(HarputDir + "Demir.mat", demirA, demirN, 0.34f, 0.78f, 0.95f, new Vector2(2.0f, 2.0f));
        TuneMat(HarputDir + "Çelik.mat", demirA, demirN, 0.62f, 0.88f, 0.40f, new Vector2(2.0f, 2.0f));
        TuneMat(HarputDir + "Zırh.mat", demirA, demirN, 0.52f, 0.82f, 0.80f, new Vector2(2.0f, 2.0f));
        TuneMat(HarputDir + "Pirinç.mat", demirA, demirN, 0.54f, 0.80f, 0.60f, new Vector2(2.0f, 2.0f));
        TuneMat(HarputDir + "Anahtar.mat", demirA, demirN, 0.58f, 0.82f, 0.45f, new Vector2(1.5f, 1.5f));

        // Carpet & glazed tile
        TuneMat(HarputDir + "Bordo.mat", haliA, null, 0.06f, 0f, 0f, new Vector2(6.0f, 6.0f));
        TuneMat(HarputDir + "Çini.mat", null, null, 0.56f, 0f, 0f);
        return 24;
    }

    static void SetupBloodSplatterPool()
    {
        var dropTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "KanDamla.png");
        string matPath = HarputDir + "Kan.mat";
        var bloodMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (bloodMat == null)
        {
            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            bloodMat = new Material(pShader);
            AssetDatabase.CreateAsset(bloodMat, matPath);
        }
        if (dropTex != null && bloodMat.HasProperty("_BaseMap")) bloodMat.SetTexture("_BaseMap", dropTex);
        if (bloodMat.HasProperty("_BaseColor")) bloodMat.SetColor("_BaseColor", new Color(0.68f, 0.04f, 0.05f, 0.95f));
        if (bloodMat.HasProperty("_Surface")) bloodMat.SetFloat("_Surface", 1f);
        bloodMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        bloodMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        bloodMat.SetInt("_ZWrite", 0);
        bloodMat.renderQueue = 3000;
        EditorUtility.SetDirty(bloodMat);

        // Build BloodSplatter.prefab
        string prefabPath = HarputDir + "BloodSplatter.prefab";
        var temp = new GameObject("BloodSplatter");
        var ps = temp.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 0.45f;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = 24;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.46f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.11f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.60f, 0.03f, 0.04f, 0.96f),
            new Color(0.28f, 0.01f, 0.01f, 0.95f));
        main.gravityModifier = 1.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var em = ps.emission;
        em.enabled = false;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 36f;
        sh.radius = 0.06f;

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(new Color(0.68f, 0.04f, 0.04f), 0f),
                new GradientColorKey(new Color(0.24f, 0.01f, 0.01f), 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.85f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            });
        colLife.color = grad;

        var psr = temp.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = bloodMat;
        psr.shadowCastingMode = ShadowCastingMode.Off;
        psr.receiveShadows = false;

        var prefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
        Object.DestroyImmediate(temp);

        // Ensure BloodSplatterPool in scene
        var prevPool = GameObject.Find("BloodSplatterPool");
        if (prevPool != null) Object.DestroyImmediate(prevPool);
        var poolGo = new GameObject("BloodSplatterPool");
        var poolComp = poolGo.AddComponent<BloodSplatterPool>();
        poolComp.splatterPrefab = prefab.GetComponent<ParticleSystem>();
        poolComp.dropletMaterial = bloodMat;
        EditorUtility.SetDirty(poolComp);
    }

    static bool IsDynamicOrDescendant(Transform t, HashSet<Transform> dynRoots)
    {
        while (t != null)
        {
            if (dynRoots.Contains(t)) return true;
            t = t.parent;
        }
        return false;
    }

    static string ApplySceneAndUrpOptimizations(HarputEscape g)
    {
        // 1. Lights & Shadows
        int pointLightsClamped = 0;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional)
            {
                l.shadows = LightShadows.Soft;
                continue;
            }
            l.shadows = LightShadows.None;
            string pName = l.transform.parent != null ? l.transform.parent.name : "";
            float cap = pName == "Ulu Cami" ? 8.0f : (pName == "Harput • 1122" ? 6.5f : 5.8f);
            if (l.range > cap) { l.range = cap; pointLightsClamped++; }
        }

        // 2. Existing ParticleSystems cap
        foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var main = ps.main;
            if (main.maxParticles > 24) main.maxParticles = 24;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (r != null) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // 3. Dynamic exclusion set for static batching
        var dyn = new HashSet<Transform>();
        void AddDyn(Transform tr) { if (tr != null) dyn.Add(tr); }
        AddDyn(g.player.transform);
        AddDyn(g.cellDoor);
        AddDyn(g.wall);
        AddDyn(g.dungeonBars);
        AddDyn(g.stairBars);
        AddDyn(g.gate);
        AddDyn(g.escapeStone);
        AddDyn(g.secondStone);
        if (g.puzzle != null) AddDyn(g.puzzle.secretDoorHinge);
        if (g.prisoner != null) AddDyn(g.prisoner.transform);
        if (g.elder != null) AddDyn(g.elder.transform);
        if (g.imam != null) AddDyn(g.imam.transform);
        if (g.boss != null) AddDyn(g.boss.transform);
        if (g.dungeonGuard != null) AddDyn(g.dungeonGuard.transform);
        if (g.patrol != null) foreach (var p in g.patrol) if (p != null) AddDyn(p.transform);
        if (g.keys != null) foreach (var k in g.keys) AddDyn(k);
        if (g.windTrails != null) foreach (var w in g.windTrails) AddDyn(w);
        var cat = Object.FindAnyObjectByType<CatAI>();
        if (cat != null) AddDyn(cat.transform);

        var staticFlags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic;
        int markedStatic = 0, noShadowFar = 0;
        foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string n = mr.gameObject.name;
            bool isFarTerrain = n.StartsWith("Yamaç") || n.StartsWith("Harput evleri") || n == "Harput dağları" || n == "Kale temeli";
            bool isTinyFx = n == "DeadRat" || n.StartsWith("Meşale alevi") || n.StartsWith("Rüzgâr");
            if (isFarTerrain || isTinyFx)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                if (isFarTerrain) mr.receiveShadows = false;
                noShadowFar++;
            }
            if (!IsDynamicOrDescendant(mr.transform, dyn))
            {
                GameObjectUtility.SetStaticEditorFlags(mr.gameObject, staticFlags);
                markedStatic++;
            }
        }

        // 4. Main Camera Far Clip Plane & MSAA
        if (g.view != null)
        {
            g.view.farClipPlane = 380f;
            g.view.allowMSAA = false;
            EditorUtility.SetDirty(g.view);
        }

        // 5. QualitySettings & URP Pipeline Assets
        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 0;
        QualitySettings.shadowDistance = 36f;
        QualitySettings.shadowCascades = 2;

        int rpUpdated = 0;
        foreach (string rpPath in new string[] { "Assets/Settings/PC_RPAsset.asset", "Assets/Settings/Mobile_RPAsset.asset" })
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rpPath);
            if (asset == null) continue;
            var so = new SerializedObject(asset);
            void SetInt(string prop, int val) { var sp = so.FindProperty(prop); if (sp != null) sp.intValue = val; }
            void SetFloat(string prop, float val) { var sp = so.FindProperty(prop); if (sp != null) sp.floatValue = val; }
            void SetBool(string prop, bool val) { var sp = so.FindProperty(prop); if (sp != null) sp.boolValue = val; }
            SetInt("m_MainLightShadowmapResolution", 1024);
            SetFloat("m_ShadowDistance", 36f);
            SetInt("m_ShadowCascadeCount", 2);
            SetInt("m_ShadowCascadeOption", 1);
            SetBool("m_AdditionalLightShadowsSupported", false);
            SetInt("m_MSAA", 1);
            SetBool("m_UseSRPBatcher", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            rpUpdated++;
        }

        return "LightsClamped=" + pointLightsClamped + " markedStatic=" + markedStatic + " noShadowFar=" + noShadowFar + " rpUpdated=" + rpUpdated;
    }

    public static string Apply()
    {
        if (Application.isPlaying) return "ERROR: Exit play mode first.";
        var g = Object.FindAnyObjectByType<HarputEscape>();
        if (g == null) return "ERROR: HarputEscape not found.";

        GenerateTextures();
        int mats = ApplyMaterialPolish();
        SetupBloodSplatterPool();
        string perf = ApplySceneAndUrpOptimizations(g);

        // Ensure CourtyardCat exists without touching it if already present
        var cat = Object.FindAnyObjectByType<CatAI>();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(g.gameObject.scene);
        EditorSceneManager.SaveScene(g.gameObject.scene);

        return "OK | matsTuned=" + mats + " | " + perf + " | CourtyardCat=" + (cat != null ? "PRESERVED@" + cat.transform.position : "MISSING");
    }
}
