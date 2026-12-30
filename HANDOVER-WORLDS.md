# VRChat worlds handover

How to make and change worlds with Claude. It comes from building a whole fishing world from code: six islands, a game with saving and menus, characters, weather and boats.

## Start a chat

Paste this in and fill in the brackets:

```
The tools are in https://github.com/LiamKelly96/VRChat-Tools. Clone it and read HANDOVER-WORLDS.md first.
Reuse the tools in there. Don't rebuild them.
My Unity project is at: [folder]
What I want: [the change, or the world you have in mind]
Upload it when done: [yes / no]
```

Send screenshots of anything that looks wrong, all together. Back up the project first.

## What to use

| Need | Use |
| --- | --- |
| Doors, mirrors, seats, health checks, photos, light baking, Quest version | [World Tools](tools/world/README.md) |
| Models built from code, painted textures, water, waterfalls, sculpted characters | [World Art](tools/world-art/README.md) |
| Running Unity menus from a file, without clicking | [`ClaudeQueue.cs`](tools/unity/ClaudeQueue.cs) and [`unity_run.sh`](tools/scripts/unity_run.sh) |
| Many pictures on one sheet, or close-up crops | [`photo_sheet.py`](tools/scripts/photo_sheet.py) |

## Two ways to work

**An existing world, or a small one:** edit the scene, with World Tools to add and check things.

**A big new world:** write a builder that makes the whole scene from code. It's more work at first, but every later change is a small edit and a 4 minute rebuild, nothing drifts, and a fault can be fixed everywhere at once. Once you start this way, never edit the scene by hand.

## Building from code

- **Keep the world's ID.** Save the blueprint ID to a file and put it back after each build, or every build makes a new world on VRChat.
- **Set the random numbers again for each model.** Otherwise changing one model moves everything built after it, and all of it needs repainting.
- **Keep a list of spots to leave clear.** Doors, signs, paths, seats and characters add themselves to it, and trees, rocks and plants check it.
- **Read the height of the ground at each corner of a thing, not just its middle.** Most floating and buried objects come from this. Give buildings foundations that go down.
- **Cut pools into the ground, then fill them.** Spread the water out from the middle until it meets the bank. A flat disc always shows an edge.
- **Copies share a texture.** Draw each kind of tree or house a few times and stamp it around.
- **Write things down as you build:** what was placed, what found no room, and how much is waiting.

## Characters and textures

- Sculpt characters as one soft skin, not separate parts. Make thin hard things such as glasses, claws and buckles as clean pieces of their own, or they come out ragged.
- Tiling materials look cheap up close. Give each model its own unwrapped texture, with the shading painted in.
- Look at a model from behind and underneath as well. That's where most of the faults were.
- When you shrink a picture whose transparency holds something else, such as glow, resize each channel by itself. Otherwise the clear parts wipe out the colours, and the bumps and shine come out flat.

## Udon

- **Menus in VR need a pointer.** A panel that only answers to a fingertip feels broken. Lay a see-through canvas with a `VRCUiShape` and ordinary buttons over it. Keep it on the Default layer, with each button calling the script through `SendCustomEvent`.
- Size panels to the player's eye height, so they're in reach for small and tall avatars.
- Objects held in VR should stay how they were grabbed. Only move them for desktop players.
- Things pinned to the view, like a map or a fight bar, belong in `PostLateUpdate`, or they lag behind.
- A seat needs `disableStationExit`, or pressing a move key throws the player out. That matters for anything they drive.
- Shader IDs kept in a field break when scripts reload. Mark them `[System.NonSerialized]`.
- Colours sent to a mesh, text or shader from code need `.linear`.
- Anything everyone should see the same, like weather or events, can be worked out from the network time. Then there's nothing to sync.
- New scripts need a program asset before the build can use them.

## Checking

1. **Take the same pictures after every build** and look at all of them. Include night, sunset, storm and fog.
2. **Fix what a screenshot shows everywhere it happens**, not only in that spot.
3. **Walk the routes** with a script. It finds lips, gaps and blocked doors that pictures don't.
4. **Play it by script:** do the main thing in the game, press every menu page, ride every lift, and count errors.
5. **Count triangles before and after.** Rounder shapes nearly doubled them on two islands without anyone noticing. Small balls don't need many sides.
6. Say what was only tested in the editor. A headset, a second player and a rejoin all need real people.

## Unity

- If it seems frozen, look at its window. After textures change it can import for 10 minutes and answer nothing.
- Adding or changing an `AssetPostprocessor` makes Unity import every texture again.
- If it isn't importing and still won't compile, restart it. This has happened after uploads.
- Wait for `script errors False` before building. With a broken script, Unity runs the old one and the result looks new.

## House rules

Change these to suit you. They're good defaults.

- Upload only when asked to. You sign in to the SDK yourself, and Claude never needs your password.
- Ask before deleting anything. Leave Unity out of Play mode, with the scene saved.
- Real models with their own painted textures. No shapes stuck together, and no repeating tiles.
- Your own designs. Other worlds are for ideas, not copying.
- Say what was only tested in the editor.
