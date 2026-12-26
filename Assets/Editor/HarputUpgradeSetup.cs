using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static UnityEngine.Mathf;

public static class HarputUpgradeSetup
{
    const string HarputDir = "Assets/Harput/";
    const string AudioDir = "Assets/Audio/";
    const string GruntDir = "Assets/Audio/atacksesleri/";

    static Material M(string name) => AssetDatabase.LoadAssetAtPath<Material>(HarputDir + name + ".mat");
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    sealed class MeshBatch
    {
        public Transform t;
        readonly Mesh cube, cylinder, sphere;
        readonly List<Vector3> vs = new List<Vector3>();
        readonly List<Vector3> ns = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly Dictionary<Material, List<int>> faces = new Dictionary<Material, List<int>>();

        public MeshBatch(Transform target, Mesh cube, Mesh cylinder, Mesh sphere)
        {
            t = target;
            this.cube = cube;
            this.cylinder = cylinder;
            this.sphere = sphere;
        }

        public void Add(Mesh m, Material mat, Vector3 p, Vector3 s, Quaternion q = default)
        {
            if (q.Equals(default(Quaternion))) q = Quaternion.identity;
            if (m == sphere) s *= 0.5f;
            if (m == cylinder) s = Vector3.Scale(s, V(0.5f, 1f, 0.5f));
            int off = vs.Count;
            if (!faces.ContainsKey(mat)) faces[mat] = new List<int>();
            foreach (int j in m.triangles) faces[mat].Add(off + j);
            var v = m.vertices;
            var n = m.normals;
            var uv = m.uv;
            for (int j = 0; j < v.Length; j++)
            {
                var a = Vector3.Scale(s, v[j]);
                vs.Add(q * a + p);
                Vector3 nn = V(n[j].x / Max(0.0001f, s.x), n[j].y / Max(0.0001f, s.y), n[j].z / Max(0.0001f, s.z)).normalized;
                ns.Add(q * nn);
                if (m == cube)
                {
                    var b = a + s * 0.5f;
                    uvs.Add(new Vector2(Abs(n[j].x) > 0.5f ? b.z : b.x, Abs(n[j].y) > 0.5f ? b.z : b.y) / 3.2f);
                }
                else
                {
                    uvs.Add(uv.Length > 0 ? uv[j] : Vector2.zero);
                }
            }
        }

        public void BoxBounds(Material mat, float x0, float x1, float y0, float y1, float z0, float z1, bool collider = false)
        {
            var c = V((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
            var s = V(Abs(x1 - x0), Abs(y1 - y0), Abs(z1 - z0));
            Add(cube, mat, c, s);
            if (collider)
            {
                var bc = t.gameObject.AddComponent<BoxCollider>();
                bc.center = c;
                bc.size = s;
            }
        }

        public void Box(Material mat, Vector3 center, Vector3 size, Quaternion rot = default, bool collider = false)
        {
            Add(cube, mat, center, size, rot);
            if (collider)
            {
                var bc = t.gameObject.AddComponent<BoxCollider>();
                bc.center = center;
                bc.size = size;
            }
        }

        public void Cyl(Material mat, Vector3 center, float diameter, float height)
        {
            Add(cylinder, mat, center, V(diameter, height * 0.5f, diameter));
        }

        public void Ball(Material mat, Vector3 center, Vector3 size)
        {
            Add(sphere, mat, center, size);
        }

        public void Save(string assetPath)
        {
            var mesh = new Mesh();
            mesh.name = Path.GetFileNameWithoutExtension(assetPath);
            if (vs.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vs);
            mesh.SetNormals(ns);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = faces.Count;
            int sub = 0;
            foreach (var f in faces) mesh.SetTriangles(f.Value, sub++);
            mesh.RecalculateBounds();

            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null) AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(mesh, assetPath);

            var mf = t.gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = t.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterials = faces.Keys.ToArray();
        }
    }

    static GameObject MakeBoxChild(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool withCollider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = localScale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!withCollider)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        return go;
    }

    static Light MakePointLight(string name, Transform parent, Vector3 localPos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        return l;
    }

    public static string Apply()
    {
        if (Application.isPlaying) return "ERROR: Exit play mode first.";

        var g = Object.FindAnyObjectByType<HarputEscape>();
        if (g == null) return "ERROR: HarputEscape not found.";

        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var cyl = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        var sph = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");

        var matSur = M("Sur");
        var matKirec = M("Kireçtaşı");
        var matBazalt = M("Bazalt");
        var matDoseme = M("Döşeme");
        var matBordo = M("Bordo");
        var matKeten = M("Keten");
        var matCini = M("Çini");
        var matPirinc = M("Pirinç");
        var matKandil = M("Kandil");
        var matKiris = M("Kiriş");
        var matCeviz = M("Ceviz");
        var matDemir = M("Demir");
        var matYamac = M("Yamaç");

        var log = new System.Text.StringBuilder();

        // 1. Two EscapeStones + DeadRat in locked cell (replaces Paslı demir çubuk)
        var oldPin = GameObject.Find("Şafak • Zindan/Paslı demir çubuk");
        if (oldPin != null) oldPin.SetActive(false);

        var prevStone = GameObject.Find("EscapeStone");
        if (prevStone != null) Object.DestroyImmediate(prevStone);
        var prevStone2 = GameObject.Find("EscapeStone 2");
        if (prevStone2 != null) Object.DestroyImmediate(prevStone2);
        var prevRat = GameObject.Find("DeadRat");
        if (prevRat != null) Object.DestroyImmediate(prevRat);

        var stoneGo = new GameObject("EscapeStone");
        stoneGo.transform.position = V(-3.85f, 0.14f, -20.25f);
        var stoneBatch = new MeshBatch(stoneGo.transform, cube, cyl, sph);
        stoneBatch.Ball(matSur, V(0f, 0.02f, 0f), V(0.46f, 0.30f, 0.38f));
        stoneBatch.Ball(matKirec, V(0.11f, 0.06f, 0.07f), V(0.30f, 0.24f, 0.26f));
        stoneBatch.Box(matKirec, V(-0.10f, 0.08f, -0.04f), V(0.24f, 0.20f, 0.22f), Quaternion.Euler(14f, 32f, -18f), false);
        stoneBatch.Save(HarputDir + "Safak_Kacis tasi.asset");
        var stoneCol = stoneGo.AddComponent<BoxCollider>();
        stoneCol.center = V(0f, 0.04f, 0f);
        stoneCol.size = V(0.50f, 0.34f, 0.42f);
        MakePointLight("Taş Işığı", stoneGo.transform, V(0f, 0.36f, 0.10f), new Color(1f, 0.78f, 0.45f), 2.4f, 2.5f);
        stoneGo.AddComponent<StoneItem>();

        var stone2Go = new GameObject("EscapeStone 2");
        stone2Go.transform.position = V(-4.85f, 0.14f, -17.55f);
        stone2Go.transform.rotation = Quaternion.Euler(0f, 52f, 0f);
        stone2Go.AddComponent<MeshFilter>().sharedMesh = stoneGo.GetComponent<MeshFilter>().sharedMesh;
        stone2Go.AddComponent<MeshRenderer>().sharedMaterials = stoneGo.GetComponent<MeshRenderer>().sharedMaterials;
        var stone2Col = stone2Go.AddComponent<BoxCollider>();
        stone2Col.center = V(0f, 0.04f, 0f);
        stone2Col.size = V(0.50f, 0.34f, 0.42f);
        MakePointLight("Taş Işığı", stone2Go.transform, V(0f, 0.36f, 0.10f), new Color(1f, 0.78f, 0.45f), 2.2f, 2.5f);
        stone2Go.AddComponent<StoneItem>();

        // DeadRat atmosphere detail in NW corner of player's cell
        var ratGo = new GameObject("DeadRat");
        ratGo.transform.position = V(-6.12f, 0.04f, -17.35f);
        ratGo.transform.rotation = Quaternion.Euler(0f, 38f, 82f);
        var ratBatch = new MeshBatch(ratGo.transform, cube, cyl, sph);
        ratBatch.Ball(matBazalt, V(0f, 0.05f, 0f), V(0.11f, 0.09f, 0.24f));
        ratBatch.Ball(matKiris, V(0f, 0.05f, 0.13f), V(0.08f, 0.06f, 0.12f));
        ratBatch.Ball(matBazalt, V(-0.03f, 0.09f, 0.10f), V(0.035f, 0.035f, 0.02f));
        ratBatch.Ball(matBazalt, V(0.03f, 0.09f, 0.10f), V(0.035f, 0.035f, 0.02f));
        ratBatch.Box(matKiris, V(-0.05f, 0.01f, 0.05f), V(0.02f, 0.06f, 0.02f), Quaternion.Euler(15f, 0f, -20f));
        ratBatch.Box(matKiris, V(0.05f, 0.01f, 0.05f), V(0.02f, 0.06f, 0.02f), Quaternion.Euler(15f, 0f, 20f));
        ratBatch.Box(matKiris, V(-0.05f, 0.01f, -0.06f), V(0.02f, 0.06f, 0.02f), Quaternion.Euler(-15f, 0f, -20f));
        ratBatch.Box(matKiris, V(0.05f, 0.01f, -0.06f), V(0.02f, 0.06f, 0.02f), Quaternion.Euler(-15f, 0f, 20f));
        ratBatch.Box(matKiris, V(0.02f, 0.03f, -0.18f), V(0.016f, 0.016f, 0.14f), Quaternion.Euler(0f, 18f, 0f));
        ratBatch.Box(matKiris, V(0.07f, 0.03f, -0.29f), V(0.012f, 0.012f, 0.12f), Quaternion.Euler(0f, 38f, 0f));
        ratBatch.Save(HarputDir + "Safak_Fare olusu.asset");

        g.escapeStone = stoneGo.transform;
        g.secondStone = stone2Go.transform;
        g.lockPin = stoneGo.transform;
        log.AppendLine("Stones (2) & DeadRat OK");

        // 2. Puzzle button #3 (KULE) hinged lid + cavity + Key 2 + remove old center spawner + move Barrel[2]
        var oldBase2 = GameObject.Find("Harput Kalesi/Anahtar kaidesi 2");
        if (oldBase2 != null) oldBase2.SetActive(false);
        var oldLid = GameObject.Find("Harput • 1122/Kilitli taş kapak");
        if (oldLid != null) oldLid.SetActive(false);
        g.puzzle.lid = null;

        if (g.puzzle.barrels.Length > 2 && g.puzzle.barrels[2] != null)
            g.puzzle.barrels[2].position = V(-1.50f, 0.00f, 67.00f);

        Transform kule = g.puzzle.buttons[2].transform.parent;
        // Restore Kitabe before rebuilding Kapak Menteşesi (idempotency)
        var oldHinge = kule.Find("Kapak Menteşesi");
        if (oldHinge != null)
        {
            var savedKitabe = oldHinge.Find("Kitabe");
            if (savedKitabe != null) savedKitabe.SetParent(kule, false);
            Object.DestroyImmediate(oldHinge.gameObject);
        }
        var oldFrame = kule.Find("Oyuk Çerçeve");
        if (oldFrame != null) Object.DestroyImmediate(oldFrame.gameObject);
        var oldNicheLight = kule.Find("Oyuk Işığı");
        if (oldNicheLight != null) Object.DestroyImmediate(oldNicheLight.gameObject);

        var oldTas = kule.Find("Taş");
        if (oldTas != null) oldTas.gameObject.SetActive(false);
        var oldOyma = kule.Find("Oyma");
        if (oldOyma != null) oldOyma.gameObject.SetActive(false);

        // Stone niche frame (4 outer colliders, open center cavity 1.90 x 1.36)
        var frameGo = new GameObject("Oyuk Çerçeve");
        frameGo.transform.SetParent(kule, false);
        MakeBoxChild("Arka", frameGo.transform, V(0f, 0f, 0.20f), V(2.20f, 1.64f, 0.08f), matBazalt, false);
        MakeBoxChild("Sol", frameGo.transform, V(-1.125f, 0f, 0.01f), V(0.35f, 2.00f, 0.50f), matSur, true);
        MakeBoxChild("Sağ", frameGo.transform, V(1.125f, 0f, 0.01f), V(0.35f, 2.00f, 0.50f), matSur, true);
        MakeBoxChild("Üst", frameGo.transform, V(0f, 0.84f, 0.01f), V(1.90f, 0.32f, 0.50f), matSur, true);
        MakeBoxChild("Alt", frameGo.transform, V(0f, -0.84f, 0.01f), V(1.90f, 0.32f, 0.50f), matSur, true);

        var nicheLight = MakePointLight("Oyuk Işığı", kule, V(0f, 0.22f, -0.02f), new Color(1f, 0.80f, 0.32f), 5.5f, 3.5f);
        nicheLight.gameObject.SetActive(false);

        // Hinged door on local left edge (-0.95, 0, -0.20). +Y rotation swings local +X outward into courtyard (-Z)!
        var hingeGo = new GameObject("Kapak Menteşesi");
        hingeGo.transform.SetParent(kule, false);
        hingeGo.transform.localPosition = V(-0.95f, 0f, -0.20f);
        hingeGo.transform.localRotation = Quaternion.identity;

        var doorSlab = MakeBoxChild("Kapak Taşı", hingeGo.transform, V(0.95f, 0f, 0f), V(1.90f, 1.36f, 0.14f), matSur, true);
        MakeBoxChild("Kapak Oyma", hingeGo.transform, V(0.95f, 0f, -0.075f), V(1.70f, 1.16f, 0.05f), matDemir, false);

        var kitabe = kule.Find("Kitabe");
        if (kitabe != null)
        {
            kitabe.SetParent(hingeGo.transform, false);
            kitabe.localPosition = V(0.95f, 0f, -0.115f);
            kitabe.localRotation = Quaternion.identity;
        }

        // Place Key 2 right inside KULE cavity, initially inactive
        g.keys[1].position = kule.TransformPoint(V(0f, -0.05f, -0.04f));
        g.keys[1].rotation = Quaternion.Euler(0f, 90f, 0f);
        g.keys[1].gameObject.SetActive(false);

        g.puzzle.secretDoorHinge = hingeGo.transform;
        g.puzzle.nicheLight = nicheLight.gameObject;
        g.puzzle.secretDoorCollider = doorSlab.GetComponent<BoxCollider>();
        log.AppendLine("KULE hinge OK, Key2 @" + g.keys[1].position + ", Barrel2 @" + g.puzzle.barrels[2].position);

        // 3. Enterable Mosque (Ulu Cami) + Bilge İmam (MosqueNPC)
        var kaleIci = GameObject.Find("Kale içi");
        if (kaleIci == null) return "ERROR: Kale içi not found.";
        var origMesh = AssetDatabase.LoadAssetAtPath<Mesh>(HarputDir + "29 Kale içi.asset");
        if (origMesh == null) return "ERROR: 29 Kale içi.asset not found.";

        var srcVerts = origMesh.vertices;
        var kiT = kaleIci.transform;
        var newMesh = new Mesh();
        newMesh.name = "Safak_Kale ici";
        if (srcVerts.Length > 65000) newMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        newMesh.vertices = srcVerts;
        newMesh.normals = origMesh.normals;
        newMesh.uv = origMesh.uv;
        if (origMesh.tangents != null && origMesh.tangents.Length == srcVerts.Length)
            newMesh.tangents = origMesh.tangents;
        newMesh.subMeshCount = origMesh.subMeshCount;

        int removedSur = 0, removedDoor = 0;
        for (int sm = 0; sm < origMesh.subMeshCount; sm++)
        {
            var tris = origMesh.GetTriangles(sm);
            var kept = new List<int>(tris.Length);
            for (int i = 0; i < tris.Length; i += 3)
            {
                var w0 = kiT.TransformPoint(srcVerts[tris[i]]);
                var w1 = kiT.TransformPoint(srcVerts[tris[i + 1]]);
                var w2 = kiT.TransformPoint(srcVerts[tris[i + 2]]);
                bool remove = false;
                if (sm == 1) // Sur: solid outer mosque cube
                {
                    if (InBox(w0, -27.0f, -3.5f, -0.1f, 7.7f, 56.1f, 70.5f) &&
                        InBox(w1, -27.0f, -3.5f, -0.1f, 7.7f, 56.1f, 70.5f) &&
                        InBox(w2, -27.0f, -3.5f, -0.1f, 7.7f, 56.1f, 70.5f))
                    {
                        remove = true;
                        removedSur++;
                    }
                }
                else if (sm == 6 || sm == 7 || sm == 8) // Kandil, Demir, Kiriş: center bay doorway window
                {
                    if (InBox(w0, -17.5f, -13.5f, -0.1f, 4.7f, 55.5f, 56.4f) &&
                        InBox(w1, -17.5f, -13.5f, -0.1f, 4.7f, 55.5f, 56.4f) &&
                        InBox(w2, -17.5f, -13.5f, -0.1f, 4.7f, 55.5f, 56.4f))
                    {
                        remove = true;
                        removedDoor++;
                    }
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
        string kiAssetPath = HarputDir + "Safak_Kale ici.asset";
        var oldKiAsset = AssetDatabase.LoadAssetAtPath<Mesh>(kiAssetPath);
        if (oldKiAsset != null) AssetDatabase.DeleteAsset(kiAssetPath);
        AssetDatabase.CreateAsset(newMesh, kiAssetPath);
        kaleIci.GetComponent<MeshFilter>().sharedMesh = newMesh;

        // Disable the solid mosque BoxCollider (BC[28])
        int disabledCols = 0;
        foreach (var bc in kaleIci.GetComponents<BoxCollider>())
        {
            if (Abs(bc.center.x - (-6.10f)) < 0.25f && Abs(bc.center.z - 27.76f) < 0.25f && bc.size.x > 8f)
            {
                bc.enabled = false;
                disabledCols++;
            }
        }
        log.AppendLine("Kale ici cut OK (removedSur=" + removedSur + ", removedDoor=" + removedDoor + ", disabledCols=" + disabledCols + ")");

        // Build enterable Ulu Cami shell + interior
        var prevMosque = GameObject.Find("Ulu Cami");
        if (prevMosque != null) Object.DestroyImmediate(prevMosque);

        var mosqueGo = new GameObject("Ulu Cami");
        var mb = new MeshBatch(mosqueGo.transform, cube, cyl, sph);

        // West solid annex (avoids overlap with NW keep and cypress tree)
        mb.BoxBounds(matSur, -26.88f, -20.80f, 0f, 7.59f, 56.22f, 70.35f, true);
        // East wall
        mb.BoxBounds(matSur, -4.22f, -3.62f, 0f, 7.59f, 56.22f, 70.35f, true);
        // North wall
        mb.BoxBounds(matSur, -20.80f, -3.62f, 0f, 7.59f, 69.75f, 70.35f, true);
        // South wall left & right of open 3.30m doorway (-17.10 .. -13.80)
        mb.BoxBounds(matSur, -20.80f, -17.10f, 0f, 7.59f, 56.22f, 56.82f, true);
        mb.BoxBounds(matSur, -13.80f, -3.62f, 0f, 7.59f, 56.22f, 56.82f, true);
        // South doorway lintel (4.30 .. 7.59)
        mb.BoxBounds(matSur, -17.10f, -13.80f, 4.30f, 7.59f, 56.22f, 56.82f, true);
        // Limestone portal trim framing the open doorway
        mb.BoxBounds(matKirec, -17.28f, -16.98f, 0f, 4.65f, 56.08f, 56.92f, false);
        mb.BoxBounds(matKirec, -13.92f, -13.62f, 0f, 4.65f, 56.08f, 56.92f, false);
        mb.BoxBounds(matKirec, -17.42f, -13.48f, 4.28f, 4.72f, 56.04f, 56.96f, false);
        // Roof / ceiling slab
        mb.BoxBounds(matSur, -26.88f, -3.62f, 7.15f, 7.59f, 56.22f, 70.35f, true);
        // Interior ceiling wooden beams
        foreach (float bz in new float[] { 60.0f, 63.3f, 66.6f })
            mb.BoxBounds(matKiris, -20.80f, -4.22f, 6.82f, 7.15f, bz - 0.18f, bz + 0.18f, false);
        // Stone floor base + crimson prayer carpet + saf border lines
        mb.BoxBounds(matDoseme, -20.80f, -4.22f, 0.00f, 0.025f, 56.82f, 69.75f, false);
        mb.BoxBounds(matBordo, -19.60f, -5.40f, 0.025f, 0.045f, 58.00f, 68.50f, false);
        foreach (float sz in new float[] { 58.20f, 60.70f, 63.20f, 65.70f, 68.25f })
            mb.BoxBounds(matKeten, -19.45f, -5.55f, 0.045f, 0.052f, sz - 0.06f, sz + 0.06f, false);
        // Runner carpet leading from doorway straight onto prayer hall carpet
        mb.BoxBounds(matBordo, -16.20f, -14.70f, 0.022f, 0.042f, 55.60f, 58.05f, false);
        // Mihrab on north wall centered at (-15.45, 0, 69.55)
        mb.BoxBounds(matKirec, -16.65f, -14.25f, 0f, 3.80f, 69.38f, 69.75f, true);
        mb.BoxBounds(matCini, -16.10f, -14.80f, 0.15f, 2.95f, 69.32f, 69.42f, false);
        mb.BoxBounds(matPirinc, -16.45f, -14.45f, 3.78f, 3.98f, 69.32f, 69.72f, false);
        // Hanging oil lamps (4)
        var lampPositions = new Vector3[]
        {
            V(-18.0f, 4.2f, 60.5f),
            V(-12.8f, 4.2f, 60.5f),
            V(-18.0f, 4.2f, 66.2f),
            V(-12.8f, 4.2f, 66.2f)
        };
        foreach (var lp in lampPositions)
        {
            mb.Cyl(matPirinc, V(lp.x, (lp.y + 7.15f) * 0.5f, lp.z), 0.06f, 7.15f - lp.y);
            mb.Ball(matKandil, lp, V(0.44f, 0.36f, 0.44f));
            MakePointLight("Kandil Işığı", mosqueGo.transform, lp + V(0f, -0.25f, 0f), new Color(1f, 0.66f, 0.30f), 6.5f, 11f);
        }
        mb.Save(HarputDir + "Safak_Ulu Cami.asset");

        // Bilge İmam NPC (MosqueNPC)
        var imamGo = new GameObject("Bilge İmam");
        imamGo.transform.SetParent(mosqueGo.transform, false);
        imamGo.transform.position = V(-15.45f, 0.96f, 65.80f);
        imamGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        imamGo.transform.localScale = V(0.74f, 0.96f, 0.74f);

        var elderMf = g.elder.GetComponent<MeshFilter>();
        imamGo.AddComponent<MeshFilter>().sharedMesh = elderMf.sharedMesh;
        var imamMr = imamGo.AddComponent<MeshRenderer>();
        imamMr.sharedMaterials = new Material[] { matKiris, matDemir, matKeten, matKeten, matPirinc };

        var imamCol = imamGo.AddComponent<BoxCollider>();
        imamCol.center = Vector3.zero;
        imamCol.size = V(0.85f, 1.90f, 0.75f);

        // White beard
        MakeBoxChild("Ak sakal", imamGo.transform, V(0f, 0.59f, 0.37f), V(0.32f, 0.24f, 0.10f), matKeten, false);
        // Turban (Sarık)
        var turban = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        turban.name = "Sarık";
        turban.transform.SetParent(imamGo.transform, false);
        turban.transform.localPosition = V(0f, 0.88f, 0f);
        turban.transform.localScale = V(0.68f, 0.15f, 0.68f);
        turban.GetComponent<Renderer>().sharedMaterial = matKeten;
        Object.DestroyImmediate(turban.GetComponent<Collider>());

        var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cap.name = "Kavuk";
        cap.transform.SetParent(imamGo.transform, false);
        cap.transform.localPosition = V(0f, 0.94f, 0f);
        cap.transform.localScale = V(0.46f, 0.28f, 0.46f);
        cap.GetComponent<Renderer>().sharedMaterial = matYamac;
        Object.DestroyImmediate(cap.GetComponent<Collider>());

        var mosqueNpc = imamGo.AddComponent<MosqueNPC>();
        mosqueNpc.verses = MosqueNPC.DefaultVerses();
        g.imam = mosqueNpc;
        log.AppendLine("Ulu Cami & Bilge İmam OK @" + imamGo.transform.position);

        // 4. AudioManager with all 24 AudioClips wired
        var prevAudio = GameObject.Find("AudioManager");
        if (prevAudio != null) Object.DestroyImmediate(prevAudio);

        var amGo = new GameObject("AudioManager");
        var am = amGo.AddComponent<AudioManager>();
        am.musicVolume = 0.35f;
        am.ambienceVolume = 0.25f;
        am.sfxVolume = 0.85f;

        var missing = new List<string>();
        System.Func<string, AudioClip> loadClip = path =>
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) missing.Add(path);
            return clip;
        };

        am.dungeonMusic = loadClip(AudioDir + "ilkzindanmüziği.mp3");
        am.courtyardMusic = loadClip(AudioDir + "arkafonmüzik.mp3");
        am.bossMusic = loadClip(AudioDir + "bosfigth.mp3");
        am.windAmbience = loadClip(AudioDir + "avlurüüzgar sesi.mp3");
        am.swordSwing = loadClip(AudioDir + "normal kııç sesi.mp3");
        am.bossSword = loadClip(AudioDir + "bos kılıçsesi.mp3");
        am.blockSuccess = loadClip(AudioDir + "BLOKsesi.mp3");
        am.hitTaken = loadClip(AudioDir + "hitalmasesi.mp3");
        am.stoneKnockout = loadClip(AudioDir + "taslaadambayıltma sesi.mp3");
        am.torchLight = loadClip(AudioDir + "mesaleyakmasesi.mp3");
        am.torchExtinguish = loadClip(AudioDir + "atessönmesesi.mp3");
        am.buttonPress = loadClip(AudioDir + "butonbasmasesi.mp3");
        am.buttonWrong = loadClip(AudioDir + "yanlısbuttonsırarsı.mp3");
        am.keyPickup = loadClip(AudioDir + "anahtar alma sesi.mp3");
        am.mechanismOpen = loadClip(AudioDir + "kapıaçılmaanimasyonu.mp3");
        am.heavyBarsOpen = loadClip(AudioDir + "büyükapıses.mp3");
        am.grandGateOpen = loadClip(AudioDir + "büyükkapısesi1.mp3");
        am.walkLoop = loadClip(AudioDir + "yürümesesi.mp3");
        am.runLoop = loadClip(AudioDir + "kosmasesi.mp3");
        am.stoneThrowImpact = loadClip(AudioDir + "taşatmasesi.mp3");

        var gruntGuids = AssetDatabase.FindAssets("t:AudioClip", new string[] { "Assets/Audio/atacksesleri" });
        var grunts = new List<AudioClip>();
        foreach (var guid in gruntGuids)
        {
            var gp = AssetDatabase.GUIDToAssetPath(guid);
            var gc = AssetDatabase.LoadAssetAtPath<AudioClip>(gp);
            if (gc != null) grunts.Add(gc);
        }
        am.attackGrunts = grunts.OrderBy(c => c.name).ToArray();
        if (am.attackGrunts.Length != 4)
            return "ERROR: Expected 4 attack grunts in " + GruntDir + ", found " + am.attackGrunts.Length;
        if (missing.Count > 0)
            return "ERROR: Missing AudioClips: " + string.Join(", ", missing);

        log.AppendLine("AudioManager OK (20 direct + " + am.attackGrunts.Length + " grunts = 24 clips)");

        // 5. UI GraphicRaycaster & EventSystem for Pause Menu clicks
        var hud = g.GetComponent<HarputHud>();
        if (hud != null && hud.canvas != null && hud.canvas.GetComponent<GraphicRaycaster>() == null)
            hud.canvas.gameObject.AddComponent<GraphicRaycaster>();
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }
        log.AppendLine("UI EventSystem & GraphicRaycaster OK");

        // 6. ZindanGardiyani (corridor patrol guard distractible by [Q] stones)
        var prevDG = GameObject.Find("ZindanGardiyani");
        if (prevDG != null) Object.DestroyImmediate(prevDG);
        var dgGo = Object.Instantiate(g.patrol[0].gameObject);
        dgGo.name = "ZindanGardiyani";
        dgGo.transform.position = V(4.20f, 0.00f, 5.50f);
        dgGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        var oldAi = dgGo.GetComponent<GuardAI>();
        Transform dgWeapon = oldAi != null ? oldAi.weapon : null;
        Light dgWarning = oldAi != null ? oldAi.warning : null;
        if (oldAi != null) Object.DestroyImmediate(oldAi);
        var dgMr = dgGo.GetComponent<MeshRenderer>();
        if (dgMr != null)
            dgMr.sharedMaterials = new Material[] { matBazalt, matPirinc, M("DeriNobetci"), matBazalt, matCeviz, matKeten };
        var dgCalloutGo = new GameObject("Tepki");
        dgCalloutGo.transform.SetParent(dgGo.transform, false);
        dgCalloutGo.transform.localPosition = V(0f, 2.38f, 0f);
        var dgTmp = dgCalloutGo.AddComponent<TextMeshPro>();
        dgTmp.text = "Ne oldu orada?";
        dgTmp.fontSize = 3.2f;
        dgTmp.color = new Color(1f, 0.82f, 0.50f);
        dgTmp.alignment = TextAlignmentOptions.Center;
        dgTmp.rectTransform.sizeDelta = new Vector2(4f, 1f);
        dgCalloutGo.SetActive(false);

        var dgAi = dgGo.AddComponent<DungeonGuardAI>();
        dgAi.weapon = dgWeapon;
        dgAi.warning = dgWarning;
        dgAi.callout = dgTmp;
        dgAi.patrolStart = V(4.20f, 0f, 5.50f);
        dgAi.patrolEnd = V(2.60f, 0f, -13.50f);
        g.dungeonGuard = dgAi;
        log.AppendLine("ZindanGardiyani OK @" + dgGo.transform.position);

        // 7. Clear clutter blocking Mosque portico + CourtyardCat (CatAI)
        var hub1122 = GameObject.Find("Harput • 1122");
        if (hub1122 != null)
        {
            foreach (Transform ch in hub1122.transform)
            {
                if (ch.name == "Siper" && Vector3.Distance(ch.position, V(-15f, 1.1f, 56f)) < 1.0f)
                    ch.gameObject.SetActive(false);
                if (ch.name == "Fıçı" && Abs(ch.position.x - (-13.65f)) < 0.5f && ch.position.z > 55f && ch.position.z < 58f)
                    ch.gameObject.SetActive(false);
            }
        }

        var prevCat = GameObject.Find("CourtyardCat");
        if (prevCat != null) Object.DestroyImmediate(prevCat);
        var catGo = new GameObject("CourtyardCat");
        catGo.transform.position = V(-7.50f, 0.00f, 48.00f);

        var catBodyGo = new GameObject("Gövde");
        catBodyGo.transform.SetParent(catGo.transform, false);
        var cb = new MeshBatch(catBodyGo.transform, cube, cyl, sph);
        cb.Ball(matCeviz, V(0f, 0.24f, 0f), V(0.26f, 0.22f, 0.48f));
        cb.Ball(matKeten, V(0f, 0.24f, 0.17f), V(0.22f, 0.18f, 0.18f));
        // 4 legs + cream paws
        foreach (float lx in new float[] { -0.08f, 0.08f })
        {
            foreach (float lz in new float[] { -0.15f, 0.14f })
            {
                cb.Cyl(matCeviz, V(lx, 0.11f, lz), 0.065f, 0.22f);
                cb.Ball(matKeten, V(lx, 0.03f, lz + 0.015f), V(0.075f, 0.055f, 0.09f));
            }
        }
        cb.Save(HarputDir + "Safak_Kedi govde.asset");

        var catHeadGo = new GameObject("Kafa");
        catHeadGo.transform.SetParent(catGo.transform, false);
        catHeadGo.transform.localPosition = V(0f, 0.35f, 0.23f);
        var chb = new MeshBatch(catHeadGo.transform, cube, cyl, sph);
        chb.Ball(matCeviz, Vector3.zero, V(0.22f, 0.19f, 0.21f));
        chb.Ball(matKeten, V(0f, -0.035f, 0.09f), V(0.11f, 0.08f, 0.08f));
        chb.Ball(matBazalt, V(0f, -0.015f, 0.13f), V(0.035f, 0.028f, 0.025f));
        chb.Ball(matBazalt, V(-0.055f, 0.025f, 0.095f), V(0.032f, 0.032f, 0.02f));
        chb.Ball(matBazalt, V(0.055f, 0.025f, 0.095f), V(0.032f, 0.032f, 0.02f));
        chb.Box(matCeviz, V(-0.07f, 0.10f, 0f), V(0.06f, 0.08f, 0.045f), Quaternion.Euler(0f, 0f, 22f));
        chb.Box(matCeviz, V(0.07f, 0.10f, 0f), V(0.06f, 0.08f, 0.045f), Quaternion.Euler(0f, 0f, -22f));
        chb.Save(HarputDir + "Safak_Kedi kafa.asset");

        var catTailGo = new GameObject("Kuyruk");
        catTailGo.transform.SetParent(catGo.transform, false);
        catTailGo.transform.localPosition = V(0f, 0.29f, -0.22f);
        var ctb = new MeshBatch(catTailGo.transform, cube, cyl, sph);
        ctb.Cyl(matCeviz, V(0f, 0.10f, -0.05f), 0.05f, 0.22f);
        ctb.Cyl(matCeviz, V(0f, 0.27f, -0.10f), 0.045f, 0.20f);
        ctb.Ball(matKeten, V(0f, 0.37f, -0.12f), V(0.055f, 0.055f, 0.055f));
        ctb.Save(HarputDir + "Safak_Kedi kuyruk.asset");

        var catSrc = catGo.AddComponent<AudioSource>();
        catSrc.spatialBlend = 1.0f;
        catSrc.minDistance = 2.0f;
        catSrc.maxDistance = 22.0f;
        catSrc.playOnAwake = false;
        catSrc.loop = false;

        var meowGo = new GameObject("MiyavBalonu");
        meowGo.transform.SetParent(catGo.transform, false);
        meowGo.transform.localPosition = V(0f, 0.72f, 0f);
        var meowTmp = meowGo.AddComponent<TextMeshPro>();
        meowTmp.text = "Miyav!";
        meowTmp.fontSize = 2.8f;
        meowTmp.color = new Color(1f, 0.92f, 0.72f);
        meowTmp.alignment = TextAlignmentOptions.Center;
        meowTmp.rectTransform.sizeDelta = new Vector2(2.4f, 0.7f);
        meowGo.SetActive(false);

        var catAi = catGo.AddComponent<CatAI>();
        catAi.audioSource = catSrc;
        catAi.headPivot = catHeadGo.transform;
        catAi.tailPivot = catTailGo.transform;
        catAi.meowBubble = meowTmp;

        // Auto-assign meowClip if any matching audio exists in Assets/Audio
        foreach (var ag in AssetDatabase.FindAssets("t:AudioClip", new string[] { "Assets/Audio" }))
        {
            string ap = AssetDatabase.GUIDToAssetPath(ag);
            string low = Path.GetFileNameWithoutExtension(ap).ToLowerInvariant();
            if (low.Contains("kedi") || low.Contains("miyav") || low.Contains("meow"))
            {
                catAi.meowClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ap);
                break;
            }
        }
        log.AppendLine("CourtyardCat OK (meowClip=" + (catAi.meowClip ? catAi.meowClip.name : "none") + ")");

        EditorUtility.SetDirty(g);
        EditorUtility.SetDirty(g.puzzle);
        EditorUtility.SetDirty(mosqueNpc);
        EditorUtility.SetDirty(am);
        EditorUtility.SetDirty(dgAi);
        EditorUtility.SetDirty(catAi);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(g.gameObject.scene);
        EditorSceneManager.SaveScene(g.gameObject.scene);

        return "OK\n" + log.ToString();
    }

    static bool InBox(Vector3 p, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        return p.x >= x0 && p.x <= x1 && p.y >= y0 && p.y <= y1 && p.z >= z0 && p.z <= z1;
    }
}
