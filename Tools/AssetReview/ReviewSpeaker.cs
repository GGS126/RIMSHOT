using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class ReviewSpeaker {
 public static object Run(){
  const string root="Assets/Editor/_LocalAssetReview/Speaker";
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
  var mat=AssetDatabase.LoadAssetAtPath<Material>(root+"/SpeakerURP.mat")??new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(root+"/Base_color.png");if(!AssetDatabase.Contains(mat))AssetDatabase.CreateAsset(mat,root+"/SpeakerURP.mat");
  var info=new System.Collections.Generic.List<object>();int i=0;
  foreach(var n in new[]{"Speaker"}){
   var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(root+"/"+n+".fbx"));
   go.transform.rotation=Quaternion.Euler(0,270,0);var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs){b.Encapsulate(r.bounds);r.sharedMaterials=r.sharedMaterials.Select(_=>mat).ToArray();}
   go.transform.localScale*=Mathf.Min(2.1f/b.size.y,2.2f/b.size.x);b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
   float x=0;float y=0;go.transform.position+=new Vector3(x,y,0)-new Vector3(b.center.x,b.min.y,b.center.z);
   var label=new GameObject(n).AddComponent<TextMesh>();label.transform.position=new Vector3(x,y-.3f,-1);label.fontSize=48;label.characterSize=.02f;label.anchor=TextAnchor.MiddleCenter;label.text=n;
   var meshes=go.GetComponentsInChildren<MeshFilter>().Select(m=>m.sharedMesh).Concat(go.GetComponentsInChildren<SkinnedMeshRenderer>().Select(m=>m.sharedMesh)).Where(m=>m).Distinct().ToArray();
   info.Add(new{name=n,triangles=meshes.Sum(m=>m.triangles.Length/3),vertices=meshes.Sum(m=>m.vertexCount),renderers=rs.Length,animations=AssetDatabase.LoadAllAssetsAtPath(root+"/"+n+".fbx").OfType<AnimationClip>().Count()});i++;
  }
  var camera=new GameObject("Review Camera").AddComponent<Camera>();camera.transform.position=new Vector3(0,1.4f,-6);camera.transform.LookAt(new Vector3(0,1,0));camera.backgroundColor=new Color(.03f,.04f,.065f);camera.clearFlags=CameraClearFlags.SolidColor;camera.fieldOfView=40;camera.cullingMask=1<<31;
  var light=new GameObject("Key").AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.transform.rotation=Quaternion.Euler(35,-25,0);light.cullingMask=1<<31;
  foreach(var o in scene.GetRootGameObjects())foreach(var t in o.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
  var output="C:/Users/GSS/Documents/Codex/2026-11-08/new-chat/AssetLab";
  var rt=new RenderTexture(1440,900,24);var old=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(output+"/SpeakerReview.png",image.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);
  EditorSceneManager.SaveScene(scene,"Assets/Editor/_LocalAssetReview/SpeakerReview.unity");EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);AssetDatabase.SaveAssets();File.WriteAllText(output+"/speaker-review.json",Newtonsoft.Json.JsonConvert.SerializeObject(info,Newtonsoft.Json.Formatting.Indented));return info;
 }
}
