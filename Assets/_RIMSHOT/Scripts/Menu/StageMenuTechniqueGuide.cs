using UnityEngine;
using UnityEngine.UI;

namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private RectTransform techniqueGuide;
        private void BuildTechniqueLegend()
        {
            var names=new[]{"기본","약타","강타 ∧","연타","준비 ↑↑"};
            var colors=new[]{new Color32(153,187,215,255),new Color32(126,198,204,255),new Color32(255,200,91,255),new Color32(109,218,189,255),new Color32(201,169,242,255)};
            for(int i=0;i<5;i++)
            {
                float x=(i-2)*122;
                var key=FallingImage("Technique Legend "+i,tilePanel,x,188,114,26,new Color32(13,24,38,255));
                FallingImage("Legend Color",key.transform,-49,0,3,16,colors[i]);
                var label=Label(key.transform as RectTransform,names[i],4,0,102,25,17);label.color=colors[i];label.fontStyle=FontStyle.Bold;
            }
        }
        private void ShowTechniqueFeedback(RhythmGrade grade,float now)
        {
            string text="";
            if(grade!=RhythmGrade.Miss)
                text=score.LastTechnique switch
                {
                    NoteTechnique.Soft=>score.LastTechniqueSucceeded?$"약타 성공 +{score.TechniqueAward}":"기본 판정 인정 · 약타 조건 미충족",
                    NoteTechnique.Power=>score.LastTechniqueSucceeded?$"강타 성공 +{score.TechniqueAward}":"기본 판정 인정 · 강타 조건 미충족",
                    NoteTechnique.Roll=>score.LastTechniqueSucceeded?$"교대 연타 +{score.RollAlternationAward}":"연타 성공",
                    NoteTechnique.Lift=>score.LastTechniqueSucceeded?$"LIFT 성공 +{score.TechniqueAward}":"기본 판정 인정 · 준비/손 조건 미충족",
                    _=>""
                };
            SetText(fallingTechniqueFeedback,text);
            fallingTechniqueFeedback.color=score.LastTechniqueSucceeded?new Color32(186,238,219,255):new Color32(198,207,219,255);
            fallingTechniqueUntil=now+.65f;
        }
        private void OpenTechniqueGuide()
        {
            if(techniqueGuide==null)
            {
                techniqueGuide=NewPanel("Technique Guide",850,590,new Vector3(0,1.55f,2f),5);
                Label(techniqueGuide,"타일 연주 안내",0,246,760,52,38);
                var titles=new[]{"기본 — 박자에 맞춰 타격","약타 — 얇은 타일 · 부드럽게","강타 ∧ — 강조 테두리 · 자연스러운 스윙","연타 — 연결된 타일 · 박자마다 타격","준비 ↑↑ — 양손 준비 후 양쪽 크래시"};
                var bodies=new[]{"악기 색과 레인을 보고 판정선에서 칩니다.","작은 동작으로 가볍게 칩니다.","속도와 이동 거리를 확인합니다. 과도한 힘은 필요 없습니다.","양손을 번갈아 맞히면 추가 보너스가 있습니다.","정면에서 양손을 들어 준비 완료 안내 후 내려칩니다."};
                for(int i=0;i<5;i++)
                {
                    var title=Label(techniqueGuide,titles[i],0,172-i*70,780,34,25);title.fontStyle=FontStyle.Bold;
                    Label(techniqueGuide,bodies[i],0,142-i*70,780,28,20).color=new Color32(184,205,223,255);
                }
                Label(techniqueGuide,"동작 조건을 못 맞춰도 정확한 타격의 기본 점수는 유지됩니다.",0,-190,790,32,21);
                MakeButton(techniqueGuide,"일시정지로 돌아가기",0,-244,430,CloseTechniqueGuide);
            }
            pausePanel.gameObject.SetActive(false);techniqueGuide.gameObject.SetActive(true);
        }
        private void CloseTechniqueGuide()
        {
            techniqueGuide.gameObject.SetActive(false);pausePanel.gameObject.SetActive(true);
        }
    }
}
