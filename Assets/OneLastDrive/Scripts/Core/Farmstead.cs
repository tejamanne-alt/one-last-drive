using System.Collections.Generic;

namespace OneLastDrive.Core
{
    /// <summary>
    /// A farmstead laid out as real ones in Illinois and Oklahoma are (owner, 29 Nov 2026: "The buildings are also
    /// positioned at very long distances randomly. Even the farm houses are just placed randomly"):
    /// <list type="bullet">
    /// <item>the house faces the road, set back behind its front lawn, with a big shade tree or two;</item>
    /// <item>a gravel drive runs from the road past the house into the barnyard behind it;</item>
    /// <item>round the barnyard, square to the road, stand the barn, the machine shed and the grain bins in a row (in
    /// Illinois often a stave silo by the barn), with a yard light and now and then a windmill;</item>
    /// <item>a windbreak of trees runs along the back and down one side, away from the road.</item>
    /// </list>
    /// One layout for every farm: the scenery's on the section roads and along the highway, and those a level places by
    /// hand (LevelKit.Farmstead). Corn, verge grass and bushes don't grow in its yards or on its drive
    /// (<see cref="Landscape.Cleared"/>).
    /// </summary>
    public static class Farmstead
    {
        /// <summary>
        /// One thing on the farm, in the road's own frame: Along the road (metres), Out from the road's edge (metres),
        /// Yaw turned from facing the road (degrees, as Unity turns). Solid: a building or a bin, something a car hits.
        /// </summary>
        public struct Part
        {
            public string Model;
            public float Along, Out, Yaw, Scale, Phase;
            public bool Solid;
        }

        /// <summary>Ground round it, in the same frame: lawn (or gravel and cinders, for the drive and barnyard).</summary>
        public struct Ground
        {
            public float Along, Out, Radius;
            public bool Lawn;
        }

        public sealed class Plan
        {
            public readonly List<Part> Parts = new List<Part>();
            public readonly List<Ground> Grounds = new List<Ground>();
            /// <summary>How far the farm reaches along the road either way, and out from it (for the checks before it's laid).</summary>
            public float HalfAlong = 70f, Depth = 112f;
        }

        /// <summary>The farm's plan, from a random sequence of its own. corn: Illinois (more bins, a silo, fewer windmills).</summary>
        public static Plan Layout(Rng rng, bool corn)
        {
            var p = new Plan();
            void Add(string model, float a, float o, float yaw = 0f, bool solid = true, float scale = 1f, float phase = 0f) =>
                p.Parts.Add(new Part { Model = model, Along = a, Out = o, Yaw = yaw, Solid = solid, Scale = scale, Phase = phase });
            void Ground(float a, float o, float r, bool lawn) => p.Grounds.Add(new Ground { Along = a, Out = o, Radius = r, Lawn = lawn });

            // Which side of the house the drive runs, and so where the barnyard sits.
            float side = rng.Chance(0.5f) ? 1f : -1f;
            float driveA = side * 13f;

            // The house and its front lawn, with a shade tree or two by the road.
            Add("farmhouse", 0f, 24f);
            Ground(0f, 18f, 22f, true);
            Add("tree_cottonwood", -side * 14f, 10f + rng.Range(-2f, 2f), rng.Range(0f, 360f), false, rng.Range(1.1f, 1.4f));
            if (rng.Chance(0.6f)) Add("tree_cottonwood", side * 3f, 6f + rng.Range(-1.5f, 1.5f), rng.Range(0f, 360f), false, rng.Range(0.95f, 1.25f));

            // The drive, from the road's edge past the house into the barnyard.
            for (float o = 0f; o <= 58f; o += 4f) Ground(driveA, o, 5.5f, false);   // (a disc's edge fades over 8 m)
            Ground(driveA + side * 16f, 64f, 24f, false);

            // Round the barnyard, square to the road.
            float yardA = driveA + side * 16f;
            Add("barn", yardA + side * 22f, 70f, rng.Chance(0.5f) ? 0f : 90f);
            Add("machine_shed", yardA - side * 24f, 78f, 90f);
            int bins = 1 + (int)(rng.Value() * (corn ? 3.99f : 2.5f));
            for (int b = 0; b < bins; b++)
                Add("grain_bin", yardA + side * (4f + b * 11f), 46f, rng.Range(0f, 360f), true, rng.Range(0.9f, 1.1f));
            if (corn && rng.Chance(0.6f)) Add("stave_silo", yardA + side * 36f, 58f, rng.Range(0f, 360f));
            if (rng.Chance(corn ? 0.3f : 0.7f)) Add("windmill", yardA - side * 8f, 92f, 0f, true, 1f, rng.Value());
            Add("yard_light", yardA - side * 4f, 60f, 0f, false);

            // The windbreak: two staggered rows along the back, one down the far side.
            float step = corn ? 8f : 11f;
            for (float a = -64f; a <= 64f; a += step)
                for (int row = 0; row < 2; row++)
                    Add(rng.Chance(corn ? 0.1f : 0.5f) ? "tree_dead" : "tree_cottonwood",
                        a + row * 4f + rng.Range(-1.5f, 1.5f), 102f + row * 7f + rng.Range(-1f, 1f), rng.Range(0f, 360f), false, rng.Range(0.85f, 1.3f));
            for (float o = 40f; o <= 96f; o += step + 1f)
                Add(rng.Chance(corn ? 0.1f : 0.5f) ? "tree_dead" : "tree_cottonwood",
                    -side * 66f + rng.Range(-1.5f, 1.5f), o, rng.Range(0f, 360f), false, rng.Range(0.85f, 1.3f));
            return p;
        }
    }
}
