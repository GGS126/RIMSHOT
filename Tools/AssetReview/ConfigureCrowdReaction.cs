using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
public static class ConfigureCrowdReaction
{
    public static void Apply(Mesh mesh)
    {
        if (mesh.vertexCount != 126 * 150) throw new Exception("Unexpected live crowd topology");
        var motion = new List<Vector4>(mesh.vertexCount);
        var shoulders = new List<Vector3>(mesh.vertexCount);
        var positions = new List<Vector3>();
        foreach (int side in new[] {-1, 1}) for (int row=0;row<3;row++) for(int j=0;j<12;j++)
            positions.Add(new Vector3(side*(5.4f+row*.95f),.12f+row*.8f,5.7f+j*.97f));
        for(int row=0;row<3;row++) for(int j=0;j<12;j++) positions.Add(new Vector3(-5.25f+j*.95f,.12f+row*.8f,20+row*1.25f));
        for(int j=0;j<18;j++) positions.Add(new Vector3(-5.8f+j*.68f,2.27f,-5.6f));
        for(int person=0;person<126;person++)
        {
            float h=.94f+(person%5)*.035f;
            for(int vertex=0;vertex<150;vertex++)
            {
                // Body24, head6, legs48, arms48, visor24. Shared phase keeps the avatar rigid.
                int hand = vertex >= 78 && vertex < 102 ? -1 : vertex >= 102 && vertex < 126 ? 1 : 0;
                motion.Add(new Vector4(Mathf.Repeat(person*2.399963f,6.283185f), .92f+(person%7)*.025f, hand, 1));
                shoulders.Add(positions[person]+new Vector3(hand*.20f,h*1.015f,0));
            }
        }
        mesh.SetUVs(0,motion);mesh.SetUVs(1,shoulders);
        mesh.RecalculateBounds();var bounds=mesh.bounds;bounds.Expand(new Vector3(.7f,1.4f,.4f));mesh.bounds=bounds;
        EditorUtility.SetDirty(mesh);
    }
    public static object Run()
    {
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_RIMSHOT/Art/NeonLive/Audience.asset");
        Apply(mesh);AssetDatabase.SaveAssets();
        var path="Assets/_RIMSHOT/Resources/Crowd/voicebosch-crowd-cheering-198411.mp3";
        var importer=(AudioImporter)AssetImporter.GetAtPath(path);
        importer.forceToMono=true;
        var settings=importer.defaultSampleSettings;
        settings.loadType=AudioClipLoadType.CompressedInMemory;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.65f;
        importer.defaultSampleSettings=settings;importer.SaveAndReimport();
        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        return new{vertices=mesh.vertexCount,seconds=clip.length,channels=clip.channels,frequency=clip.frequency};
    }
}
