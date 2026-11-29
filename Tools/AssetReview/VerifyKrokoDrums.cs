using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using Rimshot;

public static class VerifyKrokoDrums
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    public static object Edit()
    {
        int checks=0;var pads=UnityEngine.Object.FindObjectsByType<DrumPad>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        Check(pads.Length==7&&pads.Select(p=>p.Instrument).Distinct().Count()==7,"Seven unique pads required");checks++;
        foreach(var pad in pads)
        {
            var root=pad.transform.Find("Hybrid Instrument");var surface=root.Find("Impact Surface");var model=root.Find("Kroko Visual");
            Check(model && surface,"Missing visual rig "+pad.name);checks++;
            var p=new SerializedObject(pad);var i=new SerializedObject(pad.GetComponent<DrumImpact>());
            Check(p.FindProperty("surfaceRenderer").objectReferenceValue==surface.Find("Note and Strike Accent").GetComponent<Renderer>(),"Guide reference changed");checks++;
            Check(i.FindProperty("pad").objectReferenceValue==pad && i.FindProperty("marker").objectReferenceValue==pad.transform.Find("Strike Flash"),"Hit references changed");checks++;
            var cym=pad.Instrument is DrumType.Crash or DrumType.LeftCrash or DrumType.HiHat;
            Check(i.FindProperty(cym?"cymbalSurface":"headVisual").objectReferenceValue==surface,"Animation target changed");checks++;
            var skin=surface.GetComponentsInChildren<MeshFilter>(true).Single(m=>m.name.StartsWith("Kroko"));var r=p.FindProperty("radius").floatValue;
            var verts=skin.sharedMesh.vertices;float radial=verts.Max(v=>new Vector2(v.x,v.z).magnitude);
            Check(Mathf.Abs(radial-r)<.0001f,"Head/cymbal radius mismatch "+pad.name);checks++;
            if(!cym){Check(Mathf.Abs(verts.Max(v=>v.y))<.0001f,"Head exceeds hit plane "+pad.name);checks++;}
            Check(model.GetComponentsInChildren<Collider>(true).Length==0 && surface.GetComponentsInChildren<Collider>(true).Length==0,"Visual collider introduced");checks++;
            foreach(var renderer in model.GetComponentsInChildren<Renderer>().Concat(new[]{skin.GetComponent<Renderer>()}))
            {
                Check(renderer.enabled&&renderer.sharedMaterials.All(m=>m&&m.shader.isSupported&&!ShaderUtil.ShaderHasError(m.shader)),"Bad visual material");checks++;
            }
        }
        Check(!EditorUtility.scriptCompilationFailed,"Project compilation failed");checks++;
        return new{passed=checks,mode="Edit",uniquePads=pads.Length};
    }
    public static object Play()
    {
        Check(EditorApplication.isPlaying,"Play Mode required");int checks=0,hits=0;
        var pads=UnityEngine.Object.FindObjectsByType<DrumPad>(FindObjectsSortMode.None);
        var sticks=UnityEngine.Object.FindObjectsByType<DrumStick>(FindObjectsSortMode.None);
        Check(pads.Length==7&&sticks.Length>=2,"Expected active kit and two sticks");checks++;
        foreach(var pad in pads)
        {
            var normal=pad.transform.up;var center=pad.transform.position;
            Check(pad.TryCrossing(center+normal*.1f,center-normal*.1f,-normal*3,.45f,.2f,out var fraction)&&Mathf.Abs(fraction-.5f)<.001f,"Sweep failed");checks++;
            Check(!pad.TryCrossing(center+pad.transform.right+normal*.1f,center+pad.transform.right-normal*.1f,-normal*3,.45f,.2f,out _),"Outside radius accepted");checks++;
            var impact=pad.GetComponent<DrumImpact>();var surface=pad.transform.Find("Hybrid Instrument/Impact Surface");
            var restP=surface.localPosition;var restR=surface.localRotation;int count=0;
            Action<DrumHit> received=h=>count++;pad.Hit+=received;
            try
            {
                double time=AudioSettings.dspTime;
                Check(pad.TryPlayHit(4,sticks[0],time,center),"Left hit rejected");checks++;
                Check(!pad.TryPlayHit(4,sticks[0],time,center),"Duplicate DSP accepted");checks++;
                Check(pad.TryPlayHit(4,sticks[1],time,center),"Other hand rejected");checks++;
                Check(count==2,"Duplicate events");checks++;hits+=count;
                typeof(DrumImpact).GetMethod("AdvanceVisual",Hidden).Invoke(impact,new object[]{.015f});
                bool cym=pad.Instrument is DrumType.HiHat or DrumType.Crash or DrumType.LeftCrash;
                Check(cym?Quaternion.Angle(restR,surface.localRotation)>.001f:Vector3.Distance(restP,surface.localPosition)>.000001f,"No visual impulse "+pad.name);checks++;
                for(int n=0;n<120;n++)typeof(DrumImpact).GetMethod("AdvanceVisual",Hidden).Invoke(impact,new object[]{1f/90f});
                Check(Vector3.Distance(restP,surface.localPosition)<.00001f&&Quaternion.Angle(restR,surface.localRotation)<.01f,"Visual did not settle");checks++;
                Check(pad.StrikeStrength(.8f)<pad.StrikeStrength(6.5f),"Strength regression");checks++;
            }
            finally{pad.Hit-=received;typeof(DrumImpact).GetMethod("ResetVisual",Hidden).Invoke(impact,null);}
        }
        var kit=UnityEngine.Object.FindFirstObjectByType<DrumKitHeight>();
        var capture=typeof(DrumKitHeight).GetMethod("CaptureLayout",Hidden);var restore=typeof(DrumKitHeight).GetMethod("RestoreDraft",Hidden);var move=typeof(DrumKitHeight).GetMethod("Move",Hidden);
        var draft=(string)capture.Invoke(kit,null);
        try
        {
            var before=kit.transform.position;
            Check((bool)move.Invoke(kit,new object[]{-1,before+Vector3.up*.02f}),"Kit move rejected");checks++;
            Check(pads.All(p=>p.transform.Find("Hybrid Instrument/Kroko Visual")),"Skin lost on calibration");checks++;
            var kitPads=(DrumPad[])typeof(DrumKitHeight).GetProperty("Pads",Hidden).GetValue(kit);
            var pad=kitPads[0];var part=pad.transform.Find("Hybrid Instrument/Kroko Visual");var old=part.position;
            Check((bool)move.Invoke(kit,new object[]{0,pad.transform.position+Vector3.up*.01f}),"Pad move rejected");checks++;
            Check(Mathf.Abs(part.position.y-old.y-.01f)<.001f,"Model did not follow individual pad");checks++;
        }
        finally{restore.Invoke(kit,new object[]{draft});}
        Check((string)capture.Invoke(kit,null)==draft,"Layout restore failed");checks++;
        return new{passed=checks,mode="Play",acceptedHits=hits,duplicateHitsRejected=7,layoutRestored=true};
    }
}
