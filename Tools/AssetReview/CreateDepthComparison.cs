using System;using System.Linq;using UnityEditor;using UnityEngine;using Rimshot;
public static class CreateDepthComparison {public static object Run(){
string path="Assets/_RIMSHOT/Resources/Music/Imported/rimshot-track01-chart-a-depth-v1.asset";
if(AssetDatabase.LoadMainAssetAtPath(path)!=null)throw new Exception("Refuse overwrite");
var original=AssetDatabase.LoadAssetAtPath<SongData>("Assets/_RIMSHOT/Resources/Music/Imported/rimshot-track01-chart-a-autochart-v1.asset");
var song=UnityEngine.Object.Instantiate(original);var so=new SerializedObject(song);so.FindProperty("title").stringValue="TRACK 01 - CHART A · 3D 접근";so.FindProperty("recordId").stringValue="rimshot-track01-chart-a-depth-v1";so.FindProperty("tileVariant").enumValueIndex=(int)TileVariant.DepthApproach;so.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.CreateAsset(song,path);AssetDatabase.SaveAssets();return new{song.Title,song.RecordId,notes=song.Notes.Count,original=original.Title};}}
