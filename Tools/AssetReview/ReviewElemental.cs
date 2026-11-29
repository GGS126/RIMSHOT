using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class ReviewElemental {
 public static object Run(){
  const string root="Assets/Editor/_LocalAssetReview/Elemental/Assets/PixPlays/ElementalBlastVFX";
  var prior=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
  var cam=new GameObject("Review Camera").AddComponent<Camera>();cam.transform.position=new Vector3(0,2,-11);cam.transform.LookAt(new Vector3(0,1.5f,0));cam.fieldOfView=42;cam.backgroundColor=new Color(.015f,.025f,.045f);cam.clearFlags=CameraClearFlags.SolidColor;cam.cullingMask=1<<31;
  var results=new System.Collections.Generic.List<object>();int i=0;
  foreach(var name in new[]{"WindBlast/Version_URP/WindBlast","FireBlast/Version_URP/FireBlast"}){
   var effect=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(root+"/"+name+".prefab"));effect.transform.position=new Vector3((i-.5f)*4,1.6f,0);effect.transform.localScale*=.8f;
   int missing=0;foreach(var t in effect.GetComponentsInChildren<Transform>(true))missing+=GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
   var systems=effect.GetComponentsInChildren<ParticleSystem>(true);foreach(var ps in systems){ps.gameObject.SetActive(true);ps.randomSeed=42;ps.Simulate(.14f,false,true,true);ps.Pause(false);}
   var renderers=effect.GetComponentsInChildren<Renderer>(true);var materials=renderers.SelectMany(x=>x.sharedMaterials).Where(x=>x).Distinct().ToArray();
   results.Add(new{name,systems=systems.Length,liveParticles=systems.Sum(x=>x.particleCount),missingScriptsRemovedOnReviewInstance=missing,materials=materials.Select(m=>new {m.name,shader=m.shader.name,supported=m.shader.isSupported,error=ShaderUtil.ShaderHasError(m.shader)}).ToArray()});
   var text=new GameObject(name).AddComponent<TextMesh>();text.transform.position=new Vector3((i-.5f)*4,-.1f,-.5f);text.text=System.IO.Path.GetFileName(name);text.fontSize=48;text.characterSize=.023f;text.anchor=TextAnchor.MiddleCenter;i++;
  }
  foreach(var obj in scene.GetRootGameObjects())foreach(var tr in obj.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=31;
  var output="C:/Users/GSS/Documents/Codex/2026-11-08/new-chat/AssetLab";var rt=new RenderTexture(1440,900,24);var old=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var png=new Texture2D(1440,900,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,1440,900),0,0);png.Apply();File.WriteAllBytes(output+"/ElementalReview.png",png.EncodeToPNG());RenderTexture.active=old;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(png);UnityEngine.Object.DestroyImmediate(rt);
  EditorSceneManager.SaveScene(scene,"Assets/Editor/_LocalAssetReview/ElementalReview.unity");EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(prior);File.WriteAllText(output+"/elemental-review.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));return results;
 }
}
