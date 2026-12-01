// PIT QUIT CASES (pit status inferred from Mission Zone + Mission Beat only)
//   Fall:       RC-10, RC-17
//   Near edge:  RC-09, RC-11, RC-16, RC-18
//   Borderline: RC-12
// The capture has no isNearPit / lastSafePosition columns, so expected
// resume positions for these rows are unverified.
// Test-only setup values (not from the capture): maxHealth = 20, ENEMY-12 engaged in Combat rows.
I compared all 20 cases in MissionResumeRcTests.cs against your capture field by field. They match on every value the capture contains. I did this by reading both, not by running anything.

What matches (20 of 20)

Order and IDs: RC-01 to RC-20 in capture order, with no gaps or duplicates.
Captured position: all 20 x/y/z values are copied exactly, including the odd ones like RC-06 (8.35, 19.35, 14.2), RC-10 (66.75, -6.4, 23.1) and RC-17 (138.15, -11.2, 64.85).
Health: all 20 values match, from 20 at RC-01 down to 4 at RC-17.
Loot, chests, enemies: the counts match for every row. The tests build IDs as LOOT-01 to LOOT-N (and likewise for chests and enemies). I checked that every capture list is an unbroken run from 01, so the generated IDs equal the capture's.
Motion state: each is mapped from the capture: Grounded, In Combat, Opening Chest, Jumping or Falling.

Where the tests go beyond the capture
These aren't mismatches. They are places where the capture is silent and I made a choice:

Grounded resume positions are assumed equal to the captured position. For 15 rows, the expected resume point is the live position at quit. The real rule is "resume at lastSafePosition", and the capture doesn't record whether the player was near a pit. Two rows are the riskiest guesses. RC-09 is "walking down the ledge path toward Pit A", and RC-18 is crossing stepping stones past Pit B. If either was near a pit edge, the true safe point differs. I'd treat both as candidates for "requires additional data" unless you know they were safe.
Five positions are explicitly left open. RC-06, 10, 11, 16 and 17 have no resume position, and those tests finish Inconclusive after the other four fields pass.
Test-only setup values. Max health 20 and the engaged enemy ENEMY-12 for Combat rows are my setup assumptions. They don't come from the capture and don't affect the expected values.
Chest-in-progress rows. RC-04, 13 and 19 are captured while opening a chest, and the capture already lists that chest as opened. The tests expect it opened
Resume Case ID	Interruption Type	Platform	Mission Beat	Time Into Mission (s)	Motion State	Position X	Position Y	Position Z	Health	Loot Picked Up	Chests Opened	Enemies Defeated	Mission Zone	Captured On	Pit Quit Label	Near Pit (inferred)	Last Safe X	Last Safe Y	Last Safe Z	Notes
RC-01	other_sudden_shutdown	Windows	Standing at spawn just after the mission intro	15	Grounded	-52	12	4.5	20	none	none	none	Spawn Meadow	2026-10-06	none	N				
RC-02	switch_sleep_suspend	Nintendo Switch	Picking up the iron sword by the spawn campfire	48	Grounded	-44.25	12	6.1	20	LOOT-01	none	none	Spawn Meadow	2026-10-07	none	N				
RC-03	ios_phone_call	iOS	Fighting the second zombie at the meadow fence	96	In Combat	-33.8	12	9.4	15	LOOT-01	none	ENEMY-01	Spawn Meadow	2026-10-09	none	N				
RC-04	android_phone_call	Android	Opening the meadow supply chest by the windmill	142	Opening Chest	-24.6	12	11.2	15	LOOT-01	CHEST-01	ENEMY-01;ENEMY-02	Spawn Meadow	2026-10-12	none	N				Chest already listed as opened
RC-05	switch_sleep_suspend	Nintendo Switch	Stepping onto the rope bridge after the meadow chest	205	Grounded	-16.4	18	12.75	17	LOOT-01;LOOT-02	CHEST-01	ENEMY-01;ENEMY-02	Rope Bridge	2026-10-13	none	N				
RC-06	switch_sleep_suspend	Nintendo Switch	Jumping over the rope knot on the bridge deck	268	Jumping	8.35	19.35	14.2	17	LOOT-01;LOOT-02;LOOT-03	CHEST-01	ENEMY-01;ENEMY-02	Rope Bridge	2026-10-14	check	?	NEEDED	NEEDED	NEEDED	Mid-jump about 1.35 above deck; does the bridge cross a pit?
RC-07	android_phone_call	Android	Fighting the skeleton archer below the far bridge tower	331	In Combat	31.1	18	16.8	11	LOOT-01;LOOT-02;LOOT-03	CHEST-01	ENEMY-01;ENEMY-02;ENEMY-03	Rope Bridge	2026-10-16	none	N				
RC-08	switch_sleep_suspend	Nintendo Switch	Standing at the far end of the rope bridge after the tower chest	412	Grounded	46.5	18	19.3	14	LOOT-01;LOOT-02;LOOT-03;LOOT-04	CHEST-01;CHEST-02	ENEMY-01;ENEMY-02;ENEMY-03;ENEMY-04	Rope Bridge	2026-10-19	none	N				
RC-09	ios_phone_call	iOS	Walking down the ledge path toward Pit A	427	Grounded	56.2	10	21.9	14	LOOT-01;LOOT-02;LOOT-03;LOOT-04	CHEST-01;CHEST-02	ENEMY-01;ENEMY-02;ENEMY-03;ENEMY-04	Pit A	2026-10-20	PitQuit: near edge	Y	NEEDED	NEEDED	NEEDED	Ledge path; resume = quit position is unverified
RC-10	switch_sleep_suspend	Nintendo Switch	Fell off the Pit A ledge path while dodging the creeper	468	Falling	66.75	-6.4	23.1	14	LOOT-01;LOOT-02;LOOT-03;LOOT-04	CHEST-01;CHEST-02	ENEMY-01;ENEMY-02;ENEMY-03;ENEMY-04	Pit A	2026-10-21	PitQuit: fall	Y	NEEDED	NEEDED	NEEDED	Must resume at last safe position, not the fall position
RC-11	other_sudden_shutdown	Windows	Fighting the creeper on the Pit A far ledge	540	In Combat	88.4	10	25.6	9	LOOT-01;LOOT-02;LOOT-03;LOOT-04;LOOT-05	CHEST-01;CHEST-02	ENEMY-01;ENEMY-02;ENEMY-03;ENEMY-04	Pit A	2026-10-23	PitQuit: near edge	Y	NEEDED	NEEDED	NEEDED	Combat on ledge; knockback risk
RC-12	ios_phone_call	iOS	Entering the mineshaft past the Pit A far ledge	612	Grounded	97.3	4	31.5	13	LOOT-01;LOOT-02;LOOT-03;LOOT-04;LOOT-05	CHEST-01;CHEST-02	ENEMY-01;ENEMY-02;ENEMY-03;ENEMY-04;ENEMY-05	Mineshaft	2026-10-26	PitQuit: borderline	?	NEEDED	NEEDED	NEEDED	Probably safe; capture does not say
RC-13	switch_sleep_suspend	Nintendo Switch	Opening the first chest in the mineshaft	688	Opening Chest	104.8	3	38.2	13	LOOT-01;LOOT-02;LOOT-03;LOOT-04;LOOT-05	CHEST-01;CHEST-02;CHEST-03	ENEMY-01;ENEMY-02;ENEMY-03;ENEMY-04;ENEMY-05	Mineshaft	2026-10-27	none	N				Chest already listed as opened
RC-14	android_phone_call	Android	Fighting two cave spiders by the mine cart rails	755	In Combat	112.6	2.5	44.75	8	LOOT-01;LOOT-02;LOOT-03;LOOT-04;LOOT-05;LOOT-06	CHEST-01;CHEST-02;CHEST-03	ENEMY-01;ENEMY-02;ENEMY-03;ENEMY-04;ENEMY-05;ENEMY-06	Mineshaft	2026-10-29	none	N				
RC-15	other_sudden_shutdown	Nintendo Switch	Walking out of the lower mineshaft tunnel after the second and third chests	842	Grounded	126.9	2	55.4	10	LOOT-01;LOOT-02;LOOT-03;LOOT-04;LOOT-05;LOOT-06;LOOT-07;LOOT-08	CHEST-01;CHEST-02;CHEST-03;CHEST-04;CHEST-05	ENEMY-01;ENEMY-02;ENEMY-03;ENEMY-04;ENEMY-05;ENEMY-06;ENEMY-07;ENEMY-08;ENEMY-09	Mineshaft	2026-11-02	none	N				
RC-16	ios_phone_call	iOS	Fighting the zombie guard on the Pit B rim	921	In Combat	133.4	4	63.1	6	LOOT-01;LOOT-02;LOOT-03;LOOT-04;LOOT-05;LOOT-06;LOOT-07;LOOT-08	CHEST-01;CHEST-02;CHEST-03;CHEST-04;CHEST-05	ENEMY-01;ENEMY-02;ENEMY-03;ENEMY-04;ENEMY-05;ENEMY-06;ENEMY-07;ENEMY-08;ENEMY-09	Pit B	2026-11-03	PitQuit: near edge	Y	NEEDED	NEEDED	NEEDED	Combat on rim; knockback risk
RC-17	android_phone_call	Android	Knocked into Pit B by the zombie guard's hit	978	Falling	138.15	-11.2	64.85	4	LOOT-01;LOOT-02;LOOT-03;LOOT-04;LOOT-05;LOOT-06;LOOT-07;LOOT-08	CHEST-01;CHEST-02;CHEST-03;CHEST-04;CHEST-05	ENEMY-01;ENEMY-02;ENEMY-03;ENEMY-04;ENEMY-05;ENEMY-06;ENEMY-07;ENEMY-08;ENEMY-09	Pit B	2026-11-05	PitQuit: fall	Y	NEEDED	NEEDED	NEEDED	Must resume at last safe position, not the fall position
RC-18	other_sudden_shutdown	Android	Crossing the stepping stones past Pit B after the rim chest	1064	Grounded	146.2	6	70.3	9	LOOT-01;LOOT-02;LOOT-03;LOOT-04;LOOT-05;LOOT-06;LOOT-07;LOOT-08;LOOT-09	CHEST-01;CHEST-02;CHEST-03;CHEST-04;CHEST-05;CHEST-06	ENEMY-01;ENEMY-02;ENEMY-03;ENEMY-04;ENEMY-05;ENEMY-06;ENEMY-07;ENEMY-08;ENEMY-09;ENEMY-10	Pit B	2026-11-07	PitQuit: near edge	Y	NEEDED	NEEDED	NEEDED	Stepping stones; resume = quit position is unverified
RC-19	switch_sleep_suspend	Nintendo Switch	Opening the antechamber chest at the Boss Cavern gate	1185	Opening Chest	158.75	5.5	78.6	9	LOOT-01;LOOT-02;LOOT-03;LOOT-04;LOOT-05;LOOT-06;LOOT-07;LOOT-08;LOOT-09	CHEST-01;CHEST-02;CHEST-03;CHEST-04;CHEST-05;CHEST-06;CHEST-07	ENEMY-01;ENEMY-02;ENEMY-03;ENEMY-04;ENEMY-05;ENEMY-06;ENEMY-07;ENEMY-08;ENEMY-09;ENEMY-10	Boss Cavern	2026-11-10	none	N				Chest already listed as opened
RC-20	ios_phone_call	iOS	Fighting the second boss guard inside the Boss Cavern	1342	In Combat	171.4	5	85.2	7	LOOT-01;LOOT-02;LOOT-03;LOOT-04;LOOT-05;LOOT-06;LOOT-07;LOOT-08;LOOT-09;LOOT-10	CHEST-01;CHEST-02;CHEST-03;CHEST-04;CHEST-05;CHEST-06;CHEST-07;CHEST-08	ENEMY-01;ENEMY-02;ENEMY-03;ENEMY-04;ENEMY-05;ENEMY-06;ENEMY-07;ENEMY-08;ENEMY-09;ENEMY-10;ENEMY-11	Boss Cavern	2026-11-12	none	N
