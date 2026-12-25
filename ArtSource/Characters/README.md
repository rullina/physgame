# Rigged explorers

These scripts are the source of the FBX files in `Assets/Art/Characters/Explorer/Resources`. Edit the scripts and run them again. Do not edit an FBX by hand.

| Script | Builds |
|---|---|
| `build_explorer.py` | `Explorer.fbx`, the male explorer |
| `build_explorer40.py` | `Explorer40.fbx`, the female explorer |
| `wardrobe.py` | the field, winter and workshop outfits of both (imported by the other two) |

```sh
python ArtSource/Characters/build_explorer.py
python ArtSource/Characters/build_explorer40.py
# or: blender -b -P <script>
```

Verified with the bpy 5.3.1 module, not with the Blender application. They do not touch the Meadow scene or Explorer25.

## What is in the models

- About 1.5 m tall (her ponytail is a little higher), feet at the origin, facing +Z in Unity, no rotation or scale on the nodes.
- Skinned meshes named `<Outfit>_<Part>` belong to one of the outfits `Alpine`, `Field`, `Winter` or `Workshop`. All four are in the file and the game shows one. `Skin` and `Hair` have no prefix and always show.
- At most four bone weights per vertex. Colours are linear vertex colours for `Meadow/Alpine`; vertex alpha 1 adds rim light and 0.6 is matte. Contact shading is baked into the colours.
- [ExplorerModelImport.cs](../../Assets/Editor/ExplorerModelImport.cs) sets the import options and assigns `Alpine.mat`.

## Skeleton

Both explorers share these bones and rest positions, so one ragdoll drives either. Hers adds `Head > Ponytail1 > Ponytail2 > Ponytail3`.

`Hips > Spine > Chest > Neck > Head > LeftBrow, RightBrow`, and for each of `Left` and `Right`:

- `Chest > Shoulder > UpperArm > LowerArm > Hand`
- `Hand > Fingers1 > Fingers2` (the three fingers move together) and `Hand > Thumb1 > Thumb2`
- `Hips > UpperLeg > LowerLeg > Foot`

Every bone starts at its joint, so a ragdoll body can be placed there. Elbows and knees are slightly bent in the rest pose, which gives a solver the bend direction.

## In the movement test

[ExplorerRagdoll.Rig.cs](../../Assets/Scripts/Movement/ExplorerRagdoll.Rig.cs) loads a model from its `Resources` folder and builds ten rigid bodies, adding forearms and shins. The bodies turn the bones. Only the hips move, so a strained joint does not stretch the mesh. C switches explorer and X switches outfit; on a gamepad, d-pad left and right. Her ponytail bones follow a spring and have no rigid bodies. If the first model or a bone is missing, the test falls back to Explorer25.

## Not done

The models have not been imported into a Unity editor.
