using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using Rimshot;using Rimshot.EditorTools;
public static class ImportTrack01A { public static object Run(){
if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Edit mode required");
AssetDatabase.Refresh();string audioPath="Assets/_RIMSHOT/Audio/Music/Track01/최종곡.wav";
var importer=(AudioImporter)AssetImporter.GetAtPath(audioPath);var settings=importer.defaultSampleSettings;
settings.loadType=AudioClipLoadType.Streaming;settings.compressionFormat=AudioCompressionFormat.PCM;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
importer.defaultSampleSettings=settings;importer.forceToMono=false;importer.SaveAndReimport();
var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(audioPath);var json=File.ReadAllText("Tools/Charts/Track01/Chart-A.source.json");var report=RhythmChartImport.Analyze(json,(double)clip.samples/clip.frequency);
if(!report.Valid)throw new Exception(report.Summary);
var document=report.Document;document.title="TRACK 01 - CHART A";document.recordId="rimshot-track01-chart-a-autochart-v1";
var song=RhythmChartImport.CreateNew(JsonUtility.ToJson(document),clip);
var serialized=new SerializedObject(song);serialized.FindProperty("tileMixCutoffHz").floatValue=22000f;serialized.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssets();
double maxError=song.Notes.Select((note,i)=>Math.Abs(song.FirstBeatOffset+note.Beat*60d/song.Bpm-document.notes[i].position)).Max();
return new{song.Title,song.RecordId,duration=song.Duration,notes=song.Notes.Count,maxTimeErrorMs=maxError*1000,report.Warnings,path=AssetDatabase.GetAssetPath(song)};
}}
