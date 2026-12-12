using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using TeamCherry.Localization;
using UnityEngine;

namespace SilksongFishing
{
    /// <summary>图鉴里的一格。原生展板只认 ICollectionViewerItem，这里把鱼和护符都包成它。</summary>
    internal abstract class AtlasEntry : ICollectionViewerItem
    {
        protected const string Dim = "#8C8577";      // 小标题
        protected const string Bright = "#F2DFA8";   // 需要注意的内容

        public abstract string Id { get; }
        public abstract string Title { get; }
        public abstract string Text { get; }
        public abstract Sprite Icon { get; }
        /// <summary>已经钓到，或已经拥有；否则图标压暗。</summary>
        public abstract bool Owned { get; }

        protected static string Label(string s) { return "<color=" + Dim + ">" + s + "</color>  "; }
        protected static string Mark(string s) { return "<color=" + Bright + ">" + s + "</color>"; }
        protected static void Gap(StringBuilder b) { b.Append("\n<size=45%> \n</size>"); }

        string ICollectionViewerItem.name { get { return Id; } }
        bool ICollectionViewerItem.IsSeen { get { return true; } set { } }
        bool ICollectionViewerItem.IsSeenOverridden { get { return true; } }
        bool ICollectionViewerItem.IsSeenOverrideValue { get { return true; } set { } }
        bool ICollectionViewerItem.CanDeposit { get { return false; } }
        string ICollectionViewerItem.GetCollectionName() { return Title; }
        string ICollectionViewerItem.GetCollectionDesc(bool isValid) { return Text; }
        Sprite ICollectionViewerItem.GetCollectionIcon() { return Icon; }
        bool ICollectionViewerItem.IsListedInCollection() { return true; }
        bool ICollectionViewerItem.IsListedInDeskCollection() { return true; }
        bool ICollectionViewerItem.IsVisibleInCollection() { return true; }
        bool ICollectionViewerItem.IsRequiredInCollection() { return false; }
        Color ICollectionViewerItem.HintColor { get { return Color.white; } }
        LocalisedString ICollectionViewerItem.HintDescription { get { return new LocalisedString(); } }
    }

    internal sealed class FishEntry : AtlasEntry
    {
        private const int MaxPlaces = 5;

        private static readonly FieldInfo LureField = AccessTools.Field(typeof(Reelbug), "requiredLureType");
        private static readonly FieldInfo DifficultyField = AccessTools.Field(typeof(Reelbug), "catchDifficulty");

        internal readonly Reelbug Bug;
        internal readonly CollectableItemReelbug Item;
        internal readonly AtlasData.Record Data;
        private readonly string scene;

        internal FishEntry(Reelbug bug, CollectableItemReelbug item, string scene)
        {
            Bug = bug;
            Item = item;
            Data = AtlasData.Get(item.name);
            this.scene = scene;
        }

        internal Reelbug.LureTypes RequiredLure { get { return (Reelbug.LureTypes)LureField.GetValue(Bug); } }
        internal IEnumerable<ToolItem> Attractors { get { return Only(Bug.affinityTools); } }
        internal IEnumerable<ToolItem> Repellers { get { return Only(Bug.disaffinityTools); } }

        private static IEnumerable<ToolItem> Only(List<ToolItemBasic> tools)
        {
            return tools == null ? Enumerable.Empty<ToolItem>() : tools.OfType<ToolItem>().Where(t => t);
        }

        internal static bool IsDeposited(CollectableItemReelbug item)
        {
            return PlayerData.instance.ReelbugsDeposited.GetData(item.name).IsDeposited;
        }

        public override string Id { get { return Item.name; } }
        public override string Title { get { return Item.GetDisplayName(CollectableItem.ReadSource.Inventory); } }
        public override Sprite Icon { get { return Item.GetIcon(CollectableItem.ReadSource.Inventory); } }
        public override bool Owned { get { return Item.CollectedAmount > 0 || IsDeposited(Item); } }

        public override string Text
        {
            get
            {
                var b = new StringBuilder();
                b.Append(Item.GetDescription(CollectableItem.ReadSource.Inventory));
                Gap(b);

                b.Append(Label("状态"));
                int have = Item.CollectedAmount;
                bool given = IsDeposited(Item);
                if (given) b.Append(have > 0 ? "已交付，身上还有 " + have : "已交付");
                else if (have > 0) b.Append(Mark("已钓到 " + have + "，还没交给庄园管家"));
                else b.Append(Mark("还没钓到"));

                b.Append('\n').Append(Label("鱼饵")).Append(Lure());
                b.Append('\n').Append(Label("难度")).Append(Difficulty());
                Tools(b, "吸引", Attractors);
                Tools(b, "排斥", Repellers);
                Gap(b);
                Places(b);
                return b.ToString();
            }
        }

        private string Lure()
        {
            if (RequiredLure == Reelbug.LureTypes.Lifeblood) return Mark("蓝血饵");
            if (Data == null) return "普通饵";
            if (Data.LavaOnly) return Mark("熔岩饵");
            return Data.Places.Any(p => p.Lava) ? "普通饵，在熔岩里要用熔岩饵" : "普通饵";
        }

        private string Difficulty()
        {
            string d;
            switch (Convert.ToInt32(DifficultyField.GetValue(Bug)))   // 私有枚举：0 杂物 1 简单 2 普通 3 困难
            {
                case 1: d = "简单"; break;
                case 2: d = "普通"; break;
                case 3: d = "困难"; break;
                default: d = "很简单"; break;
            }
            switch (Item.RewardTier)
            {
                case CollectableItemReelbug.RewardTiers.Uncommon: return d + "，少见";
                case CollectableItemReelbug.RewardTiers.Rare: return d + "，稀有";
                default: return d + "，常见";
            }
        }

        private static void Tools(StringBuilder b, string label, IEnumerable<ToolItem> tools)
        {
            var names = tools.Select(t => (string)t.DisplayName + (t.IsEquipped ? "（已装备）" : "")).ToArray();
            if (names.Length > 0) b.Append('\n').Append(Label(label)).Append(string.Join("、", names));
        }

        private void Places(StringBuilder b)
        {
            b.Append(Label("去哪钓"));
            if (Data == null) { b.Append("没有记录"); return; }

            AtlasData.Spot here;
            if (Data.In(scene, out here)) b.Append(Mark("就在这里，" + Percent(here.Chance)));

            bool mark = !Data.LavaOnly;
            foreach (var p in Data.Places.Take(MaxPlaces))
                b.Append('\n').Append(p.Name).Append("  ").Append(Percent(p.Chance)).Append(mark && p.Lava ? "（熔岩）" : "");
            if (Data.Places.Length > MaxPlaces)
                b.Append("\n<size=88%>").Append(Label("还有"))
                    .Append(string.Join("、", Data.Places.Skip(MaxPlaces).Select(p => p.Name).Distinct().ToArray())).Append("</size>");
        }

        private static string Percent(float v)
        {
            return Mathf.Max(1, Mathf.RoundToInt(v * 100f)) + "%";
        }
    }

    internal sealed class CharmEntry : AtlasEntry
    {
        private readonly ToolItem tool;
        private readonly string general;
        private readonly List<string> attracts = new List<string>();
        private readonly List<string> repels = new List<string>();

        internal CharmEntry(ToolItem tool, string general)
        {
            this.tool = tool;
            this.general = general;
        }

        internal ToolItem Tool { get { return tool; } }
        internal void Attracts(string fish) { if (!attracts.Contains(fish)) attracts.Add(fish); }
        internal void Repels(string fish) { if (!repels.Contains(fish)) repels.Add(fish); }

        public override string Id { get { return tool.name; } }
        public override string Title { get { return tool.DisplayName; } }
        public override Sprite Icon { get { return tool.InventorySpriteBase; } }
        public override bool Owned { get { return tool.IsUnlocked; } }

        public override string Text
        {
            get
            {
                var b = new StringBuilder();
                b.Append(Label("状态")).Append(tool.IsEquipped ? "已装备" : tool.IsUnlocked ? "已拥有，没有装备" : Mark("还没拿到"));
                Gap(b);
                if (general != null) b.Append(Label("对所有鱼")).Append('\n').Append(general);
                if (attracts.Count > 0)
                {
                    if (general != null) Gap(b);
                    b.Append(Label("吸引")).Append(string.Join("、", attracts.ToArray()));
                    b.Append("\n咬钩更快，提竿时限延长到 1.5 倍。");
                }
                if (repels.Count > 0)
                {
                    if (general != null || attracts.Count > 0) Gap(b);
                    b.Append(Label("排斥")).Append(string.Join("、", repels.ToArray()));
                    b.Append("\n咬钩更慢。");
                }
                Gap(b);
                b.Append("<size=88%>").Append(Label("注意")).Append("护符不会改变上钩的是哪种鱼。</size>");
                return b.ToString();
            }
        }
    }

    /// <summary>图鉴里的一段，对应原生展板的一个分区。</summary>
    internal sealed class AtlasSection : ICollectionViewBoardSection
    {
        // 展板只用它判断"有没有标题"；真正的文字写在 FishAtlas 预先建好的标题物体上
        private static readonly LocalisedString NotEmpty = new LocalisedString("Map Zones", "UNDERSEA");

        internal readonly List<AtlasEntry> Items = new List<AtlasEntry>();
        internal string Heading = "";

        internal void Reset(string heading, IEnumerable<AtlasEntry> items)
        {
            Items.Clear();
            Items.AddRange(items);
            Heading = heading;
        }

        LocalisedString ICollectionViewBoardSection.GetHeading() { return NotEmpty; }
        bool ICollectionViewBoardSection.IsActive { get { return Items.Count > 0; } }
        bool ICollectionViewBoardSection.ShowEmptySlots { get { return true; } }
        CollectionViewBoardItem.NotchTypes ICollectionViewBoardSection.NotchType { get { return CollectionViewBoardItem.NotchTypes.Hint; } }

        bool ICollectionViewBoardSection.CheckIsListActive(ICollectionViewBoardOwner owner, bool showEmpty, Action<ICollectionViewerItem> add)
        {
            if (Items.Count == 0) return false;
            if (add != null) foreach (var i in Items) add(i);
            return true;
        }
    }
}
