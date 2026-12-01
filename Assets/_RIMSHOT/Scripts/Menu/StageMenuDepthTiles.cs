using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private Transform depthRoot;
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
            depthRoot=new GameObject("3D Approach Guide").transform;
            depthRoot.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            depthMesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            depthRail=new Material(shader){name="Approach Rail",enableInstancing=true};depthRail.SetColor("_BaseColor",new Color(.065f,.13f,.18f));
            for(int lane=0;lane<7;lane++)
            {
                var tint=DrumPresentation.ColorFor(FallingOrder[lane]);
                depthMaterials[lane]=new Material(shader){name="Approach "+FallingOrder[lane],enableInstancing=true};
                depthMaterials[lane].SetColor("_BaseColor",Color.Lerp(tint,Color.white,.2f));
                var near=DepthPoint(lane,0);var far=DepthPoint(lane,1);
                var rail=DepthBox("Lane "+FallingOrder[lane],(near+far)*.5f,new Vector3(.014f,.014f,Vector3.Distance(near,far)),depthRail);
                rail.rotation=Quaternion.LookRotation(far-near);
                depthKeys[lane]=DepthBox("Receptor "+FallingOrder[lane],near,new Vector3(.24f,.025f,.13f),depthMaterials[lane]);
                var labelGo=new GameObject("Key "+FallingOrder[lane]);labelGo.transform.SetParent(depthRoot,false);
                labelGo.transform.position=near+new Vector3(0,-.065f,-.08f);
                var label=labelGo.AddComponent<TextMesh>();label.font=MenuFont;label.fontSize=48;label.characterSize=.0075f;
                label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.text=FallingKeyName(FallingOrder[lane]);label.color=Color.Lerp(tint,Color.white,.5f);
                labelGo.GetComponent<MeshRenderer>().sharedMaterial=MenuFont.material;
            }
            for(int i=0;i<depthChips.Length;i++)
            {
                depthChips[i]=DepthBox("3D Note "+i,Vector3.zero,new Vector3(.21f,.075f,.13f),depthMaterials[0]);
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
            int count=score.ReadTileCues(depthCues,FallingHorizon);
            for(int i=0;i<depthChips.Length;i++)
            {
                bool active=i<count&&depthCues[i].Seconds>=0;
                depthChips[i].gameObject.SetActive(active);if(!active)continue;
                var cue=depthCues[i];int lane=System.Array.IndexOf(FallingOrder,cue.Instrument);
                if(lane<0){depthChips[i].gameObject.SetActive(false);continue;}
                depthChips[i].position=DepthPoint(lane,Mathf.Clamp01((float)(cue.Seconds/FallingHorizon)));
                depthFaces[i].sharedMaterial=depthMaterials[lane];
                float width=cue.Technique==NoteTechnique.Power?.25f:cue.Technique==NoteTechnique.Soft?.16f:.21f;
                depthChips[i].localScale=new Vector3(width,cue.Technique==NoteTechnique.Power?.105f:.065f,.14f);
            }
            for(int lane=0;lane<7;lane++)
                depthKeys[lane].localScale=new Vector3(.24f,Time.unscaledTime<fallingKeyHitUntil[lane]?.055f:.025f,.13f);
        }
        private void DestroyDepthTiles()
        {
            if(depthRoot!=null)Destroy(depthRoot.gameObject);
            foreach(var material in depthMaterials)if(material!=null)Destroy(material);
            if(depthRail!=null)Destroy(depthRail);
        }
    }
}
