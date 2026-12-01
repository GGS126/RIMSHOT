using System;
using UnityEngine;
using UnityEngine.UI;

namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private static readonly DrumType[] FallingOrder = { DrumType.LeftCrash, DrumType.HiHat,
            DrumType.Snare, DrumType.Tom1, DrumType.Kick, DrumType.Tom2, DrumType.Crash };
        private double FallingHorizon => 2.5d / Math.Max(.5d, PlayerSettings.Get(PlayerSettings.Option.NoteSpeed));
        private const float FallingStrikeY = -132f;
        private float FallingTravel => music.RhythmOnly ? 280f : 300f;
        private RectTransform[] fallingNotes;
        private readonly StageScore.TileCue[] fallingCues = new StageScore.TileCue[32];
        private readonly Image[] fallingFaces = new Image[32];
        private readonly Image[] fallingLanes = new Image[7];
        private readonly Text[] fallingNoteLabels = new Text[32];
        private Text fallingBattle, fallingStats;
        private Text fallingTechniqueFeedback;
        private float fallingTechniqueUntil;
        private Canvas fallingQteCanvas, fallingLegacyBattleCanvas;
        private Image fallingFlow, fallingBoss, fallingHp, fallingRoll;
        private readonly Text[] fallingLaneLabels = new Text[7];
        private readonly Image[] fallingReceptors = new Image[7];
        private readonly RectTransform[] fallingBeatLines = new RectTransform[12];
        private readonly Image[] fallingBeatImages = new Image[12];
        private readonly Image[] fallingChipGlints = new Image[32];
        private readonly Image[] fallingChipBorders = new Image[32];
        private readonly Image[] fallingRollLinks = new Image[32];
        private float fallingTextRefresh;
        private readonly float[] fallingKeyHitUntil = new float[7];
        private readonly float[] fallingKeyMissUntil = new float[7];
        private readonly Image[] fallingMissGhosts = new Image[7];

        private static float FallingChipWidth(DrumType type) => type == DrumType.Kick ? 82f :
            type is DrumType.Crash or DrumType.LeftCrash ? 78f : type == DrumType.HiHat ? 65f : 72f;
        private static string FallingKeyName(DrumType type) => type switch {
            DrumType.LeftCrash => "왼심벌", DrumType.Crash => "오른심벌",
            DrumType.Tom1 => "탐1", DrumType.Tom2 => "탐2", _ => GuideName(type)
        };

        private static float FallingX(DrumType type) => (Array.IndexOf(FallingOrder, type)-3)*86f;

        private Image FallingImage(string name, Transform parent, float x,float y,float width,float height,Color color)
        {
            var image=Rect(name,parent as RectTransform,x,y,width,height).gameObject.AddComponent<Image>();
            image.color=color;image.raycastTarget=false;return image;
        }

        private void CreateFallingHud()
        {
            tilePanel=NewPanel("Central Falling Lanes",680,530,new Vector3(0f,1.62f,2.05f),2);
            tilePanel.localScale=Vector3.one*.00188f;
            RegisterHud(tilePanel);
            tilePanel.GetComponent<Image>().color=new Color32(5,11,20,224);
            tileCanvas=tilePanel.GetComponent<Canvas>();
            FallingImage("Top Accent",tilePanel,0,233,632,3,new Color32(91,204,228,220));
            FallingImage("Left Frame",tilePanel,-315,22,2,412,new Color32(68,112,141,210));
            FallingImage("Right Frame",tilePanel,315,22,2,412,new Color32(68,112,141,210));
            Label(tilePanel,"RIMSHOT  /  LIVE DRUMS",0,249,610,20,15).color=new Color32(131,169,189,255);
            for(int lane=0;lane<7;lane++)
            {
                float x=(lane-3)*86f;var tint=DrumPresentation.ColorFor(FallingOrder[lane]);
                fallingLanes[lane]=FallingImage("Lane "+FallingOrder[lane],tilePanel,x,33,80,330,Color.Lerp(new Color(.018f,.028f,.045f,.98f),new Color(tint.r,tint.g,tint.b,.98f),.055f));
                FallingImage("Lane Rail",tilePanel,x+42,33,1,330,new Color(1,1,1,.18f));
                FallingImage("Instrument Key",tilePanel,x,-161,80,37,new Color32(15,26,42,255));
                FallingImage("Key Color",tilePanel,x,-179,80,3,tint);
                fallingReceptors[lane]=FallingImage("Strike Receptor",tilePanel,x,FallingStrikeY,80,9,tint*.8f);
                fallingMissGhosts[lane]=FallingImage("Missed Note Ghost",tilePanel,x,FallingStrikeY+17,74,24,new Color(1,.38f,.26f,.25f));
                fallingMissGhosts[lane].gameObject.SetActive(false);
                fallingLaneLabels[lane]=Label(tilePanel,FallingKeyName(FallingOrder[lane]),x,-160,78,30,20);
                fallingLaneLabels[lane].resizeTextForBestFit=true;
                fallingLaneLabels[lane].resizeTextMinSize=16;fallingLaneLabels[lane].resizeTextMaxSize=20;
                fallingLaneLabels[lane].fontStyle=FontStyle.Bold;
            }
            for(int i=0;i<fallingBeatLines.Length;i++) {
                fallingBeatImages[i]=FallingImage("Beat Guide",tilePanel,0,0,602,1,new Color(1,1,1,.1f));
                fallingBeatLines[i]=fallingBeatImages[i].rectTransform;
            }
            strikeLine=FallingImage("Strike Line",tilePanel,0,FallingStrikeY,602,3,new Color32(229,246,255,255));
            tileResult=Label(tilePanel,"",0,-204,540,40,36);tileResult.fontStyle=FontStyle.Bold;
            var outline=tileResult.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(3,9,18,255);outline.effectDistance=new Vector2(2,-2);
            fallingBattle=Label(tilePanel,"",0,-246,630,30,23);fallingBattle.fontStyle=FontStyle.Bold;
            fallingStats=Label(tilePanel,"",0,215,620,27,20);
            fallingFlow=FallingMeter("FLOW",-213,188,180,CyanTint);
            fallingHp=FallingMeter("내 HP",0,188,180,new Color32(95,224,176,255));
            fallingBoss=FallingMeter("보스",213,188,180,WarningTint);
            fallingRoll=FallingImage("Roll Progress",tilePanel,-300,-184,0,5,WarningTint);
            fallingRoll.rectTransform.pivot=new Vector2(0,.5f);
            for (int i = 0; i < 32; i++)
                fallingRollLinks[i] = FallingImage("Roll Link", tilePanel, 0, 0, 14, 0, new Color(.3f,.9f,.8f,.3f));
            fallingNotes=new RectTransform[32];
            for(int i=0;i<32;i++)
            {
                fallingFaces[i]=FallingImage("Falling Note",tilePanel,0,0,72,21,Color.white);
                fallingNotes[i]=fallingFaces[i].rectTransform;
                fallingChipBorders[i]=FallingImage("Chip Rim",fallingNotes[i],0,0,72,26,new Color32(2,7,14,255));
                fallingChipGlints[i]=FallingImage("Chip Glint",fallingNotes[i],0,6,68,3,new Color(1,1,1,.82f));
                FallingImage("Chip Foot",fallingNotes[i],0,-7,68,3,new Color(0,0,0,.45f));
                fallingNoteLabels[i]=Label(fallingNotes[i],"",0,0,70,21,12);
                fallingNoteLabels[i].color=new Color32(6,14,25,255);fallingNoteLabels[i].fontStyle=FontStyle.Bold;
                fallingNotes[i].gameObject.SetActive(false);
            }
            tileResult.transform.SetAsLastSibling();
            foreach(var entry in hudPanels) {
                if(entry.panel.name is "Player Status" or "Score and Combo")entry.panel.gameObject.SetActive(false);
            }
            score.TileResolved+=OnTileResolved;
            if(qte!=null)qte.Result+=OnFallingBattleResult;
            if(scoreHud!=null)scoreHud.GetComponent<Canvas>().enabled=false;
            fallingLegacyBattleCanvas=GetComponent<Canvas>();
            if(fallingLegacyBattleCanvas!=null)fallingLegacyBattleCanvas.enabled=false;
            // Reuse the battle feedback audio; its text is rendered next to the lanes below.
            if(qteHud!=null){fallingQteCanvas=qteHud.GetComponent<Canvas>();fallingQteCanvas.enabled=false;}
            var core=GameObject.Find("PULSE CORE");
            if(core!=null && music.RhythmOnly) core.SetActive(false);
            if(core!=null && !music.RhythmOnly)
            {
                var offset=new GameObject("Boss Visual Above Lanes").transform;
                offset.SetParent(core.transform.parent,false);offset.localPosition=new Vector3(0,1.05f,.9f);
                core.transform.SetParent(offset,false);
            }
            if (music.RhythmOnly)
            {
                fallingFlow.transform.parent.gameObject.SetActive(false);
                fallingHp.transform.parent.gameObject.SetActive(false);
                fallingBoss.transform.parent.gameObject.SetActive(false);
                BuildTechniqueLegend();
                fallingBattle.rectTransform.anchoredPosition = new Vector2(0,-254);
                fallingBattle.fontSize=18;
                fallingBattle.rectTransform.sizeDelta=new Vector2(630,20);
                tileResult.rectTransform.anchoredPosition=new Vector2(0,-195);
                fallingTechniqueFeedback=Label(tilePanel,"",0,-229,620,24,20);
            }
            ResetTilePlaytestHud();
        }

        private Image FallingMeter(string title,float x,float y,float width,Color color)
        {
            var track=FallingImage(title,tilePanel,x,y,width,9,new Color32(22,35,49,255));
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
            if(fallingLegacyBattleCanvas!=null)fallingLegacyBattleCanvas.enabled=false;
            bool visible=!paused&&(music.State==MusicState.Playing||music.IsStarting) && (!music.Song.PresentationAssist || (!music.IsStarting && music.Position>=3d));
            tileCanvas.enabled=visible;
            if(!visible){ShowNoteRings(0,0,false);return;}
            fallingFlow.rectTransform.anchorMax=new Vector2(flow.Normalized,1);
            fallingHp.rectTransform.anchorMax=new Vector2((float)battle.PlayerHp/Mathf.Max(1,battle.PlayerMaxHp),1);
            fallingBoss.rectTransform.anchorMax=new Vector2((float)battle.BossHp/Mathf.Max(1,battle.BossMaxHp),1);
            if(Time.unscaledTime>=fallingTextRefresh) {
                fallingTextRefresh=Time.unscaledTime+.1f;
                SetText(fallingStats,music.RhythmOnly ? $"{(music.Song.PresentationAssist ? "시연 보조 · " : "")}{score.Score:N0}점{(depthRoot == null && PlayerSettings.Get(PlayerSettings.Option.HudCombo) >= .5f ? $"   ·   {score.Combo} COMBO" : "")}   ·   {music.Position:0} / {music.Duration:0}초" : $"{score.Score:N0}점   ·   {score.Combo} COMBO     FLOW {flow.Current:0}   HP {battle.PlayerHp} / 보스 {battle.BossHp}");
            }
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
                    mask=(1<<(int)DrumType.LeftCrash)|(1<<(int)DrumType.Crash);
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
                SetText(fallingBattle,battle.Phase==BattlePhase.Prepare?$"공격 예고":battle.Phase==BattlePhase.Recovery?"연주로 복귀":depthRoot!=null?fallingBattle.text:"판정선에 닿을 때 타격");
                fallingBattle.color=battle.Phase==BattlePhase.Prepare?WarningTint:CyanTint;
                if (music.RhythmOnly && depthRoot == null) SetText(fallingBattle,"판정선에서 타격 · 자유 타격은 감점 없음");
            }
            if (music.RhythmOnly && !string.IsNullOrEmpty(score.LiftHint))
            { SetText(fallingBattle,score.LiftHint); fallingBattle.color=new Color32(210,174,255,255); }
            int nextLaneMask=mask!=0?mask:count>0?1<<(int)fallingCues[0].Instrument:0;
            for(int lane=0;lane<7;lane++)
            {
                var tint=DrumPresentation.ColorFor(FallingOrder[lane]);bool roll=(nextLaneMask&(1<<(int)FallingOrder[lane]))!=0;
                bool hit=Time.unscaledTime<fallingKeyHitUntil[lane];
                fallingLanes[lane].color=Color.Lerp(new Color(.018f,.028f,.045f,.98f),new Color(tint.r,tint.g,tint.b,.98f),roll ? .22f : .055f);
                bool miss=Time.unscaledTime<fallingKeyMissUntil[lane]&&PlayerSettings.Get(PlayerSettings.Option.HudJudgment)>=.5f;
                fallingMissGhosts[lane].gameObject.SetActive(miss);
                if(miss) fallingMissGhosts[lane].color=new Color(1,.38f,.26f,.25f*Mathf.Clamp01((fallingKeyMissUntil[lane]-Time.unscaledTime)/.4f));
                fallingReceptors[lane].color=miss?WarningTint:hit?Color.white:Color.Lerp(tint*.65f,tint,roll ? .8f : .2f);
                fallingLaneLabels[lane].color=miss?WarningTint:hit?Color.white:Color.Lerp(Color.white,tint,.25f);
            }
            UpdateFallingBeatLines(horizon,battleInput);
            for(int i=0;i<fallingNotes.Length;i++)
            {
                bool show=i<count&&fallingCues[i].Seconds<=horizon&&fallingCues[i].Seconds>=-.18;
                fallingNotes[i].gameObject.SetActive(show);
                fallingRollLinks[i].gameObject.SetActive(false);
                if(!show)continue;
                var cue=fallingCues[i];float progress=(float)(cue.Seconds/horizon);
                fallingNotes[i].anchoredPosition=new Vector2(FallingX(cue.Instrument),FallingStrikeY+Mathf.Clamp(progress,-.06f,1)*FallingTravel);
                if (cue.Technique == NoteTechnique.Roll && cue.NextSeconds > cue.Seconds)
                {
                    float from = Mathf.Clamp01((float)(cue.Seconds/horizon));
                    float to = Mathf.Clamp01((float)(cue.NextSeconds/horizon));
                    var link = fallingRollLinks[i]; link.gameObject.SetActive(to > from);
                    link.rectTransform.anchoredPosition = new Vector2(FallingX(cue.Instrument), FallingStrikeY + (from + to)*FallingTravel*.5f);
                    link.rectTransform.sizeDelta = new Vector2(14, (to-from)*FallingTravel);
                }
                float width=FallingChipWidth(cue.Instrument);
                bool soft = cue.Technique == NoteTechnique.Soft; bool power = cue.Technique == NoteTechnique.Power;
                fallingNotes[i].sizeDelta=new Vector2(width,power ? 32 : soft ? 15 : 26);
                fallingChipBorders[i].rectTransform.sizeDelta=new Vector2(width-4,power ? 26 : soft ? 9 : 20);
                fallingChipGlints[i].rectTransform.sizeDelta=new Vector2(width-8,3);
                fallingFaces[i].color=new Color32(2,7,14,255);
                fallingChipBorders[i].color=Color.Lerp(DrumPresentation.ColorFor(cue.Instrument),Color.white,battleInput ? .35f : .12f);
                if (power) fallingFaces[i].color = new Color32(255,196,75,255);
                if (cue.Technique == NoteTechnique.Lift) { fallingFaces[i].color=new Color32(188,140,236,255); fallingChipGlints[i].color=new Color32(229,204,255,255); }
                else fallingChipGlints[i].color=new Color(1,1,1,.82f);
                fallingNoteLabels[i].fontSize = power || cue.Technique == NoteTechnique.Lift ? 22 : 12;
                SetText(fallingNoteLabels[i],battleInput ? "반격" : cue.Technique == NoteTechnique.Lift ? "↑↑" : power ? "∧" : soft ? "약" : cue.Technique == NoteTechnique.Roll ? "연타" : "");
            }
            if(mask==0&&count>0)mask=1<<(int)fallingCues[0].Instrument;
            if(PlayerSettings.Get(PlayerSettings.Option.TileRing)<.5f)mask=0;
            ShowNoteRings(mask,count>0?1-Mathf.Clamp01((float)(fallingCues[0].Seconds/horizon)):.7f,false);
            strikeLine.color=battleInput?WarningTint:new Color32(229,246,255,255);
            tileResult.enabled=Time.unscaledTime<tileResultUntil&&PlayerSettings.Get(PlayerSettings.Option.HudJudgment)>=.5f;
            if(fallingTechniqueFeedback!=null) fallingTechniqueFeedback.enabled=Time.unscaledTime<fallingTechniqueUntil&&PlayerSettings.Get(PlayerSettings.Option.HudJudgment)>=.5f;
        }

        private void OnFallingKeyHit(DrumType type,RhythmGrade grade,float now)
        {
            int lane=Array.IndexOf(FallingOrder,type);
            if(lane<0)return;
            if(grade==RhythmGrade.Miss){fallingKeyMissUntil[lane]=now+.4f;fallingKeyHitUntil[lane]=0f;}
            else {fallingKeyHitUntil[lane]=now+.14f;fallingKeyMissUntil[lane]=0f;}
        }

        private void UpdateFallingBeatLines(double horizon,bool battleInput)
        {
            double beatLength=music.BeatLength;
            double visualTime=music.Position-(battleInput?0d:PlayerSettings.Get(PlayerSettings.Option.VisualTiming)/1000d);
            int first=(int)Math.Ceiling((visualTime-music.Song.FirstBeatOffset)/beatLength);
            for(int i=0;i<fallingBeatLines.Length;i++) {
                int beat=first+i;double remaining=music.Song.FirstBeatOffset+beat*beatLength-visualTime;
                bool visible=remaining>=0&&remaining<=horizon;
                fallingBeatLines[i].gameObject.SetActive(visible);
                if(!visible)continue;
                fallingBeatLines[i].anchoredPosition=new Vector2(0,FallingStrikeY+(float)(remaining/horizon)*FallingTravel);
                bool measure=beat%4==0;
                fallingBeatImages[i].color=new Color(.64f,.76f,.86f,measure ? .29f : .10f);
                fallingBeatLines[i].sizeDelta=new Vector2(602,measure?2:1);
            }
        }
    }
}
