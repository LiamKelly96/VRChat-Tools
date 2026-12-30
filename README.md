# VRChat Tools

Turn a video clip into an animation your VRChat avatar performs, with face, hands, props and synced sound. Made with Claude, and written so your own Claude can use it.

![The Liquor toggle](the-liquor/images/toast.jpg)

## What's here

| | |
|---|---|
| [HANDOVER.md](HANDOVER.md) | Turning a clip into an animation. Give this to Claude first |
| [HANDOVER-AVATARS.md](HANDOVER-AVATARS.md) | Making and changing avatars: models, poses, props, outfits, Quest versions and uploads |
| [HANDOVER-WORLDS.md](HANDOVER-WORLDS.md) | Making and changing worlds: building from code, checks, and what goes wrong |
| [Skills](#add-the-skills) | Instructions Claude loads by itself when the job fits |
| [tools/](tools/README.md) | Scripts for studying clips, sound, checking hands, filming, and making avatars lighter |
| [tools/world/](tools/world/README.md) | Doors, mirrors, seats, checks and light baking for worlds. Partly tested in Unity |
| [tools/world-art/](tools/world-art/README.md) | Models, painted textures, characters and moving water, made from code |

And three finished toggles to start from:

| Example | Good for |
|---|---|
| [Nobody Look](nobody-look/README.md) | Talking and gestures |
| [Napoleon Dance](napoleon-dance/README.md) | Dances, moonwalks and moving round a stage |
| [The Liquor](the-liquor/README.md) | Holding, passing and drinking from props |

`brain-implosion/` holds one older builder that the newer ones borrow parts from.

## Quick start

1. Open the Claude desktop app on the computer with Unity, and add your Unity project folder.
2. Copy the starting message from [HANDOVER.md](HANDOVER.md#start-a-chat), fill in the brackets, and attach your clip.
3. Back up your project before the first build.

The examples were made for the Chiffon avatar. On a different one, the first job is fitting them to yours, and [the handover](HANDOVER.md#you-need) lists what changes.

## Add the skills

| Skill | For |
|---|---|
| [vrchat-animation-toggle](.claude/skills/vrchat-animation-toggle/SKILL.md) | Turning a clip into an avatar toggle, or changing one |
| [vrchat-avatar-making](.claude/skills/vrchat-avatar-making/SKILL.md) | Making and changing avatars, and Quest versions |
| [vrchat-world-building](.claude/skills/vrchat-world-building/SKILL.md) | Making, fixing and optimising worlds, and Quest versions |

- **Claude Code:** they load by themselves when you work in a clone of this repo. To have them everywhere, copy the folders from `.claude/skills/` into `.claude/skills/` in your home folder.
- **Claude app:** give Claude the link to a skill and ask it to save it as one of yours.

## Not included

- The avatar, outfits, Modular Avatar and the VRChat SDK. Get your own copies.
- The clips and their sound. Each example's page says what to supply.

## Credits

- [LiamKelly96](https://github.com/LiamKelly96) (_Amnesiac): ideas, direction and testing
- [Claude](https://github.com/claude), Anthropic's AI: code, animation and documentation

Free to use and change under the [MIT licence](LICENSE).
