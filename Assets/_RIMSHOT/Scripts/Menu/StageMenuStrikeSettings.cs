using UnityEngine;

namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private RectTransform strikeSettingsPanel;

        private void OpenStrikeSettings()
        {
            if (strikeSettingsPanel == null) CreateStrikeSettings();
            settingsPanel.gameObject.SetActive(false);
            strikeSettingsPanel.gameObject.SetActive(true);
        }

        private void CloseStrikeSettings()
        {
            strikeSettingsPanel.gameObject.SetActive(false);
            settingsPanel.gameObject.SetActive(true);
        }

        private void CreateStrikeSettings()
        {
            strikeSettingsPanel = NewPanel("Strike Settings", 710, 350, new Vector3(0, 1.55f, 2.1f), 4);
            Label(strikeSettingsPanel, "타격 설정", 0, 129, 650, 50, 39);
            var labels = new[] { "강도 감도", "최소 타격 속도", "소리 강약 차이" };
            var options = new[] { PlayerSettings.Option.StrikeSensitivity, PlayerSettings.Option.StrikeThreshold,
                PlayerSettings.Option.StrikeDynamics };
            for (var i = 0; i < labels.Length; i++)
            {
                var option = options[i];
                var y = 62 - i * 55;
                Label(strikeSettingsPanel, labels[i], -161, y, 260, 44, 27).alignment = TextAnchor.MiddleLeft;
                var value = Label(strikeSettingsPanel, "", 110, y, 130, 44, 25);
                void Refresh() => value.text = PlayerSettings.Get(option).ToString("P0");
                void Step(float delta)
                {
                    PlayerSettings.Set(option, PlayerSettings.Get(option) + delta);
                    Refresh();
                }
                MakeButton(strikeSettingsPanel, "−", 18, y, 62, () => Step(-.1f), 44);
                MakeButton(strikeSettingsPanel, "+", 229, y, 62, () => Step(.1f), 44);
                Refresh();
            }
            MakeButton(strikeSettingsPanel, "뒤로", 0, -127, 290, CloseStrikeSettings);
        }
    }
}
