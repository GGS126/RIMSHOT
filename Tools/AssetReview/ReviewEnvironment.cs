using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using Newtonsoft.Json.Linq;
public static class ReviewEnvironment {
 public static object Run(string inputPath){
  var data=JObject.Parse(File.ReadAllText(inputPath));string root=(string)data["root"],output=(string)data["output"];var paths=data["models"].Values<string>().ToArray();
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  var converted=new System.Collections.Generic.List<object>();
  foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{root})){
   var path=AssetDatabase.GUIDToAssetPath(guid);var mat=AssetDatabase.LoadAssetAtPath<Material>(path);var so=new SerializedObject(mat);var tex=so.FindProperty("m_SavedProperties.m_TexEnvs");var textures=new System.Collections.Generic.Dictionary<string,Texture>();
   for(int i=0;i<tex.arraySize;i++){var item=tex.GetArrayElementAtIndex(i);textures[item.FindPropertyRelative("first").stringValue]=item.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;}
   Texture Find(params string[] names){foreach(var n in names)if(textures.TryGetValue(n,out var t)&&t)return t;return null;}
   var baseTex=Find("_BaseColorMap","_BaseMap","_MainTex","_Diffuse");var normal=Find("_NormalMap","_BumpMap");var mask=Find("_MaskMap","_MetallicGlossMap");
   mat.shader=Shader.Find("Universal Render Pipeline/Lit");mat.SetTexture("_BaseMap",baseTex);mat.SetColor("_BaseColor",Color.white);mat.SetFloat("_Smoothness",.3f);
   if(normal){mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");}if(mask){mat.SetTexture("_MetallicGlossMap",mask);mat.EnableKeyword("_METALLICSPECGLOSSMAP");}EditorUtility.SetDirty(mat);converted.Add(new{path,baseMap=baseTex?baseTex.name:null,normalMap=normal?normal.name:null});
  }
  foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{root})){var p=AssetDatabase.GUIDToAssetPath(guid);if(AssetImporter.GetAtPath(p) is TextureImporter importer && importer.maxTextureSize>1024){importer.maxTextureSize=1024;importer.SaveAndReimport();}}
  var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);var stats=new System.Collections.Generic.List<object>();int index=0;
  foreach(var path in paths){
   var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!prefab)throw new Exception("Missing model "+path);var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);var rs=go.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
   float largest=Mathf.Max(b.size.x,b.size.y,b.size.z);go.transform.localScale*=2.4f/Mathf.Max(largest,.001f);b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);float x=(index%3-1)*3.2f;float y=paths.Length>3?(index<3?1.3f:-1.9f):0;go.transform.position+=new Vector3(x,y,0)-new Vector3(b.center.x,b.min.y,b.center.z);
   foreach(var t in go.GetComponentsInChildren<Transform>(true))GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
   var label=new GameObject(go.name).AddComponent<TextMesh>();label.transform.position=new Vector3(x,y-.3f,-1.4f);label.text=Path.GetFileNameWithoutExtension(path);label.fontSize=48;label.characterSize=.018f;label.anchor=TextAnchor.MiddleCenter;
   var meshes=go.GetComponentsInChildren<MeshFilter>(true).Select(m=>m.sharedMesh).Concat(go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(m=>m.sharedMesh)).Where(m=>m).ToArray();stats.Add(new{path,trianglesAllMeshInstances=meshes.Sum(m=>m.triangles.Length/3),renderers=rs.Length,materialSlots=rs.Sum(r=>r.sharedMaterials.Length),originalBounds=b.size.ToString(),missingMaterials=rs.Sum(r=>r.sharedMaterials.Count(m=>!m))});index++;
  }
  var camera=new GameObject("Review Camera").AddComponent<Camera>();camera.transform.position=new Vector3(0,2,-13);camera.transform.LookAt(new Vector3(0,1,0));camera.fieldOfView=42;camera.backgroundColor=new Color(.025f,.04f,.065f);camera.clearFlags=CameraClearFlags.SolidColor;camera.cullingMask=1<<31;
  var light=new GameObject("Review Key").AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.transform.rotation=Quaternion.Euler(40,-25,0);light.cullingMask=1<<31;
  var fill=new GameObject("Review Fill").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.7f;fill.transform.rotation=Quaternion.Euler(20,140,0);fill.cullingMask=1<<31;
  foreach(var obj in scene.GetRootGameObjects())foreach(var t in obj.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
  string outDir="C:/Users/GSS/Documents/Codex/2026-11-08/new-chat/AssetLab";var rt=new RenderTexture(1440,900,24);var old=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(outDir+"/"+output+".png",image.EncodeToPNG());RenderTexture.active=old;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);
  EditorSceneManager.SaveScene(scene,"Assets/Editor/_LocalAssetReview/"+output+".unity");EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);AssetDatabase.SaveAssets();var result=new{stats,convertedMaterials=converted};File.WriteAllText(outDir+"/"+output+".json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
 }
}
