// <copyright file="Outposts.cs" company="None">
// Copyright (c) None. All rights reserved.
// </copyright>

namespace RecruitTracker
{
    using GameHelper;
    using GameHelper.RemoteEnums;
    using GameHelper.RemoteObjects.States.InGameStateObjects;
    using Newtonsoft.Json;
    using Grid = GameOffsets.Natives.StdTuple2D<int>;

    /// <summary>What is remembered about an outpost between sessions.</summary>
    internal sealed record SeenOutpost(int X, int Y, string RecruitId, AtlasMapNodeState State, int? Units = null);

    /// <summary>An outpost to show. Index is -1 when the game doesn't have it loaded right now.</summary>
    internal sealed record Outpost(Grid Grid, Recruit Recruit, AtlasMapNodeState State, int Index, List<Grid>? Path)
    {
        /// <summary>Gets the units left to hire; null while the outpost is locked or completed.</summary>
        public int? Units { get; init; }

        public bool IsCompleted => this.State == AtlasMapNodeState.CompletedBase;

        public bool IsLoaded => this.Index >= 0;

        /// <summary>Gets the number of maps to finish before this outpost opens; null when completed or unknown.</summary>
        public int? MapsAway => this.Path == null || this.IsCompleted ? null : this.Path.Count - 1;
    }

    /// <summary>Reads outposts from the loaded atlas nodes and merges them with the remembered ones.</summary>
    internal sealed class OutpostTracker
    {
        private const string OutpostMapId = "Conquerors_Endgame_Recruit";
        private const int RecruitIndexOffset = 0x367;
        private const int StatsOffset = 0x388;

        // Looked up by name at run time: the number changes with game patches, and a constant would be
        // baked in when this plugin is built. Null when this GameHelper doesn't know the stat.
        private static readonly uint? UnitsStat =
            Enum.TryParse<GameStats>("map_num_recruits_remaining", out var stat) ? (uint)stat : null;

        private readonly Dictionary<Grid, SeenOutpost> seen = new();

        public string Status { get; private set; } = string.Empty;

        public IReadOnlyList<Outpost> Outposts { get; private set; } = [];

        /// <summary>Gets a value indicating whether the remembered outposts changed since the last save.</summary>
        public bool Dirty { get; private set; }

        public void Load(string json)
        {
            foreach (var s in JsonConvert.DeserializeObject<List<SeenOutpost>>(json) ?? [])
                this.seen[new Grid(s.X, s.Y)] = s;
        }

        public string Save()
        {
            this.Dirty = false;
            return JsonConvert.SerializeObject(this.seen.Values);
        }

        /// <summary>Empties the list. With <paramref name="forget" /> the next save empties the file too.</summary>
        public void Clear(bool forget)
        {
            this.seen.Clear();
            this.Outposts = [];
            this.Dirty = forget;
        }

        public void Update(IReadOnlyList<AtlasMapNode> nodes, RecruitTable table)
        {
            var outposts = nodes.Where(n => n.MapId == OutpostMapId).ToList();
            if (!LayoutLooksRight(nodes, outposts, table, out var indexes))
            {
                // Wrong names are worse than none.
                this.Status = "outpost data looks wrong; the plugin needs an update";
                this.Outposts = [];
                return;
            }

            foreach (var node in nodes)
            {
                // Something else stands where an outpost was: another atlas. Forget it.
                if (node.MapId.Length > 0 && node.MapId != OutpostMapId && this.seen.Remove(node.GridPosition))
                    this.Dirty = true;
            }

            var loaded = new Dictionary<Grid, int>();
            for (var i = 0; i < outposts.Count; i++)
            {
                var node = outposts[i];
                var now = new SeenOutpost(node.GridPosition.X, node.GridPosition.Y, table.Rows[indexes[i]].Id, node.State, UnitsLeft(node));
                loaded[node.GridPosition] = node.Index;
                if (this.seen.TryGetValue(node.GridPosition, out var before) && before == now) continue;
                this.seen[node.GridPosition] = now;
                this.Dirty = true;
            }

            var routes = new Routes(nodes);
            var result = new List<Outpost>();
            foreach (var (grid, s) in this.seen)
            {
                if (table.Find(s.RecruitId) is not { } recruit) continue;
                var outpost = loaded.TryGetValue(grid, out var index)
                    ? new Outpost(grid, recruit, s.State, index, routes.To(grid))
                    : new Outpost(grid, recruit, s.State, -1, null);
                result.Add(outpost with { Units = s.Units });
            }

            this.Outposts = result;
            this.Status = $"{outposts.Count} outposts loaded, {this.seen.Count} known";
        }

        // The node's stat list holds (stat, value) pairs. The game leaves out stats that are 0, so an
        // open outpost without the stat has nobody left to hire.
        private static int? UnitsLeft(AtlasMapNode node)
        {
            if (UnitsStat == null || node.State != AtlasMapNodeState.AccessibleNow) return null;

            // Not AtlasMapNode.ContentTokens: those are packed and can't hold a value above 1023.
            if (!Core.Process.TryRead<GameOffsets.Natives.StdVector>(node.Address + StatsOffset, out var stats)) return null;
            var count = (stats.Last - stats.First) / 8;
            if (count is < 0 or > 64) return null;
            for (var i = 0; i < count; i++)
            {
                if (!Core.Process.TryRead<ulong>(stats.First + ((nint)i * 8), out var entry)) return null;
                if ((uint)entry == UnitsStat) return (int)(entry >> 32);
            }

            return 0;
        }

        // The index byte is 0 on every other map. After a patch moves it, ordinary maps would hold
        // random values there, or outposts would point past the end of the table.
        private static bool LayoutLooksRight(IReadOnlyList<AtlasMapNode> nodes, List<AtlasMapNode> outposts,
            RecruitTable table, out int[] indexes)
        {
            indexes = new int[outposts.Count];
            for (var i = 0; i < outposts.Count; i++)
            {
                if (!Core.Process.TryRead<byte>(outposts[i].Address + RecruitIndexOffset, out var index) ||
                    index >= table.Rows.Count)
                    return false;
                indexes[i] = index;
            }

            if (outposts.Count >= 20 && indexes.Distinct().Count() == 1) return false;
            var others = nodes.Where(n => n.MapId.Length > 0 && n.MapId != OutpostMapId).Take(50).ToList();
            var nonZero = others.Count(n =>
                Core.Process.TryRead<byte>(n.Address + RecruitIndexOffset, out var value) && value != 0);
            return nonZero <= others.Count / 5;
        }

        /// <summary>Fewest-maps routes from the maps that can be opened now.</summary>
        private sealed class Routes
        {
            private readonly Dictionary<Grid, Grid> cameFrom = new();
            private readonly HashSet<Grid> open = new();

            public Routes(IReadOnlyList<AtlasMapNode> nodes)
            {
                var byGrid = new Dictionary<Grid, AtlasMapNode>();
                foreach (var node in nodes) byGrid[node.GridPosition] = node;

                var queue = new Queue<Grid>();
                foreach (var node in byGrid.Values.Where(n => n.State == AtlasMapNodeState.AccessibleNow))
                {
                    this.open.Add(node.GridPosition);
                    queue.Enqueue(node.GridPosition);
                }

                while (queue.TryDequeue(out var current))
                {
                    // An outpost is a dead end: nothing is reached through it.
                    if (!byGrid.TryGetValue(current, out var node) || node.MapId == OutpostMapId) continue;
                    foreach (var next in node.ConnectedGridPositions)
                    {
                        if (!this.open.Contains(next) && this.cameFrom.TryAdd(next, current)) queue.Enqueue(next);
                    }
                }
            }

            public List<Grid>? To(Grid target)
            {
                if (!this.open.Contains(target) && !this.cameFrom.ContainsKey(target)) return null;
                var path = new List<Grid> { target };
                while (this.cameFrom.TryGetValue(path[^1], out var previous)) path.Add(previous);
                path.Reverse();
                return path;
            }
        }
    }
}
