using System;using System.Linq;using System.Reflection;using UnityEngine;using UnityEngine.UI;using Rimshot;
public static class VerifyDemoAssist {public static object Run(){
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;int n=0;
 void Check(bool v,string s){if(!v)throw new Exception(s);n++;}
 object Get(object o,string f)=>o.GetType().GetField(f,F).GetValue(o);
 void Set(object o,string f,object v)=>o.GetType().GetField(f,F).SetValue(o,v);
 object Call(object o,string f,params object[] a)=>o.GetType().GetMethod(f,F).Invoke(o,a);
 var m=UnityEngine.Object.FindFirstObjectByType<MusicManager>();var score=UnityEngine.Object.FindFirstObjectByType<StageScore>();var ui=UnityEngine.Object.FindFirstObjectByType<StageMenuPanels>();
 var original=m.Song;var song=Resources.Load<SongData>("Music/Imported/rimshot-track01-chart-b-showcase-v5");
 var settings=(float[])typeof(Rimshot.PlayerSettings).GetField("Values",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);var saved=(float[])settings.Clone();
 string key="Rimshot.SongBest.v1."+song.RecordId;bool had=PlayerPrefs.HasKey(key);string old=PlayerPrefs.GetString(key);
 try{Set(m,"song",song);settings[(int)Rimshot.PlayerSettings.Option.Timing]=0;settings[(int)Rimshot.PlayerSettings.Option.VisualTiming]=0;
 void Reset(bool assist){settings[(int)Rimshot.PlayerSettings.Option.DemoAssist]=assist?1:0;m.RestartPerformance();Set(m,"focused",true);Set(m,"pausedByApp",false);Set(m,"scheduledDspTime",0d);Set(m,"scheduledPosition",0d);Set(m,"<State>k__BackingField",MusicState.Scheduled);}
 Reset(true);Check(score.DemoAssist,"Assist active");Check(score.Count==679,"679 authored targets retained");Check(song.Bpm==150&&song.Clip.samples==4742400,"Audio BPM duration unchanged");
 var authored=(Array)Get(score,"targets");var element=authored.GetType().GetElementType();var instrument=(DrumType)element.GetField("Instrument").GetValue(authored.GetValue(0));var pad=UnityEngine.Object.FindObjectsByType<DrumPad>(FindObjectsSortMode.None).First(p=>p.Instrument==instrument);
 void Short(){var ts=Array.CreateInstance(element,2);for(int i=0;i<2;i++){var t=Activator.CreateInstance(element);element.GetField("Time").SetValue(t,1d+i);element.GetField("Instrument").SetValue(t,instrument);element.GetField("RollId").SetValue(t,-1);element.GetField("LiftId").SetValue(t,-1);ts.SetValue(t,i);}Set(score,"targets",ts);}
 void Clock(double t){Call(m,"Tick",t);Call(score,"LateUpdate");}
 void Hit(double t){Clock(t);Call(score,"OnJudged",new RhythmJudgment(new DrumHit(pad,null,1,t),0,0,RhythmGrade.Perfect));}
 Short();Hit(1.16);Check(score.Perfect==1&&score.Combo==1,"180ms perfect requires real hit");int points=score.Score;Hit(1.16);Check(score.Score==points,"Duplicate hit not scored twice");Clock(2.31);Check(score.Miss==1&&score.Combo==1,"Miss retained, combo protected");Check(score.Score==points&&score.Perfect==1,"No automatic score/perfect on miss");
 Check(!SongRecords.SaveBest(song,score)&&PlayerPrefs.GetString(key)==old,"Assisted record never overwrites standard");
 if(Get(ui,"depthRoot")==null)Call(ui,"CreateDepthTiles");Set(ui,"fallingTextRefresh",0f);Call(ui,"UpdateFallingHud");Check(((Text)Get(ui,"fallingStats")).text.Contains("시연 보조 모드"),"HUD visibly labelled");Call(ui,"ShowResult",SongEndReason.Completed,false);Check(((Text)Get(ui,"resultTitle")).text.Contains("시연 보조 모드"),"Result labelled");Check(((Text)Get(ui,"resultRecord")).text.Contains("기록 미저장"),"No-record label");
 Reset(true);Short();Hit(1.25);Check(score.Good==1,"300ms good window");
 Reset(true);Short();Clock(2.31);Check(score.Score==0&&score.Perfect==0&&score.Good==0&&score.Miss==2&&score.Combo==0,"No input never fabricates a hit");
 Reset(false);Check(!score.DemoAssist,"Normal mode restored on restart");Short();Hit(1.12);Check(score.Good==1&&score.Combo==1,"Original normal thresholds");Clock(2.31);Check(score.Miss==1&&score.Combo==0,"Normal miss resets combo");
 Reset(false);Short();Hit(1.25);Check(score.Perfect+score.Good==0,"Normal mode does not accept 250ms");
 Reset(true);settings[(int)Rimshot.PlayerSettings.Option.DemoAssist]=0;Check(score.DemoAssist,"Mode latched for entire run");
 Reset(false);Check(!score.DemoAssist&&score.Count==679&&score.Score==0&&score.Combo==0&&score.Miss==0,"Retry clean, targets unchanged");
 return new{passed=n,notes=679,automaticHits=false,questVerified=false};
 }finally{if(had)PlayerPrefs.SetString(key,old);else PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();Array.Copy(saved,settings,saved.Length);Set(m,"song",original);m.RestartPerformance();}
}}

