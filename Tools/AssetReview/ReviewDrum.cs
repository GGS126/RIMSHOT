using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class ReviewDrum {
 public static object Run(){
  const string root="Assets/Editor/_LocalAssetReview/KrokoDrum";
  var previous=SceneManager.GetActiveScene();var sourceRoot=GameObject.Find("Drum Kit (adjust height here)");
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
  Material Mat(string n,Color c,float metal){var path=root+"/Review_"+n+".mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(path);if(existing)return existing;var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=c;m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",.35f);AssetDatabase.CreateAsset(m,path);return m;}
  var chrome=Mat("Chrome",new Color(.5f,.58f,.66f),.8f);var shell=Mat("Shell",new Color(.055f,.07f,.09f),.4f);var head=Mat("Head",new Color(.85f,.82f,.74f),0);var brass=Mat("Brass",new Color(.77f,.51f,.16f),.7f);
  var group=new GameObject("Existing visual reference - no input components");
  if(sourceRoot){foreach(var mf in sourceRoot.GetComponentsInChildren<MeshFilter>()){var sourceRenderer=mf.GetComponent<MeshRenderer>();if(!sourceRenderer||!sourceRenderer.enabled||!mf.sharedMesh)continue;var copy=new GameObject(mf.name,typeof(MeshFilter),typeof(MeshRenderer));copy.transform.SetParent(group.transform,false);copy.transform.SetPositionAndRotation(mf.transform.position,mf.transform.rotation);copy.transform.localScale=mf.transform.lossyScale;copy.GetComponent<MeshFilter>().sharedMesh=mf.sharedMesh;copy.GetComponent<MeshRenderer>().sharedMaterials=sourceRenderer.sharedMaterials;}}
  var candidate=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(root+"/DrumKit.fbx"));candidate.name="Kroko model - original stock textures excluded";candidate.transform.rotation=Quaternion.Euler(0,-90,0);int empty=0;
  foreach(var mf in candidate.GetComponentsInChildren<MeshFilter>()){if(mf.sharedMesh.vertexCount==0){mf.gameObject.SetActive(false);empty++;continue;}var r=mf.GetComponent<Renderer>();r.sharedMaterials=r.sharedMaterials.Select(m=>{var n=m?m.name:"";return n=="Material.001"?shell:n=="Material.002"?head:n=="Material.004"?brass:chrome;}).ToArray();}
  void Place(GameObject go,float x){var rs=go.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();if(rs.Length==0)return;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);go.transform.localScale*=3.9f/Mathf.Max(b.size.x,b.size.z);b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);go.transform.position+=new Vector3(x,0,0)-new Vector3(b.center.x,b.min.y,b.center.z);}
  Place(group,-2.4f);Place(candidate,2.4f);
  void Label(string text,float x){var t=new GameObject(text).AddComponent<TextMesh>();t.text=text;t.fontSize=48;t.characterSize=.025f;t.anchor=TextAnchor.MiddleCenter;t.transform.position=new Vector3(x,3.2f,0);}
  Label("EXISTING DRUM VISUALS",-2.4f);Label("KROKO MODEL / OWN URP MATERIALS",2.4f);
  var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(0,-.1f,0);floor.transform.localScale=new Vector3(11,.12f,6);floor.GetComponent<Renderer>().sharedMaterial=Mat("Floor",new Color(.08f,.1f,.14f),0);
  var camera=new GameObject("Review Camera").AddComponent<Camera>();camera.transform.position=new Vector3(0,4,-10);camera.transform.LookAt(new Vector3(0,1.1f,0));camera.fieldOfView=48;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.02f,.035f,.055f);camera.cullingMask=1<<31;
  var light=new GameObject("Key").AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.transform.rotation=Quaternion.Euler(50,-25,0);light.cullingMask=1<<31;var fill=new GameObject("Fill").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=1;fill.transform.rotation=Quaternion.Euler(25,140,0);fill.cullingMask=1<<31;
  foreach(var obj in scene.GetRootGameObjects())foreach(var tr in obj.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=31;
  var output="C:/Users/GSS/Documents/Codex/2026-11-08/new-chat/AssetLab";var rt=new RenderTexture(1440,900,24);var old=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(output+"/DrumModelReview.png",image.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);
  var meshes=candidate.GetComponentsInChildren<MeshFilter>(true).Select(x=>x.sharedMesh).ToArray();var result=new{meshObjects=meshes.Length,emptyMeshes=empty,triangles=meshes.Sum(m=>m.triangles.Length/3),vertices=meshes.Sum(m=>m.vertexCount),materialSlots=candidate.GetComponentsInChildren<Renderer>().Sum(r=>r.sharedMaterials.Length),originalTexturesImported=0,mainSceneChanged=false};
  EditorSceneManager.SaveScene(scene,"Assets/Editor/_LocalAssetReview/DrumModelReview.unity");EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);AssetDatabase.SaveAssets();File.WriteAllText(output+"/drum-model-review.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
 }
}
