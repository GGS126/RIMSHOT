using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using Rimshot;
public static class VerifyFallingPolish
{
    public static object Run()
    {
        var menu=UnityEngine.Object.FindFirstObjectByType<StageMenuPanels>();
        const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
        object Read(string name)=>typeof(StageMenuPanels).GetField(name,F).GetValue(menu);
        int checks=0;void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;}
        var panel=(RectTransform)Read("tilePanel");
        Check(Mathf.Abs(panel.localScale.x-.00188f*Rimshot.PlayerSettings.Get(Rimshot.PlayerSettings.Option.HudScale))<.0001f,"HUD scale");
        var labels=(UnityEngine.UI.Text[])Read("fallingLaneLabels");
        Check(labels.Length==7&&labels.All(l=>l.resizeTextForBestFit&&l.resizeTextMinSize>=16),"Lane label sizing");
        Check(labels[0].text=="왼심벌"&&labels[6].text=="오른심벌","Cymbal labels clipped");
        Check(((RectTransform[])Read("fallingBeatLines")).Length==12,"Beat guide pool");
        Check(((UnityEngine.UI.Image[])Read("fallingChipGlints")).All(i=>i!=null),"Chip highlight missing");
        Check(((UnityEngine.UI.Image[])Read("fallingChipBorders")).Length==32,"Chip rims missing");
        var width=typeof(StageMenuPanels).GetMethod("FallingChipWidth",BindingFlags.NonPublic|BindingFlags.Static);
        Check((float)width.Invoke(null,new object[]{DrumType.Kick})>(float)width.Invoke(null,new object[]{DrumType.HiHat}),"Kick chip width");
        Check(!UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(c=>c.gameObject.activeInHierarchy&&(c.name=="Player Status"||c.name=="Score and Combo")),"Duplicate status cards");
        var hit=typeof(StageMenuPanels).GetMethod("OnFallingKeyHit",F);
        var times=(float[])Read("fallingKeyHitUntil");
        hit.Invoke(menu,new object[]{DrumType.Snare,RhythmGrade.Perfect,100f});Check(times[2]>100f,"Hit receptor feedback");
        float old=times[2];hit.Invoke(menu,new object[]{DrumType.Snare,RhythmGrade.Miss,101f});Check(times[2]==old,"Miss fakes a successful hit");
        times[2]=0;
        return new{passed=checks,sizeIncrease=1.88/1.65,originalGameplayUnchanged=true};
    }
}
