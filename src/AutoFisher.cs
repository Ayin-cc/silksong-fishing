using System;
using System.Reflection;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using HutongGames.PlayMaker;
using InControl;
using UnityEngine;

namespace SilksongFishing
{
    /// <summary>
    /// 自动钓鱼：抛竿 → 等咬钩 → 提竿 → 连打 → 捡鱼 → 回到原位再抛。
    /// 只读游戏状态机的当前状态，再替玩家按键；不改概率、时限和掉落。
    /// </summary>
    internal sealed class AutoFisher : MonoBehaviour
    {
        private enum Phase { Off, Position, Cast, Fishing, Retrieve }

        // 主角 "Tool Attacks" 状态机里的状态名
        private const string ChargeShort = "Caster Charge Ground";
        private const string ChargeMid = "Caster Charged";
        private const string ChargeLong = "Caster Charged Long";
        private const string Waiting = "Caster Fishing";
        private const string Hooked = "Caster Hook";
        private const string Attacking = "Caster Attack";

        private const int TerrainMask = 1 << 8;

        private static readonly FieldInfo ToolFsm = AccessTools.Field(typeof(HeroController), "toolEventTarget");
        private static readonly FieldInfo PickupEvents = AccessTools.Field(typeof(CollectableItemPickup), "interactEvents");
        private static readonly FieldInfo CurrentRef = AccessTools.Field(typeof(InteractManager), "currentInteractable");
        private static FieldInfo refInteractable;

        internal ManualLogSource Log;
        internal ConfigEntry<KeyboardShortcut> ToggleKey;
        internal ConfigEntry<CastPower> Power;
        internal ConfigEntry<bool> PickUp;
        internal FishAtlas Atlas;

        private Phase phase = Phase.Off;
        private float timer;          // 本阶段已用的游戏时间
        private float lastPress;      // 距上次提竿/连打
        private string lastState = "";
        private float stateTime;

        private float homeX;
        private bool homeRight;
        private bool returning;       // 已退到原位后方，正在往前走以转身
        private string scene;
        private int health;

        private int power;            // 0 近 1 中 2 远
        private int badCasts;
        private int failedStarts;
        private bool charging;
        private bool reelRequested;
        private bool depleted;
        private bool wrongLure;
        private bool boss;
        private bool castMissed;
        private bool sawHook;
        private GameObject fish;
        private CollectableItemPickup pickup;
        private int amountBefore;
        private float tapTimer;
        private int caught;
        private int escaped;

        private HeroController Hero { get { return HeroController.SilentInstance; } }
        private bool On { get { return phase != Phase.Off; } }

        private void Update()
        {
            try
            {
                if (ToggleKey.Value.IsDown())
                {
                    if (On) Stop("手动关闭"); else TryStart();
                }
                if (On) Tick();
            }
            catch (Exception e)
            {
                Log.LogError(e);
                if (On) Stop("出错，详情见日志");
            }
        }

        private void OnDisable() { VirtualInput.End(); }

        /// <summary>打开图鉴前调用：正在钓就停下。</summary>
        internal void StopForAtlas() { if (On) Stop("打开图鉴"); }

        // ---------------------------------------------------------------- 开关

        private void TryStart()
        {
            var hero = Hero;
            var gm = GameManager.SilentInstance;
            if (!hero || !gm || gm.isPaused || PlayerData.instance.isInventoryOpen || Atlas.Busy) return;

            var tool = ToolItemManager.GetToolByName("Linecaster");
            if (!tool || !ToolItemManager.GetAttackToolBinding(tool).HasValue)
            {
                Message("请先装备投线器");
                return;
            }
            if (!hero.cState.onGround || hero.controlReqlinquished)
            {
                Message("请先站稳，再开始自动钓鱼");
                return;
            }

            var a = Actions;
            VirtualInput.Begin(a.Left, a.Right, a.Jump, a.Dash);
            homeX = hero.transform.position.x;
            homeRight = hero.cState.facingRight;
            scene = gm.sceneName;
            health = TotalHealth;
            power = Power.Value == CastPower.Auto ? 2 : (int)Power.Value - 1;
            badCasts = failedStarts = caught = escaped = 0;
            fish = null;
            pickup = null;
            Enter(Phase.Cast);
            Log.LogInfo(string.Format("开始：{0} x={1:F1} 面向{2}", scene, homeX, homeRight ? "右" : "左"));
            Message("自动钓鱼 开始");
        }

        private void Stop(string why)
        {
            phase = Phase.Off;
            fish = null;
            pickup = null;
            VirtualInput.End();
            Log.LogInfo(string.Format("停止：{0}；钓到 {1}，跑掉 {2}", why, caught, escaped));
            Message(string.Format("自动钓鱼 停止：{0}（钓到 {1}）", why, caught));
        }

        private void Enter(Phase p)
        {
            phase = p;
            timer = 0f;
            stateTime = 0f;
            lastState = "";
            lastPress = 99f;
            tapTimer = 99f;
            charging = false;
            returning = false;
            VirtualInput.ReleaseAll();
            if (p == Phase.Cast) { reelRequested = depleted = wrongLure = boss = castMissed = sawHook = false; }
        }

        // ---------------------------------------------------------------- 主循环

        private void Tick()
        {
            var hero = Hero;
            var gm = GameManager.SilentInstance;
            if (!hero || !gm || gm.IsInSceneTransition || gm.sceneName != scene) { Stop("切换了场景"); return; }
            if (hero.cState.dead || hero.cState.hazardDeath) { Stop("角色倒下"); return; }
            if (TotalHealth < health) { Stop("受到攻击"); return; }
            health = TotalHealth;
            if (hero.cState.swimming) { Stop("掉进了水里"); return; }
            if (VirtualInput.UserPressed)
            {
                // 刚按下热键时手可能还没离开方向键，给 0.3 秒
                if (timer < 0.3f && caught + escaped + badCasts == 0 && phase == Phase.Cast) VirtualInput.ResetUser();
                else { Stop("你已接管操作"); return; }
            }
            if (gm.isPaused || PlayerData.instance.isInventoryOpen) { VirtualInput.ReleaseAll(); return; }

            float dt = Time.deltaTime;
            timer += dt;
            lastPress += dt;
            tapTimer += dt;

            var fsm = (PlayMakerFSM)ToolFsm.GetValue(hero);
            string st = fsm ? fsm.ActiveStateName ?? "" : "";
            if (st != lastState) { lastState = st; stateTime = 0f; } else stateTime += dt;

            switch (phase)
            {
                case Phase.Position: TickPosition(hero); break;
                case Phase.Cast: TickCast(hero, st); break;
                case Phase.Fishing: TickFishing(hero, fsm, st); break;
                case Phase.Retrieve: TickRetrieve(hero); break;
            }
        }

        private void TickCast(HeroController hero, string st)
        {
            var a = Actions;
            if (!charging)
            {
                if (timer > 25f) { Stop("一直无法抛竿"); return; }
                // 每次抛竿耗 1 格灵丝，等它自然回复
                if (timer < 0.35f || PlayerData.instance.silk < 1 || hero.controlReqlinquished
                    || !hero.cState.onGround || !hero.CanThrowTool(false)) return;
                if (hero.cState.facingRight != homeRight) { Enter(Phase.Position); return; }

                var bind = ToolItemManager.GetAttackToolBinding(ToolItemManager.GetToolByName("Linecaster"));
                if (!bind.HasValue) { Stop("投线器已卸下"); return; }
                VirtualInput.Hold(a.Up, bind.Value == AttackToolBinding.Up);
                VirtualInput.Hold(a.Down, bind.Value == AttackToolBinding.Down);
                VirtualInput.Hold(a.QuickCast, true);
                charging = true;
                timer = 0f;
                return;
            }

            if (st.StartsWith("Caster", StringComparison.Ordinal))
            {
                VirtualInput.Hold(a.Up, false);
                VirtualInput.Hold(a.Down, false);
                bool release = (power == 0 && st == ChargeShort && stateTime > 0.25f)
                    || (power <= 1 && st == ChargeMid)
                    || st == ChargeLong;
                if (release || IsThrown(st))
                {
                    VirtualInput.Hold(a.QuickCast, false);
                    failedStarts = 0;
                    Enter(Phase.Fishing);
                    return;
                }
            }
            if (timer > (st.StartsWith("Caster", StringComparison.Ordinal) ? 8f : 1.5f))
            {
                if (++failedStarts >= 4) { Stop("抛竿没有反应"); return; }
                Enter(Phase.Cast);
            }
        }

        private static bool IsThrown(string st)
        {
            return st == "Caster Throw Antic" || st == "Set Lure Spawn" || st == "Caster Throw" || st == Waiting;
        }

        private void TickFishing(HeroController hero, PlayMakerFSM fsm, string st)
        {
            var a = Actions;
            var lure = LureFsm(fsm);
            string ls = lure ? lure.ActiveStateName ?? "" : "";

            if (st == Waiting)
            {
                if (ls == "Depleted") depleted = true;
                if (ls == "Not Attracted") wrongLure = true;
                if (ls == "Bounced" && stateTime > 0.8f) castMissed = true;
                if ((depleted || wrongLure || castMissed || stateTime > 60f) && lastPress > 1f)
                {
                    reelRequested = true;
                    Press(a);
                }
                return;
            }

            if (st == Hooked)
            {
                sawHook = true;
                if (lure && lure.FsmVariables.GetFsmString("Reelbug Behaviour").Value == "Boss") boss = true;
                // 提竿时限随难度变化（困难 0.65 秒），直接读这条鱼的实际值
                float limit = Var(lure, "Hooked Time", 0.65f);
                if (stateTime >= Mathf.Clamp(limit * 0.35f, 0.1f, 0.45f) && lastPress > 0.25f) Press(a);
                return;
            }

            if (st == Attacking)
            {
                // 连打间隔：短于 0.15 秒会被忽略，长于该鱼的时限就脱钩
                float limit = Var(lure, "Attack Timeout", 0.8f);
                if (lastPress >= Mathf.Clamp(limit * 0.4f, 0.22f, 0.6f)) Press(a);
                return;
            }

            var hooked = fsm.FsmVariables.GetFsmBool("Linecaster Hooked");
            if (hooked != null && hooked.Value && lure && !fish && (ls == "Reeling" || ls == "Catch" || ls == "Set Reelbug"))
            {
                var go = lure.FsmVariables.GetFsmGameObject("Reelbug").Value;
                if (go) CaptureFish(go);
            }

            if (!st.StartsWith("Caster", StringComparison.Ordinal) && !hero.controlReqlinquished && timer > 0.5f)
                FinishCast();
            else if (timer > 180f) Stop("等待超时");
        }

        private void FinishCast()
        {
            if (boss) { Stop("生质迪娅上钩，准备战斗"); return; }
            if (fish) { badCasts = 0; Enter(Phase.Retrieve); return; }
            if (depleted) { Stop("这片水钓空了，坐一次长椅再来"); return; }
            if (wrongLure) { Stop("这里需要换鱼饵"); return; }
            // 落空的取消状态只持续一瞬间，看不到；没咬过钩、也不是我们主动收的，就是没落进水里
            if (castMissed || (!sawHook && !reelRequested))
            {
                if (++badCasts >= 4) { Stop("鱼饵落不进水里，换个位置试试"); return; }
                if (Power.Value == CastPower.Auto) power = power == 0 ? 2 : power - 1;
            }
            else if (sawHook) escaped++;
            Enter(Phase.Position);
        }

        private void CaptureFish(GameObject go)
        {
            fish = go;
            pickup = go.GetComponentInChildren<CollectableItemPickup>(true);
            // 鱼是对象池里的，此刻物品可能还是上一条的；到捡鱼阶段再记数量
            amountBefore = -1;
        }

        private void TickRetrieve(HeroController hero)
        {
            var a = Actions;
            var item = pickup ? pickup.Item as CollectableItem : null;
            if (item && amountBefore < 0) amountBefore = item.CollectedAmount;
            bool got = item && amountBefore >= 0 && item.CollectedAmount > amountBefore;
            bool gone = !fish || !fish.activeInHierarchy;

            if (got || gone || !PickUp.Value || !pickup || !pickup.Item)
            {
                Walk(0);
                if (hero.controlReqlinquished) return;      // 还在播放拾取动作
                if (got) { caught++; Log.LogInfo("钓到：" + item.name); }
                else if (gone) escaped++;
                fish = null;
                pickup = null;
                Enter(Phase.Position);
                return;
            }
            if (timer > 15f)
            {
                Log.LogInfo("捡不到，放弃：" + pickup.Item.name);
                escaped++;
                fish = null;
                pickup = null;
                Enter(Phase.Position);
                return;
            }
            if (hero.controlReqlinquished) { Walk(0); return; }

            if (pickup.isActiveAndEnabled && IsCurrentInteractable(pickup))
            {
                Walk(0);
                if (tapTimer > 0.3f) { tapTimer = 0f; VirtualInput.Tap(a.Up); }
                return;
            }

            float dx = fish.transform.position.x - hero.transform.position.x;
            int dir = Mathf.Abs(dx) < 0.35f ? 0 : (dx > 0f ? 1 : -1);
            Walk(dir != 0 && SafeStep(hero, dir) ? dir : 0);
        }

        private void TickPosition(HeroController hero)
        {
            if (timer > 12f) { Stop("回不到原来的位置"); return; }
            if (hero.controlReqlinquished) { Walk(0); return; }

            int face = homeRight ? 1 : -1;
            float ahead = (homeX - hero.transform.position.x) * face;   // 正数：原位在前方
            bool facing = hero.cState.facingRight == homeRight;

            if (facing && Mathf.Abs(ahead) <= 0.25f) { Walk(0); Enter(Phase.Cast); return; }
            if (ahead >= 0.5f) returning = true;
            if (returning && ahead <= 0.05f) returning = false;

            if (returning || ahead > 0.25f) Walk(face);
            else if (SafeStep(hero, -face)) Walk(-face);                // 先退一点，再走回来转身
            else { returning = true; Walk(face); }
        }

        // ---------------------------------------------------------------- 工具

        private static HeroActions Actions { get { return GameManager.instance.inputHandler.inputActions; } }

        private static int TotalHealth
        {
            get { var pd = PlayerData.instance; return pd.health + pd.healthBlue; }
        }

        private void Press(HeroActions a)
        {
            lastPress = 0f;
            VirtualInput.Tap(a.Attack);
        }

        private static void Walk(int dir)
        {
            var a = Actions;
            VirtualInput.Hold(a.Left, dir < 0);
            VirtualInput.Hold(a.Right, dir > 0);
        }

        private static PlayMakerFSM LureFsm(PlayMakerFSM heroFsm)
        {
            var go = heroFsm.FsmVariables.GetFsmGameObject("Linecaster Lure").Value;
            return go && go.activeInHierarchy ? PlayMakerFSM.FindFsmOnGameObject(go, "Control") : null;
        }

        private static float Var(PlayMakerFSM fsm, string name, float fallback)
        {
            if (!fsm) return fallback;
            float v = fsm.FsmVariables.GetFsmFloat(name).Value;
            return v > 0.01f ? v : fallback;
        }

        private static bool IsCurrentInteractable(CollectableItemPickup p)
        {
            var mgr = FindManager();
            if (!mgr) return false;
            var cur = CurrentRef.GetValue(mgr);
            if (cur == null) return false;
            if (refInteractable == null) refInteractable = AccessTools.Field(cur.GetType(), "Interactable");
            return ReferenceEquals(refInteractable.GetValue(cur), PickupEvents.GetValue(p));
        }

        private static InteractManager manager;
        private static InteractManager FindManager()
        {
            if (!manager) manager = FindFirstObjectByType<InteractManager>();
            return manager;
        }

        /// <summary>前方有地、没有水，并且不会越过抛竿点往水里走。</summary>
        private bool SafeStep(HeroController hero, int dir)
        {
            var pos = hero.transform.position;
            int face = homeRight ? 1 : -1;
            if (dir == face && (pos.x - homeX) * face > 0.6f) return false;
            var probe = new Vector2(pos.x + dir * 0.9f, pos.y);
            if (!Physics2D.Raycast(probe, Vector2.down, 3f, TerrainMask)) return false;
            foreach (var c in Physics2D.OverlapPointAll(probe + Vector2.down * 1.3f))
                if (c.GetComponentInParent<SurfaceWaterRegion>()) return false;
            return true;
        }

        /// <summary>用游戏自带的左下角提示条显示，图标是投线器。</summary>
        internal static void Message(string text)
        {
            var tool = ToolItemManager.GetToolByName("Linecaster");
            var msg = new UIMsgDisplay();
            msg.Name = text;
            msg.Icon = tool ? tool.InventorySpriteBase : null;
            msg.IconScale = 1f;
            msg.RepresentingObject = tool;
            CollectableUIMsg.Spawn(msg, null, false);
        }
    }

    internal enum CastPower { Auto, Near, Middle, Far }
}
