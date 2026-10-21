# Why the Unity editor uses so much memory

Measured on 2026-10-21 with the Memory Profiler package (1.1.12) and Windows process data. Project: UPKKv2, Unity 6000.5.9f1, 32 GB PC.

## 1. "Unity" is not one process
Task Manager groups several processes under the editor. At the same moment:

| Process | Working set | What it is |
|---|---|---|
| `Unity.exe` (main editor) | 2.3 GB fresh start, 2.7 GB after a long session | The editor itself |
| `Unity.exe` -batchMode `AssetImportWorkerHW1` | ~0.8-1.0 GB | Idle import worker (loads the whole project's code) |
| `Unity.exe` -batchMode `AssetImportWorkerHW2` | ~0.8-1.0 GB | Second import worker |
| `dotnet.exe` (Roslyn compiler server) | ~0.7 GB | Keeps the C# compiler warm between compiles |
| `UnityPackageManager.exe` | ~0.3 GB | Package manager |
| `Unity.ILPP.Runner.exe` | ~0.2 GB | IL post-processing |
| ~20x `UnityShaderCompiler.exe` | ~10 MB each | Shader compile helpers |

The "Unity Editor (3)" group in Task Manager is the main editor plus the two import workers: about **4.0-4.3 GB**. That matches the
~3.8 GB you saw. It is how the editor normally behaves with this project, not a leak in the game.

## 2. Inside the main editor process (Memory Profiler snapshot, Edit mode, 4.8 GB allocated)

| Category | Allocated | Notes |
|---|---|---|
| Native | 1.36 GB | Editor UI, asset database, caches, loaded assets |
| **Managed heap** | **1.93 GB** | See below |
| Executables and mapped | 0.63 GB | The editor's own code (resident part only 0.16 GB) |
| Untracked (drivers and OS mappings) | 0.87 GB | Not attributable |
| Graphics (estimated) | 0.27 GB | |

Managed heap, the biggest piece:

| Part | Size | Meaning |
|---|---|---|
| Virtual machine (type metadata) | **670 MB** | Mono keeps metadata for every type in every loaded assembly. **331 assemblies** are loaded |
| **Empty heap space** | **1.2 GB** (762 MB resident) | Memory Mono reserved during peaks (compiles, domain reloads, imports) and never gave back |
| Real managed objects | only **50 MB** | The actual live C# objects are tiny |

Unity objects total only **324 MB**: render textures 140 MB (editor windows), Texture2D 106 MB, shaders 28 MB, meshes 16 MB.

So: **the game's assets are not why the editor is large.** The cost is code metadata (many assemblies) plus a managed heap that
grew during peaks and stays reserved.

## 3. Things that make it bigger
- **Many assemblies (331).** The project references packages and modules it doesn't use (see section 4).
- **Two import workers** stay resident at ~1 GB each.
- **Memory peaks that don't shrink.** Mono only returns empty heap occasionally.
- **Tooling I used during the session** (hundreds of in-memory C# compiles through the MCP bridge, plus the snapshot capture) added
  to the managed heap and to the Roslyn server.

## 4. Safe ways to reduce it (not applied yet, need your OK)
1. **Restart the editor now and then.** This clears the empty managed heap. It's free and the biggest quick win.
2. **Limit import workers:** Edit > Preferences (or Project Settings) > Asset Pipeline. Turning off Parallel Import (or lowering the worker count)
   drops the ~2 GB of idle workers, at the cost of slower big imports.
3. **Remove packages and modules this project doesn't use** to cut assemblies and VM metadata and shrink the build. Candidates from
   `Packages/manifest.json`: `com.unity.visualscripting` (only referenced by an unneeded `using`), `com.unity.timeline`,
   `com.unity.collab-proxy`, `com.unity.multiplayer.center`, `com.unity.test-framework`, and the built-in modules `xr`, `vehicles`,
   `wind`, `cloth`, `terrain`, `terrainphysics`, `vectorgraphics`, `unityanalytics`, `adaptiveperformance`, `accessibility`, `umbra`.
   Each needs a quick check that nothing uses it before removal.
4. Close extra editor windows (Scene view, Profiler, Memory Profiler) when not needed. The editor render textures cost ~140 MB.

## 5. A warning about the Memory Profiler itself
Opening a snapshot of the whole editor (1.5 GB file) loads **3-4 GB** into the editor each time it is opened. During this session
my analysis loaded several snapshots without releasing them and pushed the editor to **14.7 GB**, so I restarted the editor.
If you open `MemoryCaptures/editor_edit_mode.snap` in Window > Analysis > Memory Profiler, expect a big temporary increase and close the
snapshot afterwards. Profile a **build** (or a small Play mode capture) instead of a whole-editor snapshot when possible.
