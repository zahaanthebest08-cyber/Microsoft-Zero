using System;
using System.IO;
using Minecraft.Mission.Platform;
using Minecraft.Mission.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class MissionSaveStoreTests
{
    private string _dir;

    [SetUp]
    public void SetUp()
    {
        _dir = Path.Combine(Path.GetTempPath(), "mission_save_tests_" + Guid.NewGuid().ToString("N"));
        SavePlatform.SaveDirectory = _dir;
    }

    [TearDown]
    public void TearDown()
    {
        SavePlatform.SaveDirectory = null;
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    private static MissionSaveData Sample(int health, int loot)
    {
        var d = new MissionSaveData
        {
            resumePosition = new Vector3(8.35f, 19.35f, 14.2f),
            health = health,
            chestsOpened = new[] { "CHEST-01" },
            enemies = new[] { "ENEMY-01", "ENEMY-02" },
            objective = "cross-the-bridge"
        };
        d.loot = new string[loot];
        for (int i = 0; i < loot; i++) d.loot[i] = $"LOOT-{i + 1:00}";
        return d;
    }

    [Test]
    public void SaveThenLoad_RoundTripsEveryField()
    {
        MissionSaveStore.Save(Sample(17, 3));

        Assert.IsTrue(MissionSaveStore.TryLoad(out var d));
        Assert.AreEqual(17, d.health);
        Assert.AreEqual(new Vector3(8.35f, 19.35f, 14.2f), d.resumePosition);
        CollectionAssert.AreEqual(new[] { "LOOT-01", "LOOT-02", "LOOT-03" }, d.loot);
        CollectionAssert.AreEqual(new[] { "CHEST-01" }, d.chestsOpened);
        CollectionAssert.AreEqual(new[] { "ENEMY-01", "ENEMY-02" }, d.enemies);
        Assert.AreEqual("cross-the-bridge", d.objective);
    }

    [Test]
    public void NoSaveFile_LoadReturnsFalse()
    {
        Assert.IsFalse(MissionSaveStore.TryLoad(out var d));
        Assert.IsNull(d);
    }

#if UNITY_EDITOR
    [Test]
    public void ShutdownMidWrite_LastGoodSaveSurvives()
    {
        MissionSaveStore.Save(Sample(14, 4));              // the last good save

        SavePlatform.SimulatedCutOffAfterBytes = 10;       // next write is cut off
        Assert.Throws<SimulatedShutdownException>(() => MissionSaveStore.Save(Sample(5, 9)));

        Assert.IsTrue(SavePlatform.Exists(SavePlatform.TempSaveFileName), "truncated temp is left behind");
        Assert.IsTrue(MissionSaveStore.TryLoad(out var d));
        Assert.AreEqual(14, d.health, "live save must be the old one");
        Assert.AreEqual(4, d.loot.Length);
    }
#endif

    [Test]
    public void LeftoverTempFile_IsIgnoredAndDeleted()
    {
        MissionSaveStore.Save(Sample(14, 4));
        SavePlatform.WriteBytes(SavePlatform.TempSaveFileName, new byte[] { 1, 2, 3, 4, 5 });

        Assert.IsTrue(MissionSaveStore.TryLoad(out var d));
        Assert.AreEqual(14, d.health);
        Assert.IsFalse(SavePlatform.Exists(SavePlatform.TempSaveFileName));
    }

    [Test]
    public void CorruptLiveFile_FailsValidation()
    {
        MissionSaveStore.Save(Sample(14, 4));
        byte[] bytes = SavePlatform.ReadBytes(SavePlatform.LiveSaveFileName);
        bytes[bytes.Length - 3] ^= 0xFF;                    // flip a byte inside the JSON
        SavePlatform.WriteBytes(SavePlatform.LiveSaveFileName, bytes);

        LogAssert.Expect(LogType.Warning, "Live save failed validation, starting fresh.");
        Assert.IsFalse(MissionSaveStore.TryLoad(out _));
    }

    [Test]
    public void TruncatedLiveFile_FailsValidation()
    {
        MissionSaveStore.Save(Sample(14, 4));
        byte[] bytes = SavePlatform.ReadBytes(SavePlatform.LiveSaveFileName);
        var cut = new byte[bytes.Length / 2];
        Array.Copy(bytes, cut, cut.Length);
        SavePlatform.WriteBytes(SavePlatform.LiveSaveFileName, cut);

        LogAssert.Expect(LogType.Warning, "Live save failed validation, starting fresh.");
        Assert.IsFalse(MissionSaveStore.TryLoad(out _));
    }

    [Test]
    public void SecondSave_ReplacesFirst()
    {
        MissionSaveStore.Save(Sample(20, 1));
        MissionSaveStore.Save(Sample(9, 6));

        Assert.IsTrue(MissionSaveStore.TryLoad(out var d));
        Assert.AreEqual(9, d.health);
        Assert.AreEqual(6, d.loot.Length);
    }
}
