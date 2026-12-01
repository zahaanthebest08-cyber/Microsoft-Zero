using System.Linq;
using Minecraft.Mission.Save;
using NUnit.Framework;
using UnityEngine;

public class ResumeMenuPlayModeTests
{
    private GameObject _root;
    private MissionStateMachine _mission;
    private ResumeMenu _menu;

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("ResumeMenuTest");
        _mission = _root.AddComponent<MissionStateMachine>();   // Awake() runs here
        _menu = _root.AddComponent<ResumeMenu>();
        _menu.Init(_mission);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
    }

    [Test]
    public void Menu_ListsExactly20Entries_RC01ToRC20_InOrder()
    {
        string[] expected = Enumerable.Range(1, 20).Select(i => $"RC-{i:00}").ToArray();
        CollectionAssert.AreEqual(expected, _menu.Entries.Select(c => c.Id).ToArray());
    }

    [Test]
    public void Continue_WithNothingSelected_DoesNothing()
    {
        Assert.IsFalse(_menu.Continue());
        StringAssert.Contains("Pick a quit moment", _menu.Status);
    }

    [Test]
    public void Continue_RC13_RestoresThatMomentNotTheStart()
    {
        _menu.Select("RC-13");
        Assert.IsTrue(_menu.Continue(), _menu.Status);

        Assert.AreEqual(13, _mission.currentHealth);
        Assert.AreEqual(5, _mission.lootPickedUp.Count);
        Assert.IsTrue(_mission.chestsOpened["CHEST-03"]);
        Assert.IsFalse(_mission.chestsOpened["CHEST-04"]);
        Assert.AreEqual(5, _mission.enemiesDefeated.Count);
        Assert.Less(Vector3.Distance(new Vector3(104.8f, 3f, 38.2f), _mission.playerPosition), 0.001f);
    }

    [Test]
    public void Continue_RC10_PitFall_LandsOnAnSrp_NotMidFall()
    {
        Assert.IsTrue(SafeResumePoints.IsConfigured,
            "SRP-01..SRP-06 coordinates are not filled in (SafeResumePoints.All).");

        _menu.Select("RC-10");
        Assert.IsTrue(_menu.Continue(), _menu.Status);

        Assert.IsTrue(SafeResumePoints.IsSrp(_mission.playerPosition), "must stand at an SRP");
        Assert.IsFalse(_mission.isFalling);
        Assert.AreNotEqual(Phase.Falling, _mission.Phase);
    }
}
