#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Rimshot.EditorTools
{
    [Serializable] public sealed class ChartDocument
    {
        public int schemaVersion;
        public string title, recordId, difficulty="NORMAL", timeUnit;
        public double bpm, firstBeatOffset;
        public ChartNote[] notes;
        public ChartRoll[] rolls;
        public ChartLift[] lifts;
    }
    [Serializable] public sealed class ChartNote { public double position=-1; public string instrument, technique="NORMAL"; }
    [Serializable] public sealed class ChartRoll { public double start=-1, step=-1; public int hits; public string instrument; }
    [Serializable] public sealed class ChartLift { public double position=-1, lead=-1; }
    public sealed class ChartReport
    {
        public ChartDocument Document;
        public readonly List<string> Errors=new();
        public readonly List<string> Warnings=new();
        public int TargetCount;
        public bool Valid=>Errors.Count==0;
        public string Summary=>Valid ? $"검증 통과 · 채점 대상 {TargetCount}개\n"+string.Join("\n",Warnings.Select(x=>"주의: "+x)) : string.Join("\n",Errors.Select(x=>"오류: "+x));
    }
    public static class RhythmChartImport
    {
        public const string Destination="Assets/_RIMSHOT/Resources/Music/Imported/";
        private const double Good=.15, Perfect=.07;
        private readonly struct Window
        {
            public readonly double Start,End; public readonly string Name;
            public Window(double start,double end,string name){Start=start;End=end;Name=name;}
        }
        public static double Beat(ChartDocument d,double position)=>d.timeUnit=="seconds"?(position-d.firstBeatOffset)*d.bpm/60d:position;
        public static double Seconds(ChartDocument d,double position)=>d.timeUnit=="seconds"?position:d.firstBeatOffset+position*60d/d.bpm;
        private static double BeatSpan(ChartDocument d,double span)=>d.timeUnit=="seconds"?span*d.bpm/60d:span;
        public static bool Instrument(string value,out DrumType type)=>Enum.TryParse(value,true,out type)&&Enum.IsDefined(typeof(DrumType),type)&&type!=DrumType.Unassigned&&!int.TryParse(value,out _);
        public static bool Technique(string value,out NoteTechnique type)=>Enum.TryParse(value,true,out type)&&(type is NoteTechnique.Normal or NoteTechnique.Soft or NoteTechnique.Power)&&!int.TryParse(value,out _);
        public static ChartReport Analyze(string json,double duration)
        {
            var report=new ChartReport();
            try { report.Document=JsonUtility.FromJson<ChartDocument>(json); }
            catch(Exception e){report.Errors.Add("JSON을 읽지 못함: "+e.Message);return report;}
            var d=report.Document;
            if(d==null){report.Errors.Add("빈 채보");return report;}
            if(d.schemaVersion!=1)report.Errors.Add("schemaVersion은 1이어야 함");
            if(string.IsNullOrWhiteSpace(d.title))report.Errors.Add("title 누락");
            if(d.recordId==null||!Regex.IsMatch(d.recordId,"^[a-z0-9][a-z0-9_-]{2,63}$"))report.Errors.Add("recordId: 영문 소문자/숫자/_/- 3~64자");
            if(d.timeUnit!="beats"&&d.timeUnit!="seconds")report.Errors.Add("timeUnit은 beats 또는 seconds");
            if(!double.IsFinite(d.bpm)||d.bpm<20||d.bpm>400)report.Errors.Add("BPM은 20~400 범위");
            if(!double.IsFinite(duration)||duration<=0)report.Errors.Add("유효한 음악 길이 필요");
            if(!double.IsFinite(d.firstBeatOffset)||d.firstBeatOffset<0||d.firstBeatOffset>=duration)report.Errors.Add("첫 박자 오프셋이 곡 범위를 벗어남");
            var notes=d.notes??Array.Empty<ChartNote>();var rolls=d.rolls??Array.Empty<ChartRoll>();var lifts=d.lifts??Array.Empty<ChartLift>();
            if(notes.Length+rolls.Length+lifts.Length==0)report.Errors.Add("채보가 비어 있음");
            if(notes.Length>20000||rolls.Length>256||lifts.Length>128)report.Errors.Add("채보 크기 제한 초과");
            if(!report.Valid)return report;
            var times=new List<(double time,DrumType instrument)>();var keys=new HashSet<string>();var windows=new List<Window>();
            for(int i=0;i<notes.Length;i++)
            {
                var n=notes[i];string name=$"notes[{i}]";
                if(n==null||!double.IsFinite(n.position)||n.position<0){report.Errors.Add(name+" position 누락/오류");continue;}
                if(!Instrument(n.instrument,out var instrument)){report.Errors.Add(name+" 악기 오류");continue;}
                if(!Technique(n.technique,out _)){report.Errors.Add(name+" technique은 NORMAL/SOFT/POWER만 가능. ROLL/LIFT는 별도 배열 사용");continue;}
                double time=Seconds(d,n.position),beat=Beat(d,n.position);
                if(beat<0||time<0||time>=duration){report.Errors.Add(name+" 곡/첫 박자 범위 밖");continue;}
                string key=Math.Round(beat,6).ToString("R",CultureInfo.InvariantCulture)+":"+instrument;
                if(!keys.Add(key))report.Errors.Add(name+" 동일 시각/악기 중복");
                times.Add((time,instrument));report.TargetCount++;
            }
            for(int i=0;i<rolls.Length;i++)
            {
                var r=rolls[i];string name=$"rolls[{i}]";
                if(r==null||!double.IsFinite(r.start)||!double.IsFinite(r.step)||r.start<0||r.step<=0||r.hits<2||r.hits>64||!Instrument(r.instrument,out var instrument)||instrument==DrumType.Kick)
                {report.Errors.Add(name+" 시작/간격/횟수(2~64)/악기 오류. 킥 ROLL은 지원 안 함");continue;}
                double start=Seconds(d,r.start),step=d.timeUnit=="seconds"?r.step:r.step*60d/d.bpm,end=start+(r.hits-1)*step;
                if(Beat(d,r.start)<0||BeatSpan(d,r.step)<.125||step<2*Perfect||end+Good>=duration)
                {report.Errors.Add(name+" 곡 범위 또는 간격이 지원 범위를 벗어남");continue;}
                windows.Add(new Window(start-Good,end+Good,name));report.TargetCount+=r.hits;
            }
            for(int i=0;i<lifts.Length;i++)
            {
                var l=lifts[i];string name=$"lifts[{i}]";
                if(l==null||!double.IsFinite(l.position)||!double.IsFinite(l.lead)||l.position<0||l.lead<=0)
                {report.Errors.Add(name+" 타격 시각/준비 시간 오류");continue;}
                double target=Seconds(d,l.position),lead=d.timeUnit=="seconds"?l.lead:l.lead*60d/d.bpm,beats=BeatSpan(d,l.lead);
                if(beats<1||beats>16||target-lead<0||target+Good>=duration)
                {report.Errors.Add(name+" 준비 시간(1~16박) 또는 곡 범위 오류");continue;}
                windows.Add(new Window(target-lead-Good,target+Good,name));report.TargetCount+=2;
                if(lead<.75)report.Warnings.Add(name+" 준비 시간이 짧음. 실제 자세 전환 확인 필요");
            }
            foreach(var window in windows)
                if(times.Any(n=>n.time>=window.Start&&n.time<=window.End))report.Errors.Add(window.Name+" 구간/판정 여백과 일반 노트 충돌. 자동 삭제하지 않음");
            for(int a=0;a<windows.Count;a++)for(int b=a+1;b<windows.Count;b++)
                if(windows[a].Start<=windows[b].End&&windows[b].Start<=windows[a].End)report.Errors.Add(windows[a].Name+" / "+windows[b].Name+" 특수 구간 충돌");
            foreach(var group in times.GroupBy(n=>Math.Round(n.time,6)))if(group.Count()>2)report.Warnings.Add($"{group.Key:0.000}초: 동시 악기 3개 이상. 양손/킥 조작 확인");
            foreach(var group in times.GroupBy(n=>n.instrument))
            {
                var ordered=group.OrderBy(n=>n.time).ToArray();
                if(ordered.Zip(ordered.Skip(1),(a,b)=>b.time-a.time).Any(dt=>dt<.08))report.Warnings.Add(group.Key+": 80ms 미만 간격. 연주 가능성 확인");
            }
            report.Warnings.Add("BPM/음악적 타당성은 입력값을 사용함. 청취·실기 미검증. 충돌 검사 창은 PERFECT70ms/GOOD150ms 기준.");
            return report;
        }
        public static SongData CreateNew(string json,AudioClip clip)
        {
            if(clip==null)throw new ArgumentException("AudioClip 필요");
            var report=Analyze(json,(double)clip.samples/clip.frequency);
            if(!report.Valid)throw new ArgumentException(report.Summary);
            var d=report.Document;string path=Destination+d.recordId+".asset";
            if(AssetDatabase.LoadMainAssetAtPath(path)!=null||File.Exists(path))throw new InvalidOperationException("기존 에셋 덮어쓰기 금지: "+path);
            foreach(var guid in AssetDatabase.FindAssets("t:SongData"))
            {
                var existing=AssetDatabase.LoadAssetAtPath<SongData>(AssetDatabase.GUIDToAssetPath(guid));
                if(existing!=null&&existing.RecordId==d.recordId)throw new InvalidOperationException("이미 사용 중인 recordId");
            }
            var song=ScriptableObject.CreateInstance<SongData>();var so=new SerializedObject(song);
            so.FindProperty("title").stringValue=d.title;so.FindProperty("clip").objectReferenceValue=clip;
            so.FindProperty("recordId").stringValue=d.recordId;so.FindProperty("difficulty").stringValue=string.IsNullOrWhiteSpace(d.difficulty)?"NORMAL":d.difficulty;
            so.FindProperty("bpm").floatValue=(float)d.bpm;so.FindProperty("firstBeatOffset").floatValue=(float)d.firstBeatOffset;
            so.FindProperty("rhythmOnly").boolValue=true;so.FindProperty("tilePlaytest").boolValue=true;
            so.FindProperty("tileVariant").enumValueIndex=(int)TileVariant.CentralFalling;so.FindProperty("focusNextDrum").boolValue=true;so.FindProperty("completePerformance").boolValue=true;
            var notes=d.notes??Array.Empty<ChartNote>();var array=so.FindProperty("notes");array.arraySize=notes.Length;
            for(int i=0;i<notes.Length;i++)
            {
                var n=notes[i];var x=array.GetArrayElementAtIndex(i);Instrument(n.instrument,out var instrument);Technique(n.technique,out var technique);
                x.FindPropertyRelative("beat").floatValue=(float)Beat(d,n.position);x.FindPropertyRelative("instrument").enumValueIndex=(int)instrument;x.FindPropertyRelative("technique").enumValueIndex=(int)technique;
            }
            var rolls=d.rolls??Array.Empty<ChartRoll>();array=so.FindProperty("rolls");array.arraySize=rolls.Length;
            for(int i=0;i<rolls.Length;i++)
            {
                var r=rolls[i];var x=array.GetArrayElementAtIndex(i);Instrument(r.instrument,out var instrument);
                x.FindPropertyRelative("StartBeat").floatValue=(float)Beat(d,r.start);x.FindPropertyRelative("StepBeats").floatValue=(float)BeatSpan(d,r.step);x.FindPropertyRelative("Hits").intValue=r.hits;x.FindPropertyRelative("Instrument").enumValueIndex=(int)instrument;
            }
            var lifts=d.lifts??Array.Empty<ChartLift>();array=so.FindProperty("lifts");array.arraySize=lifts.Length;
            for(int i=0;i<lifts.Length;i++){var x=array.GetArrayElementAtIndex(i);x.FindPropertyRelative("Beat").floatValue=(float)Beat(d,lifts[i].position);x.FindPropertyRelative("LeadBeats").floatValue=(float)BeatSpan(d,lifts[i].lead);}
            so.ApplyModifiedPropertiesWithoutUndo();Directory.CreateDirectory(Destination);AssetDatabase.CreateAsset(song,path);AssetDatabase.SaveAssets();return song;
        }
    }

    public sealed class RhythmChartWindow : EditorWindow
    {
        private string json="",file="";private AudioClip clip;private ChartReport report;private Vector2 scroll;
        [MenuItem("RIMSHOT/채보 가져오기")]
        public static void Open()=>GetWindow<RhythmChartWindow>("채보 가져오기");
        private void OnGUI()
        {
            EditorGUILayout.LabelField("1. JSON과 음악 선택 → 2. 검증 → 3. 새 곡 생성",EditorStyles.boldLabel);
            if(GUILayout.Button("JSON 파일 열기")){var path=EditorUtility.OpenFilePanel("채보 JSON 선택","","json");if(!string.IsNullOrEmpty(path)){file=path;json=File.ReadAllText(path);report=null;}}
            EditorGUILayout.LabelField(file,EditorStyles.wordWrappedLabel);
            clip=(AudioClip)EditorGUILayout.ObjectField("음악",clip,typeof(AudioClip),false);
            using(new EditorGUI.DisabledScope(clip==null||string.IsNullOrWhiteSpace(json)))
                if(GUILayout.Button("검증만 실행 (파일 변경 없음)"))report=RhythmChartImport.Analyze(json,(double)clip.samples/clip.frequency);
            if(report!=null)
            {
                scroll=EditorGUILayout.BeginScrollView(scroll);EditorGUILayout.HelpBox(report.Summary,report.Valid?MessageType.Info:MessageType.Error);EditorGUILayout.EndScrollView();
                using(new EditorGUI.DisabledScope(!report.Valid||clip==null))
                    if(GUILayout.Button("새 SongData 생성 (기존 곡 보존)"))
                    {try{var song=RhythmChartImport.CreateNew(json,clip);Selection.activeObject=song;EditorGUIUtility.PingObject(song);}catch(Exception e){EditorUtility.DisplayDialog("생성하지 못함",e.Message,"확인");}}
            }
            EditorGUILayout.HelpBox("생성 위치: "+RhythmChartImport.Destination+"\n이 폴더의 새 곡은 곡 선택에 자동 등록됩니다. 기존 파일과 기록 ID는 덮어쓰지 않습니다.",MessageType.None);
        }
    }
}
#endif
