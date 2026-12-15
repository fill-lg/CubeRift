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

        private void BuildGraph(int locationDepth, int roomsInLocation)
        {
            // Clamp to a playable range: at least 4 rooms (start + 2 intermediate + boss),
            // at most 8 (matching the existing room cap).
            int count = Mathf.Clamp(roomsInLocation, 4, 8);

            // Start node.
            StartNode = AddNode("start", "ENTRANCE", RoomRouteType.Battle, new Vector2(0f, 3f), unlocked: true, isCurrent: true);

            // Intermediate nodes: split into 2-3 branches that reconverge before the boss.
            int intermediateCount = count - 2; // exclude start and boss
            int branchCount = random.Next(2, 4); // 2 or 3 branches
            int nodesPerBranch = Mathf.CeilToInt((float)intermediateCount / branchCount);

            int nodeIndex = 1;
            for (int b = 0; b < branchCount; b++)
            {
                Vector2 branchOffset = new Vector2((b - (branchCount - 1f) / 2f) * 2.2f, 1f);
                LocationMapNode previous = StartNode;
                int branchLength = Mathf.Min(nodesPerBranch, intermediateCount - nodeIndex + 1);
                for (int n = 0; n < branchLength && nodeIndex < count - 1; n++, nodeIndex++)
                {
                    bool isElite = random.NextDouble() < 0.3f;
                    bool isRecovery = random.NextDouble() < 0.2f && !isElite;
                    RoomRouteType type = isElite ? RoomRouteType.Elite :
                        isRecovery ? RoomRouteType.Recovery : RoomRouteType.Battle;
                    string title = type == RoomRouteType.Elite ? "ELITE COMBAT" :
                        type == RoomRouteType.Recovery ? "SANCTUARY" : "RIFT PATH";
                    Vector2 pos = branchOffset + new Vector2(n * 1.6f, random.Next(-1, 2) * 0.8f);
                    var node = AddNode($"node_{nodeIndex}", title, type, pos);
                    previous.Connections.Add(node.Id);
                    previous = node;
                }
                // Last node of branch connects to boss.
                if (previous != StartNode)
                    previous.Connections.Add("boss");
            }

            // Boss node.
            BossNode = AddNode("boss", "RIFT WARDEN", RoomRouteType.Battle, new Vector2(0f, -2.5f), isBoss: true);

            // Ensure every intermediate node has at least one outgoing connection (to boss if nothing else).
            foreach (LocationMapNode node in nodes)
            {
                if (node.Id == "start" || node.Id == "boss") continue;
                if (node.Connections.Count == 0)
                    node.Connections.Add("boss");
            }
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
