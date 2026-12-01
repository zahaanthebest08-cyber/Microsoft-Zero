MissionResumeRcTests
 · CS
using System.Linq;
using NUnit.Framework;
using UnityEngine;
 
// =====================================================================
// RESUME RULE
//   On relaunch the player returns to lastSafePosition, not to a live
//   position that may be mid-fall. Falling and isFalling are never saved.
//   Saved: position, health, lootPickedUp, chestsOpened, enemiesDefeated.
//   Not saved: timers, camera shake, input buffer, engagedEnemies, Score
//   (Score = enemiesDefeated.Count * 100, so it comes back by itself).
//   Restore must run AFTER Awake() so it overwrites the chest defaults.
//
// PIT QUIT CASES (inferred from Mission Zone + Mission Beat only)
//   Fall:       RC-10, RC-17
//   Near edge:  RC-09, RC-11, RC-16, RC-18
//   Borderline: RC-12
//   Mid-jump:   RC-06 (is the bridge over a pit? unknown)
// The capture has no isNearPit / lastSafePosition columns, so expected
// resume positions for these rows are unverified. RC-06, 10, 11, 16, 17
// finish Inconclusive after the other fields pass.
//
// Test-only setup values (NOT from the capture): maxHealth = 20,
// ENEMY-12 engaged in Combat rows.
// =====================================================================
public class MissionResumeRcTests
{
    // ---------------------------------------------------------------
    // ADAPTER: these three methods are the only place that touches your
    // real API. The names below are ASSUMED. Change them to match.
    // ---------------------------------------------------------------
    enum Motion { Grounded, InCombat, OpeningChest, Jumping, Falling }
 
    static MissionStateMachine NewMission()
    {
        // TODO: create the mission the way your other tests do
        // (GameObject + AddComponent so Awake() runs).
        var go = new GameObject("Mission");
        return go.AddComponent<MissionStateMachine>();
    }
 
    static void ApplyCapture(MissionStateMachine sm, Vector3 pos, int health,
        string[] loot, string[] chests, string[] enemies, Motion motion)
    {
        // TODO: replace with your real setters / test hooks.
        sm.SetTestPosition(pos);
        sm.SetTestHealth(health);
        foreach (var id in loot) sm.PickUpLoot(id);
        foreach (var id in chests) sm.OpenChest(id);
        foreach (var id in enemies) sm.DefeatEnemy(id);
        if (motion == Motion.InCombat) sm.SetTestEngaged("ENEMY-12");
        if (motion == Motion.Falling) sm.SetTestFalling(true);
    }
 
    static MissionStateMachine QuitAndRelaunch(MissionStateMachine sm)
    {
        // TODO: use your real save + restore calls.
        var data = MissionSaveData.From(sm);
        Object.DestroyImmediate(sm.gameObject);
        var fresh = NewMission();   // Awake() has set chests to false here
        fresh.Restore(data);        // must overwrite those defaults
        return fresh;
    }
 
    // ---------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------
    static string[] Ids(string prefix, int n) =>
        Enumerable.Range(1, n).Select(i => $"{prefix}-{i:00}").ToArray();
 
    static MissionStateMachine Run(Vector3 pos, int health, int loot, int chests,
        int enemies, Motion motion)
    {
        var sm = NewMission();
        ApplyCapture(sm, pos, health, Ids("LOOT", loot), Ids("CHEST", chests),
            Ids("ENEMY", enemies), motion);
        return QuitAndRelaunch(sm);
    }
 
    static void AssertProgress(MissionStateMachine sm, int health, int loot,
        int chests, int enemies)
    {
        Assert.AreEqual(health, sm.currentHealth, "health");
        CollectionAssert.AreEquivalent(Ids("LOOT", loot), sm.lootPickedUp, "loot");
        foreach (var id in Ids("CHEST", 8))
            Assert.AreEqual(Ids("CHEST", chests).Contains(id), sm.chestsOpened[id], id);
        CollectionAssert.AreEquivalent(Ids("ENEMY", enemies), sm.enemiesDefeated, "enemies");
        Assert.AreEqual(enemies * 100, sm.Score, "score derived from enemiesDefeated");
        Assert.IsFalse(sm.isFalling, "isFalling must never be restored");
    }
 
    static void AssertPosition(MissionStateMachine sm, Vector3 expected) =>
        Assert.That(Vector3.Distance(expected, sm.playerPosition), Is.LessThan(0.001f));
 
    // ---------------------------------------------------------------
    // Normal rows: resume = quit position
    // ---------------------------------------------------------------
    [Test]
    public void RC01_Grounded_SpawnMeadow()
    {
        var p = new Vector3(-52f, 12f, 4.5f);
        var sm = Run(p, 20, 0, 0, 0, Motion.Grounded);
        AssertProgress(sm, 20, 0, 0, 0); AssertPosition(sm, p);
    }
 
    [Test]
    public void RC02_Grounded_PickedUpIronSword()
    {
        var p = new Vector3(-44.25f, 12f, 6.1f);
        var sm = Run(p, 20, 1, 0, 0, Motion.Grounded);
        AssertProgress(sm, 20, 1, 0, 0); AssertPosition(sm, p);
    }
 
    [Test]
    public void RC03_InCombat_MeadowFence()
    {
        var p = new Vector3(-33.8f, 12f, 9.4f);
        var sm = Run(p, 15, 1, 0, 1, Motion.InCombat);
        AssertProgress(sm, 15, 1, 0, 1); AssertPosition(sm, p);
    }
 
    [Test]
    public void RC04_OpeningChest_ChestStaysOpened()
    {
        var p = new Vector3(-24.6f, 12f, 11.2f);
        var sm = Run(p, 15, 1, 1, 2, Motion.OpeningChest);
        AssertProgress(sm, 15, 1, 1, 2); AssertPosition(sm, p);
    }
 
    [Test]
    public void RC05_Grounded_RopeBridgeStart()
    {
        var p = new Vector3(-16.4f, 18f, 12.75f);
        var sm = Run(p, 17, 2, 1, 2, Motion.Grounded);
        AssertProgress(sm, 17, 2, 1, 2); AssertPosition(sm, p);
    }
 
    [Test, Category("PitQuit"), Category("RequiresAdditionalData")]
    public void RC06_PitQuit_MidJump_BridgeDeck()
    {
        var p = new Vector3(8.35f, 19.35f, 14.2f);
        var sm = Run(p, 17, 3, 1, 2, Motion.Jumping);
        AssertProgress(sm, 17, 3, 1, 2);
        // RC-06: mid-jump on bridge deck; resume position not captured.
        Assert.Inconclusive("RC-06: resume position not captured; unknown if bridge crosses a pit.");
    }
 
    [Test]
    public void RC07_InCombat_SkeletonArcher()
    {
        var p = new Vector3(31.1f, 18f, 16.8f);
        var sm = Run(p, 11, 3, 1, 3, Motion.InCombat);
        AssertProgress(sm, 11, 3, 1, 3); AssertPosition(sm, p);
    }
 
    [Test]
    public void RC08_Grounded_FarEndOfBridge()
    {
        var p = new Vector3(46.5f, 18f, 19.3f);
        var sm = Run(p, 14, 4, 2, 4, Motion.Grounded);
        AssertProgress(sm, 14, 4, 2, 4); AssertPosition(sm, p);
    }
 
    // ---------------------------------------------------------------
    // Pit cases
    // ---------------------------------------------------------------
    [Test, Category("PitQuit"), Category("RequiresAdditionalData")]
    public void RC09_PitQuit_NearEdge_LedgePath()
    {
        var p = new Vector3(56.2f, 10f, 21.9f);
        var sm = Run(p, 14, 4, 2, 4, Motion.Grounded);
        AssertProgress(sm, 14, 4, 2, 4); AssertPosition(sm, p);
        Assert.Inconclusive("RC-09: capture lacks isNearPit/lastSafePosition. Resume point assumed = quit position (56.2, 10, 21.9); unverified for a ledge-path quit.");
    }
 
    [Test, Category("PitQuit"), Category("RequiresAdditionalData")]
    public void RC10_PitQuit_Fall_PitALedge()
    {
        var fall = new Vector3(66.75f, -6.4f, 23.1f);
        var sm = Run(fall, 14, 4, 2, 4, Motion.Falling);
        AssertProgress(sm, 14, 4, 2, 4);
        Assert.AreNotEqual(Phase.Falling, sm.Phase, "must not resume mid-fall");
        Assert.Greater(Vector3.Distance(fall, sm.playerPosition), 0.5f,
            "must resume at last safe position, not the fall position");
        Assert.Inconclusive("RC-10: Falling. Resume must be the last safe position before the fall, not (66.75, -6.4, 23.1). Safe position not captured.");
    }
 
    [Test, Category("PitQuit"), Category("RequiresAdditionalData")]
    public void RC11_PitQuit_NearEdge_CombatPitAFarLedge()
    {
        var p = new Vector3(88.4f, 10f, 25.6f);
        var sm = Run(p, 9, 5, 2, 4, Motion.InCombat);
        AssertProgress(sm, 9, 5, 2, 4);
        Assert.Inconclusive("RC-11: combat on Pit A far ledge. Knockback risk; lastSafePosition not captured.");
    }
 
    [Test, Category("PitQuit")]
    public void RC12_PitQuit_Borderline_MineshaftEntrance()
    {
        var p = new Vector3(97.3f, 4f, 31.5f);
        var sm = Run(p, 13, 5, 2, 5, Motion.Grounded);
        AssertProgress(sm, 13, 5, 2, 5); AssertPosition(sm, p);
    }
 
    [Test]
    public void RC13_OpeningChest_MineshaftChest()
    {
        var p = new Vector3(104.8f, 3f, 38.2f);
        var sm = Run(p, 13, 5, 3, 5, Motion.OpeningChest);
        AssertProgress(sm, 13, 5, 3, 5); AssertPosition(sm, p);
    }
 
    [Test]
    public void RC14_InCombat_CaveSpiders()
    {
        var p = new Vector3(112.6f, 2.5f, 44.75f);
        var sm = Run(p, 8, 6, 3, 6, Motion.InCombat);
        AssertProgress(sm, 8, 6, 3, 6); AssertPosition(sm, p);
    }
 
    [Test]
    public void RC15_Grounded_LowerMineshaftTunnel()
    {
        var p = new Vector3(126.9f, 2f, 55.4f);
        var sm = Run(p, 10, 8, 5, 9, Motion.Grounded);
        AssertProgress(sm, 10, 8, 5, 9); AssertPosition(sm, p);
    }
 
    [Test, Category("PitQuit"), Category("RequiresAdditionalData")]
    public void RC16_PitQuit_NearEdge_CombatPitBRim()
    {
        var p = new Vector3(133.4f, 4f, 63.1f);
        var sm = Run(p, 6, 8, 5, 9, Motion.InCombat);
        AssertProgress(sm, 6, 8, 5, 9);
        Assert.Inconclusive("RC-16: combat on Pit B rim. Knockback risk; lastSafePosition not captured.");
    }
 
    [Test, Category("PitQuit"), Category("RequiresAdditionalData")]
    public void RC17_PitQuit_Fall_PitB()
    {
        var fall = new Vector3(138.15f, -11.2f, 64.85f);
        var sm = Run(fall, 4, 8, 5, 9, Motion.Falling);
        AssertProgress(sm, 4, 8, 5, 9);
        Assert.AreNotEqual(Phase.Falling, sm.Phase, "must not resume mid-fall");
        Assert.Greater(Vector3.Distance(fall, sm.playerPosition), 0.5f,
            "must resume at last safe position, not the fall position");
        Assert.Inconclusive("RC-17: Falling. Resume must be the last safe position before the fall, not (138.15, -11.2, 64.85). Safe position not captured.");
    }
 
    [Test, Category("PitQuit"), Category("RequiresAdditionalData")]
    public void RC18_PitQuit_NearEdge_SteppingStones()
    {
        var p = new Vector3(146.2f, 6f, 70.3f);
        var sm = Run(p, 9, 9, 6, 10, Motion.Grounded);
        AssertProgress(sm, 9, 9, 6, 10); AssertPosition(sm, p);
        Assert.Inconclusive("RC-18: stepping stones past Pit B. Resume point assumed = quit position (146.2, 6, 70.3); unverified.");
    }
 
    [Test]
    public void RC19_OpeningChest_AntechamberChest()
    {
        var p = new Vector3(158.75f, 5.5f, 78.6f);
        var sm = Run(p, 9, 9, 7, 10, Motion.OpeningChest);
        AssertProgress(sm, 9, 9, 7, 10); AssertPosition(sm, p);
    }
 
    [Test]
    public void RC20_InCombat_BossCavern()
    {
        var p = new Vector3(171.4f, 5f, 85.2f);
        var sm = Run(p, 7, 10, 8, 11, Motion.InCombat);
        AssertProgress(sm, 7, 10, 8, 11); AssertPosition(sm, p);
    }
}
 
