using System;
using UnityEngine;

namespace Rimshot
{
    public sealed class StadiumShow : MonoBehaviour
    {
        [Serializable]
        private struct ArenaLook
        {
            public SongData Song;
            public Color Accent;
            public Color Peak;
            public Color Warning;
            [Range(0, 1)] public float BeatGain;
            [Range(0, 1)] public float CrowdGain;
        }

        [SerializeField] private MusicManager music;
        [SerializeField] private BossBattle battle;
        [SerializeField] private QteSequence qte;
        [SerializeField] private FeverMode fever;
        [SerializeField] private CrowdHype hype;
        [SerializeField] private Renderer audience;
        [SerializeField] private Renderer stageTrim;
        [SerializeField] private Renderer arenaTrim;
        [SerializeField] private Renderer led;
        [SerializeField] private DrumPad[] pads;
        [SerializeField] private ArenaLook[] looks;
        [SerializeField, Range(0, 1)] private float intensity = 0.65f;

        private static readonly int StageTint = Shader.PropertyToID("_StageTint");
        private static readonly int SongBeat = Shader.PropertyToID("_SongBeat");
        private static readonly int Motion = Shader.PropertyToID("_Motion");
        private static readonly int Energy = Shader.PropertyToID("_Energy");
        private static readonly int Accent = Shader.PropertyToID("_Accent");
        private static readonly int Mode = Shader.PropertyToID("_Mode");
        private static readonly int Gain = Shader.PropertyToID("_Gain");
        private static readonly Color Ice = new(.20f, .72f, 1f);
        private static readonly Color Gold = new(1f, .69f, .26f);
        private static readonly Color Mint = new(.24f, 1f, .73f);
        private static readonly Color Failure = new(.44f, .36f, .67f);

        private MaterialPropertyBlock properties;
        private StageScore score;
        private int comboMilestone;
        private double celebrateUntil = double.NegativeInfinity;
        private double nextComboCheer;
        private double nextScheduledCheer;
        [SerializeField, Min(8f)] private float audienceCheerInterval = 12f;
        private float celebration;
        private static readonly int Celebration = Shader.PropertyToID("_Celebration");
        private ArenaLook look;
        private SongData activeSong;
        private double resultPosition;
        private double endDsp;
        private double leftDsp;
        private double rightDsp;
        private float hitEnergy;
        private float feverBlend;
        private bool success;
        private BattlePhase lastPhase;

        private void OnEnable()
        {
            properties ??= new MaterialPropertyBlock();
            score = FindFirstObjectByType<StageScore>();
            if (score != null) score.NotePerformed += OnScoredNote;
            hype.Cue += OnCrowdCue;
            qte.Result += OnResult;
            battle.Changed += OnBattleChanged;
            battle.Restarted += OnRestart;
            if (pads != null)
                foreach (var pad in pads)
                    if (pad != null) pad.Hit += OnHit;
            OnRestart();
        }

        private void OnDisable()
        {
            if (score != null) score.NotePerformed -= OnScoredNote;
            hype.Cue -= OnCrowdCue;
            qte.Result -= OnResult;
            battle.Changed -= OnBattleChanged;
            battle.Restarted -= OnRestart;
            if (pads != null)
                foreach (var pad in pads)
                    if (pad != null) pad.Hit -= OnHit;
        }

        private void OnRestart()
        {
            comboMilestone = 0; celebration = 0f; nextComboCheer = 0d;nextScheduledCheer=8d;
            celebrateUntil = double.NegativeInfinity;
            resultPosition = leftDsp = rightDsp = double.NegativeInfinity;
            hitEnergy = feverBlend = 0f;
            lastPhase = battle.Phase;
            SelectLook();
        }

        private void OnScoredNote(DrumHit hit, NoteTechnique technique, bool succeeded)
        {
            if (score == null || music.State != MusicState.Playing || StageMenuPanels.PerformancePaused) return;
            var milestone = score.Combo / 16;
            // A recovered combo may celebrate again, but never on every note or duplicate callback.
            if (score.Combo < 16) comboMilestone = 0;
            if (milestone <= comboMilestone) return;
            comboMilestone = milestone;
            if (music.Position < nextComboCheer) return;
            nextComboCheer = music.Position + 8d;
            hype.CelebrateCombo();
        }

        private void OnCrowdCue(CrowdCue cue)
        {
            if (music.State != MusicState.Playing || StageMenuPanels.PerformancePaused) return;
            if (cue is CrowdCue.Cheer or CrowdCue.Fever or CrowdCue.Victory or CrowdCue.Finale)
                celebrateUntil = music.Position + (cue == CrowdCue.Cheer ? 2.5d : 3.5d);
        }

        private void SelectLook()
        {
            activeSong = music.Song;
            look = new ArenaLook { Accent = Ice, Peak = new Color(.65f, .35f, 1f),
                Warning = new Color(1f, .42f, .16f), BeatGain = .65f, CrowdGain = .75f };
            if (looks == null) return;
            foreach (var candidate in looks)
                if (candidate.Song == activeSong)
                {
                    look = candidate;
                    break;
                }
        }

        private void OnBattleChanged()
        {
            if (lastPhase != battle.Phase && battle.IsFinished)
                endDsp = AudioSettings.dspTime;
            lastPhase = battle.Phase;
        }

        private void OnResult(bool won)
        {
            resultPosition = music.Position;
            success = won;
        }

        public void AccentPerformance(float amount) => hitEnergy = Mathf.Max(hitEnergy, Mathf.Clamp01(amount));

        private void OnHit(DrumHit hit)
        {
            if (battle.IsFinished || StageMenuPanels.PerformancePaused) return;
            var strength = hit.Strength;
            var cymbal = hit.Instrument is DrumType.Crash or DrumType.LeftCrash;
            var amount = .055f + strength * (cymbal ? .39f : .22f);
            var time = hit.DspTime;
            if (hit.Hand == DrumHand.Left)
            {
                if (Math.Abs(time - rightDsp) <= .055d) amount += .16f;
                leftDsp = time;
            }
            else if (hit.Hand == DrumHand.Right)
            {
                if (Math.Abs(time - leftDsp) <= .055d) amount += .16f;
                rightDsp = time;
            }
            hitEnergy = Mathf.Clamp01(hitEnergy + amount);
        }

        private void LateUpdate()
        {
            if (activeSong != music.Song) SelectLook();
            var playing = music.State == MusicState.Playing;
            var position = music.Position;
            if(playing && !StageMenuPanels.PerformancePaused && position >= nextScheduledCheer){
                nextScheduledCheer=position+Mathf.Max(8f,audienceCheerInterval);
                hype.CheerOnSchedule();
            }
            var beat = activeSong == null || music.State == MusicState.Idle ? 0f :
                (float)((position - activeSong.FirstBeatOffset) / music.BeatLength);
            var pulse = .5f + .5f * Mathf.Cos(beat * Mathf.PI * 2f);
            var backbeat = .5f + .5f * Mathf.Cos((beat - 1f) * Mathf.PI);
            var tail = battle.IsFinished ? Mathf.Clamp01((float)(AudioSettings.dspTime - endDsp) / 2.5f) : 0f;
            var finale = music.Duration > 0d ? Mathf.SmoothStep(0f, 1f,
                Mathf.Clamp01(1f - (float)(music.Duration - position) / 14f)) : 0f;
            var build = 0f;
            var fill = false;
            if (activeSong != null && playing)
            {
                for (var i = 0; i < activeSong.Timeline.Count; i++)
                    if (activeSong.Timeline[i].Type == SongEventType.FeverStart)
                    {
                        var distance = activeSong.Timeline[i].Seconds(activeSong.Bpm, activeSong.FirstBeatOffset) - position;
                        if (distance >= 0d)
                            build = Mathf.Max(build, Mathf.Clamp01(1f - (float)(distance / (music.BeatLength * 8d))));
                    }
                for (var i = 0; i < activeSong.PerformanceSections.Count; i++)
                {
                    var section = activeSong.PerformanceSections[i];
                    if (section.Mode == PerformanceMode.Fill && beat >= section.StartBeat && beat < section.EndBeat)
                    {
                        fill = true;
                        break;
                    }
                }
            }
            var paused = music.State == MusicState.Paused || StageMenuPanels.PerformancePaused;
            if (!paused)
            {
                feverBlend = Mathf.MoveTowards(feverBlend, fever.IsActive ? 1f : 0f, Time.deltaTime * 2.7f);
                hitEnergy = Mathf.MoveTowards(hitEnergy, 0f, Time.deltaTime * 2.4f);
                var target = playing ? Mathf.Max(feverBlend * .85f, Mathf.Clamp01((float)(celebrateUntil - position) / .65f)) : 0f;
                celebration = Mathf.MoveTowards(celebration, target, Time.deltaTime * (target > celebration ? 2f : 1.2f));
            }
            var variety = Mathf.Clamp01((float)(hype.PerformanceAccentUntil - position) / .65f);
            var hitAccent = Mathf.Max(hitEnergy, .35f * variety) * (battle.IsFinished ? 1f - tail : 1f);
            var motion = Mathf.Clamp01(hype.Energy * look.CrowdGain + (fill ? .18f : 0f) + .19f * hitAccent);
            var energy = Mathf.Max(.19f * motion, Mathf.Max(feverBlend, Mathf.Max(build * .8f, finale * .85f)));
            var warning = battle.Phase is BattlePhase.Prepare or BattlePhase.Qte;
            var attack = battle.Boss == BossState.Attack && !battle.IsFinished;
            var lowHealth = battle.BossHp <= battle.BossMaxHp * .30f;
            var tint = Color.Lerp(look.Accent, look.Peak, energy);
            if (lowHealth) tint = Color.Lerp(tint, look.Warning, .22f);
            if (warning || attack) tint = look.Warning;
            var reaction = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - (float)(position - resultPosition) / .85f));
            if (!warning && !battle.IsFinished)
            {
                tint = Color.Lerp(tint, success ? Mint : Failure, reaction * .82f);
                motion = Mathf.Clamp01(motion + (success ? .2f : -.12f) * reaction);
            }
            if (battle.IsFinished)
            {
                var celebrate = battle.Phase is BattlePhase.Victory or BattlePhase.SongEnded;
                tint = Color.Lerp(celebrate ? Gold : Failure, look.Accent, tail);
                motion = Mathf.Lerp(celebrate ? 1f : .28f, .06f, tail);
                energy = 1f - tail;
                beat += tail * 4f;
            }

            var effects = intensity * PlayerSettings.Get(PlayerSettings.Option.Stage);
            var beatLight = playing ? look.BeatGain * (.12f * pulse + .055f * backbeat) : 0f;
            // Keep the kit's foreground reference visible while the arena changes state.
            var foreground = Color.Lerp(Ice * .56f, look.Accent * .68f, effects);
            foreground += look.Peak * (.22f * feverBlend * effects);
            foreground += look.Accent * ((beatLight * .5f + .10f * hitAccent) * effects);
            if (warning || attack) foreground = Color.Lerp(foreground, Ice * .58f, effects * .65f);
            properties.SetColor(StageTint, foreground);
            if (stageTrim != null) stageTrim.SetPropertyBlock(properties);

            var backdrop = warning || attack ? .48f :
                .48f + beatLight + .25f * feverBlend + .13f * energy + .12f * hitAccent;
            properties.SetColor(StageTint, Color.Lerp(Ice * .42f, tint * backdrop, effects));
            if (arenaTrim != null) arenaTrim.SetPropertyBlock(properties);

            properties.SetColor(StageTint, Color.Lerp(new Color(.44f, .50f, .63f), tint * .60f, effects * .6f));
            properties.SetFloat(SongBeat, beat);
            // Quiet spectators at rest; stronger arms/jumps only on earned or authored highlights.
            properties.SetFloat(Motion, Mathf.Lerp(.03f, Mathf.Min(motion, .38f), effects));
            properties.SetFloat(Celebration, celebration * Mathf.Clamp01(PlayerSettings.Get(PlayerSettings.Option.Stage)));
            audience.SetPropertyBlock(properties);

            if (led != null)
            {
                properties.SetColor(StageTint, tint);
                properties.SetFloat(Energy, energy);
                properties.SetFloat(Accent, hitAccent);
                properties.SetFloat(Mode, warning || attack ? 1f : feverBlend * .75f);
                properties.SetFloat(Gain, effects * (warning || attack ? .62f : Mathf.Lerp(.76f, .96f, feverBlend)));
                led.SetPropertyBlock(properties);
            }
            properties.Clear();
        }
    }
}
