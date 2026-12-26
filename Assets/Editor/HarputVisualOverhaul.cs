using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class HarputVisualOverhaul
{
    const string TexDir = "Assets/Harput/Textures";
    const string MatDir = "Assets/Harput";
    const string AudioDir = "Assets/Audio";
    const string ProfilePath = "Assets/Settings/SampleSceneProfile.asset";
    const string RendererPath = "Assets/Settings/PC_Renderer.asset";
    const string PCRPPath = "Assets/Settings/PC_RPAsset.asset";
    const string MobileRPPath = "Assets/Settings/Mobile_RPAsset.asset";
    const string PrefabPath = "Assets/Harput/BloodSplatter.prefab";

    static readonly StaticEditorFlags SolidStatic =
        StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic;
    static readonly StaticEditorFlags PropStatic =
        StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;

    static readonly Vector3[] OldTreePositions = {
        new Vector3(-25.5f, 0f, 20.5f),
        new Vector3(25.5f, 0f, 30.7f),
        new Vector3(-25.5f, 0f, 40.9f),
        new Vector3(25.5f, 0f, 51.1f),
        new Vector3(-25.5f, 0f, 61.3f)
    };

    [MenuItem("Harput/Visual Overhaul (Apply All)")]
    public static void ApplyMenu()
    {
        Debug.Log(Apply());
    }

    public static string Apply()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Stop Play Mode before running HarputVisualOverhaul.Apply().");

        Directory.CreateDirectory(TexDir);

        // 1. Generate high-detail seamless procedural textures
        var harputA = SavePng("HarputTas_A.png", BuildAshlarAlbedo(1024, 8, 16, false));
        var harputN = SavePng("HarputTas_N.png", BuildAshlarNormal(1024, 8, 16, false));
        var zindanA = SavePng("ZindanTas_A.png", BuildAshlarAlbedo(512, 6, 12, true));
        var zindanN = SavePng("ZindanTas_N.png", BuildAshlarNormal(512, 6, 12, true));
        var dosemeA = SavePng("DosemeTas_A.png", BuildFlagstoneAlbedo(1024));
        var dosemeN = SavePng("DosemeTas_N.png", BuildFlagstoneNormal(1024));
        var ahsapA = SavePng("Ahsap_A.png", BuildWoodAlbedo(512));
        var ahsapN = SavePng("Ahsap_N.png", BuildWoodNormal(512));
        var demirA = SavePng("Demir_A.png", BuildMetalAlbedo(512));
        var demirN = SavePng("Demir_N.png", BuildMetalNormal(512));
        var haliA = SavePng("Hali_A.png", BuildCarpetAlbedo(512));
        var haliN = SavePng("Hali_N.png", BuildCarpetNormal(512));
        var ciniA = SavePng("Cini_A.png", BuildTileAlbedo(512));
        var ciniN = SavePng("Cini_N.png", BuildTileNormal(512));
        var samanA = SavePng("Saman_A.png", BuildStrawAlbedo(512));
        var samanN = SavePng("Saman_N.png", BuildStrawNormal(512));
        var yaprakA = SavePng("Yaprak_A.png", BuildFoliageAlbedo(512));
        var yaprakN = SavePng("Yaprak_N.png", BuildFoliageNormal(512));
        var hedefA = SavePng("Hedef_A.png", BuildTargetAlbedo(256));
        var kafesA = SavePng("PencereKafes_A.png", BuildWindowLatticeAlbedo(256));
        var selaleA = SavePng("SelaleSu_A.png", BuildWaterfallTex(256));
        var havuzA = SavePng("HavuzSu_A.png", BuildPoolWaterTex(256));
        var kanGoluA = SavePng("KanGolu.png", BuildBloodPuddleTex(256));
        var kanDamlaA = SavePng("KanDamla.png", BuildBloodDropletTex(128));
        var toprakZeminA = SavePng("ToprakZemin_A.png", BuildEarthAlbedo(512));
        var toprakZeminN = SavePng("ToprakZemin_N.png", BuildEarthNormal(512));
        var atDeriA = SavePng("AtDeri_A.png", BuildHorseCoatAlbedo(512));
        var atDeriN = SavePng("AtDeri_N.png", BuildHorseCoatNormal(512));

        AssetDatabase.Refresh();

        ConfigureTexture(harputA, true, false, 1024);
        ConfigureTexture(harputN, false, true, 1024);
        ConfigureTexture(zindanA, true, false, 512);
        ConfigureTexture(zindanN, false, true, 512);
        ConfigureTexture(dosemeA, true, false, 1024);
        ConfigureTexture(dosemeN, false, true, 1024);
        ConfigureTexture(ahsapA, true, false, 512);
        ConfigureTexture(ahsapN, false, true, 512);
        ConfigureTexture(demirA, true, false, 512);
        ConfigureTexture(demirN, false, true, 512);
        ConfigureTexture(haliA, true, false, 512);
        ConfigureTexture(haliN, false, true, 512);
        ConfigureTexture(ciniA, true, false, 512);
        ConfigureTexture(ciniN, false, true, 512);
        ConfigureTexture(samanA, true, false, 512);
        ConfigureTexture(samanN, false, true, 512);
        ConfigureTexture(yaprakA, true, false, 512);
        ConfigureTexture(yaprakN, false, true, 512);
        ConfigureTexture(hedefA, true, false, 256, false, TextureWrapMode.Clamp);
        ConfigureTexture(kafesA, true, false, 256, false, TextureWrapMode.Clamp);
        ConfigureTexture(selaleA, true, false, 256, true);
        ConfigureTexture(havuzA, true, false, 256, true);
        ConfigureTexture(kanGoluA, true, false, 256, true, TextureWrapMode.Clamp);
        ConfigureTexture(kanDamlaA, true, false, 128, true, TextureWrapMode.Clamp);
        ConfigureTexture(toprakZeminA, true, false, 512);
        ConfigureTexture(toprakZeminN, false, true, 512);
        ConfigureTexture(atDeriA, true, false, 512);
        ConfigureTexture(atDeriN, false, true, 512);

        int reimportedTex = EnforceTrilinearAnisoOnAllTextures();

        var tHarputA = LoadTex(harputA); var tHarputN = LoadTex(harputN);
        var tZindanA = LoadTex(zindanA); var tZindanN = LoadTex(zindanN);
        var tDosemeA = LoadTex(dosemeA); var tDosemeN = LoadTex(dosemeN);
        var tAhsapA = LoadTex(ahsapA);   var tAhsapN = LoadTex(ahsapN);
        var tDemirA = LoadTex(demirA);   var tDemirN = LoadTex(demirN);
        var tHaliA = LoadTex(haliA);     var tHaliN = LoadTex(haliN);
        var tCiniA = LoadTex(ciniA);     var tCiniN = LoadTex(ciniN);
        var tSamanA = LoadTex(samanA);   var tSamanN = LoadTex(samanN);
        var tYaprakA = LoadTex(yaprakA); var tYaprakN = LoadTex(yaprakN);
        var tHedef = LoadTex(hedefA);
        var tKafes = LoadTex(kafesA);
        var tSelale = LoadTex(selaleA);
        var tHavuz = LoadTex(havuzA);
        var tKanGolu = LoadTex(kanGoluA);
        var tKanDamla = LoadTex(kanDamlaA);
        var tToprakZeminA = LoadTex(toprakZeminA); var tToprakZeminN = LoadTex(toprakZeminN);
        var tAtDeriA = LoadTex(atDeriA);           var tAtDeriN = LoadTex(atDeriN);

        // 2. Tune existing & create new shared materials
        int matsTuned = 0;
        matsTuned += TuneMat(MatDir + "/Sur.mat", tHarputA, tHarputN, new Color(0.95f, 0.89f, 0.78f), 0.09f, 0f, 1.35f, new Vector2(4.2f, 2.2f));
        matsTuned += TuneMat(MatDir + "/Avlu.mat", tHarputA, tHarputN, new Color(0.94f, 0.87f, 0.76f), 0.09f, 0f, 1.35f, new Vector2(4.5f, 2.2f));
        matsTuned += TuneMat(MatDir + "/Burç.mat", tHarputA, tHarputN, new Color(0.90f, 0.83f, 0.72f), 0.08f, 0f, 1.40f, new Vector2(6.5f, 5.5f));
        matsTuned += TuneMat(MatDir + "/Sütun.mat", tHarputA, tHarputN, new Color(0.94f, 0.87f, 0.75f), 0.10f, 0f, 1.32f, new Vector2(1.6f, 2.8f));
        matsTuned += TuneMat(MatDir + "/Güney batı.mat", tHarputA, tHarputN, new Color(0.93f, 0.86f, 0.74f), 0.09f, 0f, 1.35f, new Vector2(7.8f, 2.5f));
        matsTuned += TuneMat(MatDir + "/Güney doğu.mat", tHarputA, tHarputN, new Color(0.93f, 0.86f, 0.74f), 0.09f, 0f, 1.35f, new Vector2(5.8f, 2.5f));
        matsTuned += TuneMat(MatDir + "/Siper.mat", tHarputA, tHarputN, new Color(0.92f, 0.85f, 0.74f), 0.09f, 0f, 1.30f, new Vector2(1.4f, 1.0f));
        matsTuned += TuneMat(MatDir + "/Kale kayalığı.mat", tHarputA, tHarputN, new Color(0.64f, 0.58f, 0.51f), 0.08f, 0f, 1.45f, new Vector2(3.8f, 3.0f));
        matsTuned += TuneMat(MatDir + "/Sur kayalığı.mat", tHarputA, tHarputN, new Color(0.60f, 0.55f, 0.49f), 0.08f, 0f, 1.45f, new Vector2(3.8f, 3.0f));
        matsTuned += TuneMat(MatDir + "/Süt harcı.mat", tHarputA, tHarputN, new Color(0.96f, 0.93f, 0.86f), 0.10f, 0f, 1.25f, new Vector2(1.6f, 1.8f));

        matsTuned += TuneMat(MatDir + "/Bazalt.mat", tZindanA, tZindanN, new Color(0.56f, 0.55f, 0.58f), 0.12f, 0f, 1.42f, new Vector2(2.6f, 2.0f));
        matsTuned += TuneMat(MatDir + "/Hücre duvarı.mat", tZindanA, tZindanN, new Color(0.64f, 0.60f, 0.56f), 0.11f, 0f, 1.40f, new Vector2(2.4f, 1.9f));
        matsTuned += TuneMat("Assets/Materials/Dungeon Stone.mat", tZindanA, tZindanN, new Color(0.62f, 0.58f, 0.55f), 0.11f, 0f, 1.38f, new Vector2(2.2f, 1.8f));

        matsTuned += TuneMat(MatDir + "/Döşeme.mat", tDosemeA, tDosemeN, new Color(0.88f, 0.83f, 0.74f), 0.10f, 0f, 1.32f, new Vector2(9.0f, 9.0f));
        matsTuned += TuneMat(MatDir + "/Kireçtaşı.mat", tDosemeA, tDosemeN, new Color(0.95f, 0.90f, 0.80f), 0.09f, 0f, 1.28f, new Vector2(2.4f, 2.4f));
        matsTuned += TuneMat("Assets/Materials/Slate Floor.mat", tDosemeA, tDosemeN, new Color(0.60f, 0.60f, 0.63f), 0.14f, 0f, 1.30f, new Vector2(3.0f, 3.0f));
        matsTuned += TuneMat("Assets/Materials/Stone Trim.mat", tDosemeA, tDosemeN, new Color(0.86f, 0.80f, 0.69f), 0.10f, 0f, 1.25f, new Vector2(2.0f, 1.0f));

        matsTuned += TuneMat(MatDir + "/Ceviz.mat", tAhsapA, tAhsapN, new Color(0.62f, 0.42f, 0.27f), 0.14f, 0f, 1.25f, new Vector2(1.5f, 1.5f));
        matsTuned += TuneMat(MatDir + "/Kiriş.mat", tAhsapA, tAhsapN, new Color(0.50f, 0.34f, 0.22f), 0.12f, 0f, 1.30f, new Vector2(2.0f, 1.0f));
        var matMese = GetOrCreateLitMat(MatDir + "/Mese.mat");
        matsTuned += TuneMat(MatDir + "/Mese.mat", tAhsapA, tAhsapN, new Color(0.74f, 0.54f, 0.34f), 0.13f, 0f, 1.28f, new Vector2(1.6f, 1.6f));

        matsTuned += TuneMat(MatDir + "/Demir.mat", tDemirA, tDemirN, new Color(0.42f, 0.44f, 0.47f), 0.38f, 0.82f, 1.15f, new Vector2(2.0f, 2.0f));
        matsTuned += TuneMat(MatDir + "/Çelik.mat", tDemirA, tDemirN, new Color(0.84f, 0.87f, 0.90f), 0.70f, 0.92f, 0.75f, new Vector2(1.6f, 1.6f));
        matsTuned += TuneMat(MatDir + "/Zırh.mat", tDemirA, tDemirN, new Color(0.56f, 0.58f, 0.62f), 0.58f, 0.86f, 0.95f, new Vector2(1.8f, 1.8f));
        matsTuned += TuneMat(MatDir + "/Pirinç.mat", tDemirA, tDemirN, new Color(0.88f, 0.69f, 0.33f), 0.60f, 0.85f, 0.80f, new Vector2(1.4f, 1.4f));
        matsTuned += TuneMat(MatDir + "/Anahtar.mat", tDemirA, tDemirN, new Color(0.96f, 0.78f, 0.34f), 0.62f, 0.88f, 0.65f, new Vector2(1.0f, 1.0f));

        matsTuned += TuneMat(MatDir + "/Bordo.mat", tHaliA, tHaliN, new Color(0.94f, 0.90f, 0.88f), 0.06f, 0f, 1.15f, new Vector2(1.6f, 1.6f));
        matsTuned += TuneMat(MatDir + "/Çini.mat", tCiniA, tCiniN, new Color(0.95f, 0.96f, 0.98f), 0.64f, 0f, 0.85f, new Vector2(2.0f, 2.0f));

        // Soften bright flat yellow Kandil windows
        var matKandil = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Kandil.mat");
        if (matKandil != null)
        {
            matKandil.SetColor("_BaseColor", new Color(0.88f, 0.66f, 0.38f, 1f));
            matKandil.SetFloat("_Smoothness", 0.25f);
            matKandil.EnableKeyword("_EMISSION");
            matKandil.SetColor("_EmissionColor", new Color(0.68f, 0.38f, 0.14f, 1f));
            EditorUtility.SetDirty(matKandil);
            matsTuned++;
        }

        // New shared materials
        var matSaman = GetOrCreateLitMat(MatDir + "/Saman.mat");
        TuneMat(MatDir + "/Saman.mat", tSamanA, tSamanN, new Color(0.95f, 0.86f, 0.62f), 0.06f, 0f, 1.35f, new Vector2(1.8f, 1.8f));

        var matSelvi = GetOrCreateLitMat(MatDir + "/YaprakSelvi.mat");
        TuneMat(MatDir + "/YaprakSelvi.mat", tYaprakA, tYaprakN, new Color(0.76f, 0.88f, 0.72f), 0.08f, 0f, 1.25f, new Vector2(2.0f, 2.0f));

        var matCali = GetOrCreateLitMat(MatDir + "/YaprakCali.mat");
        TuneMat(MatDir + "/YaprakCali.mat", tYaprakA, tYaprakN, new Color(0.88f, 0.96f, 0.78f), 0.09f, 0f, 1.20f, new Vector2(1.8f, 1.8f));

        var matToprak = GetOrCreateLitMat(MatDir + "/Toprak.mat");
        TuneMat(MatDir + "/Toprak.mat", tHarputA, tHarputN, new Color(0.68f, 0.34f, 0.22f), 0.22f, 0f, 0.95f, new Vector2(1.5f, 1.5f));

        var matToprakZemin = GetOrCreateLitMat(MatDir + "/ToprakZemin.mat");
        TuneMat(MatDir + "/ToprakZemin.mat", tToprakZeminA, tToprakZeminN, new Color(0.86f, 0.78f, 0.68f), 0.06f, 0f, 1.35f, new Vector2(3.2f, 2.8f));

        var matAtDoru = GetOrCreateLitMat(MatDir + "/AtDoru.mat");
        TuneMat(MatDir + "/AtDoru.mat", tAtDeriA, tAtDeriN, new Color(0.34f, 0.18f, 0.10f), 0.24f, 0f, 0.85f, new Vector2(1.8f, 1.8f));

        var matAtKestane = GetOrCreateLitMat(MatDir + "/AtKestane.mat");
        TuneMat(MatDir + "/AtKestane.mat", tAtDeriA, tAtDeriN, new Color(0.48f, 0.24f, 0.12f), 0.26f, 0f, 0.85f, new Vector2(1.8f, 1.8f));

        var matHedef = GetOrCreateLitMat(MatDir + "/Hedef.mat");
        TuneMat(MatDir + "/Hedef.mat", tHedef, null, Color.white, 0.08f, 0f, 1.0f, Vector2.one);

        var matKafes = GetOrCreateLitMat(MatDir + "/PencereKafes.mat");
        TuneMat(MatDir + "/PencereKafes.mat", tKafes, null, Color.white, 0.18f, 0f, 1.0f, Vector2.one);
        matKafes.EnableKeyword("_EMISSION");
        matKafes.SetTexture("_EmissionMap", tKafes);
        matKafes.SetColor("_EmissionColor", new Color(0.85f, 0.56f, 0.24f, 1f));
        EditorUtility.SetDirty(matKafes);

        var matWalkway = GetOrCreateLitMat(MatDir + "/AvluYol.mat");
        TuneMat(MatDir + "/AvluYol.mat", tDosemeA, tDosemeN, new Color(0.98f, 0.92f, 0.80f), 0.11f, 0f, 1.35f, new Vector2(2.5f, 4.5f));

        var matSelale = GetOrCreateTransparentLitMat(MatDir + "/SelaleSu.mat", tSelale, new Color(0.86f, 0.95f, 1.0f, 0.80f), 0.62f, new Vector2(1.2f, 2.0f));
        var matHavuz = GetOrCreateTransparentLitMat(MatDir + "/HavuzSu.mat", tHavuz, new Color(0.28f, 0.56f, 0.68f, 0.82f), 0.82f, new Vector2(2.4f, 2.4f));
        var matKanGolu = GetOrCreateTransparentLitMat(MatDir + "/KanGolu.mat", tKanGolu, new Color(0.36f, 0.015f, 0.018f, 0.92f), 0.84f, Vector2.one);
        matKanGolu.SetFloat("_Metallic", 0.06f);
        EditorUtility.SetDirty(matKanGolu);

        var matKan = GetOrCreateBloodParticleMat(MatDir + "/Kan.mat", tKanDamla);
        var matSplash = GetOrCreateWaterfallParticleMat(MatDir + "/SelaleKopuk.mat");
        var kuranA = SavePng("KuranSayfa_A.png", BuildQuranPageTex(256));
        AssetDatabase.Refresh();
        ConfigureTexture(kuranA, true, false, 256, false, TextureWrapMode.Clamp);
        var matKuranSayfa = GetOrCreateLitMat(MatDir + "/KuranSayfa.mat");
        TuneMat(MatDir + "/KuranSayfa.mat", LoadTex(kuranA), null, Color.white, 0.08f, 0f, 1.0f, Vector2.one);

        // 3. URP RenderScale / MSAA / Aniso / Brighter Lighting / Post-Processing / SSAO
        ConfigureURPAndQuality();
        ConfigureLighting();
        ConfigurePostProcessing();
        ConfigureSSAO();

        // 4. Rebuild Safak_Kale ici.asset (open Mosque portico, strip cone trees & static pool slab)
        string kiReport = RebuildKaleIciMesh();

        // 5. Tidy obstructing z=54 arcade & redundant generic barrels under Harput • 1122
        int hiddenClutter = TidyHarput1122Clutter();

        // 6. Full 1122 Artuklu Courtyard Decor + Layered Cypress Trees + Mosque Arch & Windows
        int decorCount = BuildCourtyardDecor(matMese, matWalkway, matSaman, matSelvi, matCali, matToprak, matHedef, matKafes, matHavuz);

        // 7. Animated NE HarputWaterfall + Live Central AvluCesmesi + 1122 HorseStable
        var selaleClip = RequireClip("selalesesi.mp3");
        var horseClip1 = RequireClip("dragon-studio-horse-neigh-2-390296.mp3");
        var horseClip2 = RequireClip("dragon-studio-horse-neigh-390297.mp3");
        BuildWaterfall(matSelale, matHavuz, matSplash, selaleClip);
        BuildCentralFountain(matSelale, matHavuz, matSplash, selaleClip);
        int stableCount = BuildHorseStable(matToprakZemin, matSaman, matMese, matToprak, matHavuz, matAtDoru, matAtKestane, new AudioClip[] { horseClip1, horseClip2 });

        // 8. BloodPuddlePool & enhanced BloodSplatter prefab
        RefineBloodPrefab(matKan);
        SetupBloodPuddlePool(matKanGolu);

        // 8B. Seated Quran-reading Imam, +3 Courtyard Guards, MountainStairs & City, Collapse Finale & Video
        BuildSeatedImam(matKuranSayfa);
        int totalGuards = EnsureSevenCourtyardGuards();
        Transform cityArrival = BuildMountainStairsAndCity(matWalkway, matToprak, matKafes);
        int collapseTargets = SetupCastleCollapseAndVideo(matSplash, cityArrival);

        // 9. Wire all 27 audio clips
        string audioSummary = WireAllAudio(selaleClip);

        // 10. Enforce shadows = None on ALL non-directional lights
        int nonDirShadowsCleared = 0, dirShadowLights = 0;
        var allLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in allLights)
        {
            if (l.type == LightType.Directional)
            {
                if (l.shadows != LightShadows.None) dirShadowLights++;
                continue;
            }
            if (l.shadows != LightShadows.None)
            {
                l.shadows = LightShadows.None;
                EditorUtility.SetDirty(l);
                nonDirShadowsCleared++;
            }
        }

        AssetDatabase.SaveAssets();
        var activeScene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        return $"OK HarputVisualOverhaul | mats={matsTuned} texReimp={reimportedTex} decor={decorCount} stable={stableCount} guards={totalGuards} collapseTargets={collapseTargets} hiddenClutter={hiddenClutter} nonDirShad={nonDirShadowsCleared} dirShad={dirShadowLights} | {kiReport} | {audioSummary}";
    }

    static void ConfigureURPAndQuality()
    {
        UpdateRPAsset(PCRPPath, 1.0f, 4);
        UpdateRPAsset(MobileRPPath, 1.0f, 2);

        var cam = Camera.main;
        if (cam != null)
        {
            cam.allowMSAA = true;
            cam.allowHDR = true;
            var uac = cam.GetComponent<UniversalAdditionalCameraData>();
            if (uac != null)
            {
                uac.antialiasing = AntialiasingMode.None;
                uac.renderPostProcessing = true;
                EditorUtility.SetDirty(uac);
            }
            EditorUtility.SetDirty(cam);
        }

        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        var qsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
        if (qsAssets != null && qsAssets.Length > 0)
        {
            var so = new SerializedObject(qsAssets[0]);
            var levels = so.FindProperty("m_QualitySettings");
            if (levels != null && levels.isArray)
            {
                for (int i = 0; i < levels.arraySize; i++)
                {
                    var lvl = levels.GetArrayElementAtIndex(i);
                    var af = lvl.FindPropertyRelative("anisotropicTextures");
                    if (af != null) af.intValue = (int)AnisotropicFiltering.ForceEnable;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void UpdateRPAsset(string path, float renderScale, int msaa)
    {
        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
        if (rp == null) return;
        var so = new SerializedObject(rp);
        var rs = so.FindProperty("m_RenderScale");
        if (rs != null) rs.floatValue = renderScale;
        var ms = so.FindProperty("m_MSAA");
        if (ms != null) ms.intValue = msaa;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rp);
    }

    static void ConfigureLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.48f, 0.54f, 0.68f);
        RenderSettings.ambientEquatorColor = new Color(0.36f, 0.34f, 0.32f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.20f, 0.18f);
        RenderSettings.ambientIntensity = 1.15f;
    }

    static int EnforceTrilinearAnisoOnAllTextures()
    {
        int changed = 0;
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new string[] { "Assets/Harput", "Assets/Materials" });
        foreach (var guid in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp == null) continue;
            bool dirty = false;
            if (imp.filterMode != FilterMode.Trilinear) { imp.filterMode = FilterMode.Trilinear; dirty = true; }
            if (imp.anisoLevel != 8) { imp.anisoLevel = 8; dirty = true; }
            if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; dirty = true; }
            if (dirty)
            {
                imp.SaveAndReimport();
                changed++;
            }
        }
        return changed;
    }

    static void ConfigurePostProcessing()
    {
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile == null) throw new FileNotFoundException("Missing VolumeProfile: " + ProfilePath);

        for (int i = profile.components.Count - 1; i >= 0; i--)
        {
            if (profile.components[i] == null)
                profile.components.RemoveAt(i);
        }

        Tonemapping tm;
        if (!profile.TryGet(out tm) || tm == null)
        {
            tm = profile.Add<Tonemapping>(true);
            AssetDatabase.AddObjectToAsset(tm, profile);
        }
        tm.active = true;
        tm.mode.overrideState = true;
        tm.mode.value = TonemappingMode.ACES;
        EditorUtility.SetDirty(tm);

        Bloom bloom;
        if (!profile.TryGet(out bloom) || bloom == null)
        {
            bloom = profile.Add<Bloom>(true);
            AssetDatabase.AddObjectToAsset(bloom, profile);
        }
        bloom.active = true;
        bloom.threshold.overrideState = true; bloom.threshold.value = 0.94f;
        bloom.intensity.overrideState = true; bloom.intensity.value = 0.30f;
        bloom.scatter.overrideState = true; bloom.scatter.value = 0.58f;
        bloom.tint.overrideState = true; bloom.tint.value = new Color(1.0f, 0.92f, 0.80f, 1.0f);
        bloom.maxIterations.overrideState = true; bloom.maxIterations.value = 5;
        bloom.highQualityFiltering.overrideState = true; bloom.highQualityFiltering.value = true;
        EditorUtility.SetDirty(bloom);

        Vignette vig;
        if (!profile.TryGet(out vig) || vig == null)
        {
            vig = profile.Add<Vignette>(true);
            AssetDatabase.AddObjectToAsset(vig, profile);
        }
        vig.active = true;
        vig.color.overrideState = true; vig.color.value = new Color(0.02f, 0.04f, 0.09f, 1.0f);
        vig.intensity.overrideState = true; vig.intensity.value = 0.18f;
        vig.smoothness.overrideState = true; vig.smoothness.value = 0.44f;
        EditorUtility.SetDirty(vig);

        ColorAdjustments ca;
        if (!profile.TryGet(out ca) || ca == null)
        {
            ca = profile.Add<ColorAdjustments>(true);
            AssetDatabase.AddObjectToAsset(ca, profile);
        }
        ca.active = true;
        ca.postExposure.overrideState = true; ca.postExposure.value = 0.28f;
        ca.contrast.overrideState = true; ca.contrast.value = 10f;
        ca.saturation.overrideState = true; ca.saturation.value = 12f;
        ca.colorFilter.overrideState = true; ca.colorFilter.value = new Color(1.0f, 0.99f, 0.96f, 1.0f);
        EditorUtility.SetDirty(ca);

        ShadowsMidtonesHighlights smh;
        if (!profile.TryGet(out smh) || smh == null)
        {
            smh = profile.Add<ShadowsMidtonesHighlights>(true);
            AssetDatabase.AddObjectToAsset(smh, profile);
        }
        smh.active = true;
        smh.shadows.overrideState = true; smh.shadows.value = new Vector4(0.97f, 0.99f, 1.04f, 0.03f);
        smh.midtones.overrideState = true; smh.midtones.value = new Vector4(1.02f, 1.01f, 0.99f, 0.00f);
        smh.highlights.overrideState = true; smh.highlights.value = new Vector4(1.06f, 1.01f, 0.92f, 0.02f);
        EditorUtility.SetDirty(smh);

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssetIfDirty(profile);
    }

    static void ConfigureSSAO()
    {
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (renderer == null) throw new FileNotFoundException("Missing UniversalRendererData: " + RendererPath);

        foreach (var feat in renderer.rendererFeatures)
        {
            if (feat == null || feat.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
            var so = new SerializedObject(feat);
            var activeProp = so.FindProperty("m_Active");
            if (activeProp != null) activeProp.boolValue = true;
            var ds = so.FindProperty("m_Settings.Downsample");
            if (ds != null) ds.boolValue = true;
            var intensity = so.FindProperty("m_Settings.Intensity");
            if (intensity != null) intensity.floatValue = 0.48f;
            var radius = so.FindProperty("m_Settings.Radius");
            if (radius != null) radius.floatValue = 0.42f;
            var falloff = so.FindProperty("m_Settings.Falloff");
            if (falloff != null) falloff.floatValue = 60f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(feat);
        }
        EditorUtility.SetDirty(renderer);
    }

    static bool InBox(Vector3 p, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        return p.x >= x0 && p.x <= x1 && p.y >= y0 && p.y <= y1 && p.z >= z0 && p.z <= z1;
    }

    static string RebuildKaleIciMesh()
    {
        var kaleIci = GameObject.Find("Kale içi");
        if (kaleIci == null) throw new InvalidOperationException("Kale içi not found.");
        var origMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MatDir + "/29 Kale içi.asset");
        if (origMesh == null) throw new FileNotFoundException("29 Kale içi.asset not found.");

        var srcVerts = origMesh.vertices;
        var kiT = kaleIci.transform;
        var newMesh = new Mesh();
        newMesh.name = "Safak_Kale ici";
        if (srcVerts.Length > 65000) newMesh.indexFormat = IndexFormat.UInt32;
        newMesh.vertices = srcVerts;
        newMesh.normals = origMesh.normals;
        newMesh.uv = origMesh.uv;
        if (origMesh.tangents != null && origMesh.tangents.Length == srcVerts.Length)
            newMesh.tangents = origMesh.tangents;
        newMesh.subMeshCount = origMesh.subMeshCount;

        int rmSur = 0, rmDoor = 0, rmPortico = 0, rmTrees = 0, rmPool = 0;
        for (int sm = 0; sm < origMesh.subMeshCount; sm++)
        {
            var tris = origMesh.GetTriangles(sm);
            var kept = new List<int>(tris.Length);
            for (int i = 0; i < tris.Length; i += 3)
            {
                var w0 = kiT.TransformPoint(srcVerts[tris[i]]);
                var w1 = kiT.TransformPoint(srcVerts[tris[i + 1]]);
                var w2 = kiT.TransformPoint(srcVerts[tris[i + 2]]);
                var wc = (w0 + w1 + w2) / 3f;
                bool remove = false;

                if (sm == 1) // Sur: original solid mosque cube
                {
                    if (InBox(w0, -27.0f, -3.5f, -0.1f, 7.7f, 56.1f, 70.5f) &&
                        InBox(w1, -27.0f, -3.5f, -0.1f, 7.7f, 56.1f, 70.5f) &&
                        InBox(w2, -27.0f, -3.5f, -0.1f, 7.7f, 56.1f, 70.5f))
                    { remove = true; rmSur++; }
                }
                else if (sm == 6 || sm == 7 || sm == 8) // Kandil, Demir, Kiriş: center bay doorway window
                {
                    if (InBox(w0, -17.5f, -13.5f, -0.1f, 4.7f, 55.5f, 56.4f) &&
                        InBox(w1, -17.5f, -13.5f, -0.1f, 4.7f, 55.5f, 56.4f) &&
                        InBox(w2, -17.5f, -13.5f, -0.1f, 4.7f, 55.5f, 56.4f))
                    { remove = true; rmDoor++; }
                }
                else if (sm == 0 || sm == 2 || sm == 11) // Avlu, Kireçtaşı, Çini: cramped front portico/revak
                {
                    if (wc.y > 0.05f && InBox(wc, -27.9f, -3.7f, 0.05f, 7.9f, 53.85f, 56.10f))
                    { remove = true; rmPortico++; }
                }
                else if (sm == 13) // Yamaç: dark cone tree foliage
                {
                    remove = true; rmTrees++;
                }
                else if (sm == 3) // Ceviz: old cone tree trunks
                {
                    for (int t = 0; t < OldTreePositions.Length; t++)
                    {
                        float dx = wc.x - OldTreePositions[t].x;
                        float dz = wc.z - OldTreePositions[t].z;
                        if (dx * dx + dz * dz < 1.32f && wc.y < 6.0f)
                        { remove = true; rmTrees++; break; }
                    }
                }
                else if (sm == 12) // Su: flat static central pool slab (replaced by animated AvluCesmesi)
                {
                    remove = true; rmPool++;
                }

                if (!remove)
                {
                    kept.Add(tris[i]);
                    kept.Add(tris[i + 1]);
                    kept.Add(tris[i + 2]);
                }
            }
            newMesh.SetTriangles(kept, sm);
        }
        newMesh.RecalculateBounds();
        string kiAssetPath = MatDir + "/Safak_Kale ici.asset";
        var oldKi = AssetDatabase.LoadAssetAtPath<Mesh>(kiAssetPath);
        if (oldKi != null) AssetDatabase.DeleteAsset(kiAssetPath);
        AssetDatabase.CreateAsset(newMesh, kiAssetPath);
        kaleIci.GetComponent<MeshFilter>().sharedMesh = newMesh;

        int disCols = 0;
        foreach (var bc in kaleIci.GetComponents<BoxCollider>())
        {
            Vector3 wc = kiT.TransformPoint(bc.center);
            // Solid mosque box (BC[28])
            if (Mathf.Abs(bc.center.x - (-6.10f)) < 0.25f && Mathf.Abs(bc.center.z - 27.76f) < 0.25f && bc.size.x > 8f)
            {
                bc.enabled = false; disCols++;
            }
            // Mosque front portico pillar colliders (BC[24..27])
            else if (Mathf.Abs(wc.z - 55.0f) < 0.6f && wc.x >= -27.0f && wc.x <= -3.8f && bc.size.x < 1.0f)
            {
                bc.enabled = false; disCols++;
            }
            // Old cone tree trunk colliders (BC[30..34])
            else
            {
                for (int t = 0; t < OldTreePositions.Length; t++)
                {
                    if (Mathf.Abs(wc.x - OldTreePositions[t].x) < 0.6f && Mathf.Abs(wc.z - OldTreePositions[t].z) < 0.6f && bc.size.x <= 1.5f)
                    {
                        bc.enabled = false; disCols++; break;
                    }
                }
            }
        }
        EditorUtility.SetDirty(kaleIci);
        return $"KaleIci(sur={rmSur},door={rmDoor},portico={rmPortico},trees={rmTrees},pool={rmPool},disBC={disCols})";
    }

    static int TidyHarput1122Clutter()
    {
        var hub = GameObject.Find("Harput • 1122");
        if (hub == null) return 0;
        int hidden = 0;
        foreach (Transform ch in hub.transform)
        {
            Vector3 p = ch.position;
            // Remove obstructing arcade right in front of Mosque entrance (z=54, x:-16.5..-7.5)
            if (Mathf.Abs(p.z - 54.0f) < 1.0f && p.x >= -16.5f && p.x <= -7.5f)
            {
                if (ch.name == "Sütun" || ch.name == "Başlık" || ch.name == "Kemer kirişi")
                {
                    if (ch.gameObject.activeSelf) { ch.gameObject.SetActive(false); hidden++; }
                }
                else if (ch.name == "Işık")
                {
                    ch.position = new Vector3(-15.45f, 4.4f, 54.5f);
                }
            }
            // Remove scattered generic barrels along south wall & east wall (keep 3 Mühürlü fıçı untouched!)
            else if (ch.name == "Fıçı")
            {
                bool southRow = Mathf.Abs(p.z - 14.0f) < 0.8f && p.x >= -23.0f && p.x <= 15.0f;
                bool eastRow = Mathf.Abs(p.x - 24.0f) < 0.8f && p.z >= 18.0f && p.z <= 62.0f;
                if (southRow || eastRow)
                {
                    if (ch.gameObject.activeSelf) { ch.gameObject.SetActive(false); hidden++; }
                }
            }
        }
        return hidden;
    }

    static int BuildCourtyardDecor(
        Material matMese, Material matWalkway, Material matSaman,
        Material matSelvi, Material matCali, Material matToprak,
        Material matHedef, Material matKafes, Material matHavuz)
    {
        const string rootName = "Harput • Avlu Dekoru";
        var old = GameObject.Find(rootName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var root = new GameObject(rootName);
        var matCeviz = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Ceviz.mat");
        var matKiris = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Kiriş.mat");
        var matDemir = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Demir.mat");
        var matCelik = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Çelik.mat");
        var matPirinc = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Pirinç.mat");
        var matBordo = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Bordo.mat");
        var matTas = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Sur.mat");
        var matKirec = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Kireçtaşı.mat");
        var matKeten = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Keten.mat");
        var matAlevDis = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Alev dış.mat");
        var matAlevIc = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Alev iç.mat");

        int count = 0;

        // A. Clean stone walkways (no colliders)
        var paths = new GameObject("Taş Yollar").transform;
        paths.SetParent(root.transform, false);
        count += AddWalkway(paths, "Yol_Zindan_Avlu", new Vector3(3.5f, 0.012f, 22.0f), new Vector3(3.2f, 0.02f, 12.0f), 0f, matWalkway);
        count += AddWalkway(paths, "Yol_Cami_Onu", new Vector3(-15.45f, 0.012f, 52.0f), new Vector3(8.0f, 0.02f, 7.6f), 0f, matWalkway);
        count += AddWalkway(paths, "Yol_Merdiven", new Vector3(10.0f, 0.012f, 64.5f), new Vector3(3.6f, 0.02f, 11.0f), 0f, matWalkway);
        count += AddWalkway(paths, "Yol_Dogu_Yani", new Vector3(12.5f, 0.012f, 34.0f), new Vector3(12.0f, 0.02f, 2.8f), 0f, matWalkway);
        count += AddWalkway(paths, "Yol_Kuzey_Cami", new Vector3(-1.0f, 0.012f, 53.0f), new Vector3(21.0f, 0.02f, 2.6f), 0f, matWalkway);

        // B. Mosque Entrance Wide Pointed Arch + Soft Stone-Lattice Windows
        var mosqueTrim = new GameObject("Cami Önü").transform;
        mosqueTrim.SetParent(root.transform, false);
        count += BuildMosquePortalAndWindows(mosqueTrim, matKirec, matPirinc, matKafes);

        // C. Layered Natural Cypress/Pine Trees & Planter Shrubs
        var trees = new GameObject("Selvi Ağaçları").transform;
        trees.SetParent(root.transform, false);
        Vector3[] treePos = {
            new Vector3(-25.8f, 0f, 24.8f),
            new Vector3(25.5f, 0f, 30.7f),
            new Vector3(-25.5f, 0f, 40.9f),
            new Vector3(25.5f, 0f, 51.1f),
            new Vector3(24.5f, 0f, 12.2f),
            new Vector3(-25.5f, 0f, 53.5f)
        };
        float[] treeScale = { 1.05f, 0.96f, 1.08f, 0.98f, 0.90f, 0.94f };
        for (int i = 0; i < treePos.Length; i++)
        {
            var tg = new GameObject("Selvi_" + i).transform;
            tg.SetParent(trees, false);
            tg.position = treePos[i];
            count += BuildLayeredCypress(tg, matKiris, matSelvi, matKirec, treeScale[i], i);
        }
        Vector3[] planterPos = {
            new Vector3(-19.2f, 0f, 54.6f),
            new Vector3(-11.6f, 0f, 54.6f),
            new Vector3(-14.6f, 0f, 34.0f),
            new Vector3(-5.4f, 0f, 34.0f)
        };
        for (int i = 0; i < planterPos.Length; i++)
        {
            var pg = new GameObject("Saksı_" + i).transform;
            pg.SetParent(trees, false);
            pg.position = planterPos[i];
            count += BuildStonePlanter(pg, matKirec, matCali);
        }

        // D. SW corner is now occupied by root HorseStable (consolidated hay/crates/sacks/horses)

        // E. Kuşatma Köşesi: Mancınık + 10-boulder pyramid + warm lantern
        var catRoot = new GameObject("Mancınık").transform;
        catRoot.SetParent(root.transform, false);
        catRoot.position = new Vector3(-22.5f, 0f, 32.5f);
        catRoot.rotation = Quaternion.Euler(0f, 35f, 0f);
        count += BuildCatapult(catRoot, matMese, matKiris, matDemir, matPirinc, matTas);

        var pile = new GameObject("Taş Gülleler").transform;
        pile.SetParent(root.transform, false);
        pile.position = new Vector3(-19.6f, 0f, 34.2f);
        float br = 0.28f;
        Vector3[] bPts = {
            new Vector3(-0.56f, br, -0.56f), new Vector3(0f, br, -0.56f), new Vector3(0.56f, br, -0.56f),
            new Vector3(-0.56f, br, 0f), new Vector3(0f, br, 0f), new Vector3(0.56f, br, 0f),
            new Vector3(-0.28f, br, 0.52f),
            new Vector3(-0.28f, br + 0.44f, -0.28f), new Vector3(0.28f, br + 0.44f, -0.28f),
            new Vector3(0f, br + 0.86f, -0.28f)
        };
        for (int i = 0; i < bPts.Length; i++)
        {
            var sp = Prim(PrimitiveType.Sphere, "Gülle_" + i, pile, bPts[i], Vector3.one * (br * 2f), Vector3.zero, matTas, i < 6);
            GameObjectUtility.SetStaticEditorFlags(sp, PropStatic);
            count++;
        }
        var catLantern = new GameObject("Kuşatma Feneri").transform;
        catLantern.SetParent(root.transform, false);
        catLantern.position = new Vector3(-19.6f, 0f, 30.2f);
        count += BuildBrazier(catLantern, matDemir, matKirec, matAlevDis, matAlevIc, 8.0f, 8.5f);

        // F. Çıkrıklı Taş Su Kuyusu
        var well = new GameObject("Taş Su Kuyusu").transform;
        well.SetParent(root.transform, false);
        well.position = new Vector3(-5.5f, 0f, 16.0f);
        count += BuildStoneWell(well, matTas, matKirec, matCeviz, matKiris, matDemir, matKeten, matHavuz);

        // G. Askeri Talim & Demirci Köşesi (SE Courtyard)
        var training = new GameObject("Talim ve Demirci").transform;
        training.SetParent(root.transform, false);
        count += BuildForgeAndAnvil(training, new Vector3(24.8f, 0f, 16.2f), matTas, matKiris, matCeviz, matDemir, matHavuz, matAlevDis, matAlevIc);
        count += BuildTrainingDummy(training, new Vector3(18.5f, 0f, 18.8f), matKiris, matSaman, matKeten, matCeviz, matDemir);
        count += BuildArcheryTarget(training, new Vector3(21.2f, 0f, 13.8f), matKiris, matSaman, matHedef, matCelik);

        var rack1 = new GameObject("Silahlık_Doğu").transform;
        rack1.SetParent(training, false);
        rack1.position = new Vector3(26.2f, 0f, 37.5f);
        rack1.rotation = Quaternion.Euler(0f, -90f, 0f);
        count += BuildWeaponRack(rack1, matCeviz, matDemir, matCelik, matPirinc);

        var rack2 = new GameObject("Silahlık_Güney").transform;
        rack2.SetParent(training, false);
        rack2.position = new Vector3(-11.2f, 0f, 12.2f);
        count += BuildWeaponRack(rack2, matCeviz, matDemir, matCelik, matPirinc);

        // H. Iron Burning Braziers (all shadow-free)
        Vector3[] brazierPos = {
            new Vector3(-20.4f, 0f, 52.8f),
            new Vector3(-10.4f, 0f, 52.8f),
            new Vector3(-0.4f, 0f, 17.5f),
            new Vector3(9.6f, 0f, 17.5f),
            new Vector3(4.2f, 0f, 69.2f),
            new Vector3(15.8f, 0f, 69.2f)
        };
        var brazierGroup = new GameObject("Meşale Mangalları").transform;
        brazierGroup.SetParent(root.transform, false);
        for (int i = 0; i < brazierPos.Length; i++)
        {
            var b = new GameObject("Mangal_" + i).transform;
            b.SetParent(brazierGroup, false);
            b.position = brazierPos[i];
            count += BuildBrazier(b, matDemir, matKirec, matAlevDis, matAlevIc, 7.5f, 7.5f);
        }

        // I. Artuklu Banner Poles & Wall Banners
        Vector3[] bannerPos = {
            new Vector3(-25.8f, 0f, 25.0f),
            new Vector3(-25.8f, 0f, 41.0f),
            new Vector3(26.4f, 0f, 22.0f),
            new Vector3(26.4f, 0f, 44.0f),
            new Vector3(-6.2f, 0f, 69.5f),
            new Vector3(18.5f, 0f, 69.5f)
        };
        float[] bannerYaw = { 90f, 90f, -90f, -90f, 180f, 180f };
        var bannerGroup = new GameObject("Artuklu Sancakları").transform;
        bannerGroup.SetParent(root.transform, false);
        for (int i = 0; i < bannerPos.Length; i++)
        {
            var bp = new GameObject("Sancak_" + i).transform;
            bp.SetParent(bannerGroup, false);
            bp.position = bannerPos[i];
            bp.rotation = Quaternion.Euler(0f, bannerYaw[i], 0f);
            count += BuildBanner(bp, matKiris, matBordo, matPirinc);
        }

        // 6 Wall-hung burgundy-gold Artuklu banners on fortress walls
        Vector3[] wallBannerPos = {
            new Vector3(-28.4f, 4.4f, 28.0f),
            new Vector3(-28.4f, 4.4f, 38.0f),
            new Vector3(28.4f, 4.4f, 24.0f),
            new Vector3(28.4f, 4.4f, 46.0f),
            new Vector3(10.0f, 4.6f, 74.2f),
            new Vector3(-8.0f, 4.4f, 10.6f)
        };
        float[] wallBannerYaw = { 90f, 90f, -90f, -90f, 180f, 0f };
        for (int i = 0; i < wallBannerPos.Length; i++)
        {
            var wb = new GameObject("DuvarSancağı_" + i).transform;
            wb.SetParent(bannerGroup, false);
            wb.position = wallBannerPos[i];
            wb.rotation = Quaternion.Euler(0f, wallBannerYaw[i], 0f);
            var bar = Prim(PrimitiveType.Cylinder, "Askı", wb, new Vector3(0f, 1.3f, 0.08f), new Vector3(0.08f, 0.65f, 0.08f), new Vector3(0f, 0f, 90f), matPirinc, false);
            var cloth = Prim(PrimitiveType.Cube, "Kumaş", wb, new Vector3(0f, 0f, 0.08f), new Vector3(1.1f, 2.5f, 0.04f), Vector3.zero, matBordo, false);
            GameObjectUtility.SetStaticEditorFlags(bar, PropStatic);
            GameObjectUtility.SetStaticEditorFlags(cloth, PropStatic);
            count += 2;
        }

        // J. Handcart, clay amphorae, stone benches, wall-base rock/grass tufts (Erzak Deposu consolidated into HorseStable)
        var cart = new GameObject("El Arabası").transform;
        cart.SetParent(root.transform, false);
        cart.position = new Vector3(-3.2f, 0f, 23.0f);
        cart.rotation = Quaternion.Euler(0f, 28f, 0f);
        count += BuildHandcart(cart, matMese, matKiris, matDemir, matKeten);

        var life = new GameObject("Kale Yaşamı").transform;
        life.SetParent(root.transform, false);
        // Clay jars / amphorae clusters
        Vector3[] jarClusters = {
            new Vector3(-7.4f, 0f, 16.4f),
            new Vector3(-21.2f, 0f, 54.4f),
            new Vector3(-15.0f, 0f, 18.8f),
            new Vector3(23.5f, 0f, 20.5f)
        };
        for (int i = 0; i < jarClusters.Length; i++)
            count += BuildJarCluster(life, jarClusters[i], matToprak, i);

        // 4 carved stone benches around central plaza & Mosque terrace
        Vector3[] benchPos = {
            new Vector3(-10.0f, 0f, 27.6f),
            new Vector3(-10.0f, 0f, 40.4f),
            new Vector3(-18.2f, 0f, 49.0f),
            new Vector3(-12.6f, 0f, 49.0f)
        };
        for (int i = 0; i < benchPos.Length; i++)
            count += BuildStoneBench(life, benchPos[i], matKirec, matTas);

        // Small stone & dry grass tufts softening wall bases (no colliders)
        Vector3[] tuftPos = {
            new Vector3(-27.2f, 0f, 16.5f), new Vector3(-27.2f, 0f, 28.0f), new Vector3(-27.2f, 0f, 36.0f),
            new Vector3(-27.2f, 0f, 45.0f), new Vector3(27.2f, 0f, 26.0f), new Vector3(27.2f, 0f, 34.0f),
            new Vector3(27.2f, 0f, 42.0f), new Vector3(27.2f, 0f, 56.0f), new Vector3(-14.5f, 0f, 11.4f),
            new Vector3(-3.0f, 0f, 11.4f), new Vector3(13.5f, 0f, 11.4f), new Vector3(22.0f, 0f, 11.4f)
        };
        for (int i = 0; i < tuftPos.Length; i++)
            count += BuildWallTuft(life, tuftPos[i], matTas, i % 2 == 0 ? matSaman : matCali);

        return count;
    }

    static int BuildMosquePortalAndWindows(Transform parent, Material lime, Material brass, Material lattice)
    {
        int c = 0;
        // Graceful wide pointed Artuklu limestone arch framing the open doorway (-17.10..-13.80, z=56.20)
        var portal = new GameObject("UluCami_TaçKapı").transform;
        portal.SetParent(parent, false);
        portal.position = new Vector3(-15.45f, 0f, 56.12f);
        c += SBox("Sol_Söve", portal, new Vector3(-1.92f, 2.35f, 0f), new Vector3(0.46f, 4.70f, 0.56f), Vector3.zero, lime, false);
        c += SBox("Sağ_Söve", portal, new Vector3(1.92f, 2.35f, 0f), new Vector3(0.46f, 4.70f, 0.56f), Vector3.zero, lime, false);
        c += SBox("Üst_Kemer_Sol", portal, new Vector3(-1.02f, 4.95f, 0f), new Vector3(2.15f, 0.44f, 0.56f), new Vector3(0f, 0f, 22f), lime, false);
        c += SBox("Üst_Kemer_Sağ", portal, new Vector3(1.02f, 4.95f, 0f), new Vector3(2.15f, 0.44f, 0.56f), new Vector3(0f, 0f, -22f), lime, false);
        c += SBox("Kilit_Taşı", portal, new Vector3(0f, 5.42f, -0.06f), new Vector3(0.56f, 0.56f, 0.62f), Vector3.zero, brass, false);
        c += SBox("Taç_Korniş", portal, new Vector3(0f, 5.88f, -0.08f), new Vector3(4.65f, 0.28f, 0.72f), Vector3.zero, lime, false);

        // Soft carved stone-lattice exterior window grilles replacing bright yellow glow
        float[] winXs = { -22.5f, -8.5f };
        for (int i = 0; i < winXs.Length; i++)
        {
            var wg = new GameObject("Cami_Pencere_" + i).transform;
            wg.SetParent(parent, false);
            wg.position = new Vector3(winXs[i], 2.35f, 56.08f);
            c += SBox("Çerçeve", wg, new Vector3(0f, 0f, 0.02f), new Vector3(1.85f, 2.55f, 0.14f), Vector3.zero, lime, false);
            c += SBox("Kafes", wg, new Vector3(0f, 0f, -0.06f), new Vector3(1.48f, 2.18f, 0.06f), Vector3.zero, lattice, false);
        }
        return c;
    }

    static int BuildLayeredCypress(Transform parent, Material bark, Material foliage, Material stone, float scale, int seed)
    {
        int c = 0;
        var ring = Prim(PrimitiveType.Cylinder, "Kaide", parent, new Vector3(0f, 0.14f, 0f), new Vector3(1.55f * scale, 0.14f, 1.55f * scale), Vector3.zero, stone, true);
        GameObjectUtility.SetStaticEditorFlags(ring, PropStatic); c++;

        var trunk = Prim(PrimitiveType.Cylinder, "Gövde", parent, new Vector3(0f, 1.65f * scale, 0f), new Vector3(0.42f * scale, 1.65f * scale, 0.42f * scale), Vector3.zero, bark, true);
        GameObjectUtility.SetStaticEditorFlags(trunk, PropStatic); c++;

        // 7 organically layered foliage ellipsoids forming a natural Anatolian cypress/pine silhouette
        Vector4[] tiers = {
            new Vector4(0.0f, 2.3f, 0.0f, 2.15f),
            new Vector4(0.14f, 3.3f, -0.08f, 1.95f),
            new Vector4(-0.12f, 4.3f, 0.10f, 1.72f),
            new Vector4(0.08f, 5.2f, 0.05f, 1.48f),
            new Vector4(-0.08f, 6.0f, -0.06f, 1.24f),
            new Vector4(0.04f, 6.8f, 0.04f, 0.96f),
            new Vector4(0.0f, 7.5f, 0.0f, 0.62f)
        };
        for (int i = 0; i < tiers.Length; i++)
        {
            float sx = tiers[i].w * scale;
            float sy = tiers[i].w * 0.72f * scale;
            float sz = tiers[i].w * (0.94f + 0.12f * ((i + seed) % 2)) * scale;
            var cl = Prim(PrimitiveType.Sphere, "Yaprak_" + i, parent,
                new Vector3(tiers[i].x * scale, tiers[i].y * scale, tiers[i].z * scale),
                new Vector3(sx, sy, sz),
                new Vector3((i * 7 + seed * 11) % 20 - 10, (i * 37 + seed * 23) % 360, 0f),
                foliage, false);
            GameObjectUtility.SetStaticEditorFlags(cl, PropStatic);
            c++;
        }
        return c;
    }

    static int BuildStonePlanter(Transform parent, Material stone, Material shrub)
    {
        int c = 0;
        c += SBox("Saksı", parent, new Vector3(0f, 0.34f, 0f), new Vector3(1.18f, 0.68f, 1.18f), Vector3.zero, stone, true);
        c += SBox("Kenar", parent, new Vector3(0f, 0.70f, 0f), new Vector3(1.30f, 0.12f, 1.30f), Vector3.zero, stone, false);
        var s1 = Prim(PrimitiveType.Sphere, "Çalı_Ana", parent, new Vector3(0f, 1.05f, 0f), new Vector3(1.12f, 0.85f, 1.12f), Vector3.zero, shrub, false);
        var s2 = Prim(PrimitiveType.Sphere, "Çalı_Yan1", parent, new Vector3(0.32f, 0.96f, 0.22f), new Vector3(0.68f, 0.62f, 0.68f), Vector3.zero, shrub, false);
        var s3 = Prim(PrimitiveType.Sphere, "Çalı_Yan2", parent, new Vector3(-0.30f, 0.98f, -0.20f), new Vector3(0.66f, 0.60f, 0.66f), Vector3.zero, shrub, false);
        GameObjectUtility.SetStaticEditorFlags(s1, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(s2, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(s3, PropStatic);
        c += 3;
        return c;
    }

    static int BuildStableCorner(Transform parent, Material straw, Material wood, Material beam, Material brass, Material water)
    {
        int c = 0;
        // 6 stacked golden hay bales
        Vector3[] bales = {
            new Vector3(-1.4f, 0.36f, -0.8f), new Vector3(-0.1f, 0.36f, -0.8f), new Vector3(-1.4f, 0.36f, 0.2f),
            new Vector3(-0.75f, 1.05f, -0.8f), new Vector3(-1.4f, 1.05f, -0.3f), new Vector3(-0.75f, 1.72f, -0.8f)
        };
        float[] byaw = { 4f, -6f, 12f, -3f, 8f, 15f };
        for (int i = 0; i < bales.Length; i++)
            c += SBox("Saman_" + i, parent, bales[i], new Vector3(1.18f, 0.70f, 0.76f), new Vector3(0f, byaw[i], 0f), straw, i < 3);

        // Wooden feed/water trough
        c += SBox("Yalak_Gövde", parent, new Vector3(1.45f, 0.34f, -0.6f), new Vector3(1.85f, 0.56f, 0.74f), Vector3.zero, wood, true);
        c += SBox("Yalak_Su", parent, new Vector3(1.45f, 0.63f, -0.6f), new Vector3(1.62f, 0.04f, 0.52f), Vector3.zero, water, false);

        // Rustic paddock fence rails + 2 hitching posts with brass rings
        c += SBox("Çit_Direk1", parent, new Vector3(-2.4f, 0.58f, 1.2f), new Vector3(0.16f, 1.16f, 0.16f), Vector3.zero, beam, true);
        c += SBox("Çit_Direk2", parent, new Vector3(0.2f, 0.58f, 1.2f), new Vector3(0.16f, 1.16f, 0.16f), Vector3.zero, beam, true);
        c += SBox("Çit_Direk3", parent, new Vector3(2.8f, 0.58f, 1.2f), new Vector3(0.16f, 1.16f, 0.16f), Vector3.zero, beam, true);
        c += SBox("Çit_Üst", parent, new Vector3(0.2f, 0.92f, 1.2f), new Vector3(5.3f, 0.10f, 0.10f), Vector3.zero, wood, false);
        c += SBox("Çit_Alt", parent, new Vector3(0.2f, 0.48f, 1.2f), new Vector3(5.3f, 0.10f, 0.10f), Vector3.zero, wood, false);
        var ring1 = Prim(PrimitiveType.Sphere, "Halka_1", parent, new Vector3(-2.4f, 0.86f, 1.32f), Vector3.one * 0.14f, Vector3.zero, brass, false);
        var ring2 = Prim(PrimitiveType.Sphere, "Halka_2", parent, new Vector3(2.8f, 0.86f, 1.32f), Vector3.one * 0.14f, Vector3.zero, brass, false);
        GameObjectUtility.SetStaticEditorFlags(ring1, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(ring2, PropStatic);
        c += 2;
        return c;
    }

    static int BuildStoneWell(Transform parent, Material stone, Material lime, Material wood, Material beam, Material iron, Material rope, Material water)
    {
        int c = 0;
        int sides = 8;
        float r = 1.05f;
        for (int i = 0; i < sides; i++)
        {
            float ang = i * (360f / sides);
            float rad = ang * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Sin(rad) * r, 0.52f, Mathf.Cos(rad) * r);
            c += SBox("KuyuTaş_" + i, parent, p, new Vector3(0.92f, 1.04f, 0.30f), new Vector3(0f, ang, 0f), stone, true);
        }
        var rim = Prim(PrimitiveType.Cylinder, "Bilezik", parent, new Vector3(0f, 1.06f, 0f), new Vector3(2.42f, 0.08f, 2.42f), Vector3.zero, lime, false);
        GameObjectUtility.SetStaticEditorFlags(rim, PropStatic); c++;
        var ws = Prim(PrimitiveType.Cylinder, "KuyuSuyu", parent, new Vector3(0f, 0.58f, 0f), new Vector3(1.88f, 0.02f, 1.88f), Vector3.zero, water, false);
        var wsmr = ws.GetComponent<MeshRenderer>(); wsmr.shadowCastingMode = ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(ws, PropStatic); c++;

        // Support posts + pitched wooden roof
        c += SBox("Direk_Sol", parent, new Vector3(-1.12f, 1.85f, 0f), new Vector3(0.18f, 2.55f, 0.18f), Vector3.zero, beam, false);
        c += SBox("Direk_Sağ", parent, new Vector3(1.12f, 1.85f, 0f), new Vector3(0.18f, 2.55f, 0.18f), Vector3.zero, beam, false);
        c += SBox("Çatı_Ön", parent, new Vector3(0f, 3.30f, 0.58f), new Vector3(2.85f, 0.12f, 1.55f), new Vector3(32f, 0f, 0f), wood, false);
        c += SBox("Çatı_Arka", parent, new Vector3(0f, 3.30f, -0.58f), new Vector3(2.85f, 0.12f, 1.55f), new Vector3(-32f, 0f, 0f), wood, false);
        c += SBox("Mahya", parent, new Vector3(0f, 3.72f, 0f), new Vector3(2.90f, 0.14f, 0.16f), Vector3.zero, beam, false);

        // Windlass axle, iron crank, rope & hanging bucket
        var axle = Prim(PrimitiveType.Cylinder, "Çıkrık", parent, new Vector3(0f, 2.25f, 0f), new Vector3(0.20f, 1.24f, 0.20f), new Vector3(0f, 0f, 90f), wood, false);
        GameObjectUtility.SetStaticEditorFlags(axle, PropStatic); c++;
        c += SBox("Kol_1", parent, new Vector3(1.26f, 2.12f, 0f), new Vector3(0.06f, 0.34f, 0.06f), Vector3.zero, iron, false);
        c += SBox("Kol_2", parent, new Vector3(1.42f, 1.96f, 0f), new Vector3(0.32f, 0.06f, 0.06f), Vector3.zero, iron, false);
        var rp = Prim(PrimitiveType.Cylinder, "İp", parent, new Vector3(0f, 1.72f, 0f), new Vector3(0.04f, 0.52f, 0.04f), Vector3.zero, rope, false);
        GameObjectUtility.SetStaticEditorFlags(rp, PropStatic); c++;
        var bucket = Prim(PrimitiveType.Cylinder, "Kova", parent, new Vector3(0f, 1.28f, 0f), new Vector3(0.36f, 0.22f, 0.36f), Vector3.zero, wood, false);
        GameObjectUtility.SetStaticEditorFlags(bucket, PropStatic); c++;
        return c;
    }

    static int BuildForgeAndAnvil(Transform parent, Vector3 pos, Material stone, Material beam, Material wood, Material iron, Material water, Material flameOut, Material flameIn)
    {
        int c = 0;
        var fg = new GameObject("Demirci Ocağı").transform;
        fg.SetParent(parent, false);
        fg.position = pos;
        fg.rotation = Quaternion.Euler(0f, -90f, 0f);
        c += SBox("Ocak_Taban", fg, new Vector3(0f, 0.55f, 0f), new Vector3(2.2f, 1.1f, 1.4f), Vector3.zero, stone, true);
        c += SBox("Baca", fg, new Vector3(0f, 2.15f, -0.45f), new Vector3(1.25f, 2.3f, 0.58f), Vector3.zero, stone, false);
        var emb1 = Prim(PrimitiveType.Sphere, "KorDış", fg, new Vector3(0f, 1.18f, 0.12f), new Vector3(0.85f, 0.32f, 0.65f), Vector3.zero, flameOut, false);
        var emb2 = Prim(PrimitiveType.Sphere, "Korİç", fg, new Vector3(0f, 1.22f, 0.14f), new Vector3(0.45f, 0.26f, 0.36f), Vector3.zero, flameIn, false);
        emb1.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        emb2.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        c += 2;

        var lg = new GameObject("Ocak Işığı");
        lg.transform.SetParent(fg, false);
        lg.transform.localPosition = new Vector3(0f, 1.65f, 0.35f);
        var lt = lg.AddComponent<Light>();
        lt.type = LightType.Point;
        lt.color = new Color(1.0f, 0.52f, 0.18f);
        lt.intensity = 6.5f;
        lt.range = 6.5f;
        lt.shadows = LightShadows.None;

        // Iron anvil on oak stump
        var stump = Prim(PrimitiveType.Cylinder, "Kütük", fg, new Vector3(-1.55f, 0.38f, 0.95f), new Vector3(0.68f, 0.38f, 0.68f), Vector3.zero, beam, true);
        GameObjectUtility.SetStaticEditorFlags(stump, PropStatic); c++;
        c += SBox("Örs_Taban", fg, new Vector3(-1.55f, 0.84f, 0.95f), new Vector3(0.42f, 0.22f, 0.34f), Vector3.zero, iron, false);
        c += SBox("Örs_Üst", fg, new Vector3(-1.55f, 1.02f, 0.95f), new Vector3(0.86f, 0.18f, 0.36f), Vector3.zero, iron, false);

        // Quench tub & firewood stack
        var tub = Prim(PrimitiveType.Cylinder, "Su_Teknesi", fg, new Vector3(1.55f, 0.36f, 0.85f), new Vector3(0.76f, 0.36f, 0.76f), Vector3.zero, wood, true);
        GameObjectUtility.SetStaticEditorFlags(tub, PropStatic); c++;
        var tw = Prim(PrimitiveType.Cylinder, "Su", fg, new Vector3(1.55f, 0.73f, 0.85f), new Vector3(0.66f, 0.02f, 0.66f), Vector3.zero, water, false);
        tw.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(tw, PropStatic); c++;

        for (int i = 0; i < 4; i++)
        {
            var log = Prim(PrimitiveType.Cylinder, "Odun_" + i, fg, new Vector3(-1.8f + (i % 2) * 0.24f, 0.16f + (i / 2) * 0.22f, -0.35f), new Vector3(0.22f, 0.56f, 0.22f), new Vector3(0f, 0f, 90f), beam, false);
            GameObjectUtility.SetStaticEditorFlags(log, PropStatic); c++;
        }
        return c;
    }

    static int BuildTrainingDummy(Transform parent, Vector3 pos, Material beam, Material straw, Material tunic, Material wood, Material iron)
    {
        int c = 0;
        var dg = new GameObject("Talim Mankeni").transform;
        dg.SetParent(parent, false);
        dg.position = pos;
        dg.rotation = Quaternion.Euler(0f, -125f, 0f);
        var baseDisc = Prim(PrimitiveType.Cylinder, "Kaide", dg, new Vector3(0f, 0.08f, 0f), new Vector3(0.95f, 0.08f, 0.95f), Vector3.zero, wood, true);
        GameObjectUtility.SetStaticEditorFlags(baseDisc, PropStatic); c++;
        c += SBox("Direk", dg, new Vector3(0f, 0.98f, 0f), new Vector3(0.16f, 1.85f, 0.16f), Vector3.zero, beam, true);
        c += SBox("Kol_Direk", dg, new Vector3(0f, 1.38f, 0f), new Vector3(1.25f, 0.14f, 0.14f), Vector3.zero, beam, false);
        var torso = Prim(PrimitiveType.Cylinder, "Gövde", dg, new Vector3(0f, 1.24f, 0f), new Vector3(0.56f, 0.42f, 0.42f), Vector3.zero, tunic, false);
        var head = Prim(PrimitiveType.Sphere, "Baş", dg, new Vector3(0f, 1.88f, 0f), new Vector3(0.38f, 0.42f, 0.38f), Vector3.zero, straw, false);
        var shield = Prim(PrimitiveType.Cylinder, "Kalkan", dg, new Vector3(0.58f, 1.28f, 0.16f), new Vector3(0.58f, 0.04f, 0.58f), new Vector3(90f, 0f, 0f), iron, false);
        GameObjectUtility.SetStaticEditorFlags(torso, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(head, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(shield, PropStatic);
        c += 3;
        return c;
    }

    static int BuildArcheryTarget(Transform parent, Vector3 pos, Material beam, Material straw, Material targetMat, Material steel)
    {
        int c = 0;
        var ag = new GameObject("Okçuluk Hedefi").transform;
        ag.SetParent(parent, false);
        ag.position = pos;
        ag.rotation = Quaternion.Euler(0f, -15f, 0f);
        c += SBox("Ayak_Sol", ag, new Vector3(-0.56f, 0.85f, 0f), new Vector3(0.11f, 1.85f, 0.11f), new Vector3(-12f, 0f, -10f), beam, true);
        c += SBox("Ayak_Sağ", ag, new Vector3(0.56f, 0.85f, 0f), new Vector3(0.11f, 1.85f, 0.11f), new Vector3(-12f, 0f, 10f), beam, true);
        c += SBox("Ayak_Arka", ag, new Vector3(0f, 0.78f, -0.58f), new Vector3(0.11f, 1.75f, 0.11f), new Vector3(28f, 0f, 0f), beam, false);
        var back = Prim(PrimitiveType.Cylinder, "Saman_Disk", ag, new Vector3(0f, 1.24f, 0.08f), new Vector3(1.25f, 0.14f, 1.25f), new Vector3(84f, 0f, 0f), straw, false);
        var face = Prim(PrimitiveType.Quad, "Hedef_Yüzü", ag, new Vector3(0f, 1.24f, 0.23f), new Vector3(1.18f, 1.18f, 1f), new Vector3(-6f, 180f, 0f), targetMat, false);
        GameObjectUtility.SetStaticEditorFlags(back, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(face, PropStatic);
        c += 2;
        // 3 embedded arrows
        Vector3[] aPos = { new Vector3(0.06f, 1.28f, 0.42f), new Vector3(-0.18f, 1.15f, 0.40f), new Vector3(0.22f, 1.38f, 0.41f) };
        for (int i = 0; i < aPos.Length; i++)
        {
            var arrow = Prim(PrimitiveType.Cylinder, "Ok_" + i, ag, aPos[i], new Vector3(0.024f, 0.36f, 0.024f), new Vector3(82f, 0f, 0f), steel, false);
            GameObjectUtility.SetStaticEditorFlags(arrow, PropStatic); c++;
        }
        return c;
    }

    static int BuildJarCluster(Transform parent, Vector3 pos, Material clay, int seed)
    {
        int c = 0;
        var g = new GameObject("KilKüpler_" + seed).transform;
        g.SetParent(parent, false);
        g.position = pos;
        float[] scales = { 0.56f, 0.42f, 0.34f };
        Vector3[] offs = { Vector3.zero, new Vector3(0.48f, 0f, 0.24f), new Vector3(-0.34f, 0f, 0.38f) };
        for (int i = 0; i < 3; i++)
        {
            float s = scales[i];
            var body = Prim(PrimitiveType.Sphere, "Küp_" + i, g, offs[i] + new Vector3(0f, s * 0.65f, 0f), new Vector3(s, s * 1.35f, s), Vector3.zero, clay, i == 0);
            var neck = Prim(PrimitiveType.Cylinder, "Boyun_" + i, g, offs[i] + new Vector3(0f, s * 1.32f, 0f), new Vector3(s * 0.44f, s * 0.22f, s * 0.44f), Vector3.zero, clay, false);
            GameObjectUtility.SetStaticEditorFlags(body, PropStatic);
            GameObjectUtility.SetStaticEditorFlags(neck, PropStatic);
            c += 2;
        }
        return c;
    }

    static int BuildStoneBench(Transform parent, Vector3 pos, Material topMat, Material legMat)
    {
        int c = 0;
        var bg = new GameObject("TaşSeki").transform;
        bg.SetParent(parent, false);
        bg.position = pos;
        c += SBox("Oturak", bg, new Vector3(0f, 0.46f, 0f), new Vector3(2.2f, 0.16f, 0.68f), Vector3.zero, topMat, true);
        c += SBox("Ayak_Sol", bg, new Vector3(-0.82f, 0.22f, 0f), new Vector3(0.32f, 0.44f, 0.58f), Vector3.zero, legMat, false);
        c += SBox("Ayak_Sağ", bg, new Vector3(0.82f, 0.22f, 0f), new Vector3(0.32f, 0.44f, 0.58f), Vector3.zero, legMat, false);
        return c;
    }

    static int BuildWallTuft(Transform parent, Vector3 pos, Material stone, Material grass)
    {
        int c = 0;
        var tg = new GameObject("KöşeDetay").transform;
        tg.SetParent(parent, false);
        tg.position = pos;
        var r1 = Prim(PrimitiveType.Sphere, "Taş", tg, new Vector3(0f, 0.12f, 0f), new Vector3(0.46f, 0.26f, 0.42f), Vector3.zero, stone, false);
        var g1 = Prim(PrimitiveType.Sphere, "Ot1", tg, new Vector3(0.26f, 0.16f, 0.18f), new Vector3(0.38f, 0.34f, 0.34f), Vector3.zero, grass, false);
        var g2 = Prim(PrimitiveType.Sphere, "Ot2", tg, new Vector3(-0.22f, 0.12f, -0.14f), new Vector3(0.32f, 0.26f, 0.28f), Vector3.zero, grass, false);
        GameObjectUtility.SetStaticEditorFlags(r1, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(g1, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(g2, PropStatic);
        c += 3;
        return c;
    }

    static int AddWalkway(Transform parent, string name, Vector3 pos, Vector3 scale, float yaw, Material mat)
    {
        var go = Prim(PrimitiveType.Cube, name, parent, pos, scale, new Vector3(0f, yaw, 0f), mat, false);
        GameObjectUtility.SetStaticEditorFlags(go, PropStatic);
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.shadowCastingMode = ShadowCastingMode.Off;
        return 1;
    }

    static int BuildCatapult(Transform parent, Material wood, Material beam, Material iron, Material brass, Material stone)
    {
        int c = 0;
        c += SBox("Kızak_Sol", parent, new Vector3(-0.95f, 0.14f, 0f), new Vector3(0.28f, 0.28f, 4.4f), Vector3.zero, beam, true);
        c += SBox("Kızak_Sağ", parent, new Vector3(0.95f, 0.14f, 0f), new Vector3(0.28f, 0.28f, 4.4f), Vector3.zero, beam, true);
        c += SBox("Çapraz_Ön", parent, new Vector3(0f, 0.20f, 1.5f), new Vector3(2.2f, 0.22f, 0.26f), Vector3.zero, wood, false);
        c += SBox("Çapraz_Arka", parent, new Vector3(0f, 0.20f, -1.5f), new Vector3(2.2f, 0.22f, 0.26f), Vector3.zero, wood, false);
        c += SBox("Çapraz_Orta", parent, new Vector3(0f, 0.22f, 0.2f), new Vector3(2.2f, 0.24f, 0.30f), Vector3.zero, wood, true);
        c += SBox("Dikme_Sol", parent, new Vector3(-0.95f, 1.25f, 0.2f), new Vector3(0.24f, 2.15f, 0.24f), Vector3.zero, beam, false);
        c += SBox("Dikme_Sağ", parent, new Vector3(0.95f, 1.25f, 0.2f), new Vector3(0.24f, 2.15f, 0.24f), Vector3.zero, beam, false);
        c += SBox("Üst_Kiriş", parent, new Vector3(0f, 2.25f, 0.2f), new Vector3(2.3f, 0.24f, 0.26f), Vector3.zero, beam, false);
        c += SBox("Destek_SolÖn", parent, new Vector3(-0.95f, 1.05f, 0.95f), new Vector3(0.20f, 1.95f, 0.20f), new Vector3(-38f, 0f, 0f), wood, false);
        c += SBox("Destek_SağÖn", parent, new Vector3(0.95f, 1.05f, 0.95f), new Vector3(0.20f, 1.95f, 0.20f), new Vector3(-38f, 0f, 0f), wood, false);
        c += SBox("Destek_SolArka", parent, new Vector3(-0.95f, 1.05f, -0.55f), new Vector3(0.20f, 1.95f, 0.20f), new Vector3(38f, 0f, 0f), wood, false);
        c += SBox("Destek_SağArka", parent, new Vector3(0.95f, 1.05f, -0.55f), new Vector3(0.20f, 1.95f, 0.20f), new Vector3(38f, 0f, 0f), wood, false);
        var axle = Prim(PrimitiveType.Cylinder, "Mil", parent, new Vector3(0f, 0.65f, 0.35f), new Vector3(0.32f, 1.15f, 0.32f), new Vector3(0f, 0f, 90f), iron, false);
        GameObjectUtility.SetStaticEditorFlags(axle, PropStatic); c++;
        c += SBox("Kol", parent, new Vector3(0f, 1.45f, -0.95f), new Vector3(0.22f, 0.22f, 3.8f), new Vector3(26f, 0f, 0f), wood, false);
        c += SBox("Kefe", parent, new Vector3(0f, 2.26f, -2.55f), new Vector3(0.76f, 0.20f, 0.78f), new Vector3(26f, 0f, 0f), iron, false);
        var loaded = Prim(PrimitiveType.Sphere, "Hazır_Gülle", parent, new Vector3(0f, 2.52f, -2.55f), Vector3.one * 0.56f, Vector3.zero, stone, false);
        GameObjectUtility.SetStaticEditorFlags(loaded, PropStatic); c++;
        Vector3[] wPos = {
            new Vector3(-1.18f, 0.42f, 1.45f), new Vector3(1.18f, 0.42f, 1.45f),
            new Vector3(-1.18f, 0.42f, -1.45f), new Vector3(1.18f, 0.42f, -1.45f)
        };
        for (int i = 0; i < wPos.Length; i++)
        {
            var wh = Prim(PrimitiveType.Cylinder, "Teker_" + i, parent, wPos[i], new Vector3(0.84f, 0.11f, 0.84f), new Vector3(0f, 0f, 90f), beam, false);
            var hub = Prim(PrimitiveType.Cylinder, "Göbek_" + i, parent, wPos[i], new Vector3(0.24f, 0.14f, 0.24f), new Vector3(0f, 0f, 90f), brass, false);
            GameObjectUtility.SetStaticEditorFlags(wh, PropStatic);
            GameObjectUtility.SetStaticEditorFlags(hub, PropStatic);
            c += 2;
        }
        return c;
    }

    static int BuildBrazier(Transform parent, Material iron, Material stone, Material flameOut, Material flameIn, float intensity, float range)
    {
        int c = 0;
        var plinth = Prim(PrimitiveType.Cylinder, "Kaide", parent, new Vector3(0f, 0.14f, 0f), new Vector3(0.76f, 0.14f, 0.76f), Vector3.zero, stone, true);
        var leg = Prim(PrimitiveType.Cylinder, "Ayak", parent, new Vector3(0f, 0.62f, 0f), new Vector3(0.20f, 0.46f, 0.20f), Vector3.zero, iron, false);
        var bowl = Prim(PrimitiveType.Cylinder, "Çanak", parent, new Vector3(0f, 1.12f, 0f), new Vector3(0.78f, 0.18f, 0.78f), Vector3.zero, iron, false);
        var rim = Prim(PrimitiveType.Cylinder, "Çember", parent, new Vector3(0f, 1.28f, 0f), new Vector3(0.86f, 0.04f, 0.86f), Vector3.zero, iron, false);
        GameObjectUtility.SetStaticEditorFlags(plinth, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(leg, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(bowl, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(rim, PropStatic);
        c += 4;

        var f1 = Prim(PrimitiveType.Sphere, "AlevDış", parent, new Vector3(0f, 1.48f, 0f), new Vector3(0.42f, 0.62f, 0.42f), Vector3.zero, flameOut, false);
        f1.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        var f2 = Prim(PrimitiveType.Sphere, "Alevİç", parent, new Vector3(0f, 1.44f, 0f), new Vector3(0.24f, 0.44f, 0.24f), Vector3.zero, flameIn, false);
        f2.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        c += 2;

        var lg = new GameObject("Mangal Işığı");
        lg.transform.SetParent(parent, false);
        lg.transform.localPosition = new Vector3(0f, 1.85f, 0f);
        var light = lg.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1.0f, 0.64f, 0.26f);
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        return c;
    }

    static int BuildBanner(Transform parent, Material beam, Material cloth, Material brass)
    {
        var pole = Prim(PrimitiveType.Cylinder, "Direk", parent, new Vector3(0f, 2.3f, 0f), new Vector3(0.11f, 2.3f, 0.11f), Vector3.zero, beam, true);
        var cross = Prim(PrimitiveType.Cylinder, "Çapraz", parent, new Vector3(0.42f, 4.15f, 0f), new Vector3(0.06f, 0.50f, 0.06f), new Vector3(0f, 0f, 90f), brass, false);
        var finial = Prim(PrimitiveType.Sphere, "Alem", parent, new Vector3(0f, 4.7f, 0f), Vector3.one * 0.22f, Vector3.zero, brass, false);
        var flag = Prim(PrimitiveType.Cube, "Bayrak", parent, new Vector3(0.42f, 3.05f, 0f), new Vector3(0.86f, 2.1f, 0.04f), Vector3.zero, cloth, false);
        GameObjectUtility.SetStaticEditorFlags(pole, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(cross, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(finial, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(flag, PropStatic);
        return 4;
    }

    static int BuildWeaponRack(Transform parent, Material wood, Material iron, Material steel, Material brass)
    {
        int c = 0;
        c += SBox("Alt_Sol", parent, new Vector3(-0.95f, 0.12f, 0f), new Vector3(0.18f, 0.24f, 0.65f), Vector3.zero, wood, true);
        c += SBox("Alt_Sağ", parent, new Vector3(0.95f, 0.12f, 0f), new Vector3(0.18f, 0.24f, 0.65f), Vector3.zero, wood, true);
        c += SBox("Dikme_Sol", parent, new Vector3(-0.95f, 0.85f, 0f), new Vector3(0.14f, 1.55f, 0.14f), Vector3.zero, wood, false);
        c += SBox("Dikme_Sağ", parent, new Vector3(0.95f, 0.85f, 0f), new Vector3(0.14f, 1.55f, 0.14f), Vector3.zero, wood, false);
        c += SBox("Raf_Üst", parent, new Vector3(0f, 1.38f, 0f), new Vector3(2.0f, 0.10f, 0.18f), Vector3.zero, wood, false);
        c += SBox("Raf_Alt", parent, new Vector3(0f, 0.42f, 0f), new Vector3(2.0f, 0.10f, 0.28f), Vector3.zero, wood, false);
        for (int i = -1; i <= 1; i++)
        {
            float sx = i * 0.52f;
            c += SBox("Kılıç_" + i, parent, new Vector3(sx, 1.0f, 0.14f), new Vector3(0.06f, 1.05f, 0.02f), new Vector3(-6f, 0f, 0f), steel, false);
            c += SBox("Balçak_" + i, parent, new Vector3(sx, 1.48f, 0.18f), new Vector3(0.24f, 0.04f, 0.04f), Vector3.zero, brass, false);
        }
        // 2 tall leaning spears
        c += SBox("Mızrak_Sol", parent, new Vector3(-1.18f, 1.25f, 0.05f), new Vector3(0.05f, 2.45f, 0.05f), new Vector3(0f, 0f, 5f), wood, false);
        c += SBox("MızrakUç_Sol", parent, new Vector3(-1.29f, 2.48f, 0.05f), new Vector3(0.10f, 0.28f, 0.03f), new Vector3(0f, 0f, 5f), steel, false);
        c += SBox("Mızrak_Sağ", parent, new Vector3(1.18f, 1.25f, 0.05f), new Vector3(0.05f, 2.45f, 0.05f), new Vector3(0f, 0f, -5f), wood, false);
        c += SBox("MızrakUç_Sağ", parent, new Vector3(1.29f, 2.48f, 0.05f), new Vector3(0.10f, 0.28f, 0.03f), new Vector3(0f, 0f, -5f), steel, false);

        var shield = Prim(PrimitiveType.Cylinder, "Kalkan", parent, new Vector3(0f, 0.72f, 0.30f), new Vector3(0.76f, 0.04f, 0.76f), new Vector3(78f, 0f, 0f), iron, false);
        var boss = Prim(PrimitiveType.Sphere, "Kalkan_Göbeği", parent, new Vector3(0f, 0.72f, 0.35f), new Vector3(0.22f, 0.22f, 0.10f), Vector3.zero, brass, false);
        GameObjectUtility.SetStaticEditorFlags(shield, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(boss, PropStatic);
        return c + 2;
    }

    static int BuildSupplyDepot(Transform parent, Material mese, Material ceviz, Material keten, Material tas)
    {
        int c = 0;
        c += SBox("Sandık_1", parent, new Vector3(0f, 0.45f, 0f), new Vector3(0.92f, 0.90f, 0.92f), new Vector3(0f, 8f, 0f), mese, true);
        c += SBox("Sandık_2", parent, new Vector3(1.02f, 0.42f, 0.18f), new Vector3(0.84f, 0.84f, 0.84f), new Vector3(0f, -12f, 0f), ceviz, true);
        c += SBox("Sandık_3", parent, new Vector3(0.45f, 1.24f, 0.08f), new Vector3(0.72f, 0.68f, 0.72f), new Vector3(0f, 22f, 0f), mese, false);
        c += SBox("Blok_1", parent, new Vector3(-1.18f, 0.34f, 0.25f), new Vector3(0.95f, 0.68f, 0.68f), new Vector3(0f, 5f, 0f), tas, true);
        for (int i = 0; i < 3; i++)
        {
            var sack = Prim(PrimitiveType.Sphere, "Çuval_" + i, parent,
                new Vector3(1.65f + (i % 2) * 0.45f, 0.28f + (i == 2 ? 0.36f : 0f), -0.35f + i * 0.22f),
                new Vector3(0.56f, 0.50f, 0.72f), new Vector3(0f, i * 24f, 0f), keten, false);
            GameObjectUtility.SetStaticEditorFlags(sack, PropStatic); c++;
        }
        return c;
    }

    static int BuildHandcart(Transform parent, Material mese, Material kiris, Material iron, Material keten)
    {
        int c = 0;
        c += SBox("Kasa_Taban", parent, new Vector3(0f, 0.56f, 0f), new Vector3(1.22f, 0.12f, 1.75f), Vector3.zero, mese, true);
        c += SBox("Yan_Sol", parent, new Vector3(-0.56f, 0.84f, 0f), new Vector3(0.10f, 0.46f, 1.75f), Vector3.zero, kiris, false);
        c += SBox("Yan_Sağ", parent, new Vector3(0.56f, 0.84f, 0f), new Vector3(0.10f, 0.46f, 1.75f), Vector3.zero, kiris, false);
        c += SBox("Ön_Kapak", parent, new Vector3(0f, 0.84f, 0.82f), new Vector3(1.22f, 0.46f, 0.10f), Vector3.zero, kiris, false);
        c += SBox("Arka_Kapak", parent, new Vector3(0f, 0.84f, -0.82f), new Vector3(1.22f, 0.46f, 0.10f), Vector3.zero, kiris, false);
        c += SBox("Sap_Sol", parent, new Vector3(-0.46f, 0.56f, 1.45f), new Vector3(0.09f, 0.09f, 1.35f), Vector3.zero, kiris, false);
        c += SBox("Sap_Sağ", parent, new Vector3(0.46f, 0.56f, 1.45f), new Vector3(0.09f, 0.09f, 1.35f), Vector3.zero, kiris, false);
        var wl = Prim(PrimitiveType.Cylinder, "Teker_Sol", parent, new Vector3(-0.72f, 0.44f, 0f), new Vector3(0.88f, 0.08f, 0.88f), new Vector3(0f, 0f, 90f), iron, false);
        var wr = Prim(PrimitiveType.Cylinder, "Teker_Sağ", parent, new Vector3(0.72f, 0.44f, 0f), new Vector3(0.88f, 0.08f, 0.88f), new Vector3(0f, 0f, 90f), iron, false);
        var sack = Prim(PrimitiveType.Sphere, "Yük_Çuval", parent, new Vector3(0f, 0.88f, -0.15f), new Vector3(0.82f, 0.52f, 0.96f), Vector3.zero, keten, false);
        GameObjectUtility.SetStaticEditorFlags(wl, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(wr, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(sack, PropStatic);
        return c + 3;
    }

    static void BuildWaterfall(Material matSelale, Material matHavuz, Material matSplash, AudioClip selaleClip)
    {
        const string wfName = "HarputWaterfall";
        var old = GameObject.Find(wfName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var root = new GameObject(wfName);
        root.transform.position = new Vector3(25.0f, 0f, 66.8f);
        root.transform.rotation = Quaternion.Euler(0f, -135f, 0f);

        var matRock = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Kale kayalığı.mat");
        var matRim = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Kireçtaşı.mat");

        SBox("Kaya_Arka", root.transform, new Vector3(0f, 4.4f, -1.5f), new Vector3(4.2f, 8.8f, 2.2f), Vector3.zero, matRock, true, SolidStatic);
        SBox("Kaya_Sol", root.transform, new Vector3(-2.1f, 3.4f, -0.9f), new Vector3(1.8f, 6.8f, 1.8f), new Vector3(0f, 15f, 0f), matRock, true, SolidStatic);
        SBox("Kaya_Sağ", root.transform, new Vector3(2.1f, 3.2f, -0.9f), new Vector3(1.8f, 6.4f, 1.8f), new Vector3(0f, -15f, 0f), matRock, true, SolidStatic);
        SBox("Oluk_Kaya", root.transform, new Vector3(0f, 8.15f, -0.25f), new Vector3(2.6f, 0.55f, 1.4f), new Vector3(8f, 0f, 0f), matRock, false, PropStatic);

        int sides = 8;
        float basinR = 2.35f;
        for (int i = 0; i < sides; i++)
        {
            float ang = i * (360f / sides);
            float rad = ang * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Sin(rad) * basinR, 0.24f, 1.15f + Mathf.Cos(rad) * (basinR * 0.78f));
            var seg = Prim(PrimitiveType.Cube, "HavuzKenar_" + i, root.transform, p, new Vector3(1.95f, 0.48f, 0.42f), new Vector3(0f, ang, 0f), matRim, true);
            GameObjectUtility.SetStaticEditorFlags(seg, PropStatic);
        }

        var sheet1 = Prim(PrimitiveType.Quad, "SuKatman_Ana", root.transform, new Vector3(0f, 4.25f, 0.02f), new Vector3(2.15f, 8.1f, 1f), new Vector3(0f, 180f, 0f), matSelale, false);
        var mr1 = sheet1.GetComponent<MeshRenderer>(); mr1.shadowCastingMode = ShadowCastingMode.Off; mr1.receiveShadows = false;
        var sheet2 = Prim(PrimitiveType.Quad, "SuKatman_Köpük", root.transform, new Vector3(0f, 4.20f, 0.14f), new Vector3(1.75f, 8.0f, 1f), new Vector3(0f, 180f, 0f), matSelale, false);
        var mr2 = sheet2.GetComponent<MeshRenderer>(); mr2.shadowCastingMode = ShadowCastingMode.Off; mr2.receiveShadows = false;
        var pool = Prim(PrimitiveType.Cylinder, "HavuzSuyu", root.transform, new Vector3(0f, 0.28f, 1.15f), new Vector3(4.3f, 0.02f, 3.45f), Vector3.zero, matHavuz, false);
        var mrP = pool.GetComponent<MeshRenderer>(); mrP.shadowCastingMode = ShadowCastingMode.Off; mrP.receiveShadows = false;

        var anim = root.AddComponent<WaterfallAnimator>();
        anim.waterfallSheets = new Renderer[] { mr1, mr2 };
        anim.sheetSpeeds = new float[] { 1.65f, 1.10f };
        anim.poolSurface = mrP;
        anim.poolSpeed = 0.14f;

        var psGo = new GameObject("SuSıçrama");
        psGo.transform.SetParent(root.transform, false);
        psGo.transform.localPosition = new Vector3(0f, 0.36f, 0.22f);
        var ps = psGo.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.playOnAwake = true; main.maxParticles = 32;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.78f);
        main.startColor = new Color(0.88f, 0.95f, 1.0f, 0.48f);
        main.gravityModifier = 0.45f;
        var em = ps.emission; em.rateOverTime = 24f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(2.1f, 0.15f, 0.45f);
        var psr = psGo.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = matSplash; psr.shadowCastingMode = ShadowCastingMode.Off; psr.receiveShadows = false;

        var lg = new GameObject("SuIşığı");
        lg.transform.SetParent(root.transform, false);
        lg.transform.localPosition = new Vector3(0f, 1.35f, 1.1f);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(0.48f, 0.80f, 0.96f); l.intensity = 3.8f; l.range = 6.5f; l.shadows = LightShadows.None;

        var src = root.AddComponent<AudioSource>();
        src.clip = selaleClip; src.loop = true; src.playOnAwake = true;
        src.spatialBlend = 1.0f; src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = 3.0f; src.maxDistance = 24.0f; src.volume = 0.62f; src.dopplerLevel = 0f;
    }

    static void BuildCentralFountain(Material matSelale, Material matHavuz, Material matSplash, AudioClip selaleClip)
    {
        const string fName = "AvluCesmesi";
        var old = GameObject.Find(fName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var root = new GameObject(fName);
        root.transform.position = new Vector3(-10.0f, 0f, 34.0f);

        // Animated pool water surface inside existing stone basin
        var pool = Prim(PrimitiveType.Cylinder, "HavuzSuyu", root.transform, new Vector3(0f, 0.99f, 0f), new Vector3(5.65f, 0.02f, 6.85f), Vector3.zero, matHavuz, false);
        var mrP = pool.GetComponent<MeshRenderer>();
        mrP.shadowCastingMode = ShadowCastingMode.Off;
        mrP.receiveShadows = false;

        // 4 cascading streams pouring from brass bowl rim down into pool + 1 top spout plume
        var streams = new List<Renderer>(5);
        Vector3[] sPos = {
            new Vector3(0f, 1.72f, 1.24f),
            new Vector3(0f, 1.72f, -1.24f),
            new Vector3(1.24f, 1.72f, 0f),
            new Vector3(-1.24f, 1.72f, 0f),
            new Vector3(0f, 2.82f, 0f)
        };
        Vector3[] sRot = {
            new Vector3(-14f, 180f, 0f),
            new Vector3(-14f, 0f, 0f),
            new Vector3(-14f, -90f, 0f),
            new Vector3(-14f, 90f, 0f),
            new Vector3(0f, 45f, 0f)
        };
        Vector3[] sScale = {
            new Vector3(0.58f, 1.56f, 1f),
            new Vector3(0.58f, 1.56f, 1f),
            new Vector3(0.58f, 1.56f, 1f),
            new Vector3(0.58f, 1.56f, 1f),
            new Vector3(0.46f, 0.72f, 1f)
        };
        for (int i = 0; i < sPos.Length; i++)
        {
            var q = Prim(PrimitiveType.Quad, "SuAkışı_" + i, root.transform, sPos[i], sScale[i], sRot[i], matSelale, false);
            var mr = q.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            streams.Add(mr);
        }

        var anim = root.AddComponent<WaterfallAnimator>();
        anim.waterfallSheets = streams.ToArray();
        anim.sheetSpeeds = new float[] { 1.55f, 1.55f, 1.55f, 1.55f, 1.85f };
        anim.poolSurface = mrP;
        anim.poolSpeed = 0.16f;

        // Balanced splash/foam particles around the drop ring
        var psGo = new GameObject("ÇeşmeSıçrama");
        psGo.transform.SetParent(root.transform, false);
        psGo.transform.localPosition = new Vector3(0f, 1.03f, 0f);
        var ps = psGo.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.playOnAwake = true; main.maxParticles = 28;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.45f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.56f);
        main.startColor = new Color(0.88f, 0.96f, 1.0f, 0.46f);
        main.gravityModifier = 0.55f;
        var em = ps.emission; em.rateOverTime = 20f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.45f; sh.radiusThickness = 0.25f;
        var psr = psGo.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = matSplash; psr.shadowCastingMode = ShadowCastingMode.Off; psr.receiveShadows = false;

        // Soft aqua point light (no shadows)
        var lg = new GameObject("ÇeşmeIşığı");
        lg.transform.SetParent(root.transform, false);
        lg.transform.localPosition = new Vector3(0f, 1.95f, 0f);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(0.46f, 0.80f, 0.98f); l.intensity = 3.8f; l.range = 7.5f; l.shadows = LightShadows.None;

        var src = root.AddComponent<AudioSource>();
        src.clip = selaleClip; src.loop = true; src.playOnAwake = true;
        src.spatialBlend = 1.0f; src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = 3.0f; src.maxDistance = 24.0f; src.volume = 0.58f; src.dopplerLevel = 0f;
    }

    static void RefineBloodPrefab(Material matKan)
    {
        var prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (prefabRoot == null) return;
        var ps = prefabRoot.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            var main = ps.main;
            main.maxParticles = 28;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.56f, 0.025f, 0.03f, 0.96f),
                new Color(0.24f, 0.008f, 0.01f, 0.96f));
            var psr = prefabRoot.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.sharedMaterial = matKan;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
        }
        PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        var spPool = UnityEngine.Object.FindAnyObjectByType<BloodSplatterPool>();
        if (spPool != null) { spPool.dropletMaterial = matKan; EditorUtility.SetDirty(spPool); }
    }

    static void SetupBloodPuddlePool(Material matKanGolu)
    {
        var old = GameObject.Find("BloodPuddlePool");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var go = new GameObject("BloodPuddlePool");
        var pool = go.AddComponent<BloodPuddlePool>();
        pool.puddleMaterial = matKanGolu;
        EditorUtility.SetDirty(pool);
    }

    static string WireAllAudio(AudioClip selaleClip)
    {
        var am = UnityEngine.Object.FindAnyObjectByType<AudioManager>();
        if (am == null) throw new InvalidOperationException("AudioManager not found in scene.");

        am.dungeonMusic = RequireClip("ilkzindanmüziği.mp3");
        am.courtyardMusic = RequireClip("arkafonmüzik.mp3");
        am.bossMusic = RequireClip("bosfigth.mp3");
        am.windAmbience = RequireClip("avlurüüzgar sesi.mp3");
        am.swordSwing = RequireClip("normal kııç sesi.mp3");
        am.attackGrunts = new AudioClip[] {
            RequireClip("atacksesleri/phatphrogstudio-male-fighter-voice-2-heavy-attack-grunt-582547.mp3"),
            RequireClip("atacksesleri/phatphrogstudio-male-fighter-voice-heavy-attack-grunt-544355.mp3"),
            RequireClip("atacksesleri/phatphrogstudio-male-soldier-voice-attack-grunt-520841.mp3"),
            RequireClip("atacksesleri/phatphrogstudio-rpg-m-knight-voice-attack-grunt-490291.mp3")
        };
        am.bossSword = RequireClip("bos kılıçsesi.mp3");
        am.blockSuccess = RequireClip("BLOKsesi.mp3");
        am.hitTaken = RequireClip("hitalmasesi.mp3");
        am.stoneKnockout = RequireClip("taslaadambayıltma sesi.mp3");
        am.torchLight = RequireClip("mesaleyakmasesi.mp3");
        am.torchExtinguish = RequireClip("atessönmesesi.mp3");
        am.buttonPress = RequireClip("butonbasmasesi.mp3");
        am.buttonWrong = RequireClip("yanlısbuttonsırarsı.mp3");
        am.keyPickup = RequireClip("anahtar alma sesi.mp3");
        am.mechanismOpen = RequireClip("kapıaçılmaanimasyonu.mp3");
        am.heavyBarsOpen = RequireClip("büyükapıses.mp3");
        am.grandGateOpen = RequireClip("büyükkapısesi1.mp3");
        am.walkLoop = RequireClip("yürümesesi.mp3");
        am.runLoop = RequireClip("kosmasesi.mp3");
        am.stoneThrowClip = RequireClip("taşatmasesi.mp3");
        am.stoneThrowImpact = RequireClip("tasçarpmasesi.mp3");
        EditorUtility.SetDirty(am);

        var cat = UnityEngine.Object.FindAnyObjectByType<CatAI>();
        if (cat == null) throw new InvalidOperationException("CatAI (CourtyardCat) not found in scene.");
        cat.meowClip = RequireClip("kedimiyav.mp3");
        var catSrc = cat.GetComponent<AudioSource>();
        if (catSrc == null) catSrc = cat.gameObject.AddComponent<AudioSource>();
        catSrc.spatialBlend = 1.0f; catSrc.playOnAwake = false; catSrc.loop = false;
        catSrc.minDistance = 2.0f; catSrc.maxDistance = 22.0f;
        cat.audioSource = catSrc;
        EditorUtility.SetDirty(catSrc);
        EditorUtility.SetDirty(cat);

        if (selaleClip == null) throw new InvalidOperationException("Missing waterfall clip.");
        RequireClip("dragon-studio-horse-neigh-2-390296.mp3");
        RequireClip("dragon-studio-horse-neigh-390297.mp3");
        return "audioWired=29";
    }

    static AudioClip RequireClip(string relPath)
    {
        string path = AudioDir + "/" + relPath;
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) throw new FileNotFoundException("Required audio clip missing: " + path);
        return clip;
    }

    // ---------- Helpers ----------

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Vector3 euler, Material mat, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;
        if (!keepCollider)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
        }
        return go;
    }

    static int SBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Vector3 euler, Material mat, bool keepCol, StaticEditorFlags flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic)
    {
        var go = Prim(PrimitiveType.Cube, name, parent, localPos, scale, euler, mat, keepCol);
        GameObjectUtility.SetStaticEditorFlags(go, flags);
        return 1;
    }

    static Material GetOrCreateLitMat(string path)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material GetOrCreateTransparentLitMat(string path, Texture2D tex, Color color, float smoothness, Vector2 tiling)
    {
        var m = GetOrCreateLitMat(path);
        m.shader = Shader.Find("Universal Render Pipeline/Lit");
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0); m.SetFloat("_AlphaClip", 0f);
        m.renderQueue = (int)RenderQueue.Transparent;
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BaseMap", tex);
        m.SetTextureScale("_BaseMap", tiling);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material GetOrCreateBloodParticleMat(string path, Texture2D tex)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh != null) m.shader = sh;
        m.SetFloat("_Surface", 1f);
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0); m.renderQueue = (int)RenderQueue.Transparent;
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", new Color(0.72f, 0.03f, 0.035f, 0.96f));
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material GetOrCreateWaterfallParticleMat(string path)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh != null) m.shader = sh;
        m.SetFloat("_Surface", 1f);
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0); m.renderQueue = (int)RenderQueue.Transparent;
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetColor("_BaseColor", new Color(0.90f, 0.96f, 1.0f, 0.50f));
        EditorUtility.SetDirty(m);
        return m;
    }

    static int TuneMat(string path, Texture2D albedo, Texture2D normal, Color tint, float smoothness, float metallic, float bumpScale, Vector2 tiling)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) return 0;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit != null && m.shader != lit) m.shader = lit;
        m.SetTexture("_BaseMap", albedo);
        m.SetTextureScale("_BaseMap", tiling);
        m.SetColor("_BaseColor", tint);
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.SetTextureScale("_BumpMap", tiling);
            m.SetFloat("_BumpScale", bumpScale);
            m.EnableKeyword("_NORMALMAP");
        }
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(m);
        return 1;
    }

    static string SavePng(string fileName, Texture2D tex)
    {
        string path = TexDir + "/" + fileName;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        return path;
    }

    static void ConfigureTexture(string path, bool sRGB, bool isNormal, int maxSize, bool alpha = false, TextureWrapMode wrap = TextureWrapMode.Repeat)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.sRGBTexture = isNormal ? false : sRGB;
        imp.alphaIsTransparency = !isNormal && alpha;
        imp.wrapMode = wrap;
        imp.filterMode = FilterMode.Trilinear;
        imp.anisoLevel = 8;
        imp.mipmapEnabled = true;
        imp.maxTextureSize = maxSize;
        imp.textureCompression = TextureImporterCompression.Compressed;
        imp.SaveAndReimport();
    }

    static Texture2D LoadTex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

    // ---------- Procedural Seamless Texture Synthesis ----------

    static float Hash(int x, int y, int seed = 0)
    {
        unchecked
        {
            int n = x * 374761393 + y * 668265263 + seed * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7FFFFFFF) / 2147483647f;
        }
    }

    static float TileNoise(float u, float v, int period, int seed = 0)
    {
        float x = u * period, y = v * period;
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix; fx = fx * fx * (3f - 2f * fx);
        float fy = y - iy; fy = fy * fy * (3f - 2f * fy);
        int x0 = ((ix % period) + period) % period;
        int y0 = ((iy % period) + period) % period;
        int x1 = (x0 + 1) % period, y1 = (y0 + 1) % period;
        float a = Mathf.Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), fx);
        float b = Mathf.Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), fx);
        return Mathf.Lerp(a, b, fy);
    }

    static float Fbm(float u, float v, int basePeriod, int seed = 0)
    {
        float sum = 0f, amp = 0.5f, norm = 0f; int p = basePeriod;
        for (int i = 0; i < 4; i++) { sum += TileNoise(u, v, p, seed + i * 31) * amp; norm += amp; amp *= 0.5f; p *= 2; }
        return sum / norm;
    }

    static Texture2D NormalFromHeight(float[,] h, int sz, float strength)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        var cols = new Color32[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            int ym = (y + sz - 1) % sz, yp = (y + 1) % sz;
            for (int x = 0; x < sz; x++)
            {
                int xm = (x + sz - 1) % sz, xp = (x + 1) % sz;
                Vector3 n = new Vector3(-(h[xp, y] - h[xm, y]) * strength, -(h[x, yp] - h[x, ym]) * strength, 1f).normalized;
                cols[y * sz + x] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f), 0, 255), 255);
            }
        }
        tex.SetPixels32(cols); tex.Apply();
        return tex;
    }

    static float AshlarHeight(float u, float v, int rows, int cols, out int brickId, out bool mortar)
    {
        float fy = v * rows; int r = Mathf.FloorToInt(fy) % rows; float ly = fy - Mathf.Floor(fy);
        float fx = (u * cols + (r % 2) * 0.5f); int c = Mathf.FloorToInt(fx) % cols; float lx = fx - Mathf.Floor(fx);
        brickId = r * 100 + c;
        float n = Fbm(u, v, 16, 7);
        float edge = 0.048f + 0.015f * n;
        mortar = (lx < edge || lx > 1f - edge || ly < edge * 1.15f || ly > 1f - edge * 1.15f);
        float bevel = Mathf.Clamp01(Mathf.Min(Mathf.Min(lx, 1f - lx), Mathf.Min(ly, 1f - ly) * 0.85f) / 0.14f);
        return mortar ? 0.12f * n : (0.58f + bevel * 0.24f + n * 0.18f + Hash(c, r, 11) * 0.18f);
    }

    static Texture2D BuildAshlarAlbedo(int sz, int rows, int cols, bool dungeon)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float u = (float)x / sz, v = (float)y / sz;
                int bid; bool mortar; float hh = AshlarHeight(u, v, rows, cols, out bid, out mortar);
                float bn = Hash(bid % 100, bid / 100, 19); float grain = Fbm(u, v, 24, 3);
                float moss = Mathf.Clamp01((Fbm(u, v, 8, 53) - 0.58f) * 4.5f) * (mortar ? 1f : 0.35f);
                Color col = dungeon
                    ? Color.Lerp(new Color(0.24f, 0.24f, 0.27f), new Color(0.38f, 0.36f, 0.34f), bn)
                    : Color.Lerp(new Color(0.68f, 0.57f, 0.42f), new Color(0.84f, 0.74f, 0.57f), bn);
                if (mortar) col = dungeon ? new Color(0.14f, 0.13f, 0.12f) : new Color(0.38f, 0.33f, 0.26f);
                col = Color.Lerp(col, dungeon ? new Color(0.16f, 0.21f, 0.15f) : new Color(0.34f, 0.38f, 0.25f), moss * (dungeon ? 0.55f : 0.38f));
                float lum = Mathf.Lerp(0.82f, 1.14f, grain) * Mathf.Lerp(0.86f, 1.05f, hh);
                px[y * sz + x] = new Color(Mathf.Clamp01(col.r * lum), Mathf.Clamp01(col.g * lum), Mathf.Clamp01(col.b * lum), 1f);
            }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildAshlarNormal(int sz, int rows, int cols, bool dungeon)
    {
        var h = new float[sz, sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++) { int b; bool m; h[x, y] = AshlarHeight((float)x / sz, (float)y / sz, rows, cols, out b, out m); }
        return NormalFromHeight(h, sz, dungeon ? 4.8f : 4.2f);
    }

    static float FlagstoneHeight(float u, float v, out int cellId, out bool seam)
    {
        int grid = 6; float gx = u * grid, gy = v * grid; int ix = Mathf.FloorToInt(gx), iy = Mathf.FloorToInt(gy);
        float d1 = 9f, d2 = 9f; cellId = 0;
        for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
        {
            int cx = ((ix + ox) % grid + grid) % grid, cy = ((iy + oy) % grid + grid) % grid;
            float dx = gx - (ix + ox + 0.18f + Hash(cx, cy, 41) * 0.64f);
            float dy = gy - (iy + oy + 0.18f + Hash(cx, cy, 47) * 0.64f);
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d < d1) { d2 = d1; d1 = d; cellId = cy * 17 + cx; } else if (d < d2) d2 = d;
        }
        float edge = d2 - d1; float n = Fbm(u, v, 20, 13); seam = edge < 0.065f;
        return seam ? 0.15f * n : (0.55f + Mathf.Clamp01(edge * 2.8f) * 0.28f + n * 0.17f);
    }

    static Texture2D BuildFlagstoneAlbedo(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float u = (float)x / sz, v = (float)y / sz; int cid; bool seam; FlagstoneHeight(u, v, out cid, out seam);
            Color col = seam ? new Color(0.32f, 0.28f, 0.22f) : Color.Lerp(new Color(0.56f, 0.50f, 0.41f), new Color(0.75f, 0.68f, 0.56f), Hash(cid, 3, 29));
            float lum = Mathf.Lerp(0.84f, 1.12f, Fbm(u, v, 28, 71));
            px[y * sz + x] = new Color(col.r * lum, col.g * lum, col.b * lum, 1f);
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildFlagstoneNormal(int sz)
    {
        var h = new float[sz, sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++) { int c; bool s; h[x, y] = FlagstoneHeight((float)x / sz, (float)y / sz, out c, out s); }
        return NormalFromHeight(h, sz, 4.0f);
    }

    static float WoodHeight(float u, float v, out bool seam)
    {
        float plank = u * 6f; int pid = Mathf.FloorToInt(plank) % 6; float lp = plank - Mathf.Floor(plank);
        seam = lp < 0.03f || lp > 0.97f;
        float grain = Mathf.Sin((u * 46f + Fbm(u, v * 0.25f, 8, 5 + pid * 7) * 5.2f) * Mathf.PI * 2f) * 0.5f + 0.5f;
        return seam ? 0.1f : (0.45f + grain * 0.35f + TileNoise(u * 2f, v * 0.5f, 32, 91) * 0.20f);
    }

    static Texture2D BuildWoodAlbedo(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            bool seam; float hh = WoodHeight((float)x / sz, (float)y / sz, out seam);
            px[y * sz + x] = seam ? new Color(0.18f, 0.11f, 0.06f) : Color.Lerp(new Color(0.38f, 0.24f, 0.13f), new Color(0.62f, 0.42f, 0.24f), hh);
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildWoodNormal(int sz)
    {
        var h = new float[sz, sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++) { bool s; h[x, y] = WoodHeight((float)x / sz, (float)y / sz, out s); }
        return NormalFromHeight(h, sz, 3.2f);
    }

    static Texture2D BuildMetalAlbedo(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float vLum = Mathf.Lerp(0.64f, 1.0f, Fbm((float)x / sz, (float)y / sz, 14, 101) * 0.7f + TileNoise((float)x / sz, (float)y / sz, 10, 117) * 0.3f);
            px[y * sz + x] = new Color(vLum, vLum, vLum * 1.02f, 1f);
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildMetalNormal(int sz)
    {
        var h = new float[sz, sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
            h[x, y] = Fbm((float)x / sz, (float)y / sz, 14, 101) * 0.65f + TileNoise((float)x / sz, (float)y / sz, 10, 117) * 0.35f;
        return NormalFromHeight(h, sz, 2.5f);
    }

    static Texture2D BuildCarpetAlbedo(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float u = (float)x / sz, v = (float)y / sz; float dx = Mathf.Abs(u - 0.5f), dy = Mathf.Abs(v - 0.5f);
            Color col = new Color(0.50f, 0.09f, 0.11f);
            if (dx > 0.42f || dy > 0.42f) col = new Color(0.11f, 0.16f, 0.28f);
            if (Mathf.Abs(dx - 0.38f) < 0.02f || Mathf.Abs(dy - 0.38f) < 0.02f) col = new Color(0.84f, 0.66f, 0.28f);
            if (Mathf.Abs(dx + dy - 0.24f) < 0.032f || (dx + dy < 0.14f)) col = Color.Lerp(col, new Color(0.88f, 0.72f, 0.34f), 0.85f);
            float w = ((x + y) % 2 == 0) ? 0.94f : 1.04f;
            px[y * sz + x] = new Color(col.r * w, col.g * w, col.b * w, 1f);
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildCarpetNormal(int sz)
    {
        var h = new float[sz, sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++) h[x, y] = (((x % 3 == 0) ? 0.6f : 0.4f) + ((y % 3 == 0) ? 0.6f : 0.4f)) * 0.5f;
        return NormalFromHeight(h, sz, 1.8f);
    }

    static Texture2D BuildTileAlbedo(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float lu = Mathf.Repeat((float)x / sz * 4f, 1f), lv = Mathf.Repeat((float)y / sz * 4f, 1f);
            bool grout = lu < 0.04f || lu > 0.96f || lv < 0.04f || lv > 0.96f;
            float d = Mathf.Abs(lu - 0.5f) + Mathf.Abs(lv - 0.5f);
            Color col = grout ? new Color(0.75f, 0.72f, 0.66f) : (d < 0.32f ? new Color(0.11f, 0.48f, 0.58f) : new Color(0.14f, 0.24f, 0.48f));
            if (!grout && Mathf.Abs(d - 0.34f) < 0.03f) col = new Color(0.88f, 0.85f, 0.78f);
            px[y * sz + x] = col;
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildTileNormal(int sz)
    {
        var h = new float[sz, sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float lu = Mathf.Repeat((float)x / sz * 4f, 1f), lv = Mathf.Repeat((float)y / sz * 4f, 1f);
            h[x, y] = (lu < 0.04f || lu > 0.96f || lv < 0.04f || lv > 0.96f) ? 0.2f : 0.9f;
        }
        return NormalFromHeight(h, sz, 3.0f);
    }

    static Texture2D BuildStrawAlbedo(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float u = (float)x / sz, v = (float)y / sz;
            float strands = TileNoise(u * 1.5f, v * 10f, 16, 307) * 0.65f + TileNoise(u * 8f, v * 2f, 20, 313) * 0.35f;
            float twine = (Mathf.Abs(u - 0.25f) < 0.025f || Mathf.Abs(u - 0.75f) < 0.025f) ? 0.55f : 1.0f;
            Color col = Color.Lerp(new Color(0.56f, 0.42f, 0.16f), new Color(0.84f, 0.68f, 0.30f), strands);
            px[y * sz + x] = new Color(col.r * twine, col.g * twine, col.b * twine, 1f);
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildStrawNormal(int sz)
    {
        var h = new float[sz, sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
            h[x, y] = TileNoise((float)x / sz * 1.5f, (float)y / sz * 10f, 16, 307) * 0.65f + TileNoise((float)x / sz * 8f, (float)y / sz * 2f, 20, 313) * 0.35f;
        return NormalFromHeight(h, sz, 3.6f);
    }

    static Texture2D BuildFoliageAlbedo(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float u = (float)x / sz, v = (float)y / sz;
            float leaf = Fbm(u, v, 14, 349) * 0.6f + TileNoise(u, v, 36, 353) * 0.4f;
            px[y * sz + x] = Color.Lerp(new Color(0.11f, 0.21f, 0.09f), new Color(0.28f, 0.42f, 0.18f), leaf);
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildFoliageNormal(int sz)
    {
        var h = new float[sz, sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
            h[x, y] = Fbm((float)x / sz, (float)y / sz, 14, 349) * 0.6f + TileNoise((float)x / sz, (float)y / sz, 36, 353) * 0.4f;
        return NormalFromHeight(h, sz, 3.8f);
    }

    static Texture2D BuildTargetAlbedo(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float nx = (x + 0.5f) / sz * 2f - 1f, ny = (y + 0.5f) / sz * 2f - 1f;
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            Color c = r < 0.18f ? new Color(0.92f, 0.72f, 0.16f)
                : r < 0.38f ? new Color(0.76f, 0.14f, 0.12f)
                : r < 0.58f ? new Color(0.16f, 0.32f, 0.58f)
                : r < 0.78f ? new Color(0.15f, 0.14f, 0.14f)
                : new Color(0.86f, 0.80f, 0.64f);
            px[y * sz + x] = c;
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildWindowLatticeAlbedo(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float u = (float)x / sz, v = (float)y / sz;
            float du = Mathf.Abs(Mathf.Repeat(u * 4f + v * 4f, 1f) - 0.5f);
            float dv = Mathf.Abs(Mathf.Repeat(u * 4f - v * 4f + 4f, 1f) - 0.5f);
            bool bar = du < 0.11f || dv < 0.11f || u < 0.08f || u > 0.92f || v < 0.08f || v > 0.92f;
            float glow = Mathf.Lerp(0.45f, 0.92f, 1f - Mathf.Clamp01(Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.45f)) * 1.4f));
            px[y * sz + x] = bar ? new Color(0.24f, 0.21f, 0.17f) : new Color(0.82f * glow, 0.56f * glow, 0.26f * glow);
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildWaterfallTex(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float u = (float)x / sz, v = (float)y / sz;
            float edge = Mathf.Sin(u * Mathf.PI);
            float streak = TileNoise(u * 3.5f, v * 0.5f, 8, 211) * 0.65f + TileNoise(u * 8f, v, 10, 223) * 0.35f;
            float foam = Mathf.Clamp01((streak - 0.45f) * 2.2f);
            Color c = Color.Lerp(new Color(0.32f, 0.64f, 0.78f), new Color(0.92f, 0.97f, 1.0f), foam);
            px[y * sz + x] = new Color(c.r, c.g, c.b, Mathf.Clamp01(edge * (0.48f + foam * 0.48f)));
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildPoolWaterTex(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
            px[y * sz + x] = new Color(
                Mathf.Lerp(0.16f, 0.62f, Fbm((float)x / sz, (float)y / sz, 10, 251)),
                Mathf.Lerp(0.38f, 0.84f, Fbm((float)x / sz, (float)y / sz, 10, 251)),
                Mathf.Lerp(0.48f, 0.94f, Fbm((float)x / sz, (float)y / sz, 10, 251)), 0.84f);
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildBloodPuddleTex(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float nx = (x + 0.5f) / sz * 2f - 1f, ny = (y + 0.5f) / sz * 2f - 1f;
            float r = Mathf.Sqrt(nx * nx + ny * ny), ang = Mathf.Atan2(ny, nx);
            float lobe = 0.56f + 0.14f * Mathf.Sin(ang * 3f + 0.7f) + 0.09f * Mathf.Sin(ang * 5f - 1.1f) + 0.05f * Mathf.Cos(ang * 9f);
            float a = Mathf.Clamp01((lobe - r) * 10f);
            a = Mathf.Max(a, Mathf.Clamp01((0.09f - Vector2.Distance(new Vector2(nx, ny), new Vector2(0.72f, 0.34f))) * 28f));
            a = Mathf.Max(a, Mathf.Clamp01((0.07f - Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.66f, -0.45f))) * 28f));
            a = Mathf.Max(a, Mathf.Clamp01((0.06f - Vector2.Distance(new Vector2(nx, ny), new Vector2(0.24f, -0.76f))) * 28f));
            px[y * sz + x] = new Color(Mathf.Lerp(0.45f, 0.20f, Mathf.Clamp01(1f - r * 0.8f)), 0.01f, 0.012f, a);
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static int BuildHorseStable(
        Material matEarth, Material matStraw, Material matMese, Material matClayTile,
        Material matWater, Material matHorseBay, Material matHorseChestnut, AudioClip[] neighClips)
    {
        const string stableName = "HorseStable";
        var old = GameObject.Find(stableName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var root = new GameObject(stableName);
        root.transform.position = new Vector3(-20.2f, 0f, 14.4f); // covers x:-24.8..-15.6, z:10.6..18.2
        var tr = root.transform;

        var matCeviz = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Ceviz.mat");
        var matKiris = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Kiriş.mat");
        var matDemir = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Demir.mat");
        var matPirinc = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Pirinç.mat");
        var matKeten = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Keten.mat");
        var matBordo = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Bordo.mat");
        var matBazalt = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Bazalt.mat");
        var matKandil = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Kandil.mat");

        int c = 0;

        // 1. Packed dark earth ground pad (no Z-fighting) + scattered straw bedding patches
        var earth = Prim(PrimitiveType.Cube, "ToprakZemin", tr, new Vector3(0f, 0.015f, 0f), new Vector3(9.2f, 0.02f, 7.6f), Vector3.zero, matEarth, false);
        earth.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(earth, PropStatic); c++;

        Vector3[] bedding = {
            new Vector3(-2.1f, 0.028f, -1.6f), new Vector3(1.5f, 0.028f, -1.4f),
            new Vector3(-0.3f, 0.028f, -0.4f), new Vector3(-1.8f, 0.028f, 1.4f),
            new Vector3(1.9f, 0.028f, 1.6f)
        };
        float[] bedYaw = { 8f, -14f, 22f, -6f, 16f };
        for (int i = 0; i < bedding.Length; i++)
        {
            var sp = Prim(PrimitiveType.Cube, "SamanSerme_" + i, tr, bedding[i], new Vector3(2.4f, 0.014f, 1.8f), new Vector3(0f, bedYaw[i], 0f), matStraw, false);
            sp.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(sp, PropStatic); c++;
        }

        // 2. Open-front timber shelter leaning against South wall (local z:-3.8..-0.2, x:-4.3..4.1)
        float[] postXs = { -4.2f, -1.5f, 1.2f, 3.9f };
        foreach (float px in postXs)
        {
            c += SBox("Direk_Arka", tr, new Vector3(px, 1.82f, -3.55f), new Vector3(0.24f, 3.64f, 0.24f), Vector3.zero, matKiris, true);
            c += SBox("Direk_Ön", tr, new Vector3(px, 1.38f, -0.35f), new Vector3(0.22f, 2.76f, 0.22f), Vector3.zero, matKiris, true);
            // Diagonal braces
            c += SBox("Destek", tr, new Vector3(px, 2.52f, -0.70f), new Vector3(0.14f, 0.72f, 0.14f), new Vector3(42f, 0f, 0f), matCeviz, false);
        }
        // Horizontal roof purlins + pitched wood/clay roof
        c += SBox("Kiriş_Ön", tr, new Vector3(-0.15f, 2.74f, -0.35f), new Vector3(8.5f, 0.20f, 0.22f), Vector3.zero, matKiris, false);
        c += SBox("Kiriş_Arka", tr, new Vector3(-0.15f, 3.58f, -3.55f), new Vector3(8.5f, 0.22f, 0.24f), Vector3.zero, matKiris, false);
        c += SBox("Çatı_Ahşap", tr, new Vector3(-0.15f, 3.22f, -1.90f), new Vector3(8.9f, 0.14f, 4.10f), new Vector3(14.5f, 0f, 0f), matMese, false);
        c += SBox("Çatı_Kiremit", tr, new Vector3(-0.15f, 3.31f, -1.90f), new Vector3(9.0f, 0.08f, 4.18f), new Vector3(14.5f, 0f, 0f), matClayTile, false);
        // West windbreak plank wall
        c += SBox("Yan_Perde", tr, new Vector3(-4.22f, 1.45f, -1.95f), new Vector3(0.14f, 2.85f, 3.25f), Vector3.zero, matCeviz, true);

        // 3. Paddock fences (1.55m invisible/rail collider height so player can't vault over) + half-open gate
        // West fence (local x=-4.4, z:-0.2..3.7)
        c += BuildFenceRun("Çit_Batı", tr, new Vector3(-4.4f, 0f, 1.75f), 3.9f, 90f, matKiris, matCeviz);
        // East fence (local x=+4.4, z:-3.5..3.7)
        c += BuildFenceRun("Çit_Doğu", tr, new Vector3(4.4f, 0f, 0.1f), 7.2f, 90f, matKiris, matCeviz);
        // North fence left segment (x:-4.4..+2.0, leaves 1.8m gate opening at x:+2.0..+3.8)
        c += BuildFenceRun("Çit_Kuzey_Sol", tr, new Vector3(-1.2f, 0f, 3.7f), 6.4f, 0f, matKiris, matCeviz);
        // North fence short right stub
        c += SBox("Çit_KapıDirek", tr, new Vector3(3.85f, 0.72f, 3.7f), new Vector3(0.18f, 1.44f, 0.18f), Vector3.zero, matKiris, true);
        c += SBox("Çit_KapıBağ", tr, new Vector3(4.12f, 0.92f, 3.7f), new Vector3(0.55f, 0.12f, 0.10f), Vector3.zero, matCeviz, false);
        // Half-open wooden gate swinging outward
        var gatePivot = new GameObject("AğılKapısı").transform;
        gatePivot.SetParent(tr, false);
        gatePivot.localPosition = new Vector3(2.0f, 0f, 3.7f);
        gatePivot.localRotation = Quaternion.Euler(0f, -42f, 0f);
        c += SBox("Kapı_Üst", gatePivot, new Vector3(0.88f, 1.02f, 0f), new Vector3(1.76f, 0.13f, 0.09f), Vector3.zero, matCeviz, true);
        c += SBox("Kapı_Alt", gatePivot, new Vector3(0.88f, 0.46f, 0f), new Vector3(1.76f, 0.13f, 0.09f), Vector3.zero, matCeviz, false);
        c += SBox("Kapı_Çapraz", gatePivot, new Vector3(0.88f, 0.74f, 0f), new Vector3(1.85f, 0.10f, 0.07f), new Vector3(0f, 0f, 18f), matKiris, false);
        c += SBox("Kapı_Uç", gatePivot, new Vector3(1.74f, 0.68f, 0f), new Vector3(0.12f, 1.15f, 0.12f), Vector3.zero, matKiris, true);

        // Outside front hitching post with brass rings
        c += SBox("BağlamaDireği", tr, new Vector3(1.0f, 0.62f, 4.45f), new Vector3(0.16f, 1.24f, 0.16f), Vector3.zero, matKiris, true);
        var ringA = Prim(PrimitiveType.Sphere, "Halka_A", tr, new Vector3(1.0f, 0.96f, 4.56f), Vector3.one * 0.14f, Vector3.zero, matPirinc, false);
        GameObjectUtility.SetStaticEditorFlags(ringA, PropStatic); c++;

        // 4. Inside props: Hay-filled feed manger, water trough, hay bales, consolidated crates, sacks, barrel, bucket
        // Feed manger right in front of the two horses (horses stand at z:-1.4 facing north toward z:+0.55)
        c += SBox("Yemlik_Taban", tr, new Vector3(-0.2f, 0.56f, 0.45f), new Vector3(5.2f, 0.52f, 0.72f), Vector3.zero, matCeviz, true);
        c += SBox("Yemlik_Saman", tr, new Vector3(-0.2f, 0.84f, 0.45f), new Vector3(4.9f, 0.24f, 0.54f), Vector3.zero, matStraw, false);

        // Water trough
        c += SBox("Yalak_Gövde", tr, new Vector3(3.15f, 0.36f, 1.45f), new Vector3(0.76f, 0.62f, 1.85f), Vector3.zero, matCeviz, true);
        var troughWater = Prim(PrimitiveType.Cube, "Yalak_Su", tr, new Vector3(3.15f, 0.68f, 1.45f), new Vector3(0.56f, 0.04f, 1.62f), Vector3.zero, matWater, false);
        troughWater.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(troughWater, PropStatic); c++;

        // Stacked hay bales inside SW corner of shelter
        Vector3[] balePos = {
            new Vector3(-3.35f, 0.35f, -2.95f), new Vector3(-3.35f, 0.35f, -2.10f),
            new Vector3(-3.35f, 1.04f, -2.65f), new Vector3(3.05f, 0.35f, -2.95f),
            new Vector3(3.05f, 1.04f, -2.95f)
        };
        for (int i = 0; i < balePos.Length; i++)
            c += SBox("SamanBalya_" + i, tr, balePos[i], new Vector3(1.16f, 0.68f, 0.78f), new Vector3(0f, (i % 2 == 0) ? 5f : -7f, 0f), matStraw, i < 4);

        // Consolidated crates, sacks & wooden bucket
        c += SBox("Sandık_1", tr, new Vector3(-3.45f, 0.44f, 2.45f), new Vector3(0.88f, 0.88f, 0.88f), new Vector3(0f, 6f, 0f), matMese, true);
        c += SBox("Sandık_2", tr, new Vector3(-3.45f, 1.18f, 2.45f), new Vector3(0.68f, 0.64f, 0.68f), new Vector3(0f, -14f, 0f), matCeviz, false);
        for (int i = 0; i < 3; i++)
        {
            var sack = Prim(PrimitiveType.Sphere, "TahılÇuvalı_" + i, tr,
                new Vector3(-2.35f + (i % 2) * 0.48f, 0.28f + (i == 2 ? 0.38f : 0f), 2.65f + (i == 1 ? -0.18f : 0f)),
                new Vector3(0.56f, 0.52f, 0.72f), new Vector3(0f, i * 22f, 0f), matKeten, false);
            GameObjectUtility.SetStaticEditorFlags(sack, PropStatic); c++;
        }
        var bucket = Prim(PrimitiveType.Cylinder, "TahtaKova", tr, new Vector3(2.25f, 0.22f, 1.95f), new Vector3(0.40f, 0.22f, 0.40f), Vector3.zero, matCeviz, false);
        GameObjectUtility.SetStaticEditorFlags(bucket, PropStatic); c++;
        var barrel = Prim(PrimitiveType.Cylinder, "Fıçı", tr, new Vector3(3.65f, 0.46f, -1.75f), new Vector3(0.68f, 0.46f, 0.68f), Vector3.zero, matCeviz, true);
        GameObjectUtility.SetStaticEditorFlags(barrel, PropStatic); c++;

        // Single dim hanging warm lantern on front-right shelter post (shadows = None!)
        var hook = Prim(PrimitiveType.Cylinder, "FenerZincir", tr, new Vector3(1.2f, 2.45f, -0.10f), new Vector3(0.03f, 0.22f, 0.03f), Vector3.zero, matDemir, false);
        var lamp = Prim(PrimitiveType.Cube, "AğılFeneri", tr, new Vector3(1.2f, 2.15f, -0.10f), new Vector3(0.24f, 0.34f, 0.24f), Vector3.zero, matKandil, false);
        lamp.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(hook, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(lamp, PropStatic);
        var lg = new GameObject("Ağıl Fener Işığı");
        lg.transform.SetParent(tr, false);
        lg.transform.localPosition = new Vector3(1.2f, 2.10f, 0.10f);
        var lt = lg.AddComponent<Light>();
        lt.type = LightType.Point;
        lt.color = new Color(1.0f, 0.68f, 0.34f);
        lt.intensity = 4.2f;
        lt.range = 7.0f;
        lt.shadows = LightShadows.None;
        c += 2;

        // 5. Two Low-Poly Animated Horses facing the hay manger
        c += BuildHorse("At_Doru", tr, new Vector3(-1.45f, 0f, -1.30f), 10f, matHorseBay, matBazalt, matBordo, matPirinc, neighClips, 0f);
        c += BuildHorse("At_Kestane", tr, new Vector3(1.15f, 0f, -1.35f), -12f, matHorseChestnut, matBazalt, matBordo, matPirinc, neighClips, 2.4f);

        return c;
    }

    static int BuildFenceRun(string name, Transform parent, Vector3 localPos, float length, float yaw, Material postMat, Material railMat)
    {
        var fg = new GameObject(name).transform;
        fg.SetParent(parent, false);
        fg.localPosition = localPos;
        fg.localRotation = Quaternion.Euler(0f, yaw, 0f);
        int c = 0;
        int posts = Mathf.Max(2, Mathf.RoundToInt(length / 2.1f) + 1);
        for (int i = 0; i < posts; i++)
        {
            float px = -length * 0.5f + length * (i / (float)(posts - 1));
            c += SBox("Direk_" + i, fg, new Vector3(px, 0.72f, 0f), new Vector3(0.16f, 1.44f, 0.16f), Vector3.zero, postMat, false);
        }
        c += SBox("Kalas_Üst", fg, new Vector3(0f, 1.06f, 0f), new Vector3(length, 0.14f, 0.08f), Vector3.zero, railMat, false);
        c += SBox("Kalas_Alt", fg, new Vector3(0f, 0.52f, 0f), new Vector3(length, 0.14f, 0.08f), Vector3.zero, railMat, false);
        // Single solid collider tall enough to prevent vaulting over
        var bc = fg.gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.78f, 0f);
        bc.size = new Vector3(length, 1.56f, 0.28f);
        return c;
    }

    static int BuildHorse(
        string name, Transform parent, Vector3 localPos, float yaw,
        Material coat, Material dark, Material cloth, Material brass, AudioClip[] neighClips, float phase)
    {
        var hRoot = new GameObject(name);
        hRoot.transform.SetParent(parent, false);
        hRoot.transform.localPosition = localPos;
        hRoot.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

        // Solid collider so neither player nor cat clips inside
        var col = hRoot.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 1.02f, 0f);
        col.size = new Vector3(0.95f, 1.92f, 2.35f);

        // Body pivot (breathing)
        var bodyPivot = new GameObject("Gövde").transform;
        bodyPivot.SetParent(hRoot.transform, false);
        bodyPivot.localPosition = new Vector3(0f, 1.28f, 0f);
        Prim(PrimitiveType.Capsule, "Gövde_Ana", bodyPivot, Vector3.zero, new Vector3(0.76f, 0.92f, 0.80f), new Vector3(90f, 0f, 0f), coat, false);
        Prim(PrimitiveType.Cube, "EyerÖrtüsü", bodyPivot, new Vector3(0f, 0.18f, -0.05f), new Vector3(0.80f, 0.50f, 0.78f), Vector3.zero, cloth, false);
        Prim(PrimitiveType.Cube, "Kuşak", bodyPivot, new Vector3(0f, 0.18f, -0.05f), new Vector3(0.83f, 0.08f, 0.12f), Vector3.zero, brass, false);

        // 4 legs + dark hooves firmly grounded at y=0
        Vector3[] legs = {
            new Vector3(-0.24f, 0.52f, 0.64f), new Vector3(0.24f, 0.52f, 0.64f),
            new Vector3(-0.24f, 0.52f, -0.62f), new Vector3(0.24f, 0.52f, -0.62f)
        };
        for (int i = 0; i < legs.Length; i++)
        {
            Prim(PrimitiveType.Cylinder, "Bacak_" + i, hRoot.transform, legs[i], new Vector3(0.17f, 0.52f, 0.17f), Vector3.zero, coat, false);
            Prim(PrimitiveType.Cylinder, "Toynak_" + i, hRoot.transform, new Vector3(legs[i].x, 0.06f, legs[i].z), new Vector3(0.18f, 0.06f, 0.18f), Vector3.zero, dark, false);
        }

        // Head/neck pivot (grazing)
        var headPivot = new GameObject("BoyunKafa").transform;
        headPivot.SetParent(hRoot.transform, false);
        headPivot.localPosition = new Vector3(0f, 1.48f, 0.72f);
        Prim(PrimitiveType.Cube, "Boyun", headPivot, new Vector3(0f, 0.34f, 0.24f), new Vector3(0.32f, 0.86f, 0.42f), new Vector3(28f, 0f, 0f), coat, false);
        Prim(PrimitiveType.Cube, "Yele", headPivot, new Vector3(0f, 0.42f, 0.06f), new Vector3(0.10f, 0.72f, 0.16f), new Vector3(28f, 0f, 0f), dark, false);
        Prim(PrimitiveType.Cube, "Kafa", headPivot, new Vector3(0f, 0.68f, 0.54f), new Vector3(0.30f, 0.30f, 0.66f), new Vector3(26f, 0f, 0f), coat, false);
        Prim(PrimitiveType.Cube, "Burun", headPivot, new Vector3(0f, 0.54f, 0.82f), new Vector3(0.24f, 0.22f, 0.22f), new Vector3(26f, 0f, 0f), dark, false);
        Prim(PrimitiveType.Cube, "Kulak_L", headPivot, new Vector3(-0.11f, 0.88f, 0.36f), new Vector3(0.07f, 0.20f, 0.08f), new Vector3(14f, 0f, 12f), coat, false);
        Prim(PrimitiveType.Cube, "Kulak_R", headPivot, new Vector3(0.11f, 0.88f, 0.36f), new Vector3(0.07f, 0.20f, 0.08f), new Vector3(14f, 0f, -12f), coat, false);
        Prim(PrimitiveType.Sphere, "Göz_L", headPivot, new Vector3(-0.155f, 0.72f, 0.52f), Vector3.one * 0.055f, Vector3.zero, dark, false);
        Prim(PrimitiveType.Sphere, "Göz_R", headPivot, new Vector3(0.155f, 0.72f, 0.52f), Vector3.one * 0.055f, Vector3.zero, dark, false);
        Prim(PrimitiveType.Sphere, "Gem_L", headPivot, new Vector3(-0.14f, 0.56f, 0.78f), Vector3.one * 0.07f, Vector3.zero, brass, false);
        Prim(PrimitiveType.Sphere, "Gem_R", headPivot, new Vector3(0.14f, 0.56f, 0.78f), Vector3.one * 0.07f, Vector3.zero, brass, false);

        // Tail pivot (swishing)
        var tailPivot = new GameObject("Kuyruk").transform;
        tailPivot.SetParent(hRoot.transform, false);
        tailPivot.localPosition = new Vector3(0f, 1.42f, -0.92f);
        Prim(PrimitiveType.Cube, "Kuyruk_Üst", tailPivot, new Vector3(0f, -0.22f, -0.10f), new Vector3(0.14f, 0.46f, 0.14f), new Vector3(18f, 0f, 0f), dark, false);
        Prim(PrimitiveType.Cube, "Kuyruk_Alt", tailPivot, new Vector3(0f, -0.58f, -0.18f), new Vector3(0.12f, 0.44f, 0.12f), new Vector3(8f, 0f, 0f), dark, false);

        // 3D positional audio + IdleAnimal
        var src = hRoot.AddComponent<AudioSource>();
        src.spatialBlend = 1.0f;
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = 3.0f;
        src.maxDistance = 22.0f;
        src.volume = 0.55f;
        src.playOnAwake = false;
        src.loop = false;
        src.dopplerLevel = 0f;

        var anim = hRoot.AddComponent<IdleAnimal>();
        anim.bodyPivot = bodyPivot;
        anim.headPivot = headPivot;
        anim.tailPivot = tailPivot;
        anim.audioSource = src;
        anim.neighClips = neighClips;
        anim.phaseOffset = phase;

        return 1;
    }

    static Texture2D BuildEarthAlbedo(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float u = (float)x / sz, v = (float)y / sz;
            float n = Fbm(u, v, 10, 401);
            float pebble = TileNoise(u, v, 32, 419);
            Color c = Color.Lerp(new Color(0.20f, 0.14f, 0.09f), new Color(0.36f, 0.26f, 0.16f), n);
            if (pebble > 0.78f) c = Color.Lerp(c, new Color(0.46f, 0.41f, 0.34f), 0.55f);
            px[y * sz + x] = c;
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildEarthNormal(int sz)
    {
        var h = new float[sz, sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
            h[x, y] = Fbm((float)x / sz, (float)y / sz, 10, 401) * 0.65f + TileNoise((float)x / sz, (float)y / sz, 32, 419) * 0.35f;
        return NormalFromHeight(h, sz, 3.8f);
    }

    static Texture2D BuildHorseCoatAlbedo(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float u = (float)x / sz, v = (float)y / sz;
            float hair = TileNoise(u * 2f, v * 12f, 24, 431) * 0.6f + Fbm(u, v, 8, 439) * 0.4f;
            float lum = Mathf.Lerp(0.76f, 1.08f, hair);
            px[y * sz + x] = new Color(lum, lum, lum, 1f);
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    static Texture2D BuildHorseCoatNormal(int sz)
    {
        var h = new float[sz, sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
            h[x, y] = TileNoise((float)x / sz * 2f, (float)y / sz * 12f, 24, 431);
        return NormalFromHeight(h, sz, 1.8f);
    }

    static void BuildSeatedImam(Material matKuranSayfa)
    {
        var cami = GameObject.Find("Ulu Cami");
        if (cami == null) throw new InvalidOperationException("Ulu Cami not found.");
        var g = UnityEngine.Object.FindAnyObjectByType<HarputEscape>();

        var oldImam = cami.transform.Find("Bilge İmam");
        if (oldImam != null) UnityEngine.Object.DestroyImmediate(oldImam.gameObject);
        var oldRahle = cami.transform.Find("RahleVeKuran");
        if (oldRahle != null) UnityEngine.Object.DestroyImmediate(oldRahle.gameObject);

        var matKiris = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Kiriş.mat");
        var matCeviz = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Ceviz.mat");
        var matKeten = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Keten.mat");
        var matPirinc = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Pirinç.mat");
        var matBordo = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Bordo.mat");
        var matYamac = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Yamaç.mat");
        var matSkin = GetOrCreateLitMat(MatDir + "/Ten.mat");
        matSkin.SetColor("_BaseColor", new Color(0.76f, 0.58f, 0.44f, 1f));
        matSkin.SetFloat("_Smoothness", 0.14f);
        EditorUtility.SetDirty(matSkin);

        // Seated kneeling/cross-legged Imam facing North toward Mihrab (z=69.55)
        var imamGo = new GameObject("Bilge İmam");
        imamGo.transform.SetParent(cami.transform, false);
        imamGo.transform.position = new Vector3(-15.45f, 0.045f, 66.35f);
        imamGo.transform.rotation = Quaternion.identity;

        var col = imamGo.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.62f, 0f);
        col.size = new Vector3(0.85f, 1.24f, 0.80f);

        // Folded legs / kneeling robe base on carpet
        var legs = Prim(PrimitiveType.Cube, "Bacaklar", imamGo.transform, new Vector3(0f, 0.16f, 0.06f), new Vector3(0.76f, 0.30f, 0.66f), Vector3.zero, matKiris, false);
        var kneeL = Prim(PrimitiveType.Sphere, "Diz_L", imamGo.transform, new Vector3(-0.28f, 0.18f, 0.26f), new Vector3(0.32f, 0.26f, 0.36f), Vector3.zero, matKiris, false);
        var kneeR = Prim(PrimitiveType.Sphere, "Diz_R", imamGo.transform, new Vector3(0.28f, 0.18f, 0.26f), new Vector3(0.32f, 0.26f, 0.36f), Vector3.zero, matKiris, false);
        GameObjectUtility.SetStaticEditorFlags(legs, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(kneeL, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(kneeR, PropStatic);

        // Torso pivot (calm breathing)
        var torsoPivot = new GameObject("GövdePivot").transform;
        torsoPivot.SetParent(imamGo.transform, false);
        torsoPivot.localPosition = new Vector3(0f, 0.28f, -0.04f);
        Prim(PrimitiveType.Cylinder, "Cübbe", torsoPivot, new Vector3(0f, 0.36f, 0f), new Vector3(0.56f, 0.36f, 0.42f), Vector3.zero, matKiris, false);
        Prim(PrimitiveType.Cube, "OmuzŞal", torsoPivot, new Vector3(0f, 0.56f, 0.02f), new Vector3(0.64f, 0.22f, 0.36f), Vector3.zero, matYamac, false);
        // Forearms resting gently toward Rahle
        Prim(PrimitiveType.Cube, "Kol_L", torsoPivot, new Vector3(-0.24f, 0.30f, 0.22f), new Vector3(0.14f, 0.14f, 0.42f), new Vector3(18f, 16f, 0f), matKiris, false);
        Prim(PrimitiveType.Cube, "Kol_R", torsoPivot, new Vector3(0.24f, 0.30f, 0.22f), new Vector3(0.14f, 0.14f, 0.42f), new Vector3(18f, -16f, 0f), matKiris, false);
        Prim(PrimitiveType.Sphere, "El_L", torsoPivot, new Vector3(-0.18f, 0.23f, 0.42f), Vector3.one * 0.12f, Vector3.zero, matSkin, false);
        Prim(PrimitiveType.Sphere, "El_R", torsoPivot, new Vector3(0.18f, 0.23f, 0.42f), Vector3.one * 0.12f, Vector3.zero, matSkin, false);

        // Head pivot (tilted slightly down toward Quran)
        var headPivot = new GameObject("KafaPivot").transform;
        headPivot.SetParent(torsoPivot, false);
        headPivot.localPosition = new Vector3(0f, 0.72f, 0.04f);
        headPivot.localRotation = Quaternion.Euler(22f, 0f, 0f);
        Prim(PrimitiveType.Sphere, "Baş", headPivot, new Vector3(0f, 0.15f, 0f), new Vector3(0.28f, 0.31f, 0.28f), Vector3.zero, matSkin, false);
        Prim(PrimitiveType.Cube, "AkSakal", headPivot, new Vector3(0f, 0.03f, 0.14f), new Vector3(0.22f, 0.20f, 0.10f), new Vector3(12f, 0f, 0f), matKeten, false);
        Prim(PrimitiveType.Cylinder, "Sarık", headPivot, new Vector3(0f, 0.26f, 0f), new Vector3(0.42f, 0.10f, 0.42f), Vector3.zero, matKeten, false);
        Prim(PrimitiveType.Sphere, "Kavuk", headPivot, new Vector3(0f, 0.32f, 0f), new Vector3(0.28f, 0.18f, 0.28f), Vector3.zero, matYamac, false);

        var npc = imamGo.AddComponent<MosqueNPC>();
        npc.verses = MosqueNPC.DefaultVerses();
        npc.torsoPivot = torsoPivot;
        npc.headPivot = headPivot;
        if (g != null) { g.imam = npc; EditorUtility.SetDirty(g); }

        // Ornate X-shaped wooden Rahle + Open Illuminated Quran directly in front of Imam
        var rahle = new GameObject("RahleVeKuran").transform;
        rahle.SetParent(cami.transform, false);
        rahle.position = new Vector3(-15.45f, 0.045f, 67.18f);
        SBox("Kanat_1", rahle, new Vector3(0f, 0.28f, 0f), new Vector3(0.62f, 0.04f, 0.72f), new Vector3(42f, 0f, 0f), matCeviz, false);
        SBox("Kanat_2", rahle, new Vector3(0f, 0.28f, 0f), new Vector3(0.62f, 0.04f, 0.72f), new Vector3(-42f, 0f, 0f), matCeviz, false);
        var pin = Prim(PrimitiveType.Cylinder, "Pim", rahle, new Vector3(0f, 0.28f, 0f), new Vector3(0.05f, 0.33f, 0.05f), new Vector3(0f, 0f, 90f), matPirinc, false);
        GameObjectUtility.SetStaticEditorFlags(pin, PropStatic);

        // Open leather-bound Quran resting on the upper V-cradle
        SBox("Kapak_L", rahle, new Vector3(-0.16f, 0.48f, -0.02f), new Vector3(0.30f, 0.025f, 0.38f), new Vector3(-28f, 0f, -14f), matBordo, false);
        SBox("Kapak_R", rahle, new Vector3(0.16f, 0.48f, -0.02f), new Vector3(0.30f, 0.025f, 0.38f), new Vector3(-28f, 0f, 14f), matBordo, false);
        var pgL = Prim(PrimitiveType.Quad, "Sayfa_L", rahle, new Vector3(-0.15f, 0.505f, -0.01f), new Vector3(0.26f, 0.33f, 1f), new Vector3(62f, 0f, -14f), matKuranSayfa, false);
        var pgR = Prim(PrimitiveType.Quad, "Sayfa_R", rahle, new Vector3(0.15f, 0.505f, -0.01f), new Vector3(0.26f, 0.33f, 1f), new Vector3(62f, 0f, 14f), matKuranSayfa, false);
        GameObjectUtility.SetStaticEditorFlags(pgL, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(pgR, PropStatic);
        SBox("Ayraç", rahle, new Vector3(0f, 0.45f, -0.18f), new Vector3(0.025f, 0.015f, 0.22f), new Vector3(-42f, 0f, 0f), matBordo, false);
    }

    static int EnsureSevenCourtyardGuards()
    {
        var g = UnityEngine.Object.FindAnyObjectByType<HarputEscape>();
        var hub = GameObject.Find("Harput • 1122");
        if (g == null || hub == null || g.patrol == null || g.patrol.Length == 0) return 0;

        // Collect the 4 original guards (excluding any previously added clones)
        var baseGuards = new List<GuardAI>();
        foreach (var ga in g.patrol)
        {
            if (ga != null && !ga.name.StartsWith("DeriNobetci_Avlu_"))
                baseGuards.Add(ga);
        }
        if (baseGuards.Count == 0) return 0;

        // Remove old clones cleanly (idempotent)
        string[] cloneNames = { "DeriNobetci_Avlu_5", "DeriNobetci_Avlu_6", "DeriNobetci_Avlu_7" };
        foreach (var cn in cloneNames)
        {
            var old = hub.transform.Find(cn);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        }

        Vector3[] starts = {
            new Vector3(-12.5f, 0f, 20.5f),
            new Vector3(-18.0f, 0f, 44.0f),
            new Vector3(4.0f, 0f, 68.5f)
        };
        Vector3[] ends = {
            new Vector3(-1.0f, 0f, 20.5f),
            new Vector3(-4.0f, 0f, 44.0f),
            new Vector3(17.0f, 0f, 68.5f)
        };

        var template = baseGuards[0].gameObject;
        for (int i = 0; i < cloneNames.Length; i++)
        {
            var clone = UnityEngine.Object.Instantiate(template, hub.transform);
            clone.name = cloneNames[i];
            clone.transform.position = starts[i];
            clone.transform.rotation = Quaternion.LookRotation((ends[i] - starts[i]).normalized, Vector3.up);
            var ai = clone.GetComponent<GuardAI>();
            ai.patrolEnd = ends[i];
            if (ai.warning != null) ai.warning.shadows = LightShadows.None;
            baseGuards.Add(ai);
        }

        g.patrol = baseGuards.ToArray();
        EditorUtility.SetDirty(g);
        return g.patrol.Length;
    }

    static Transform BuildMountainStairsAndCity(Material matWalkway, Material matTile, Material matLattice)
    {
        // 1. Disable Kale Meydanı invisible backstop collider behind Grand Gate (KM_BC[15])
        var km = GameObject.Find("Kale Meydanı");
        if (km != null)
        {
            foreach (var bc in km.GetComponents<BoxCollider>())
            {
                var b = bc.bounds;
                if (b.center.x < -14.8f && b.center.x > -16.2f && Mathf.Abs(b.center.z - 99.0f) < 1.2f && b.size.x < 1.0f)
                {
                    bc.enabled = false;
                    EditorUtility.SetDirty(bc);
                }
            }
        }

        const string rootName = "MountainStairs";
        var old = GameObject.Find(rootName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var root = new GameObject(rootName);
        var tr = root.transform;

        var matSur = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Sur.mat");
        var matLime = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Kireçtaşı.mat");
        var matWood = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Ceviz.mat");
        var matIron = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Demir.mat");
        var matBrass = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Pirinç.mat");
        var matBordo = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Bordo.mat");
        var matFlameOut = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Alev dış.mat");
        var matFlameIn = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Alev iç.mat");

        // 2. Upper Gate Landing (x:-20.15..-15.35, top y=4.00, z:96.4..101.6)
        SBox("UstSahanlik", tr, new Vector3(-17.75f, 3.80f, 99.0f), new Vector3(4.8f, 0.40f, 5.2f), Vector3.zero, matWalkway, true, SolidStatic);
        SBox("UstSahanlik_Ayak", tr, new Vector3(-17.75f, 0.0f, 99.0f), new Vector3(4.6f, 7.6f, 4.8f), Vector3.zero, matSur, false, SolidStatic);
        SBox("UstKorkuluk_K", tr, new Vector3(-17.75f, 4.65f, 101.45f), new Vector3(4.8f, 1.35f, 0.36f), Vector3.zero, matLime, true, SolidStatic);
        SBox("UstKorkuluk_G", tr, new Vector3(-17.75f, 4.65f, 96.55f), new Vector3(4.8f, 1.35f, 0.36f), Vector3.zero, matLime, true, SolidStatic);
        AddStairTorch(tr, new Vector3(-18.6f, 4.0f, 101.1f), matIron, matLime, matFlameOut, matFlameIn);
        AddStairTorch(tr, new Vector3(-18.6f, 4.0f, 96.9f), matIron, matLime, matFlameOut, matFlameIn);

        // 3. Flight 1: (-20.0, 4.00, 99.0) -> (-38.0, -2.20, 99.0)
        BuildStairFlight(tr, "Uçuş_1",
            new Vector3(-20.0f, 4.00f, 99.0f), new Vector3(-38.0f, -2.20f, 99.0f),
            4.8f, 28, matWalkway, matSur, matLime, matIron, matFlameOut, matFlameIn);

        // 4. Mid Overlook Switchback Terrace (x:-44.65..-37.85, top y=-2.20, z:91.7..99.3)
        SBox("AraTeras", tr, new Vector3(-41.25f, -2.40f, 95.5f), new Vector3(6.8f, 0.40f, 7.6f), Vector3.zero, matWalkway, true, SolidStatic);
        SBox("AraTeras_Ayak", tr, new Vector3(-41.25f, -6.8f, 95.5f), new Vector3(6.2f, 8.6f, 6.8f), Vector3.zero, matSur, false, SolidStatic);
        SBox("TerasKorkuluk_B", tr, new Vector3(-44.50f, -1.55f, 95.5f), new Vector3(0.36f, 1.35f, 7.6f), Vector3.zero, matLime, true, SolidStatic);
        SBox("TerasKorkuluk_K", tr, new Vector3(-41.25f, -1.55f, 99.15f), new Vector3(6.8f, 1.35f, 0.36f), Vector3.zero, matLime, true, SolidStatic);
        AddStairTorch(tr, new Vector3(-43.6f, -2.2f, 97.6f), matIron, matLime, matFlameOut, matFlameIn);

        // 5. Flight 2: (-41.5, -2.20, 92.0) -> (-55.0, -9.20, 81.0)
        BuildStairFlight(tr, "Uçuş_2",
            new Vector3(-41.5f, -2.20f, 92.0f), new Vector3(-55.0f, -9.20f, 81.0f),
            4.6f, 32, matWalkway, matSur, matLime, matIron, matFlameOut, matFlameIn);

        // 6. Harput Lower City Entrance Plaza (-59.5, top y=-9.20, z=77.0)
        var city = new GameObject("HarputŞehirGirişi").transform;
        city.SetParent(tr, false);
        city.position = new Vector3(-59.5f, -9.20f, 77.0f);
        SBox("Meydan", city, new Vector3(0f, -0.20f, 0f), new Vector3(16.0f, 0.40f, 16.0f), Vector3.zero, matWalkway, true, SolidStatic);
        SBox("Meydan_Temel", city, new Vector3(0f, -5.0f, 0f), new Vector3(15.6f, 9.6f, 15.6f), Vector3.zero, matSur, false, SolidStatic);

        // Grand arched City Entry Gate framing the arrival from Flight 2
        var arch = new GameObject("ŞehirGirişKemeri").transform;
        arch.SetParent(city, false);
        arch.localPosition = new Vector3(3.2f, 0f, 2.8f);
        arch.localRotation = Quaternion.Euler(0f, -130f, 0f);
        SBox("Ayak_L", arch, new Vector3(-3.0f, 2.7f, 0f), new Vector3(1.1f, 5.4f, 1.2f), Vector3.zero, matLime, true, PropStatic);
        SBox("Ayak_R", arch, new Vector3(3.0f, 2.7f, 0f), new Vector3(1.1f, 5.4f, 1.2f), Vector3.zero, matLime, true, PropStatic);
        SBox("Kemer_Üst", arch, new Vector3(0f, 5.4f, 0f), new Vector3(7.4f, 1.25f, 1.3f), Vector3.zero, matSur, false, PropStatic);
        SBox("Taç", arch, new Vector3(0f, 6.2f, 0f), new Vector3(7.9f, 0.35f, 1.5f), Vector3.zero, matLime, false, PropStatic);
        SBox("Sancak_L", arch, new Vector3(-3.0f, 3.6f, -0.68f), new Vector3(0.75f, 2.2f, 0.05f), Vector3.zero, matBordo, false, PropStatic);
        SBox("Sancak_R", arch, new Vector3(3.0f, 3.6f, -0.68f), new Vector3(0.75f, 2.2f, 0.05f), Vector3.zero, matBordo, false, PropStatic);
        AddStairTorch(city, new Vector3(1.2f, 0f, 4.4f), matIron, matLime, matFlameOut, matFlameIn);
        AddStairTorch(city, new Vector3(4.8f, 0f, 0.8f), matIron, matLime, matFlameOut, matFlameIn);
        AddStairTorch(city, new Vector3(-4.2f, 0f, -3.5f), matIron, matLime, matFlameOut, matFlameIn);

        // 7 warm-lit medieval Harput town houses framing the lower city
        Vector3[] hPos = {
            new Vector3(-7.2f, 0f, -5.5f), new Vector3(-1.5f, 0f, -8.5f),
            new Vector3(5.8f, 0f, -7.8f),  new Vector3(-9.2f, 0f, 2.2f),
            new Vector3(-8.5f, 0f, 8.8f),  new Vector3(-14.5f, 0f, -1.0f),
            new Vector3(-13.8f, 0f, 6.5f)
        };
        float[] hYaw = { 28f, 5f, -30f, 82f, 118f, 65f, 95f };
        for (int i = 0; i < hPos.Length; i++)
        {
            var house = new GameObject("HarputEvi_" + i).transform;
            house.SetParent(city, false);
            house.localPosition = hPos[i];
            house.localRotation = Quaternion.Euler(0f, hYaw[i], 0f);
            float hw = 4.2f + (i % 3) * 0.7f;
            float hh = 4.4f + (i % 2) * 1.4f;
            SBox("Duvar", house, new Vector3(0f, hh * 0.5f, 0f), new Vector3(hw, hh, 4.4f), Vector3.zero, matSur, false, PropStatic);
            SBox("Çatı", house, new Vector3(0f, hh + 0.35f, 0f), new Vector3(hw + 0.5f, 0.7f, 4.8f), Vector3.zero, matTile, false, PropStatic);
            SBox("Kiriş", house, new Vector3(0f, hh * 0.52f, 2.22f), new Vector3(hw + 0.1f, 0.18f, 0.12f), Vector3.zero, matWood, false, PropStatic);
            SBox("Pencere_1", house, new Vector3(-hw * 0.25f, hh * 0.68f, 2.23f), new Vector3(0.75f, 0.95f, 0.08f), Vector3.zero, matLattice, false, PropStatic);
            SBox("Pencere_2", house, new Vector3(hw * 0.25f, hh * 0.68f, 2.23f), new Vector3(0.75f, 0.95f, 0.08f), Vector3.zero, matLattice, false, PropStatic);
        }

        // City arrival trigger point
        var arrival = new GameObject("CityArrivalTrigger").transform;
        arrival.SetParent(tr, false);
        arrival.position = new Vector3(-57.5f, -9.20f, 79.0f);
        var brassCap = Prim(PrimitiveType.Cylinder, "VarışBilezik", arrival, new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.03f, 2.4f), Vector3.zero, matBrass, false);
        brassCap.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(brassCap, PropStatic);

        return arrival;
    }

    static void BuildStairFlight(
        Transform parent, string name, Vector3 topCenter, Vector3 botCenter,
        float width, int stepCount, Material stepMat, Material wallMat, Material railMat,
        Material ironMat, Material flameOut, Material flameIn)
    {
        var fg = new GameObject(name).transform;
        fg.SetParent(parent, false);

        Vector3 diff = botCenter - topCenter;
        Vector3 flat = new Vector3(diff.x, 0f, diff.z);
        float horizLen = flat.magnitude;
        float drop = topCenter.y - botCenter.y;
        float slopeLen = Mathf.Sqrt(horizLen * horizLen + drop * drop);
        float pitchDeg = Mathf.Atan2(drop, horizLen) * Mathf.Rad2Deg;

        fg.position = (topCenter + botCenter) * 0.5f;
        fg.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);

        // Smooth walkable ramp collider so CharacterController glides effortlessly with zero snag
        var rampGo = new GameObject("RampaCollider");
        rampGo.transform.SetParent(fg, false);
        rampGo.transform.localRotation = Quaternion.Euler(pitchDeg, 0f, 0f);
        var rbc = rampGo.AddComponent<BoxCollider>();
        rbc.center = new Vector3(0f, -0.26f, 0f);
        rbc.size = new Vector3(width, 0.50f, slopeLen + 0.6f);

        // Visual stone steps + supporting stone wall underneath
        for (int i = 0; i < stepCount; i++)
        {
            float t = (i + 0.5f) / stepCount;
            float lz = Mathf.Lerp(-horizLen * 0.5f, horizLen * 0.5f, t);
            float ly = Mathf.Lerp(drop * 0.5f, -drop * 0.5f, t);
            float stepDepth = horizLen / stepCount + 0.08f;
            float stepH = drop / stepCount + 0.14f;
            SBox("Basamak_" + i, fg, new Vector3(0f, ly - stepH * 0.5f, lz), new Vector3(width, stepH, stepDepth), Vector3.zero, stepMat, false, PropStatic);
        }
        // Solid stone foundation slab angled beneath the steps
        SBox("Altyapı", fg, new Vector3(0f, -1.6f, 0f), new Vector3(width + 0.4f, 2.8f, slopeLen + 0.4f), new Vector3(pitchDeg, 0f, 0f), wallMat, false, SolidStatic);

        // Left & Right stone parapet walls (with colliders so player stays on stairs)
        SBox("Korkuluk_L", fg, new Vector3(-width * 0.5f - 0.18f, 0.58f, 0f), new Vector3(0.36f, 1.38f, slopeLen + 0.4f), new Vector3(pitchDeg, 0f, 0f), railMat, true, SolidStatic);
        SBox("Korkuluk_R", fg, new Vector3(width * 0.5f + 0.18f, 0.58f, 0f), new Vector3(0.36f, 1.38f, slopeLen + 0.4f), new Vector3(pitchDeg, 0f, 0f), railMat, true, SolidStatic);

        // 2 retaining piers reaching into mountainside
        SBox("Ayak_1", fg, new Vector3(0f, -5.2f, -horizLen * 0.25f), new Vector3(width, 9.0f, 2.2f), Vector3.zero, wallMat, false, SolidStatic);
        SBox("Ayak_2", fg, new Vector3(0f, -6.5f, horizLen * 0.25f), new Vector3(width, 9.0f, 2.2f), Vector3.zero, wallMat, false, SolidStatic);

        // 4 warm wall torches along the flight (shadows = None!)
        foreach (float t in new float[] { 0.28f, 0.72f })
        {
            float lz = Mathf.Lerp(-horizLen * 0.5f, horizLen * 0.5f, t);
            float ly = Mathf.Lerp(drop * 0.5f, -drop * 0.5f, t);
            AddStairTorch(fg, new Vector3(-width * 0.5f + 0.12f, ly, lz), ironMat, railMat, flameOut, flameIn);
            AddStairTorch(fg, new Vector3(width * 0.5f - 0.12f, ly, lz), ironMat, railMat, flameOut, flameIn);
        }
    }

    static void AddStairTorch(Transform parent, Vector3 localPos, Material iron, Material stone, Material flameOut, Material flameIn)
    {
        var tg = new GameObject("MerdivenMeşalesi").transform;
        tg.SetParent(parent, false);
        tg.localPosition = localPos;
        var post = Prim(PrimitiveType.Cylinder, "Direk", tg, new Vector3(0f, 0.9f, 0f), new Vector3(0.14f, 0.9f, 0.14f), Vector3.zero, iron, false);
        var bowl = Prim(PrimitiveType.Cylinder, "Çanak", tg, new Vector3(0f, 1.82f, 0f), new Vector3(0.42f, 0.12f, 0.42f), Vector3.zero, iron, false);
        GameObjectUtility.SetStaticEditorFlags(post, PropStatic);
        GameObjectUtility.SetStaticEditorFlags(bowl, PropStatic);
        var f1 = Prim(PrimitiveType.Sphere, "AlevD", tg, new Vector3(0f, 2.02f, 0f), new Vector3(0.28f, 0.42f, 0.28f), Vector3.zero, flameOut, false);
        var f2 = Prim(PrimitiveType.Sphere, "Alevİ", tg, new Vector3(0f, 2.00f, 0f), new Vector3(0.16f, 0.28f, 0.16f), Vector3.zero, flameIn, false);
        f1.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        f2.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        var lg = new GameObject("Işık");
        lg.transform.SetParent(tg, false);
        lg.transform.localPosition = new Vector3(0f, 2.25f, 0f);
        var lt = lg.AddComponent<Light>();
        lt.type = LightType.Point;
        lt.color = new Color(1.0f, 0.62f, 0.22f);
        lt.intensity = 6.2f;
        lt.range = 8.5f;
        lt.shadows = LightShadows.None;
    }

    static int SetupCastleCollapseAndVideo(Material matSplash, Transform cityArrival)
    {
        var g = UnityEngine.Object.FindAnyObjectByType<HarputEscape>();
        var hud = UnityEngine.Object.FindAnyObjectByType<HarputHud>();
        if (g == null) return 0;

        var matSur = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Sur.mat");
        var matBurc = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Burç.mat");
        var matLime = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Kireçtaşı.mat");

        // Ensure Harput HUD Canvas is crisp Overlay (pixelPerfect = false)
        if (hud != null && hud.canvas != null)
        {
            hud.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hud.canvas.pixelPerfect = false;
            var sc = hud.canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            if (sc != null)
            {
                sc.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                sc.referenceResolution = new Vector2(1920f, 1080f);
                sc.matchWidthOrHeight = 0.5f;
            }
            EditorUtility.SetDirty(hud.canvas);
        }

        // Remove old manager & watchtowers cleanly
        var oldMgr = GameObject.Find("CastleCollapseManager");
        if (oldMgr != null) UnityEngine.Object.DestroyImmediate(oldMgr);
        var oldTowers = GameObject.Find("YıkılanKuleler");
        if (oldTowers != null) UnityEngine.Object.DestroyImmediate(oldTowers);

        var targets = new List<Transform>();
        // Unbatch 4 Burç, 4 Taç, 48 Mazgal under Harput • 1122 so they can collapse cleanly
        var h1122 = GameObject.Find("Harput • 1122");
        if (h1122 != null)
        {
            foreach (Transform ch in h1122.transform)
            {
                if (ch.name == "Burç" || ch.name == "Taç" || ch.name == "Mazgal")
                {
                    GameObjectUtility.SetStaticEditorFlags(ch.gameObject, 0);
                    targets.Add(ch);
                }
            }
        }
        var arch = GameObject.Find("Büyük kapı kemeri");
        if (arch != null) { GameObjectUtility.SetStaticEditorFlags(arch, 0); targets.Add(arch.transform); }
        var minare = GameObject.Find("Eğri Minare");
        if (minare != null) { GameObjectUtility.SetStaticEditorFlags(minare, 0); targets.Add(minare.transform); }

        // 2 dramatic non-static Gate Watchtowers framing the Grand Gate
        var wtRoot = new GameObject("YıkılanKuleler").transform;
        float[] wtZs = { 94.8f, 103.2f };
        string[] wtNames = { "YıkılanKule_Sol", "YıkılanKule_Sağ" };
        for (int i = 0; i < 2; i++)
        {
            var wt = new GameObject(wtNames[i]).transform;
            wt.SetParent(wtRoot, false);
            wt.position = new Vector3(-13.8f, 4.0f, wtZs[i]);
            Prim(PrimitiveType.Cylinder, "Gövde", wt, new Vector3(0f, 6.5f, 0f), new Vector3(3.8f, 6.5f, 3.8f), Vector3.zero, matBurc, false);
            Prim(PrimitiveType.Cylinder, "Taç", wt, new Vector3(0f, 13.2f, 0f), new Vector3(4.3f, 0.45f, 4.3f), Vector3.zero, matLime, false);
            for (int m = 0; m < 6; m++)
            {
                float a = m * 60f * Mathf.Deg2Rad;
                Prim(PrimitiveType.Cube, "Diş_" + m, wt, new Vector3(Mathf.Cos(a) * 1.85f, 14.0f, Mathf.Sin(a) * 1.85f), new Vector3(0.75f, 1.1f, 0.75f), Vector3.zero, matLime, false);
            }
            targets.Add(wt);
        }

        // Gather rampart & upper courtyard lights to flare up when castle awakens
        var flareList = new List<Light>();
        var allLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in allLights)
        {
            if (l.type == LightType.Point && l.transform.position.z >= 70f)
                flareList.Add(l);
        }

        // Create CastleCollapseManager + camera anchors
        var mgrGo = new GameObject("CastleCollapseManager");
        var mgr = mgrGo.AddComponent<CastleCollapseManager>();
        mgr.collapseTargets = targets.ToArray();
        mgr.flareLights = flareList.ToArray();
        mgr.cityArrivalPoint = cityArrival;
        mgr.debrisStoneMat = matSur;

        var matDust = GetOrCreateWaterfallParticleMat(MatDir + "/TozBulutu.mat");
        matDust.SetColor("_BaseColor", new Color(0.56f, 0.50f, 0.44f, 0.52f));
        EditorUtility.SetDirty(matDust);
        var matSpark = GetOrCreateWaterfallParticleMat(MatDir + "/Kivilcim.mat");
        matSpark.SetColor("_BaseColor", new Color(1.0f, 0.55f, 0.16f, 0.95f));
        EditorUtility.SetDirty(matSpark);
        mgr.dustMat = matDust;
        mgr.sparkMat = matSpark;

        var cs = new GameObject("FinaleCamStart").transform;
        cs.SetParent(mgrGo.transform, false);
        cs.position = new Vector3(-64.5f, -5.6f, 74.0f);
        var ce = new GameObject("FinaleCamEnd").transform;
        ce.SetParent(mgrGo.transform, false);
        ce.position = new Vector3(-58.0f, -3.8f, 79.0f);
        var lt = new GameObject("FinaleLookTarget").transform;
        lt.SetParent(mgrGo.transform, false);
        lt.position = new Vector3(-16.0f, 10.5f, 84.0f);
        mgr.finaleCamStart = cs;
        mgr.finaleCamEnd = ce;
        mgr.finaleLookTarget = lt;

        var vp = g.GetComponent<CinematicVideoPlayer>();
        if (vp == null) vp = g.gameObject.AddComponent<CinematicVideoPlayer>();

        g.collapseManager = mgr;
        g.videoPlayer = vp;
        g.cityArrivalTrigger = cityArrival;
        EditorUtility.SetDirty(g);
        EditorUtility.SetDirty(mgr);

        // Create StreamingAssets folder with clear drop-in README
        Directory.CreateDirectory("Assets/StreamingAssets");
        string readme = "Drop optional MP4 videos here:\n- giris.mp4 (played after clicking 'Oyuna Başla')\n- cikis.mp4 (played after the castle collapse finale cinematic)\n";
        File.WriteAllText("Assets/StreamingAssets/README.txt", readme);

        return targets.Count;
    }

    static Texture2D BuildQuranPageTex(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float u = (float)x / sz, v = (float)y / sz;
                Color c = new Color(0.94f, 0.89f, 0.76f);
                bool outer = u < 0.08f || u > 0.92f || v < 0.07f || v > 0.93f;
                bool inner = Mathf.Abs(u - 0.12f) < 0.015f || Mathf.Abs(u - 0.88f) < 0.015f || Mathf.Abs(v - 0.11f) < 0.015f || Mathf.Abs(v - 0.89f) < 0.015f;
                if (outer) c = new Color(0.14f, 0.34f, 0.42f);
                else if (inner) c = new Color(0.84f, 0.65f, 0.24f);
                else if (u > 0.18f && u < 0.82f && v > 0.18f && v < 0.82f)
                {
                    float line = Mathf.Repeat(v * 11f, 1f);
                    if (line > 0.38f && line < 0.62f && TileNoise(u * 4f, v * 11f, 8, 509) > 0.28f)
                        c = new Color(0.16f, 0.12f, 0.08f);
                }
                px[y * sz + x] = c;
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    static Texture2D BuildBloodDropletTex(int sz)
    {
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false); var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
        {
            float nx = (x + 0.5f) / sz * 2f - 1f, ny = (y + 0.5f) / sz * 2f - 1f;
            px[y * sz + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((0.88f - Mathf.Sqrt(nx * nx + ny * ny)) * 4.2f));
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }
}
