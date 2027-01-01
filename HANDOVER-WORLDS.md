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
| Moving one part of a merged model by hand | World Tools > Move parts of a model |
| The Scene view ignoring the mouse | World Tools > Mouse is stuck |
| Finding out what fills the download | World Tools > Check > What takes up space |
| Many pictures on one sheet, or close-up crops | [`photo_sheet.py`](tools/scripts/photo_sheet.py) |

## Two ways to work

**An existing world, or a small one:** edit the scene, with World Tools to add and check things.

**A big new world:** write a builder that makes the whole scene from code. It's more work at first, but every later change is a small edit and a 4 minute rebuild, nothing drifts, and a fault can be fixed everywhere at once. Once you start this way, don't edit the scene by hand unless you mean to stop rebuilding for a while.

## Building from code

- **Keep the world's ID.** Save the blueprint ID to a file and put it back after each build, or every build makes a new world on VRChat.
- **Set the random numbers again for each model.** Otherwise changing one model moves everything built after it, and all of it needs repainting.
- **Keep a list of spots to leave clear.** Doors, signs, paths, seats and characters add themselves to it, and trees, rocks and plants check it.
- **Read the height of the ground at each corner of a thing, not just its middle.** Most floating and buried objects come from this. Give buildings foundations that go down.
- **Cut pools into the ground, then fill them.** Spread the water out from the middle until it meets the bank. A flat disc always shows an edge.
- **Copies share a texture.** Draw each kind of tree or house a few times and stamp it around.
- **Write things down as you build:** what was placed, what found no room, and how much is waiting.

## When someone wants to move things by hand

People like to nudge a tree or a fence themselves, and a rebuild would undo it.

- Back up the scene before the first move, so the two can be compared later.
- From then on, **don't rebuild**. Give every new feature a menu item that puts it into the open scene, and add the same thing to the builder.
- Make those menu items safe to run twice: find the old object and update it, instead of adding another.
- When they've finished moving things, copy the moves into the code. Then rebuilding is safe again.

## Characters and textures

- Sculpt characters as one soft skin, not separate parts. Make thin hard things such as glasses, claws and buckles as clean pieces of their own, or they come out ragged.
- Small things need more detail for their size. Draw anything under half a metre at ten times the size and shrink it when it's saved (`Kit.Small` in World Art). It's the easiest way to stop tackle, cups and tools looking blurry.
- Give each item in a set its own shape and story, not just its own colour. A row of recoloured drums looks unfinished.
- Turned shapes have flat caps on their ends. Anything set into the front, like a dial or a fan, has to sit in front of the cap or it can't be seen.
- **Colours leaking between parts** means the pieces are too close together in the texture. Leave at least 4 dots of each piece's own colour round it, more on bigger textures, and line pieces up with 4-dot blocks, because that's how textures are squashed. `bake.py` does this. For models already in a scene, `bake.py --respace` writes a `.move` file for each one, saying where every piece was and is now. Applying it to the meshes needs a small script of your own.
- Shrinking a mesh also slides the paint. Set how far it may slide much smaller than a dot of texture.
- Tiling materials look cheap up close. Give each model its own unwrapped texture, with the shading painted in.
- Look at a model from behind and underneath as well. That's where most of the faults were.
- When you shrink a picture whose transparency holds something else, such as glow, resize each channel by itself. Otherwise the clear parts wipe out the colours, and the bumps and shine come out flat.

## Menus and shops

- Show a picture of each thing. Photograph the real models with a script, so the menu always matches the world.
- Give each kind of gear its own row, with one ticked in every row. In one mixed list, picking a line leaves the reel ticked, and it looks like a bug.
- Show the choice on the thing itself. If someone picks a reel, it should be on their rod.
- Check labels from where a customer stands. They can end up inside a counter.
- **Keep menus on the screen.** People walk while they read, so a menu that closes when they move, or gets left behind, feels broken. If you point by looking, don't stick it to the eyes: hold it still while they stand, catch up when they look past its edge, and keep it in the middle while they walk. In VR, tie it to the play space. `WorldViewPanel.cs` does all this.
- **On a desktop, a busy menu works best filling the screen.** Pointing by turning your head is hard for people. Hide the world, call `Immobilize`, stick the panel to the camera, and move a cursor by how far the view turned since the last frame. Keep VR as a panel in the world.
- **Let what people click stay put.** If a details panel follows the pointer, it changes on the way to the button. Show what they point at only until they've clicked something.
- **Signs can show through a menu** even when it's drawn over everything, if they have a higher sorting order. Give the menu's renderers a higher one.
- **The same goes for speech bubbles.** Over the speaker's head up close, at the bottom of the screen once you step away, with a click anywhere for the next page.
- Leave room for every item in the game, not just the ones a new player owns. Test it with everything unlocked.

## Money and levels

- Work it out with a simulation before touching the prices: how long to each level, and how much someone has then. Aim for each new thing to be affordable at about the level that unlocks it.
- Check quests, awards and chests as well as the main way of earning. Here they were most of the problem.
- After changing what something pays, search the dialogue for the old number.

## Sky

- Clouds look best as real shapes, lit from above, the right and the left, and saved as three greys. The shader mixes them by where the sun is, so one picture works all day. [`sky/clouds.py`](tools/world-art/sky) draws them.
- Blend the bottom of the sky into the fog colour. Otherwise islands fading into the fog glow against dark clouds.

## Sound

- [FreePD](https://freepd.com) for music, and Freesound filtered to CC0 for sounds, need no credit. Write down where each came from anyway.
- Keep the same file names when swapping sounds, and nothing in the scene has to change.
- Stream long music, keep long loops compressed, and give players a volume setting that's remembered.

## Udon

- **Things people pass to each other** need to come from a shared set. Something that belongs to one player can't change hands. Put the position sync on the part you grab and the details on a script above it, because VRChat won't run both kinds of sync on one object.
- **Menus in VR need a pointer.** A panel that only answers to a fingertip feels broken. Lay a see-through canvas with a `VRCUiShape` and ordinary buttons over it. Keep it on the Default layer, with each button calling the script through `SendCustomEvent`.
- Size panels to the player's eye height, so they're in reach for small and tall avatars.
- Objects held in VR should stay how they were grabbed. Only move them for desktop players.
- Things pinned to the view, like a map or a fight bar, belong in `PostLateUpdate`, or they lag behind. On a desktop, pin them to `VRCCameraSettings.ScreenCamera`, not the player's head, or they float in front of the avatar in third person. Give them `ZTest Always` and a late render queue so scenery can't cover them.
- A seat needs `disableStationExit`, or pressing a move key throws the player out. That matters for anything they drive.
- Shader IDs kept in a field break when scripts reload. Mark them `[System.NonSerialized]`.
- Colours sent to a mesh, text or shader from code need `.linear`.
- Anything everyone should see the same, like weather or events, can be worked out from the network time. Then there's nothing to sync.
- To tint one object from Udon, use a `MaterialPropertyBlock` and a colour property the shader really has. A missing one does nothing, without any error.
- When something changes the look of a synced object, sync the choice and have everyone dress it from that.
- Making lighter far versions of models built from many small parts can lose whole parts. Photograph each next to the original. Leaving small things out when they're tiny is safe.
- Deleting a synced or clickable object can leave an empty entry on the scene descriptor's network ID list, and then the world doesn't start. Take empty entries off `NetworkIDCollection` in the same step.
- New scripts need a program asset before the build can use them.

## Quests and stories

- Keep the story in a data file, with who says what and who stands where at each step. Then a new quest is mostly writing.
- Give everyone their own progress. Switch people on and off for each player instead of moving them, and only while nobody's looking.
- Only count a conversation once it's been heard to the end.
- Put a way to start over in the menu, or nobody can test it twice.
- Write a script that plays every quest from start to finish, and run it after each change.
- If somebody can be in two places, take them out of the first one a step early, while the player is far away. Otherwise they're seen twice.
- When quests can be done in any order, check every line that sends the player to somebody else. They may have been already.
- When somebody has lines in two quests, pick the main story first and let the next click give the other. Test it by clicking until the line you want comes up.
- Swapping people only when the player is far away gets stuck if their two places are close together. Also let it happen when they're behind the player.
- For deliveries, take the cheapest first, never take anything marked as a favourite, and keep count between visits.

## Seats, boats and water

- **Everybody's a different size,** so a fixed seat height is wrong for most people. Measure their hips once they've sat down and move the station's enter point. `WorldSeat.cs` does it, and everyone's own game can do it without syncing.
- **For lying down,** give the station a pose made of muscles, so it fits any avatar. Offer a plain seat in VR.
- **To keep water out of a boat,** lay an invisible sheet across the hull just above the waterline. It writes depth, draws no colour and goes before the water.
- **Swimming** is gravity at 0 and a velocity set every frame. If it's limited, make jumping cost some too, or people hop across. Water needs an underside, and thick fog when your eyes go under.
- **A world that loops** needs the same view on both sides of the join. Close mist in near the edge, move the boat by exactly the width of the world, and shift anything drawn by its position, such as waves, by the same amount.
- **Skins** are cheapest as patterns in the shader, with each corner of the model saying which part it's on. No extra textures.

## Checking

1. **Take the same pictures after every build** and look at all of them. Include night, sunset, storm and fog.
2. **Fix what a screenshot shows everywhere it happens**, not only in that spot.
3. **Walk the routes** with a script. It finds lips, gaps and blocked doors that pictures don't.
4. **Play it by script:** do the main thing in the game, press every menu page, ride every lift, and count errors.
5. **Update the tests when a menu changes.** A test that presses buttons by number fails quietly when they're renumbered.
6. **Check the time on a report or picture** before judging it. An old one looks just like a failed fix.
7. **Count triangles before and after.** Rounder shapes nearly doubled them on two islands without anyone noticing. Small balls don't need many sides.
8. Say what was only tested in the editor. A headset, a second player and a rejoin all need real people.

## Download size

- Look at the last build first. Bump and shine pictures barely compress, and at half size nobody can tell.
- Storing mesh corners in smaller number formats saves a lot. **Leave normals and tangents as plain floats on anything marked static**, or static batching scrambles them and the models go black, often only noticed at night.
- Cut triangles only where the surface moves by a few millimetres. Leave leaves, water and characters alone.

## Unity

- **Adding a script to an object that's already on VRChat's network list stops the upload,** with "AssignSceneNetworkIDs reported a failure" in a pop-up that waits for somebody to press OK. Take that object's entry out of the scene descriptor's `NetworkIDCollection` and upload again. If an upload is silent for twice as long as usual, look at Unity's window.
- **"Spend more time enjoying the app" in the middle of an upload,** from an account that's allowed to upload, can be a passing fault. Press OK, run **World Tools > Upload > Check** to see who's signed in, and try once more. If it says it again, the owner has to look at their account.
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
