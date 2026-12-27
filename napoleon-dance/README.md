# Napoleon Dance toggle

A VRChat avatar toggle. Press it in the radial menu and the avatar does the whole stage dance, then bolts.

| Dancing | Striking a pose | On the floor |
|---|---|---|
| ![Dancing](images/dance.jpg) | ![A pose with one hand on the hip](images/pose.jpg) | ![Sitting on the floor mid-dance](images/floor.jpg) |

## What it does

- Plays a 134-second looping dance made from video
- Moves around the stage, with feet that stay planted when they should
- Moonwalk and floor moves
- Really runs off at the end, turns round and jogs back to the start
- Lip sync, expressions and blinks through the face's blendshapes
- Restarts the audio on every loop so it stays in step
- Puts the face back to your own settings when it's switched off
- Only one toggle plays at a time: switching this on turns off any others

It uses one synced Bool parameter. Modular Avatar merges everything at upload, so your own animators aren't edited.

## Needs

- Unity 2022.3 with the VRChat Avatars SDK 3.10 or newer
- Modular Avatar
- Chiffon. The avatar name and the face shape names are written into the scripts, so another avatar needs those changed.
- Your own audio file, about 134 seconds long

## Install

1. Copy the contents of `unity/` into `Assets/NapoleonDance/`.
2. Add your audio as `Assets/NapoleonDance/Napoleon_Audio.ogg`.
3. Open the scene with your avatar in it.
4. Run **Tools > Napoleon Dance > 1 Build and add to avatar**. This saves the scene.
5. Upload the avatar.

Building again replaces the toggle, so any changes you made to it by hand in the scene are lost. If the [Animations menu](../tools/README.md#animations-menu) is set up, the button goes in there.

It was made alongside other toggles, and hasn't been tried on an avatar without them.

## The menu

| Item | What it does |
|---|---|
| 1 Build and add to avatar | Builds the clips, controllers and prefab, and adds them |
| 2 Test build and stills | Runs the real avatar build on a copy, tries this toggle against the others and takes pictures |
| 3 Film for comparison | Films the dance for a side by side with the clip |

Reports and pictures go to `NapoleonDance_Preview/` in the project.

## How the motion was made

The scripts in `analysis/` made the JSON files in `unity/`. They're all included, so you only need these to change the performance.

| File | Job |
|---|---|
| `motion.py` | Builds the whole dance. Runs the scripts below as it goes |
| `cam.py`, `stage.py` | Work out the camera moves, and from that where he is on the stage |
| `steps.py`, `moon.py`, `floor.py`, `run.py` | Footwork, moonwalk, floor moves and the run off |
| `shoulders.py`, `hands_apply.py`, `head.py` | Shoulders and hips, hand poses, head |
| `keys_body.txt`, `keys_arms.txt`, `keys_feet.txt`, `hands.txt` | Poses, marked by eye |
| `face.py`, `expr.txt` | Face curves and the expressions they come from |


These are working scripts, not a polished tool. They need Python with numpy, scipy and OpenCV, and the output folders are written into them, so change those first. You also have to supply the source video.
