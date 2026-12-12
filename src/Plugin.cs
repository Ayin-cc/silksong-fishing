using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace SilksongFishing
{
    [BepInPlugin("local.SilksongFishing", "Silksong Fishing", "0.2.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private void Awake()
        {
            var key = Config.Bind("自动钓鱼", "开关键", new KeyboardShortcut(KeyCode.F7),
                "站在水边、面向水面时按下开始；再按一次停止。移动、跳跃、冲刺会立刻交还操作。");
            var power = Config.Bind("自动钓鱼", "抛竿距离", CastPower.Auto,
                "Auto 先抛最远，落不进水里再改近；Near / Middle / Far 固定距离。鱼饵离岸 4 格内更容易钓到杂物。");
            var pick = Config.Bind("自动钓鱼", "自动捡鱼", true, "关闭后只负责钓上来，不去捡。");

            new Harmony("local.SilksongFishing").PatchAll(typeof(Plugin).Assembly);

            var go = new GameObject("SilksongFishing");
            go.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(go);
            var f = go.AddComponent<AutoFisher>();
            f.Log = Logger;
            f.ToggleKey = key;
            f.Power = power;
            f.PickUp = pick;

            var atlas = go.AddComponent<FishAtlas>();
            atlas.Log = Logger;
            atlas.Fisher = f;
            f.Atlas = atlas;
            atlas.OpenKey = Config.Bind("图鉴", "打开键", new KeyboardShortcut(KeyCode.F8),
                "打开或关闭鱼图鉴。方向键选择，取消键关闭；受到攻击会自动关闭。");
            atlas.SaveShot = Config.Bind("图鉴", "保存截图", false,
                "调试用：图鉴打开时把画面存到 BepInEx\\plugins\\SilksongFishing\\atlas.png（每次覆盖）。");
            Logger.LogInfo("已加载，自动钓鱼 " + key.Value + "，图鉴 " + atlas.OpenKey.Value);
        }
    }
}
