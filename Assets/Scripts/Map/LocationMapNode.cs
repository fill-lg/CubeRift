using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>One node in the location map graph: a room the player can travel to.</summary>
    [Serializable]
    public sealed class LocationMapNode
    {
        public string Id;
        public string Title;
        public RoomRouteType Type;
        public Vector2 Position;
        public bool Unlocked;
        public bool Visited;
        public bool IsCurrent;
        public bool IsBoss;
        public readonly List<string> Connections = new List<string>();

        public LocationMapNode(string id, string title, RoomRouteType type, Vector2 position,
            bool unlocked = false, bool visited = false, bool isCurrent = false, bool isBoss = false)
        {
            Id = id;
            Title = title;
            Type = type;
            Position = position;
            Unlocked = unlocked;
            Visited = visited;
            IsCurrent = isCurrent;
            IsBoss = isBoss;
        }

        public bool CanTravelTo(LocationMapNode target)
        {
            return target != null && target.Unlocked && Connections.Contains(target.Id);
        }
    }
}
