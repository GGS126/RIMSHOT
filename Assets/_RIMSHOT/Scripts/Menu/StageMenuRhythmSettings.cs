using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private RectTransform rhythmSettingsPanel;
        private readonly List<Action> rhythmSettingsRefresh = new();

        private void OpenRhythmSettings()
        {
            if (rhythmSettingsPanel == null) CreateRhythmSettings();
            foreach (var refresh in rhythmSettingsRefresh) refresh();
            settingsPanel.gameObject.SetActive(false);
            rhythmSettingsPanel.gameObject.SetActive(true);
        }

        private void CloseRhythmSettings()
        {
            rhythmSettingsPanel.gameObject.SetActive(false);
            foreach (var refresh in settingsRefresh) refresh();
            settingsPanel.gameObject.SetActive(true);
        }

        private void CreateRhythmSettings()
        {
            rhythmSettingsPanel = NewPanel("Rhythm Settings", 810, 500, new Vector3(0, 1.55f, 2.1f), 4);
            Label(rhythmSettingsPanel, "리듬 설정", 0, 202, 740, 52, 40);
            var options = new[] { PlayerSettings.Option.NoteSpeed, PlayerSettings.Option.VisualTiming, PlayerSettings.Option.Timing };
            var labels = new[] { "타일 속도", "표시 타이밍", "입력 판정 보정" };
            for (int i = 0; i < options.Length; i++)
            {
                var option = options[i]; float y = 125 - i * 60;
                Label(rhythmSettingsPanel, labels[i], -200, y, 330, 44, 27).alignment = TextAnchor.MiddleLeft;
                var value = Label(rhythmSettingsPanel, "", 142, y, 140, 44, 26);
                void Refresh() => value.text = option == PlayerSettings.Option.NoteSpeed
                    ? $"{PlayerSettings.Get(option):0.0}x" : $"{PlayerSettings.Get(option):+0;-0;0} ms";
                void Step(float sign)
                {
                    PlayerSettings.Set(option, PlayerSettings.Get(option) + sign * (option == PlayerSettings.Option.NoteSpeed ? .1f : 5f));
                    Refresh();
                }
                MakeButton(rhythmSettingsPanel, "−", 34, y, 62, () => Step(-1), 44);
                MakeButton(rhythmSettingsPanel, "+", 255, y, 62, () => Step(1), 44);
                rhythmSettingsRefresh.Add(Refresh);
            }
            Label(rhythmSettingsPanel, "속도는 중앙의 일반 낙하 타일에 적용합니다", 0, -55, 740, 30, 22);
            Label(rhythmSettingsPanel, "표시 +: 타일이 늦게 도착 / 입력 +: 늦은 타격 보정", 0, -92, 750, 32, 23);
            Label(rhythmSettingsPanel, "음악 속도·BPM·판정 허용 범위는 유지됩니다", 0, -128, 740, 30, 23);
            MakeButton(rhythmSettingsPanel, "뒤로", -160, -198, 260, CloseRhythmSettings);
            MakeButton(rhythmSettingsPanel, "기본값", 160, -198, 260, () =>
            {
                PlayerSettings.Set(PlayerSettings.Option.NoteSpeed, 1f);
                PlayerSettings.Set(PlayerSettings.Option.VisualTiming, 0f);
                PlayerSettings.Set(PlayerSettings.Option.Timing, 0f);
                foreach (var refresh in rhythmSettingsRefresh) refresh();
            });
        }
    }
}
