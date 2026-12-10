# Animation Studio

**Animation Studio** is an in-game keyframe animation editor for *She Will Punish Them*, built to create, edit, and preview custom multi-frame animations directly inside the game's **Free Pose** mode.

Inspired by and built upon the foundational JSON animation system pioneered by **Aedenthorn's Pose Animations**, this tool brings visual timeline editing, custom Bezier curves, and multi-character previewing right into the game—exporting directly to the format used by **Furniture Animations Mod**.

---

## Key Features

* **In-Game Keyframe Timeline:** Capture, insert, overwrite, and delete keyframes (`Frame 0` + `Delta 1..N`) directly while posing characters in Free Pose mode.
* **Custom Bezier & Easing Curves:** Fine-tune transitions between keyframes using standard easing modes (`Inherit`, `Linear`, `Global`, `PerFrame`) or an interactive **Cubic Bezier curve editor** with quick presets (`Linear`, `Smooth`, `Out`, `Bounce`).
* **Visual Animation Gallery (`Load JSON`):** Browse saved `.json` animations with automatically captured `.png` thumbnails and instant search filtering.
* **Multi-Character Synchronized Preview:** Record independent tracks for multiple characters in the scene and play them back individually (`▶ Play`) or simultaneously (`▶ All ▶`) to align pair interactions.
* **Hand Props Scanner & Exporter:** Automatically detects items/weapons held in left and right hand sockets (`Scan`) and saves their socket names and local transforms (`Position`, `Rotation`, `Scale`) into the animation JSON.
* **Configurable Bone Filter (`Bone Lists`):** Control which bone groups (`jaw`, `lips`, `tongue`, `breasts`, `toes`, `intimate_accent`, `weapon_sockets`, `scene_lights`) are exported to JSON via `AnimationStudio_Filters.json`.
* **Anchor Gizmo Marker:** Displays a high-contrast floor cross and directional arrow at `Frame 0` so you can track root position and rotation offsets accurately.

---

## Requirements & Compatibility

* **BepInEx 5** (x64) for *She Will Punish Them*
* **Furniture Animations Mod** (`com.lorifel007.furnitureanimations`) — *Hard Dependency*

### Compatibility with Original Pose Animations
* **Incompatible with `PoseAnimations.dll`:** Because **Furniture Animations Mod** is a direct successor and replacement for Aedenthorn's original **Pose Animations**, having both `PoseAnimations.dll` and `FurnitureAnimationsMod.dll` installed at the same time will cause conflicts (duplicate UI buttons and competing animation playback). **Please remove the old `PoseAnimations.dll` before installing.**
* **100% Backwards-Compatible with Existing `.json` Files:** Keep your `BepInEx\plugins\PoseAnimations\` folder! All existing `.json` animations created for the original *Pose Animations* mod remain fully supported and can also be loaded, edited, and re-saved inside **Animation Studio**.

---

## Installation

1. Install **BepInEx 5** if you haven't already.
2. If you previously used Aedenthorn's **Pose Animations**, delete `PoseAnimations.dll` from `BepInEx\plugins\` (keep your `PoseAnimations` data folder intact).
3. Install **Furniture Animations Mod** and extract `AnimationStudio.dll` into your `She Will Punish Them\BepInEx\plugins\` folder.
4. Launch the game. Configuration files will be generated automatically on first run.

---

## How to Use

### 1. Opening the Studio
1. Enter **Free Pose** mode in the game and select the character you want to animate.
2. Press **`F7`** (configurable) to toggle the **Animation Studio** window.
   * *Note: When you select a character with 0 frames, the studio automatically switches them to the generic avatar to detach Humanoid Foot IK from the floor.*

### 2. Recording Keyframes
1. Pose your character using Free Pose controls (or bone manipulation tools) and click **`+ Capture Frame`** to record **`Frame 0 (Start)`**.
2. Adjust the character's pose and root position/rotation for the next step, then click **`+ Capture Frame`** again to create **`Delta 1`**.
3. Repeat to build your animation sequence:
   * **`Insert After`:** Inserts a new keyframe right after the currently selected frame.
   * **`Update Pose`:** Overwrites the currently selected keyframe with the character's current pose.
   * **`Delete`:** Removes the selected keyframe.

### 3. Adjusting Timing & Curves
* **Top Bar Settings:**
  * **Name (`Имя`):** Output filename (without `.json`).
  * **Loop:** Loops the animation continuously.
  * **Reverse:** Plays the animation forward and then backward (ping-pong).
  * **Rate:** Time duration per frame in seconds (default `0.0250` = 40 FPS).
* **Inspector Panel (select `Delta 1..N`):**
  * **Frames:** Number of frames for the transition from the previous keyframe to the selected one.
  * **Ease / Custom Bezier:** Toggle **Custom Bezier** to drag the `P1` and `P2` handles on the curve graph or apply quick presets.
  * **R / L & `Scan`:** Automatically reads equipped props in right/left hand sockets or lets you specify `socket:prefab_name` manually.

### 4. Previewing & Saving
* Click **`▶ Play`** to preview the active character's track, or **`▶ All ▶`** to preview all characters that have recorded tracks in the current session.
* Click **`Save JSON`** to export the animation to `BepInEx\plugins\PoseAnimations\<AnimationName>.json` along with a 300×300 preview thumbnail (`<AnimationName>.png`) and automatically reload it into **Furniture Animations Mod**.

---

## ToDo list

### Features
 - Add sound effects to frames (E.g. slapping sound to clapping hands animation)

### Bugs
 - Bug: character pose is changed during start of Animation Studio

### Done (Backlog)
 - Record items in hand slots and display them during playback
 - Make "Edit bone filters window" (same size and position as Load JSON)
 - Use Bezie curves for transitions ease
 - Make screenshots when saving animations
 - Bug: Bones incorrect rotations when saving JSON
 - Bug: UpdateCurrentFrame button sends character out of the Castle

---

## Configuration

* **Main Config (`BepInEx\config\com.lorifel007.animationstudio.cfg`):**
  * `ToggleStudioKey`: Hotkey to open/close the studio window (default: `F7`).
  * `WindowX` / `WindowY`: Saved screen coordinates of the studio window.
* **Bone Filter Config (`BepInEx\config\AnimationStudio_Filters.json`):**
  * Customizable `WhiteList`, `BlackList`, and toggleable `GreyGroups` accessible directly in-game via the **`Bone Lists`** button.

---

## Credits & Acknowledgments

* **Aedenthorn** — For creating the original **Pose Animations** mod, whose architecture and JSON animation format laid the groundwork and inspired this project.
