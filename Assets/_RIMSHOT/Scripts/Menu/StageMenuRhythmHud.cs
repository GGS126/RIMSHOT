using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private static readonly Color PanelTint = new Color32(8, 21, 36, 224);
        private static readonly Color CyanTint = new Color32(102, 230, 241, 255);
        private static readonly Color FeverTint = new Color32(220, 167, 255, 255);
        private static readonly Color WarningTint = new Color32(255, 170, 102, 255);
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int TintColor = Shader.PropertyToID("_Color");

        private readonly List<(RectTransform panel, Vector3 scale, CanvasGroup opacity)> hudPanels = new();
        private Text playerHealthLabel;
        private Text flowLabel;
        private Text feverLabel;
        private Text comboLabel;
        private Image playerHealthFill;
        private Image flowFill;
        private Image songProgress;
        private FeverMode feverHud;
        private QteFeedback qteHud;
        private RectTransform hudSettingsPanel;
        private Mesh noteRingMesh;
        private MeshRenderer[] noteRings;
        private float[] fillStrikes;
        private MaterialPropertyBlock noteTint;
        private bool hudPaused;
        private bool fillVisible;
        private float fillPulse;
        private int fillStartBonus;
        private float lastHudRefresh;
        private float healthDisplay;
        private float flowDisplay;
        private float scoreDisplay;
        private int seenCombo;
        private float comboTime;
        private float lastScale = -1f;
        private float lastBrightness = -1f;
        private int seenHp = -1;
        private int seenFlow = -1;
        private int seenFever = -2;
        private int seenScore = -1;

        private void CreateRhythmHud()
        {
            DisableLegacyHud<FlowFeedback>();
            DisableLegacyHud<RhythmFeedback>();
            DisableLegacyHud<MusicFeedback>();
            var bossHud = GetComponent<BattleFeedback>();
            if (bossHud != null)
            {
                bossHud.ConfigureRhythmHud();
                RegisterHud((RectTransform)bossHud.transform);
            }
            qteHud = FindFirstObjectByType<QteFeedback>();
            if (qteHud != null)
            {
                qteHud.ConfigureRhythmHud();
                RegisterHud((RectTransform)qteHud.transform, useOpacity: false);
            }

            feverHud = FindFirstObjectByType<FeverMode>();
            var left = CreateHudCard("Player Status", -.99f);
            var right = CreateHudCard("Score and Combo", .99f);
            playerHealthLabel = Label(left, "", 0, 53, 360, 34, 24);
            playerHealthFill = Meter(left, "Player HP", 0f, 29f, 322f, 10f, CyanTint);
            flowLabel = Label(left, "", 0, 5, 360, 34, 24);
            flowFill = Meter(left, "Flow", 0f, -19f, 322f, 10f, CyanTint);
            feverLabel = Label(left, "", 0, -52, 360, 32, 24);

            pointsLabel = Label(right, "", 0, 49, 360, 37, 28);
            comboLabel = Label(right, "", 0, 8, 360, 39, 30);
            chartFeedback = Label(right, "", 0, -33, 360, 30, 24);
            songProgress = Meter(right, "Song Progress", 0f, -58f, 322f, 6f, CyanTint);
            stageCanvases = new List<Canvas>
            {
                left.GetComponent<Canvas>(), right.GetComponent<Canvas>(), GetComponent<Canvas>()
            }.ToArray();
            if (qteHud != null)
            {
                System.Array.Resize(ref stageCanvases, stageCanvases.Length + 1);
                stageCanvases[^1] = qteHud.GetComponent<Canvas>();
            }
        }

        private RectTransform CreateHudCard(string title, float x)
        {
            var card = NewPanel(title, 388, 155, new Vector3(x, 1.53f, 2.48f), 2);
            card.localScale = Vector3.one * .0020f;
            card.rotation = Quaternion.Euler(0f, Mathf.Sign(x) * 18f, 0f);
            RegisterHud(card);
            return card;
        }

        private void RegisterHud(RectTransform panel, bool useOpacity = true)
        {
            if (panel.TryGetComponent<Image>(out var background)) background.color = PanelTint;
            var opacity = useOpacity ? panel.gameObject.AddComponent<CanvasGroup>() : null;
            if (opacity != null) opacity.blocksRaycasts = false;
            hudPanels.Add((panel, panel.localScale, opacity));
        }

        private static void DisableLegacyHud<T>() where T : MonoBehaviour
        {
            var legacy = FindFirstObjectByType<T>();
            if (legacy != null) legacy.gameObject.SetActive(false);
        }

        private static Image Meter(RectTransform parent, string name, float x, float y, float width, float height, Color color)
        {
            var track = Rect(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
            track.raycastTarget = false;
            track.color = new Color32(50, 72, 94, 255);
            var fill = Rect("Fill", track.transform, 0, 0, 0, 0).gameObject.AddComponent<Image>();
            fill.raycastTarget = false;
            fill.color = color;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            return fill;
        }

        private static void Fill(Image fill, float value)
        {
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        }

        private void UpdateStatusCards(float dt, float now)
        {
            var scale = PlayerSettings.Get(PlayerSettings.Option.HudScale);
            var brightness = PlayerSettings.Get(PlayerSettings.Option.HudBrightness);
            if (scale != lastScale || brightness != lastBrightness)
            {
                lastScale = scale;
                lastBrightness = brightness;
                foreach (var entry in hudPanels)
                {
                    entry.panel.localScale = entry.scale * scale;
                    if (entry.opacity != null) entry.opacity.alpha = brightness;
                }
                qteHud?.SetHudOpacity(brightness);
            }

            var hp = battle.PlayerHp / (float)Mathf.Max(1, battle.PlayerMaxHp);
            healthDisplay = Mathf.MoveTowards(healthDisplay, hp, dt * 1.75f);
            Fill(playerHealthFill, healthDisplay);
            var danger = hp <= .3f;
            playerHealthFill.color = playerHealthLabel.color = danger ? WarningTint : CyanTint;
            if (seenHp != battle.PlayerHp)
            {
                seenHp = battle.PlayerHp;
                SetText(playerHealthLabel, $"{(danger ? "! " : "")}내 체력   {seenHp}/{battle.PlayerMaxHp}");
            }
            flowDisplay = Mathf.MoveTowards(flowDisplay, flow.Normalized, dt * 2.3f);
            Fill(flowFill, flowDisplay);
            flowFill.color = Color.Lerp(CyanTint, FeverTint, Mathf.InverseLerp(.70f, 1f, flowDisplay));
            var flowPoints = Mathf.RoundToInt(flow.Current);
            if (seenFlow != flowPoints)
            {
                seenFlow = flowPoints;
                SetText(flowLabel, $"FLOW   {seenFlow}");
            }

            var tenth = feverHud != null && feverHud.IsActive ? Mathf.CeilToInt((float)feverHud.Remaining * 10f) : -1;
            if (seenFever != tenth)
            {
                seenFever = tenth;
                feverLabel.color = FeverTint;
                SetText(feverLabel, tenth >= 0 ? $"◆ FEVER   {tenth / 10f:0.0}초" : "");
            }

            scoreDisplay = Mathf.MoveTowards(scoreDisplay, score.Score, dt * Mathf.Max(450f, (score.Score - scoreDisplay) * 8f));
            var points = Mathf.RoundToInt(scoreDisplay);
            if (seenScore != points)
            {
                seenScore = points;
                SetText(pointsLabel, $"{seenScore:N0}점");
            }
            var comboVisible = PlayerSettings.Get(PlayerSettings.Option.HudCombo) >= .5f;
            comboLabel.enabled = comboVisible;
            if (score.Combo != seenCombo || comboLabel.text.Length == 0)
            {
                seenCombo = score.Combo;
                comboTime = now + .23f;
                SetText(comboLabel, $"{seenCombo} COMBO");
            }
            var pulse = Mathf.Clamp01((comboTime - now) / .23f);
            comboLabel.rectTransform.localScale = Vector3.one * (1f + (seenCombo > 0 ? .15f * pulse : 0f));
            comboLabel.color = seenCombo >= 12 ? FeverTint :
                seenCombo == 0 && pulse > 0 ? Color.Lerp(Color.white, WarningTint, pulse) : Color.white;
            Fill(songProgress, music.Duration > 0d ? (float)(music.Position / music.Duration) : 0f);
        }

        private void SetHudPaused(bool value)
        {
            if (hudPaused == value) return;
            hudPaused = value;
            foreach (var canvas in stageCanvases)
                if (canvas != null) canvas.enabled = !value;
            if (value) scoreHud.GetComponent<Canvas>().enabled = false;
        }

        private void ResetRhythmHud()
        {
            SetChartGuides(0, 0f);
            ShowNoteRings(0, 0f, false);
            SetText(chartFeedback, "");
            SetText(comboLabel, "");
            if (fillStrikes != null) System.Array.Clear(fillStrikes, 0, fillStrikes.Length);
            seenHp = seenScore = seenFlow = -1;
            seenFever = -2;
            seenCombo = 0;
            comboTime = scoreDisplay = fillPulse = 0f;
            fillVisible = false;
            fillStartBonus = 0;
            healthDisplay = battle.PlayerHp / (float)Mathf.Max(1, battle.PlayerMaxHp);
            flowDisplay = flow.Normalized;
            nextHudRefresh = 0f;
        }

        private void CreateNoteRings()
        {
            const int segments = 40;
            var vertices = new Vector3[segments * 2];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[segments * 6];
            for (var i = 0; i < segments; i++)
            {
                var angle = i * Mathf.PI * 2f / segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var outer = i * 2;
                var next = (outer + 2) % vertices.Length;
                vertices[outer] = direction;
                vertices[outer + 1] = direction * .93f;
                normals[outer] = normals[outer + 1] = Vector3.up;
                var t = i * 6;
                triangles[t] = outer;
                triangles[t + 1] = outer + 1;
                triangles[t + 2] = next;
                triangles[t + 3] = outer + 1;
                triangles[t + 4] = next + 1;
                triangles[t + 5] = next;
            }
            noteRingMesh = new Mesh { name = "HUD Approach Ring", vertices = vertices, normals = normals, triangles = triangles };
            noteRingMesh.UploadMeshData(true);
            noteRings = new MeshRenderer[chartPads.Length];
            fillStrikes = new float[chartPads.Length];
            noteTint = new MaterialPropertyBlock();
            for (var i = 0; i < chartPads.Length; i++)
            {
                var pad = chartPads[i];
                pad.Hit += OnHudStrike;
                var impact = pad.GetComponent<DrumImpact>();
                if (impact == null || impact.MarkerMaterial == null) continue;
                var ring = new GameObject("Note Approach", typeof(MeshFilter), typeof(MeshRenderer));
                ring.transform.SetParent(pad.transform, false);
                ring.GetComponent<MeshFilter>().sharedMesh = noteRingMesh;
                var renderer = ring.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = impact.MarkerMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
                noteRings[i] = renderer;
            }
        }

        private void ShowNoteRings(int instruments, float approach, bool strike, bool fill = false)
        {
            if (noteRings == null) return;
            for (var i = 0; i < noteRings.Length; i++)
            {
                var ring = noteRings[i];
                if (ring == null) continue;
                var pad = chartPads[i];
                var guided = (instruments & (1 << (int)pad.Instrument)) != 0;
                var fillResponse = fill ? Mathf.Max(0f, (fillStrikes[i] - Time.unscaledTime) * 6f) : 0f;
                ring.enabled = guided || fillResponse > 0f;
                if (!ring.enabled) continue;
                var radius = pad.SurfaceRadius * (guided ? Mathf.Lerp(1.34f, .95f, approach) : 1.03f + (1f - fillResponse) * .28f);
                ring.transform.localScale = new Vector3(radius, 1f, radius);
                ring.transform.localPosition = Vector3.up * (guided ? Mathf.Lerp(.085f, .029f, approach) : .042f);
                var color = guided ? Color.Lerp(DrumPresentation.ColorFor(pad.Instrument), Color.white, strike ? .72f : .15f) :
                    Color.Lerp(PanelTint, FeverTint, fillResponse);
                noteTint.SetColor(BaseColor, color);
                noteTint.SetColor(TintColor, color);
                ring.SetPropertyBlock(noteTint);
            }
        }

        private void OnHudStrike(DrumHit hit)
        {
            if (!fillVisible || paused || battle.IsFinished) return;
            fillPulse = Mathf.Max(fillPulse, hit.Strength);
            var index = System.Array.IndexOf(chartPads, hit.Pad);
            if (index >= 0)
                fillStrikes[index] = Time.unscaledTime + .16f * hit.Strength * PlayerSettings.Get(PlayerSettings.Option.Impact);
        }

        private void DisposeRhythmHud()
        {
            if (chartPads != null)
                foreach (var pad in chartPads)
                    if (pad != null) pad.Hit -= OnHudStrike;
            if (noteRingMesh != null) Destroy(noteRingMesh);
        }

        private void OpenHudSettings()
        {
            if (hudSettingsPanel == null) CreateHudSettings();
            settingsPanel.gameObject.SetActive(false);
            hudSettingsPanel.gameObject.SetActive(true);
        }

        private void CloseHudSettings()
        {
            hudSettingsPanel.gameObject.SetActive(false);
            settingsPanel.gameObject.SetActive(true);
        }

        private void CreateHudSettings()
        {
            hudSettingsPanel = NewPanel("HUD Settings", 700, 445, new Vector3(0, 1.55f, 2.1f), 4);
            Label(hudSettingsPanel, "HUD 설정", 0, 174, 625, 50, 40);
            var names = new[] { "크기", "밝기", "판정 텍스트", "콤보", "타격 VFX" };
            var options = new[] { PlayerSettings.Option.HudScale, PlayerSettings.Option.HudBrightness,
                PlayerSettings.Option.HudJudgment, PlayerSettings.Option.HudCombo, PlayerSettings.Option.Impact };
            var values = new Text[names.Length];
            void Refresh()
            {
                for (var i = 0; i < options.Length; i++)
                {
                    var value = PlayerSettings.Get(options[i]);
                    values[i].text = i is 2 or 3 ? (value > 0 ? "켜짐" : "꺼짐") : value.ToString("P0");
                }
            }
            for (var i = 0; i < options.Length; i++)
            {
                var option = options[i];
                var toggle = i is 2 or 3;
                var y = 113 - i * 51;
                Label(hudSettingsPanel, names[i], -164, y, 230, 44, 27).alignment = TextAnchor.MiddleLeft;
                values[i] = Label(hudSettingsPanel, "", 108, y, 118, 44, 25);
                if (toggle)
                {
                    MakeButton(hudSettingsPanel, "변경", 235, y, 110, () =>
                    {
                        PlayerSettings.Set(option, 1f - PlayerSettings.Get(option));
                        Refresh();
                    }, 43);
                }
                else
                {
                    void Step(float delta)
                    {
                        PlayerSettings.Set(option, PlayerSettings.Get(option) + delta);
                        Refresh();
                    }
                    MakeButton(hudSettingsPanel, "−", 19, y, 56, () => Step(-.1f), 43);
                    MakeButton(hudSettingsPanel, "+", 198, y, 56, () => Step(.1f), 43);
                }
            }

            MakeButton(hudSettingsPanel, "뒤로", -150, -162, 250, CloseHudSettings);
            MakeButton(hudSettingsPanel, "HUD 기본값", 150, -162, 250, () =>
            {
                foreach (var option in options)
                    if (option != PlayerSettings.Option.Impact) PlayerSettings.Set(option, 1f);
                Refresh();
            });
            Refresh();
        }
    }
}
