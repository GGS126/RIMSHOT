using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Rimshot;
public static class VerifyStageEquipment
{
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    public static object Edit()
    {
        int checks=0;var publicArt=Resources.Load<GameObject>("StageEquipment/Equipment");var privateArt=Resources.Load<GameObject>("LocalStageArt/FactoryDressing");
        Check(publicArt&&privateArt,"Missing equipment prefabs");checks++;
        int triangles=0,renderers=0;
        foreach(var prefab in new[]{publicArt,privateArt})
        {
            Check(prefab.GetComponentsInChildren<Collider>(true).Length==0,"Art collider introduced");checks++;
            Check(prefab.GetComponentsInChildren<ParticleSystem>(true).Length==0&&prefab.GetComponentsInChildren<AudioSource>(true).Length==0,"Unexpected particle/audio component");checks++;
            Check(!AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(prefab),true).Any(p=>p.StartsWith("Assets/Editor")),"Editor resource dependency");checks++;
            foreach(var r in prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                Check(r.gameObject.layer==26&&r.enabled&&r.sharedMaterial&&r.sharedMaterial.shader.isSupported&&!ShaderUtil.ShaderHasError(r.sharedMaterial.shader),"Invalid renderer");checks++;
                triangles+=r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3;renderers++;
            }
        }
        Check(renderers==10&&triangles<25000,"Geometry budget exceeded");checks++;
        var lights=publicArt.GetComponentsInChildren<Light>(true);
        Check(lights.Length==1&&lights[0].shadows==LightShadows.None&&lights[0].cullingMask==(1<<26),"Lighting budget/mask changed");checks++;
        foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/_RIMSHOT/Resources/StageEquipment","Assets/_RIMSHOT/Resources/LocalStageArt"}))
        {
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));Check(texture.width<=1024&&texture.height<=1024,"Texture budget exceeded");checks++;
        }
        var eye=new Vector3(0,1.65f,0);var targets=UnityEngine.Object.FindObjectsByType<DrumPad>(FindObjectsSortMode.None).Select(p=>p.transform.position).Concat(new[]{GameObject.Find("PULSE CORE").transform.position}).ToArray();
        foreach(var prefab in new[]{publicArt,privateArt})
        {
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try{foreach(var target in targets)foreach(var r in instance.GetComponentsInChildren<MeshRenderer>()){float distance;var ray=new Ray(eye,(target-eye).normalized);Check(!r.bounds.IntersectRay(ray,out distance)||distance>Vector3.Distance(eye,target)-.05f,"Art blocks target center: "+r.name);checks++;}}
            finally{UnityEngine.Object.DestroyImmediate(instance);}
        }
        Check(UnityEngine.Object.FindObjectsByType<StageAssetDressing>(FindObjectsSortMode.None).Length==1,"Expected one loader");checks++;
        return new{passed=checks,triangles,renderers,centerSightLines=targets.Length,warning="Bounds checks do not replace Quest peripheral/FOV testing"};
    }
    public static object Play()
    {
        Check(EditorApplication.isPlaying,"Play Mode required");var root=GameObject.Find("Concert Arena");
        var equipment=root.transform.Find("Equipment");var factory=root.transform.Find("FactoryDressing");
        Check(equipment&&factory,"Equipment did not spawn");var before=root.GetComponentsInChildren<MeshRenderer>().Length;
        var battle=UnityEngine.Object.FindFirstObjectByType<BossBattle>();for(int i=0;i<3;i++)battle.Restart();
        Check(root.GetComponentsInChildren<MeshRenderer>().Length==before,"Restart duplicated equipment");
        Check(root.transform.Cast<Transform>().Count(t=>t.name=="Equipment")==1&&root.transform.Cast<Transform>().Count(t=>t.name=="FactoryDressing")==1,"Duplicate art layers");
        return new{passed=3,spawned=true,restarts=3,renderers=before,duplicates=0};
    }
}
