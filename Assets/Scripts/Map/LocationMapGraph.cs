using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Builds a connected graph of rooms for one location. The graph always has a start node,
    /// intermediate nodes with branching paths, and a final boss node. Every node is reachable
    /// from the start, and every path leads to the boss.
    /// </summary>
    public sealed class LocationMapGraph
    {
        private readonly List<LocationMapNode> nodes = new List<LocationMapNode>();
        private readonly Dictionary<string, LocationMapNode> byId = new Dictionary<string, LocationMapNode>();
        private readonly System.Random random;

        public IReadOnlyList<LocationMapNode> Nodes => nodes;
        public int NodeCount => nodes.Count;
        public LocationMapNode StartNode { get; private set; }
        public LocationMapNode BossNode { get; private set; }
        public LocationMapNode CurrentNode { get; internal set; }

        public LocationMapGraph(int seed, int locationDepth, int roomsInLocation)
        {
            random = new System.Random(seed);
            BuildGraph(locationDepth, roomsInLocation);
            CurrentNode = StartNode;
            StartNode.Unlocked = true;
            StartNode.IsCurrent = true;
            UnlockNeighbors(StartNode);
        }

        // Each column consumes exactly one room. The last choice modifies the
        // boss encounter instead of adding a room before it.
        private void BuildGraph(int locationDepth, int roomsInLocation)
        {
            int count = Mathf.Clamp(roomsInLocation, 4, 8);
            StartNode = AddNode("start", "ENTRANCE", RoomRouteType.Battle, Vector2.zero);
            var previous = new List<LocationMapNode> { StartNode };
            for (int room = 2; room < count; room++)
            {
                var column = new List<LocationMapNode>();
                int offset = random.Next(3);
                for (int i = 0; i < 3; i++)
                {
                    var type = (RoomRouteType)i;
                    var node = AddNode($"r{room}_{type}", RoomRouteOption.TitleKey(type),
                        type, new Vector2(room - 1, (offset + i) % 3 - 1));
                    foreach (var parent in previous) parent.Connections.Add(node.Id);
                    column.Add(node);
                }
                previous = column;
            }
            BossNode = AddNode("boss", "RIFT WARDEN", RoomRouteType.Battle,
                new Vector2(count - 1, 0), isBoss: true);
            foreach (var parent in previous) parent.Connections.Add(BossNode.Id);
        }

        public LocationMapNode Next(RoomRouteType type)
        {
            foreach (var id in CurrentNode.Connections)
            {
                var node = GetNode(id);
                if (node.IsBoss || node.Type == type) return node;
            }
            return null;
        }

        private LocationMapNode AddNode(string id, string title, RoomRouteType type, Vector2 position,
            bool unlocked = false, bool visited = false, bool isCurrent = false, bool isBoss = false)
        {
            var node = new LocationMapNode(id, title, type, position, unlocked, visited, isCurrent, isBoss);
            nodes.Add(node);
            byId[id] = node;
            return node;
        }

        private void UnlockNeighbors(LocationMapNode node)
        {
            foreach (string connection in node.Connections)
            {
                if (byId.TryGetValue(connection, out LocationMapNode target))
                    target.Unlocked = true;
            }
        }

        internal void RestorePosition(string id, List<string> visited)
        {
            CurrentNode = GetNode(id) ?? StartNode;
            foreach (var node in nodes)
            {
                node.Visited = visited.Contains(node.Id);
                node.IsCurrent = node == CurrentNode;
                node.Unlocked = node.IsCurrent || node.Visited;
            }
            UnlockNeighbors(CurrentNode);
        }

        public bool TryMoveTo(string nodeId)
        {
            if (!byId.TryGetValue(nodeId, out LocationMapNode target)) return false;
            if (!CurrentNode.CanTravelTo(target)) return false;

            CurrentNode.IsCurrent = false;
            CurrentNode.Visited = true;
            CurrentNode = target;
            CurrentNode.IsCurrent = true;
            CurrentNode.Visited = true;
            UnlockNeighbors(CurrentNode);
            return true;
        }

        public LocationMapNode GetNode(string id) => byId.TryGetValue(id, out var node) ? node : null;

        public string QaTel()
        {
            string current = CurrentNode != null ? CurrentNode.Id : "None";
            string boss = BossNode != null ? BossNode.Id : "None";
            int unlocked = 0, visited = 0;
            foreach (LocationMapNode node in nodes)
            {
                if (node.Unlocked) unlocked++;
                if (node.Visited) visited++;
            }
            return $"map_nodes={NodeCount} map_current={current} map_boss={boss} map_unlocked={unlocked} map_visited={visited}";
        }
    }
}
