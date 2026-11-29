using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Rimshot;

// Editor authoring tool. Only visual meshes are baked from the licensed model;
// original stock textures, scripts, colliders and source placement are not imported.
public static class ApplyKrokoDrums
{
    const string Source = "Assets/Editor/_LocalAssetReview/KrokoDrum/DrumKit.fbx";
    const string Root = "Assets/_RIMSHOT/Art/KrokoDrums";
    const string Shots = "C:/Users/GSS/Documents/Codex/2026-11-08/new-chat/AssetLab";
    static GameObject source;
    static Material shell, chrome, head, brass;

    public static object Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Exit Play Mode first.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!scene.path.EndsWith("DrumPrototype.unity") || scene.isDirty)
            throw new Exception("Expected clean DrumPrototype scene.");
        source = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
        if (!source) throw new Exception("Download Kroko.blend CC BY model before baking.");
        Directory.CreateDirectory(Root);
        AssetDatabase.Refresh();
        shell = MakeMaterial("Midnight Lacquer", new Color(.025f,.055f,.085f), .3f, .44f);
        chrome = MakeMaterial("Brushed Chrome", new Color(.57f,.64f,.71f), .65f, .36f);
        head = MakeMaterial("Coated Ivory", new Color(.76f,.77f,.73f), 0, .18f);
        brass = MakeMaterial("Satin Bronze", new Color(.78f,.49f,.16f), .45f, .32f);
        var pads = UnityEngine.Object.FindObjectsByType<DrumPad>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (pads.Length != 7) throw new Exception("Expected seven existing pads.");
        if (pads.Any(p => p.transform.Find("Hybrid Instrument/Kroko Visual")))
            throw new Exception("Skin already applied; restore baseline before rebaking.");
        Capture(pads, "Drums-Before.png");
        var stats = new List<object>();
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Apply Kroko drum visuals");
        foreach (var pad in pads)
        {
            var hybrid = pad.transform.Find("Hybrid Instrument");
            var impact = hybrid.Find("Impact Surface");
            if (!hybrid || !impact) throw new Exception("Missing existing visual rig: " + pad.name);
            var radius = new SerializedObject(pad).FindProperty("radius").floatValue;
            var modelRoot = new GameObject("Kroko Visual");
            Undo.RegisterCreatedObjectUndo(modelRoot,"New drum visual");
            modelRoot.transform.SetParent(hybrid,false);
            var oldNames = new[]{"Drum Shell", "Rims, Lugs and Stand", "Coated Drum Head", "Cymbal and Bell", "Lower Hi-Hat"};
            // Preserve the original meshes in the scene for rollback; guidance and labels stay live.
            var originals = hybrid.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r=>oldNames.Contains(r.name)).ToArray();
            foreach (var r in originals) { Undo.RecordObject(r,"Preserve prior renderer"); r.enabled=false; }
            var cymbal = pad.Instrument is DrumType.HiHat or DrumType.Crash or DrumType.LeftCrash;
            if (cymbal)
            {
                var mesh = BakeCymbal(radius);
                AddMesh("Kroko Bronze Cymbal",impact,mesh,brass);
                if (pad.Instrument == DrumType.HiHat)
                {
                    var lower = AddMesh("Kroko Lower Hi-Hat",modelRoot.transform,mesh,brass);
                    lower.transform.localPosition=Vector3.down*.019f;
                }
            }
            else
            {
                int part = pad.Instrument == DrumType.Tom1 ? 9 : pad.Instrument == DrumType.Tom2 ? 12 : 3;
                float depth = pad.Instrument == DrumType.Snare ? .09f : pad.Instrument == DrumType.Kick ? .065f : .12f;
                var meshes = BakeDrum(part,radius,depth,pad.Instrument.ToString());
                AddMesh("Kroko Lacquer Shell",modelRoot.transform,meshes[0],shell);
                AddMesh("Kroko Rims and Lugs",modelRoot.transform,meshes[1],chrome);
                AddMesh("Kroko Coated Head",impact,meshes[2],head);
            }
            // Reuse only the lower stand triangles, preserving the authored floor height.
            var hardware = originals.FirstOrDefault(r=>r.name=="Rims, Lugs and Stand");
            if (hardware)
            {
                var lower = StandOnly(hardware.GetComponent<MeshFilter>().sharedMesh);
                if(lower.triangles.Length>0) AddMesh("Retained Adjustable Stand",modelRoot.transform,SaveMesh(lower,pad.Instrument+" Stand"),chrome);
            }
            var all = modelRoot.GetComponentsInChildren<MeshFilter>().Concat(impact.GetComponentsInChildren<MeshFilter>().Where(m=>m.name.StartsWith("Kroko"))).ToArray();
            stats.Add(new {instrument=pad.Instrument.ToString(),radius,triangles=all.Sum(m=>m.sharedMesh.triangles.Length/3),renderers=all.Length});
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Capture(pads,"Drums-After.png");
        File.WriteAllText(Shots+"/drum-application.json",Newtonsoft.Json.JsonConvert.SerializeObject(stats,Newtonsoft.Json.Formatting.Indented));
        return stats;
    }

    static Material MakeMaterial(string name, Color color, float metal, float smooth)
    {
        var path=Root+"/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material) { material=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material,path); }
        material.color=color; material.SetFloat("_Metallic",metal); material.SetFloat("_Smoothness",smooth);
        material.SetFloat("_EnvironmentReflections",0);material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        material.enableInstancing=true; EditorUtility.SetDirty(material); return material;
    }
    static MeshFilter Part(string name)=>source.GetComponentsInChildren<MeshFilter>(true).Single(m=>m.name==name);
    static string Cylinder(int n)=>n==0?"Cylinder":"Cylinder."+n.ToString("000");
    static Mesh[] BakeDrum(int n,float radius,float depth,string id)
    {
        var body=Part(Cylinder(n)); var rim=Part(Cylinder(n+1)); var skin=Part(Cylinder(n+2));
        var lug=Part(n==3?"Cube.001":n==9?"Cube.003":"Cube.004");
        var frame=Matrix4x4.Rotate(Quaternion.Euler(-90,0,0)*Quaternion.Inverse(body.transform.rotation))*Matrix4x4.Translate(-body.transform.position);
        var points=skin.sharedMesh.vertices.Select(v=>frame.MultiplyPoint3x4(skin.transform.localToWorldMatrix.MultiplyPoint3x4(v))).ToArray();
        float r=points.Max(v=>new Vector2(v.x,v.z).magnitude),top=points.Max(v=>v.y);
        var bodyPoints=body.sharedMesh.vertices.Select(v=>frame.MultiplyPoint3x4(body.transform.localToWorldMatrix.MultiplyPoint3x4(v))).ToArray();
        float min=bodyPoints.Min(v=>v.y),h=Mathf.Max(.001f,top-min);
        var normalise=Matrix4x4.Scale(new Vector3(radius/r,depth/h,radius/r))*Matrix4x4.Translate(Vector3.down*top)*frame;
        return new[]{Merge(new[]{body},normalise,id+" Shell"),Merge(new[]{rim,lug},normalise,id+" Hardware"),Merge(new[]{skin},normalise,id+" Head")};
    }
    static Mesh BakeCymbal(float radius)
    {
        var cym=Part("Cylinder.018");
        var frame=Matrix4x4.Rotate(Quaternion.Euler(-90,0,0)*Quaternion.Inverse(cym.transform.rotation))*Matrix4x4.Translate(-cym.transform.position);
        var points=cym.sharedMesh.vertices.Select(v=>frame.MultiplyPoint3x4(cym.transform.localToWorldMatrix.MultiplyPoint3x4(v))).ToArray();
        float r=points.Max(v=>new Vector2(v.x,v.z).magnitude);
        float edge=points.Where(v=>new Vector2(v.x,v.z).magnitude>r*.8f).Average(v=>v.y);
        var map=Matrix4x4.Scale(new Vector3(radius/r,.65f*radius/r,radius/r))*Matrix4x4.Translate(Vector3.down*edge)*frame;
        return Merge(new[]{cym},map,"Cymbal "+radius.ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
    }
    static Mesh Merge(MeshFilter[] parts,Matrix4x4 map,string name)
    {
        var mesh=new Mesh{name=name};
        mesh.CombineMeshes(parts.SelectMany(p=>Enumerable.Range(0,p.sharedMesh.subMeshCount).Select(s=>new CombineInstance{mesh=p.sharedMesh,subMeshIndex=s,transform=map*p.transform.localToWorldMatrix})).ToArray(),true,true);
        mesh.RecalculateBounds();return SaveMesh(mesh,name);
    }
    static Mesh SaveMesh(Mesh mesh,string name)
    {
        var path=Root+"/"+name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved){EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(saved);return saved;}
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    static Mesh StandOnly(Mesh original)
    {
        var mesh=UnityEngine.Object.Instantiate(original);var vertices=mesh.vertices;var indices=mesh.triangles;var kept=new List<int>();
        for(int i=0;i<indices.Length;i+=3) if(Mathf.Max(vertices[indices[i]].y,Mathf.Max(vertices[indices[i+1]].y,vertices[indices[i+2]].y)) < -.02f && (Mathf.Min(vertices[indices[i]].y,Mathf.Min(vertices[indices[i+1]].y,vertices[indices[i+2]].y)) < -.20f || new[]{indices[i],indices[i+1],indices[i+2]}.All(k=>new Vector2(vertices[k].x,vertices[k].z).magnitude<.025f))) {kept.Add(indices[i]);kept.Add(indices[i+1]);kept.Add(indices[i+2]);}
        mesh.subMeshCount=1;mesh.SetTriangles(kept,0);mesh.RecalculateBounds();return mesh;
    }
    static GameObject AddMesh(string name,Transform parent,Mesh mesh,Material mat)
    {
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));Undo.RegisterCreatedObjectUndo(go,"Add visual mesh");go.transform.SetParent(parent,false);
        go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return go;
    }
    static void Capture(DrumPad[] pads,string filename)
    {
        // Preview real scene geometry using an isolated culling layer, restoring all state.
        var layers=new Dictionary<GameObject,int>();
        var go=new GameObject("Temporary Drum Review Camera");var camera=go.AddComponent<Camera>();
        var lightGo=new GameObject("Temporary Drum Review Light");var light=lightGo.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.5f;light.transform.rotation=Quaternion.Euler(35,-25,0);light.cullingMask=1<<30;
        var features=AssetDatabase.FindAssets("t:UniversalRendererData").Select(g=>AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(g))).SelectMany(r=>r.rendererFeatures).Where(f=>f && f.isActive && f.GetType().Name=="ScreenSpaceAmbientOcclusion").ToArray(); foreach(var feature in features)feature.SetActive(false);
        var oldActive=RenderTexture.active;var rt=new RenderTexture(1600,1000,24);var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);
        try {
            foreach(var p in pads)foreach(var t in p.GetComponentsInChildren<Transform>(true)){layers[t.gameObject]=t.gameObject.layer;t.gameObject.layer=30;}
            var center=pads.Aggregate(Vector3.zero,(a,p)=>a+p.transform.position)/pads.Length;
            camera.transform.position=center+new Vector3(0,.8f,-1.35f);camera.transform.LookAt(center+Vector3.down*.18f);camera.fieldOfView=65;camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.018f,.025f,.04f);camera.allowHDR=false;camera.allowMSAA=false;
            camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();File.WriteAllBytes(Shots+"/"+filename,image.EncodeToPNG());
        } finally {foreach(var feature in features)feature.SetActive(true);foreach(var pair in layers)pair.Key.layer=pair.Value;RenderTexture.active=oldActive;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(lightGo);}
    }
}
