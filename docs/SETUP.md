# Setup

How to get Lysogenic running on a new machine.

## 1. Install Unity

1. Install **Unity Hub**, either from https://unity.com/download or with
   `winget install Unity.UnityHub`
2. Open Unity Hub and sign in with a Unity ID (it's free).
3. Accept the **Unity Personal** license when Hub asks.
4. Go to **Installs → Install Editor** and pick **Unity 6.6 (6000.6.12f1)**, the version the project uses (see `ProjectSettings/ProjectVersion.txt`).
5. On the modules screen, tick:
   - **Web Build Support** (required: the browser version is built first)
   - **Windows Build Support (Mono)**
   - **Microsoft Visual Studio Community** (the code editor), unless you already use VS Code or Rider
   - Android and iOS Build Support can wait until the mobile phase.

## 2. Get the project

```
git lfs install
git clone https://github.com/xin88vy-cloud/Lysogenic.git
```

In Unity Hub: **Projects → Add → Add project from disk** and choose the cloned folder.
The first open takes a few minutes while Unity builds the `Library/` folder. That folder is never committed.

## 3. Notes

- **Render pipeline:** Universal Render Pipeline (URP).
- **Git LFS** stores large files (images, models, audio, video, fonts). See `.gitattributes`.
- **Asset serialization:** Force Text, so scenes and prefabs show readable diffs.
- **Folder layout:** everything of ours lives under `Assets/_Project/` (Scripts, Prefabs, Scenes, Art, Audio, Data, Settings). See `Assets/_Project/README.md`.
- **Scenes:** `Boot` (build index 0) loads `Sandbox`. Open `Sandbox` to work; press Play from `Boot` to test the real start-up.
- **Input:** `Assets/_Project/Settings/Input/LysogenicInput.inputactions` is the project-wide action asset (Move, Vertical, Look, Scan, Dock, Burst, SwarmSend, SwarmRecall, Pause).

## 4. Build for the browser

In Unity: **Lysogenic → Build WebGL**. Or from a terminal, with Unity closed:

```
"C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod Lysogenic.EditorTools.ProjectSetup.BuildWebGL -logFile -
```

The build lands in `Builds/WebGL/` (not committed). Browsers won't run it from a `file://` path, so serve the folder:

```
python -m http.server 8000 --directory Builds/WebGL
```

then open http://localhost:8000.

## 5. Claude Code and the Unity MCP

The project includes [MCP for Unity](https://github.com/CoplayDev/unity-mcp), pinned to v10.3.0 in `Packages/manifest.json`, so Claude Code can work in the open editor: create objects, edit scenes, read the console, run play mode.

1. It needs `uv` (`winget install astral-sh.uv`).
2. Open the project in Unity, then **Window → MCP for Unity** and press **Start Server** (confirm the first time). It serves on `http://127.0.0.1:8080/mcp` and only listens on this machine.
3. `.mcp.json` in the repo already points Claude Code at that address. Start Claude Code in the project folder and approve the `UnityMCP` server when asked.

Unity has to be open with the project loaded for the tools to work.
