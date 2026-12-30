using System;
using UnityEngine;

namespace CubeRift
{
    internal enum SquadKind { Patrol, Convoy, Pincer, Crossfire }

    // One immutable choice for the room, also used to preview a route before committing to it.
    internal readonly struct RoomPlan
    {
        internal readonly ArenaTemplateKind Arena;
        internal readonly SquadKind Squad;

        internal RoomPlan(ArenaTemplateKind arena, SquadKind squad)
        {
            Arena = arena;
            Squad = squad;
        }

        internal static RoomPlan Choose(int seed, int room, int rooms, int location,
            RoomRouteType route, ArenaTemplateKind previous, SquadKind previousSquad)
        {
            // Reserve the open court for the boss, excluding it immediately before the boss.
            if (room == rooms) return new RoomPlan(ArenaTemplateKind.RingCourt, SquadKind.Patrol);
            if (room == 1 && location == 1)
                return new RoomPlan(ArenaTemplateBuilder.Select(seed), SquadKind.Patrol);

            var layouts = new System.Random(seed ^ 0x41C651A);
            var options = new ArenaTemplateKind[4];
            int length = 0;
            for (int i=0; i<options.Length; ++i)
            {
                var layout = (ArenaTemplateKind)i;
                if (layout == previous || (room == rooms-1 && layout == ArenaTemplateKind.RingCourt)) continue;
                options[length++] = layout;
            }
            var arena = options[layouts.Next(length)];
            int count = RoomRouteOption.SquadSize(route,room,location);
            if (count < 2 || room == 1 && count == 2) return new RoomPlan(arena,SquadKind.Patrol);
            if (location == 1 && room == 2 && route == RoomRouteType.Elite)
                return new RoomPlan(arena,SquadKind.Convoy);

            // The citadel's pillars break up the two shooting lanes. A proper
            // crossfire also needs a third fighter to guard the short approach.
            bool crossfire = count >= 3 && arena != ArenaTemplateKind.Citadel;
            var squads = new System.Random(seed ^ (route == RoomRouteType.Elite ? 0x7538E9 : 0x57AC413));
            int choices = crossfire ? 3 : 2;
            int excluded = (int)previousSquad;
            bool skip = excluded > 0 && excluded <= choices;
            int pick = 1 + squads.Next(skip ? choices - 1 : choices);
            if (skip && pick >= excluded) ++pick;
            return new RoomPlan(arena, (SquadKind)pick);
        }

        internal EnemyArchetype Fighter(int index, int count, bool nether)
        {
            if (index == count - 1)
                return Squad == SquadKind.Convoy
                    ? (nether ? EnemyArchetype.DemonBrute : EnemyArchetype.OrcBrute)
                    : EnemyArchetype.OrcGuard;
            if (index == 0)
                return Squad == SquadKind.Convoy ? EnemyArchetype.ShieldSupport
                    : Squad == SquadKind.Pincer ? EnemyArchetype.Flanker : EnemyArchetype.DemonCaster;
            if (index == 1 && Squad == SquadKind.Crossfire) return EnemyArchetype.DemonCaster;
            return index%3 == 2 && count >= 5 ? EnemyArchetype.DemonCaster : EnemyArchetype.OrcGuard;
        }

        // Eight slots are capacity, not a change to the squad-size or elite rolls.
        internal const int Capacity = 8;
        internal static Vector3 Front => new Vector3(0,.08f,-1.6f);

        internal Vector3 Patrol(int index, bool planned)
        {
            float side = index%2 == 0 ? -1f : 1f;
            switch (index / 2)
            {
                case 0:
                    float inner = planned && Arena == ArenaTemplateKind.SplitGallery ? 1.3f : 3.5f;
                    return new Vector3(side*inner,.08f,-2.5f);
                case 1:
                    if (planned && Arena == ArenaTemplateKind.Citadel)
                        return new Vector3(side*3.85f,.08f,.18f);
                    return new Vector3(side*7f,.08f,1f);
                case 2:
                    float rear = planned && Arena == ArenaTemplateKind.Citadel ? 3.8f : 4.5f;
                    return new Vector3(side*rear,.08f,planned ? -7.95f : -7f);
                default:
                    return new Vector3(side*(planned ? 8.55f : 8f),.08f,6f);
            }
        }

        // Match the flank and the ranged pair to the clear lanes of this room.
        // Mirroring the pincer never consumes a draw from the encounter RNG.
        internal Vector3 Position(int index, int count, int seed)
        {
            if (Squad == SquadKind.Patrol) return Patrol(index,true);
            if (index == count-1) return Front;
            bool gallery = Arena == ArenaTemplateKind.SplitGallery;
            bool ring = Arena == ArenaTemplateKind.RingCourt;
            float lane = gallery ? 7.65f : ring ? 9.5f : 8.85f;
            if (index == 0 && Squad == SquadKind.Pincer)
            {
                return new Vector3((seed & 1) == 0 ? lane : -lane,.08f,.1f);
            }
            if (index == 0 && Squad == SquadKind.Convoy)
                return new Vector3(gallery ? -1.95f : ring ? -2.45f : -3.86f,
                    .08f,-6.35f);
            if (index <= 1 && Squad == SquadKind.Crossfire)
            {
                float spread = gallery ? 3.05f : 5.3f;
                return new Vector3(index == 0 ? -spread : spread,.08f,-7.95f);
            }
            if (index == 1) return new Vector3(1.15f,.08f,.35f);

            // Additional casters start at the shoulders. The guards between them
            // approach from the side passages, leaving room for the lead brute.
            if (count >= 5)
            {
                if (index == 2 || index == 5)
                {
                    float rear = Arena == ArenaTemplateKind.Crossroads ? 10.15f : lane;
                    return new Vector3(index==2 ? -rear : rear,.08f,gallery ? -6.25f : -7.3f);
                }
                if (index == 3 || index == 4)
                {
                    float side = index==3 ? 1f : -1f;
                    if (Squad == SquadKind.Pincer && (seed & 1)==0) side = -side;
                    return new Vector3(side*(ring ? 6.05f : lane),.08f,ring ? -.1f : -2.2f);
                }
            }
            if (index == 2) return new Vector3(-1.65f,.08f,-3.85f);
            return new Vector3(0,.08f,-7.3f);
        }
    }
}
