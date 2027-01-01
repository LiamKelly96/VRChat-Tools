# VRChat avatars handover

How to make and change avatars with Claude: new versions of a model, poses, props, outfits, walks, menus, Quest versions and uploads. It comes from making a muscular copy of an avatar with eight poses, a posing routine, gym props, six outfits, a stage and a Quest version.

To turn a video clip into an animation, use [HANDOVER.md](HANDOVER.md) instead.

## Start a chat

Paste this in and fill in the brackets:

```
The tools are in https://github.com/LiamKelly96/VRChat-Tools. Clone it and read HANDOVER-AVATARS.md first.
Reuse the tools in there. Don't rebuild them.
My Unity project is at: [folder]
My avatar is called: [its name in the scene]
What I want: [the change]
Upload it when done: [yes / no]. Quest version: [yes / no]
```

To keep usage down, stick to one avatar per chat and put all your notes in one message.

You need the same things as for animations: see [You need](HANDOVER.md#you-need). Back up the project first.

## House rules

Change these to suit you. They're good defaults.

- Upload only when asked to, with new avatars as Private.
- An update to a public avatar goes live to everyone straight away, so check it first.
- Upload PC first, then Quest, to the same upload ID.
- Work on a copy with an empty upload ID. Never change the original model or its prefab.
- Check the original model's terms before editing it or making it public. Never share the model itself.
- Original props, logos and costumes only. No real brands or known characters.
- Sound is 2D at volume 1, with no VRC Spatial Audio Source.
- Ask before deleting anything. Leave Unity out of Play mode.

## The tools

| Need | Use | Notes |
| --- | --- | --- |
| Changing a model's shape without Blender | [`fbx.py`](tools/scripts/fbx.py) | Reads and saves binary FBX, keeping bones, weights and face shapes |
| Seeing what's in a model | [`fbx_model.py`](tools/scripts/fbx_model.py) | Points, bones, weights and face shapes |
| Drawing a model with its texture | [`fbx_draw.py`](tools/scripts/fbx_draw.py) | Four views in seconds, without Unity |
| Modelling props | [`shapes.py`](tools/scripts/shapes.py) | Simple shapes in, mesh files out |
| Labels, posters and signs | [`paint.py`](tools/scripts/paint.py) | |
| Fewer triangles without breaking anything | [`AvatarMeshSimplify.cs`](tools/unity/AvatarMeshSimplify.cs) | Texture positions, weights and shapes stay valid |
| Finding out what makes an avatar heavy | [`AvatarReport.cs`](tools/unity/AvatarReport.cs) | Changes nothing |
| Uploading | [`AvatarUpload.cs`](tools/unity/AvatarUpload.cs) | From a menu, with no clicking in the SDK panel |
| Running Unity from a text file | [`ClaudeQueue.cs`](tools/unity/ClaudeQueue.cs) | |

There's no ready-made builder here for poses, outfits or Quest versions. Those were written for one avatar. The methods below are how they work.

## Making or changing an avatar

1. **Copy first.** New folder, new prefab, new scene, and an empty upload ID so it can't overwrite the original.
2. **Model and pose it in Python, and look at it there.** Drawing takes seconds; a Unity round takes about a minute.
3. **Write one builder for each part** (props, outfits, walk, moves, Quest) that makes its part again from scratch. Run them in the same order every time.
4. **Test every switch by itself, and switching straight from each one to the next.** Each has to end up looking exactly as it started.
5. **Look close up,** from the front, back and side, in the default pose and in at least two big ones. Look at every outfit with nothing else on, and at the body with everything switched off.
6. **Test build, then upload** if that was asked for.
7. **Put it back:** main scene, Windows platform, scripts out of `Assets`, then **Assets > Refresh**.

### How each part is done

**A new body shape.** Describe it as simple solids blended together (ellipsoids and cones for muscles), turn that into a mesh, and join it to the parts of the original worth keeping, such as the head. Keep the original's bones and copy its weights across, and its animations still work.

**Poses.** Solve them on the real model: say where the hands and feet go and work the joints out from that. Save them as humanoid clips in the Action layer.

**A walk.** Plant each foot, move it back at the body's speed, then lift it forward. Sway the hips over the standing leg and turn the shoulders the other way. For somebody big: wide feet, arms held off the body, slow and heavy.

**Outfits.** Cut them from the body's own surface and push them out slightly. They fit, and bend with it.

**Props.** Put them all in one mesh with one bone each, and switch them on by scaling the bone from 0 to 1. A rotation constraint keeps a cup or tub upright.

**Things that stay put in the world,** like a stage. Use a parent constraint with Freeze To World, switched on a moment after it appears.

**Body sliders.** A blend shape for bigger and one for smaller, on the body and on every outfit, so nothing pokes through.

### Menus and settings

- VRChat menus hold eight buttons.
- One Int for things that can't happen together (poses, outfits). A Bool each for things that can (props).
- 256 synced bits is the limit. A Bool is 1, an Int or Float is 8.
- PC and Quest need the same parameters in the same order, or they show each other the wrong thing. Use the same file for both.

## Quest

- **No sound.** VRChat turns off audio on Quest avatars.
- **No see-through materials.** Use `VRChat/Mobile/Toon Standard`.
- **20,000 triangles** is the most before it's Very Poor. People have to click Show Avatar for anything rated Poor or worse, depending on their settings.
- **10 MB** download limit.

To convert an avatar with lots of extras:

1. Merge every outfit, prop and extra into one mesh, each with its own triangle allowance.
2. Put their pictures on one sheet and compress it as ASTC 6x6.
3. Switch outfits with blend shapes that tuck them inside the body, instead of separate objects. Tuck the skin under each one in slightly too.
4. Copy the PC effects controller and rewrite every clip for the new parts, so the menus stay identical.
5. Put it in its own scene with the PC upload ID, then switch the platform to Android.

## Upload

`AvatarUpload.cs` works in the background. The steps are in [tools/README.md](tools/README.md#avatar-upload).

The first upload of a new avatar shows VRChat's copyright agreement. That's for the person who owns the account to read and agree to, not Claude.

## Mistakes not to repeat

- Don't animate VRChat's talking shapes (`vrc.v_*`) in outfits, poses or expressions. Any clip that touches one stops the avatar lip syncing, even while it's switched off and whatever Write Defaults is set to. Use the ordinary mouth shapes, then run **Tools > Viseme Check** (`tools/unity/VisemeCheck.cs`).
- **Hidden parts poking out.** Test with everything switched off, arms down. A costume tucked inside a T-pose came out at the shoulders once the arms dropped. Tuck each point towards the limb whose bone moves it.
- **Judging left and right by position.** Points near the middle belong to whichever bone moves them. Going by position stretched a bar between the shins.
- **Thinning everything by the same share.** Small detailed bits like a moustache and helmet horns fall apart. Give them their own allowance.
- **Thinned clothes sinking into the skin.** Push them out about 1 mm, and hats and headbands about 4 to 5 mm.
- **Overwriting a mesh asset in place.** Unity kept old data and scrambled the props. Delete it and make it again.
- **Textures without streaming mipmaps.** VRChat refuses the upload. Set `streamingMipmaps` on every new one.
- **Feet snapping together in game but not in Unity.** Look at VRChat's Auto Footsteps on the avatar descriptor. Switching it off should let the idle pose keep its own feet, but this hasn't been confirmed in game.
- **Test pictures lying.** Playing a humanoid clip and then an ordinary clip resets the body. Apply the ordinary clip first. Constraints and phys bones don't move in these pictures either, so check those in game.
- **Trusting a background screenshot of Unity.** It can be hours old. Go by the logs.
- **Sizing muscles by thickness alone.** The chest, shoulders and thighs need to change shape as well, or the body only looks inflated.
