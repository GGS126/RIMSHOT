using UnityEngine;
using UnityEngine.UI;

namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private RectTransform techniqueGuide;
        private void BuildTechniqueLegend()
        {
            if(music.RhythmOnly)return;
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
                var titles=new[]{"모든 타일은 일반 타격","악기 색과 레인을 확인","판정선에서 타격","일반 모드의 콤보","자동 시연은 별도 모드"};
                var bodies=new[]{"강타·약타·양손 준비 같은 별도 조건은 없습니다.","타일에 해당하는 실제 드럼을 편하게 칩니다.","3D 타일이 앞쪽 판정 지점에 도착할 때 칩니다.","PERFECT/GOOD은 콤보 증가, MISS는 초기화됩니다.","자동 판정 · 3 MISS · 최고 기록 미저장. 설정에서 끌 수 있습니다."};
                for(int i=0;i<5;i++)
                {
                    var title=Label(techniqueGuide,titles[i],0,172-i*70,780,34,25);title.fontStyle=FontStyle.Bold;
                    Label(techniqueGuide,bodies[i],0,142-i*70,780,28,20).color=new Color32(184,205,223,255);
                }
                Label(techniqueGuide,"과도하게 힘주지 말고 편안하게 연주하세요.",0,-190,790,32,21);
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
