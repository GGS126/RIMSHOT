using System;
using UnityEngine;
using UnityEngine.UI;

namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private static readonly DrumType[] FallingOrder = { DrumType.LeftCrash, DrumType.HiHat,
            DrumType.Snare, DrumType.Tom1, DrumType.Kick, DrumType.Tom2, DrumType.Crash };
        private const double FallingHorizon = 2.5d;
        private const float FallingStrikeY = -132f;
        private RectTransform[] fallingNotes;
        private readonly StageScore.TileCue[] fallingCues = new StageScore.TileCue[32];
        private readonly Image[] fallingFaces = new Image[32];
        private readonly Image[] fallingLanes = new Image[7];
        private readonly Text[] fallingNoteLabels = new Text[32];
        private Text fallingBattle, fallingStats;
        private Canvas fallingQteCanvas;
        private Image fallingFlow, fallingBoss, fallingHp, fallingRoll;
        private readonly Text[] fallingLaneLabels = new Text[7];

        private static float FallingX(DrumType type) => (Array.IndexOf(FallingOrder, type)-3)*86f;

        private Image FallingImage(string name, Transform parent, float x,float y,float width,float height,Color color)
        {
            var image=Rect(name,parent as RectTransform,x,y,width,height).gameObject.AddComponent<Image>();
            image.color=color;image.raycastTarget=false;return image;
        }

        private void CreateFallingHud()
        {
            tilePanel=NewPanel("Central Falling Lanes",680,530,new Vector3(0f,1.62f,2.05f),2);
            tilePanel.localScale=Vector3.one*.00165f;
            RegisterHud(tilePanel);
            tilePanel.GetComponent<Image>().color=new Color32(7,16,29,100);
            tileCanvas=tilePanel.GetComponent<Canvas>();
            for(int lane=0;lane<7;lane++)
            {
                float x=(lane-3)*86f;var tint=DrumPresentation.ColorFor(FallingOrder[lane]);
                fallingLanes[lane]=FallingImage("Lane "+FallingOrder[lane],tilePanel,x,33,80,330,new Color(tint.r,tint.g,tint.b,.08f));
                FallingImage("Lane Rail",tilePanel,x+42,33,1,330,new Color(1,1,1,.12f));
                FallingImage("Instrument Key",tilePanel,x,-161,80,37,Color.Lerp(new Color(.02f,.04f,.07f),tint,.48f));
                fallingLaneLabels[lane]=Label(tilePanel,GuideName(FallingOrder[lane]),x,-161,80,34,17);
                fallingLaneLabels[lane].fontStyle=FontStyle.Bold;
            }
            strikeLine=FallingImage("Strike Line",tilePanel,0,FallingStrikeY,602,5,CyanTint);
            tileResult=Label(tilePanel,"",0,-204,540,40,36);tileResult.fontStyle=FontStyle.Bold;
            var outline=tileResult.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(3,9,18,255);outline.effectDistance=new Vector2(2,-2);
            fallingBattle=Label(tilePanel,"",0,-246,630,30,23);fallingBattle.fontStyle=FontStyle.Bold;
            fallingStats=Label(tilePanel,"",0,215,620,27,20);
            fallingFlow=FallingMeter("FLOW",-213,188,180,CyanTint);
            fallingHp=FallingMeter("내 HP",0,188,180,new Color32(95,224,176,255));
            fallingBoss=FallingMeter("보스",213,188,180,WarningTint);
            fallingRoll=FallingImage("Roll Progress",tilePanel,-300,-184,0,5,WarningTint);
            fallingRoll.rectTransform.pivot=new Vector2(0,.5f);
            fallingNotes=new RectTransform[32];
            for(int i=0;i<32;i++)
            {
                fallingFaces[i]=FallingImage("Falling Note",tilePanel,0,0,72,21,Color.white);
                fallingNotes[i]=fallingFaces[i].rectTransform;
                fallingNoteLabels[i]=Label(fallingNotes[i],"",0,0,70,21,12);
                fallingNoteLabels[i].color=new Color32(6,14,25,255);fallingNoteLabels[i].fontStyle=FontStyle.Bold;
                fallingNotes[i].gameObject.SetActive(false);
            }
            tileResult.transform.SetAsLastSibling();
            score.TileResolved+=OnTileResolved;
            if(qte!=null)qte.Result+=OnFallingBattleResult;
            if(scoreHud!=null)scoreHud.GetComponent<Canvas>().enabled=false;
            // Reuse the battle feedback audio; its text is rendered next to the lanes below.
            if(qteHud!=null){fallingQteCanvas=qteHud.GetComponent<Canvas>();fallingQteCanvas.enabled=false;}
            var core=GameObject.Find("PULSE CORE");
            if(core!=null)
            {
                var offset=new GameObject("Boss Visual Above Lanes").transform;
                offset.SetParent(core.transform.parent,false);offset.localPosition=new Vector3(0,.85f,.9f);
                core.transform.SetParent(offset,false);
            }
            ResetTilePlaytestHud();
        }

        private Image FallingMeter(string title,float x,float y,float width,Color color)
        {
            var track=FallingImage(title,tilePanel,x,y,width,9,new Color32(24,38,56,255));
            var fill=FallingImage("Fill",track.transform,0,0,width,9,color);
            fill.rectTransform.anchorMin=Vector2.zero;fill.rectTransform.anchorMax=Vector2.one;
            fill.rectTransform.offsetMin=fill.rectTransform.offsetMax=Vector2.zero;return fill;
        }

        private void OnFallingBattleResult(bool success)
        {
            if(fallingNotes==null)return;
            tileResultUntil=Time.unscaledTime+.85f;
            SetText(tileResult,success?"반격 성공!":"피격");tileResult.color=success?CyanTint:WarningTint;
        }

        private void UpdateFallingHud()
        {
            if(fallingQteCanvas!=null)fallingQteCanvas.enabled=false;
            bool visible=!paused&&music.State==MusicState.Playing;
            tileCanvas.enabled=visible;
            if(!visible){ShowNoteRings(0,0,false);return;}
            fallingFlow.rectTransform.anchorMax=new Vector2(flow.Normalized,1);
            fallingHp.rectTransform.anchorMax=new Vector2((float)battle.PlayerHp/Mathf.Max(1,battle.PlayerMaxHp),1);
            fallingBoss.rectTransform.anchorMax=new Vector2((float)battle.BossHp/Mathf.Max(1,battle.BossMaxHp),1);
            SetText(fallingStats,$"FLOW {flow.Current:0}   ·   내 HP {battle.PlayerHp}   ·   보스 {battle.BossHp}   ·   {score.Score:N0}점  {score.Combo} COMBO");
            int count=0,mask=0;double horizon=FallingHorizon;
            var authored=qte!=null?qte.Authored:null;
            bool battleInput=authored!=null&&(qte.HasPreview||qte.IsActive);
            fallingRoll.rectTransform.sizeDelta=new Vector2(0,5);
            if(battleInput)
            {
                horizon=3.2;
                string action=authored.Kind==SongChallengeKind.ChargeBlock?GuideName(authored.RollInstrument)+" 연타":authored.Kind==SongChallengeKind.DualCrash?"양쪽 크래시 동시 타격":"박자에 맞춰 반격";
                SetText(fallingBattle,qte.HasPreview?$"{music.AttackWarningRemaining:0.0}초 후 · {action}":authored.Kind==SongChallengeKind.ChargeBlock?$"{action}  {qte.Progress}/{qte.RequiredRollHits}":action);
                fallingBattle.color=WarningTint;
                if(authored.Kind==SongChallengeKind.ChargeBlock)
                {
                    mask=1<<(int)authored.RollInstrument;
                    fallingRoll.rectTransform.sizeDelta=new Vector2(600f*qte.Progress/qte.RequiredRollHits,5);
                }
                else if(authored.Kind==SongChallengeKind.DualCrash)
                {
                    double beat=authored.Notes!=null&&authored.Notes.Length>0?authored.Notes[0].Beat:0;
                    double remaining=qte.CueTime((float)beat)-music.Position;
                    fallingCues[count++]=new StageScore.TileCue(DrumType.LeftCrash,remaining);
                    fallingCues[count++]=new StageScore.TileCue(DrumType.Crash,remaining);
                }
                else if(authored.Notes!=null)
                    for(int i=qte.IsActive?qte.Progress:0;i<authored.Notes.Length&&count<fallingCues.Length;i++)
                    {
                        var note=authored.Notes[i];fallingCues[count++]=new StageScore.TileCue(note.Instrument,qte.CueTime(note.Beat)-music.Position);
                    }
            }
            else
            {
                bool free=qte==null||!qte.IsActive;
                count=free&&battle.Phase!=BattlePhase.Recovery?score.ReadTileCues(fallingCues,horizon):0;
                SetText(fallingBattle,battle.Phase==BattlePhase.Prepare?$"공격 예고":battle.Phase==BattlePhase.Recovery?"연주로 복귀":"판정선에 닿을 때 타격");
                fallingBattle.color=battle.Phase==BattlePhase.Prepare?WarningTint:CyanTint;
            }
            for(int lane=0;lane<7;lane++)
            {
                var tint=DrumPresentation.ColorFor(FallingOrder[lane]);bool roll=(mask&(1<<(int)FallingOrder[lane]))!=0;
                fallingLanes[lane].color=new Color(tint.r,tint.g,tint.b,roll ? .24f : .08f);
            }
            for(int i=0;i<fallingNotes.Length;i++)
            {
                bool show=i<count&&fallingCues[i].Seconds<=horizon&&fallingCues[i].Seconds>=-.18;
                fallingNotes[i].gameObject.SetActive(show);
                if(!show)continue;
                var cue=fallingCues[i];float progress=(float)(cue.Seconds/horizon);
                fallingNotes[i].anchoredPosition=new Vector2(FallingX(cue.Instrument),FallingStrikeY+Mathf.Clamp(progress,-.06f,1)*300);
                fallingFaces[i].color=Color.Lerp(DrumPresentation.ColorFor(cue.Instrument),Color.white,battleInput ? .25f : .08f);
                SetText(fallingNoteLabels[i],battleInput?"반격":"");
            }
            if(mask==0&&count>0)mask=1<<(int)fallingCues[0].Instrument;
            if(PlayerSettings.Get(PlayerSettings.Option.TileRing)<.5f)mask=0;
            ShowNoteRings(mask,count>0?1-Mathf.Clamp01((float)(fallingCues[0].Seconds/horizon)):.7f,false);
            strikeLine.color=battleInput?WarningTint:count>0&&Math.Abs(fallingCues[0].Seconds)<.06?Color.white:CyanTint;
            tileResult.enabled=Time.unscaledTime<tileResultUntil&&PlayerSettings.Get(PlayerSettings.Option.HudJudgment)>=.5f;
        }
    }
}
