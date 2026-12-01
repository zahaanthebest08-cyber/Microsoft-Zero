using System.IO;
using System.Linq;
using Minecraft.Mission.Platform;
using UnityEngine;

namespace Minecraft.Mission.Save
{
    /// <summary>One reason per autosave trigger. Each one is progress the player would hate to lose.</summary>
    public enum SaveReason
    {
        ChestOpened,         // one-time reward; save chest flag + its loot together so it can't be reopened
        LootPickedUp,        // stops the item coming back for a second pickup
        EnemyDefeated,       // kills drive the win condition and cost a refight to lose
        ObjectiveChanged,    // otherwise resume shows a finished step or a prompt that no longer fits
        SafePositionUpdated, // new checkpoint / zone, so we resume somewhere safe
        Healed,              // losing a heal is the painful health reset (damage itself is not a trigger)
        MissionComplete      // a quit on the victory screen must not drop the win
    }

    /// <summary>
    /// Attach next to MissionStateMachine. Call Notify(reason) from the game code
    /// at each trigger. Several triggers in one frame become ONE save in LateUpdate.
    /// </summary>
    public sealed class MissionSaveController : MonoBehaviour
    {
        [SerializeField] private MissionStateMachine mission;

        private bool _dirty;

        private void OnEnable() { SavePlatform.OnSuspending += HandleSuspending; }
        private void OnDisable() { SavePlatform.OnSuspending -= HandleSuspending; }

        public void Notify(SaveReason reason)
        {
            _dirty = true;
        }

        private void LateUpdate()
        {
            if (!_dirty) return;
            if (mission.Phase == Phase.Falling) return;          // stay dirty, save after landing
            if (mission.Phase == Phase.Dead) { _dirty = false; return; } // DECISION: skip saving in Dead
            _dirty = false;
            TrySave();
        }

        /// <summary>
        /// Last chance to save. Must finish inside the budget (Switch 1.0s incl. Commit,
        /// Android 0.75s, iOS/other 0.5s), so it does one small synchronous save.
        /// Saves even mid-fall, because the data holds lastSafePosition, not the fall position.
        /// </summary>
        private void HandleSuspending(SuspendReason reason, float budgetSeconds)
        {
            _dirty = false;
            if (mission.Phase == Phase.Dead) return;
            TrySave();
        }

        private void TrySave()
        {
            try
            {
                MissionSaveStore.Save(MissionSaveMapper.Capture(mission));
            }
            catch (IOException e)
            {
                // Includes SimulatedShutdownException. The live save is still the last good one.
                Debug.LogError($"Mission save failed, last good save kept: {e.Message}");
            }
            // Commit() InvalidOperationException is NOT caught: it means the Switch bootstrap is broken.
        }
    }

    /// <summary>
    /// The only place that touches MissionStateMachine's fields.
    /// The names below are ASSUMED. The two TODOs need small additions to MissionStateMachine.
    /// </summary>
    public static class MissionSaveMapper
    {
        public static MissionSaveData Capture(MissionStateMachine sm)
        {
            return new MissionSaveData
            {
                resumePosition = ResumePositionFor(sm),   // TODO 1: add lastSafePosition (see bottom of file)
                health = sm.currentHealth,
                loot = sm.lootPickedUp.ToArray(),
                chestsOpened = sm.chestsOpened.Where(kv => kv.Value).Select(kv => kv.Key).ToArray(),
                enemies = sm.enemiesDefeated.ToArray(),
                objective = sm.CurrentObjective ?? ""   // TODO: if the objective is derived, delete this line
            };
        }

        /// <summary>
        /// PIT RULE: if the player is Falling, resume at the nearest SRP (SRP-01..SRP-06).
        /// Otherwise resume at lastSafePosition. Never a fall position.
        /// </summary>
        private static Vector3 ResumePositionFor(MissionStateMachine sm)
        {
            if (sm.Phase == Phase.Falling)
            {
                return SafeResumePoints.NearestTo(sm.playerPosition).Position;
            }
            return sm.lastSafePosition;
        }

        /// <summary>Call AFTER Awake() so the saved chest flags overwrite the false defaults.</summary>
        public static void Apply(MissionStateMachine sm, MissionSaveData data)
        {
            // TODO 2: add RestoreProgress to MissionStateMachine (see bottom of file)
            sm.RestoreProgress(data.resumePosition, data.health, data.loot,
                data.chestsOpened, data.enemies, data.objective);
        }
    }

    /* ---------------------------------------------------------------
       Add to MissionStateMachine (adapt names to your class):

       public Vector3 lastSafePosition;

       // in your per-frame update, after position sync:
       if (isGrounded && !isNearPit && phase != Phase.Falling) lastSafePosition = playerPosition;
       // initialize it to spawnPosition in Awake().

       public void RestoreProgress(Vector3 pos, int health, string[] loot,
           string[] chests, string[] enemies, string objective)
       {
           // The resume menu applies this to a mission that may already be running,
           // so REPLACE state, don't add to it: clear loot and enemies, set every
           // chest to false, clear engagedEnemies, and reset isFalling/fall velocity
           // and the phase to Exploring before restoring the saved values below.
           lastSafePosition = pos;
           playerPosition = pos;       // and move playerTransform if you have one
           currentHealth = Mathf.Clamp(health, 1, maxHealth);
           foreach (var id in loot)    PickUpLootFromSave(id);    // reject unknown IDs with a warning
           foreach (var id in chests)  if (chestsOpened.ContainsKey(id)) chestsOpened[id] = true;
                                       else Debug.LogWarning($"Unknown chest {id} in save");
           foreach (var id in enemies) DefeatEnemyFromSave(id);   // reject unknown IDs with a warning
           // do NOT call the normal pickup/defeat methods if they raise save triggers or score events.
           // Score and engagedEnemies are rebuilt, not loaded.
       }
       --------------------------------------------------------------- */
}
