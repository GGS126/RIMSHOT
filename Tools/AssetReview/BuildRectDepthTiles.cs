using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
public static class BuildRectDepthTiles { public static object Run() {
var profile = BuildProfile.GetActiveBuildProfile();
if (profile == null || profile.name != "Quest 2 APK" || EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
    throw new System.Exception("Expected Android Quest 2 APK profile");
var options = new BuildPlayerWithProfileOptions {
    buildProfile = profile,
    locationPathName = "C:/Users/GSS/Documents/Codex/2026-11-08/new-chat/outputs/RIMSHOT-RectDepthTiles-Final.apk"
};
var result = BuildPipeline.BuildPlayer(options).summary;
if (result.result != BuildResult.Succeeded) throw new System.Exception($"{result.result}: {result.totalErrors}");
return new { result.outputPath, result.totalErrors, result.totalWarnings };
}}
