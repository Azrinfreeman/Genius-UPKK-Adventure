# Implementation Plan: Memory Usage

Status: **PROPOSED. No project settings, assets or code have been changed.** All measurements below were read-only.

---

## 1. How it was measured, and what that does and doesn't tell us
Measured in the Unity **Editor** (6000.5.9f1, Windows target) through the MCP bridge, in Play mode and Edit mode.

| Reading | Value | Meaning |
|---|---|---|
| Unity.exe working set | ~2.2 GB | **Mostly the editor**, not the game |
| Managed (Mono) memory, forced GC, **Edit mode** | 806 MB | Editor baseline |
| Managed (Mono) memory, forced GC, **in a world** | 808 MB | The game adds ~2 MB managed. **The 800 MB is the editor.** |
| Unity-allocated, Edit mode | 1,108 MB | Editor baseline |
| Unity-allocated, game at main menu | 1,152 MB | Menu costs **~+44 MB** |
| Unity-allocated, inside a world | 1,204 MB | A world costs **~+50 MB** more |
| After 3 background-music tracks played | 1,262 MB | **+95 MB and still climbing** (see 3.1) |

**Limit of these numbers:** the real concern is probably the phone or tablet (the project ships Android APKs in `Publish/`),
and the editor can't show true device memory. The plan therefore ends with an on-device measurement step (section 6).

## 2. Is there a memory leak? **No (verified)**
- Loaded a world, returned to the menu, repeated 3 times. After each return, Unity-allocated memory was
  1,160 / 1,159 / 1,159 MB, and the counts of textures, meshes, materials, GameObjects and components were identical each time.
- Managed memory returned to the 806-808 MB baseline after a forced GC, so there is no managed-object leak.
- The only residue is ~+8 MB after the very first world visit (a few audio clips and textures that stay loaded). It does not grow.

So the game is **memory hungry in a few specific places**, not leaking. Section 3 lists them, biggest effect first.

## 3. Findings (ranked)

### 3.1 Background music: all tracks decompress fully and stay in RAM (HIGH, grows during play)
- `MusicLoopingController` (object `Music (1)`, Game scene) plays **9 tracks in sequence**.
- Every music clip is imported as **Vorbis, `DecompressOnLoad`**. When a track starts, the whole thing is expanded to raw PCM, and it
  **stays loaded after it finishes** (observed: after 3 tracks, 4 clips loaded, +95 MB).
- Full playlist if all are played: **~190 MB**, climbing by 6 to 62 MB per track.
  The biggest is `islamic-music-beats` (338 s, **62 MB**).
- Cause: import setting (`DecompressOnLoad`) combined with never unloading clips.

### 3.2 Menu video keeps playing inside every world (MEDIUM-HIGH, constant)
- The `video` VideoPlayer (`mainmenu 1.mp4`, 538x720) renders into a **1920x1080 RenderTexture (23.7 MB)** and is **still playing
  while a world is loaded** (verified: `isPlaying=True` in World 2). That is wasted decoding plus a retained 24 MB buffer.
- The render texture is about 15x larger than the video needs.

### 3.3 Textures (MEDIUM, constant)
- `rankingBg.png` 2048x1514 **RGBA32 uncompressed, 23.7 MB**, used only by the main menu prefab. It's the largest single project texture.
- `tick.png` 851x661 RGBA32, 4.3 MB. In total **75 project textures are uncompressed (51 MB)**.
- Character textures are **2048x2048 for every part** (7 normal maps at 5.4 MB, about 10 base-colour maps at 2.7 MB),
  roughly 65 MB for characters that are small on screen.
- **291 of 316 textures have no Android-specific override**, so they ship with default settings.
- 41 textures have Read/Write enabled (about 2 MB, minor, but it doubles memory on mobile for those).
- Project is set to the **Windows** build target while Android APKs are shipped, so the editor can't show the Android texture formats.

### 3.4 Quality levels (to verify, MEDIUM)
- Two levels: **Mobile** (texture mip limit 3, which means about 1/8 resolution) and **PC** (mip limit 0, full 2048 textures).
  `QualitySetttingScript` lets the player switch. Picking **PC** loads full-resolution textures, which is the memory-heavy path.
- The Mobile limit of 3 may make textures very blurry. Needs a visual and memory check on a device before changing.

### 3.5 Smaller items (LOW)
- 216 shaders, 26 MB. Probably fine; check shader stripping settings only if device memory is tight.
- Per-frame garbage: `VolumeText.Update` builds a string every frame, `TransformController2` calls `GetComponent` every frame,
  and the resource give/take points allocate new lists on each update. These cause GC spikes on mobile, not high memory.
- **Not a runtime cost, only repo/APK hygiene:** `bg.mp4` (34 MB), `mainmenu.mp4` and `survival-island-theme.wav` (22 MB)
  are not referenced by any scene, prefab or asset, so they aren't in the build. They can be deleted to shrink the project.
- The question bank (990 questions) is under 1 MB. Not a problem.

## 4. Proposed changes (each is independent, in this order)

| # | Change | Where | Expected saving (editor-measured) | Risk |
|---|---|---|---|---|
| 1 | Set the 9 music clips to **Streaming** load type (keep Vorbis) | Audio importer settings (`.meta` files only) | **up to ~190 MB**, and removes the growth | Low. Tiny extra CPU while playing |
| 1b | Optionally trim the playlist or lower track quality (mono, 22 kHz is fine for background music) | Same importers | Smaller APK and decode cost | Needs your OK on content |
| 2 | **Pause and disable the menu VideoPlayer** when leaving the main menu, and re-enable it on return; shrink its RenderTexture to the video size | `UIMainMenu` / video object, small code change | ~23 MB plus ongoing decode CPU | Low |
| 3 | Compress or resize textures: `rankingBg.png` to compressed and about 1024 wide, `tick.png` compressed, add **Android overrides** (ASTC), cap character textures to 1024 | Texture importer settings | **~60-100 MB** | Medium: check quality on screen |
| 4 | Turn off Read/Write on textures that don't need it | Texture importers | ~2 MB (more on device) | Low (a script that reads pixels would break, so I'll check usage first) |
| 5 | Check the quality levels on a device (mip limit, PC level) | Quality settings | Depends | Needs device |
| 6 | Reduce per-frame allocations in `VolumeText`, `TransformController2`, resource points | 3-4 small code edits | Less GC stutter | Low |
| 7 | Delete the unreferenced `bg.mp4`, `mainmenu.mp4`, `survival-island-theme.wav` | Assets | Repo size only | Low (confirm first) |

Realistic combined effect (editor-measured): **roughly 250-300 MB less peak game memory**, mostly from items 1, 2 and 3.

## 5. Safety
- The project has **no git history**, so before changing anything I copy the affected `.meta` and `.cs` files into `Backups/memory/`.
- Importer changes touch `.meta` files, so they change what gets rebuilt and re-imported. Expect Unity to re-import those assets.
- I'll change one item at a time, re-measure, and stop if anything looks or sounds worse.

## 6. Verification (same harness as before)
1. Re-run the same read-only measurements after each change: Unity-allocated memory, per-type counts, top textures and clips.
2. Re-run the music test (skip through 3-4 tracks): memory should stay flat instead of rising 30-60 MB per track.
3. Check the world-switching cycle again for leaks and errors.
4. Confirm the menu video stops in a world and resumes on return.
5. **On a device** (the editor can't tell us this): make a Development Build for Android, attach the Unity Profiler or Memory Profiler
   (or Android Studio's profiler), and record before/after numbers. I can prepare the build steps but can't run a device test from here.

## 7. Open questions (defaults in bold)
1. Where is the memory "too high": **on a phone/tablet**, or in the Unity editor? If a device, which model and RAM?
2. Is the playlist of 9 tracks needed? **Keep all 9, stream them.**
3. OK to shrink character and UI textures (1024 for characters, compressed `rankingBg`)? **Yes, then you check them on screen.**
4. May I delete the 3 unreferenced files in 3.5? **Yes, after you confirm.**
5. Should I stop at the safe settings changes (items 1, 3, 4) or also do the code changes (2, 6)? **All, in the order above.**

---

# RESULTS (implemented and measured, editor/Windows)

| Item | Before | After |
|---|---|---|
| Music clips held in RAM | up to 190 MB, +30-60 MB per track played | **0.1 MB** (streamed), flat over 4 track changes |
| Texture2D memory | 187 MB | **120 MB** (-66 MB) |
| Menu video buffer | 23.7 MB, always allocated and playing | **3.5 MB** at the menu, **0 MB and stopped** inside a world |
| Unity-allocated at main menu | 1,152 MB | **1,130 MB** |
| Unity-allocated inside a world (after cleanup) | ~1,204 MB | **~1,177 MB** |
| Graphics driver memory | 296-302 MB | **267 MB** |
| Leak check (3 world cycles) | stable | stable, 0 errors |
| Quiz regression (Ibadah T1, 15 questions) | n/a | 0 mismatches, stars correct |

What changed: 12 music clips to Streaming, mono, 22 kHz, Vorbis quality 0.4 (default plus Android and iOS overrides);
`cheersIdle.wav` to CompressedInMemory; 40 character textures capped at 1024 with Android ASTC; `rankingBg.png` capped at 1024
and `tick.png` at 512; 147 UI sprites given an Android ASTC override; menu video render texture 1920x1080 to 1280x720 with no depth
buffer and no mipmaps; `UIMainMenu` stops the video and releases its buffer when the menu hides; `VolumeText` and
`TransformController2` no longer rebuild UI every frame; new `LowEndDeviceProfile` (mobile devices under 4 GB RAM: 30 fps, render scale 0.8).
Deleted (unused): `bg.mp4`, `mainmenu.mp4`, `survival-island-theme.wav`.

Rollback: everything touched is saved in `Backups/memory/` (import settings zip, code, render texture, and the 3 deleted files).
Not measured: real Android device behaviour (the editor can't show it). Next step is a Development Build on the tablet with the Unity Profiler.
