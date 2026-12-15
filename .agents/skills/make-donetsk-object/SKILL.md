---
name: make-donetsk-object
description: Reuse or create low-poly Donetsk buildings, landmarks and environment assets at 1:1 metre scale for Blockbench and Unity.
---

# Make Donetsk object

## Asset selection — follow this order

1. First inspect the current project's asset library and catalogs for an existing suitable model. Reuse it when its silhouette, dimensions, style and usage rights fit. In this project, `SourceAssets/models/trees/catalog.json` indexes the reusable tree models; load those files rather than regenerating trees for every scene.
2. If no suitable local asset exists, and the object is an ordinary environment object rather than a landmark, search the Unity Asset Store for suitable low-poly assets. Check formats, real-world scale, style and license. Never purchase an asset without authorization; record its source and license if used. If store access or download is unavailable, state that briefly and proceed to generation.
3. Generate with the workflow below if no suitable asset was found, the object is a landmark, or the user explicitly requested generation. An explicit generation request skips the store search after checking local reuse.

## Reusable library

Save reusable models separately from scene assemblies, with `.bbmodel`, `.obj`, `.mtl`, and a catalog entry containing ID, species/type, dimensions in metres, origin/pivot, triangle count, source/license and relative file paths. Trees belong in the project's `SourceAssets/models/trees/` directory, with trunk base at `[0,0,0]`. Keep authoritative source models there. Scene placement should refer to asset IDs plus position, Y rotation and optional scale; use Unity prefab instances where possible. A combined Blockbench scene may contain geometry copies for portability, but derive them from those saved library files. Preserve the library when updating a scene.

## Generation

Create an editable `.bbmodel` with the object's recognizable massing, silhouette, facade rhythm, entrances, roof and defining external features. Use one Blockbench unit per metre, with ground at Y=0. Keep named groups for major architectural parts so another person can revise the model. Also export an `.obj` and matching `.mtl` for direct Unity import; maintain the same Y-up coordinates and scale.

Identify the exact building and the era or state represented. Research photographs, plans and dimensions when available. Start with measured dimensions; derive secondary measurements from known anchors and views. Record estimates separately from sourced measurements, and do not claim survey accuracy when only photographs are available. If the identity or era remains genuinely ambiguous, ask a focused question before modeling the dependent details.

Use the user's requested scope for each object. Interiors, surroundings, damage, textures, and export formats vary by assignment; do not make a one-off omission or inclusion universal. Choose a level of detail that preserves recognizable architectural form without adding dense hidden geometry. Prefer repeated components generated from parameters over manually duplicated pieces.

For native Blockbench output, use the `free` project format and save a `.bbmodel` with valid `meta`, `elements`, texture references, `groups` and `outliner`. The helper in [scripts/bbmodel.py](scripts/bbmodel.py) provides metre-coordinate cubes, grouped hierarchy, a compact embedded color palette, Unity OBJ/MTL export and a consistency check. Blockbench's native format can change; consult the [official format notes](https://blockbench.net/wiki/docs/bbmodel/) and check the current schema if opening the file fails.

Validate the file as JSON, verify that every outliner element UUID exists exactly once, check valid faces, positive dimensions and full-size bounds, and inspect a rendered preview. Do not launch Blockbench merely to recheck opening files: the user declined that step. Deliver the `.bbmodel`, Unity exports, a preview, and a short note stating scale, confirmed dimensions, important estimates, and scope.

## Character and mascot references

For this project's people and mascots, read `docs/research/character-style.md`
and compare the supplied frames in `SourceAssets/references/characters/` before
changing silhouettes. Match faces, proportions, clothing, colours and decorative
details closely. Use sculpted faceted anatomy, readable eyes and separate limbs;
adding polygons alone is not visual fidelity. Keep real scale and named animation
joints. Animals need anatomical shoulders, hips, feet, muzzles, ears and appendages
at the same visual quality as the people. Inspect full-body and face renders in
game lighting; state any unverified reference or likeness instead of claiming an
exact copy. Preserve the completed Forged Figures Park scene and its local assets.

For large generated location assemblies in mobile Forward rendering, export spatial
mesh chunks (the OBJ helper accepts `chunk_size`) so nearby lamps can illuminate
individual ground areas and off-screen geometry can be culled. Keep named editable
source groups and world coordinates unchanged. Rebuild scene colliders and check
walkable paths after changing the export topology; do not apply this to protected
or independently maintained locations.
