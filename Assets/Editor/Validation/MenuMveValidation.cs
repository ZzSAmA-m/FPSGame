using System;
using Audio;
using Core.Event;
using Core.Game;
using Mirror;
using TMPro;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ZUI;

namespace FPSGame.Editor.Validation
{
    /// <summary>通过菜单预制体的控件回调验证 View 和 Model 之间的事件及窗口生命周期。</summary>
    public static class MenuMveValidation
    {
        [CliCommand("menu_mve_validate", "Validate real menu controls, state snapshots and visible listeners",
            Tags = new[] { "fpsgame/validation" })]
        public static string Run()
        {
            Require(GameManager.Instance != null && GameManager.Instance.Phase == GamePhase.Menu &&
                    !NetworkClient.active && !NetworkServer.active && GameModule.UI.TopPopup == null,
                "请在离线主菜单且没有打开弹窗时运行。");

            try
            {
                ValidateConnection();
                ValidateAudio();
            }
            finally
            {
                GameModule.UI.Hide<StartGameUI>();
                GameModule.UI.Hide<SettingsUI>();
            }
            return "PASS：窗口导航、非法端口、编辑清错、表单恢复、音效混音、音乐占位、隐藏退订和重开快照。";
        }

        private static void ValidateConnection()
        {
            var panel = OpenConnection();
            var address = Field<TMP_InputField>(panel, "input_ip");
            var port = Field<TMP_InputField>(panel, "input_port");
            var connect = Field<Button>(panel, "btn_connect");
            var status = Field<TMP_Text>(panel, "txt_status");
            string originalAddress = address.text;
            string originalPort = port.text;
            try
            {
                int changed = EventId("ConnectionStateChanged");
                Require(EventCenter.GetListenerCount(changed) == 1, "连接面板打开后应绑定一次状态监听。");
                address.text = "127.0.0.1";
                port.text = "65536";
                Click(connect);
                Require(status.text.Contains("65535") && connect.IsInteractable() && !NetworkClient.active,
                    "非法端口应提示有效范围，并允许继续编辑。");

                port.text = "17777";
                Require(status.text.Length == 0, "修改地址或端口后应清除旧错误。");
                Click(Field<Button>(panel, "btn_close"));
                Require(GameModule.UI.TopPopup == null && EventCenter.GetListenerCount(changed) == 0,
                    "关闭连接面板应同步退出弹窗栈及状态监听。");
                panel = OpenConnection();
                Require(Field<TMP_InputField>(panel, "input_port").text == "17777" &&
                        EventCenter.GetListenerCount(changed) == 1, "重开连接面板应读回草稿，且只绑定一次监听。");
            }
            finally
            {
                address.text = originalAddress;
                port.text = originalPort;
                GameModule.UI.Hide<StartGameUI>();
            }
        }

        private static void ValidateAudio()
        {
            var audio = AudioManager.Instance;
            var mixer = audio.MixerManager;
            string sfxParameter = AudioMixerManager.VolumeParameter(nameof(MixerVolumeGroup.SFX));
            Require(audio.MainMixer.GetFloat(sfxParameter, out float originalSfxDb), "缺少音效混音器参数。");
            Require(mixer.TryGetVol(MixerVolumeGroup.Music, out float originalMusic), "缺少音乐混音器参数。");
            var panel = OpenPanel<SettingsUI>("btn_settings");
            var sfx = Field<Slider>(panel, "slider_sfx");
            var music = Field<Slider>(panel, "slider_music");
            float originalPlaceholder = music.value;
            try
            {
                int changed = EventId("AudioStateChanged");
                Require(EventCenter.GetListenerCount(changed) == 1, "设置面板打开后应绑定一次状态监听。");
                float targetSfx = SameVolume(sfx.value, 0.25f) ? 0.5f : 0.25f;
                float targetMusic = SameVolume(originalPlaceholder, 0.75f) ? 0.5f : 0.75f;
                sfx.value = targetSfx;
                music.value = targetMusic;
                Require(mixer.TryGetVol(MixerVolumeGroup.SFX, out float volume) && SameVolume(volume, targetSfx),
                    "音效滑条应实际改变 SFX 混音器参数。");
                Require(mixer.TryGetVol(MixerVolumeGroup.Music, out volume) && SameVolume(volume, originalMusic) &&
                        Field<TMP_Text>(panel, "txt_music").text == $"{Mathf.RoundToInt(targetMusic * 100)}%",
                    "音乐占位滑条应显示数值，音乐混音器参数应保持原值。");

                Click(Field<Button>(panel, "btn_close"));
                Require(GameModule.UI.TopPopup == null && EventCenter.GetListenerCount(changed) == 0,
                    "关闭设置窗口应同步退出弹窗栈及状态监听。");
                Require(mixer.SetVol(MixerVolumeGroup.SFX, 0.6f), "无法设置外部音效音量以验证快照。");
                panel = OpenPanel<SettingsUI>("btn_settings");
                Require(SameVolume(Field<Slider>(panel, "slider_sfx").value, 0.6f) &&
                        SameVolume(Field<Slider>(panel, "slider_music").value, targetMusic) &&
                        EventCenter.GetListenerCount(changed) == 1,
                    "重开应该读到外部更新的音效值和 Model 保存的音乐值。");
            }
            finally
            {
                music.value = originalPlaceholder;
                audio.MainMixer.SetFloat(sfxParameter, originalSfxDb);
            }
        }

        private static StartGameUI OpenConnection() =>
            GameModule.UI.TopPopup is StartGameUI panel ? panel : OpenPanel<StartGameUI>("btn_start");

        private static T OpenPanel<T>(string button) where T : UINode
        {
            Require(GameModule.UI.TryGet<MainMenuUI>(out var menu) && menu.IsVisibleInHierarchy, "主菜单未打开。");
            Click(Field<Button>(menu, button));
            Require(GameModule.UI.TryGet<T>(out var panel) && GameModule.UI.TopPopup == panel, "菜单按钮未打开对应弹窗。");
            return panel;
        }

        private static T Field<T>(UINode node, string name) where T : UnityEngine.Object
        {
            using var component = new SerializedObject(node);
            var value = component.FindProperty(name)?.objectReferenceValue as T;
            return value != null ? value : throw new InvalidOperationException($"缺少控件 {node.name}.{name}。");
        }

        private static void Click(Button button)
        {
            Require(button.IsActive() && button.IsInteractable(), $"按钮 {button.name} 此时不可用。");
            button.onClick.Invoke();
        }

        private static int EventId(string name) =>
            (int)typeof(MainMenuUI).Assembly.GetType("UI.Menu.MenuEvents", true).GetField(name).GetValue(null);

        private static bool SameVolume(float a, float b) => Mathf.Abs(a - b) < 0.001f;

        private static void Require(bool passed, string message)
        {
            if (!passed) throw new InvalidOperationException(message);
        }
    }
}
