# Implementation Plan: Quiz and Save Fixes

Status: **PROPOSED. No code has been changed yet.**
Scope: `QuestionController.cs`, `ScoreController.cs`, `ResetMissionController.cs`, plus small cleanups.

---

## 1. QuestionController: infinite loop (HIGH, game freeze)

### Root cause
In `showQuest()`, each question generates "random wrong answer" indexes and stores them in `randomAnswer`.
Three things combine to cause the freeze:

1. `randomAnswer` is **never cleared**. It grows by 2 (levels 1-12) or 3 (levels 13+) entries per question.
2. The loop `while (randomAnswer[l] == chooseRandom)` keeps re-rolling until the number is not already in the list.
3. Once `randomAnswer` contains every index in the level (`questions.Count`), no value can ever satisfy the loop and **Unity hangs**.

The values in `randomAnswer` are also **never used**. The button text comes from `answerArray`, which holds the
question's own options. So the whole block is dead logic that can only hang.
It is also copy-pasted for the `<= 12` and `> 12` cases.

### Fix
- **Delete** the `randomAnswer` field and both duplicated random-index blocks.
  The `public List<int> randomAnswer` field is serialized in `Game.unity`; removing it only drops an empty list, which is harmless.
- Collapse the two branches into one with `int optionCount = level <= 12 ? 3 : 4;`.
- Rewrite `showQuest()` as short, single-purpose steps:
  1. Pick the question (see 1.1).
  2. Set the question text.
  3. Copy the options, pick the correct one, then shuffle for placement (see 1.2).
  4. Wire up the buttons (see 1.3).
  5. Play the notification sound, wait 1.2s, enable the buttons.
- Remove the `Debug.Log` spam ("Clear button", "i = ...", etc.).

### 1.1 No repeats within a round (small improvement)
Use a shuffled "deck" of question indexes per round of 5. Rebuild the deck at the start of each round, so the same
question never appears twice in a round. If the level has fewer than 5 questions, allow repeats only after the deck
is exhausted.

### 1.2 Answer placement
Keep the correct option as is. Fisher-Yates shuffle the option order, then record the index the correct answer
ended up at. This randomizes wrong-answer positions too; today they always appear in source order.

### 1.3 Button wiring
- Capture a **local** index in the click lambda. Today it captures the `buttonNum` field, which is fragile.
- Always `SetActive(true)` for the `optionCount` buttons and `SetActive(false)` for the rest. Today `buttonParents[3]`
  is hidden for levels <= 12 but never re-shown.
- Cache `Button`, `Image` and `TextMeshProUGUI` per button once (in `Awake`) instead of calling `GetComponent` repeatedly.

### 1.4 Other cleanups in this file
- Cache the AudioSources (`rewarded`, `yay`, `wrong`, `aww`, `Notification`) instead of calling `GameObject.Find`
  on every answer. They are found once and cached. Use serialized fields with a lazy `Find` fallback, so nothing
  breaks if the scene is not re-wired.
- Remove the per-frame `Update()` that rewrites `textNumCount`. Update it when `numCount` changes.
- Add guards: `levels` empty, `level` out of range, or a question with fewer options than `optionCount`
  gives one `Debug.LogError` and closes the panel instead of throwing.
- Remove the unused `EnableAllButtons`/`ResetButton` duplication by sharing one `SetButtonsInteractable(bool)`.
- Use `Button.interactable` instead of `Button.enabled`, which is the correct flag for UI buttons.
- Use one shared `System.Random` (or `UnityEngine.Random`) instead of two static ones.

### Behavior that stays the same
- 5 questions per round, +10 stars per correct answer.
- 3 buttons for levels <= 12 and 4 for levels > 12.
- Tick/cross visuals, sounds, the 2s feedback delay and the `QuestionHide` animation.
- On a wrong answer the correct button is highlighted green. I read this as intentional teaching feedback; confirm below.

---

## 2. Save data: stars are lost or mistyped (MEDIUM/HIGH, data loss)

### Findings
`StarsCollected_N` is written as an **int** (`ScoreController`) but handled as a **string** in
`ResetMissionController`:
- `SaveAll()` reads it with `GetString("StarsCollected_N", "0")`. Reading an int key as a string returns the default
  `"0"`, so **`save.json` always records 0 stars**.
- `LoadAll()` restores it with `SetString`, which overwrites the int key with a string. `ScoreController` then reads
  it with `GetInt` and gets 0.
- `LoadAll()` runs in `Awake()` on every launch and overwrites `PlayerPrefs` from `save.json`. Once stars are saved
  correctly, a stale `save.json` could overwrite newer stars.

### How the reset works today (confirmed)
`UIMainMenu.Reset()` calls `ResetLevel()`, which runs `SaveAll()` and writes the json backup. It then runs
`PlayerPrefs.DeleteAll()` and `SaveController.DeleteSaveFile()` (the template's world progress). On the next launch
`LoadAll()` restores the player profiles from `save.json`. So `save.json` is **an intentional profile backup that
survives a reset**.
This corrects my earlier note: `DeleteSaveFile()` deleting `save` instead of `save.json` is **not** a bug.
It is harmless, just redundant.

### Fix
- `SaveAll()`: store stars with `PlayerPrefs.GetInt(...).ToString()`.
- `LoadAll()`: parse with `int.TryParse` and restore with `SetInt`. This keeps the existing `List<string>` JSON field,
  so old `save.json` files still load.
- `LoadAll()`: only restore from `save.json` when `PlayerPrefs` has no profile data (for example `PlayerTotal == 0`).
  `PlayerPrefs` stays the source of truth and the file is a restore-only backup.
- `ScoreController.AddScore()`: call `ResetMissionController.instance.SaveAll()` so the backup stays current. It is a
  tiny file and answers are seconds apart.
- Add a null guard for `ResetMissionController.instance`.
- Remove the dead `else` branch in `LoadAll()` that builds a `SaveData` and discards it.
- Remove the empty `Start`/`Update` methods and the unused `Watermelon.AI` using.

---

## 3. Smaller items

| Item | Action |
|---|---|
| `GameStartupController.SaveNewPlayerName` | Simplify the slot-finding loop (`a = 101` hack). Keep the same key format `Player_N` / `Playerid_N`. |
| `InsertScoreToDB` | `www.Dispose()` inside `using` is redundant. Remove it. Log failures at `Debug.LogWarning`. |
| `_Recovery/*.unity` | Unity crash-recovery scenes. Propose deleting after you confirm you don't need them. |
| `hs_err_pid*.log` (project root) | Crash dumps. Propose deleting and adding `hs_err_pid*.log` to `.gitignore`. |
| Unity version errors | Already fixed earlier in this session. |

---

## 4. Order of work and verification

1. Rewrite `QuestionController.cs` (section 1).
2. Fix the star save/load path (section 2).
3. Do the small cleanups (section 3).
4. Verification, since I can't play the game from here:
   - Compile in Unity and check the console for zero errors.
   - Play a level, answer 15+ questions in a row, and confirm no freeze (the old code hangs after roughly a few rounds).
   - Check that the 3-button (level <= 12) and 4-button (level > 12) layouts both show correctly.
   - Earn stars, quit, relaunch, and confirm the star count persists.
   - Press Reset from the main menu, relaunch, and confirm the profile restores.

## 5. Open questions (defaults in bold)

1. After a wrong answer, should the correct answer stay highlighted green? **Yes (keep).**
2. After the main-menu Reset, should players keep their stars? **Yes (what `SaveAll` appears to intend).**
   If a reset should also wipe scores, say so and I'll zero the stars before saving.
3. May I delete `_Recovery/` and the `hs_err_pid*.log` files? **Yes, after you confirm.**
4. The server upload (`insertmark.php`) stays untouched. I won't change its payload.
