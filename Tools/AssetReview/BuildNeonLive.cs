using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Profile;
using Rimshot;
public static class BuildNeonLive
{
 const string Dir="Assets/_RIMSHOT/Art/NeonLive/";
 const string Scene="Assets/_RIMSHOT/Scenes/NeonLive.unity";
 static Transform root;static readonly Dictionary<string,List<CombineInstance>> batches=new();
 static readonly Dictionary<string,Material> materials=new();static readonly List<Mesh> scratch=new();
 static T Save<T>(T value,string name) where T:UnityEngine.Object
 {
  string path=Dir+name;var old=AssetDatabase.LoadAssetAtPath<T>(path);
  if(old!=null){EditorUtility.CopySerialized(value,old);UnityEngine.Object.DestroyImmediate(value);return old;}
  AssetDatabase.CreateAsset(value,path);return value;
 }
 static Material Mat(string name,Color color,float metallic=0,Texture texture=null)
 {
  var m=new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));m.name=name;
  m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",metallic>0?.38f:.16f);m.SetFloat("_Metallic",metallic);
  if(texture!=null)m.SetTexture("_BaseMap",texture);m.enableInstancing=true;
  return Save(m,name+".mat");
 }
 static void Part(string key,PrimitiveType type,Vector3 position,Vector3 scale,Quaternion rotation,Color? tint=null)
 {
  var temp=GameObject.CreatePrimitive(type);var mesh=temp.GetComponent<MeshFilter>().sharedMesh;
  // Vertex colors allow the existing music-reactive stage shader to retain each accent's palette.
  var clone=UnityEngine.Object.Instantiate(mesh);clone.colors=Enumerable.Repeat(tint??Color.white,clone.vertexCount).ToArray();scratch.Add(clone);
  Add(key,clone,Matrix4x4.TRS(position,rotation,scale));UnityEngine.Object.DestroyImmediate(temp);
 }
 static void Box(string key,Vector3 p,Vector3 s,Color? tint=null)=>Part(key,PrimitiveType.Cube,p,s,Quaternion.identity,tint);
 static void Add(string key,Mesh mesh,Matrix4x4 matrix){if(!batches.TryGetValue(key,out var list))batches[key]=list=new();list.Add(new CombineInstance{mesh=mesh,transform=matrix});}
 static void Rod(Vector3 a,Vector3 b,float radius,string key="Metal",Color? tint=null)
 {var d=b-a;Part(key,PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(radius,d.magnitude*.5f,radius),Quaternion.FromToRotation(Vector3.up,d),tint);}
 static MeshRenderer Finish(string key)
 {
  var mesh=new Mesh{name="Neon "+key,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(batches[key].ToArray(),true,true);mesh.RecalculateBounds();mesh=Save(mesh,key+".asset");
  var go=new GameObject("Neon "+key);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=materials[key];renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;return renderer;
 }
 static void Label(string text,Vector3 pos,float size,Color color)
 {var go=new GameObject("Sign "+text);go.transform.SetParent(root,false);go.transform.position=pos;go.transform.rotation=Quaternion.identity;var label=go.AddComponent<TextMesh>();label.text=text;label.font=StageMenuPanels.MenuFont;label.fontSize=64;label.characterSize=size;label.anchor=TextAnchor.MiddleCenter;label.color=color;go.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;}
    public static void ConfigureCrowdMesh(Mesh mesh)
    {
        if (mesh.vertexCount != 126 * 150) throw new Exception("Unexpected live crowd topology");
        var motion = new List<Vector4>(mesh.vertexCount);
        var shoulders = new List<Vector3>(mesh.vertexCount);
        var positions = new List<Vector3>();
        foreach (int side in new[] {-1, 1}) for (int row=0;row<3;row++) for(int j=0;j<12;j++)
            positions.Add(new Vector3(side*(5.4f+row*.95f),.12f+row*.8f,5.7f+j*.97f));
        for(int row=0;row<3;row++) for(int j=0;j<12;j++) positions.Add(new Vector3(-5.25f+j*.95f,.12f+row*.8f,20+row*1.25f));
        for(int j=0;j<18;j++) positions.Add(new Vector3(-5.8f+j*.68f,2.27f,-5.6f));
        for(int person=0;person<126;person++)
        {
            float h=.94f+(person%5)*.035f;
            for(int vertex=0;vertex<150;vertex++)
            {
                // Body24, head6, legs48, arms48, visor24. Shared phase keeps the avatar rigid.
                int hand = vertex >= 78 && vertex < 102 ? -1 : vertex >= 102 && vertex < 126 ? 1 : 0;
                motion.Add(new Vector4(Mathf.Repeat(person*2.399963f,6.283185f), .92f+(person%7)*.025f, hand, 1));
                shoulders.Add(positions[person]+new Vector3(hand*.20f,h*1.015f,0));
            }
        }
        mesh.SetUVs(0,motion);mesh.SetUVs(1,shoulders);
        mesh.RecalculateBounds();var bounds=mesh.bounds;bounds.Expand(new Vector3(.7f,1.4f,.4f));mesh.bounds=bounds;
        EditorUtility.SetDirty(mesh);
    }

 public static object Run()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first");
  System.IO.Directory.CreateDirectory(Dir);AssetDatabase.Refresh();
  if(!System.IO.File.Exists(Scene))AssetDatabase.CopyAsset("Assets/_RIMSHOT/Scenes/NeonPulsePlus.unity",Scene);
  EditorSceneManager.OpenScene(Scene);
  var previous=GameObject.Find("NEON PULSE+ Venue");if(previous)UnityEngine.Object.DestroyImmediate(previous);
  previous=GameObject.Find("NEON LIVE Venue");if(previous)UnityEngine.Object.DestroyImmediate(previous);
  root=new GameObject("NEON LIVE Venue").transform;batches.Clear();materials.Clear();scratch.Clear();
  var show=UnityEngine.Object.FindFirstObjectByType<StadiumShow>();
  var originalCrowd=GameObject.Find("Audience Blocks").GetComponent<Renderer>().sharedMaterial;
  materials["Structure"]=Mat("Structure",new Color(.065f,.09f,.14f),.2f);
  materials["Deck"]=Mat("Deck",new Color(.07f,.09f,.14f),.1f);
  materials["Neon"]=Save(new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/_RIMSHOT/Art/NeonPulse/Neon Core.shader")){name="Neon Core"},"Neon Core.mat");
  materials["Halo"]=Save(new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/_RIMSHOT/Art/NeonPulse/Neon Halo.shader")){name="Neon Halo"},"Neon Halo.mat");
  materials["Dim"]=Save(new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/_RIMSHOT/Art/NeonPulse/Neon Core.shader")){name="Dim Grid"},"Dim Grid.mat");
  materials["Audience"]=Save(new Material(originalCrowd){name="Invisible Audience Compatibility"},"Audience.mat");
  Color cyan=new Color(.12f,.85f,1f),pink=new Color(1,.12f,.54f),violet=new Color(.43f,.25f,1);
  void Tube(Vector3 a,Vector3 b,float w,Color c,bool halo=true){Rod(a,b,w,"Neon",c);if(halo)Rod(a,b,w*2.8f,"Halo",c*.5f);}
  // Fixed stable platform, no moving floor or forced camera motion.
  Box("Structure",new Vector3(0,-.14f,.2f),new Vector3(4.9f,.28f,4.5f));
  Box("Deck",new Vector3(0,.007f,.2f),new Vector3(4.72f,.014f,4.32f));
  foreach(int side in new[]{-1,1}){
   var c=side<0?cyan:pink;
   Tube(new Vector3(side*2.43f,.025f,-2.03f),new Vector3(side*2.43f,.025f,2.44f),.025f,c);
   Tube(new Vector3(side*.12f,.025f,2.44f),new Vector3(side*2.43f,.025f,2.44f),.025f,c);
   Tube(new Vector3(side*.12f,.025f,-2.03f),new Vector3(side*2.43f,.025f,-2.03f),.025f,c);
  }
  // Dark suspended runway and a subtle grid below the eye line, opening into a black virtual void.
  Box("Structure",new Vector3(0,-.37f,17),new Vector3(7,.15f,29));
  for(int i=0;i<18;i++)Box("Dim",new Vector3(0,-.286f,3+i*1.7f),new Vector3(6.9f,.008f,.018f),new Color(.025f,.085f,.13f));
  for(int i=-3;i<=3;i++)Box("Dim",new Vector3(i,-.283f,17),new Vector3(.016f,.008f,29),new Color(.025f,.085f,.13f));
  // Perspective portal rhythm. All bright rails remain outside the central reading area.
  for(int k=0;k<7;k++){
   float z=6+k*k*1.25f+k*2f;float w=4.2f+k*.12f;float y=5.3f+k*.06f;
   var points=new[]{new Vector3(-w,-.2f,z),new Vector3(-w,3.7f,z),new Vector3(-2.3f,y,z),new Vector3(2.3f,y,z),new Vector3(w,3.7f,z),new Vector3(w,-.2f,z)};
   for(int j=0;j<points.Length-1;j++){
    var c=j<2?cyan:j>2?pink:violet;c*=Mathf.Lerp(1,.32f,k/6f);
    Tube(points[j],points[j+1],k==0?.04f:.033f,c);
    var a=points[j]+Vector3.forward*.15f;var b=points[j+1]+Vector3.forward*.15f;
    Rod(a,b,.11f,"Structure");
   }
  }
  // Side pylons and ascending equalizer steps give nearby parallax without blocking the kit.
  foreach(int side in new[]{-1,1})for(int k=0;k<8;k++){
   float z=3.2f+k*3f;float x=side*(5.3f+(k%2)*.7f);float h=1.4f+(k%4)*.52f;var c=side<0?cyan:pink;
   Box("Structure",new Vector3(x,h*.5f-.2f,z),new Vector3(.5f,h,.65f));
   Tube(new Vector3(x,.1f,z-.34f),new Vector3(x,h-.3f,z-.34f),.022f,c*.6f);
   for(int j=0;j<4;j++)Box("Neon",new Vector3(x,h-.2f-j*.22f,z-.345f),new Vector3(.34f,.07f,.018f),c*.6f);
   Tube(new Vector3(side*4.6f,4.8f,z),new Vector3(side*7.3f,7.2f,z+4),.018f,c*.45f);
  }
  // Abstract distant suspended shards, deterministic and static (no particle spawning).
  var random=new System.Random(29);
  for(int i=0;i<90;i++){
   float x=(float)(random.NextDouble()*36-18),y=(float)(random.NextDouble()*16-4),z=12+(float)random.NextDouble()*65;
   if(Mathf.Abs(x)<4&&y<5&&y>0)x+=x>=0?5:-5;
   float size=.015f+(float)random.NextDouble()*.025f;
   Part("Dim",PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(size,size,size),Quaternion.Euler(25,35,45),i%2==0?cyan*.24f:pink*.24f);
  }
  // Backdrop diamond, beyond the HUD and with no centre-crossing beam.
  foreach(int side in new[]{-1,1}){
   Tube(new Vector3(side*5,0,37),new Vector3(side*10,5,37),.045f,side<0?cyan*.35f:pink*.35f);
   Tube(new Vector3(side*10,5,37),new Vector3(side*5,10,37),.045f,side<0?cyan*.35f:pink*.35f);
  }
  // A tiny non-visible reference preserves the existing stadium component's audience hook.
  // The live venue uses visible concert avatars below.
    // Expanded platform: eight armoured perimeter segments with separate neon edge and undercut.
  for(int i=0;i<8;i++){
   float a=(i+.5f)*Mathf.PI/4,b=(i+1.5f)*Mathf.PI/4;
   Vector3 pa=new Vector3(Mathf.Sin(a)*3.48f,-.19f,.2f+Mathf.Cos(a)*3.48f);
   Vector3 pb=new Vector3(Mathf.Sin(b)*3.48f,-.19f,.2f+Mathf.Cos(b)*3.48f);
   var mid=(pa+pb)*.5f;var edge=pb-pa;var rot=Quaternion.LookRotation(Vector3.Cross(edge,Vector3.up));
   Part("Structure",PrimitiveType.Cube,mid,new Vector3(edge.magnitude-.13f,.3f,.64f),rot);
   Tube(pa+Vector3.up*.16f,pb+Vector3.up*.16f,.032f,mid.x<0?cyan*.7f:pink*.7f);
   Rod(pa-Vector3.up*.12f,pb-Vector3.up*.12f,.022f,"Dim",violet*.36f);
   for(int j=1;j<=3;j++){
    var p=Vector3.Lerp(pa,pb,j*.25f);var inward=(new Vector3(0,0,.2f)-p).normalized;
    Rod(p+Vector3.up*.166f,p+inward*.28f+Vector3.up*.166f,.012f,"Dim",new Color(.06f,.15f,.21f));
   }
  }
  // Far side islands and mechanical gate pylons provide a readable solid silhouette.
  foreach(int side in new[]{-1,1})for(int k=0;k<3;k++){
   float z=6+k*9;var c=side<0?cyan:pink;
   Box("Structure",new Vector3(side*7.2f,-.65f,z),new Vector3(4.6f,.35f,5.8f));
   Tube(new Vector3(side*5f,-.46f,z-2.85f),new Vector3(side*9.4f,-.46f,z-2.85f),.022f,c*.45f);
   Part("Structure",PrimitiveType.Cube,new Vector3(side*8.1f,2.9f,z),new Vector3(1.1f,7.1f,1),Quaternion.Euler(0,0,side*9));
   Box("Deck",new Vector3(side*8.1f,2.5f,z-.54f),new Vector3(.72f,4.4f,.08f));
   Tube(new Vector3(side*7.65f,.2f,z-.62f),new Vector3(side*8.25f,5.7f,z-.62f),.045f,c*.65f);
   Rod(new Vector3(side*7.5f,5.8f,z),new Vector3(side*4.6f,6.8f,z),.18f,"Structure");
   Tube(new Vector3(side*7.5f,5.65f,z-.14f),new Vector3(side*4.6f,6.65f,z-.14f),.03f,c*.6f);
   for(int j=0;j<3;j++)Box("Dim",new Vector3(side*8.1f,.5f+j*.18f,z-.60f),new Vector3(.52f,.035f,.025f),c*.25f);
  }
  // Suspended elliptical light crowns: static geometry; musical response comes from StadiumShow.
  for(int ring=0;ring<2;ring++){
   float zc=9+ring*17,yc=6.8f+ring*1.3f,rx=6.6f+ring*2,rz=3.5f+ring;
   for(int j=0;j<32;j++){
    float a=j*Mathf.PI/16,b=(j+.86f)*Mathf.PI/16;
    var p=new Vector3(Mathf.Sin(a)*rx,yc+Mathf.Cos(a)*.25f,zc+Mathf.Cos(a)*rz);
    var q=new Vector3(Mathf.Sin(b)*rx,yc+Mathf.Cos(b)*.25f,zc+Mathf.Cos(b)*rz);
    Tube(p,q,.026f,p.x<0?cyan*.52f:pink*.52f);
    Rod(p+Vector3.up*.10f,q+Vector3.up*.10f,.095f,"Structure");
   }
  }
  // Gradient glass-like fins are opaque vertex-colour panels, avoiding broad transparent overdraw.
  materials["Fins"]=Save(new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/_RIMSHOT/Art/NeonPulse/Neon Core.shader")){name="Gradient Fins"},"Gradient Fins.mat");
  foreach(int side in new[]{-1,1})for(int k=0;k<5;k++){
   float z=4+k*5;float x=side*6.1f;var c=side<0?cyan:pink;
   var m=new Mesh{name="Gradient Fin"};
   m.vertices=new[]{new Vector3(x,.25f,z),new Vector3(x+side*1.1f,3.8f,z+1),new Vector3(x+side*1.8f,4.3f,z+2.7f),new Vector3(x+side*.7f,.25f,z+2.2f)};
   m.colors=new[]{c*.025f,c*.17f,c*.055f,c*.018f};
   m.triangles=new[]{0,1,2,0,2,3,2,1,0,3,2,0};m.RecalculateNormals();scratch.Add(m);Add("Fins",m,Matrix4x4.identity);
   Tube(m.vertices[0],m.vertices[1],.016f,c*.38f,false);
  }
  // A quiet spatial backdrop makes distant structures legible without fog/postprocessing.
  materials["Backdrop"]=Save(new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/_RIMSHOT/Art/NeonPulsePlus/Virtual Horizon.shader")){name="Virtual Horizon"},"Virtual Horizon.mat");
  Part("Backdrop",PrimitiveType.Sphere,new Vector3(0,0,15),Vector3.one*220,Quaternion.identity);

  // Tiered side seating, forward audience and a rear balcony surround the drummer in 3D.
  materials["Seat"]=Mat("Concert Seats",new Color(.065f,.085f,.14f));
  foreach(int side in new[]{-1,1})for(int row=0;row<3;row++){
   float x=side*(5.4f+row*.95f),top=.12f+row*.8f;
   Box("Structure",new Vector3(x,top*.5f-.15f,11),new Vector3(.95f,top+.3f,12.5f));
   Tube(new Vector3(x-side*.47f,top+.025f,4.8f),new Vector3(x-side*.47f,top+.025f,17.2f),.016f,(side<0?cyan:pink)*.32f,false);
  }
  for(int row=0;row<3;row++){
   float top=.12f+row*.8f;
   Box("Structure",new Vector3(0,top*.5f-.15f,20+row*1.25f),new Vector3(12,top+.3f,1.25f));
   Box("Dim",new Vector3(0,top+.025f,19.4f+row*1.25f),new Vector3(11.8f,.018f,.025f),violet*.35f);
  }
  Box("Structure",new Vector3(0,2.12f,-5.6f),new Vector3(13,.28f,2.3f));
  foreach(float x in new[]{-5.7f,0,5.7f})Box("Structure",new Vector3(x,.94f,-5.6f),new Vector3(.25f,2.15f,.25f));
  Rod(new Vector3(-6.4f,3.15f,-4.42f),new Vector3(6.4f,3.15f,-4.42f),.03f,"Structure");
  Tube(new Vector3(-6.4f,2.3f,-4.42f),new Vector3(6.4f,2.3f,-4.42f),.017f,violet*.45f,false);
  for(int i=0;i<14;i++)Rod(new Vector3(-6.3f+i*.97f,2.27f,-4.42f),new Vector3(-6.3f+i*.97f,3.15f,-4.42f),.018f,"Structure");
  // Low-poly helmets and body parts, combined into one music-reactive crowd mesh.
  var head=new Mesh{name="Original Avatar Head"};
  head.vertices=new[]{Vector3.up*.5f,Vector3.down*.5f,Vector3.left*.5f,Vector3.right*.5f,Vector3.forward*.5f,Vector3.back*.5f};
  head.triangles=new[]{0,4,3,0,3,5,0,5,2,0,2,4,1,3,4,1,5,3,1,2,5,1,4,2};head.colors=Enumerable.Repeat(new Color(.8f,.86f,.96f),6).ToArray();head.RecalculateNormals();scratch.Add(head);
  void Person(Vector3 p,int index,bool back=false){
   var c=Color.Lerp(new Color(.38f,.54f,.74f),new Color(.66f,.38f,.65f),(index%7)/6f);float h=.94f+(index%5)*.035f;float face=back?1:-1;
   Box("Seat",p+new Vector3(0,.25f,-face*.12f),new Vector3(.4f,.5f,.34f));
   Box("Audience",p+Vector3.up*(h*.76f),new Vector3(.31f,h*.44f,.2f),c);
   Add("Audience",head,Matrix4x4.TRS(p+Vector3.up*(h*1.13f),Quaternion.identity,new Vector3(.28f,.34f,.26f)));
   Box("Audience",p+new Vector3(-.085f,h*.28f,0),new Vector3(.11f,h*.5f,.13f),c*.55f);
   Box("Audience",p+new Vector3(.085f,h*.28f,0),new Vector3(.11f,h*.5f,.13f),c*.55f);
   for(int hand=-1;hand<=1;hand+=2)Part("Audience",PrimitiveType.Cube,p+new Vector3(hand*.22f,h*.8f,0),new Vector3(.075f,h*.43f,.09f),Quaternion.Euler(0,0,hand*(index%3==0?38:12)),c*.8f);
   Box("Audience",p+new Vector3(0,h*1.14f,face*.105f),new Vector3(.12f,.025f,.012f),(index%2==0?cyan:pink)*.3f);
  }
  int person=0;foreach(int side in new[]{-1,1})for(int row=0;row<3;row++)for(int j=0;j<12;j++)Person(new Vector3(side*(5.4f+row*.95f),.12f+row*.8f,5.7f+j*.97f),person++);
  for(int row=0;row<3;row++)for(int j=0;j<12;j++)Person(new Vector3(-5.25f+j*.95f,.12f+row*.8f,20+row*1.25f),person++);
  for(int j=0;j<18;j++)Person(new Vector3(-5.8f+j*.68f,2.27f,-5.6f),person++,true);
  // Overhead concert trusses with structural depth and small fixtures, not a flat backdrop.
  foreach(float z in new[]{3.8f,10.3f,17.5f}){
   for(int rail=0;rail<2;rail++)Rod(new Vector3(-7.7f,6.35f+rail*.32f,z),new Vector3(7.7f,6.35f+rail*.32f,z),.045f,"Structure");
   for(int j=0;j<14;j++)Rod(new Vector3(-7.7f+j*1.1f,6.35f,z),new Vector3(-6.6f+j*1.1f,6.67f,z),.022f,"Structure");
   foreach(float x in new[]{-5.6f,-3.8f,3.8f,5.6f}){
    Part("Structure",PrimitiveType.Cylinder,new Vector3(x,6.10f,z),new Vector3(.28f,.17f,.28f),Quaternion.Euler(20,0,0));
    Part("Neon",PrimitiveType.Cylinder,new Vector3(x,5.93f,z-.05f),new Vector3(.22f,.014f,.22f),Quaternion.Euler(20,0,0),x<0?cyan*.6f:pink*.6f);
   }
  }
  foreach(int side in new[]{-1,1})for(int rail=0;rail<2;rail++)Rod(new Vector3(side*7.7f,6.35f+rail*.32f,3.8f),new Vector3(side*7.7f,6.35f+rail*.32f,17.5f),.04f,"Structure");
  // Licensed speaker mesh already in the project: two front stacks, six flown units, two monitors.
  var speaker=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_RIMSHOT/Resources/StageEquipment/Speaker.asset");
  materials["Speakers"]=AssetDatabase.LoadAssetAtPath<Material>("Assets/_RIMSHOT/Resources/StageEquipment/Speaker PBR.mat");
  foreach(int side in new[]{-1,1}){
   Add("Speakers",speaker,Matrix4x4.TRS(new Vector3(side*3.7f,.1f,5),Quaternion.Euler(0,side*-10,0),Vector3.one*1.35f));
   for(int j=0;j<3;j++)Add("Speakers",speaker,Matrix4x4.TRS(new Vector3(side*5,3.6f+j*.75f,7.2f),Quaternion.Euler(0,side*-8,0),Vector3.one*.78f));
   Add("Speakers",speaker,Matrix4x4.TRS(new Vector3(side*1.7f,.2f,2.5f),Quaternion.Euler(-65,side*-12,0),Vector3.one*.6f));
   Rod(new Vector3(side*5,6.35f,7.2f),new Vector3(side*5,5.8f,7.2f),.035f,"Structure");
  }
  // Concert LED wall and side wings are independent of chart UI and reuse the existing DSP feed.
  materials["LedWall"]=Save(new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/_RIMSHOT/Art/ArcadeLive/Arcade Panel.shader")){name="Live LED"},"Live LED.mat");
  Box("Structure",new Vector3(0,4.9f,23.4f),new Vector3(12,3.1f,.35f));
  Box("LedWall",new Vector3(0,4.9f,23.2f),new Vector3(11.5f,2.7f,.035f));
  foreach(int side in new[]{-1,1}){
   Part("Structure",PrimitiveType.Cube,new Vector3(side*7,4.6f,13),new Vector3(2.05f,2.9f,.25f),Quaternion.Euler(0,side*-15,0));
   Part("LedWall",PrimitiveType.Cube,new Vector3(side*7,4.6f,12.83f),new Vector3(1.8f,2.65f,.035f),Quaternion.Euler(0,side*-15,0));
   var go=new GameObject("Live Stage Fill "+side);go.transform.SetParent(root,false);go.transform.position=new Vector3(side*4.3f,5.5f,3.5f);go.transform.LookAt(new Vector3(0,.8f,.5f));var fill=go.AddComponent<Light>();fill.type=LightType.Spot;fill.color=side<0?new Color(.3f,.65f,1):new Color(1,.35f,.62f);fill.range=10;fill.spotAngle=75;fill.intensity=1.2f;fill.shadows=LightShadows.None;
  }

  var renders=new Dictionary<string,MeshRenderer>();foreach(var key in batches.Keys.ToArray())renders[key]=Finish(key);
  var crowdMesh=renders["Audience"].GetComponent<MeshFilter>().sharedMesh;var motion=new List<Vector4>();
  ConfigureCrowdMesh(crowdMesh);
  var so=new SerializedObject(show);so.FindProperty("audience").objectReferenceValue=renders["Audience"];so.FindProperty("stageTrim").objectReferenceValue=renders["Neon"];so.FindProperty("arenaTrim").objectReferenceValue=renders["Dim"];so.FindProperty("led").objectReferenceValue=renders["LedWall"];so.ApplyModifiedPropertiesWithoutUndo();
  var keyLight=new GameObject("Neon Kit Key");keyLight.transform.SetParent(root,false);keyLight.transform.rotation=Quaternion.Euler(48,-25,0);var light=keyLight.AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(.7f,.8f,1);light.intensity=1.0f;light.shadows=LightShadows.None;
  RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.28f,.32f,.43f);RenderSettings.ambientEquatorColor=new Color(.17f,.20f,.29f);RenderSettings.ambientGroundColor=new Color(.04f,.05f,.09f);RenderSettings.fog=false;
  var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.002f,.004f,.012f);camera.GetUniversalAdditionalCameraData().SetRenderer(1);
  var music=UnityEngine.Object.FindFirstObjectByType<MusicManager>();var musicSo=new SerializedObject(music);musicSo.FindProperty("song").objectReferenceValue=AssetDatabase.LoadAssetAtPath<SongData>("Assets/_RIMSHOT/Resources/Music/Imported/rimshot-technique-practice-v1.asset");musicSo.ApplyModifiedPropertiesWithoutUndo();
  var profile=BuildProfile.GetActiveBuildProfile();if(profile.overrideGlobalScenes){if(!profile.scenes.Any(s=>s.path==Scene))profile.scenes=profile.scenes.Concat(new[]{new EditorBuildSettingsScene(Scene,true)}).ToArray();}else if(!EditorBuildSettings.scenes.Any(s=>s.path==Scene))EditorBuildSettings.scenes=EditorBuildSettings.scenes.Concat(new[]{new EditorBuildSettingsScene(Scene,true)}).ToArray();EditorUtility.SetDirty(profile);
  EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  foreach(var mesh in scratch)UnityEngine.Object.DestroyImmediate(mesh);scratch.Clear();return new{scene=Scene,batches=renders.Count,triangles=renders.Values.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3),lights=3,audience=126,speakers=10};
 }
}
