using UnityEngine;

namespace Rimshot
{
    public sealed class StadiumShow : MonoBehaviour
    {
        [SerializeField] private MusicManager music;
        [SerializeField] private BossBattle battle;
        [SerializeField] private QteSequence qte;
        [SerializeField] private FeverMode fever;
        [SerializeField] private CrowdHype hype;
        [SerializeField] private Renderer audience;
        [SerializeField] private Renderer stageTrim;
        [SerializeField, Range(0, 1)] private float intensity = 0.65f;

        private static readonly int StageTint = Shader.PropertyToID("_StageTint");
        private static readonly int SongBeat = Shader.PropertyToID("_SongBeat");
        private static readonly int Motion = Shader.PropertyToID("_Motion");
        private static readonly Color Idle = new(0.32f, 0.48f, 0.76f);
        private static readonly Color Alert = new(0.82f, 0.37f, 0.15f);
        private static readonly Color Counter = new(0.28f, 0.86f, 0.62f);
        private static readonly Color Failure = new(0.26f, 0.25f, 0.43f);
        private static readonly Color Fever = new(0.66f, 0.38f, 0.91f);
        private static readonly Color Victory = new(0.91f, 0.72f, 0.34f);

        private MaterialPropertyBlock properties;
        private double resultPosition = double.NegativeInfinity;
        private double victoryDsp;
        private bool success;
        private BattlePhase lastPhase;

        private void OnEnable()
        {
            properties ??= new MaterialPropertyBlock();
            qte.Result += OnResult;
            battle.Changed += OnBattleChanged;
            battle.Restarted += OnRestart;
            OnRestart();
        }

        private void OnDisable()
        {
            qte.Result -= OnResult;
            battle.Changed -= OnBattleChanged;
            battle.Restarted -= OnRestart;
        }

        private void OnRestart()
        {
            resultPosition = double.NegativeInfinity;
            lastPhase = battle.Phase;
        }

        private void OnBattleChanged()
        {
            if (battle.Phase == BattlePhase.Victory && lastPhase != BattlePhase.Victory)
                victoryDsp = AudioSettings.dspTime;
            lastPhase = battle.Phase;
        }

        private void OnResult(bool won)
        {
            resultPosition = music.Position;
            success = won;
        }

        private void LateUpdate()
        {
            var beat = music.Song == null || music.State == MusicState.Idle ? 0f :
                (float)((music.Position - music.Song.FirstBeatOffset) / music.BeatLength);
            var pulse = 0.5f + 0.5f * Mathf.Cos(beat * Mathf.PI);
            var victory = battle.Phase == BattlePhase.Victory;
            var terminal = battle.IsFinished;
            var anticipation = battle.Phase == BattlePhase.Prepare || battle.Phase == BattlePhase.Qte;
            var motion = terminal ? 0.07f : hype.Energy;
            if (victory)
            {
                // A short visual tail plays after the track stops, using the same DSP clock.
                var tail = Mathf.Clamp((float)(AudioSettings.dspTime - victoryDsp), 0f, 2.5f);
                beat += tail * 2f;
                motion = Mathf.Lerp(1f, 0.07f, Mathf.SmoothStep(0f, 1f, tail / 2.5f));
            }

            var baseTint = victory ? Victory : terminal ? Idle : anticipation ? Alert : fever.IsActive ? Fever : Idle;
            var resultWeight = !terminal && !anticipation
                ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - (float)(music.Position - resultPosition) / 0.9f))
                : 0f;
            var effects = intensity * PlayerSettings.Get(PlayerSettings.Option.Stage);
            var tint = Color.Lerp(baseTint, success ? Counter : Failure, resultWeight);
            var brightness = terminal ? 0.90f : Mathf.Lerp(0.82f, 0.98f, pulse);
            if (!terminal && !anticipation)
            {
                var accent = Mathf.Clamp01((float)((hype.PerformanceAccentUntil - music.Position) / 0.65d));
                tint = Color.Lerp(tint, Victory, accent * 0.18f);
            }
            properties.SetColor(StageTint, Color.Lerp(Idle, tint * brightness, effects));
            stageTrim.SetPropertyBlock(properties);

            properties.Clear();
            properties.SetFloat(SongBeat, beat);
            properties.SetFloat(Motion, Mathf.Lerp(0.06f, motion, effects));
            audience.SetPropertyBlock(properties);
            properties.Clear();
        }
    }
}
