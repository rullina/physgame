# Rigged explorer

`build_explorer.py` is the source of `Assets/Art/Characters/Explorer/Resources/Explorer.fbx`. Edit the script and run it again. Do not edit the FBX by hand.

```sh
blender -b -P ArtSource/Characters/build_explorer.py
# or, with the bpy module:
python ArtSource/Characters/build_explorer.py
```

Verified with bpy 5.3.1. It does not touch the Meadow scene or Explorer25.

## What is in the model

- About 1.5 m tall, feet at the origin, facing +Z in Unity, no rotation or scale on the nodes.
- Seven skinned meshes, so outfit pieces can be swapped: Skin, Parka, Pants, Boots, Buff, Helmet, Rope.
- At most four bone weights per vertex. Colours are linear vertex colours for `Meadow/Alpine`; vertex alpha 1 adds rim light and 0.6 is matte. Contact shading is baked into the colours.
- [ExplorerModelImport.cs](../../Assets/Editor/ExplorerModelImport.cs) sets the import options and assigns `Alpine.mat`.

## Skeleton

`Hips > Spine > Chest > Neck > Head > LeftBrow, RightBrow`, and for each of `Left` and `Right`:

- `Chest > Shoulder > UpperArm > LowerArm > Hand`
- `Hand > Fingers1 > Fingers2` (the three fingers move together) and `Hand > Thumb1 > Thumb2`
- `Hips > UpperLeg > LowerLeg > Foot`

Every bone starts at its joint, so a ragdoll body can be placed there. Elbows and knees are slightly bent in the rest pose, which gives a solver the bend direction.

## In the movement test

[ExplorerRagdoll.Rig.cs](../../Assets/Scripts/Movement/ExplorerRagdoll.Rig.cs) loads the model from its `Resources` folder and builds ten rigid bodies, adding forearms and shins. The bodies turn the bones. Only the hips move, so a strained joint does not stretch the mesh. If the model or a bone is missing, the test falls back to Explorer25.

## Not done

The model has not been imported into a Unity editor.
