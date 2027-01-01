# World Tools

A folder you drop into any VRChat world project. It adds ready-made doors, mirrors, seats and so on, and does the checks, light baking and Quest version. It isn't tied to any one world.

> **Partly tested.** It compiles, and World health, Take photos, Walk the routes, Where the triangles go and Recompile have all been used on a finished world. The items under **Add**, the light baking and the Quest version haven't been run yet, so expect a fix or two there and go through the [first run](#first-run). **Move parts of a model**, **Mouse is stuck** and **What takes up space** were used on a finished world, then given new names to go in here. This version of those three hasn't been compiled yet.

## Install

1. Have a world project with the VRChat Worlds SDK. UdonSharp comes with it.
2. Copy this folder into `Assets/WorldTools/`.
3. A **World Tools** menu appears, and the Udon programs are made by themselves.

## World Tools > Add

Everything lands where the Scene view is looking, already wired up. Swap the plain shapes for your own models.

| Item | What you get |
|---|---|
| Door | Swings on a hinge, the same for everyone |
| Pair of walk-through teleports | Two gates that lead to each other |
| Button that switches the selected objects | For you only, or for everyone |
| Mirror with a button | Starts off, switches off when you walk away, and only one runs at a time |
| Seat | A VRChat station you click to sit on. People of every size are put at the right height. On your own model, set `sit` to the station's enter point, placed on the seat's surface |
| Bouncer | Throws people up |
| Pickup that returns | The selected object, synced, going back to its place after 90 seconds |
| Quiet zone | The selected speakers are only heard inside the box |
| Light dimmer | A slider for the selected room. Dims lights, baked light and glow, for you only |

`Udon/WorldViewPanel.cs` keeps a menu on somebody's screen while they walk, turn, drive or use VR. Put it beside your menu script, set `panel`, and call `Place()` when the menu opens and `Away()` when it closes. Your menu does its own pointing. Tick `full` to fill the screen on a desktop, with a mouse cursor to read from `mouse`. VR keeps the panel.

`Shaders/DryInside.shader` keeps water out of a boat. Put it on a flat sheet inside the hull, just above the waterline.

The settings are on each object, with a note when you hover over them. To use one on your own model, add the script from `Udon/`.

## The other menus

Reports go to `WorldTools_Reports/` in the project folder, where Claude can read them.

| Item | What it does | Changes the scene |
|---|---|---|
| Check > World health | Triangles, textures, lights, and things to look at such as unsynced pickups or mirrors left on | No |
| Check > List everything | One line per object, for reading a scene without opening it | No |
| Check > Models | Parts that float without touching anything, and faces that flicker | No |
| Check > Walk the routes | Walks the paths listed in `walk_routes.txt` and says where you'd get stuck or fall through. Run it once to get an empty list | No |
| Check > Where the triangles go | Every model by weight, heaviest first | No |
| Check > What takes up space | The biggest things in the last build, and what fills memory now. Goes to `size.txt` | No |
| Take photos | Pictures from any place, listed in `photos.txt` | No |
| Fix flickering boxes | Pulls overlapping faces apart by 3 mm | Yes, with undo |
| Move parts of a model | Breaks a merged model into chunks you can move, then **Lock together** joins them where they are, or **Put back** undoes it. The original model stays | Yes, with undo |
| Simplify the selected meshes | Lighter copies at half or a quarter. The originals stay | Yes, with undo |
| Bake lighting | Draft or Good settings, then bakes. Progress goes to `bake.txt` | Yes |
| Make Quest version of this scene | Saves a second scene with mobile materials, smaller mirrors and no realtime shadows | Makes a new scene |
| Mouse is stuck | Frees the Scene view when it acts as if a mouse button is still held. It also does it by itself. Windows only for the automatic part | No |
| Save a safety copy of the scene | A dated copy in `SceneBackups/`, without saving the scene itself | No |
| Upload > Check, Test build, Upload | Uploads from a menu, using the world named in `WorldUpload/target.txt`, and only if everything matches. Keeps the name, picture and who can see it. You have to be signed in and have accepted VRChat's ownership message yourself. Needs SDK 3.10 | No |
| Recompile Udon scripts | Rebuilds the Udon programs and says whether there are errors | No |

**Quest version:** the PC scene stays as it is. Custom shaders and cut-out materials are left alone and listed in `quest.txt`, so check those on a headset. If you try to upload the wrong scene for a platform, it asks first.

Copied materials and meshes go to `Assets/WorldTools_Made/`.

## First run

1. Copy the folder in and check the Console for red errors.
2. Run **Recompile Udon scripts**. `udon.txt` should say `False`.
3. Add one of each item to an empty scene and run **Check > World health**.
4. Try them with the VRChat SDK's **Build & Test**.
5. Run **Make Quest version of this scene** and read `quest.txt`.

## Video

For Plex and YouTube in a ProTV world, see [Lantern Panels](https://github.com/LiamKelly96/Lantern-Panels).
