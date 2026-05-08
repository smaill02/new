# EVE — Setup Guide

A VRoid VRM avatar driven live by the Hermes agent, rendered in Unity, chroma-keyed into OBS.

```
~/eve/
├── EVE31726.vrm                ← your model
├── controller/
│   ├── eve_server.py           ← Python brain bridge (run this)
│   └── poke.sh                 ← manual command tester
├── UnityScripts/
│   ├── EveBridge.cs            ← WebSocket client
│   ├── EveDriver.cs            ← blendshapes / gaze / blink
│   └── EveAutoIdle.cs          ← micro-life loop
└── docs/SETUP.md               ← this file
```

## 1. Install Python deps & run the brain
```bash
cd ~/eve/controller
python3 -m venv .venv && source .venv/bin/activate
pip install websockets aiohttp
python eve_server.py
```
You should see:
```
http  listening on http://127.0.0.1:8766/cmd
ws    listening on ws://127.0.0.1:8765
```

## 2. Create the Unity project
1. Open **Unity Hub** → **New Project** → **3D (Built-in or URP)** → name it `EveStage`.
2. Open the project. Wait for it to settle.

## 3. Install UniVRM
**Window → Package Manager → + → Add package from git URL** — paste each of these (one at a time):
```
https://github.com/vrm-c/UniVRM.git?path=/Assets/VRM#v0.128.3
https://github.com/vrm-c/UniVRM.git?path=/Assets/VRMShaders#v0.128.3
```
> If Unity 6 complains, install **Unity 2022.3 LTS** from Unity Hub and reopen the project there. That's the supported combo.

## 4. Install NativeWebSocket
Same Package Manager → `+` → git URL:
```
https://github.com/endel/NativeWebSocket.git#upm
```

## 5. Drop in scripts
Copy these three files into `Assets/Scripts/` in your project:
- `~/eve/UnityScripts/EveBridge.cs`
- `~/eve/UnityScripts/EveDriver.cs`
- `~/eve/UnityScripts/EveAutoIdle.cs`

## 6. Import the VRM
1. Drag `~/eve/EVE31726.vrm` into the **Assets** panel.
2. Unity will generate a Prefab + materials. Drag that prefab into the **Hierarchy**.
3. Position her at `(0, 0, 0)`, rotate `(0, 180, 0)` so she faces camera.

## 7. Wire up the components
On the VRM root GameObject in the Hierarchy:
- **Add Component → EveDriver** (it auto-finds VRMBlendShapeProxy + Animator)
- **Add Component → EveAutoIdle**

Create an empty GameObject named **EveBridge**:
- **Add Component → EveBridge**
- Drag the VRM root into the *Driver* slot.
- Leave URL as `ws://127.0.0.1:8765`.

## 8. Camera & green background (chroma-key trick)
Linux Unity can't make windows transparent, so we fake it.
1. Select **Main Camera** → set **Clear Flags = Solid Color**, **Background = pure green** (`#00FF00`).
2. Frame her full-body. Add a **Directional Light** if the scene is dark.

## 9. Press Play
- In Unity: hit ▶ Play.
- Watch the controller terminal — every ~12s an autonomous mood ticks.
- From another terminal, poke her manually:
  ```bash
  cd ~/eve/controller
  chmod +x poke.sh
  ./poke.sh joy 0.9
  ./poke.sh say "hi may" fun 0.7
  ./poke.sh wave
  ```

## 10. Stream into OBS with transparent background
1. Open **OBS** → add **Window Capture** → pick the Unity Game window.
2. Right-click the source → **Filters** → add **Chroma Key** → key color = green.
3. Done — EVE floats over any scene with no background.

## 11. Connect to me (Hermes)
Once you're happy with the local stage, ping me — I'll add a Hermes hook so I can post directly to `http://127.0.0.1:8766/cmd` whenever you message me, and I'll set up a cronjob for periodic "thoughts" beyond the simple inner loop.

---

### Troubleshooting
- **Black screen** → no Directional Light. Add one.
- **No expressions** → VRMBlendShapeProxy not found. Confirm it's on the imported VRM root.
- **`NativeWebSocket` red errors** → missing Newtonsoft? Install `com.unity.nuget.newtonsoft-json` from Package Manager.
- **VRM 1.0 file (Vrm10Instance)** → see comment block at bottom of `EveDriver.cs`; swap blendshape API.
