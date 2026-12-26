using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using Random = UnityEngine.Random;
public static class DawnBuild
{
    const string Dir="Assets/Harput/";
    static HarputEscape g;
    static Transform root;
    static Mesh cube,ball,cylinder;

    static Material dungeon, slate, yard, pale, metal, wood;

    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Quaternion Q(float x=0,float y=0,float z=0)=>Quaternion.Euler(x,y,z);
    static Transform Item(string name,Vector3 p,Transform parent=null)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent?parent:root,false);
        t.localPosition=p;
        return t;
    }
    static void Solid(Transform t,Vector3 center, Vector3 size)
    {
        var c=t.gameObject.AddComponent<BoxCollider>();c.center=center;c.size=size;
    }
    static Material M(string n)=>AssetDatabase.LoadAssetAtPath<Material>(Dir+n+".mat");
    static Light Glow(Transform t,Vector3 p,float intensity,float range,Color? color=null)
    {
        var l=Item("Işık",p,t).gameObject.AddComponent<Light>();
        l.type=LightType.Point;l.range=range;l.color=color??new Color(1,.53f,.21f);l.intensity=intensity;
        return l;
    }
    class Batch
    {
        public Transform t;
        List<Vector3> vs=new List<Vector3>(),ns=new List<Vector3>();
        List<Vector2> uvs=new List<Vector2>();
        Dictionary<Material,List<int>> faces=new Dictionary<Material,List<int>>();
        public Batch(string name, Vector3 p=default, Transform parent=null){t=Item(name,p,parent);}
        public void Add(Mesh m, Material mat,Vector3 p,Vector3 s,Quaternion q=default)
        {
            if(q==default)q=Quaternion.identity;
            if(m==ball)s*=.5f;
            if(m==cylinder)s=Vector3.Scale(s,V(.5f,1,.5f));
            int off=vs.Count;
            if(!faces.ContainsKey(mat))faces[mat]=new List<int>();
            foreach(int j in m.triangles)faces[mat].Add(off+j);
            var v=m.vertices;var n=m.normals;var uv=m.uv;
            for(int j=0;j<v.Length;j++)
            {
                var a=Vector3.Scale(s,v[j]);
                vs.Add(q*a+p);
                ns.Add(q*V(n[j].x/s.x,n[j].y/s.y,n[j].z/s.z).normalized);
                if(m==cube){
                    var b=a+s*.5f;
                    uvs.Add(new Vector2(Abs(n[j].x)>.5f?b.z:b.x,Abs(n[j].y)>.5f?b.z:b.y)/3.2f);
                }else uvs.Add(uv.Length>0?uv[j]:Vector2.zero);
            }
        }
        public void B(Material m,float x,float y,float z,float w,float h,float d,bool collider=false, Quaternion q=default)
        {
            Add(cube,m,V(x,y,z),V(w,h,d),q);
            if(collider)Solid(t,V(x,y,z),V(w,h,d));
        }
        public void C(Material m,float x,float y,float z,float d,float h,Quaternion q=default)=>Add(cylinder,m,V(x,y,z),V(d,h/2,d),q);
        public void S(Material m,float x,float y,float z,float w,float h,float d)=>Add(ball,m,V(x,y,z),V(w,h,d));
        public void Line(Material m,Vector3 a, Vector3 b,float w)
        {
            Add(cube,m,(a+b)/2,V(w,w,(b-a).magnitude+w*.25f),Quaternion.LookRotation((b-a).normalized, Vector3.right));
        }
        public Transform Done()
        {
            var mesh=new Mesh();mesh.name="Safak_"+t.name;
            if(vs.Count>65000)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vs);mesh.SetNormals(ns);mesh.SetUVs(0,uvs);
            mesh.subMeshCount=faces.Count;int sub=0;
            foreach(var f in faces) mesh.SetTriangles(f.Value,sub++);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,Dir+mesh.name+".asset");
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=faces.Keys.ToArray();
            return t;
        }
    }
    static void Arch(Batch b, float x,float z,float radius,float y, Material mat)
    {
        for(int i=0;i<15;i++)
        {
            float a=(i-7)*PI/15;
            b.B(mat,x+Sin(a)*radius,y+Cos(a)*radius,z,radius*.217f,i==7?.51f:.33f,.42f,false,Q(0,0,-a*Rad2Deg));
        }
        foreach(int s in new[]{-1,1}){
            float X=x+s*radius;
            b.B(mat,X,y/2,z,.33f,y,.42f);
            b.B(mat,X,y,z,.50f,.17f,.55f);
            b.B(mat,X,.15f,z,.48f,.3f,.52f);
        }
    }

    static void Dungeon()
    {
        const float x=3.4f;
        var b=new Batch("Geniş zindan");
        b.B(slate,x,-.25f,-2.5f,16,.5f,25,true);
        b.B(dungeon,x,4.75f,-2.5f,16,.5f,25,true);
        b.B(dungeon,x,2.25f,-14.75f,16,4.5f,.5f,true);
        // Grilles at x=-.2 and x=7. Mirrored cells span z=-13..-9.
        foreach(int s in new[]{-1,1}){
            float edge=x+s*3.6f,side=edge+s*.3f;
            b.B(dungeon,side,2.25f,-13.75f,.6f,4.5f,1.5f,true);
            b.B(dungeon,side,2.25f,-7.65f,.6f,4.5f,2.7f,true);
            b.B(dungeon,side,2.25f,-.75f,.6f,4.5f,3.1f,true);
            b.B(dungeon,side,3.89f,-4.3f,.6f,1.22f,4,true);
            b.B(dungeon,x+s*7.6f,2.25f,-4.3f,.8f,4.5f,5.2f,true);
            foreach(float z in new[]{-6.6f,-2f})
                b.B(dungeon,x+s*5.7f,2.25f,z,3,4.5f,.6f,true);
            b.B(dungeon,side,2.25f,6.35f,.6f,4.5f,6.3f,true);
            b.B(dungeon,side,3.78f,2,.6f,1.44f,2.4f,true);
            b.B(dungeon,side,3.89f,-11,.6f,1.22f,4,true);
            b.B(dungeon,x+s*7.6f,2.25f,-11,.8f,4.5f,5.2f,true);
            foreach(float z in new[]{-13.3f,-8.7f})
                b.B(dungeon,x+s*5.7f,2.25f,z,3,4.5f,.6f,true);
            var bars=new Batch(s==1?"Boş koğuş":"Hücre çerçevesi",V(side,0,-11));
            for(int i=-7;i<=7;i++)
                if(s==1||Abs(i)>=4)bars.B(metal,0,1.64f,i*.265f,.1f,3.28f,.082f);
            foreach(int j in new[]{-1,1}){
                float span=s==1?2:1.05f,mid=j*(2-span/2);
                foreach(float h in new[]{.18f,1.18f,3.1f})bars.B(metal,0,h,mid,.13f,.115f,span);
                Solid(bars.t,V(0,1.64f,mid),V(.13f,3.28f,span));
            }
            bars.Done();
            if(s==1)
            {
                g.elderGrille=Object.Instantiate(bars.t,root);
                g.elderGrille.name="İhtiyarın parmaklığı";
                g.elderGrille.localPosition=V(7.3f,0,-4.3f);
                g.prisonerGrille=Object.Instantiate(bars.t,root);
                g.prisonerGrille.name="Dostun parmaklığı";
                g.prisonerGrille.localPosition=V(-.5f,0,-4.3f);
            }
            foreach(float z in new[]{-13.33f,-8.67f,-6.6f,-2f,.39f,3.61f,8.6f}){
                b.B(yard,edge,2.25f,z,.51f,4.5f,.58f,true);
                b.B(pale,edge,.22f,z,.73f,.44f,.78f,true);
                b.B(pale,edge,4.22f,z,.76f,.56f,.8f);
                if(s==1)b.B(dungeon,x,4.36f,z,7.2f,.28f,.54f);
            }
            b.B(dungeon,x+s*2.45f,2.25f,9.75f,2.3f,4.5f,.5f,true);
            foreach(float z in new[]{-12.9f,-7.6f,-.72f,6.1f}){
                float xx=edge-s*.43f;
                b.B(metal,xx+s*.22f,1.74f,z,.48f,.11f,.1f);
                b.C(wood,xx,1.94f,z,.102f,.67f);b.C(metal,xx,2.23f,z,.16f,.24f);
                var flame=Object.Instantiate(g.torch.transform.Find("Meşale alevi"),root);
                flame.position=V(xx,2.43f,z);flame.localScale=Vector3.one*1.45f;flame.gameObject.SetActive(true);
                Glow(root,V(xx-s*.18f,2.53f,z),9,7);
            }
        }
        b.B(dungeon,x,3.83f,9.75f,2.6f,1.34f,.5f,true);
        Arch(b,x,9.27f,1.49f,2.05f,pale);
        b.B(dungeon,-.5f,1.53f,2,.6f,3.06f,2.4f,true);
        b.B(dungeon,10.85f,2.25f,2,.5f,4.5f,3.6f,true);
        foreach(float z in new[]{.5f,3.5f})b.B(dungeon,9.1f,2.25f,z,3,4.5f,.6f,true);
        b.Done();

        var door=new Batch("Paslı kilit",V(-.5f,1.64f,-11));
        for(int i=-3;i<=3;i++)door.B(metal,0,0,i*.265f,.1f,3.28f,.082f);
        foreach(float y in new[]{-1.46f,-.46f,1.46f})door.B(metal,0,y,0,.13f,.115f,1.9f);
        door.B(wood,0,-.22f,0,.18f,.46f,.43f);
        door.B(M("Pirinç"),-.1f,-.22f,0,.06f,.33f,.29f);
        door.B(metal,-.137f,-.22f,0,.025f,.14f,.054f);
        Solid(door.t,Vector3.zero,V(.14f,3.28f,1.9f));g.cellDoor=door.Done();
        var pile=new Batch("Taş yığını",V(-1.73f,0,-12.44f));
        for(int j=-1;j<=1;j++)
            pile.B(dungeon,j*.38f,.25f,0,.48f,.5f,.69f,false,Q(0,12*j,j*6));
        pile.B(pale,0,.64f,0,.92f,.29f,.54f,false,Q(0,-11,0));
        Solid(pile.t,V(0,.38f,0),V(1.15f,.76f,.6f));pile.Done();
        var pin=new Batch("Paslı demir çubuk",V(-1.73f,1.1f,-12.44f));
        pin.B(wood,0,0,0,.063f,.79f,.063f,false,Q(0,0,-37));
        pin.B(M("Anahtar"),-.027f,0,0,.019f,.78f,.068f,false,Q(0,0,-37));
        pin.B(M("Anahtar"),.147f,.35f,0,.247f,.073f,.08f,false,Q(0,0,16));
        pin.B(metal,-.2f,-.258f,0,.09f,.19f,.085f,false,Q(0,0,-37));
        g.lockPin=pin.Done();Glow(g.lockPin,V(0,.08f,.16f),2,2.5f);
        Glow(root,V(-1.62f,2.25f,-11),6,5);
        foreach(float x1 in new[]{-1.5f,8.1f})Glow(root,V(x1,2.15f,-4.85f),5,5);
    }
    public static string Build()
    {
        g=Object.FindAnyObjectByType<HarputEscape>();
        if(Application.isPlaying||g.cellDoor)return "busy";
        cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        cylinder=Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        ball=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        dungeon=M("Bazalt");slate=M("Döşeme");yard=M("Avlu");pale=M("Sur");metal=M("Demir");wood=M("Ceviz");
        var old=GameObject.Find("Taş koridor").transform;
        foreach(Transform t in old.parent)
            if(t==old || t.name=="Açık hücre" || t==g.prisonerGrille || ((t.name=="Işık"||t.name.StartsWith("Meşale alevi")) && t.position.z<10))
                t.gameObject.SetActive(false);
        root=new GameObject("Şafak • Zindan").transform;
        Dungeon();
        root.localScale=V(1.4f,1,1.4f);
        root.position=V(-1.36f,0,-3.9f);
        g.player.transform.position=root.TransformPoint(V(-2.98f,.04f,-11));
        g.player.transform.rotation=Q(0,110);
        g.prisoner.name="Dost mahkûm";
        g.prisoner.transform.position=root.TransformPoint(V(-1.34f,.925f,-4.3f));
        g.prisoner.transform.rotation=Q(0,90);
        g.elder=Object.Instantiate(g.prisoner,g.prisoner.transform.parent);
        g.elder.name="İhtiyar mahkûm";
        g.elder.transform.position=root.TransformPoint(V(8.14f,.925f,-4.3f));
        g.elder.transform.rotation=Q(0,-90);
        var er=g.elder.GetComponent<Renderer>();
        er.sharedMaterials=er.sharedMaterials.Select(m=>m.name=="Çini"?M("Keten"):m).ToArray();
        var beard=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(beard.GetComponent<Collider>());
        beard.name="Ak sakal";beard.transform.SetParent(g.elder.transform,false);
        beard.transform.localPosition=V(0,.59f,.37f);beard.transform.localScale=V(.32f,.23f,.09f);
        beard.GetComponent<Renderer>().sharedMaterial=M("Keten");
        g.wall.position=root.TransformPoint(V(7.3f,1.46f,2));
        g.wall.localScale=V(1.4f,1.048f,1.274f);
        g.dungeonBars.localScale=V(1.4f,1,1);
        g.keys[0].position=root.TransformPoint(V(9,1.37f,2));
        GameObject.Find("Anahtar kaidesi 1").transform.position=root.TransformPoint(V(9,0,2));
        EditorUtility.SetDirty(g);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(g.gameObject.scene);
        AssetDatabase.SaveAssets();
        return "ready";
    }
}
