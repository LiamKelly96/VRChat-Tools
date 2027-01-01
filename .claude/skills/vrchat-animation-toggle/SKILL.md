---
name: vrchat-animation-toggle
description: Use when turning a video clip into a VRChat avatar animation toggle, or when changing, fixing, filming or uploading one of the existing toggles in Unity.
---

# VRChat animation toggle

Turns a clip into a radial-menu toggle: the avatar performs it, with face, hands, props and synced sound. One clip is one toggle.

## Start here

1. Clone https://github.com/LiamKelly96/VRChat-Tools if it isn't here already. It's public.
2. Ask what the user's avatar is called and where their Unity project is, unless they've said. The builders were made for an avatar called Chiffon: on any other, follow "The first time, on your own avatar" in `HANDOVER.md` before building.
3. Read `HANDOVER.md`. It has the method, Unity steps and timings. If it disagrees with this skill, it wins.
4. Read `tools/README.md` before writing any script. Reuse what's there.
5. Builder scripts are 80 to 115 KB. Search them for the part you need instead of reading them whole.

If the clip, who to follow, the start and end, or the props aren't clear, ask once, then get on with it.

If any part of the request is something you won't or can't make, say so plainly and wait for an answer **before** building anything. Don't build a version without it and mention it later.

## Rules

- Upload only when asked to, and always as Private.
- Never add a VRC Spatial Audio Source. It makes the sound quiet. Use 2D sound at volume 1.
- Keep the clip's own sound level. Only boost it if asked.
- No preview videos unless asked. When asked: avatar only, with sound, no Unity windows.
- Work from the clip supplied, not a YouTube copy.
- Every toggle goes in the avatar's **Animations** submenu, and only one plays at a time.
- Ask before deleting the user's files or making anything public. Keep TV clips and their sound off GitHub.
- Leave Unity out of Play mode.

## Making one

The movement is timed poses read off the clip by eye, then smoothed. Automatic tracking alone has never been good enough.

1. **Study the clip.** Find the cuts and camera moves, and work out the camera first so its movement isn't mistaken for the performer's. Make frame sheets with `tools/scripts/sheet.py`: about 2 a second for the overview, 10 for fast parts, then close-ups of hands, feet and face.
2. **Write the body poses:** chest, lean, head turn, nod and tilt, knees, wrists, foot landings, place on the stage.
3. **Write the hands separately:** shape, where the fingers point, where the palm faces. `HANDOVER.md` has the format.
4. **Make the motion file.** Start from `nobody-look/analysis/motion.py` for talking scenes, or `napoleon-dance/analysis/` for dances.
5. **Do the face** by eye with `mouth.txt` and `expr.txt`, then `face.py`. When the clip cuts away, check whose voice it is and keep the performer's mouth shut for other people's lines. In close-ups, read both the talking and the silent mouths off the picture with `tools/scripts/mouths.py` first.
6. **Do the sound** from the original, at the clip's own level. Check it with ffmpeg's `volumedetect`: a plain mono mix can come out 3 dB louder. Only use `tools/scripts/louder.py` if the user asks for a boost.
7. **Make the builder** with a `gen.py`, using `the-liquor/analysis/extras/gen.py` as the example. Start from `LiquorBuilder.cs` if props are held, passed or drunk from, or `NobodyLookBuilder.cs` if not. For kneeling, or paper and other flat things, add the code in `tools/builder-parts.md`. For sitting, climbing, or hands on things in the room, add the code in `tools/builder-parts.md`. Model props with `tools/scripts/shapes.py`, and use `tools/scripts/room_set.py` for a room with a window, desk and PC. List every existing toggle in its `Others`; the older builders don't need touching.
   For a second character performing, scene changes, sitting up high, floating or wearable suits, use the code in `tools/builder-parts.md` with `tools/scripts/acting.py`. Make each scene separately and stack them.
8. **Plan the way back.** If the clip ends in a different pose from the start, add a few silent seconds so the loop joins.
9. **Set `keep`** wherever a hand holds or touches something, or the natural hand movement pulls it off the prop. Check the misses in the build log.
10. **Build, test, compare.** Run Unity through `tools/unity/ClaudeQueue.cs` with `tools/scripts/unity_run.sh`, about a minute a round, and pair the stills with the clip using `tools/scripts/side_by_side.py`. Fix the worst first. Expect several rounds.

## What good looks like

- Planted feet stay locked, and every move is a real step. Travel where the performer travels, and really run.
- Hips shift over the standing leg. Shoulders move with the arms. The head tilts and nods as well as turning.
- Forearms turn within about 85° and never flip round. Arms stay at least 50 mm apart.
- Wrists bend softly, trail the arm and settle. Fingers are slightly curled and move one after another. Open hands really spread.
- Small props sit turned in the hand with the thumb over the front corner. Try grips with `tools/unity/GripTest.cs`.
- Sleeves don't hide the gesture. Move the hand out from the face if they do.
- Held poses drift slightly. Hands at rest sit on top of the thighs.
- Props pass between hand, air and table within about 5 mm.
- Flat props have straight fingers behind and the thumb in front. Nothing pokes through.
- Something pulled out of something else slides clear before it turns.
- Long sticks: the tip really touches what it points at, hands let go before it swings, and it changes hands while both are holding it.
- Hanging props swing by their own weight and settle, and never fly out sideways. `tools/builder-parts.md` has the code.
- Held up high in a big sleeve: fingers towards the viewer, palm down, so the hand shows.
- Kneeling: knees land about a shin's length in front of the feet, so the feet roll over instead of sliding. The fall speeds up, then dips and settles.
- Sitting: lean forward, sink about 12 mm too far, settle back. The hips go to a set height and the legs follow.
- Climbing over something: astride for a moment, with the outside leg on the outside. Feet go up, across and down, round the hips and never through them.
- Hands on a mouse, keys or table: placed to the millimetre with the code in `tools/builder-parts.md`. Take about 0.4 s to take hold or let go.
- Fit hats, badges and holsters to the avatar's real shape with `tools/unity/AvatarSurface.cs` and `tools/scripts/render.py` before building.

## Before saying it's done

1. Run `tools/scripts/hand_check.py` on the project and fix anything it marks.
2. Look at the hands and forearms **close up and in motion**, not only in wide stills. Wide stills once let stiff, flipping hands get uploaded.
   For sitting and climbing, check the `LowerLeg` line in the test log. 400 mm or more in one frame is a knee flipping.
   Do the same for anyone else in the scene: heads and necks must bend, and never go through collars.
   Step through every prop change and fast move at about 10 pictures a second. Put a floor in the pictures for anything on the ground, and use a first-person view for anything meant to be read.
3. Run the test that switches between all the toggles. Then run **Tools > Viseme Check** (`tools/unity/VisemeCheck.cs`): no clip may touch the avatar's talking shapes (`vrc.v_*`), or it stops lip syncing even with every toggle off.
4. Trust file times and logs over background screenshots of Unity, which can be old.
5. If the avatar gets optimised on upload, run **Avatar Optimise > Compare before and after** and check the new props survived.
6. Have Unity report that Play mode is off, and take temporary scripts out of `Assets`.
7. Tell the user what changed, what was checked and how, and any flaw that's left.

## Changing an existing toggle

- Compare the builder in the Unity project with any other copy first. The one in Unity is live.
- Back up the toggle's folder and the scene before a big change.
- If an editing script fails, stop. Otherwise the old version gets built again and looks like the new one.
- Building replaces the toggle, so changes made by hand in the scene are lost.

## Uploading

Only when asked. Refresh and wait for scripts to reload first, then check the SDK panel last of all: a reload changes **Selected Avatar** back. The panel can also show an old picture, so click **Authentication** then **Builder** before trusting it. It should show the right avatar and Private. Afterwards, confirm the version number went up.
