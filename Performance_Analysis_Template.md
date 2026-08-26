# Performance Analysis — VR Adventure Quest

**Student:** _____________  **Course:** GDT-120  **Date:** _____________
**Target hardware:** Meta Quest 3 · Unity 6 · URP · Target 72 FPS

---

## 1. Scene-Level Metrics (Before vs After Optimization)

Take these from the `performance_log.csv` produced by `PerformanceMonitor.cs`
(Editor stats) and from the Stats panel in the Game view.

| Metric | Before Optimization | After Optimization | Change | Target |
|---|---|---|---|---|
| Average FPS | | | | ≥ 72 |
| Minimum FPS (worst frame) | | | | ≥ 72 |
| Frame time (ms) | | | | ≤ 13.9 |
| Draw calls | | | | < 100 |
| Batches | | | | — |
| SetPass calls | | | | < 50 |
| Triangles | | | | < 350k |
| Vertices | | | | — |
| Texture memory (MB) | | | | < 512 |

**Optimizations applied between the two measurements:**
- [ ] LOD Groups on ______ objects
- [ ] Occlusion culling baked
- [ ] Lightmaps baked (resolution ____, max size ____)
- [ ] Texture max size reduced / ASTC compression
- [ ] Materials consolidated (____ materials → ____ materials)
- [ ] Other: ____________________

---

## 2. Object-Level Analysis (3 Objects Required)

### Object 1: ______________________

| Attribute | Original | Optimized | Reduction |
|---|---|---|---|
| Polygon count (LOD0) | | | % |
| Polygon count (LOD1) | n/a | | — |
| Polygon count (LOD2) | n/a | | — |
| Texture resolution | | | % |
| Texture compression format | | ASTC 6x6 | — |
| Material count | | | — |
| Instances in scene | | | — |

**LOD transition distances:** LOD0 → ___% · LOD1 → ___% · LOD2 → ___% · Culled → ___%

**Measured impact:** ______________________________________________

**Screenshots:** `before_object1.png` / `after_object1.png`

---

### Object 2: ______________________

| Attribute | Original | Optimized | Reduction |
|---|---|---|---|
| Polygon count (LOD0) | | | % |
| Polygon count (LOD1) | n/a | | — |
| Polygon count (LOD2) | n/a | | — |
| Texture resolution | | | % |
| Texture compression format | | ASTC 6x6 | — |
| Material count | | | — |
| Instances in scene | | | — |

**LOD transition distances:** LOD0 → ___% · LOD1 → ___% · LOD2 → ___% · Culled → ___%

**Measured impact:** ______________________________________________

**Screenshots:** `before_object2.png` / `after_object2.png`

---

### Object 3: ______________________

| Attribute | Original | Optimized | Reduction |
|---|---|---|---|
| Polygon count (LOD0) | | | % |
| Polygon count (LOD1) | n/a | | — |
| Polygon count (LOD2) | n/a | | — |
| Texture resolution | | | % |
| Texture compression format | | ASTC 6x6 | — |
| Material count | | | — |
| Instances in scene | | | — |

**LOD transition distances:** LOD0 → ___% · LOD1 → ___% · LOD2 → ___% · Culled → ___%

**Measured impact:** ______________________________________________

**Screenshots:** `before_object3.png` / `after_object3.png`

---

## 3. Where to Find Each Number

| Number | Where to read it |
|---|---|
| Polygon count of a model | Select the FBX in Project → Inspector preview footer shows tris/verts |
| Scene triangles / draw calls | Game view → Stats button (top-right) |
| Texture resolution & format | Select texture → Inspector → bottom info line |
| Texture memory | `PerformanceMonitor` readout, or Profiler → Memory module |
| FPS on device | OVR Metrics Tool on the Quest, or `PerformanceMonitor` TMP display |
| Per-frame CPU/GPU breakdown | Window → Analysis → Profiler (attach to the Quest over USB) |

---

## 4. Written Analysis (2–3 paragraphs)

**What had the biggest impact and why:**

_______________________________________________________________

**What surprised you / what did not help as much as expected:**

_______________________________________________________________

**What you would optimize next given more time:**

_______________________________________________________________

---

## 5. Exploration, Puzzles, and Collectibles

| Element | Type | Location in scene | Player reward / outcome |
|---|---|---|---|
| | Collectible | | |
| | Collectible | | |
| | Puzzle | | |
| | Trigger zone | | |

**Puzzle logic description:** ______________________________________

**Video link:** ______________________________________
