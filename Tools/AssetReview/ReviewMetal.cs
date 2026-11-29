using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class ReviewMetal {
 public static object Run(){
  const string root="Assets/Editor/_LocalAssetReview/PolyHavenMetal";AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  Texture2D Load(string name,bool linear=false,bool normal=false){var p=root+"/metal_plate_"+name+"_1k.jpg";var importer=(TextureImporter)AssetImporter.GetAtPath(p);importer.sRGBTexture=!linear;importer.isReadable=!normal;importer.maxTextureSize=1024;if(normal)importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(p);}
  var diffuse=Load("diff");var normal=Load("nor_gl",true,true);var metal=Load("metal",true);var rough=Load("rough",true);
  var packed=new Texture2D(metal.width,metal.height,TextureFormat.RGBA32,false,true);var m=metal.GetPixels();var r=rough.GetPixels();var pixels=new Color[m.Length];for(int i=0;i<m.Length;i++)pixels[i]=new Color(m[i].r,0,0,1-r[i].r);packed.SetPixels(pixels);packed.Apply();var packedPath=root+"/MetallicSmoothness.png";File.WriteAllBytes(packedPath,packed.EncodeToPNG());UnityEngine.Object.DestroyImmediate(packed);AssetDatabase.ImportAsset(packedPath);var pi=(TextureImporter)AssetImporter.GetAtPath(packedPath);pi.sRGBTexture=false;pi.SaveAndReimport();
  var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.SetTexture("_BaseMap",diffuse);material.SetTexture("_BumpMap",normal);material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(packedPath));material.EnableKeyword("_NORMALMAP");material.EnableKeyword("_METALLICSPECGLOSSMAP");material.SetFloat("_Smoothness",.55f);material.SetFloat("_BumpScale",.5f);material.mainTextureScale=Vector2.one*3;AssetDatabase.CreateAsset(material,root+"/MetalPlateReview.mat");
  var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
  for(int i=0;i<2;i++){var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name=i==0?"Uniform reference":"CC0 metal plate 1K";floor.transform.position=new Vector3(i==0?-1.8f:1.8f,0,0);floor.transform.localScale=new Vector3(3,.15f,3);if(i==1)floor.GetComponent<Renderer>().sharedMaterial=material;else{var flat=new Material(Shader.Find("Universal Render Pipeline/Lit"));flat.color=new Color(.22f,.27f,.32f);AssetDatabase.CreateAsset(flat,root+"/UniformReference.mat");floor.GetComponent<Renderer>().sharedMaterial=flat;}}
  var light=new GameObject("Key").AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.transform.rotation=Quaternion.Euler(45,-30,0);light.cullingMask=1<<31;
  var camera=new GameObject("Review Camera").AddComponent<Camera>();camera.transform.position=new Vector3(0,5,-6);camera.transform.LookAt(Vector3.zero);camera.fieldOfView=45;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.02f,.035f,.055f);camera.cullingMask=1<<31;foreach(var obj in scene.GetRootGameObjects())obj.layer=31;
  var rt=new RenderTexture(1440,900,24);var old=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes("C:/Users/GSS/Documents/Codex/2026-11-08/new-chat/AssetLab/MetalReview.png",image.EncodeToPNG());RenderTexture.active=old;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);
  EditorSceneManager.SaveScene(scene,"Assets/Editor/_LocalAssetReview/MetalReview.unity");EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);return new{sourceResolution=diffuse.width,packedResolution=metal.width,shader=material.shader.name,error=ShaderUtil.ShaderHasError(material.shader)};
 }
}
