# Tools

Every reusable tool, in one place. The sound, picture and check scripts take the file names you give them, so nothing needs editing first.

## Quick list

| I want to | Use |
|---|---|
| See lots of frames of a clip at once | [`scripts/sheet.py`](scripts/sheet.py) |
| Cut out the sound and make it loud | [`scripts/louder.py`](scripts/louder.py) |
| Compare stills with the clip, side by side | [`scripts/side_by_side.py`](scripts/side_by_side.py) |
| Check for flipping forearms and bent wrists | [`scripts/hand_check.py`](scripts/hand_check.py) |
| Find a natural grip for a small prop | [`unity/GripTest.cs`](unity/GripTest.cs) |
| See props and check how they fit, without Unity | [`scripts/render.py`](scripts/render.py) |
| Paint a poster, chart or sign for a prop | [`scripts/paint.py`](scripts/paint.py) |
| Model props in Python, without Blender | [`scripts/shapes.py`](scripts/shapes.py) |
| Read lip shapes off the picture | [`scripts/mouths.py`](scripts/mouths.py) |
| Write movement for a long clip, or for several performers | [`scripts/acting.py`](scripts/acting.py) |
| Check a character before using it as a second performer | [`unity/ActorProbe.cs`](unity/ActorProbe.cs) |
| Check an avatar can still lip sync, with Write Defaults on or off | [`unity/VisemeCheck.cs`](unity/VisemeCheck.cs) |
| Get a ready-made room: window, desk, PC and chair | [`scripts/room_set.py`](scripts/room_set.py) |
| Get an avatar's real shape for fitting props | [`unity/AvatarSurface.cs`](unity/AvatarSurface.cs) |
| Refresh, build and test Unity in one command | [`scripts/unity_run.sh`](scripts/unity_run.sh) |
| Film the toggles | [`unity/ClipFilmer.cs`](unity/ClipFilmer.cs) |
| Turn the footage into a video for Discord | [`scripts/encode.sh`](scripts/encode.sh) |
| Put the toggles in one submenu | [`unity/AnimationsMenu.cs`](unity/AnimationsMenu.cs) |
| Make sure Play mode is off | [`unity/PlayCheck.cs`](unity/PlayCheck.cs) |
| Make a cut-down copy of an avatar, with one outfit | [`unity/AvatarCutdown.cs`](unity/AvatarCutdown.cs) |
| Make avatars lighter as they upload | [`unity/AvatarOptimise.cs`](unity/AvatarOptimise.cs) with [`AvatarMeshSimplify.cs`](unity/AvatarMeshSimplify.cs) |
| Find out what makes an avatar heavy | [`unity/AvatarReport.cs`](unity/AvatarReport.cs) |
| Change a model's shape without Blender | [`scripts/fbx.py`](scripts/fbx.py) |
| See what's in a model: bones, weights, face shapes | [`scripts/fbx_model.py`](scripts/fbx_model.py) |
| Draw a model with its texture, without Unity | [`scripts/fbx_draw.py`](scripts/fbx_draw.py) |
| Test build and upload an avatar, PC or Quest | [`unity/AvatarUpload.cs`](unity/AvatarUpload.cs) |
| Let Claude run Unity from text files | [`unity/ClaudeQueue.cs`](unity/ClaudeQueue.cs) |
| Build, check, bake or convert any VRChat world | [`world/`](world/README.md) |
| Make models, painted textures, characters and water from code | [`world-art/`](world-art/README.md) |
| Move one part of a merged world model by hand, then join it up again | [`world/Editor/WorldUnlock.cs`](world/Editor/WorldUnlock.cs) |
| Free a Scene view that ignores the mouse | [`world/Editor/WorldMouse.cs`](world/Editor/WorldMouse.cs) |
| See what fills a world's download | [`world/Editor/WorldSize.cs`](world/Editor/WorldSize.cs) |
| Look at lots of pictures on one sheet, or crop into them | [`scripts/photo_sheet.py`](scripts/photo_sheet.py) |

## Starting files for a new animation

These stay with the toggles they made. Copy them and change the poses.

| Job | File |
|---|---|
| Unity builder, with the newest movement and natural hands | [`NobodyLookBuilder.cs`](../nobody-look/unity/Editor/NobodyLookBuilder.cs) |
| Unity builder for props that are held, passed or drunk from | [`LiquorBuilder.cs`](../the-liquor/unity/Editor/LiquorBuilder.cs) |
| Kneeling, or paper, cards and other flat things held in one or both hands | [`builder-parts.md`](builder-parts.md) |
| A stick or pointer, passed between hands or touching an exact spot | [`builder-parts.md`](builder-parts.md) |
| Something that hangs and swings, like a rope, chain or bag | [`builder-parts.md`](builder-parts.md) |
| Sitting down, or climbing over or through something | [`builder-parts.md`](builder-parts.md) |
| Hands on a mouse, keyboard, table or anything else in the room | [`builder-parts.md`](builder-parts.md) |
| Turning one builder into another | [`gen.py`](../the-liquor/analysis/extras/gen.py), with [`plan.cs`](../the-liquor/analysis/extras/plan.cs) and [`props.cs`](../the-liquor/analysis/extras/props.cs) |
| Body movement, talking scenes | [`motion.py`](../nobody-look/analysis/motion.py) |
| Body movement, dances | [`napoleon-dance/analysis/`](../napoleon-dance/analysis) |
| Lip sync and expressions | [`face.py`](../nobody-look/analysis/face.py), [`mouth.txt`](../nobody-look/analysis/mouth.txt), [`expr.txt`](../nobody-look/analysis/expr.txt) |
| Working out camera moves | [`cam.py`](../napoleon-dance/analysis/cam.py) |

The whole method is in [HANDOVER.md](../HANDOVER.md).

## Using the scripts

They need Python with numpy, scipy and OpenCV, plus ffmpeg.

```
python3 sheet.py clip.mp4 out.jpg --from 10 --to 12 --fps 10
python3 sheet.py clip.mp4 out.jpg --at 3.2,5,7.75 --crop 100,50,500,450

python3 louder.py clip.mp4 My_Audio.ogg --start 18 --length 38.5
python3 louder.py clip.mp4 My_Audio.ogg --music --target -9

python3 side_by_side.py clip.mp4 stills.jpg preview_times.txt out.jpg --start 18

python3 hand_check.py "path/to/your Unity project"

bash encode.sh Started_Blasting 68.6 path/to/sound.ogg

bash unity_run.sh "path/to/your Unity project" "Tools/The Liquor/1 Build and add to avatar" "Tools/The Liquor/2 Test build and stills"
```

- `louder.py` reports how far the timing moved. It should be close to 0. Always start from the original sound.
- `hand_check.py` reads the finished animations, so build the toggle first. It marks forearms that twist too far or flip, and wrists bent too far.
- `encode.sh` runs inside `Film_Temp`, next to the footage, and aims to stay under Discord's 20 MB limit.

- Only use `louder.py` when you want a boost. A toggle can keep the clip's own level.
- `unity_run.sh` needs `ClaudeQueue.cs` in the project. It runs nothing if a script has errors, because Unity would run the old version instead.
- `paint.py` is a set of functions to import. The example at the top of the file draws a simple body.
- `shapes.py` is a set of functions to import too: boxes, cylinders, lathed shapes and rings, saved in the form the builders load. The example is at the top of the file.
- `shapes.py` also has `Skin`, for suits and clothes that bend with the body.
- `acting.py` is a set of functions to import. It turns short rows of poses into the motion table, with named hand shapes and feet that step by themselves. It made both performers of a four-minute toggle.
- `fbx.py` is a set of functions to import: read a binary FBX, change its points, save it. `python3 fbx_model.py model.fbx` lists what's inside one, and `python3 fbx_draw.py model.fbx texture.png out.jpg` draws it from four sides. Drawing needs numba.
- `room_set.py` makes a whole room in one go: `python3 room_set.py my-toggle/unity/my check.jpg`. It uses `shapes.py`, and needs numba only for the check picture.
- `render.py` is a set of functions to import, not a command, and also needs numba:

  ```python
  from render import view, load
  import cv2
  avatar = [(v, t, (200, 200, 210), None) for name, v, t in load('surface.bin')]
  cv2.imwrite('front.jpg', view(avatar, (0, 1.0, 1.6), (0, 1.0, 0), 26))  # camera, look at, field of view
  ```

  Add your own props to the list as (vertices, triangles, colour, normals or None).

The toggles play their sound in 2D at full volume. Don't add a VRC Spatial Audio Source to them: that was what made them quiet in game.

## Using the Unity tools

Each one has settings at the top of the file, such as the avatar's name. They're filled in for the avatar these were made on, so change them first.

### Filming

You need Gesture Manager in the scene, as an object named `GestureManager`.

1. Put `ClipFilmer.cs` in `Assets/Filmer/Editor/`.
2. Edit the `All` list at the top. Set `Only` to film a single toggle, and `HideOther` if the scene has a second avatar. Those two worked in the version that filmed The Liquor, but this combined file hasn't been run yet. Each entry has the toggle's parameter and prefab names, its length, the background colours and the camera moves.
3. Run **Tools > Film Clips > 1 Film all**. Unity comes to the front and starts Play mode.
4. When `Film_Temp/log.txt` says `ALL DONE`, Play mode stops by itself. **2 Stop play mode** ends it early.
5. Run `encode.sh` on each one.

**3 Quick close look** films smaller close-ups of the upper body, for checking hands.

The raw footage is about 16 MB for every second. Delete `Film_Temp` when you're done.

### Animations menu

It needs Modular Avatar, and only has to be run once. It moves the buttons and changes nothing else.

1. Put `AnimationsMenu.cs` in `Assets/AnimationsMenu/Editor/`.
2. Open the scene with your avatar in it, with the toggles already built.
3. Run **Tools > Animations Menu > Put toggles in the Animations submenu**. This saves the scene.

After that, every toggle here puts itself in the submenu when it's built.

### Play mode check

Put `PlayCheck.cs` in any `Editor` folder and run **Tools > Film Clips > 9 Play mode off** twice. The second line in `PlayCheck.txt` says whether it's really off.

### Avatar cutdown

Copies an avatar, keeps one outfit always on, and removes the other outfits and the Radial Inventory outfit menu. Every other toggle stays. The original isn't changed.

1. Put `AvatarCutdown.cs` in `Assets/AvatarCutdown/Editor/`.
2. Edit the settings at the top: the avatar, the copy's name, the outfit to keep, the outfits to remove, and the clip that sets the body shape. The test also uses the list of toggles.
3. Save the scene, then run **Tools > Avatar Cutdown > 1 Make the copy**. It backs up the scene first, and saves nothing if the original changed.
4. Run **2 Test the copy**. It builds a temporary copy, tries every toggle for a few seconds, and takes stills and a picture for the upload.

Results go in `AvatarCutdown/` in the project folder. It needs Modular Avatar, and outfits set up with Radial Inventory (`RISV4`). The copy has no blueprint ID, so VRChat gives it its own on the first upload.

Once the copy has the toggles, **3 Take the toggles off the original** removes them and the Animations submenu from the first avatar. It backs up the scene first and checks the copy didn't change.

### Avatar report

Put `AvatarReport.cs` in `Assets/AvatarReport/Editor/` and run **Tools > Avatar Report > Measure the avatars**. It lists triangles, materials, textures, sounds and phys bones by part, and points out meshes that never show, phys bones that move nothing and textures nothing uses. It changes nothing.

### Avatar optimise

Works on a temporary copy during every build and upload, so the scene and models stay as they were. It needs Modular Avatar.

1. Put `AvatarOptimise.cs` and `AvatarMeshSimplify.cs` in `Assets/AvatarOptimise/Editor/`.
2. Edit the settings at the top: the avatars' upload IDs, the metal materials to simplify, and how far a surface may move.
3. Run **Tools > Avatar Optimise > Compare before and after**. It builds each avatar both ways, plays every toggle and outfit on both, and saves the pictures side by side with a score.
4. **Test that the hair still moves** plays both versions and compares how far each strand swings. It uses Play mode, which brings Unity to the front.
5. Upload as usual. **Tools > Avatar Optimise > On** switches it off and on.

It removes meshes that never show and phys bones that move nothing, clears textures whose lilToon feature is off, merges meshes and material slots, drops unused face shapes (dance world ones stay), shares phys bones between strands with the same settings, and simplifies metal and props.

### Grip test

Poses the left hand several ways around a small prop and photographs each one from three sides, in about a second.

1. Put `GripTest.cs` in any `Editor` folder and edit the avatar, mesh and material names at the top.
2. Write tries in `GripTest/grips.txt`, one per line. This one worked for the breathalyzer:

   ```
   -1.2 .2 .2 -.9  .5 .5 .5 0  .45 .45 .4 0  .4 .3 .2 0  .2 -.1 -.1 0  60 15 20 30
   ```

   That's four numbers each for the thumb, index, middle, ring and little fingers, then where the prop sits and how far it's turned.
3. Run **Tools > Grip Test > Try grips** and open `GripTest/grips.jpg`.

It was tidied up after its last run, so check it compiles the first time.

### Avatar surface

Put `AvatarSurface.cs` in any `Editor` folder, set the avatar's name at the top and run **Tools > Avatar Surface > Write surface**. It writes the shape of everything the avatar is wearing to `AvatarSurface/surface.bin`, for `render.py` to read. That's a copy of a paid avatar's shape, so don't publish it.

### Avatar upload

Uploads from a menu, so the SDK panel doesn't need clicking and Unity can stay in the background. It checks the scene, platform, avatar name and upload ID first, and stops if any are wrong.

1. Put `AvatarUpload.cs` in any `Editor` folder.
2. Write `AvatarUpload/target.txt`. The settings are listed at the top of the script.
3. Open the avatar's scene, and **VRChat SDK > Show Control Panel**. You have to be signed in there.
4. Run **Tools > Avatar Upload > 1 Check**, **2 Test build**, then **3 Upload**. Results go in `AvatarUpload/log.txt`.

**4 Set visibility** makes it public or private. An upload never changes that by itself, and a new avatar always starts private.

The first two steps have been run in Unity. The last two are the same code as the script that uploaded a finished avatar, but haven't been run from this file yet.

### Claude queue

For any Unity project, avatar or world. Used for The Liquor from start to finish.

1. Put `ClaudeQueue.cs` in any `Editor` folder.
2. Claude writes menu paths into `ClaudeQueue/queue.txt`, one per line, with `wait 5` for a pause and `status` for the state of the project.
3. Unity runs them in order. `log.txt` says what ran and lists any errors.

It saves clicking and screenshots, so it uses far fewer tokens. It works while Unity is open, and runs whatever is in the file, so take it out of a project when you're done.

## Tools for worlds

**[World Tools](world/README.md)** works in any world project. Start there.

**[World Art](world-art/README.md)** makes the look: models, textures, characters and water. It works in any world project too.

For Plex and YouTube in a ProTV world, see [Lantern Panels](https://github.com/LiamKelly96/Lantern-Panels).
