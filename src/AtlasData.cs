using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace SilksongFishing
{
    /// <summary>内嵌的 atlas.tsv：每种鱼在哪些地点、哪些场景能钓到，以及概率。</summary>
    internal static class AtlasData
    {
        internal struct Spot
        {
            public string Name;
            public float Chance;
            public bool Lava;
        }

        internal sealed class Record
        {
            public Spot[] Places;
            public Spot[] Scenes;

            /// <summary>只能在熔岩里钓到。</summary>
            public bool LavaOnly
            {
                get { foreach (var p in Places) if (!p.Lava) return false; return Places.Length > 0; }
            }

            /// <summary>这个场景里的概率；钓不到时返回 false。</summary>
            public bool In(string scene, out Spot spot)
            {
                spot = new Spot();
                bool found = false;
                foreach (var s in Scenes)
                    if (s.Name == scene && s.Chance > spot.Chance) { spot = s; found = true; }
                return found;
            }
        }

        private static Dictionary<string, Record> records;

        internal static Record Get(string id)
        {
            if (records == null) Load();
            Record r;
            return records.TryGetValue(id, out r) ? r : null;
        }

        private static void Load()
        {
            records = new Dictionary<string, Record>();
            using (var s = typeof(AtlasData).Assembly.GetManifestResourceStream("atlas.tsv"))
            using (var r = new StreamReader(s, Encoding.UTF8))
            {
                string line;
                while ((line = r.ReadLine()) != null)
                {
                    var c = line.Split('\t');
                    if (c.Length < 3) continue;
                    records[c[0]] = new Record { Places = Parse(c[1]), Scenes = Parse(c[2]) };
                }
            }
        }

        private static Spot[] Parse(string text)
        {
            var parts = text.Split(';');
            var spots = new Spot[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                var a = parts[i].Split('|');
                spots[i] = new Spot { Name = a[0], Chance = float.Parse(a[1], CultureInfo.InvariantCulture), Lava = a[2] == "1" };
            }
            return spots;
        }
    }
}
