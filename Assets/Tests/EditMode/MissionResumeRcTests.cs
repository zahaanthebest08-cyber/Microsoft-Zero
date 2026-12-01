using System.Collections.Generic;
using System.IO;
using System.Linq;
using Minecraft.Mission.Platform;
using Minecraft.Mission.Save;
using NUnit.Framework;
using UnityEngine;

// =====================================================================
// RESUME RULE
//   Quit -> save -> relaunch -> restore. All 5 fields must match the capture:
//   player_position, health, loot_picked_up, chests_opened, enemies_defeated.
//   Falling rows (RC-10, RC-17) resume at an SRP (SRP-01..SRP-06), never mid-fall.
//   Every other row resumes at its captured position.
//
// DECISION (confirm it): RC-06, 09, 11, 12, 16, 18 are pit-related but not falling.
//   The capture has no safe-position data for them, so they resume at the captured
//   position. They PASS under that decision, not because the position was verified.
//
// Test-only setup values (NOT from the capture): maxHealth = 20, ENEMY-12 engaged in
// InCombat rows. Cases come from ResumeCase.All, the same list the menu uses.
// =====================================================================
public class MissionResumeRcTests
{
    private string _dir;

    [SetUp]
    public void SetUp()
    {
        _dir = Path.Combine(Path.GetTempPath(), "mission_rc_tests_" + System.Guid.NewGuid().ToString("N"));
        SavePlatform.SaveDirectory = _dir;
    }

    [TearDown]
    public void TearDown()
    {
        SavePlatform.SaveDirectory = null;
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    // ---------------------------------------------------------------
    // ADAPTER: the only place that touches raw MissionStateMachine setters.
    // These names are ASSUMED. Change them to match the real class.
    // ---------------------------------------------------------------
    private static MissionStateMachine NewMission()
    {
        var go = new GameObject("Mission");
        return go.AddComponent<MissionStateMachine>();   // Awake() runs here
    }

    private static void ApplyCapture(MissionStateMachine sm, ResumeCase c)
    {
        sm.SetTestPosition(c.Position);
        sm.SetTestHealth(c.Health);
        foreach (string id in c.LootIds) sm.PickUpLoot(id);
        foreach (string id in c.ChestIds) sm.OpenChest(id);
        foreach (string id in c.EnemyIds) sm.DefeatEnemy(id);
        if (c.Motion == ResumeMotion.InCombat) sm.SetTestEngaged("ENEMY-12");
        if (c.Motion == ResumeMotion.Falling) sm.SetTestFalling(true);
        else sm.SetTestLastSafe(c.Position);
    }

    private static MissionStateMachine QuitAndRelaunch(MissionStateMachine sm)
    {
        MissionSaveStore.Save(MissionSaveMapper.Capture(sm));
        Object.DestroyImmediate(sm.gameObject);

        MissionStateMachine fresh = NewMission();         // chests are false again here
        Assert.IsTrue(MissionSaveStore.TryLoad(out MissionSaveData data), "save must load");
        MissionSaveMapper.Apply(fresh, data);             // overwrites the defaults
        return fresh;
    }

    // ---------------------------------------------------------------
    public static IEnumerable<TestCaseData> Cases()
    {
        foreach (ResumeCase c in ResumeCase.All)
        {
            TestCaseData data = new TestCaseData(c).SetName(c.Id);
            if (c.IsPit) data.SetCategory("PitQuit");
            yield return data;
        }
    }

    [TestCaseSource(nameof(Cases))]
    public void QuitAndRelaunch_ResumesAtTheExactMoment(ResumeCase c)
    {
        bool falling = c.Motion == ResumeMotion.Falling;
        if (falling)
        {
            Assert.IsTrue(SafeResumePoints.IsConfigured,
                "SRP-01..SRP-06 coordinates are not filled in (SafeResumePoints.All). Cannot verify pit-fall rows.");
        }

        MissionStateMachine sm = NewMission();
        ApplyCapture(sm, c);
        sm = QuitAndRelaunch(sm);

        // field 2: health
        Assert.AreEqual(c.Health, sm.currentHealth, "health");

        // field 3: loot, by ID
        CollectionAssert.AreEquivalent(c.LootIds, sm.lootPickedUp, "loot_picked_up");

        // field 4: chests, by ID, all 8 checked (opened stay open, others stay closed)
        for (int i = 1; i <= 8; i++)
        {
            string id = $"CHEST-{i:00}";
            Assert.AreEqual(c.ChestIds.Contains(id), sm.chestsOpened[id], id);
        }

        // field 5: enemies, by ID
        CollectionAssert.AreEquivalent(c.EnemyIds, sm.enemiesDefeated, "enemies_defeated");

        // derived, never saved
        Assert.AreEqual(c.EnemyIds.Length * 100, sm.Score, "Score is derived from enemiesDefeated");

        // field 1: position
        if (falling)
        {
            Assert.IsTrue(SafeResumePoints.IsSrp(sm.playerPosition), "must resume at an SRP");
            Assert.Less(Vector3.Distance(SafeResumePoints.NearestTo(c.Position).Position, sm.playerPosition),
                0.001f, "must be the SRP chosen by the pit rule");
        }
        else
        {
            Assert.Less(Vector3.Distance(c.Position, sm.playerPosition), 0.001f, "player_position");
        }

        // never resume mid-fall
        Assert.IsFalse(sm.isFalling, "isFalling must never be restored");
        Assert.AreNotEqual(Phase.Falling, sm.Phase, "must not resume in the Falling phase");

        Object.DestroyImmediate(sm.gameObject);
    }
}
