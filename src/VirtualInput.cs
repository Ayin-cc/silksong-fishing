using System.Collections.Generic;
using HarmonyLib;
using InControl;

namespace SilksongFishing
{
    /// <summary>
    /// 在 InControl 提交按键状态的最后一步补上"按下"，对游戏来说等同于真按键。
    /// </summary>
    internal static class VirtualInput
    {
        private static readonly HashSet<OneAxisInputControl> Held = new HashSet<OneAxisInputControl>();
        private static readonly Dictionary<OneAxisInputControl, int> Taps = new Dictionary<OneAxisInputControl, int>();
        private static readonly HashSet<OneAxisInputControl> Watched = new HashSet<OneAxisInputControl>();

        private const int TapFrames = 2;

        /// <summary>玩家本人按下了被监视的键。</summary>
        public static bool UserPressed { get; private set; }

        public static bool Active { get; private set; }

        public static void Begin(params OneAxisInputControl[] watch)
        {
            ReleaseAll();
            Watched.Clear();
            foreach (var w in watch) Watched.Add(w);
            UserPressed = false;
            Active = true;
        }

        public static void End()
        {
            ReleaseAll();
            Watched.Clear();
            UserPressed = false;
            Active = false;
        }

        public static void ResetUser() { UserPressed = false; }

        public static void Hold(OneAxisInputControl c, bool on)
        {
            if (on) Held.Add(c); else Held.Remove(c);
        }

        public static void Tap(OneAxisInputControl c) { Taps[c] = TapFrames; }

        public static void ReleaseAll()
        {
            Held.Clear();
            Taps.Clear();
        }

        [HarmonyPatch(typeof(OneAxisInputControl), "Commit")]
        private static class CommitPatch
        {
            private static void Prefix(OneAxisInputControl __instance, ref InputControlState ___nextState)
            {
                if (!Active) return;
                if (___nextState.State && Watched.Contains(__instance)) UserPressed = true;

                bool press = Held.Contains(__instance);
                int left;
                if (Taps.TryGetValue(__instance, out left))
                {
                    press = true;
                    if (left <= 1) Taps.Remove(__instance); else Taps[__instance] = left - 1;
                }
                if (!press) return;
                ___nextState.State = true;
                ___nextState.Value = 1f;
                ___nextState.RawValue = 1f;
            }
        }
    }
}
