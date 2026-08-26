# CST-320-HCI

# VR Adventure Quest 

Player explores an environment, gathers collectibles, solves multi-part
puzzles, and triggers scripted events, while a built-in performance monitor records the
frame-rate and memory data needed for a before/after optimization analysis.

Every script is to be dropped into a scene and configured entirely from the Unity
Inspector, no additional coding is required to build a playable level.

---

## Target platform

| | |
|---|---|
| Engine | Unity 6 |
| Render pipeline | Universal Render Pipeline (URP) |
| Headset | Meta Quest 3 (standalone Android build) |
| Target frame rate | 72 FPS (13.9 ms frame budget) |
| Input | Unity XR Interaction Toolkit + Input System |
| Text rendering | TextMeshPro |

---

| File | Purpose |
|---|---|
| `CollectibleItem.cs` | Pickups that award points on touch or grab. Includes the static `ScoreKeeper` class. |
| `PuzzleElement.cs` | Single interactive piece, pressure plate, lever, or button. |
| `PuzzleController.cs` | Groups elements together and detects the win condition. |
| `InteractionTrigger.cs` | Volume that fires scripted actions when the player walks into it. |
| `PerformanceMonitor.cs` | On-screen FPS/memory readout and labelled CSV snapshot logging. |
| `Performance_Analysis_Template.md` | Fill-in template for the before/after optimisation report. |
| `LICENSE` | MIT. |


---

## Installation

1. Create or open a Unity 6 project using the **Universal 3D** template.
2. Install these packages via **Window → Package Manager**:
   - XR Plugin Management (enable the **Oculus** provider under Android)
   - XR Interaction Toolkit
   - Input System
   - TextMeshPro (import the Essential Resources when prompted)
3. Copy the `.cs` files **and their matching `.meta` files** into `Assets/Scripts/`.
4. Add an **XR Origin (VR)** rig to your scene and tag it `Player`.
5. Switch the build target to **Android** 

> **Important:** tag the XR Origin itself, not just the camera. Every script also accepts a hit
> on any child collider of a `Player`-tagged root, so controllers and hand colliders work too.

---

## Scripts

### CollectibleItem

Attach to any 3D object to turn it into a pickup. It spins and bobs on the spot to draw the
eye, then plays a sound, spawns a particle effect, and adds to the score when collected.

**Setup**

1. Create a 3D object (sphere, coin, crystal) and add the script.
2. Add a Sphere or Box Collider with **Is Trigger** enabled — make it slightly larger than the
   mesh so it is easy to touch in VR.
3. Save it as prefab in `Assets/Prefabs/` and place instances around the level.

**Ways to collect**

- **Touch** — the default. The player walks or reaches into the trigger collider.
- **Grab** — add an XR Grab Interactable and wire its *Select Entered* event to the public
  `Collect()` method.

**Settings**

| Field | What it does |
|---|---|
| `pointsValue` | Points added to the running total. |
| `itemType` | Category label, e.g. `Crystal` or `Coin`. Useful for quest logic. |
| `destroyOnCollect` | Off = the item hides and can respawn instead of being removed. |
| `respawnDelay` | Seconds before a non-destroyed item reappears. `0` = never. |
| `spin` / `bob` | Idle animation that signals "this is pickable". |
| `onCollected` | UnityEvent for extra actions — open a door, update a UI counter. |

> Do **not** mark collectibles as Static — they move and are destroyed at runtime.

**Reading the score**

`ScoreKeeper` is a static class, so there is nothing to place in the scene. Subscribe to its
event from a UI script:

```csharp
private void OnEnable()  => ScoreKeeper.OnScoreChanged += UpdateLabel;
private void OnDisable() => ScoreKeeper.OnScoreChanged -= UpdateLabel;

private void UpdateLabel(int total, string itemType)
{
    scoreText.text = $"Score: {total}";
}
```

Because the values are static they survive a scene reload call `ScoreKeeper.Reset()` when
restarting level.

---

### PuzzleElement

One interactive piece of a puzzle. It moves a visual part, recolours an indicator from red to
green, plays a sound, and raises `OnActivated` / `OnDeactivated`.

**Activation modes**

| Mode | Behaviour | Typical use |
|---|---|---|
| `Trigger` | Active while something is inside the collider. | Pressure plate |
| `ToggleOnTrigger` | Flips state each time something enters. | Stepping stone |
| `ExternalOnly` | Only responds to script or UnityEvent calls. | Lever or button driven by an XR interactable |

**Setup**

- **Pressure plate** — flat cube, Box Collider with *Is Trigger* on, mode `Trigger`.
- **Lever or button** — add an XR Grab Interactable or XR Simple Interactable, set the mode to
  `ExternalOnly`, then drag the object into the interactable's *Select Entered* event and
  choose `PuzzleElement → Activate()` or `Toggle()`.

Set `latchWhenActivated` when an element should stay on permanently once triggered.

The indicator colour is applied through a `MaterialPropertyBlock` rather than by editing the
material, which avoids creating a material instance per object and keeps draw calls down on
the Quest. It writes to `_BaseColor` and `_EmissionColor`, so use a URP Lit material and enable
Emission if you want the glow.

---

### PuzzleController

Watches a group of `PuzzleElement`s and fires `OnPuzzleSolved` when the win condition is met.

**Setup**

1. Create an empty GameObject, e.g. `Puzzle_RunicDoor`, and add the script.
2. Drag every `PuzzleElement` belonging to the puzzle into the **Elements** list.
3. Pick a solve condition:
   - `AllActive` — every element must be on simultaneously (pressure plates).
   - `CorrectSequence` — elements must be activated in list order (rune buttons). **The order of
     the list is the required order.**
4. Hook `OnPuzzleSolved` to the reward: an Animator trigger to open a door, a collectible being
   enabled, an audio cue.

With `resetOnMistake` enabled, a wrong activation in sequence mode clears all progress and
fires `OnPuzzleFailed` — useful for driving a "wrong answer" sound or a flash of red.

`ResetPuzzle()` is public so you can rebind it to a debug button while testing.

---

### InteractionTrigger

An invisible volume that runs a batch of actions the first time the player walks into it.

**Setup**

1. **GameObject → Create Empty**, name it descriptively, e.g. `Trigger_CaveEntrance`.
2. Add a Box Collider — the script auto-enables *Is Trigger* when first added — and scale it to
   cover the area.
3. Configure actions in the Inspector.

**Available actions**

- Spawn prefabs at listed spawn points (falls back to the trigger's own position if none are
  set, and cycles through the points if there are fewer points than prefabs).
- Play an audio clip at the trigger position.
- Enable a list of objects (doors, lights, waiting enemies).
- Disable a list of objects (barriers, tutorial hints).
- Fire an Animator trigger by name.
- Invoke any additional `OnTriggerFired` UnityEvent.

`activationDelay` staggers the actions after entry, `cooldown` throttles repeatable triggers,
and `oneTimeOnly` disables the object after a single use. Turn on Gizmos in the Scene view to
see the zone drawn in yellow.

---

### PerformanceMonitor

Displays live performance metrics and writes labelled snapshots to a CSV file for the
optimisation report.

**Setup**

1. Create an empty GameObject named `PerformanceMonitor` and add the script.
2. Optionally assign a world-space TextMeshPro object to `displayText` — this is the only way to
   read the stats inside the headset.
3. Press **F1** in the Editor, or call `LogSnapshot()` from any UnityEvent, to save a snapshot.

**What it reports**

| Always | Editor only |
|---|---|
| Current, average, minimum and maximum FPS | Draw calls and batches |
| Frame time in ms against the target budget | SetPass calls |
| Texture memory | Triangle and vertex counts |
| Total reserved memory | |

The Editor-only counters come from `UnityEditor.UnityStats`, which is stripped from builds. To
read draw calls **on device**, use the Unity Profiler over USB or the OVR Metrics Tool.

**Snapshot workflow**

1. Set `snapshotLabel` to `Before`, play the scene, walk the usual route, press F1.
2. Apply your optimisations — LODs, occlusion culling, baked lighting, texture compression,
   material consolidation.
3. Set `snapshotLabel` to `After`, repeat the identical route, press F1.
4. Collect `performance_log.csv` from `Application.persistentDataPath` and transfer the numbers
   into `Performance_Analysis_Template.md`.

Walking the same route both times matters — the metrics are scene-position dependent and a
different path invalidates the comparison.

---

## Wiring a complete puzzle

A worked example: three pressure plates open a door and reveal a collectible.

1. Build three plates, each with a `PuzzleElement` in `Trigger` mode, an indicator Renderer, and
   a `movingPart` assigned to the plate top.
2. Create `Puzzle_StoneDoor` with a `PuzzleController`, condition `AllActive`, and all three
   elements in the list.
3. On `OnPuzzleSolved`, add three entries:
   - `DoorAnimator → Animator.SetTrigger` with `"Open"`
   - `HiddenCrystal → GameObject.SetActive(true)`
   - `PerformanceMonitor → LogSnapshot()` (optional, to capture the metrics at that moment)
4. Give the crystal a `CollectibleItem`, and on its `onCollected` event enable the next
   `InteractionTrigger` in the chain.

Because everything is UnityEvent-driven, chains like this are built entirely in the Inspector.

---

## Troubleshooting

| Symptom | Cause |
|---|---|
| Collectible never picks up | Collider is not set to Is Trigger, or the XR Origin is not tagged `Player`. A warning is logged on `Start` for the collider case. |
| Puzzle never solves | An element slot is empty — check the Console for the `Element slot N is empty` warning. |
| Sequence puzzle solves in any order | The condition is set to `AllActive` instead of `CorrectSequence`. |
| Indicator colour does not change | Material is not URP Lit, or Emission is disabled on the material. |
| Draw calls show as `-1` in the CSV | The snapshot was taken in a build. Those counters exist only in the Editor. |
| F1 does nothing | Input System is active but no keyboard is present — call `LogSnapshot()` from a UI button instead. |
| Trigger fires repeatedly | `oneTimeOnly` is off and `cooldown` is too short. |

---

## Performance targets

From `Performance_Analysis_Template.md`:

| Metric | Target |
|---|---|
| Average FPS | ≥ 72 |
| Minimum FPS | ≥ 72 |
| Frame time | ≤ 13.9 ms |
| Draw calls | < 100 |
| SetPass calls | < 50 |
| Triangles | < 350,000 |
| Texture memory | < 512 MB |

---

## License

MIT — see [LICENSE](LICENSE).
