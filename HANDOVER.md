# VRChat animation handover

Everything Claude needs to turn a video clip into an avatar toggle: the method, the tools and the lessons learned over fourteen toggles. Give it to Claude at the start of a chat.

For everything else to do with avatars (models, poses, props, outfits, Quest versions), use [HANDOVER-AVATARS.md](HANDOVER-AVATARS.md). For worlds, use [HANDOVER-WORLDS.md](HANDOVER-WORLDS.md).

## Start a chat

Paste this in, attach your clip, and fill in the brackets:

```
The tools are in https://github.com/LiamKelly96/VRChat-Tools. Clone it and read HANDOVER.md first.
Reuse the tools in there. Don't rebuild them.
My Unity project is at: [folder]
My avatar is called: [its name in the scene]
What I want: [new toggle from this clip / change to an existing one]
Who to follow in the clip, start and end times, and any props: [notes]
```

To keep usage down:

- One animation per chat. Start a fresh chat for the next one.
- Trim the clip to the part you want.
- Put all your notes in one message, with times (“0:26, left hand looks flat”).
- Claude: each builder script is 80 to 115 KB. Search it for the part you need; don’t read it whole.

## You need

- Unity 2022.3 with the VRChat Avatars SDK 3.10 or newer
- [Modular Avatar](https://modular-avatar.nadena.dev/), and Gesture Manager if you want to film
- The Claude desktop app on the computer with Unity, with your project folder added
- Python with numpy, scipy and OpenCV, plus ffmpeg. Claude usually has these on its side.

**The first time, on your own avatar:** the builders were made for an avatar called Chiffon. Ask Claude to fit them to yours before anything else:

- `AvatarName` at the top of the builder
- The face shape names in `face.py`, which have to match your avatar's own
- The folder of gesture expressions in `BuildFace`
- Prop sizes and heights, which suit an avatar with its head about 1 metre up
- `Others`, the list of toggles already on the avatar. It can be empty to start with, but this hasn't been tried, so check it builds.

Body movement scales to the avatar's height by itself.

## House rules

Change these to suit you. They're good defaults.

- Upload only when asked to, and as Private.
- Never add a VRC Spatial Audio Source to a toggle. It makes the sound quiet. Use 2D sound at volume 1.
- Keep the clip's own sound level, and only boost it when asked.
- Every toggle goes in one Animations menu, and only one plays at a time.
- Ask before deleting anything or making anything public.
- Leave Unity out of Play mode when finished.
- Don't publish TV clips or their sound.

## The tools

They’re together in [`tools/`](tools/README.md). Look there first. Copy what you need into a folder of its own; the Python scripts write to `/mnt/user-data/outputs/<Folder>/`, so change that if you run them yourself.

| Need | Use | Notes |
| --- | --- | --- |
| Starting point for a new toggle | `nobody-look/unity/Editor/NobodyLookBuilder.cs` | Cleanest copy of the engine, natural hands already in |
| Starting point when props are held, passed or drunk from | `the-liquor/unity/Editor/LiquorBuilder.cs` | Same engine, plus reaching, hand-overs, a pocket, a table and a moving drink |
| Kneeling, or paper, cards and other flat things held in one or both hands | `tools/builder-parts.md` | Code to add to a builder, with how to use it |
| Something that hangs and swings: a rope, chain or bag | `tools/builder-parts.md` | Code to add to a builder. No phys bones needed |
| A stick, cane or pointer, held in either hand or both, passed over, or touching an exact spot | `tools/builder-parts.md` | Code to add to a builder, with how to use it |
| A second character performing beside the avatar, scene changes with a set for each, sitting up high, or floating | `tools/builder-parts.md` | Code to add to a builder, with how to use it |
| Movement for long clips or several performers | `tools/scripts/acting.py` | Short rows of poses and named hand shapes. Feet step by themselves |
| Clothes and suits that bend with the body | `tools/scripts/shapes.py` | `Skin` and `skins()` |
| Checking a character before using it as the second performer | `tools/unity/ActorProbe.cs` | Bones, and what each face shape really does |
| Reading lips off the picture for lip sync | `tools/scripts/mouths.py` | Follows each mouth and lays it out in strips, 8 pictures a second |
| Posters, charts and signs for props | `tools/scripts/paint.py` | Paints original animals, people and objects from simple shapes |
| Modelling props without Blender | `tools/scripts/shapes.py` | Simple shapes in, files the builder can load out |
| A room with a window, desk, PC and rolling chair | `tools/scripts/room_set.py` | Ready to use. The window slides, the screen lights up and the chair rolls |
| Sitting, climbing over things, hands on a mouse, keyboard or table | `tools/builder-parts.md` | Code to add to a builder, with the timings that worked |
| Example of turning one builder into another | `the-liquor/analysis/extras/gen.py` | Renames everything, then adds `plan.cs` (prop timing) and `props.cs` (prop models) |
| Body movement for talking scenes | `nobody-look/analysis/motion.py` | Poses go in, smooth motion comes out |
| Body movement for dances | `napoleon-dance/analysis/` | Steps, moonwalk, floor moves, running, stage travel |
| Lip sync and expressions | `nobody-look/analysis/face.py` | Reads `mouth.txt`, `expr.txt` and the sound |
| Sheets of frames for studying a clip | `tools/scripts/sheet.py` | Any stretch, speed or crop |
| Loud sound without shifting its timing | `tools/scripts/louder.py` | Only when a boost is wanted. Has a gentler setting for music |
| Seeing props without Unity | `tools/scripts/render.py` | Draws meshes in seconds, on the avatar's real shape if you have it |
| Getting the avatar's real shape | `tools/unity/AvatarSurface.cs` | For fitting hats, badges and holsters. Never publish the file it makes |
| Build and test in one go | `tools/scripts/unity_run.sh` | Stops if a script is broken, so the old version isn't built again |
| Finding flipping forearms and bent wrists | `tools/scripts/hand_check.py` | Run it after every build |
| Comparing stills with the clip | `tools/scripts/side_by_side.py` | Pairs them up by time |
| Finding a natural grip for a small prop | `tools/unity/GripTest.cs` | Photographs several tries side by side in seconds |
| Filming | `tools/unity/ClipFilmer.cs` | Has camera moves for the three example toggles. `Only` films just one |
| Small videos for Discord | `tools/scripts/encode.sh` | Aims to stay under 20 MB |
| Checking Play mode is off | `tools/unity/PlayCheck.cs` | Unity writes the answer to a file |
| The Animations submenu | `tools/unity/AnimationsMenu.cs` | Run once per avatar |
| A cut-down copy of an avatar | `tools/unity/AvatarCutdown.cs` | Keeps one outfit, removes the outfit menu |
| Making avatars lighter as they upload | `tools/unity/AvatarOptimise.cs` | Also needs `AvatarMeshSimplify.cs`. Has before and after tests |
| Finding out what makes an avatar heavy | `tools/unity/AvatarReport.cs` | Changes nothing |
| Running Unity menus from a text file | `tools/unity/ClaudeQueue.cs` | For any project. Works, and saves most of the clicking |

## Making a new animation

The movement is written as timed poses read off the clip, then smoothed. Automatic tracking alone was never good enough.

1. **Study the clip.** Find the cuts and the camera moves. Make sheets of stills with `sheet.py`, about 10 a second for fast parts. Go back for close-ups of the hands, feet and face.
2. **Write the poses.** List chest turn, lean, bend, head turn, nod, head tilt, knees, wrist positions, hand shapes, foot landings and stage position, each with a time. Wrist positions are in arm lengths from the shoulder.
3. **Write the hands separately.** Each line is a time, the right hand, then the left: `27.3|O .7 .7 0 f|F`. That’s the shape, where the fingers point (right in the picture, up, towards the viewer) and where the palm faces.
   - Shapes: O open, S flat and stiff, F fist, P pointing, R relaxed, L loosely curled, `-` no instruction.
   - Palm: f front, b back, u up, d down, l left, r right.
4. **Run `motion.py`.** It smooths the poses, adds follow-through and writes the motion file.
5. **Do the face.** Mark mouth shapes and expressions by eye, then run `face.py`. What you can see beats what you can hear.
6. **Do the sound.** Cut it to match and keep the clip's own level. When making it mono, average the two channels (`pan=mono|c0=0.5*c0+0.5*c1`) and compare `volumedetect` with the clip: plain `-ac 1` came out 3 dB louder. If a boost is wanted, use `louder.py` (about -7 to -10 LUFS) and check the timing hasn’t moved.
7. **Make the builder** from the Nobody Look one. Change the names, parameter, menu entry and props. List every existing toggle in the new builder's `Others`. The older builders don't need changing or rebuilding: the newest one handles the switching both ways.
8. **Plan the way back.** If the clip ends in a different pose from the start, add a few silent seconds after the sound to get back, so the loop joins.
9. **Protect prop contact.** In the builder, `keep` says when a hand is holding or touching something. Set it for those moments, or the natural hand movement will pull the hand off the prop.
10. **Build, run the test, compare** stills with the clip at the same times using `side_by_side.py`, and fix the worst first. Expect several rounds, at about a minute each.
11. **Look at the hands close up,** and at the quick moments frame by frame, about 10 a second.

## What makes it look good

These came from a lot of feedback, and the newest builder does most of them already.

| Part | What works | What looked wrong |
| --- | --- | --- |
| Feet | Planted feet stay locked; every move is a real step | Floating and sliding |
| Hips and shoulders | Weight shifts over the standing leg, shoulders move with the arms | A stiff block from hips to neck |
| Arms | Kept at least 50 mm apart, elbows planned ahead | Arms cutting through each other |
| Forearms | Turns planned over the whole clip, within 85° either way | Twisting too far, then flipping round |
| Wrists | Soft bend, trail the arm slightly, then settle | Locked to a fixed direction |
| Fingers | Slightly curled, moving one after another | Flat paddles |
| Held poses | Slight drift, breathing | Freezing |
| Stage | Travels where the performer does, really runs | Dancing or running on the spot |
| Standing still | Hands rest on top of the thighs | Hands held out from the body |
| Head | Tilt and nod, not only turning | Face always level |
| Other people in the scene | Chest leans, neck bends, head settles last | Head and neck as one stiff piece, sliding through the collar |
| Props | Swap between hand, air and table within about 5 mm | Props jumping |
| Flat props | Straight fingers behind, thumb in front | Curled fingers poking through the page |
| Things pulled out of other things | Slide clear, then turn | Cutting through the envelope or pocket |
| Dropping to the knees | Falls faster and faster, dips, then settles. Knees land about a shin in front of the feet, so the feet only roll over | Sinking at one speed, feet sliding |
| Small held props | Turned about 30° in the hand, thumb over the front corner, fingers behind | Stuck flat to an open palm, or fingertips poking through |
| Open hands | All the fingers spread | Ring and little finger folding in |
| Big sleeves | Hands a little further out from the face and neck than in the clip. Holding something up: fingers towards the viewer, palm down | Gestures hidden inside the sleeve, props coming out through the cloth |
| Long sticks | The tip touches exactly, the stick slides a little in the fist to manage it | The tip floating off the board or going through it |
| Sitting down | Leans forward, sinks a touch too far, settles back up | Dropping straight down and stopping dead |
| Climbing over things | Sits astride for a moment, feet go up, across and down, round the hips | Legs crossing, knees flipping for a frame |
| Hanging props | Heavy and well damped, up to about 50° of swing, then settling | Flying out sideways when lifted |

When the camera in the clip moves, work out the camera first. Otherwise its movement gets mistaken for the performer’s.

If the performer faces sideways, write the poses as if they faced the front, then turn the whole body with the `RYAW` channel. Turning only the chest and hips makes leans and head tilts go the wrong way. The builder's hip and foot sums assume a front view, so anything measured from the hips has to be turned as well.

## Working Unity

Claude can run Unity from its menus in the background, so you can keep using the computer. Only uploading needs the full screen.

### Build

The quick way is the queue. Put `ClaudeQueue.cs` in `Assets/ClaudeQueue/Editor/`, run **Assets > Refresh** once from the menu, then write lines like these to `ClaudeQueue/queue.txt` and wait for `ClaudeQueue/log.txt`:

```
Assets/Refresh
wait 5
status
Tools/The Liquor/1 Build and add to avatar
wait 3
Tools/The Liquor/2 Test build and stills
```

[`unity_run.sh`](tools/scripts/unity_run.sh) does all of this, and stops if a script is broken. A whole round takes about a minute. When the job is done, move the script and its `.meta` out of `Assets`, then run **Assets > Refresh** from the menu again.

By hand:

1. Copy the changed files into the project’s `Assets/<Folder>/`.
2. **Assets > Refresh**. Script changes take about 85 seconds, motion or face files about 15.
3. Check for script errors in `Library/Bee/tundra.log.json` (search for `error CS`).
4. **Tools > \[toggle name\] > 1 Build and add to avatar**. Allow 30 to 45 seconds each.
5. Check the new file times in `Assets/<Folder>/Generated/`, and the log in the toggle’s `_Preview` folder.
6. Run the test. Use the newest toggle's test: it tries every toggle on, off and over to each other.
7. Run `hand_check.py` on the project and fix anything it marks.

With several versions of Unity installed, give the full path to the right `unity.exe` when asking for access. The name alone can find another version.

If Unity is the window you're using, menu presses are refused. Click on something else.

### Film

1. Copy `ClipFilmer.cs` to `Assets/Filmer/Editor/` and refresh. For a new toggle, add its line to `All`. Set `Only` to film just that one.
2. Use **Tools > Film Clips > 3 Quick close look** to check hands (about 5 minutes), or **1 Film all** for full quality (about 2 minutes for each minute of footage). It can hide a second avatar while it films, so Gesture Manager picks the right one.
3. Wait for `ALL DONE` in `Film_Temp/log.txt`. Play mode stops by itself.
4. Add each toggle’s sound with ffmpeg, starting at 0 seconds. Use `apad` so the end isn’t cut off.
5. Delete `Film_Temp` and `Assets/Filmer`. The raw footage is about 280 MB a minute.

### Upload

1. Release the background hold on Unity, ask for full-screen control, then open Unity again to bring it to the front.
2. In the VRChat SDK panel, check that **Selected Avatar** is the right one and that it says Private, and note the version number. **Check this last:** any script reload can change it back to another avatar, so refresh and wait first.
3. Close any old “Upload Succeeded!” box, because it covers the button. Then click **Build & Publish**.
4. After about 12 seconds it should say “Building Avatar”. It finishes in 1 to 3 minutes.
5. Confirm the version number went up, then give the screen back.

The avatar list opens under **Selected Avatar** and shows in a background screenshot. Release Unity's window before clicking the name.

If the avatar list won't open, click the **Authentication** tab, then **Builder**, and try again. That also redraws the panel when it still shows the last upload.

The SDK panel in a background screenshot can be hours old, and show a different avatar from the one that's really selected. Always click **Authentication**, then **Builder**, before trusting it.

If the full-screen picture shows a big dark block over Unity, that's only another window being masked. Clicks still land. Check each one with a background screenshot of Unity's own window, and release that window before the next click.

## Making a world instead

Copy [`tools/world/`](tools/world/README.md) into `Assets/WorldTools/`. It has doors, teleports, mirrors, buttons, seats, a dimmer, checks, photos, light baking and a Quest version. It hasn't been run in Unity yet, so do its first-run steps in a copied project. The [world building skill](.claude/skills/vrchat-world-building/SKILL.md) covers the rest.

## Checks and past mistakes

Look at the hands close up, in motion, before calling it done. The stiff hands got uploaded because only wide stills were checked.

**Good numbers in the build log**

- Planted feet creep about 1 mm on average, and under 5 mm at worst.
- Forearms stay within 88° either way.
- Arms closer than 50 mm: ideally 0 frames.
- Prop hand-overs within about 5 mm.

**Mistakes not to repeat**

- Never animate VRChat's talking shapes (`vrc.v_*`, or whatever the avatar's LipSync list names) in any clip. Just having one in the FX layer holds it still, even with every toggle off and Write Defaults on or off, and the avatar stops lip syncing. Use the ordinary mouth shapes they're made of: the builders swap them over in `WithoutVisemes`. Then run **Tools > Viseme Check** (`tools/unity/VisemeCheck.cs`).
- Lip sync from the sound alone moves the wrong person's mouth, and misses silent smiles. In close-ups, read the lips off the picture with `mouths.py`, for everyone in the shot, and let the sound fill in only what can't be seen.
- Set `preloadAudioData` on long sounds. Otherwise the first play can start late, and every mouth is out until it loops.
- Anything put on a second performer has to be added after her avatar parts are stripped off, or it's stripped too.
- Look at a second character's face shapes with `ActorProbe.cs` before planning the lip sync. A borzoi's "mouth" shapes turned out to wave its whole snout.
- Measure how near a long nose, hat or prop comes to the other performer over the whole clip, and pull it in or step back where it touches.
- Baggy sleeves and trousers won't fit inside a suit. Switch those clothes off for the scene, and back on in the reset clip too.
- Piping a script into `head` can stop it before it has written all its files. The next build then used an old one. Write to a file and read that.
- Put a floor in the test pictures for anything on the ground, and a first-person view for anything meant to be read.
- Step through every prop change about 10 pictures a second **before** uploading. A letter that cut through its envelope for a moment was only spotted afterwards.
- A background screenshot of Unity can be old. Trust file times and logs, and have Unity report whether play mode is off.
- If a script that edits the builders fails, stop there. Otherwise the old version gets built again.
- Back up a toggle’s folder and the scene before a big change to it.
- Check other people in the scene as closely as the avatar, **in motion**. A driver with a stiff neck once got uploaded with it poking through his collar, because only stills of him were checked. Give anyone who turns their head a chest and a bending neck, and measure the clipping over the whole clip.
- In the C# that `gen.py` puts together, a `//` comment in the middle of a long line hides the rest of the line. Use `/* */`.
- When a hand has to reach something, don't trust the first pass. Wrist limits pull it off, so measure the miss and correct it (`miss` in the Liquor builder).
- Don’t put a duplicate time in a pose table. The smoothing breaks.
- When the clip cuts to someone else, check whose voice it is before doing the lip sync, and keep the performer's mouth shut for other people's lines.
- If the performer's wide or raised eye is on the other side, swap the `_L` and `_R` face shapes in `face.py`.
- Before publishing, check the hand on a long prop at both ends of its reach. The build log prints how far each fist misses.
- A hand resting on something that's about to move has to let go first. The right hand jerked because it was still on the far end of the stick when the stick swung.
- For a picture that gets touched or pointed at, write the places down as shares of the picture (0 to 1) and use the same numbers for drawing and for the movement.
- Building again replaces the toggle, so anything changed by hand in the scene is lost.
- Before building, say plainly which parts of the request won't be made, and wait for an answer. A whole toggle was once built without the parts it was for, and had to be deleted.
- If a glowing material comes out dark, Unity has dropped the glow. Set `globalIlluminationFlags` as well as the keyword (`tools/builder-parts.md`).
- ffmpeg can carry the picture track into an `.ogg`. Add `-vn` when cutting the sound.
- After changing a prop or an outfit, run **Tools > Avatar Optimise > Compare before and after** and look at the close-ups. Simplifying to a fixed share once ate the leprechaun's legs and rounded off the trouser studs, so it now works to a distance limit.
- Play mode brings Unity to the front. Ask before using it.
- If the SDK panel's avatar list won't open after a test, it's holding a test avatar that has gone. Reload the scripts, then open its Authentication tab.
