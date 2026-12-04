# Setup

How to get Lysogenic running on a new machine.

## 1. Install Unity

1. Install **Unity Hub**, either from https://unity.com/download or with
   `winget install Unity.UnityHub`
2. Open Unity Hub and sign in with a Unity ID (it's free).
3. Accept the **Unity Personal** license when Hub asks.
4. Go to **Installs → Install Editor** and pick the newest **Unity 6 LTS** version.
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
- **Folder layout:** see `Assets/_Project/README.md` once the project exists.
