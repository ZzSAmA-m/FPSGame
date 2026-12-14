using System;
using System.Reflection;
using Core.Event;
using GamePlay.Events;
using GamePlay.Player;
using Mirror;
using TMPro;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEngine;
using ZUI;
using Object = UnityEngine.Object;

namespace FPSGame.Editor.Validation
{
    /// <summary>在离线 Play Mode 中用真实 HUD 验证血量快照、订阅和来源切换。</summary>
    public static class HealthHudMveValidation
    {
        [CliCommand("health_hud_mve_validate", "Validate local health HUD events and window lifecycle",
            Tags = new[] { "fpsgame/validation" })]
        public static string Run()
        {
            var ui = GameModule.UI;
            if (!Application.isPlaying || NetworkServer.active || NetworkClient.active ||
                UIManager.Instance == null || ui.TryGet<HUDUI>(out _))
                throw new InvalidOperationException("请在带 UIManager 的离线 Play Mode、首次打开 HUD 前运行。");

            var first = CreateOwner("HUD 验证玩家 A");
            var second = CreateOwner("HUD 验证玩家 B");
            try
            {
                var hud = ui.Show<HUDUI>();
                var label = HealthLabel(hud);
                Require(label.text == "-- / --", "尚无数据源时应显示占位符。");

                Apply(first, 82, 100, 1);
                var firstBridge = Bind(first);
                Require(label.text == "82 / 100", "已打开的 HUD 应立即取得绑定前到达的快照。");
                Require(CombatLabel(first) == "[0]\n0/0" && ui.IsVisible<CrossHairUI>() &&
                        Listeners(CombatHudEvent.StateChanged) == 1, "本地 HUD 应取得护甲和弹药快照，并显示准星。");

                int replies = 0, broadcasts = 0;
                void OnBroadcast(HealthHudState _) => broadcasts++;
                EventCenter.AddListener<HealthHudState>(HealthHudEvent.StateChanged, OnBroadcast);
                try
                {
                    EventCenter.Publish<Action<HealthHudState>>(HealthHudEvent.ReadRequested, state =>
                    {
                        if (state.Health == 82 && state.MaxHealth == 100) replies++;
                    });
                    Apply(first, 82, 100, 2, armor: 10);
                    Require(replies == 1 && broadcasts == 0, "读取只应回复请求方，护甲变化也应独立于血量事件。");
                    Require(CombatLabel(first) == "[10]\n0/0", "护甲渲染应随独立的战斗 HUD 快照更新。");
                }
                finally { EventCenter.RemoveListener<HealthHudState>(HealthHudEvent.StateChanged, OnBroadcast); }

                Apply(first, 61, 100, 3);
                Require(label.text == "61 / 100", "可见 HUD 应立即收到血量变化。");
                ui.Hide<HUDUI>();
                ui.Hide<HUDUI>();
                Apply(first, 44, 100, 4);
                Require(label.text == "61 / 100" && Listeners(HealthHudEvent.StateChanged) == 0,
                    "隐藏后应退订，隐藏期间保留原文本。");
                ui.Show<HUDUI>();
                ui.Show<HUDUI>();
                Require(label.text == "44 / 100" && Listeners(HealthHudEvent.StateChanged) == 1,
                    "重开应补齐最新血量，重复显示应只有一个监听。");

                ui.Kill<HUDUI>();
                Require(Listeners(HealthHudEvent.StateChanged) == 0, "销毁窗口应立即解订阅。");
                Apply(first, 35, 100, 5);
                var rebuilt = ui.Show<HUDUI>();
                label = HealthLabel(rebuilt);
                Require(rebuilt != hud && label.text == "35 / 100", "新实例应读取窗口缺席期间的更新。");

                Bind(second);
                Require(label.text == "-- / --", "切换到尚无基准的玩家应清除旧血量。");
                Apply(first, 10, 100, 6);
                first.Shutdown();
                firstBridge.GetType().GetMethod("Stop", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(firstBridge, null);
                Require(ui.IsVisible<HUDUI>() && label.text == "-- / --" && Listeners(HealthHudEvent.ReadRequested) == 1,
                    "旧玩家的变更和迟到的停止回调不能影响新 HUD。");
                Apply(second, 0, 120, 1);
                Require(label.text == "0 / 120", "迟到的死亡基准应显示真实的零血量。");
                Apply(second, 120, 120, 2);
                Require(label.text == "120 / 120", "重生后应显示新血量。");
                second.Shutdown();
                Require(!ui.IsVisible<HUDUI>() && Listeners(HealthHudEvent.ReadRequested) == 0 &&
                        Listeners(HealthHudEvent.StateChanged) == 0, "本地玩家退出时应关闭 HUD 并解除两端订阅。");
                Require(!ui.IsVisible<CrossHairUI>() && CombatLabel(second) == null &&
                        Listeners(CombatHudEvent.ReadRequested) == 0 && Listeners(CombatHudEvent.StateChanged) == 0,
                    "本地玩家退出时应隐藏准星并解除护甲、弹药订阅。");
                return "PASS：初始快照、定向读取、血量和护甲独立推送、显隐、销毁重建、玩家切换、死亡重生和退出清理。";
            }
            finally
            {
                first.Shutdown();
                second.Shutdown();
                ui.Kill<HUDUI>();
                ui.Kill<CrossHairUI>();
                Object.Destroy(first.gameObject);
                Object.Destroy(second.gameObject);
            }
        }

        private static int Listeners(int id) => EventCenter.GetListenerCount(id);

        private static TMP_Text HealthLabel(HUDUI hud) =>
            (TMP_Text)new SerializedObject(hud).FindProperty("txt_health").objectReferenceValue;

        private static string CombatLabel(PlayerStatsController owner) =>
            (string)typeof(PlayerHUD).GetField("_text", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(owner.GetComponent<PlayerHUD>());

        private static PlayerStatsController CreateOwner(string name)
        {
            var stats = new GameObject(name).AddComponent<PlayerStatsController>();
            stats.gameObject.AddComponent<PlayerHUD>();
            stats.InitializeClient(true);
            return stats;
        }

        private static object Bind(PlayerStatsController stats) =>
            typeof(PlayerController).Assembly.GetType("GamePlay.Player.LocalHealthHudBridge", true)
                .GetMethod("Bind", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { stats });

        private static void Apply(PlayerStatsController stats, int health, int maxHealth, ulong revision, int armor = 0)
        {
            var state = new PlayerStatsState(health, maxHealth, armor, 100, revision);
            var method = typeof(PlayerStatsController).GetMethod("ApplyState", BindingFlags.Instance | BindingFlags.NonPublic);
            Require((bool)method.Invoke(stats, new object[] { state }), "模拟拥有者收到的数值快照应被接受。");
        }

        private static void Require(bool passed, string message)
        {
            if (!passed) throw new InvalidOperationException(message);
        }
    }
}
