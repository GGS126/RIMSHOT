using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class ReviewHud {
 static Transform parent;static Font font;
 static GameObject Rect(string name,Vector2 pos,Vector2 size){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchoredPosition=pos;r.sizeDelta=size;return go;}
 static void Frame(int n,Vector2 pos,Vector2 size){var go=Rect("Owned frame "+n,pos,size);var img=go.AddComponent<RawImage>();img.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/_LocalAssetReview/Frames/Irregular ("+n+").png");img.raycastTarget=false;}
 static void Text(string text,Vector2 pos,Vector2 size,int pointSize,Color color){var go=Rect(text,pos,size);var t=go.AddComponent<Text>();t.font=font;t.text=text;t.fontSize=pointSize;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;}
 public static object Run(){
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);font=AssetDatabase.LoadAssetAtPath<Font>("Assets/_RIMSHOT/Resources/Menu/NanumGothic-Regular.ttf");if(!font)throw new Exception("Missing existing Korean font");
  var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
  var canvas=new GameObject("World Space UI - static art study",typeof(RectTransform),typeof(Canvas));var cv=canvas.GetComponent<Canvas>();cv.renderMode=RenderMode.WorldSpace;var crt=(RectTransform)canvas.transform;crt.sizeDelta=new Vector2(1200,700);crt.localScale=Vector3.one*.008f;parent=canvas.transform;
  var cyan=new Color(.35f,.85f,1);Frame(52,new Vector2(-300,0),new Vector2(470,540));Text("RIMSHOT",new Vector2(-300,160),new Vector2(400,60),46,cyan);Text("공연 시작",new Vector2(-300,65),new Vector2(390,65),34,Color.white);Text("튜토리얼",new Vector2(-300,-25),new Vector2(390,65),30,Color.white);Text("설정",new Vector2(-300,-115),new Vector2(390,65),30,Color.white);Text("메뉴 프레임 검토",new Vector2(-300,-190),new Vector2(390,45),19,new Color(.55f,.65f,.75f));
  Frame(54,new Vector2(260,190),new Vector2(510,150));Text("FLOW 72   ·   콤보 18",new Vector2(300,165),new Vector2(350,55),25,Color.white);
  Frame(69,new Vector2(260,20),new Vector2(510,100));Text("반격 준비 · 3박",new Vector2(260,20),new Vector2(440,60),29,new Color(1,.75f,.3f));
  Text("PERFECT",new Vector2(260,-100),new Vector2(500,90),52,cyan);Frame(55,new Vector2(260,-200),new Vector2(500,40));Text("상태·경고 패널 검토",new Vector2(260,-255),new Vector2(500,45),19,new Color(.55f,.65f,.75f));Text("실제 보유 이미지 · 정적 디자인 검토 / 게임 기능 적용 전",new Vector2(0,325),new Vector2(1150,45),21,Color.white);
  var camera=new GameObject("Review Camera").AddComponent<Camera>();camera.transform.position=new Vector3(0,0,-10);camera.orthographic=true;camera.orthographicSize=3;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.018f,.03f,.055f);camera.cullingMask=1<<31;
  foreach(var obj in scene.GetRootGameObjects())foreach(var tr in obj.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=31;
  var rt=new RenderTexture(1440,900,24);var old=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes("C:/Users/GSS/Documents/Codex/2026-11-08/new-chat/AssetLab/HudArtReview.png",image.EncodeToPNG());RenderTexture.active=old;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);
  EditorSceneManager.SaveScene(scene,"Assets/Editor/_LocalAssetReview/HudArtReview.unity");EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);return new{frames=new[]{52,54,55,69},worldSpace=true,staticStudy=true,koreanFont=font.name};
 }
}
