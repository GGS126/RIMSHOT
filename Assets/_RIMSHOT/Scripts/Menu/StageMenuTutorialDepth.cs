using UnityEngine;
namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private void ShowTutorialDepth(DrumType[] pattern, int first, double seconds, double spacing)
        {
            tileCanvas.enabled = true;
            depthRoot.gameObject.SetActive(true);
            fallingStats.text = "3D 타일 연습 · 실제 드럼을 직접 치세요";
            fallingBattle.text = "판정 지점에 도착할 때 타격";
            fallingBattle.fontSize = 25;
            int count = 0;
            for (int i = first; i < pattern.Length && count < depthCues.Length; i++)
            {
                double remaining = seconds + (i - first) * spacing;
                if (remaining > FallingHorizon) break;
                depthCues[count++] = new StageScore.TileCue(pattern[i], remaining);
            }
            for (int i = 0; i < depthChips.Length; i++)
            {
                bool active = i < count && depthCues[i].Seconds >= 0;
                depthChips[i].gameObject.SetActive(active);
                if (!active) continue;
                int lane = System.Array.IndexOf(FallingOrder, depthCues[i].Instrument);
                if (lane < 0) { depthChips[i].gameObject.SetActive(false); continue; }
                depthChips[i].position = DepthPoint(lane, Mathf.Clamp01((float)(depthCues[i].Seconds / FallingHorizon)));
                depthFaces[i].sharedMaterial = depthMaterials[lane];
                depthChips[i].localScale = new Vector3(.23f, .085f, .035f);
            }
            tileResult.enabled = Time.unscaledTime < tileResultUntil;
        }
    }
}
