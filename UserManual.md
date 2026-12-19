# Animation Studio — User Manual

**Animation Studio** is an in-game keyframe animation editor for *She Will Punish Them*. It allows you to create smooth, multi-frame custom animations directly inside **Free Pose Mode** and export them to `.json` files compatible with **Furniture Animations** and **Pose Animations**.

---

## 1. Getting Started

1. Enter **Free Pose Mode** in the game and select the character you want to animate.
2. Open the **Animation Studio** window using the configured hotkey *(default: `F8` — check your plugin config if changed)*.
3. Make sure your character is selected in the **Character / Track** selector at the top of the studio window.

> **Prerequisite:** You should already know how to move and rotate character bones using the standard Free Pose **Gizmo** arrows and rings. Animation Studio records the poses you create with those Gizmos.

---

## 2. How Keyframe Animation Works

Instead of recording every single frame manually, you only pose the character at **key moments** (Keyframes). Animation Studio automatically calculates the smooth movement between them.

* **Frame 0 (Start):** The starting pose of your animation. Every animation begins here.
* **Delta 1, Delta 2, ...:** Subsequent poses. Each frame stores how long it takes to transition from the previous pose (measured in frames) and what easing curve to use.

---

## 3. Step-by-Step: Creating Your First Animation

### Step 1: Record the Starting Pose (`Frame 0`)
1. Use the Free Pose Gizmos to put your character into their **initial pose**.
2. Click **`+ Append Frame`**.
3. **`Frame 0 (Start)`** will appear on the timeline at the bottom. A red/green floor marker (**Anchor**) will also appear beneath the character's feet to show the starting reference point.

### Step 2: Record the Next Pose (`Delta 1`)
1. Move or rotate the character's bones (or move the entire character) into the **second pose**.
2. Click **`+ Append Frame`** again.
3. **`Delta 1`** will appear next to `Frame 0`.

### Step 3: Add More Poses & Preview
* Repeat **Step 2** for as many poses as your animation needs.
* Click **`Play`** (or **`Preview`**) in the playback controls to watch your character smoothly transition through all recorded poses in real time.

---

## 4. Timeline & Frame Controls

At the bottom of the studio window, you will find the timeline and frame editing buttons:

| Button / Control | What It Does |
| :--- | :--- |
| **`+ Append Frame`** | Captures the character's current pose and adds it to the **end** of the timeline. |
| **`+ Frame After`** | Captures the current pose and inserts it **immediately after** the currently selected frame. |
| **`Update Pose`** | Overwrites the **currently selected frame** with the character's new pose. *(Always click this after tweaking a pose!)* |
| **`Delete`** | Removes the currently selected frame from the timeline. |
| **`Lock Anchor`** | Freezes the floor anchor marker in place so it does not follow the character when you adjust `Frame 0`. Useful as a visual reference point for measuring character offsets. |
| **Frame Buttons** | Click any frame card (`Frame 0`, `Delta 1`, etc.) on the timeline to select it and instantly snap the character to that pose. |

---

## 5. Timing, Easing & Bezier Curves (Inspector Panel)

When you select any **`Delta`** frame (`Delta 1` and onward), the **Inspector Panel** lets you control *how* the character moves into that pose:

* **Frames (Duration):** Sets how many animation ticks/frames it takes to reach this pose from the previous one. Higher numbers = slower movement.
* **Rate (Frame Step / FPS):** Sets the duration of a single animation tick in seconds (the inverse of FPS). For example, `0.025` equals **40 FPS** (`1 / 0.025`), while `0.05` equals **20 FPS**. Lower values make each tick shorter (faster playback / higher frame rate), and total transition time is calculated as `Frames × Rate`.
* **Reverse (Ping-Pong):** When enabled, the animation plays forward to the last frame and then smoothly plays backward to `Frame 0` (ideal for breathing, idle loops, or rhythmic motions).
* **Easing Mode (`Inherit` / `Linear` / `EaseIn` / `EaseOut` / `EaseInOut`):** Controls acceleration and deceleration between frames.
* **Bezier Curve Editor:** Allows you to fine-tune custom acceleration curves visually by dragging the control handles inside the curve box.

---

## 6. Bone Filters & Props

* **Bone / Body Part Filters:** You can choose to record or export only specific parts of the body (e.g., upper body, arms, head) instead of the entire skeleton. This is useful when layering movements or keeping legs locked in place.
* **Hand Props:** Animation Studio automatically detects items held in the character's left or right hand when you capture `Frame 0` and saves them with the animation.

---

## 7. Saving & Loading Animations

* **Save JSON:** Enter a unique animation name in the export field and click **Save**. Animation Studio saves the **currently selected character track** and generates **two files** with the same name in the plugin's animations folder:
  * **`<Name>.json`** — the animation data (bone transforms, deltas, frame timings, easing/Bezier curves, and hand props).
  * **`<Name>.png`** — an automatic thumbnail preview screenshot so your animation appears with an icon in the **Free Pose** and **Furniture Animations** selection menus.
* **Load JSON:** Select an existing `.json` file from the list and load it back into the active character's timeline to tweak poses, adjust timing, or create variations.

**Multi-Character Scenes:** If you are animating multiple characters on separate tracks (and previewing them together with **Play All**), select each character track one by one and save each animation under its own name.

---

## 8. Pro Tips & Troubleshooting

* **How to insert a new pose *before* `Frame 0`:**
  Because all deltas are calculated from `Frame 0`, you cannot insert directly before it. Instead:
  1. Select `Frame 0` and click **`+ Frame After`** (this duplicates your starting pose as `Delta 1`).
  2. Select `Frame 0` again, pose your character into the new intro pose, and click **`Update Pose`**.
* **Forgot to click `Update Pose`?**
  If you adjust bones on an existing frame and click another frame without pressing **`Update Pose`**, your changes will revert to the previously saved pose. Always press **`Update Pose`** before switching frames!
* **Character Root vs. Hip Bone (Moving the Character in Space):**
  * Moving the `hip` or `pelvis` Gizmo moves the skeleton *inside* the character's local space without moving the floor Anchor.
  * Moving the character via the Free Pose position/rotation controls moves the **Character Root** (the point between the feet):
    * On **`Frame 0`** (with `Lock Anchor` unchecked), the floor Anchor follows the character so you can position your starting spot freely.
    * On **`Delta 1` and later**, the floor Anchor stays put, and moving the Character Root records actual **travel/displacement** (`endPosDelta`) across the floor.

