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
public static class BuildArcadeVenue
{
 const string Dir="Assets/_RIMSHOT/Art/ArcadeLive/";
 const string Scene="Assets/_RIMSHOT/Scenes/ArcadeLive.unity";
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
  var mesh=new Mesh{name="Arcade "+key,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(batches[key].ToArray(),true,true);mesh.RecalculateBounds();mesh=Save(mesh,key+".asset");
  var go=new GameObject("Arcade "+key);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=materials[key];renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;return renderer;
 }
 static void Label(string text,Vector3 pos,float size,Color color)
 {var go=new GameObject("Sign "+text);go.transform.SetParent(root,false);go.transform.position=pos;go.transform.rotation=Quaternion.identity;var label=go.AddComponent<TextMesh>();label.text=text;label.font=StageMenuPanels.MenuFont;label.fontSize=64;label.characterSize=size;label.anchor=TextAnchor.MiddleCenter;label.color=color;go.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;}
 public static object Run()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first");
  System.IO.Directory.CreateDirectory(Dir);
  if(!System.IO.File.Exists(Scene))AssetDatabase.CopyAsset("Assets/_RIMSHOT/Scenes/DrumPrototype.unity",Scene);
  EditorSceneManager.OpenScene(Scene);
  var show=UnityEngine.Object.FindFirstObjectByType<StadiumShow>();
  var originalAudience=GameObject.Find("Audience Blocks").GetComponent<Renderer>().sharedMaterial;
  var originalLed=GameObject.Find("Main and Wing LED Panels").GetComponent<Renderer>().sharedMaterial;
  foreach(var dressing in UnityEngine.Object.FindObjectsByType<StageAssetDressing>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(dressing);
  foreach(string name in new[]{"Stadium Show","Concert Arena","Floor"})
   foreach(var renderer in GameObject.Find(name).GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
  var oldRoot=GameObject.Find("ARCADE LIVE Venue");if(oldRoot!=null)UnityEngine.Object.DestroyImmediate(oldRoot);
  root=new GameObject("ARCADE LIVE Venue").transform;batches.Clear();materials.Clear();scratch.Clear();
  // Palette: charcoal structure, honey wood, warm amber + restrained cyan stage accents.
  var wood=new Texture2D(256,256,TextureFormat.RGB24,false){name="Original Warm Wood",wrapMode=TextureWrapMode.Repeat};
  var pixels=new Color[256*256];for(int y=0;y<256;y++)for(int x=0;x<256;x++)
  {float n=Mathf.PerlinNoise(x*.025f,y*.17f);float grain=Mathf.Sin(y*.42f+n*5f)*.045f;float value=.68f+n*.18f+grain;pixels[y*256+x]=new Color(value,value*.76f,value*.53f);}
  wood.SetPixels(pixels);wood.Apply();wood=Save(wood,"Warm Wood.asset");
  materials["Wood"]=Mat("Wood",new Color(.52f,.32f,.17f),0,wood);
  materials["Floor"]=Mat("Floor",new Color(.24f,.18f,.13f),0,wood);
  materials["Metal"]=Mat("Metal",new Color(.075f,.09f,.10f),.6f);
  materials["Acoustic"]=Mat("Acoustic",new Color(.045f,.056f,.065f));
  materials["Wall"]=Mat("Wall",new Color(.22f,.19f,.17f));
  materials["Grille"]=Mat("Grille",new Color(.12f,.13f,.14f),.3f);
  materials["Accent"]=Save(new Material(AssetDatabase.LoadAssetAtPath<Shader>(Dir+"Arcade Accent.shader")){name="Arcade Accent"},"Accent.mat");
  materials["Crowd"]=Save(new Material(originalAudience){name="Arcade Crowd"},"Crowd.mat");
  materials["LED"]=Save(new Material(AssetDatabase.LoadAssetAtPath<Shader>(Dir+"Arcade Panel.shader")){name="Arcade LED"},"LED.mat");
  // Layered floors and a low drummer's riser, leaving the original tracked floor and kit untouched.
  Box("Floor",new Vector3(0,-.24f,4),new Vector3(16,.1f,20));
  Box("Metal",new Vector3(0,-.14f,.25f),new Vector3(3.8f,.28f,3.25f));
  for(int i=0;i<16;i++)Box("Wood",new Vector3(-1.78f+i*.237f,.006f,.25f),new Vector3(.228f,.025f,3.2f));
  Box("Accent",new Vector3(0,.025f,1.88f),new Vector3(3.8f,.018f,.022f),new Color(1,.61f,.23f));
  for(int side=-1;side<=1;side+=2)Box("Accent",new Vector3(side*1.89f,.025f,.25f),new Vector3(.022f,.018f,3.25f),new Color(1,.61f,.23f));
  for(int z=0;z<10;z++)for(int x=-3;x<=3;x++)Box("Floor",new Vector3(x*2.25f,-.177f,z*1.8f-3.2f),new Vector3(2.23f,.012f,1.78f));
  // Enclosing walls, recessed acoustic panels and timber ribs provide occlusion and scale.
  Box("Wall",new Vector3(0,2.65f,12),new Vector3(16,5.7f,.25f));
  foreach(int side in new[]{-1,1})
  {
   Box("Wall",new Vector3(side*8,2.65f,3.8f),new Vector3(.25f,5.7f,16.5f));
   for(int z=0;z<7;z++)
   {Box("Acoustic",new Vector3(side*7.83f,2.25f,-2+z*2.1f),new Vector3(.13f,3.5f,1.65f));
    Box("Wood",new Vector3(side*7.72f,2.7f,-2.94f+z*2.1f),new Vector3(.22f,5.1f,.12f));
    Box("Accent",new Vector3(side*7.70f,3.8f,-2+z*2.1f),new Vector3(.02f,.025f,1.25f),new Color(1,.58f,.22f));}
  }
  for(int i=-7;i<=7;i++)Box("Wood",new Vector3(i*.5f,2.5f,11.82f),new Vector3(.12f,4.8f,.13f));
  // Real overhead enclosure: ceiling panels, trusses and diagonal braces.
  Box("Acoustic",new Vector3(0,5.6f,3.8f),new Vector3(16,.2f,16.5f));
  foreach(float z in new[]{-2f,2.5f,7f,11f})
  {
   for(int rail=0;rail<2;rail++)Rod(new Vector3(-7.7f,5.15f+rail*.32f,z),new Vector3(7.7f,5.15f+rail*.32f,z),.045f);
   for(int i=-7;i<7;i++)Rod(new Vector3(i,5.15f,z),new Vector3(i+1,5.47f,z),.022f);
  }
  for(int i=-3;i<=3;i++)Box("Wood",new Vector3(i*1.8f,5.3f,4),new Vector3(.38f,.16f,15.5f));
  // Small rear stage, two stair treads and a quiet LED focal wall behind the chart.
  Box("Metal",new Vector3(0,.02f,9.85f),new Vector3(10,.45f,3.8f));
  Box("Wood",new Vector3(0,.26f,9.85f),new Vector3(9.9f,.05f,3.7f));
  for(int i=0;i<2;i++)
  {Box("Metal",new Vector3(0,-.12f+i*.12f,7.6f+i*.3f),new Vector3(2,.12f,.35f));Box("Accent",new Vector3(0,-.055f+i*.12f,7.43f+i*.3f),new Vector3(2,.02f,.025f),new Color(1,.63f,.25f));}
  Box("Metal",new Vector3(0,2.8f,11.60f),new Vector3(6.6f,2.5f,.18f));
  Box("LED",new Vector3(0,2.8f,11.47f),new Vector3(6.25f,2.2f,.035f));
  foreach(int side in new[]{-1,1})Box("LED",new Vector3(side*5.7f,2.6f,11.46f),new Vector3(1.1f,2.7f,.03f));
  foreach(int side in new[]{-1,1})
  {
   Box("Acoustic",new Vector3(side*4.35f,2.8f,11.42f),new Vector3(.65f,3.6f,.20f));
   Box("Accent",new Vector3(side*4.35f,2.8f,11.29f),new Vector3(.025f,2.8f,.025f),new Color(1,.62f,.25f));
  }
  foreach(float x in new[]{-4f,0f,4f})
  {
   Part("Metal",PrimitiveType.Cylinder,new Vector3(x,4.99f,2),new Vector3(.24f,.12f,.24f),Quaternion.identity);
   Part("Accent",PrimitiveType.Cylinder,new Vector3(x,4.86f,2),new Vector3(.18f,.012f,.18f),Quaternion.identity,new Color(1,.72f,.38f));
  }
  // Original arcade cabinet assemblies, angled toward the performance floor, no branded artwork.
  foreach(int side in new[]{-1,1})for(int i=0;i<3;i++)
  {
   var origin=new Vector3(side*6.65f,-.17f,.5f+i*2.65f);var rot=Quaternion.Euler(0,side*65,0);
   void Piece(string key,Vector3 p,Vector3 size,Color? c=null)=>Part(key,PrimitiveType.Cube,origin+rot*p,size,rot,c);
   Piece("Metal",new Vector3(0,.50f,0),new Vector3(.9f,1f,.68f));
   Piece("Metal",new Vector3(0,1.3f,.12f),new Vector3(.92f,.72f,.34f));
   Piece("LED",new Vector3(0,1.32f,-.064f),new Vector3(.73f,.5f,.025f));
   Piece("Grille",new Vector3(0,.91f,-.28f),new Vector3(.94f,.12f,.45f));
   Piece("Accent",new Vector3(0,1.72f,-.02f),new Vector3(.92f,.05f,.04f),i%2==0?new Color(.2f,.8f,.9f):new Color(1,.63f,.25f));
   for(int button=0;button<3;button++)Piece("Accent",new Vector3((button-1)*.2f,.98f,-.38f),new Vector3(.1f,.024f,.08f),new Color(.2f,.8f,.9f));
   Piece("Metal",new Vector3(0,.48f,-.38f),new Vector3(.3f,.22f,.02f));
  }
  // Balcony ledges, rails and modest low-poly audience groups, separated from the arm reach zone.
  foreach(int side in new[]{-1,1})
  {
   Box("Metal",new Vector3(side*6.55f,2.28f,7.8f),new Vector3(2.65f,.25f,6.5f));
   Box("Wood",new Vector3(side*6.55f,2.42f,7.8f),new Vector3(2.6f,.04f,6.4f));
   Rod(new Vector3(side*5.25f,3.35f,4.65f),new Vector3(side*5.25f,3.35f,11),.035f);
   Rod(new Vector3(side*5.25f,2.8f,4.65f),new Vector3(side*5.25f,2.8f,11),.022f);
   for(int j=0;j<9;j++)Rod(new Vector3(side*5.25f,2.43f,4.65f+j*.75f),new Vector3(side*5.25f,3.35f,4.65f+j*.75f),.018f);
   for(int j=0;j<10;j++)
   {
    float z=4.9f+j*.6f;var p=new Vector3(side*(5.6f+(j%2)*.55f),2.44f,z);
    Color c=Color.Lerp(new Color(.17f,.23f,.25f),new Color(.31f,.24f,.18f),(j%4)/3f);
    Box("Crowd",p+Vector3.up*.52f,new Vector3(.34f,.55f,.23f),c);
    Part("Crowd",PrimitiveType.Cube,p+Vector3.up*.93f,new Vector3(.23f,.25f,.22f),Quaternion.identity,new Color(.34f,.29f,.25f));
    Box("Crowd",p+new Vector3(-.09f,.15f,0),new Vector3(.1f,.3f,.13f),c*.65f);Box("Crowd",p+new Vector3(.09f,.15f,0),new Vector3(.1f,.3f,.13f),c*.65f);
   }
  }
  // Existing CC BY speaker mesh and PBR material, reused as actual concert equipment.
  var speaker=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_RIMSHOT/Resources/StageEquipment/Speaker.asset");
  materials["Speakers"]=AssetDatabase.LoadAssetAtPath<Material>("Assets/_RIMSHOT/Resources/StageEquipment/Speaker PBR.mat");
  foreach(int side in new[]{-1,1})
  {
   Add("Speakers",speaker,Matrix4x4.TRS(new Vector3(side*2.9f,-.17f,3.6f),Quaternion.Euler(0,side*-12,0),Vector3.one*1.55f));
   Add("Speakers",speaker,Matrix4x4.TRS(new Vector3(side*4.5f,.29f,10),Quaternion.Euler(0,side*-8,0),Vector3.one*1.2f));
   Add("Speakers",speaker,Matrix4x4.TRS(new Vector3(side*1.6f,.22f,1.8f),Quaternion.Euler(-65,side*-15,0),Vector3.one*.64f));
   for(int i=0;i<6;i++)Rod(new Vector3(side*(1.9f+i*.12f),.035f,-.7f+i*.22f),new Vector3(side*(2.02f+i*.12f),.035f,-.48f+i*.22f),.012f);
  }
  // Combine by material to keep object count and draw submissions bounded.
  var renderers=new Dictionary<string,MeshRenderer>();foreach(var key in batches.Keys.ToArray())renderers[key]=Finish(key);
  var crowdMesh=renderers["Crowd"].GetComponent<MeshFilter>().sharedMesh;var uv=new List<Vector4>();
  foreach(var v in crowdMesh.vertices)uv.Add(new Vector4(Mathf.Repeat(v.x*2.7f+v.z,6.28f),.9f,0,1));crowdMesh.SetUVs(0,uv);EditorUtility.SetDirty(crowdMesh);
  var so=new SerializedObject(show);so.FindProperty("audience").objectReferenceValue=renderers["Crowd"];
  so.FindProperty("stageTrim").objectReferenceValue=renderers["Accent"];so.FindProperty("arenaTrim").objectReferenceValue=renderers["Accent"];so.FindProperty("led").objectReferenceValue=renderers["LED"];so.ApplyModifiedPropertiesWithoutUndo();
  // One warm key and two shadowless fill spots, no postprocessing or global pipeline changes.
  var keyLight=new GameObject("Arcade Warm Key");keyLight.transform.SetParent(root,false);keyLight.transform.rotation=Quaternion.Euler(43,-30,0);var light=keyLight.AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(1,.82f,.63f);light.intensity=1.1f;light.shadows=LightShadows.None;
  foreach(int side in new[]{-1,1}){var go=new GameObject("Arcade Fill "+side);go.transform.SetParent(root,false);go.transform.position=new Vector3(side*4,4.8f,0);go.transform.LookAt(new Vector3(0,1,2));var l=go.AddComponent<Light>();l.type=LightType.Spot;l.range=12;l.spotAngle=85;l.intensity=3.0f;l.color=side<0?new Color(.3f,.75f,1):new Color(1,.68f,.35f);l.shadows=LightShadows.None;}
  RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.55f,.57f,.60f);RenderSettings.ambientEquatorColor=new Color(.42f,.38f,.34f);RenderSettings.ambientGroundColor=new Color(.18f,.16f,.15f);RenderSettings.fog=false;
  var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.03f,.04f);
  // A separate renderer removes the existing SSAO noise only for this new venue.
  // The original renderer and all original camera indices remain unchanged.
  foreach(var pipelinePath in new[]{"Assets/Settings/PC_RPAsset.asset","Assets/Settings/Mobile_RPAsset.asset"})
  {
   var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
   var pipelineSo=new SerializedObject(pipeline);var data=pipelineSo.FindProperty("m_RendererDataList");
   var sourceData=(ScriptableRendererData)data.GetArrayElementAtIndex(0).objectReferenceValue;
   var rendererData=UnityEngine.Object.Instantiate(sourceData);rendererData.name="Arcade Renderer";
   rendererData.rendererFeatures.RemoveAll(feature=>feature!=null&&feature.GetType().Name.Contains("AmbientOcclusion"));
   rendererData=Save(rendererData,pipelinePath.Contains("Mobile")?"Arcade Mobile Renderer.asset":"Arcade Renderer.asset");
   int rendererIndex=-1;for(int i=0;i<data.arraySize;i++)if(data.GetArrayElementAtIndex(i).objectReferenceValue==rendererData)rendererIndex=i;
   if(rendererIndex<0){rendererIndex=data.arraySize;data.InsertArrayElementAtIndex(rendererIndex);data.GetArrayElementAtIndex(rendererIndex).objectReferenceValue=rendererData;pipelineSo.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(pipeline);}
   if(rendererIndex!=1)throw new Exception("Expected independent venue renderer at index 1");
  }
  camera.GetUniversalAdditionalCameraData().SetRenderer(1);
  var profile=BuildProfile.GetActiveBuildProfile();if(profile.overrideGlobalScenes){if(!profile.scenes.Any(s=>s.path==Scene))profile.scenes=profile.scenes.Concat(new[]{new EditorBuildSettingsScene(Scene,true)}).ToArray();}
  else if(!EditorBuildSettings.scenes.Any(s=>s.path==Scene))EditorBuildSettings.scenes=EditorBuildSettings.scenes.Concat(new[]{new EditorBuildSettingsScene(Scene,true)}).ToArray();EditorUtility.SetDirty(profile);
  EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  foreach(var mesh in scratch)UnityEngine.Object.DestroyImmediate(mesh);scratch.Clear();
  return new{scene=Scene,batches=renderers.Count,triangles=renderers.Values.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3),lights=3,originalScenePreserved=true};
 }
}
