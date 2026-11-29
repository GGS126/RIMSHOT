using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class CompactImpactReview {
 public static object Run(){
  const string source="Assets/Editor/_LocalAssetReview/Slash/Assets/Free Slash VFX/Prefabs/Impact.prefab";
  var stage=EditorSceneManager.NewPreviewScene();var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(source),stage);
  instance.name="Compact Impact - review candidate";instance.transform.localScale=Vector3.one*.08f;
  var systems=instance.GetComponentsInChildren<ParticleSystem>(true);
  foreach(var ps in systems){var main=ps.main;main.maxParticles=24;main.startLifetimeMultiplier*=.6f;main.loop=false;main.startColor=new Color(1,.7f,.25f,.65f);if(ps.name.Contains("Streched"))ps.gameObject.SetActive(false);}
  var path="Assets/Editor/_LocalAssetReview/CompactImpactReview.prefab";PrefabUtility.SaveAsPrefabAsset(instance,path);
  var result=new{prefab=path,scale=.08f,activeSystems=systems.Count(p=>p.gameObject.activeSelf),maxTotalActiveParticles=systems.Where(p=>p.gameObject.activeSelf).Sum(p=>p.main.maxParticles),lifetimeMax=systems.Where(p=>p.gameObject.activeSelf).Max(p=>p.main.startLifetime.constantMax),lights=instance.GetComponentsInChildren<Light>(true).Length};
  EditorSceneManager.ClosePreviewScene(stage);return result;
 }
}
