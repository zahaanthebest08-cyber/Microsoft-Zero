Read Assets/.../MissionStateMachine.cs (the MissionSlice mission state machine).
Then add a section called "## Mission save list (MissionSlice)" to CLAUDE.md.
Only edit CLAUDE.md. Do not change any code.

The section should say what to persist when the Switch sleeps or the player
quits mid-mission, and what to rebuild on relaunch. Use these decisions, with
a one-line reason for each:

SAVE (real progress):
- currentHealth: the player returns with the same health.
- lastSafePosition: a NEW value, not in the file today. Update it only while
  isGrounded is true and isNearPit is false. Save this instead of the live
  playerPosition, so a player who quit mid-fall comes back on solid ground.
- lootPickedUp: stops collected loot from reappearing.
- chestsOpened: stops chests being reopened for repeat loot.
- enemiesDefeated: defeated enemies stay defeated and it drives the Complete
  condition.
- phase: only when it is Dead or Complete, so a failed or finished mission
  doesn't restart. For Exploring, Combat or Falling, save Exploring.

DO NOT SAVE (rebuild or discard):
- Score: derived from enemiesDefeated.Count * PointsPerEnemy. Saving it would
  create a second source of truth.
- isGrounded, isNearPit, hitPitFloor: live physics values, recomputed each frame.
- fallVelocity, isFalling: momentary physics. Resuming a fall risks instant
  death on hitPitFloor.
- engagedEnemies: rebuilt when enemies notice the player. Restoring Combat
  with it empty would flip back to Exploring on frame one anyway.
- damageFlashTimer, cameraShakeAmount, combatMusicFadeTimer, inputBuffer,
  inputBufferAge: effects lasting under two seconds, already over by relaunch.

RESTORE RULES:
- Restore after Awake(), which initializes every chest to false, so the saved
  chestsOpened values overwrite those defaults.
- Validate saved IDs against LootIds, ChestIds and EnemyIds and ignore unknown
  ones.
- Always resume in Exploring (unless Dead or Complete) at lastSafePosition.
- There is no separate objective-step value. Progress is implied by
  enemiesDefeated, chestsOpened and lootPickedUp.

OPTIONAL (mark as a future idea): a short load-in damage immunity timer
(about 1.3s). ApplyDamage has no immunity check today, so this needs a new
timer. It is a cushion, not a replacement for the safe-position respawn.

NOTE: inventory items and materials are not tracked in this file. Flag that
they need to be saved by whichever system owns them.

Keep the section short and scannable, with two bullet lists (Save / Don't
save) and a short restore-rules list.
After editing CLAUDE.md, publish it to the mission repo:

1. Run `git status` and confirm CLAUDE.md is the only changed file. If
   anything else is modified, stop and tell me instead of committing it.
1. Show me the section you added (a diff or the text) so I can check it
   before anything is committed.
1. Once I approve, create a branch named docs/mission-save-list and run:
   git add CLAUDE.md
   git commit -m "Document MissionSlice save list in CLAUDE.md"
   git push -u origin docs/mission-save-list
# Task: crash-safe save and resume for MissionSlice

Write code and tests. Create these files:
- MissionSaveStore.cs (MissionSaveData + MissionSaveStore)
- MissionSaveController.cs (SaveReason, MissionSaveController, MissionSaveMapper)
- MissionSaveStoreTests.cs
Edit MissionStateMachine and MissionResumeRcTests.cs only as described below.
Do NOT edit SavePlatform.cs (owned by Mateo and Hana). Namespace: Minecraft.Mission.Save.

## Storage rules
- Use only SavePlatform primitives. Never call System.IO to write or move saves.
- Every save, in this order:
  1. SavePlatform.WriteBytes(TempSaveFileName, bytes)
  2. SavePlatform.Move(TempSaveFileName, LiveSaveFileName, overwrite: true)
  3. SavePlatform.Commit()
- Never write to the live file directly. If WriteBytes throws, Move must not run,
  so the old live save survives.
- Do not catch Commit()'s InvalidOperationException. It means the Switch bootstrap is broken.

## Save data (MissionSaveData, version = 1)
- resumePosition (the lastSafePosition, never a Falling position), health,
  loot IDs, opened chest IDs only, defeated enemy IDs, objective string.
- Do NOT save: timers, camera shake, input buffer, engagedEnemies, fall state, Score
  (Score = defeated count x 100 and is rebuilt).
- File layout: magic "MSAV" (4 bytes) | JSON length (int32) | FNV-1a checksum of the JSON (uint32) | JSON from JsonUtility.

## Load rules (MissionSaveStore.TryLoad)
- Delete any stale temp file first (it may be truncated). Read only the live file.
- Return false and log a warning, starting a fresh mission, if the live file is missing,
  unreadable (IOException), too short, wrong magic, wrong length, bad checksum,
  bad JSON, or wrong version. Replace null arrays with empty ones.

## Autosave triggers (SaveReason enum, one comment line of reasoning each)
- ChestOpened: one-time reward. Save the chest flag and its loot in the SAME save.
- LootPickedUp: stops the item coming back for a second pickup.
- EnemyDefeated: kills drive the win condition.
- ObjectiveChanged: otherwise resume shows a finished step.
- SafePositionUpdated: so we resume somewhere safe.
- Healed: losing a heal is the painful health reset. Damage is NOT a trigger.
- MissionComplete: a quit on the victory screen must not drop the win.
- Position and health have no trigger of their own. They ride along with every save.
- Notify(reason) only sets a dirty flag. LateUpdate does one save, so triggers in
  the same frame merge into one.
- While Phase is Falling, stay dirty and save after landing.
- While Phase is Dead, skip saving (clear the dirty flag).
- On save failure catch IOException only, log an error, and keep the old live save.

## Suspend
- Subscribe to SavePlatform.OnSuspending in OnEnable, unsubscribe in OnDisable.
- Save once, immediately and synchronously, including during Falling (the data holds
  lastSafePosition, so it is safe). Skip in Dead. Keep it small.
- Time budgets: Switch sleep 1.0 s including Commit(), Android 0.75 s, iOS and anything
  else 0.5 s. On iOS the app is often killed without OnApplicationQuit, so this event
  is the last chance to save.

## MissionStateMachine changes
- Add lastSafePosition (start = spawnPosition). Update it each frame only when
  isGrounded && !isNearPit && Phase != Falling.
- Add RestoreProgress(pos, health, loot, chests, enemies, objective): set position and
  lastSafePosition, clamp health to 1..maxHealth, restore loot/chests/enemies, reject
  unknown IDs with a warning. It must not fire save triggers or score events.
- Restore runs AFTER Awake() so saved chest flags overwrite the false defaults.
- MissionSaveMapper is the only code that touches MissionStateMachine's fields.
- Call Notify(SaveReason.X) at each trigger in the game code. If the objective is
  derived from other saved fields, do not save it separately.

## Tests
- MissionSaveStoreTests: set SavePlatform.SaveDirectory to a temp folder in SetUp and
  to null in TearDown. Cover: round trip, no file, shutdown mid-write (use
  SavePlatform.SimulatedCutOffAfterBytes inside #if UNITY_EDITOR and expect
  SimulatedShutdownException and the old save still loading), leftover temp ignored and
  deleted, corrupt live file, truncated live file, second save replaces first.
- MissionResumeRcTests: make QuitAndRelaunch save with MissionSaveStore, destroy the
  machine, create a fresh one, TryLoad, then Apply through MissionSaveMapper. Use the
  same temp SaveDirectory SetUp/TearDown.
- RC-06, 09, 10, 11, 16, 17, 18 stay Inconclusive until lastSafePosition data is
  captured. Do not invent a safe position to make them pass.

## Delivery
- Small commits on branch feature/crash-safe-save, then a pull request to Tobias that
  lists each trigger with its reason. Report test results honestly and say if the
  tests could not be run.
