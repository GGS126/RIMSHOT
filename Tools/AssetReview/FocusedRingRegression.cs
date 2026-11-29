using System;
using System.Reflection;
using Rimshot;
using UnityEditor;
using UnityEngine;
public static class FocusedRingRegression { public static object Run() {
const BindingFlags hidden=BindingFlags.Instance | BindingFlags.NonPublic;
var root=new GameObject("Ring handoff validation");
root.SetActive(false);
try {
    var menu=root.AddComponent<StageMenuPanels>();
    DrumPad Pad(DrumType type) {
        var child=new GameObject(type.ToString());
        child.transform.SetParent(root.transform,false);
        var pad=child.AddComponent<DrumPad>();
        typeof(DrumPad).GetField("instrument",hidden).SetValue(pad,type);
        return pad;
    }
    void Set(string field,object value)=>typeof(StageMenuPanels).GetField(field,hidden).SetValue(menu,value);
    var pads=new[]{Pad(DrumType.HiHat),Pad(DrumType.Snare),Pad(DrumType.Tom1)};
    var rings=new MeshRenderer[pads.Length];
    for(var i=0;i<rings.Length;i++){
        var child=new GameObject("Ring");
        child.transform.SetParent(pads[i].transform,false);
        rings[i]=child.AddComponent<MeshRenderer>();
    }
    Set("chartPads",pads);
    Set("noteRings",rings);
    Set("noteTint",new MaterialPropertyBlock());
    var cues=(Array)typeof(StageMenuPanels).GetField("tileCues",hidden).GetValue(menu);
    void Cue(int index,DrumType drum,double seconds)=>cues.SetValue(Activator.CreateInstance(cues.GetType().GetElementType(),new object[]{drum,seconds}),index);
    var update=typeof(StageMenuPanels).GetMethod("UpdateTileNoteRings",hidden);
    void Draw(int count,float approach,bool focus)=>update.Invoke(menu,new object[]{count,approach,true,focus});
    void Expect(bool hat,bool snare,bool tom){
        if(rings[0].enabled!=hat || rings[1].enabled!=snare || rings[2].enabled!=tom) throw new Exception("Unexpected target rings");
    }
    Set("tileHitMask",1 << (int)DrumType.Tom1);
    Cue(0,DrumType.HiHat,.8d);
    Cue(1,DrumType.Snare,.8d);
    Draw(2,0f,true);
    Expect(true,false,false);
    var block=new MaterialPropertyBlock();
    rings[0].GetPropertyBlock(block);
    var early=block.GetColor("_BaseColor");
    Draw(2,1f,true);
    rings[0].GetPropertyBlock(block);
    if(early==block.GetColor("_BaseColor")) throw new Exception("Approach color did not change");
    Cue(0,DrumType.Snare,.2d);
    Draw(1,.7f,true);
    Expect(false,true,false);
    Draw(0,0f,true);
    Expect(false,false,false);
    Cue(0,DrumType.HiHat,.8d);
    Cue(1,DrumType.Snare,.8d);
    Draw(2,.5f,false);
    Expect(true,true,true);
    var focus=AssetDatabase.LoadAssetAtPath<SongData>("Assets/_RIMSHOT/Audio/Music/Test 2 Large Judgment.asset");
    var original=AssetDatabase.LoadAssetAtPath<SongData>("Assets/_RIMSHOT/Audio/Music/Test 2 Guide 1.asset");
    if(!focus.FocusNextDrum || original.FocusNextDrum) throw new Exception("Stage opt-in mismatch");
    return "Single ring, no stale hit ring, handoff, approach tint and original behavior verified";
} finally { UnityEngine.Object.DestroyImmediate(root); }
}}
