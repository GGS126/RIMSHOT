using System;using UnityEditor;using Rimshot;
public static class ApplyAftershock {public static object Run(){
var song=AssetDatabase.LoadAssetAtPath<SongData>("Assets/_RIMSHOT/Resources/Music/Imported/rimshot-track01-chart-b-showcase-v5.asset");
if(song==null)throw new Exception("Final SongData missing");var id=song.RecordId;var count=song.Notes.Count;var clip=song.Clip;var so=new SerializedObject(song);so.FindProperty("title").stringValue="AFTERSHOCK";so.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssets();
if(song.RecordId!=id||song.Notes.Count!=count||song.Clip!=clip)throw new Exception("Unexpected gameplay mutation");return new{song.Title,id,notes=count};}}
