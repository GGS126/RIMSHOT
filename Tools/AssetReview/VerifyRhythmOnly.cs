using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Rimshot;
public static class VerifyRhythmOnly { public static object Run(){
const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
var m=UnityEngine.Object.FindFirstObjectByType<MusicManager>();var menu=UnityEngine.Object.FindFirstObjectByType<StageMenuPanels>();var b=UnityEngine.Object.FindFirstObjectByType<BossBattle>();var s=UnityEngine.Object.FindFirstObjectByType<StageScore>();var q=UnityEngine.Object.FindFirstObjectByType<QteSequence>();var fever=UnityEngine.Object.FindFirstObjectByType<FeverMode>();var flow=UnityEngine.Object.FindFirstObjectByType<FlowManager>();
int n=0;void Check(bool ok,string msg){if(!ok)throw new Exception(msg);n++;}object R(object o,string x)=>o.GetType().GetField(x,F).GetValue(o);void Set(object o,string x,object v)=>o.GetType().GetField(x,F).SetValue(o,v);object Call(object o,string x,params object[] a){try{return o.GetType().GetMethod(x,F).Invoke(o,a);}catch(TargetInvocationException e){throw new Exception(x+": "+e.InnerException);}}
string key="Rimshot.SongBest.v1."+m.Song.RecordId;bool had=PlayerPrefs.HasKey(key);string saved=PlayerPrefs.GetString(key);
try{
Check(m.RhythmOnly&&m.Song.Notes.Count==202,"New song data");Check(m.Song.RecordId=="pocket2-rhythm-technique-v1","Record isolation");
Call(m,"OnApplicationFocus",true);Call(b,"OnApplicationFocus",true);m.RestartPerformance();
void Clock(double t){Set(m,"focused",true);Set(m,"scheduledDspTime",0d);Set(m,"scheduledPosition",0d);Set(m,"<State>k__BackingField",MusicState.Scheduled);Call(m,"Tick",t);Call(s,"LateUpdate");Call(menu,"UpdateFallingHud");}
Clock(0);Check(m.State==MusicState.Playing,"Start");Check(!UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(t=>t.name=="PULSE CORE"&&t.gameObject.activeInHierarchy),"Boss still visible");
foreach(var field in new[]{"fallingFlow","fallingHp","fallingBoss"})Check(!((UnityEngine.UI.Image)R(menu,field)).transform.parent.gameObject.activeSelf,"Meter visible "+field);
var first=m.Song.Notes[0];double at=m.Song.FirstBeatOffset+first.Beat*m.BeatLength;
Clock(Math.Max(0,at-.2));Check(((RectTransform[])R(menu,"fallingNotes")).Any(t=>t.gameObject.activeSelf),"Notes missing");
var pad=UnityEngine.Object.FindObjectsByType<DrumPad>(FindObjectsSortMode.None).First(p=>p.Instrument==first.Instrument);
float f=flow.Current;Call(s,"OnJudged",new RhythmJudgment(new DrumHit(pad,null,3f,at),0,0,RhythmGrade.Perfect));Check(s.Perfect==1&&s.Combo==1&&s.Score==100,"Chart score");
Call(s,"OnJudged",new RhythmJudgment(new DrumHit(pad,null,3f,at),0,0,RhythmGrade.Perfect));Check(s.Score==100,"Duplicate score");Check(flow.Current==f,"Flow reward leaked");Check(!fever.TryActivate(),"Fever activated");
Set(m,"scheduledDspTime",AudioSettings.dspTime-m.Position);m.SetPaused(true);Check(m.State==MusicState.Paused,"Pause");m.SetPaused(false);Check(m.State==MusicState.Scheduled,"Resume schedule");
foreach(var t in new[]{60d,94d,123d}){Clock(t);Check(!q.IsActive&&!q.HasPreview&&b.BossHp==60&&b.PlayerHp==100,"Combat leaked");}
Check(!((UnityEngine.UI.Text)R(menu,"fallingStats")).text.Contains("HP"),"Combat header");
Clock(m.Duration+.1);Check(m.State==MusicState.Ended&&m.EndReason==SongEndReason.Completed,"Completion");Check(((RectTransform)R(menu,"resultPanel")).gameObject.activeSelf,"Results");Check(!((UnityEngine.UI.Text)R(menu,"resultStats")).text.Contains("QTE"),"Combat result stats");
m.RestartPerformance();Check(s.Score==0&&s.Combo==0&&s.Perfect==0&&s.Miss==0,"Retry reset");Check(!((RectTransform)R(menu,"resultPanel")).gameObject.activeSelf,"Results not dismissed");
return new{passed=n,mode=m.Song.Title,apkBuilt=false};
}finally{if(had)PlayerPrefs.SetString(key,saved);else PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}
}}
