# Assets/_Project

Everything made for Lysogenic lives here. Packages and Unity's own folders stay outside it, so this folder is the game.

| Folder | What goes in it |
|---|---|
| `Scripts/Runtime` | Game code, assembly `Lysogenic.Runtime`. Sub-folders by system (`Core`, later `Movement`, `Infection`, `Immune`, ...). |
| `Scripts/Editor` | Editor-only tools, assembly `Lysogenic.Editor` (project setup, WebGL build). |
| `Prefabs` | Reusable objects: the virus, cells, immune agents. |
| `Scenes` | `Boot` (loads first) and `Sandbox` (grey-box test space). Zone scenes come later. |
| `Art` | Models, materials, shaders, textures, grouped by zone or character. |
| `Audio` | Music layers, sound effects, the host's muffled voice. |
| `Data` | ScriptableObjects: spike shapes, mutations, cell types, immune tuning. |
| `Settings` | `Input` (action map) and `Rendering` (URP assets, volume profiles). |

Rules: no spaces in file names, PascalCase for assets and scripts, one MonoBehaviour per file named after the class.
