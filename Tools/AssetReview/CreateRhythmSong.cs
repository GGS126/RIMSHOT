using UnityEngine;
using UnityEditor;
using Rimshot;
public static class CreateRhythmSong { public static object Run() {
const string path="Assets/_RIMSHOT/Resources/Music/Pocket Rhythm.asset";
var song=AssetDatabase.LoadAssetAtPath<SongData>(path);
if(song==null){song=Object.Instantiate(AssetDatabase.LoadAssetAtPath<SongData>("Assets/_RIMSHOT/Audio/Music/Pocket 2 Presentation.asset"));System.IO.Directory.CreateDirectory("Assets/_RIMSHOT/Resources/Music");AssetDatabase.CreateAsset(song,path);}
var so=new SerializedObject(song);so.FindProperty("title").stringValue="That's the Pocket — 연주 모드";so.FindProperty("recordId").stringValue="pocket2-rhythm-only-v1";so.FindProperty("rhythmOnly").boolValue=true;so.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssets();return new{song.Title,song.RhythmOnly,notes=song.Notes.Count};}}
