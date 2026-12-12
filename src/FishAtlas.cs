using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TeamCherry.NestedFadeGroup;
using TMProOld;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;

namespace SilksongFishing
{
    /// <summary>
    /// 鱼图鉴。界面就是游戏自己的收藏展板（CollectionViewBoard），字体、花纹、光标、音效、手柄导航都是原生的。
    /// 展板没有独立预制体，只放在几个房间场景里，所以第一次打开时附加加载其中最小的一个，取出展板后立刻卸载。
    /// </summary>
    internal sealed class FishAtlas : MonoBehaviour, ICollectionViewBoardOwner
    {
        private const string SourceScene = "Belltown_Room_Spare";

        private static readonly FieldInfo NameText = AccessTools.Field(typeof(InventoryItemManager), "nameText");
        private static readonly FieldInfo DescText = AccessTools.Field(typeof(InventoryItemManager), "descriptionText");
        private static readonly FieldInfo HeadingTemplate = AccessTools.Field(typeof(CollectionViewBoard), "headingTemplate");
        private static readonly FieldInfo HeadingMap = AccessTools.Field(typeof(CollectionViewBoard), "headingMap");
        private static readonly FieldInfo SectionMap = AccessTools.Field(typeof(CollectionViewBoard), "reverseSectionMap");
        private static readonly MethodInfo CloseBoard = AccessTools.Method(typeof(CollectionViewBoard), "CloseBoard");
        private static readonly FieldInfo ItemIcon = AccessTools.Field(typeof(CollectionViewBoardItem), "itemIcon");

        private static readonly Color Unowned = new Color(0.2f, 0.21f, 0.25f, 1f);

        // 说明文字的版面：中心 x、宽度、最大高度、字号（展板本地坐标）
        private const float TextX = 7.1f, TextWidth = 7.1f, TextHeight = 8.7f, TextSize = 4.7f;

        internal ManualLogSource Log;
        internal AutoFisher Fisher;
        internal ConfigEntry<KeyboardShortcut> OpenKey;
        internal ConfigEntry<bool> SaveShot;

        internal bool Busy { get { return open || loading; } }

        private readonly AtlasSection here = new AtlasSection();
        private readonly AtlasSection basic = new AtlasSection();
        private readonly AtlasSection lava = new AtlasSection();
        private readonly AtlasSection blood = new AtlasSection();
        private readonly AtlasSection charms = new AtlasSection();
        private AtlasSection[] sections;
        private readonly Dictionary<AtlasSection, TMP_Text> headings = new Dictionary<AtlasSection, TMP_Text>();

        private CollectionViewBoard board;
        private CollectionViewBoard prepared;
        private TextMeshPro descText;
        private string fittedText;
        private float fittedSize;
        private bool loading;
        private bool open;
        private bool closing;
        private bool wantClose;
        private float openTime;
        private HeroController hookedHero;

        private void Awake() { sections = new[] { here, basic, lava, blood, charms }; }

        private void Update()
        {
            try
            {
                if (open) Watch();
                else if (loading && Time.unscaledTime - openTime > 30f)
                {
                    Log.LogError("加载展板超时，已交还操作");
                    StopAllCoroutines();
                    SceneManager.sceneLoaded -= TakeBoard;
                    loading = false;
                    Unlock();
                }
                if (!OpenKey.Value.IsDown()) return;
                if (open) Close();
                else if (!loading) TryOpen();
            }
            catch (Exception e)
            {
                Abort(e);
            }
        }

        /// <summary>出错时收起展板并交还操作，不把玩家锁住。</summary>
        private void Abort(Exception e)
        {
            Log.LogError(e);
            if (!open) return;
            if (board) board.gameObject.SetActive(false);
            if (GameCameras.instance) GameCameras.instance.HUDIn();
            Release();
        }

        // ---------------------------------------------------------------- 打开与关闭

        private static bool CanOpen()
        {
            var gm = GameManager.SilentInstance;
            var hero = HeroController.SilentInstance;
            // 看图鉴时游戏不暂停，所以只在站稳时打开；长椅有自己的按键监听，也不行
            return gm && hero && !gm.IsInSceneTransition && !gm.isPaused && hero.CanOpenInventory()
                && !PlayerData.instance.atBench && hero.cState.onGround && !hero.controlReqlinquished;
        }

        private void TryOpen()
        {
            Fisher.StopForAtlas();
            if (!CanOpen())
            {
                if (PlayerData.instance != null && PlayerData.instance.atBench) AutoFisher.Message("请先离开长椅，再打开图鉴");
                return;
            }
            if (board) { Prepare(); Open(); return; }
            StartCoroutine(LoadBoard());
        }

        private void Open()
        {
            BuildSections();
            foreach (var s in sections)
            {
                headings[s].text = s.Heading;
                headings[s].gameObject.SetActive(s.Items.Count > 0);
            }
            ((IDictionary)SectionMap.GetValue(board)).Clear();

            Lock();
            hookedHero.OnTakenDamage += Close;
            open = true;
            closing = wantClose = false;
            openTime = Time.unscaledTime;
            fittedText = null;

            board.UpdateList(this);
            board.OpenBoard();
            Tint();
            StartCoroutine(EnsureVisible());
            if (SaveShot.Value) StartCoroutine(Shot());
        }

        /// <summary>展板靠打开动画把透明度从 0 拉到 1。动画没起作用时直接显示，并记下原因。</summary>
        private IEnumerator EnsureVisible()
        {
            yield return new WaitForSecondsRealtime(1f);
            if (!open || closing || !board) yield break;
            var group = board.GetComponent<NestedFadeGroupBase>();
            if (!group || group.AlphaSelf > 0.9f) yield break;
            Log.LogWarning("打开动画没有生效，直接显示。" + State());
            var animator = board.GetComponent<Animator>();
            if (animator) animator.enabled = false;
            group.AlphaSelf = 1f;
        }

        private string State()
        {
            var group = board.GetComponent<NestedFadeGroupBase>();
            var animator = board.GetComponent<Animator>();
            var sprites = board.GetComponentsInChildren<SpriteRenderer>();
            var cam = GameCameras.instance.hudCamera;
            return string.Format("动画 {0}，透明度 {1:F2}，图片 {2} 张（缺 {3}），图层 {4}，镜头 {5} 开 {6} 掩码 {7}，位置 {8}",
                animator && animator.runtimeAnimatorController, group ? group.AlphaSelf : -1f,
                sprites.Length, sprites.Count(x => !x.sprite), board.gameObject.layer,
                cam.transform.position, cam.isActiveAndEnabled, cam.cullingMask, board.transform.position);
        }

        private void Close()
        {
            if (!open || closing) return;
            if (!board) { Release(); return; }
            // 展开动画没播完，或展板正在自己关闭：先记下，等它空闲再关
            if (board.IsActionsBlocked)
            {
                if (!wantClose) { wantClose = true; openTime = Time.unscaledTime; }
                return;
            }
            closing = true;
            openTime = Time.unscaledTime;
            CloseBoard.Invoke(board, null);
        }

        /// <summary>展板自己关闭（取消键）或被我们关闭后，把控制权还给玩家。</summary>
        private void Release()
        {
            if (!open) return;
            open = closing = wantClose = false;
            if (hookedHero) hookedHero.OnTakenDamage -= Close;
            Unlock();
        }

        /// <summary>
        /// 屏蔽角色输入、暂停和背包。不能用 GameManager.SetIsInventoryOpen：它会把时间停住，
        /// 而展板的开合动画按游戏时间计时，会永远播不完。
        /// </summary>
        private void Lock()
        {
            hookedHero = HeroController.instance;
            hookedHero.AddInputBlocker(this);
            PlayerData.instance.disablePause = true;
        }

        private void Unlock()
        {
            if (hookedHero) hookedHero.RemoveInputBlocker(this);
            hookedHero = null;
            if (PlayerData.instance != null) PlayerData.instance.disablePause = false;
        }

        private void Watch()
        {
            // 兜底：展板被销毁、切场景或关闭动画没有回调时，不能把玩家锁在菜单里
            float t = Time.unscaledTime - openTime;
            var gm = GameManager.SilentInstance;
            if (!board || !gm) { Release(); return; }
            if ((t > 1.5f && !board.gameObject.activeInHierarchy) || (t > 3f && (closing || wantClose)))
            {
                Log.LogWarning("展板没有正常关闭，已强制交还操作");
                board.gameObject.SetActive(false);
                if (GameCameras.instance) GameCameras.instance.HUDIn();
                Release();
                return;
            }
            if (wantClose || gm.IsInSceneTransition || Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        private void LateUpdate()
        {
            if (open && board && descText) Fit();
        }

        private void OnDestroy() { Release(); }

        /// <summary>说明长短差很多，超出版面就缩小字号。</summary>
        private void Fit()
        {
            string text = descText.text;
            if (text == fittedText && Mathf.Approximately(descText.fontSize, fittedSize)) return;
            fittedText = text;
            float size = TextSize;
            descText.fontSize = size;
            for (int i = 0; i < 6 && descText.preferredHeight > TextHeight; i++) descText.fontSize = size *= 0.94f;
            fittedSize = size;
        }

        private void Tint()
        {
            foreach (var slot in board.GetComponentsInChildren<CollectionViewBoardItem>(true))
            {
                var e = slot.Item as AtlasEntry;
                var icon = ItemIcon.GetValue(slot) as NestedFadeGroupSpriteRenderer;
                if (e != null && icon) icon.BaseColor = e.Owned ? Color.white : Unowned;
            }
        }

        private IEnumerator Shot()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            if (!open) yield break;
            string path = Path.Combine(Path.GetDirectoryName(typeof(FishAtlas).Assembly.Location), "atlas.png");
            ScreenCapture.CaptureScreenshot(path);
            Log.LogInfo(string.Format("截图已保存：{0}；说明字号 {1:F2}，高 {2:F2}", path, descText.fontSize, descText.preferredHeight));
            Log.LogInfo("展板状态：" + State());
        }

        // ---------------------------------------------------------------- 内容

        private void BuildSections()
        {
            string scene = (GameManager.instance.sceneName ?? "").ToLowerInvariant();
            var all = new List<FishEntry>();
            foreach (var bug in GlobalSettings.Reelbugs.GetAllReelbugs())
            {
                if (!bug || !bug.ShowInCollection) continue;
                var item = bug.GetCollectibleReelbug();
                if (item) all.Add(new FishEntry(bug, item, scene));
            }

            AtlasData.Spot spot;
            var local = all.Where(f => f.Data != null && f.Data.In(scene, out spot))
                .Select(f => new FishEntry(f.Bug, f.Item, scene))
                .OrderBy(f => f.Owned ? 1 : 0).ToList();
            here.Reset(Count("此地可钓", local), local.Cast<AtlasEntry>());

            var b = all.Where(f => f.RequiredLure == Reelbug.LureTypes.Lifeblood).ToList();
            var l = all.Where(f => !b.Contains(f) && f.Data != null && f.Data.LavaOnly).ToList();
            var n = all.Where(f => !b.Contains(f) && !l.Contains(f)).ToList();
            basic.Reset(Count("普通饵", n), n.Cast<AtlasEntry>());
            lava.Reset(Count("熔岩饵", l), l.Cast<AtlasEntry>());
            blood.Reset(Count("蓝血饵", b), b.Cast<AtlasEntry>());
            charms.Reset("钓鱼护符", Charms(all).Cast<AtlasEntry>());
        }

        private static string Count(string title, List<FishEntry> list)
        {
            return title + " " + list.Count(f => f.Owned) + "/" + list.Count;
        }

        private static List<CharmEntry> Charms(List<FishEntry> fish)
        {
            var list = new List<CharmEntry>();
            AddGeneral(list, "Magnetite Dice", "鱼更容易快速咬钩。");
            AddGeneral(list, "Weighted Anklet", "上钩后连续拉扯时，每次的时限延长到 1.5 倍。");
            AddGeneral(list, "Quick Sling", "抛竿蓄力更快，蓄满从 1 秒缩短到 0.75 秒。");
            foreach (var f in fish)
            {
                foreach (var t in f.Attractors) Find(list, t).Attracts(f.Title);
                foreach (var t in f.Repellers) Find(list, t).Repels(f.Title);
            }
            return list;
        }

        private static void AddGeneral(List<CharmEntry> list, string id, string effect)
        {
            var tool = ToolItemManager.GetToolByName(id);
            if (tool) list.Add(new CharmEntry(tool, effect));
        }

        private static CharmEntry Find(List<CharmEntry> list, ToolItem tool)
        {
            var e = list.FirstOrDefault(c => c.Tool == tool);
            if (e == null) list.Add(e = new CharmEntry(tool, null));
            return e;
        }

        // ---------------------------------------------------------------- 取展板

        private IEnumerator LoadBoard()
        {
            loading = true;
            openTime = Time.unscaledTime;
            // 加载期间不能让角色走出场景
            Lock();
            SceneManager.sceneLoaded += TakeBoard;

            var load = Addressables.LoadSceneAsync("Scenes/" + SourceScene, LoadSceneMode.Additive);
            float start = Time.unscaledTime;
            while (!load.IsDone && Time.unscaledTime - start < 20f) yield return null;
            SceneManager.sceneLoaded -= TakeBoard;

            bool ok = load.IsDone && load.OperationException == null;
            if (ok)
            {
                // 卸载场景会释放两次引用（场景已卸载事件一次，卸载操作完成一次）。一旦归零，
                // 展板还在用的动画和图集会被强制销毁，界面变成全透明。所以多持几份，一直留到退出游戏。
                for (int i = 0; i < 4; i++) Addressables.ResourceManager.Acquire(load);
                var unload = Addressables.UnloadSceneAsync(load);
                while (!unload.IsDone) yield return null;
                yield return null;
                Log.LogInfo("展板素材引用：" + (load.IsValid() ? "有效" : "已失效"));
            }
            else Log.LogError("加载展板失败：" + load.OperationException);

            // 展板的 Start 会把自己藏起来，等它跑完
            yield return null;
            yield return null;

            loading = false;
            Unlock();
            if (!board) { AutoFisher.Message("图鉴打不开，详情见日志"); yield break; }
            if (CanOpen())
            {
                try { Prepare(); Open(); }
                catch (Exception e) { Abort(e); }
            }
        }

        /// <summary>在场景物体的 Start 之前执行：留下展板，其余全部停用，避免房间里的东西开始运作。</summary>
        private void TakeBoard(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != SourceScene) return;
            foreach (var root in scene.GetRootGameObjects())
            {
                var b = root.GetComponent<CollectionViewBoard>();
                if (b && !board)
                {
                    board = b;
                    DontDestroyOnLoad(root);
                }
                else root.SetActive(false);
            }
        }

        private void Prepare()
        {
            if (prepared == board) return;
            headings.Clear();
            board.gameObject.name = "Fish Atlas";

            var template = (TMP_Text)HeadingTemplate.GetValue(board);
            var map = (Dictionary<ICollectionViewBoardSection, Transform>)HeadingMap.GetValue(board);
            foreach (var s in sections)
            {
                var h = Instantiate(template, template.transform.parent);
                h.gameObject.name = "Heading";
                headings[s] = h;
                map[s] = h.transform;
            }

            descText = (TextMeshPro)DescText.GetValue(board);
            var title = (TextMeshPro)NameText.GetValue(board);
            MoveX(title.rectTransform);
            MoveX(descText.rectTransform);
            SetWidth(title);
            SetWidth(descText);
            board.BoardClosed += Release;
            prepared = board;
            Log.LogInfo("展板已就绪");
        }

        private static void MoveX(RectTransform t)
        {
            t.anchoredPosition = new Vector2(TextX, t.anchoredPosition.y);
        }

        private static void SetWidth(TextMeshPro text)
        {
            var rt = text.rectTransform;
            rt.sizeDelta = new Vector2(TextWidth, rt.sizeDelta.y);
            var box = text.GetComponent<TextContainer>();
            if (box) box.width = TextWidth;
        }

        // ---------------------------------------------------------------- ICollectionViewBoardOwner

        IReadOnlyList<ICollectionViewBoardSection> ICollectionViewBoardOwner.Sections { get { return sections; } }
        bool ICollectionViewBoardOwner.HasGramaphone { get { return false; } }
        CollectableRelic ICollectionViewBoardOwner.GetPlayingRelic() { return null; }
        void ICollectionViewBoardOwner.StopPlayingRelic() { }
        void ICollectionViewBoardOwner.PlayOnGramaphone(CollectableRelic relic) { }
        bool ICollectionViewBoardOwner.IsValidItemType(ICollectionViewerItem item) { return true; }
        void ICollectionViewBoardOwner.DoNewItemDeposit(string itemName) { }
        bool ICollectionViewBoardOwner.IsItemNew(ICollectionViewerItem item) { return false; }
    }
}
