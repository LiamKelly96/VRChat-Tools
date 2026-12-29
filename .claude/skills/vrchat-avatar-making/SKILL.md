---
name: vrchat-avatar-making
description: Use when changing or making a VRChat avatar in Unity - a new version of a model, poses, props, outfits, a walk, body sliders, menus, a Quest version, or uploading one. Not for turning a video clip into an animation.
---

# Making and changing VRChat avatars

## Start here

1. Clone https://github.com/LiamKelly96/VRChat-Tools if it isn't here already. It's public.
2. Read `HANDOVER-AVATARS.md`. It has the method, the tools and the mistakes already made. If it disagrees with this skill, it wins.
3. Read `tools/README.md` before writing any script.
4. Ask which avatar, where the Unity project is, and whether it needs Quest, unless the user has said.

For a video clip, use the `vrchat-animation-toggle` skill instead.

## Rules

- Upload only when asked to. New avatars go up as Private. Make one public only when the user names it and asks.
- An update to a public avatar goes live to everyone. Check it first.
- Work on a copy with an empty upload ID. Never change the original model.
- Original designs only: no real brands or known characters.
- Sound is 2D at volume 1, with no VRC Spatial Audio Source.
- Leave Unity out of Play mode.
- Ask before deleting the user's files. Never publish someone else's model or textures, or anything fitted to them.

## The work

1. Shape and pose things in Python first, and look at them with `tools/scripts/fbx_draw.py`.
2. Build in Unity through `tools/unity/ClaudeQueue.cs`, and read the logs instead of trusting screenshots.
3. Test every switch by itself, and straight from one to the next. Each has to leave the avatar exactly as it started.
4. Look close up from the front, back and side, in the default pose with arms down and in big poses, with everything off as well as on.
5. Test build, then upload with `tools/unity/AvatarUpload.cs` if asked. PC first, then Quest to the same upload ID.
6. Put the main scene and the Windows platform back, and take the scripts out of `Assets`.

## Quest

- Same parameters file and menus as PC, or the two show each other the wrong thing.
- No sound and no see-through materials. Under 20,000 triangles, 10 MB, and as few meshes and materials as possible.
- Merge extras into one mesh, and give each part its own triangle allowance so small details survive.
- Hide parts with blend shapes that tuck them inside the body, towards the limb whose bone moves them.

## Say what wasn't tested

Constraints, phys bones, sound, networking and Auto Footsteps only show properly in game. Tell the user which ones to look at.
