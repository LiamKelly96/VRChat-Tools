# The Liquor toggle

A VRChat avatar toggle. Press it in the radial menu and the avatar explains her drinking, checks it on a breathalyzer, then picks a whiskey and cola up off a table and drinks it.

![Raising the glass](images/toast.jpg)

| Blowing into it | The reading | The drink |
|---|---|---|
| ![Blowing into the breathalyzer](images/blow.jpg) | ![Holding up the breathalyzer](images/screen.jpg) | ![The glass on the table](images/glass.jpg) |

## What it does

- Plays a one-minute looping body performance made from video
- A breathalyzer that comes out of a back pocket, gets blown into, and swaps hands twice
- A glass that waits on a folding table until it's picked up, and goes back afterwards
- A drink with ice that stays level as the glass tips, sloshes a little and goes down as it's drunk
- Lip sync, expressions and blinks through the face's blendshapes
- Restarts the audio on every loop so it stays in step
- Puts the face back to your own settings when it's switched off
- Only one toggle plays at a time: switching this on turns off any others

It uses one synced Bool parameter. Modular Avatar merges everything at upload, so your own animators aren't edited.

## Needs

- Unity 2022.3 with the VRChat Avatars SDK 3.10 or newer
- Modular Avatar
- Chiffon. The avatar name and the face shape names are written into the scripts, so another avatar needs those changed.
- Your own audio file, about 57 seconds long

## Install

1. Copy the contents of `unity/` into `Assets/TheLiquor/`.
2. Add your audio as `Assets/TheLiquor/Liquor_Audio.ogg`.
3. Open the scene with your avatar in it.
4. Run **Tools > The Liquor > 1 Build and add to avatar**. This saves the scene.
5. Upload the avatar.

Building again replaces the toggle, so any changes you made to it by hand in the scene are lost.

## The menu

| Item | What it does |
|---|---|
| 1 Build and add to avatar | Builds the props, clips, controllers and prefab, and adds them |
| 2 Test build and stills | Runs the real avatar build on a copy, tries this toggle against the others and takes pictures |

Reports and pictures go to `TheLiquor_Preview/` in the project. `preview_times.txt` says which moments to photograph, with a letter for the view:

| Letter | View | Letter | View |
|---|---|---|---|
| `a` | Front, whole gesture | `g` | The glass |
| `c` | Front, further back | `e` | The breathalyzer |
| `q`, `x` | From either side | `i`, `j` | Right hand, left hand |
| `b` | From the corner, with the table | `f` | Face |

## How the props meet the hands

The builder works back from where the prop has to be to where the wrist goes, then does one more pass to take out whatever error is left. The log gives the misses in millimetres. The first build missed the lips by 59 mm; the last pass brought that to 6.

- `PASS`, `TABLE`, `BLOW`, `DRINK` and `POCKET` in the motion file say when each kind of contact happens.
- `HoldD` and `HoldG` say how each prop sits in a closed hand.
- `PlanProps` blends each prop across at a hand-over, and works out the surface of the drink for every moment.

## How the motion was made

The scripts in `analysis/` made the JSON files in `unity/`. You only need these to change the performance.

| File | Job |
|---|---|
| `motion.py` | Turns the poses into smooth body, hand and prop timing |
| `env.py` | Finds how loud the talking is, for small movements in time with it |
| `face.py` | Turns mouth shapes, expression marks and the sound into face curves |
| `mouth.txt`, `expr.txt` | Mouth shapes and expressions, marked by eye |

In `extras/`, `gen.py` makes the builder from the Nobody Look one, using `plan.cs` (prop timing) and `props.cs` (prop models). Run it from that folder. `faces.py` made the close-up sheets for lip sync.

They need Python with numpy, scipy and OpenCV, and the output folders are written into them, so change those first. You also have to supply `clip.mp4` and its sound.
