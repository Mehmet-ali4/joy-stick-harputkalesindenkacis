using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;
using static UnityEngine.Mathf;

public static class HarputFinish
{
    const string D="Assets/Harput/1122/";
    static HarputEscape g;
    static Material NewMat(string n,string hex,float smooth=.18f,float metal=0)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ColorUtility.TryParseHtmlString("#"+hex,out var c);
        m.color=c;m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metal);
        m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ImportedCharacters/Textures/Doku.png");
        AssetDatabase.CreateAsset(m,D+n+".mat");
        return m;
    }

    static Mesh Relief(int id)
    {
        var v=new List<Vector3>();var tris=new List<int>();
        void Tri(Vector3 a,Vector3 b,Vector3 c){
            int j=v.Count;v.Add(a);v.Add(b);v.Add(c);tris.Add(j);tris.Add(j+1);tris.Add(j+2);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            Tri(a,b,c);Tri(a,c,d);
        }
        void Tile(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            Vector3[] points={a,b,c,d};
            if(Vector3.Cross(b-a,c-a).z>0) System.Array.Reverse(points);
            Vector3 z=Vector3.forward*.033f;
            for(int j=0;j<4;j++){
                Vector3 x=points[j],y=points[(j+1)%4];
                Quad(x,y,y-z,x-z);
            }
            Quad(points[0]-z,points[1]-z,points[2]-z,points[3]-z);
        }
        void Rect(float x,float y,float w,float h)=>Tile(new(x-w,y-h),new(x-w,y+h),new(x+w,y+h),new(x+w,y-h));
        if(id==0){
            Vector2 Outer(float t)=>new Vector2(.153f*Cos(t)-.012f,.153f*Sin(t));
            for(int j=0;j<30;j++){
                float t=PI*.5f+j*PI/30,u=t+PI/30;
                Vector2 P(float angle)=>new Vector2(.092f+.17f*Cos(angle),.153f*Sin(angle));
                // Taper the inside curve into the two horns.
                Vector2 O(float angle)=>Outer(angle)+Vector2.right*.104f*(1-Abs(Cos(angle)));
                Tile(O(t),O(u),P(u),P(t));
            }
        }
        else if(id==1){
            Rect(0,.045f,.027f,.107f);
            Tile(new(-.027f,.152f),new(0,.194f),new(.001f,.194f),new(.027f,.152f));
            Rect(0,-.077f,.105f,.015f);Rect(0,-.13f,.014f,.038f);Rect(0,-.177f,.027f,.015f);
        }
        else if(id==2){
            Rect(0,.044f,.11f,.052f);Rect(0,.108f,.137f,.018f);
            for(int j=-1;j<2;j++)Rect(j*.11f,.151f,.027f,.025f);
            for(int j=-1;j<=1;j+=2)Tile(new(.036f*j,-.15f),new(.036f*j,-.008f),new(.11f*j,-.008f),new(.13f*j,-.15f));
        }
        else {
            for(int j=-1;j<=1;j+=2){
                Tile(new(0,.16f),new(.15f*j,.111f),new(.12f*j,-.047f),new(0,-.181f));
            }
        }
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
        AssetDatabase.CreateAsset(mesh,D+"Relief"+id+".asset");return mesh;
    }
    static Transform Cube(Transform t,string n,Vector3 p, Vector3 size,Material mat)
    {
        var a=GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(a.GetComponent<Collider>());
        a.name=n;a.transform.SetParent(t,false);a.transform.localPosition=p;a.transform.localScale=size;
        a.GetComponent<Renderer>().sharedMaterial=mat;return a.transform;
    }
    static void Puzzle()
    {
        var manager=g.puzzle;
        var hud=g.GetComponent<HarputHud>();
        hud.inscriptions=new Transform[0];hud.inscriptionText=new string[0];
        var bronze=NewMat("Patina","E7AE56",.47f,.46f);
        bronze.EnableKeyword("_EMISSION");bronze.SetColor("_EmissionColor",new Color(.08f,.034f,.003f));
        var stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/Harput/Kireçtaşı.mat");
        var dark=NewMat("Koyu taş","484245");
        manager.plates=new Transform[4];manager.reliefs=new Renderer[4];
        for(int i=0;i<4;i++){
            var l=manager.buttons[i];var root=l.transform.parent;
            l.transform.localPosition=new Vector3(0,.11f,-.33f);l.color=new Color(1,.61f,.19f);l.range=1.45f;l.intensity=.48f;
            var face=root;
            float z=.04f;
            root.Find("Oyma").gameObject.SetActive(false);
            var slab=root.Find("Taş");
            if(i==2){
                var niche=root.Find("Oyuk Çerçeve");niche.localScale=new Vector3(.23f,.30f,.48f);niche.localPosition=new Vector3(0,0,.158f);
                face=manager.secretDoorHinge;
                face.localPosition=new Vector3(-.22f,0,.056f);
                var door=face.Find("Kapak Taşı");
                door.localScale=new Vector3(.448f,.412f,.054f);door.localPosition=new Vector3(.22f,0,0);
                face.Find("Kapak Oyma").gameObject.SetActive(false);
                g.keys[1].localScale*=.46f;
                g.keys[1].position=root.TransformPoint(new Vector3(0,0,.136f));
                manager.nicheLight.transform.localPosition=new Vector3(0,.102f,.09f);
                z=-.061f;
            }else{
                slab.localPosition=new Vector3(0,0,.188f);slab.localScale=new Vector3(.6f,.6f,.2f);slab.GetComponent<Renderer>().sharedMaterial=stone;
            }
            for(int j=-1;j<=1;j+=2){
                Cube(root,"Silme",new Vector3(.268f*j,0,.106f),new Vector3(.064f,.60f,.166f),stone);
                Cube(root,"Silme",new Vector3(0,.268f*j,.106f),new Vector3(.473f,.064f,.166f),stone);
                Cube(root,"Kakma",new Vector3(.264f*j,0,.02f),new Vector3(.012f,.54f,.012f),bronze);
                Cube(root,"Kakma",new Vector3(0,.264f*j,.02f),new Vector3(.532f,.012f,.012f),bronze);
            }
            var plate=manager.plates[i]=Cube(face,"Basma taşı",new Vector3(i==2?.22f:0,0,z),new Vector3(.443f,.443f,.062f),dark);
            var symbol=new GameObject("Kabartma "+BarrelPuzzleManager.Names[i],typeof(MeshFilter),typeof(MeshRenderer));
            symbol.transform.SetParent(plate,false);
            symbol.transform.localPosition=new Vector3(0,0,-.51f);
            symbol.transform.localScale=new Vector3(1/.443f,1/.443f,1/.062f);
            symbol.GetComponent<MeshFilter>().sharedMesh=Relief(i);
            manager.reliefs[i]=symbol.GetComponent<Renderer>();
            manager.reliefs[i].sharedMaterial=bronze;
        }
    }
    static void Clothes()
    {
        var linen=NewMat("Ham keten","C7A477");
        var aged=NewMat("Kaba keten","946A45");
        var pants=NewMat("Yün","513D31");
        var leather=NewMat("Çarık","43291C",.22f);
        var braid=NewMat("Kuşak","876038");
        var grey=NewMat("Kır sakal","BDB1A0");
        var brown=NewMat("Sakal","422C20");
        var rig=g.player.GetComponent<HarputActor>().rig;
        var body=rig.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name=="Body");
        var bones=body.bones;
        int Bone(string name)=>System.Array.FindIndex(bones,t=>t.name=="mixamorig:"+name);
        var v=new List<Vector3>();var wt=new List<BoneWeight>();var uv=new List<Vector2>();
        var tris=Enumerable.Range(0,5).Select(i=>new List<int>()).ToArray();
        const int N=16;
        void Ring(int m,Vector3 center,float w,float d,string b,bool start=false,string blend=null,float f=0,int arm=0,bool rough=false)
        {
            int index=v.Count;
            for(int i=0;i<=N;i++){
                float angle=i*PI*2/N;
                float fold=1+.034f*Cos(5*angle);
                float cx=w*Cos(angle)*fold,cz=d*Sin(angle)*fold;
                var xyz=center+(arm==0?new Vector3(cx,rough?.018f*Cos(7*angle):0,cz):new Vector3(0,-arm*cx,cz));
                v.Add(xyz);
                wt.Add(new BoneWeight{boneIndex0=Bone(b),weight0=1-f,boneIndex1=blend==null?0:Bone(blend),weight1=f});
                uv.Add(new Vector2(2f*i/N,(arm==0?xyz.y:xyz.x)*2.5f));
                if(start||i==0)continue;
                int j=index+i;
                tris[m].AddRange(new[]{j-N-2,j-1,j,j-N-2,j,j-N-1});
            }
        }
        void Waist(int m,float y,float w,float d,string bone,bool first=false,bool torn=false)=>Ring(m,new Vector3(0,y,0),w,d,bone,first,null,0,0,torn);
        Waist(0,.81f,.234f,.166f,"Hips",true,true);Waist(0,.87f,.222f,.161f,"Hips");
        Waist(0,.976f,.18f,.136f,"Hips");Waist(0,1.04f,.19f,.14f,"Hips");
        Waist(0,1.12f,.194f,.153f,"Spine");Waist(0,1.24f,.208f,.158f,"Spine1");
        Waist(0,1.38f,.222f,.15f,"Spine2");Waist(0,1.455f,.21f,.12f,"Spine2");
        Waist(0,1.495f,.087f,.084f,"Neck");Waist(0,1.51f,.072f,.072f,"Neck");
        Waist(2,.969f,.192f,.144f,"Hips",true);Waist(2,1.028f,.196f,.148f,"Hips");
        Waist(3,.985f,.198f,.149f,"Hips",true);Waist(3,.997f,.199f,.15f,"Hips");
        foreach(int s in new[]{1,-1}){
            string side=s>0?"Right":"Left";
            string upper=side+"Arm",lower=side+"ForeArm",thigh=side+"UpLeg",shin=side+"Leg",foot=side+"Foot";
            void Arm(float x,float r,string bone,bool first=false,string other=null,float mix=0,int m=0)
                =>Ring(m,new Vector3(x*s,1.43f,-.06f),r,r*.95f,bone,first,other,mix,s);
            Arm(.116f,.075f,"Spine2",true);
            Arm(.19f,.106f,upper,false,"Spine2",.32f);
            Arm(.26f,.095f,upper);Arm(.388f,.082f,upper);
            Arm(.45f,.077f,upper,false,lower,.5f);
            Arm(.505f,.079f,lower);Arm(.636f,.062f,lower);Arm(.69f,.039f,lower);
            Arm(.652f,.061f,lower,true,null,0,3);Arm(.689f,.048f,lower,false,null,0,3);
            void Leg(int m,float y,float z,float w,float d,string bone,bool first=false,string other=null,float mix=0)
                =>Ring(m,new Vector3(s*.094f,y,z),w,d,bone,first,other,mix);
            Leg(1,.21f,0,.061f,.073f,shin,true);
            Leg(1,.35f,0,.084f,.091f,shin);Leg(1,.46f,.01f,.078f,.08f,shin);
            Leg(1,.52f,.01f,.079f,.086f,shin,false,thigh,.5f);
            Leg(1,.60f,.005f,.084f,.095f,thigh);Leg(1,.78f,.003f,.106f,.119f,thigh);
            Leg(1,.938f,0,.114f,.136f,thigh,false,"Hips",.6f);
            Leg(2,0,.044f,.005f,.015f,foot,true);
            Leg(2,.012f,.048f,.074f,.147f,foot);Leg(2,.043f,.05f,.075f,.144f,foot);
            Leg(2,.079f,.038f,.072f,.132f,foot);Leg(2,.121f,-.012f,.061f,.079f,foot);
            Leg(2,.175f,-.013f,.069f,.076f,shin);
            Leg(2,.28f,0,.085f,.098f,shin);Leg(2,.295f,0,.093f,.103f,shin);
            Leg(2,.327f,0,.089f,.101f,shin);
            Leg(3,.241f,0,.088f,.097f,shin,true);Leg(3,.259f,0,.089f,.098f,shin);
        }
        Ring(4,new Vector3(0,1.464f,.084f),.012f,.012f,"Head",true);
        Ring(4,new Vector3(0,1.535f,.078f),.066f,.046f,"Head");
        Ring(4,new Vector3(0,1.577f,.064f),.079f,.058f,"Head");
        Ring(4,new Vector3(0,1.602f,.057f),.073f,.044f,"Head");
        var garment=new Mesh{name="Keten kaftan"};
        garment.SetVertices(v);garment.SetUVs(0,uv);garment.boneWeights=wt.ToArray();garment.bindposes=body.sharedMesh.bindposes;
        garment.subMeshCount=5;
        for(int i=0;i<5;i++)garment.SetTriangles(tris[i],i);
        garment.RecalculateNormals();garment.RecalculateBounds();
        AssetDatabase.CreateAsset(garment,D+"Kaftan.asset");
        var skin=Object.Instantiate(body.sharedMesh);
        var sv=skin.vertices;var st=skin.triangles;var keep=new List<int>();
        bool Exposed(int j)=>sv[j].y>1.455f||Abs(sv[j].x)>.664f;
        for(int i=0;i<st.Length;i+=3)
            if(Exposed(st[i])||Exposed(st[i+1])||Exposed(st[i+2]))keep.AddRange(new[]{st[i],st[i+1],st[i+2]});
        skin.triangles=keep.ToArray();
        AssetDatabase.CreateAsset(skin,D+"Yüz ve eller.asset");
        var skinMat=body.sharedMaterial;skinMat.color=new Color(1,.91f,.83f);skinMat.SetFloat("_Smoothness",.18f);
        skinMat.SetFloat("_Metallic",0);EditorUtility.SetDirty(skinMat);
        void Fit(Animator a,int variant){
            foreach(var r in a.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                if(r.name=="Body")r.sharedMesh=skin;
                if(r.name=="Bottoms"||r.name=="Shoes")Object.DestroyImmediate(r.gameObject);
                else if(r.name=="Tops"){
                    var source=a.GetComponentsInChildren<SkinnedMeshRenderer>().First(x=>x.name=="Body");
                    r.bones=source.bones;r.rootBone=source.rootBone;
                    r.sharedMesh=garment;r.localBounds=garment.bounds;
                    r.sharedMaterials=new[]{variant==1?aged:linen,pants,leather,braid,variant==2?grey:brown};
                    r.name="Keten tunik ve çarık";
                }else if(variant==2&&r.name=="Hair")r.sharedMaterial=grey;
            }
        }
        for(int i=1;i<=2;i++){
            var p=i==1?g.prisoner:g.elder;
            foreach(var r in p.GetComponentsInChildren<MeshRenderer>())r.enabled=false;
            var a=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ImportedCharacters/Models/Remy_Model.fbx"),p.transform,false).GetComponent<Animator>();
            a.transform.localPosition=new Vector3(0,-.963f,0);
            a.transform.localRotation=Quaternion.identity;
            a.transform.localScale=new Vector3(1/.7f,1/.93f,1/.7f)*(i==1?1.025f:.995f);
            a.applyRootMotion=false;a.runtimeAnimatorController=rig.runtimeAnimatorController;
            Fit(a,i);
        }
        Fit(rig,0);
        foreach(var actor in Object.FindObjectsByType<HarputActor>(FindObjectsSortMode.None)){
            actor.rig.applyRootMotion=false;
            actor.handWeapon.localPosition=new Vector3(.002f,.083f,.023f);
            actor.handWeapon.localRotation=Quaternion.Euler(-8,0,90);
        }
    }
    static void Lighting()
    {
        var volume=Object.FindAnyObjectByType<Volume>();
        volume.isGlobal=true;volume.weight=1;volume.enabled=true;
        var profile=volume.sharedProfile;
        T Effect<T>() where T:VolumeComponent{
            if(!profile.TryGet<T>(out var effect))effect=profile.Add<T>();
            effect.active=true;EditorUtility.SetDirty(effect);return effect;
        }
        var tone=Effect<Tonemapping>();tone.mode.Override(TonemappingMode.ACES);
        var grade=Effect<ColorAdjustments>();grade.contrast.Override(13);grade.saturation.Override(8);grade.postExposure.Override(.1f);
        var bloom=Effect<Bloom>();bloom.threshold.Override(1.05f);bloom.intensity.Override(.28f);bloom.scatter.Override(.65f);bloom.highQualityFiltering.Override(false);
        var vig=Effect<Vignette>();vig.intensity.Override(.24f);vig.smoothness.Override(.4f);
        Effect<MotionBlur>().active=false;
        EditorUtility.SetDirty(profile);
        g.view.GetUniversalAdditionalCameraData().renderPostProcessing=true;g.view.allowHDR=true;
        g.GetComponent<HarputHud>().canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        g.moon.color=new Color(1,.714f,.424f);g.moon.shadows=LightShadows.Soft;
        g.moon.shadowNormalBias=.34f;g.moon.shadowBias=.055f;g.moon.shadowStrength=.75f;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.55f,.45f,.56f);
        RenderSettings.ambientEquatorColor=new Color(.45f,.32f,.235f);
        RenderSettings.ambientGroundColor=new Color(.225f,.244f,.29f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogDensity=.009f;RenderSettings.fogColor=new Color(.56f,.395f,.36f);
        foreach(var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
            if(l.type!=LightType.Point)continue;
            l.shadows=LightShadows.None;
            if(l.name.Contains("Torch")||l.name.Contains("Meşale"))l.color=new Color(1,.48f,.165f);
        }
        foreach(var id in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset",new[]{"Assets/Settings"})){
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(id));
            pipeline.renderScale=1;pipeline.shadowDistance=36;
            var so=new SerializedObject(pipeline);
            so.FindProperty("m_SoftShadowsSupported").boolValue=true;
            so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(pipeline);
        }
        var textures=new HashSet<string>();
        foreach(var id in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Harput","Assets/ImportedCharacters/Materials","Assets/Materials"})){
            var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id));
            if(!m||!m.HasProperty("_Smoothness")||m.shader.name!="Universal Render Pipeline/Lit")continue;
            string n=m.name;
            bool wet=n=="Kan"||n=="KanGolu"||n=="Su"||n=="SelaleSu"||n=="HavuzSu";
            bool metal=n=="Paladin_MAT"||n=="Boss_MAT"||n=="Zırh"||n=="Çelik"||n.Contains("Blade")||n.Contains("SwordSteel")||n=="Demir";
            if(wet||metal){
                m.SetFloat("_Smoothness",wet?.79f:.69f);m.SetFloat("_Metallic",wet?.06f:.62f);
            }
            else if(!n.Contains("Patina")&&!n.Contains("Sword")&&n!="Pirinç")m.SetFloat("_Smoothness",Min(.235f,m.GetFloat("_Smoothness")));
            if(m.GetTexture("_BumpMap")){
                m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",metal?.92f:1.14f);
            }
            foreach(var prop in new[]{"_BaseMap","_BumpMap"}){
                var tex=m.GetTexture(prop);if(tex)textures.Add(AssetDatabase.GetAssetPath(tex));
            }
            EditorUtility.SetDirty(m);
        }
        foreach(var p in textures){
            var i=AssetImporter.GetAtPath(p) as TextureImporter;
            if(i==null||i.filterMode==FilterMode.Trilinear&&i.anisoLevel==8&&i.mipmapEnabled)continue;
            i.filterMode=FilterMode.Trilinear;i.anisoLevel=8;i.mipmapEnabled=true;i.SaveAndReimport();
        }
    }
    public static string Apply(){
        g=Object.FindAnyObjectByType<HarputEscape>();
        if(!AssetDatabase.IsValidFolder("Assets/Harput/1122"))AssetDatabase.CreateFolder("Assets/Harput","1122");
        if(!g.player.GetComponentInChildren<Animator>().transform.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r=>r.name=="Keten tunik ve çarık")) Clothes();
        if(g.puzzle.plates==null||g.puzzle.plates.Length!=4||!g.puzzle.plates[3])Puzzle();
        Lighting();
        EditorSceneManager.MarkSceneDirty(g.gameObject.scene);
        AssetDatabase.SaveAssets();
        return "Saved="+EditorSceneManager.SaveScene(g.gameObject.scene);
    }
}
