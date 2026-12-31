# World Art

Makes the look of a world from code: rounded models, painted textures for each one, sculpted characters, and water that moves. It's taken from the tools that made a whole fishing world, with nothing tied to it.

| Water | Painted models | Sculpted characters |
|---|---|---|
| ![Waterfall and pool](images/fall.jpg) | ![Hut](images/hut.jpg) | ![Creature](images/creature.jpg) |

**Tested in Unity 2022.3.22f1 with Worlds SDK 3.10.7:** the sample, painting it, and the example creature. **Not tested in VRChat yet:** `ArtDaylight` compiles, but this version hasn't been run in game.

| Folder | What it does | Needs |
|---|---|---|
| [`unity/WorldArt`](unity/WorldArt) | Models, water, waterfalls and shaders for Unity | VRChat Worlds SDK |
| [`paint`](paint) | Unwraps each model, works out its shading and paints it | Python with numpy and Pillow, and g++ |
| [`sculpt`](sculpt) | Sculpts characters and props as one soft skin, with bones and blinking | Python with numpy, scipy, scikit-image and Pillow, and g++ |
| [`sky`](sky) | Sculpts clouds and works out their light from three sides, for a sky shader of your own. `python3 sky/clouds.py out_folder`. Red is light from above, green from the right, blue from the left, and alpha is how solid the cloud is | Python with numpy and Pillow, and g++ |
| [`pictures`](pictures) | Makes the pictures for water, falls, spray and leaves again. They're already in `unity/` | Python with numpy, scipy and Pillow |

## Try it

1. Copy `unity/WorldArt` to `Assets/WorldArt`.
2. Run **World Art > Make a sample scene**. You get a bank with a waterfall, a pool, a hut, a tree and rocks, in plain colours.
3. Paint it: `python3 paint/bake.py "path/to/Unity project"`. Run it again until it says `0 left`.
4. Go back to Unity, let it import, and make the sample again. Now it's painted.
5. **World Art > Back to my scene** takes you back.

Everything it makes goes in `Assets/WorldArt_Made/`. The first time it's added, Unity imports all your textures again, which can take a while in a big project.

## In your own world

```csharp
using WorldArt;

Kit.Begin();
var p = new Paint();
p.Blob(Vector3.zero, new Vector3(1, .7f, .9f), Paint.As("#8F8C86", "stone"));          // a rock
p.Rod(Vector3.zero, Vector3.up * 2, .1f, .08f, Paint.As("#6E4D36", "wood"));             // a post
Kit.Model("Rock and post", parent, position, p.Save("MyWorld_rock"));
Debug.Log(Kit.End());                                                                    // "1 of 1 models still need painting"
```

- `Paint.As(colour, "wood")` says what something is made of. The choices are at the top of `Paint.cs`.
- Shapes: `Blob`, `Ball`, `Rod`, `Board`, `Lathe`, `Loft`, `Tube`, `Torus`, `Disc`, `Fin`, and `Tri` for your own.
- `Paint.Hex("#FFD98A", true)` glows. `Paint.Sway(colour)` on a big blob makes leaves.
- Put `Piece()` and `EndPiece()` round something that should be painted as one, such as a roof.
- Use `p.Stamp(...)` for things there are lots of. They're painted once and share a texture.
- Names have to be different, and stay the same between builds. A model is only painted again if its shape or colours change.

**Small things:** `Kit.Small("cup", p => { ... })` draws at ten times the size and saves at the real one, so anything under half a metre gets a sharp painting. It's new here and hasn't been run in this version yet; the fishing world's tackle was made the same way.

**Water:** `Kit.PoolMesh` fills a hollow in your ground up to the bank. `Kit.FallSheet` makes the falling water, and `Kit.Spray` the mist. `Sample.cs` shows all three.

**Run World Art > Add daylight to this scene** in every scene you make. The very first time, run it twice: once to get its Udon program ready, then again to add it. The water and spray take their colours from it. Without it they're black in game. It also does night and up to 24 lanterns that cost nothing.

## Characters

`python3 sculpt/example.py out_folder` makes a small creature and a picture of it. Copy its three files to `Assets/WorldArt_Made/Sculpts/`, then `Sculpts.Place("creature", parent, out bones)` puts it in the scene with its bones ready to move.

Copy `example.py` to start your own. The first run builds a small helper with g++.
