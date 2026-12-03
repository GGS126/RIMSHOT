using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private Transform depthRoot;
        private int depthLastCombo = -1;
        private string depthComboText;
        private readonly Transform[] depthChips = new Transform[96];
        private readonly Renderer[] depthFaces = new Renderer[96];
        private readonly Transform[] depthKeys = new Transform[7];
        private readonly Material[] depthMaterials = new Material[7];
        private Material depthRail;
        private readonly StageScore.TileCue[] depthCues = new StageScore.TileCue[96];
        private Mesh depthMesh;
        private Image[] depthFlatImages;
        private static Vector3 DepthPoint(int lane, float progress) => Vector3.Lerp(
            new Vector3((lane-3)*.29f, 1.12f, 1.28f), new Vector3((lane-3)*.40f, 2.65f, 8f), progress);

        private Transform DepthBox(string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = new GameObject(name);go.transform.SetParent(depthRoot, false);
            go.transform.position=position;go.transform.localScale=scale;
            go.AddComponent<MeshFilter>().sharedMesh=depthMesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            return go.transform;
        }
        private void CreateDepthTiles()
        {
            fallingBattle.font=DisplayFont!=null?DisplayFont:HeadingFont;
            fallingBattle.fontSize=52;fallingBattle.lineSpacing=1f;fallingBattle.verticalOverflow=VerticalWrapMode.Overflow;
            fallingBattle.rectTransform.sizeDelta=new Vector2(630,80);
            var comboOutline=fallingBattle.gameObject.AddComponent<Outline>();comboOutline.effectColor=new Color32(2,6,14,255);comboOutline.effectDistance=new Vector2(2,-2);
            depthRoot=new GameObject("3D Approach Guide").transform;
            depthRoot.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            depthMesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            depthChipMesh=BuildDepthChipMesh();var chipShader=Resources.Load<Shader>("Menu/DepthChip");
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            depthRail=new Material(shader){name="Approach Rail",enableInstancing=true};depthRail.SetColor("_BaseColor",new Color(.065f,.13f,.18f));
            for(int lane=0;lane<7;lane++)
            {
                var tint=DrumPresentation.ColorFor(FallingOrder[lane]);
                depthMaterials[lane]=new Material(chipShader){name="Approach "+FallingOrder[lane],enableInstancing=true};
                depthMaterials[lane].SetColor("_BaseColor",Color.Lerp(tint,Color.white,.2f));
                var near=DepthPoint(lane,0);var far=DepthPoint(lane,1);
                var rail=DepthBox("Lane "+FallingOrder[lane],(near+far)*.5f+Vector3.down*.06f,new Vector3(.014f,.014f,Vector3.Distance(near,far)),depthRail);
                rail.rotation=Quaternion.LookRotation(far-near);
                depthKeys[lane]=DepthBox("Receptor "+FallingOrder[lane],near,new Vector3(.24f,.025f,.055f),depthMaterials[lane]);
                depthKeys[lane].GetComponent<MeshFilter>().sharedMesh=depthChipMesh;
                var labelGo=new GameObject("Key "+FallingOrder[lane]);labelGo.transform.SetParent(depthRoot,false);
                labelGo.transform.position=near+new Vector3(0,-.065f,-.08f);
                var label=labelGo.AddComponent<TextMesh>();label.font=MenuFont;label.fontSize=48;label.characterSize=.0075f;
                label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.text=FallingKeyName(FallingOrder[lane]);label.color=Color.Lerp(tint,Color.white,.5f);
                labelGo.GetComponent<MeshRenderer>().sharedMaterial=MenuFont.material;
            }
            for(int i=0;i<depthChips.Length;i++)
            {
                depthChips[i]=DepthBox("3D Note "+i,Vector3.zero,new Vector3(.23f,.085f,.035f),depthMaterials[0]);
                depthChips[i].GetComponent<MeshFilter>().sharedMesh=depthChipMesh;
                depthFaces[i]=depthChips[i].GetComponent<Renderer>();depthChips[i].gameObject.SetActive(false);
            }
            // Keep the existing feedback/stats/technique guide; remove the flat opaque lane board.
            depthFlatImages=tilePanel.GetComponentsInChildren<Image>(true);
            foreach(var image in depthFlatImages)image.enabled=false;
            foreach(var label in fallingLaneLabels)label.enabled=false;
        }
        private void UpdateDepthTiles()
        {
            bool visible=tileCanvas.enabled&&tilePanel.gameObject.activeInHierarchy;
            depthRoot.gameObject.SetActive(visible);
            foreach(var image in depthFlatImages)image.enabled=false;
            foreach(var label in fallingNoteLabels)label.enabled=false;
            if(!visible)return;
            fallingBattle.enabled = music.IsStarting || PlayerSettings.Get(PlayerSettings.Option.HudCombo) >= .5f;
            int combo=score.Combo;
            if(depthLastCombo!=combo){depthComboText=$"{combo:N0} COMBO";depthLastCombo=combo;}
            SetText(fallingBattle,music.IsStarting?$"준비 {Mathf.Max(1,Mathf.CeilToInt((float)music.StartCountdown))}":depthComboText);
            var comboTint=combo<25?Color.Lerp(new Color32(225,237,250,255),new Color32(98,235,211,255),combo/25f):
                combo<100?Color.Lerp(new Color32(98,235,211,255),new Color32(255,216,118,255),(combo-25)/75f):
                Color.Lerp(new Color32(255,216,118,255),new Color32(244,150,234,255),Mathf.Clamp01((combo-100)/150f));
            fallingBattle.color=music.IsStarting?MenuAccent:comboTint;
            int count=score.ReadTileCues(depthCues,FallingHorizon);
            for(int i=0;i<depthChips.Length;i++)
            {
                bool active=i<count&&depthCues[i].Seconds>=0;
                depthChips[i].gameObject.SetActive(active);if(!active)continue;
                var cue=depthCues[i];int lane=System.Array.IndexOf(FallingOrder,cue.Instrument);
                if(lane<0){depthChips[i].gameObject.SetActive(false);continue;}
                depthChips[i].position=DepthPoint(lane,Mathf.Clamp01((float)(cue.Seconds/FallingHorizon)));
                depthFaces[i].sharedMaterial=depthMaterials[lane];
                float width=.23f;
                depthChips[i].localScale=new Vector3(width,.085f,.035f);
            }
            for(int lane=0;lane<7;lane++)
                depthKeys[lane].localScale=new Vector3(.24f,Time.unscaledTime<fallingKeyHitUntil[lane]?.045f:.025f,.055f);
        }
        private void DestroyDepthTiles()
        {
            if(depthRoot!=null)Destroy(depthRoot.gameObject);
            foreach(var material in depthMaterials)if(material!=null)Destroy(material);
            if(depthRail!=null)Destroy(depthRail);
            if(depthChipMesh!=null)Destroy(depthChipMesh);
        }
    }
}
