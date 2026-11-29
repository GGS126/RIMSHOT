using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class BuildAssetReview {
 const string Root="Assets/Editor/_LocalAssetReview";
 static Material Mat(string name,Color color,Texture tex=null,bool unlit=false){
  var existing=AssetDatabase.LoadAssetAtPath<Material>(Root+"/"+name+".mat");if(existing)return existing; var m=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));
  m.name=name;m.color=color;if(tex)m.mainTexture=tex;
  AssetDatabase.CreateAsset(m,Root+"/"+name+".mat");return m;
 }
 static void Label(string txt,Vector3 pos,float size=0.12f,Color? color=null){var go=new GameObject(txt);go.transform.position=pos;var t=go.AddComponent<TextMesh>();t.text=txt;t.characterSize=size;t.fontSize=64;t.anchor=TextAnchor.MiddleCenter;t.color=color??Color.white;go.transform.localScale=Vector3.one*.12f;}
 static void Render(Camera c,string path){foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects()) foreach(var tr in root.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=31; c.cullingMask=1<<31; foreach(var l in SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Light>()))l.cullingMask=1<<31; var rt=new RenderTexture(1440,900,24);var old=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());c.targetTexture=null;RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);}
 static Bounds BoundsOf(GameObject o){var rs=o.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 public static object Run(){
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  var previous=SceneManager.GetActiveScene();
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
  SceneManager.SetActiveScene(scene);
  var camera=new GameObject("Review Camera").AddComponent<Camera>();camera.transform.position=new Vector3(0,2.5f,-8);camera.transform.LookAt(new Vector3(0,1.5f,0));camera.backgroundColor=new Color(.025f,.04f,.07f);camera.clearFlags=CameraClearFlags.SolidColor;camera.fieldOfView=42;
  var light=new GameObject("Review Key").AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.transform.rotation=Quaternion.Euler(40,-30,0);
  var fill=new GameObject("Review Fill").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.7f;fill.transform.rotation=Quaternion.Euler(20,150,0);
  var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.name="Review plinth";ground.transform.position=new Vector3(0,-.16f,0);ground.transform.localScale=new Vector3(10,.2f,4);ground.GetComponent<Renderer>().sharedMaterial=Mat("ReviewFloor",new Color(.07f,.10f,.14f));
  var before=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_RIMSHOT/Art/Pulse Core/PULSE CORE.prefab"));
  before.name="Existing PULSE CORE (reference)";before.transform.position=new Vector3(-2,1.3f,0);var bb=BoundsOf(before);before.transform.localScale*=2.1f/bb.size.y;
  var model=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Warrior/Role_T.fbx");var warrior=(GameObject)PrefabUtility.InstantiatePrefab(model);warrior.name="Sci-Fi Warrior candidate - no gameplay logic";
  var b=BoundsOf(warrior);warrior.transform.localScale*=2.5f/b.size.y;warrior.transform.rotation=Quaternion.Euler(0,180,0);b=BoundsOf(warrior);warrior.transform.position+=new Vector3(2,0,0)-new Vector3(b.center.x,b.min.y,b.center.z);
  foreach(var r in warrior.GetComponentsInChildren<Renderer>()){
   var materials=r.sharedMaterials;for(int i=0;i<materials.Length;i++){var n=materials[i]?materials[i].name:"Body";var texName=n.ToLower().Contains("hair")?"Hair":n.ToLower().Contains("head")?"head":"Body";materials[i]=Mat("Warrior_"+r.name+"_"+i,Color.white,AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Warrior/"+texName+".tga"));}r.sharedMaterials=materials;
  }
  Label("EXISTING PULSE CORE",new Vector3(-2,3.2f,0));Label("OWNED SCI-FI WARRIOR",new Vector3(2,3.2f,0));
  Label("Asset review only - not a boss replacement",new Vector3(0,3.8f,0),.095f,new Color(.4f,.85f,1));
  var meshes=warrior.GetComponentsInChildren<SkinnedMeshRenderer>().Select(x=>new {x.name,vertices=x.sharedMesh.vertexCount,triangles=x.sharedMesh.triangles.Length/3,submeshes=x.sharedMesh.subMeshCount}).ToArray();
  var output="C:/Users/GSS/Documents/Codex/2026-11-08/new-chat/AssetLab";
  Render(camera,output+"/BossComparison.png");
  before.SetActive(false);warrior.SetActive(false);
  foreach(var t in scene.GetRootGameObjects().Where(o=>o.GetComponent<TextMesh>()!=null).ToArray())UnityEngine.Object.DestroyImmediate(t);
  camera.transform.position=new Vector3(0,1.6f,-8);camera.transform.rotation=Quaternion.identity;
  int j=0;foreach(var f in new[]{"Irregular (1)","Irregular (10)","Irregular (15)"}){
   var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Frames/"+f+".png");var go=new GameObject("SF frame "+f);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100);var bounds=sr.bounds;go.transform.localScale=Vector3.one*Mathf.Min(2.5f/bounds.size.x,2.7f/bounds.size.y);go.transform.position=new Vector3(-3+j*3,1.7f,0);Label(f+"  |  FLOW 72",new Vector3(-3+j*3,.1f,-.05f),.14f,new Color(.8f,.95f,1));j++;
  }
  ground.SetActive(false);Label("OWNED SF UI FRAMES - readability study",new Vector3(0,4,0),.11f);
  Render(camera,output+"/FrameReview.png");
  EditorSceneManager.SaveScene(scene,Root+"/AssetReview.unity");
  EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);AssetDatabase.SaveAssets();
  var result=new {scene=Root+"/AssetReview.unity",meshes,mainScene=previous.path};File.WriteAllText(output+"/unity-review.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
 }
}


