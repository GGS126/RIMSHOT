using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Rimshot;
public static class VerifyCentralFalling
{
    const BindingFlags H=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    public static object Run()
    {
        Check(EditorApplication.isPlaying,"Play Mode required");
        var menu=UnityEngine.Object.FindFirstObjectByType<StageMenuPanels>();var music=UnityEngine.Object.FindFirstObjectByType<MusicManager>();
        var battle=UnityEngine.Object.FindFirstObjectByType<BossBattle>();var score=UnityEngine.Object.FindFirstObjectByType<StageScore>();
        var qte=UnityEngine.Object.FindFirstObjectByType<QteSequence>();int checks=0;
        object Read(object o,string f)=>o.GetType().GetField(f,H).GetValue(o);
        void Set(object o,string f,object value)=>o.GetType().GetField(f,H).SetValue(o,value);
        object Call(object o,string f,params object[] values)=>o.GetType().GetMethod(f,H).Invoke(o,values);
        Check(music.Song.GuideVariant==TileVariant.CentralFalling&&music.Song.Notes.Count==202,"Wrong presentation data");checks++;
        var notes=(RectTransform[])Read(menu,"fallingNotes");Check(notes.Length==32,"Pool missing");checks++;
        Check(((UnityEngine.UI.Image[])Read(menu,"fallingLanes")).Length==7,"Seven lanes missing");checks++;
        var result=(UnityEngine.UI.Text)Read(menu,"tileResult");Check(result.rectTransform.anchoredPosition.y<-180,"Judgment overlaps note lane");checks++;
        var key="Rimshot.SongBest.v1."+music.Song.RecordId;bool had=PlayerPrefs.HasKey(key);string saved=PlayerPrefs.GetString(key);
        try
        {
            Call(music,"OnApplicationFocus",true);Call(battle,"OnApplicationFocus",true);music.SetPaused(false);
            battle.Restart(); Set(music,"focused",true); Set(music,"pausedByApp",false); Set(music,"pausedByPlayer",false);
            void Clock(double time)
            {
                Set(music,"scheduledDspTime",0d);Set(music,"scheduledPosition",0d);
                Call(music,"Tick",time);Call(score,"LateUpdate");Call(menu,"UpdateFallingHud");
            }
            Set(music,"<State>k__BackingField",MusicState.Scheduled);
            var first=music.Song.Notes[0];double target=music.Song.FirstBeatOffset+first.Beat*music.BeatLength;
            Clock(Math.Max(0,target-.5));Check(notes.Any(n=>n.gameObject.activeSelf),"No falling notes");checks++;
            float before=notes.First(n=>n.gameObject.activeSelf).anchoredPosition.y;
            Clock(Math.Max(0,target-.4));Check(notes.First(n=>n.gameObject.activeSelf).anchoredPosition.y<before,"Note did not fall");checks++;
            foreach(var index in new[]{0,1,2})
            {
                double warning=music.Song.Timeline.Where(e=>e.Type==SongEventType.BossAttack).ElementAt(index).Seconds(music.Song.Bpm,music.Song.FirstBeatOffset);
                double start=music.Song.Timeline.Where(e=>e.Type==SongEventType.Qte).ElementAt(index).Seconds(music.Song.Bpm,music.Song.FirstBeatOffset);
                Clock(warning+.01);Check(qte.HasPreview,"Missing battle preview");checks++;
                var label=(UnityEngine.UI.Text)Read(menu,"fallingBattle");Check(label.text.Contains("초 후"),"No warning near lanes");checks++;
                Clock(start+.01);Check(qte.IsActive,"No active QTE");checks++;
                if(qte.Authored.Kind==SongChallengeKind.ChargeBlock)Check(label.text.Contains("연타"),"Roll guidance missing");
                else Check(notes.Count(n=>n.gameObject.activeSelf)>0,"Battle notes missing");checks++;
                Check(!((Canvas)Read(menu,"fallingQteCanvas")).enabled,"Duplicate old QTE canvas");checks++;
                Clock(start+qte.TotalAuthoredSeconds+.3);Check(!qte.IsActive,"QTE did not exit");checks++;
            }
            Check(battle.PlayerHp==40&&battle.BossHp==60,"Display changed battle damage");checks++;
            Clock(music.Duration+.1);Check(music.State==MusicState.Ended,"Song did not finish");checks++;
            var panel=(RectTransform)Read(menu,"resultPanel");Check(panel.gameObject.activeSelf,"Results missing");checks++;
            Call(music,"OnApplicationFocus",true);Call(battle,"OnApplicationFocus",true);music.SetPaused(false);
            battle.Restart(); Set(music,"focused",true); Set(music,"pausedByApp",false); Set(music,"pausedByPlayer",false);Check(score.Score==0&&score.Combo==0&&battle.PlayerHp==100,"Retry failed");checks++;
            return new{passed=checks,normalFalling=true,combatKinds=3,complete=true,retry=true};
        }
        finally{if(had)PlayerPrefs.SetString(key,saved);else PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}
    }
}
