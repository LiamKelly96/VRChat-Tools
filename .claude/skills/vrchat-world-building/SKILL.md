---
name: vrchat-world-building
description: Use when making, improving, optimising or fixing a VRChat world in Unity, including whole worlds built from code, models, textures, characters, water, menus, mirrors, doors, video players, light baking and Quest versions.
---

# VRChat world building

Builds and improves VRChat worlds in Unity by reusing ready-made tools.

## Start here

1. Clone https://github.com/LiamKelly96/VRChat-Tools if it isn't here already. It's public.
2. Read `HANDOVER-WORLDS.md`, `tools/README.md` and `tools/world/README.md` before writing any script. Reuse first, and build only what's missing. For models, textures, characters or water, read `tools/world-art/README.md` too.
3. Save and back up the scene before the first change.

`tools/world/README.md` says whether World Tools has been tested in Unity yet. If it hasn't, do its first-run steps in a new or copied project, and fix what comes up.

## Rules

- Upload only when asked to.
- Ask before deleting the user's objects or files, or making anything public.
- Leave Unity out of Play mode.
- Don't put paid or third-party packages on GitHub.

## Which tool

| Need | Use |
|---|---|
| Doors, teleports, buttons, mirrors, seats, bouncers, returning pickups, dimmers, quiet rooms | **World Tools > Add** |
| Read a scene without clicking through it | **Check > List everything**, then search `scene.tsv` |
| Find problems | **Check > World health** |
| Floating parts and flickering faces | **Check > Models**, then **Fix flickering boxes** |
| See the result | **Take photos**, with the views listed in `photos.txt`, then `tools/scripts/photo_sheet.py` to look at them together |
| Paths people can get stuck on | **Check > Walk the routes** |
| Too many triangles | **Check > Where the triangles go** |
| Models, painted textures, characters, pools and waterfalls | World Art, in `tools/world-art/` |
| Heavy models | **Simplify the selected meshes** |
| Someone wants to move part of a merged model | **Move parts of a model**: break apart, move, lock together |
| The Scene view ignores the mouse | **Mouse is stuck** |
| The download is too big | **Check > What takes up space** |
| Small items that look blurry | `Kit.Small` in World Art |
| Light | **Bake lighting**: Draft while working, Good before uploading |
| Quest and Android | **Make Quest version of this scene** |
| Plex or YouTube | [Lantern Panels](https://github.com/LiamKelly96/Lantern-Panels), with ProTV |
| Run Unity menus without clicking | `tools/unity/ClaudeQueue.cs`. Tested, so set it up first |

## Order of work

1. **Look:** list the scene, run the health check and take photos. Tell the user what's wrong and what you'd do.
2. **Fix what's broken:** missing scripts, no spawn point, dead buttons, unsynced pickups.
3. **Build:** plain shapes first to get the size and layout right, then the real models.
4. **Check the models,** then bake a draft and take photos from where people stand.
5. **Optimise:** see below.
6. **Bake** with the Good settings, save, and check again.
7. **Quest version last,** once the PC scene is settled. Remake it whenever the PC scene changes.

## A whole world from code

For a big new world, write a builder that makes the scene. Once the user has moved things in it by hand, don't run the build: put each change into the open scene with a menu item, and into the builder as well, until their moves are in the code. `HANDOVER-WORLDS.md` has the rules that matter: keep the world ID, set the random numbers again for each model, keep spots clear, read the ground at every corner, and check by walking and playing it with a script.

## What good looks like

- Furniture, houses and props look like the real thing, with rounded edges and proper shapes. Never boxes glued together. A building is one mesh.
- Nothing floats, flickers or pokes through.
- New things match the style of the world around them.
- Buttons look like buttons, react when pressed, and say what they do.
- Items in a set each have their own shape, not just a new colour.
- Menus show pictures of the real models, with a row for each kind of gear.

## Keeping it fast

- Mirrors start off, only one runs at a time, and they switch off when you walk away.
- Bake the light. Keep realtime lights to one or two, and shadows to one at most.
- Combine still meshes and share materials.
- Large textures cost the most memory, so check the biggest ones first.

## Things that catch people out

- A VR menu that only answers to a fingertip feels broken. Give it a canvas with a VRC Ui Shape and real buttons, so the pointer works from a normal distance.
- A menu that closes or stays behind when people walk feels broken. Keep it on the screen until they close it.
- Things held in VR should stay how they were grabbed. Things pinned to the view belong in `PostLateUpdate`.
- Unity can look frozen for 10 minutes while it imports textures. Look at its window before restarting it.
- A clickable canvas needs a VRC Ui Shape and must not be on the UI layer, or it only works with the menu open.
- Baked light doesn't reach avatars by itself. They need light probes or ambient light.
- Packed normals on static models turn black in a build. Keep those as plain floats.
- A tint sent from Udon does nothing if the shader doesn't have that property, and gives no error.
- Check a photo's time before judging it. Old ones look like failed fixes.
- Bake on the processor. The graphics card baker stalls when the card is busy.
- Udon scripts need a program file each, and a field changed from code has to be copied to Udon. World Tools has `Programs()` and `Save()` for this.
- Mirrors, late joiners and synced objects only show their problems with other people, so test with **Build & Test** and two clients.
- PC and Quest scenes share one world. Uploading the wrong scene for a platform replaces the other's look.
- Background screenshots of Unity can be old. Trust the report files and their times.

## Before saying it's done

Run World health again, take the same photos as before and compare them, walk the routes, count the triangles, read the Console for errors, check Play mode is off, and save. Say what was tested in VRChat and what was only checked in Unity.
