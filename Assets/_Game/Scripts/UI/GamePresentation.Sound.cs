using UnityEngine;
using static AbyssHunter.UI.PresentationTheme;

namespace AbyssHunter.UI
{
    public sealed partial class GamePresentation
    {
        internal const string MasterVolumeKey = "AbyssHunter.Audio.MasterVolumeStep";
        private const int VolumeSteps = 10;

        internal static void RestoreMasterVolume()
        {
            int step = Mathf.Clamp(PlayerPrefs.GetInt(MasterVolumeKey, VolumeSteps), 0, VolumeSteps);
            AudioListener.volume = (float)step / VolumeSteps;
        }

        private void ShowSoundSettings()
        {
            if (State != ScreenState.Menu && State != ScreenState.Paused) return;
            ClearModal();
            State = ScreenState.SoundSettings;
            modal = Overlay("声音设置", "调整音乐、环境声与战斗音效的总音量。");
            Label(modal, "Master volume", "主音量", 370, 398, 420, 54, 30, White);
            var value = Label(modal, "Volume value", "", 890, 398, 340, 54, 30, Gold, TextAnchor.MiddleRight);
            Box(modal, "Volume track", 370, 469, 860, 10, Muted);
            var fill = Box(modal, "Volume fill", 370, 469, 860, 10, Cyan).rectTransform;
            int step = Mathf.RoundToInt(AudioListener.volume * VolumeSteps);
            UnityEngine.UI.Button down = null, up = null;
            down = Button(modal, "Volume down", "降低音量", 370, 516, 420, () => Change(-1));
            up = Button(modal, "Volume up", "提高音量", 810, 516, 420, () => Change(1));
            Button(modal, "Close", hud != null ? "返回暂停菜单" : "返回主菜单", 370, 653, 420, ReturnFromOptions, true);
            Refresh();

            void Change(int delta)
            {
                step = Mathf.Clamp(step + delta, 0, VolumeSteps);
                AudioListener.volume = (float)step / VolumeSteps;
                PlayerPrefs.SetInt(MasterVolumeKey, step);
                PlayerPrefs.Save();
                Refresh();
            }

            void Refresh()
            {
                value.text = step == 0 ? "静音" : $"{step * 100 / VolumeSteps}%";
                fill.sizeDelta = new Vector2(860f * step / VolumeSteps, 10);
                down.interactable = step > 0;
                up.interactable = step < VolumeSteps;
            }
        }
    }
}
