using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Rimshot;

public static class BuildStageEquipment
{
    const string Public="Assets/_RIMSHOT/Resources/StageEquipment";
    const string Private="Assets/_RIMSHOT/Resources/LocalStageArt";
    const string Lab="Assets/Editor/_LocalAssetReview";
    const string Output="C:/Users/GSS/Documents/Codex/2026-11-08/new-chat/AssetLab";
    static readonly Dictionary<string,Texture2D> textures=new();
    public static object Run()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(!scene.path.EndsWith("DrumPrototype.unity")||scene.isDirty)throw new Exception("Expected clean DrumPrototype");
        var arena=GameObject.Find("Concert Arena");
        if(arena.GetComponent<StageAssetDressing>())throw new Exception("Equipment already configured");
        Directory.CreateDirectory(Public);Directory.CreateDirectory(Private);AssetDatabase.Refresh();
        Capture("Stage-Before.png");
        var equipment=new GameObject("Public Concert Equipment");
        var structure=new GameObject("Factory Stage Structures");
        try
        {
            var speakerSource=AssetDatabase.LoadAssetAtPath<GameObject>(Lab+"/Speaker/Speaker.fbx");
            var speakerMesh=Bake(speakerSource.GetComponentsInChildren<MeshFilter>(),Quaternion.Euler(0,270,0),"Speaker",Public,true);
            var speakerMat=Material("Speaker PBR",Public,new Color(.62f,.68f,.75f),.22f,.24f);
            speakerMat.SetTexture("_BaseMap",CopyTexture(Lab+"/Speaker/Base_color.png",Public,false));
            speakerMat.SetTexture("_BumpMap",CopyTexture(Lab+"/Speaker/Normal_DirectX.png",Public,true,true));
            speakerMat.SetFloat("_BumpScale",.55f);speakerMat.EnableKeyword("_NORMALMAP");
            var metal=CopyTexture(Lab+"/Speaker/Metallic.png",Public,false,false,true);
            var rough=CopyTexture(Lab+"/Speaker/Roughness.png",Public,false,false,true);
            var packed=new Texture2D(metal.width,metal.height,TextureFormat.RGBA32,false,true);var m=metal.GetPixels();var r=rough.GetPixels();
            var values=new Color[m.Length];for(int i=0;i<m.Length;i++)values[i]=new Color(m[i].r,0,0,1-r[i].r);
            packed.SetPixels(values);packed.Apply();var packedPath=Public+"/SpeakerMetalSmooth.png";File.WriteAllBytes(packedPath,packed.EncodeToPNG());UnityEngine.Object.DestroyImmediate(packed);
            AssetDatabase.ImportAsset(packedPath);var pi=(TextureImporter)AssetImporter.GetAtPath(packedPath);pi.sRGBTexture=false;pi.maxTextureSize=1024;pi.SaveAndReimport();
            speakerMat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(packedPath));speakerMat.EnableKeyword("_METALLICSPECGLOSSMAP");
            AssetDatabase.DeleteAsset(Public+"/Metallic.png");AssetDatabase.DeleteAsset(Public+"/Roughness.png");
            Place("Front Left PA",equipment.transform,speakerMesh,speakerMat,new Vector3(-2.35f,.12f,3.9f),1.8f,Quaternion.Euler(0,12,0));
            Place("Front Right PA",equipment.transform,speakerMesh,speakerMat,new Vector3(2.35f,.12f,3.9f),1.8f,Quaternion.Euler(0,-12,0));
            Place("Rear Left PA",equipment.transform,speakerMesh,speakerMat,new Vector3(-4.8f,2.2f,6.5f),1.35f,Quaternion.Euler(0,20,0));
            Place("Rear Right PA",equipment.transform,speakerMesh,speakerMat,new Vector3(4.8f,2.2f,6.5f),1.35f,Quaternion.Euler(0,-20,0));

            var floorMat=Material("Metal Stage Floor",Public,new Color(.38f,.44f,.5f),.45f,.3f);
            floorMat.SetTexture("_BaseMap",CopyTexture(Lab+"/PolyHavenMetal/metal_plate_diff_1k.jpg",Public,false));
            floorMat.SetTexture("_BumpMap",CopyTexture(Lab+"/PolyHavenMetal/metal_plate_nor_gl_1k.jpg",Public,true));
            floorMat.SetTexture("_MetallicGlossMap",CopyTexture(Lab+"/PolyHavenMetal/MetallicSmoothness.png",Public,false,false,true));
            floorMat.EnableKeyword("_NORMALMAP");floorMat.EnableKeyword("_METALLICSPECGLOSSMAP");floorMat.SetFloat("_BumpScale",.35f);floorMat.mainTextureScale=new Vector2(4,4);
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Textured Performance Deck";UnityEngine.Object.DestroyImmediate(floor.GetComponent<Collider>());floor.transform.SetParent(equipment.transform,false);floor.transform.localPosition=new Vector3(0,.018f,.65f);floor.transform.localScale=new Vector3(4.0f,.016f,4.2f);Configure(floor.GetComponent<MeshRenderer>(),floorMat);

            var support=Factory("P_en_MetalSupport_01_01.prefab","Support");
            var beam=Factory("P_en_MetalSupport_01_03.prefab","Beam");
            var pipe=Factory("P_en_pipe_01_02.prefab","Pipe");
            // Truss is outside the central playing corridor; geometry uses LOD2 only.
            Place("Rear Overhead Steel",structure.transform,beam.mesh,beam.material,new Vector3(0,5.9f,7.7f),9.8f,Quaternion.Euler(0,90,0),false);
            Place("Left Steel Tower",structure.transform,support.mesh,support.material,new Vector3(-5.2f,3.2f,7.6f),5.4f,Quaternion.Euler(90,0,0),false);
            Place("Right Steel Tower",structure.transform,support.mesh,support.material,new Vector3(5.2f,3.2f,7.6f),5.4f,Quaternion.Euler(90,0,0),false);
            Place("Left Utility Pipe",structure.transform,pipe.mesh,pipe.material,new Vector3(-3.6f,.4f,4.6f),3.5f,Quaternion.identity,false);
            Place("Right Utility Pipe",structure.transform,pipe.mesh,pipe.material,new Vector3(3.6f,.4f,4.6f),3.5f,Quaternion.identity,false);
            foreach(var t in structure.transform.Cast<Transform>().Where(t=>t.name.Contains("Steel")))t.localScale=new Vector3(t.localScale.x*.24f,t.localScale.y*.24f,t.localScale.z);
            var light=new GameObject("Equipment Key - no shadows").AddComponent<Light>();light.transform.SetParent(equipment.transform,false);light.type=LightType.Spot;light.range=15;light.spotAngle=115;light.innerSpotAngle=70;light.intensity=14;light.transform.position=new Vector3(0,5.4f,.4f);light.color=new Color(.8f,.89f,1f);light.shadows=LightShadows.None;light.cullingMask=1<<26;light.transform.LookAt(new Vector3(0,1.4f,5.5f));
            foreach(var root in new[]{equipment,structure})foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=26;
            var results=new {renderers=equipment.GetComponentsInChildren<MeshRenderer>().Length+structure.GetComponentsInChildren<MeshRenderer>().Length,triangles=new[]{equipment,structure}.Sum(g=>g.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3)),colliders=equipment.GetComponentsInChildren<Collider>().Length+structure.GetComponentsInChildren<Collider>().Length,lights=1,factoryLod=2};
            AssetDatabase.SaveAssets();PrefabUtility.SaveAsPrefabAsset(equipment,Public+"/Equipment.prefab");PrefabUtility.SaveAsPrefabAsset(structure,Private+"/FactoryDressing.prefab");
            Capture("Stage-After.png");
            File.WriteAllText(Output+"/stage-equipment.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));
            UnityEngine.Object.DestroyImmediate(equipment);UnityEngine.Object.DestroyImmediate(structure);
            Undo.AddComponent<StageAssetDressing>(arena);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            return results;
        }
        finally{if(equipment)UnityEngine.Object.DestroyImmediate(equipment);if(structure)UnityEngine.Object.DestroyImmediate(structure);}
    }
    static Texture2D CopyTexture(string input,string destination,bool normal,bool flipGreen=false,bool linear=false)
    {
        if(textures.TryGetValue(input,out var existing))return existing;
        var path=destination+"/"+Path.GetFileName(input);if(!File.Exists(path)){File.Copy(input,path);AssetDatabase.ImportAsset(path);}
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.maxTextureSize=1024;importer.isReadable=linear;importer.sRGBTexture=!normal&&!linear;importer.mipmapEnabled=true;
        if(normal){importer.textureType=TextureImporterType.NormalMap;importer.flipGreenChannel=flipGreen;}
        importer.SaveAndReimport();var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);textures[input]=texture;return texture;
    }
    static Material Material(string name,string root,Color color,float metallic,float smoothness)
    {
        var path=root+"/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
        material.color=color;material.SetFloat("_Metallic",metallic);material.SetFloat("_Smoothness",smoothness);material.SetFloat("_EnvironmentReflections",0);material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");material.enableInstancing=true;EditorUtility.SetDirty(material);return material;
    }
    static (Mesh mesh,Material material) Factory(string filename,string name)
    {
        var path=Lab+"/Factory/Assets/ScansFactory/AbandonedFactory_URP/Prefabs/Props/"+filename;var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var parts=source.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name.EndsWith("LOD2")).ToArray();if(parts.Length!=1)throw new Exception("Expected one LOD2 mesh "+name);
        var mesh=Bake(parts,Quaternion.identity,name,Private,false);var original=parts[0].GetComponent<Renderer>().sharedMaterial;var mat=Material(name+" Industrial",Private,new Color(.65f,.73f,.8f),.3f,.27f);
        foreach(var property in new[]{"_BaseMap","_BumpMap"}){var texture=original.GetTexture(property) as Texture2D;if(texture)mat.SetTexture(property,CopyTexture(AssetDatabase.GetAssetPath(texture),Private,property=="_BumpMap"));}
        mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.45f);return(mesh,mat);
    }
    static Mesh Bake(IEnumerable<MeshFilter> source,Quaternion rotation,string name,string root,bool bottom)
    {
        var mesh=new Mesh{name=name};mesh.CombineMeshes(source.SelectMany(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Select(s=>new CombineInstance{mesh=f.sharedMesh,subMeshIndex=s,transform=Matrix4x4.Rotate(rotation)*f.transform.localToWorldMatrix})).ToArray(),true,true);mesh.RecalculateBounds();
        var b=mesh.bounds;var size=Mathf.Max(b.size.x,Mathf.Max(b.size.y,b.size.z));var center=bottom?new Vector3(b.center.x,b.min.y,b.center.z):b.center;var vertices=mesh.vertices;for(int i=0;i<vertices.Length;i++)vertices[i]=(vertices[i]-center)/size;mesh.vertices=vertices;mesh.RecalculateBounds();
        var path=root+"/"+name+".asset";var previous=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(previous){EditorUtility.CopySerialized(mesh,previous);EditorUtility.SetDirty(previous);UnityEngine.Object.DestroyImmediate(mesh);return previous;}AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    static GameObject Place(string name,Transform parent,Mesh mesh,Material material,Vector3 position,float size,Quaternion rotation,bool bottom=true)
    {
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.transform.SetLocalPositionAndRotation(position,rotation);go.transform.localScale=Vector3.one*size;go.GetComponent<MeshFilter>().sharedMesh=mesh;Configure(go.GetComponent<MeshRenderer>(),material);return go;
    }
    static void Configure(MeshRenderer renderer,Material material){renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;}
    static void Capture(string filename)
    {
        var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.enabled).ToArray();var features=AssetDatabase.FindAssets("t:UniversalRendererData").Select(g=>AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(g))).SelectMany(r=>r.rendererFeatures).Where(f=>f&&f.isActive&&f.GetType().Name=="ScreenSpaceAmbientOcclusion").ToArray();

        var go=new GameObject("Temporary Equipment Preview");var camera=go.AddComponent<Camera>();var old=RenderTexture.active;var rt=new RenderTexture(1600,1000,24);var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);
        try{foreach(var c in canvases)c.enabled=false;foreach(var f in features)f.SetActive(false);camera.transform.position=new Vector3(0,1.7f,-1.6f);camera.transform.LookAt(new Vector3(0,2.5f,5.8f));camera.fieldOfView=75;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.012f,.018f,.035f);camera.allowHDR=false;camera.allowMSAA=false;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();File.WriteAllBytes(Output+"/"+filename,image.EncodeToPNG());}
        finally{foreach(var c in canvases)c.enabled=true;foreach(var f in features)f.SetActive(true);RenderTexture.active=old;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(go);}
    }
}
