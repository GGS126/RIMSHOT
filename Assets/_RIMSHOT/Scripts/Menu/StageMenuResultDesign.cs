using UnityEngine;using UnityEngine.UI;
namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private Text resultRank,resultScore,resultAccuracy,resultCombo,resultPerfect,resultGood,resultMiss,resultRecord;
        private void CreateResultLayout()
        {
            resultPanel=NewPanel("Stage Results",900,700,new Vector3(0,1.68f,2.2f),5);
            resultPanel.localScale=Vector3.one*.00225f;
            Label(resultPanel,"PERFORMANCE RESULTS",0,316,800,27,18).color=MenuAccent;
            resultTitle=Label(resultPanel,"",0,264,820,76,29);
            MenuRule(resultPanel,"Result Divider",0,215,814,2,new Color(.15f,.25f,.34f));
            Label(resultPanel,"RANK",-286,183,220,30,19).color=MenuMuted;
            resultRank=Label(resultPanel,"—",-286,94,240,177,164);resultRank.font=DisplayFont!=null?DisplayFont:HeadingFont;
            resultRecord=Label(resultPanel,"",-286,-9,235,30,18);
            Label(resultPanel,"FINAL SCORE",124,179,480,30,18).color=MenuMuted;
            resultScore=Label(resultPanel,"0",124,129,500,80,65);resultScore.font=DisplayFont!=null?DisplayFont:HeadingFont;
            Label(resultPanel,"정확도",-2,68,220,30,20).color=MenuMuted;
            Label(resultPanel,"최대 콤보",251,68,220,30,20).color=MenuMuted;
            resultAccuracy=Label(resultPanel,"—",-2,30,230,52,39);
            resultCombo=Label(resultPanel,"0",251,30,230,52,39);
            resultAccuracy.font=DisplayFont!=null?DisplayFont:HeadingFont;resultCombo.font=resultAccuracy.font;
            resultPerfect=ResultCount("PERFECT",-270,new Color32(116,233,210,255));
            resultGood=ResultCount("GOOD",0,new Color32(250,208,128,255));
            resultMiss=ResultCount("MISS",270,new Color32(241,155,151,255));
            resultStats=Label(resultPanel,"",0,-174,812,126,21);resultStats.color=MenuMuted;
            MakeButton(resultPanel,"다시 플레이",-269,-286,246,music.RestartPerformance,58);
            MakeButton(resultPanel,combatPractice?"연습 메뉴":"곡 선택",0,-286,246,()=>{openTutorialMenuOnLoad=combatPractice;openSelectorOnLoad=!combatPractice;navigator.OpenMainMenu();},58);
            MakeButton(resultPanel,"메인 메뉴",269,-286,246,navigator.OpenMainMenu,58);
            foreach(var text in resultPanel.GetComponentsInChildren<Text>()) if(text.font==DisplayFont){text.verticalOverflow=VerticalWrapMode.Overflow;text.lineSpacing=1f;}
            resultPanel.gameObject.SetActive(false);
        }
        private Text ResultCount(string title,float x,Color tint)
        {
            MenuRule(resultPanel,"Result "+title,x,-67,248,82,new Color32(20,33,48,255));
            Label(resultPanel,title,x,-45,235,25,17).color=tint;
            var value=Label(resultPanel,"0",x,-79,235,42,32);value.font=DisplayFont!=null?DisplayFont:HeadingFont;return value;
        }
        private void RefreshResultHeadline(bool best)
        {
            resultRank.text=score.Rank;
            resultRank.color=score.Rank switch{"S"=>new Color32(255,217,125,255),"A"=>MenuAccent,"B"=>new Color32(124,192,244,255),_=>new Color32(191,195,219,255)};
            resultScore.text=score.Score.ToString("N0");resultAccuracy.text=score.Accuracy is {} a?(a*100).ToString("0.0")+"%":"—";
            resultCombo.text=score.MaxCombo.ToString("N0");resultPerfect.text=score.Perfect.ToString("N0");resultGood.text=score.Good.ToString("N0");resultMiss.text=score.Miss.ToString("N0");
            resultRecord.text=score.DemoAssist?"보조 플레이 · 기록 미저장":best?"최고 기록 갱신":"플레이 결과";resultRecord.color=best?MenuAccent:MenuMuted;
        }
    }
}
