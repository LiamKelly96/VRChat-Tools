# Nobody Look toggle

A VRChat avatar toggle. Press it in the radial menu and the avatar performs with giant fake hands. One flies off when she points, so she runs over and picks it up.

![One giant hand flying off as she points](images/fly.jpg)

| The hands | Carrying it back |
|---|---|
| ![Giant hands folded in front](images/hands.jpg) | ![Running back with the hand](images/carry.jpg) |

## What it does

- Plays a 25-second looping body performance made from video
- Two giant hands, modelled from scratch, worn over her own
- One flies off, lands on the floor, then gets picked up and put back on
- The hand passes between arm, air and floor without jumping
- Lip sync, expressions and blinks through the face's blendshapes
- Restarts the audio on every loop so it stays in step
- Puts the face back to your own settings when it's switched off
- Only one toggle plays at a time: switching this on turns off any others

It uses one synced Bool parameter. Modular Avatar merges everything at upload, so your own animators aren't edited.

## Needs

- Unity 2022.3 with the VRChat Avatars SDK 3.10 or newer
- Modular Avatar
- Chiffon. The avatar name and the face shape names are written into the scripts, so another avatar needs those changed.
- Your own audio file, about 24 seconds long

## Install

1. Copy the contents of `unity/` into `Assets/NobodyLook/`.
2. Add your audio as `Assets/NobodyLook/Look_Audio.ogg`.
3. Open the scene with your avatar in it.
4. Run **Tools > Nobody Look > 1 Build and add to avatar**. This saves the scene.
5. Upload the avatar.

Building again replaces the toggle, so any changes you made to it by hand in the scene are lost. If the [Animations menu](../tools/README.md#animations-menu) is set up, the button goes in there.

It was made alongside other toggles, and hasn't been tried on an avatar without them.

## The menu

| Item | What it does |
|---|---|
| 1 Build and add to avatar | Builds the clips, controllers and prefab, and adds them |
| 2 Test build and stills | Runs the real avatar build on a copy, tries this toggle against the others and takes pictures |

Reports and pictures go to `NobodyLook_Preview/` in the project.

## How the motion was made

The scripts in `analysis/` made the JSON files in `unity/`. They're all included, so you only need these to change the performance.

| File | Job |
|---|---|
| `motion.py` | Turns the poses into smooth body, hand and prop motion |
| `env.py` | Finds how loud the talking is, for small movements in time with it |
| `hand.py` | Models the giant hand and paints its skin |
| `face.py` | Turns mouth shapes, expression marks and the sound into face curves |
| `mouth.txt`, `expr.txt` | Mouth shapes and expressions, marked by eye |

`extras/` holds `gen.py`, which made the first version of the builder from an earlier toggle's builder.

These are working scripts, not a polished tool. They need Python with numpy, scipy, OpenCV and scikit-image, and the output folders are written into them, so change those first. You also have to supply `clip.mp4` (the source video) and `a.wav` (its sound).
