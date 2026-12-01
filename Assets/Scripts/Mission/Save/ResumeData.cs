using System;
using System.Linq;
using UnityEngine;

namespace Minecraft.Mission.Save
{
    public enum ResumeMotion { Grounded, InCombat, OpeningChest, Jumping, Falling }

    /// <summary>
    /// Safe resume points SRP-01 to SRP-06, defined by Ines Delacroix.
    /// The coordinates are NOT filled in: they were not in the brief or the QA doc.
    /// Until all six are set, anything that needs one throws a clear error.
    /// Do not guess them.
    /// </summary>
    public static class SafeResumePoints
    {
        public struct Point
        {
            public string Id;
            public Vector3 Position;
            public Point(string id, Vector3 position) { Id = id; Position = position; }
        }

        private static readonly Vector3 Unset = new Vector3(float.NaN, float.NaN, float.NaN);

        // TODO: replace each Unset with Ines Delacroix's coordinates.
        public static readonly Point[] All =
        {
            new Point("SRP-01", Unset),
            new Point("SRP-02", Unset),
            new Point("SRP-03", Unset),
            new Point("SRP-04", Unset),
            new Point("SRP-05", Unset),
            new Point("SRP-06", Unset),
        };

        public static bool IsConfigured => All.All(p => IsFinite(p.Position));

        /// <summary>
        /// PIT RULE (my default, confirm it): a fall resumes at the SRP nearest to the
        /// fall position, measured on the horizontal (x, z) plane so depth into the pit
        /// does not matter.
        /// </summary>
        public static Point NearestTo(Vector3 from)
        {
            RequireConfigured();
            Point best = All[0];
            float bestDistance = Horizontal(from, best.Position);
            for (int i = 1; i < All.Length; i++)
            {
                float d = Horizontal(from, All[i].Position);
                if (d < bestDistance) { best = All[i]; bestDistance = d; }
            }
            return best;
        }

        public static bool IsSrp(Vector3 position)
        {
            RequireConfigured();
            return All.Any(p => Vector3.Distance(p.Position, position) < 0.001f);
        }

        private static float Horizontal(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static bool IsFinite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z);

        private static void RequireConfigured()
        {
            if (!IsConfigured)
            {
                throw new InvalidOperationException(
                    "SRP-01..SRP-06 coordinates are not filled in (SafeResumePoints.All). " +
                    "Get them from Ines Delacroix. Do not guess.");
            }
        }
    }

    /// <summary>
    /// One quit moment from the Mission Slice Quit Moments Capture.
    /// The menu and the tests both read this list, so labels cannot drift apart.
    /// </summary>
    public sealed class ResumeCase
    {
        public string Id { get; }
        public string Zone { get; }
        public ResumeMotion Motion { get; }
        public Vector3 Position { get; }
        public int Health { get; }
        public int Loot { get; }
        public int Chests { get; }
        public int Enemies { get; }
        public string Beat { get; }
        public bool IsPit { get; }   // pit-related, tagged PitQuit in the tests

        public string[] LootIds => Ids("LOOT", Loot);
        public string[] ChestIds => Ids("CHEST", Chests);
        public string[] EnemyIds => Ids("ENEMY", Enemies);

        private ResumeCase(string id, string zone, ResumeMotion motion, float x, float y, float z,
            int health, int loot, int chests, int enemies, string beat, bool isPit)
        {
            Id = id; Zone = zone; Motion = motion; Position = new Vector3(x, y, z);
            Health = health; Loot = loot; Chests = chests; Enemies = enemies;
            Beat = beat; IsPit = isPit;
        }

        private static string[] Ids(string prefix, int n) =>
            Enumerable.Range(1, n).Select(i => $"{prefix}-{i:00}").ToArray();

        /// <summary>
        /// The save data the menu applies on Continue. Falling cases resume at an SRP.
        /// Every other case resumes at its captured position. DECISION (confirm it):
        /// grounded and combat pit rows (RC-09, 11, 16, 18) and RC-06 resume at the
        /// captured position, because the capture has no safe-position data for them.
        /// </summary>
        public static MissionSaveData BuildSaveData(ResumeCase c)
        {
            return new MissionSaveData
            {
                resumePosition = c.Motion == ResumeMotion.Falling
                    ? SafeResumePoints.NearestTo(c.Position).Position
                    : c.Position,
                health = c.Health,
                loot = c.LootIds,
                chestsOpened = c.ChestIds,
                enemies = c.EnemyIds,
                objective = ""   // TODO: set if the objective is a stored field
            };
        }

        public static readonly ResumeCase[] All =
        {
            new ResumeCase("RC-01", "Spawn Meadow", ResumeMotion.Grounded,     -52f,     12f,    4.5f,   20, 0,  0, 0,  "Standing at spawn just after the mission intro", false),
            new ResumeCase("RC-02", "Spawn Meadow", ResumeMotion.Grounded,     -44.25f,  12f,    6.1f,   20, 1,  0, 0,  "Picking up the iron sword by the spawn campfire", false),
            new ResumeCase("RC-03", "Spawn Meadow", ResumeMotion.InCombat,     -33.8f,   12f,    9.4f,   15, 1,  0, 1,  "Fighting the second zombie at the meadow fence", false),
            new ResumeCase("RC-04", "Spawn Meadow", ResumeMotion.OpeningChest, -24.6f,   12f,    11.2f,  15, 1,  1, 2,  "Opening the meadow supply chest by the windmill", false),
            new ResumeCase("RC-05", "Rope Bridge",  ResumeMotion.Grounded,     -16.4f,   18f,    12.75f, 17, 2,  1, 2,  "Stepping onto the rope bridge after the meadow chest", false),
            new ResumeCase("RC-06", "Rope Bridge",  ResumeMotion.Jumping,      8.35f,    19.35f, 14.2f,  17, 3,  1, 2,  "Jumping over the rope knot on the bridge deck", true),
            new ResumeCase("RC-07", "Rope Bridge",  ResumeMotion.InCombat,     31.1f,    18f,    16.8f,  11, 3,  1, 3,  "Fighting the skeleton archer below the far bridge tower", false),
            new ResumeCase("RC-08", "Rope Bridge",  ResumeMotion.Grounded,     46.5f,    18f,    19.3f,  14, 4,  2, 4,  "Standing at the far end of the rope bridge after the tower chest", false),
            new ResumeCase("RC-09", "Pit A",        ResumeMotion.Grounded,     56.2f,    10f,    21.9f,  14, 4,  2, 4,  "Walking down the ledge path toward Pit A", true),
            new ResumeCase("RC-10", "Pit A",        ResumeMotion.Falling,      66.75f,   -6.4f,  23.1f,  14, 4,  2, 4,  "Fell off the Pit A ledge path while dodging the creeper", true),
            new ResumeCase("RC-11", "Pit A",        ResumeMotion.InCombat,     88.4f,    10f,    25.6f,  9,  5,  2, 4,  "Fighting the creeper on the Pit A far ledge", true),
            new ResumeCase("RC-12", "Mineshaft",    ResumeMotion.Grounded,     97.3f,    4f,     31.5f,  13, 5,  2, 5,  "Entering the mineshaft past the Pit A far ledge", true),
            new ResumeCase("RC-13", "Mineshaft",    ResumeMotion.OpeningChest, 104.8f,   3f,     38.2f,  13, 5,  3, 5,  "Opening the first chest in the mineshaft", false),
            new ResumeCase("RC-14", "Mineshaft",    ResumeMotion.InCombat,     112.6f,   2.5f,   44.75f, 8,  6,  3, 6,  "Fighting two cave spiders by the mine cart rails", false),
            new ResumeCase("RC-15", "Mineshaft",    ResumeMotion.Grounded,     126.9f,   2f,     55.4f,  10, 8,  5, 9,  "Walking out of the lower mineshaft tunnel after the second and third chests", false),
            new ResumeCase("RC-16", "Pit B",        ResumeMotion.InCombat,     133.4f,   4f,     63.1f,  6,  8,  5, 9,  "Fighting the zombie guard on the Pit B rim", true),
            new ResumeCase("RC-17", "Pit B",        ResumeMotion.Falling,      138.15f,  -11.2f, 64.85f, 4,  8,  5, 9,  "Knocked into Pit B by the zombie guard's hit", true),
            new ResumeCase("RC-18", "Pit B",        ResumeMotion.Grounded,     146.2f,   6f,     70.3f,  9,  9,  6, 10, "Crossing the stepping stones past Pit B after the rim chest", true),
            new ResumeCase("RC-19", "Boss Cavern",  ResumeMotion.OpeningChest, 158.75f,  5.5f,   78.6f,  9,  9,  7, 10, "Opening the antechamber chest at the Boss Cavern gate", false),
            new ResumeCase("RC-20", "Boss Cavern",  ResumeMotion.InCombat,     171.4f,   5f,     85.2f,  7,  10, 8, 11, "Fighting the second boss guard inside the Boss Cavern", false),
        };
    }
}
