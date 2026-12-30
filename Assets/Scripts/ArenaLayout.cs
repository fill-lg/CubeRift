using UnityEngine;

namespace CubeRift
{
    // One source of dimensions for floor tiles, solid cover, decoration and trap placement.
    // Width is measured between the inside faces of the walls. Z and the exit never move.
    internal sealed partial class ArenaLayout
    {
        internal readonly struct Block
        {
            internal readonly Vector3 Center;
            internal readonly float Width, Depth;

            internal Block(float x, float z, float width, float depth)
            {
                Center = new Vector3(x,0,z);
                Width = width;
                Depth = depth;
            }

            internal bool Overlaps(Vector3 point, float radius)
            {
                float dx = Mathf.Max(0, Mathf.Abs(point.x-Center.x) - Width*.5f);
                float dz = Mathf.Max(0, Mathf.Abs(point.z-Center.z) - Depth*.5f);
                return dx*dx + dz*dz <= radius*radius;
            }
        }

        internal readonly int Width;
        internal readonly Block[] Main, Rails;
        internal int Extension => (Width-25)/2;
        internal bool Expanded => Width > 25;

        private ArenaLayout(int width, Block[] main, Block[] rails = null)
        {
            Width = width;
            Main = main;
            Rails = rails ?? System.Array.Empty<Block>();
        }

        internal bool Clear(Vector3 point, float radius)
        {
            foreach (var piece in Main) if (piece.Overlaps(point,radius)) return false;
            foreach (var piece in Rails) if (piece.Overlaps(point,radius)) return false;
            return true;
        }

        internal static ArenaLayout Choose(ArenaTemplateKind kind, bool expanded, System.Random random)
        {
            switch (kind)
            {
                case ArenaTemplateKind.RingCourt: return expanded ? RingCourt : BossCourt;
                case ArenaTemplateKind.Crossroads: return expanded ? Crossroads : OldCrossroads;
                case ArenaTemplateKind.SplitGallery: return SplitGallery;
                case ArenaTemplateKind.Citadel:
                    // Keep the original scenery draw, including in checkpoints that
                    // share the scenery and encounter RNG.
                    int variant = random.Next(3);
                    if (!expanded) return OldCitadels[variant];
                    return variant == 0 ? CitadelA : variant == 1 ? CitadelB : CitadelC;
                default: throw new System.ArgumentOutOfRangeException(nameof(kind));
            }
        }

        // Boss reach, eruptions and revision-zero routes use the original 25 m shell.
        private static readonly ArenaLayout BossCourt = new ArenaLayout(25, new[] {
            new Block(-10.4f,-8.6f,1.4f,1.4f), new Block(10.4f,-8.6f,1.4f,1.4f),
            new Block(-10.4f,8.6f,1.4f,1.4f), new Block(10.4f,8.6f,1.4f,1.4f)
        }, new[] {
            new Block(-4.2f,-4.7f,2,.7f), new Block(-5.8f,-3.8f,.7f,1.8f),
            new Block(4.2f,-4.7f,2,.7f), new Block(-5.8f,3.8f,.7f,1.8f),
            new Block(-4.2f,4.7f,2,.7f), new Block(5.8f,-3.8f,.7f,1.8f),
            new Block(4.2f,4.7f,2,.7f), new Block(5.8f,3.8f,.7f,1.8f)
        });

        private static readonly ArenaLayout OldCrossroads = new ArenaLayout(25, new[] {
            new Block(-6,-4.4f,2.2f,1.4f), new Block(6,-4.4f,2.2f,1.4f),
            new Block(-6,3.7f,2.2f,1.4f), new Block(6,3.7f,2.2f,1.4f)
        });

        private static Block Pillar(int x, int z) => new Block(x,z,1.75f,1.75f);

        private static readonly ArenaLayout[] OldCitadels = {
            new ArenaLayout(25,new[] { Pillar(-10,-9), Pillar(10,-9), Pillar(-10,8), Pillar(10,8) }),
            new ArenaLayout(25,new[] { Pillar(-8,-7), Pillar(8,-7), Pillar(-10,5), Pillar(10,5),
                Pillar(-6,1), Pillar(6,1) }),
            new ArenaLayout(25,new[] { Pillar(-10,-4), Pillar(10,-4), Pillar(-7,8), Pillar(7,8),
                Pillar(-6,-9), Pillar(6,-9) })
        };
    }
}
