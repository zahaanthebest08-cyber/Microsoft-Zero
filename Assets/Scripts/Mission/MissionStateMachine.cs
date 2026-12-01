using System;
using System.Collections.Generic;
using System.Linq;
using Minecraft.Mission.Save;
using UnityEngine;

public enum Phase { Exploring, Combat, Falling, Dead, Complete }

/// <summary>
/// STAND-IN for the real MissionStateMachine, written from the mission save list.
/// Replace it with the real class once you have the real project. The Set* test
/// hooks exist only so the RC tests can build a captured quit moment.
/// ExecuteAlways makes Awake() run in EditMode tests too.
/// </summary>
[ExecuteAlways]
public class MissionStateMachine : MonoBehaviour
{
    public static readonly string[] LootIds = Ids("LOOT", 10);
    public static readonly string[] ChestIds = Ids("CHEST", 8);
    public static readonly string[] EnemyIds = Ids("ENEMY", 12);

    [SerializeField] private MissionSaveController saver;   // optional: autosave trigger target

    public Vector3 spawnPosition = new Vector3(12f, 64f, -8f);
    public int maxHealth = 20;
    public float gravity = -24f;
    public float terminalVelocity = -40f;

    public Phase Phase { get; private set; } = Phase.Exploring;
    public Vector3 playerPosition;
    public Vector3 lastSafePosition;
    public int currentHealth;
    public bool isGrounded;
    public bool isNearPit;
    public bool hitPitFloor;
    public bool isFalling { get; private set; }
    public float fallVelocity;
    public string CurrentObjective { get; set; } = "";

    public HashSet<string> lootPickedUp = new HashSet<string>();
    public Dictionary<string, bool> chestsOpened = new Dictionary<string, bool>();
    public HashSet<string> enemiesDefeated = new HashSet<string>();
    public HashSet<string> engagedEnemies = new HashSet<string>();

    public int Score => enemiesDefeated.Count * 100;

    private static string[] Ids(string prefix, int n) =>
        Enumerable.Range(1, n).Select(i => $"{prefix}-{i:00}").ToArray();

    private void Awake()
    {
        playerPosition = spawnPosition;
        lastSafePosition = spawnPosition;
        currentHealth = maxHealth;
        chestsOpened = ChestIds.ToDictionary(id => id, id => false);   // all false in Awake()
    }

    public void SetGrounded(bool value) { isGrounded = value; }
    public void SetNearPit(bool value) { isNearPit = value; }
    public void ReportPitFloorContact() { if (Phase == Phase.Falling) hitPitFloor = true; }

    public void PickUpLoot(string id)
    {
        if (!LootIds.Contains(id)) { Debug.LogWarning($"Unknown loot ID {id}"); return; }
        if (lootPickedUp.Add(id)) Notify(SaveReason.LootPickedUp);
    }

    public void OpenChest(string id)
    {
        if (!chestsOpened.ContainsKey(id)) { Debug.LogWarning($"Unknown chest ID {id}"); return; }
        chestsOpened[id] = true;
        Notify(SaveReason.ChestOpened);
    }

    public void DefeatEnemy(string id)
    {
        if (!EnemyIds.Contains(id)) { Debug.LogWarning($"Unknown enemy ID {id}"); return; }
        engagedEnemies.Remove(id);
        if (enemiesDefeated.Add(id)) Notify(SaveReason.EnemyDefeated);
        if (enemiesDefeated.Count == EnemyIds.Length)
        {
            Phase = Phase.Complete;
            Notify(SaveReason.MissionComplete);
        }
    }

    // ---- test hooks: build a captured quit moment, no save triggers ----
    public void SetTestPosition(Vector3 p) { playerPosition = p; transform.position = p; }
    public void SetTestHealth(int h) { currentHealth = h; }
    public void SetTestLastSafe(Vector3 p) { lastSafePosition = p; }

    public void SetTestFalling(bool falling)
    {
        isFalling = falling;
        fallVelocity = 0f;
        Phase = falling ? Phase.Falling : Phase.Exploring;
    }

    public void SetTestEngaged(string enemyId)
    {
        engagedEnemies.Add(enemyId);
        if (Phase != Phase.Falling) Phase = Phase.Combat;
    }

    /// <summary>Replaces progress with saved values. Fires no save triggers.</summary>
    public void RestoreProgress(Vector3 pos, int health, string[] loot, string[] chests,
        string[] enemies, string objective)
    {
        lootPickedUp.Clear();
        enemiesDefeated.Clear();
        engagedEnemies.Clear();
        chestsOpened = ChestIds.ToDictionary(id => id, id => false);

        isFalling = false;
        fallVelocity = 0f;
        hitPitFloor = false;
        Phase = Phase.Exploring;

        lastSafePosition = pos;
        playerPosition = pos;
        transform.position = pos;
        currentHealth = Mathf.Clamp(health, 1, maxHealth);
        CurrentObjective = objective ?? "";

        foreach (string id in loot)
        {
            if (LootIds.Contains(id)) lootPickedUp.Add(id);
            else Debug.LogWarning($"Unknown loot ID {id} in save");
        }
        foreach (string id in chests)
        {
            if (chestsOpened.ContainsKey(id)) chestsOpened[id] = true;
            else Debug.LogWarning($"Unknown chest ID {id} in save");
        }
        foreach (string id in enemies)
        {
            if (EnemyIds.Contains(id)) enemiesDefeated.Add(id);
            else Debug.LogWarning($"Unknown enemy ID {id} in save");
        }
        if (enemiesDefeated.Count == EnemyIds.Length) Phase = Phase.Complete;
    }

    private void Notify(SaveReason reason)
    {
        if (saver != null) saver.Notify(reason);
    }
}
