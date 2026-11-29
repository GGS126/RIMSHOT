using System;
using System.Linq;
using System.Reflection;
using Rimshot;
using UnityEditor;
using UnityEngine;
public static class PresentationRegression { public static object Run() {
const BindingFlags H=BindingFlags.Instance|BindingFlags.NonPublic;
var results=new System.Collections.Generic.List<object>();
var original=AssetDatabase.LoadAssetAtPath<SongData>("Assets/_RIMSHOT/Audio/Music/That's the Pocket Stage 2.asset");
var asset=AssetDatabase.LoadAssetAtPath<SongData>("Assets/_RIMSHOT/Audio/Music/Pocket 2 Presentation.asset");
if(asset.Clip!=original.Clip || asset.Duration!=original.Duration || asset.Notes.Count!=202 || !asset.FocusNextDrum) throw new Exception("Presentation data mismatch");
var recordKey="Rimshot.SongBest.v1."+asset.RecordId;
bool hadRecord=PlayerPrefs.HasKey(recordKey); string savedRecord=PlayerPrefs.GetString(recordKey);
try {
foreach(bool success in new[]{true,false}) {
 var feverHost=new GameObject("Fever validation"); feverHost.SetActive(false);
 var host=new GameObject("Presentation integration validation");
 host.SetActive(false);
 try {
  var music=host.AddComponent<MusicManager>();
  var rhythm=host.AddComponent<RhythmManager>();
  var flow=host.AddComponent<FlowManager>();
  var battle=host.AddComponent<BossBattle>();
  var qte=host.AddComponent<QteSequence>();
  var score=host.AddComponent<StageScore>();
  var fever=feverHost.AddComponent<FeverMode>();
  void Set(object o,string k,object v)=>o.GetType().GetField(k,H).SetValue(o,v);
  object Call(object o,string k,params object[] a)=>o.GetType().GetMethod(k,H).Invoke(o,a);
  void Assert(bool b,string msg){if(!b)throw new Exception(msg);}
  Set(music,"song",asset); Set(music,"rhythm",rhythm); Set(music,"flow",flow); Set(music,"battle",battle); Set(music,"fever",fever);
  Set(fever,"music",music); Set(fever,"battle",battle); Set(fever,"flow",flow);
  Set(qte,"battle",battle); Set(qte,"rhythm",rhythm); Set(qte,"flow",flow);
  Call(music,"Awake"); Call(battle,"OnApplicationFocus",true); Call(music,"Connect");
  Set(music,"focused",true); Call(music,"RestartSong");
  Call(qte,"OnEnable"); Set(qte,"music",music); feverHost.SetActive(true); Call(fever,"OnEnable");
  score.Initialize(music,rhythm,battle,flow,qte);
  int endCount=0; SongEndReason? end=null;
  score.Finished+=(reason,best)=>{end=reason;endCount++;};
  void Clock(double t){
   Set(music,"scheduledDspTime",0d); Set(music,"scheduledPosition",0d);
   Call(music,"Tick",t); Call(score,"LateUpdate");
  }
  Clock(0);
  Assert(music.State==MusicState.Playing,"Playback did not begin");
  var padObject=new GameObject("Input pad"); padObject.transform.SetParent(host.transform);
  var pad=padObject.AddComponent<DrumPad>();
  void Hit(DrumType instrument,double time,DrumHand hand=DrumHand.Right){
   Set(pad,"instrument",instrument);
   var hit=new DrumHit(pad,null,3f,time+Rimshot.PlayerSettings.Get(Rimshot.PlayerSettings.Option.Timing)/1000d,null,hand);
   Call(qte,"OnHit",hit);
   if(rhythm.JudgmentsEnabled) Call(score,"OnJudged",rhythm.Evaluate(hit));
  }
  var first=asset.Notes.First(); var firstTime=asset.FirstBeatOffset+first.Beat*60d/asset.Bpm;
  Clock(firstTime);
  Hit(first.Instrument,firstTime);
  int before=score.Score; Hit(first.Instrument,firstTime);
  Assert(score.Score==before && score.Perfect==1,"Normal note scored twice");
  foreach(var index in new[]{1,2,3}){
   var attack=asset.Timeline.Where(e=>e.Type==SongEventType.BossAttack).ElementAt(index-1).Seconds(asset.Bpm,asset.FirstBeatOffset);
   var start=asset.Timeline.Where(e=>e.Type==SongEventType.Qte).ElementAt(index-1).Seconds(asset.Bpm,asset.FirstBeatOffset);
   Clock(attack);
   Assert(battle.Phase==BattlePhase.Prepare && qte.HasPreview,"Warning missing");
   Clock(start);
   Assert(qte.IsActive&&!rhythm.JudgmentsEnabled,"QTE did not own input");
   var challenge=asset.ChallengeAt(index);
   int initialScore=score.Score, initialPerfect=score.Perfect, initialAttempts=score.QteAttempts;
   if(success){
    if(challenge.Kind==SongChallengeKind.BeatCounter){
     foreach(var note in challenge.Notes){
      var time=start+note.Beat*music.BeatLength;
      Clock(time); Hit(note.Instrument,time);
     }
    } else if(challenge.Kind==SongChallengeKind.ChargeBlock){
     for(int i=0;i<challenge.RollHits;i++){double t=start+.1+i*.30; Clock(t);Hit(challenge.RollInstrument,t);}
    } else {
     double t=start+challenge.Notes[0].Beat*music.BeatLength;
     Clock(t);
     Assert(fever.IsActive,"Final fever not active");
     Assert(battle.BossHp==20,"Boss defeated before final crash");
     Hit(DrumType.LeftCrash,t,DrumHand.Left);
     Hit(DrumType.Crash,t+.025,DrumHand.Right);
    }
    Assert(score.Score==initialScore+300&&score.Perfect==initialPerfect,"QTE and regular score overlapped");
    Assert(score.QteAttempts==initialAttempts+1,"Duplicate QTE result");
    Assert(!battle.ResolveChallenge(true),"Duplicate HP change accepted");
   } else {
    Clock(start+challenge.DurationBeats*music.BeatLength+.01);
    Assert(score.Score==initialScore&&score.QteAttempts==initialAttempts+1,"Failed QTE reward");
   }
   double returnAt=start+challenge.DurationBeats*music.BeatLength+1.61;
   Clock(returnAt);
   Assert(rhythm.JudgmentsEnabled&&battle.Phase==BattlePhase.FreePlay,"Normal input did not return");
  }
  Assert(battle.BossHp==(success?0:60),"Unexpected boss HP");
  Assert(battle.PlayerHp==(success?100:40),"Unexpected player HP");
  Assert(music.State==MusicState.Playing,"Song stopped before ending");
  Clock(asset.Duration+.01);
  Assert(music.State==MusicState.Ended&&endCount==1&&end==(success?SongEndReason.Victory:SongEndReason.Completed),"Result did not match completion");
  Clock(asset.Duration+1);
  Assert(endCount==1,"Duplicate results");
  battle.Restart();
  Assert(battle.BossHp==60&&battle.PlayerHp==100&&score.Score==0&&score.QteAttempts==0&&score.Combo==0,"Retry did not reset");
  results.Add(new {success, end, endCount, retry=true});
 } finally {UnityEngine.Object.DestroyImmediate(feverHost); UnityEngine.Object.DestroyImmediate(host);}
}
return results;
} finally {
 if(hadRecord) PlayerPrefs.SetString(recordKey,savedRecord); else PlayerPrefs.DeleteKey(recordKey);
 PlayerPrefs.Save();
}
}}
