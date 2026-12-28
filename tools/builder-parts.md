# Builder parts

Pieces of builder code that aren't in every example, ready to add to a builder that needs them. They came out of a finished, tested toggle. They haven't been added to another builder from this page yet, so build and check the stills after each one.

The names (`B`, `d`, `pb`, `pw`, `W2B`, `autoY`, `TwoBone`, `reach`) are the ones the builders already use. New channels go at the end of the list of constants in the builder, and at the same numbers in `motion.py`. Set the width of the motion table there to match.

## Kneeling

The knees are pinned to the floor, the hip height is worked out from them, and the shins lie back to where the feet already were.

| Channel | Meaning |
|---|---|
| `KR`, `KL` | How far each leg is down, 0 to 1 |
| `KH` | How far the hips have come down, 0 to 1 |
| `KX`, `KZ` | Where the knees land: out to the side, and forward, in leg lengths |

1. Add the heights. They fit a small avatar in baggy trousers and boots, so check yours against a floor:

```csharp
const float KneeUp = .053f, AnkleUp = .076f, ToeBack = 52f; // how high the knee and ankle joints are when kneeling, and how far the foot points back
static Vector3 Knee(int s, float x, float z) { return new Vector3((s == 0 ? -1 : 1) * x, KneeUp, z); }
```

2. In the first pass, right after `autoY[f]` is set from the feet, in the same block:

```csharp
if (d(KH) > 0) { float sum = 0, ws = 0; for (int s = 0; s < 2; s++) { var ub = B[s == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg]; var jo = Rr * (ub.t.position - pb); var fl = Rr * new Vector3(pb.x, 0, pb.z); var kn = Knee(s, d(KX) * LL, d(KZ) * LL + B[HumanBodyBones.LeftFoot].pos.z); float a = (B[s == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg].pos - ub.pos).magnitude, dx = kn.x - (fl.x - d(BX) * LL + jo.x), dz = kn.z - (fl.z + d(BZ) * LL + jo.z), w = d(s == 0 ? KL : KR) + .001f; sum += w * (kn.y + Mathf.Sqrt(Mathf.Max(.08f * a * a, .998f * a * a - dx * dx - dz * dz)) - jo.y); ws += w; } autoY[f] = Mathf.Lerp(autoY[f], sum / ws, d(KH)); }
```

3. In the legs loop, declare `Quaternion kneeFoot = Quaternion.identity;` at the top. Then put this just before `TwoBone(up, lo, ft, ...)`, with the last `if` straight after it:

```csharp
float kn1 = d(s == 0 ? KL : KR); Vector3 back = Vector3.zero; if (kn1 > 0) { var kw = Knee(s, d(KX) * LL, d(KZ) * LL + B[HumanBodyBones.LeftFoot].pos.z); float shin = (ft.pos - lo.pos).magnitude, rise = AnkleUp - kw.y; back = c * new Vector3(0, 0, -1); back = back * Mathf.Sqrt(shin * shin - rise * rise) + Vector3.up * rise; tg = Vector3.Lerp(tg, W2B(kw + back), kn1) + Vector3.up * .035f * Mathf.Sin(Mathf.PI * kn1); pole = Vector3.Slerp(pole.normalized, (W2B(kw) - up.t.position).normalized, kn1); }
        TwoBone(up, lo, ft, tg, pole, Vector3.right); if (kn1 > 0) kneeFoot = lo.t.rotation * Quaternion.Inverse(lo.rest) * Quaternion.AngleAxis(ToeBack, Vector3.right) * ft.rest;
```

4. After the line that sets `ft.t.rotation`:

```csharp
if (kn1 > 0) ft.t.rotation = Quaternion.Slerp(ft.t.rotation, kneeFoot, kn1);
```

5. In the test, leave kneeling frames out of the planted feet check.

In `motion.py`, for a fall between `FALL` and `LAND`:

```python
u=np.clip((t-FALL)/(LAND-FALL),0,1);KH=u**1.9              # speeds up like a real fall; about 0.4 s
KR=KL=S((t-FALL)/(LAND-.03-FALL))
```

- Put `KZ` about one shin in front of the feet, about half a leg length. The feet then roll over without sliding.
- Move the body back with `BZ` to sit on the heels, forward to come up on the knees.
- Let the body dip and settle just after landing.
- To get up: one leg back to 0 with a step forward, then `KH` back to 0, then the other leg.

## Paper, cards and other flat things

One hand or both can hold it. With both, the paper is placed first and the wrists are worked out from it.

| Channel | Meaning |
|---|---|
| `CARD` to `CARD + 8` | The paper's middle from between the shoulders in arm lengths, the way its near side faces, and the way it runs from the performer's left to right |
| `ONR`, `ONL` | How much each hand is on it, 0 to 1 |

Start from the Liquor builder, which already has `reach`. Remove its own `miss` and `HoldD` parts if you don't need them, or rename one of the two. Add this next to the other small classes:

```csharp
class Hands { public Quaternion[][] turn = { null, null }; public Vector3[][] wrist = { null, null }, grip = { null, null }, fist = { null, null }; public Vector3[] N, W; public Hands(int n) { for (int s = 0; s < 2; s++) { turn[s] = new Quaternion[n]; wrist[s] = new Vector3[n]; grip[s] = new Vector3[n]; fist[s] = new Vector3[n]; } N = new Vector3[n]; W = new Vector3[n]; } }
```

1. Fingers straight behind, thumb in front. Curled fingers poke through the page:

```csharp
Pinch = new Dictionary<string, float[]> { { "Thumb", new[] { -1.05f, -.30f, .15f, .10f } }, { "Index", new[] { .42f, .52f, .60f, -.15f } }, { "Middle", new[] { .44f, .54f, .60f, -.1f } }, { "Ring", new[] { .40f, .52f, .58f, -.1f } }, { "Little", new[] { .36f, .50f, .58f, .05f } } },
```

2. Before the passes, measure where the fingertips really are and put the paper just in front of them. `fistAt` is the middle of a closed hand, for crumpled paper:

```csharp
// where paper sits between finger and thumb, and in a closed fist, measured on the resting (T) pose with the fingers pinched
var hold = new Pose[2]; var fistAt = new Vector3[2]; var hands = new Hands(N); var miss = new[] { new Vector3[N], new Vector3[N] };
{ hp.GetHumanPose(ref pose); var keep0 = (float[])pose.muscles.Clone(); for (int i = 55; i < M; i++) pose.muscles[i] = Pinch[names[i].Split(' ')[1]][Part(names[i])]; hp.SetHumanPose(ref pose);
  for (int s = 0; s < 2; s++) { bool l = s == 0; var hb = B[HD[s]]; var iv = Quaternion.Inverse(hb.t.rotation * Quaternion.Inverse(hb.rest)); Func<HumanBodyBones, HumanBodyBones, Vector3> tip = (d1, d2) => { var a = an.GetBoneTransform(d1).position; var b = an.GetBoneTransform(d2).position; return iv * (b + (b - a) * .75f - hb.t.position); }; var th = tip(l ? HumanBodyBones.LeftThumbIntermediate : HumanBodyBones.RightThumbIntermediate, l ? HumanBodyBones.LeftThumbDistal : HumanBodyBones.RightThumbDistal); var ix = tip(l ? HumanBodyBones.LeftIndexIntermediate : HumanBodyBones.RightIndexIntermediate, l ? HumanBodyBones.LeftIndexDistal : HumanBodyBones.RightIndexDistal);
    float low = 9; string all4 = ""; foreach (var fnm in new[] { "Index", "Middle", "Ring", "Little" }) { var q = tip((HumanBodyBones)Enum.Parse(typeof(HumanBodyBones), (l ? "Left" : "Right") + fnm + "Intermediate"), (HumanBodyBones)Enum.Parse(typeof(HumanBodyBones), (l ? "Left" : "Right") + fnm + "Distal")); low = Mathf.Min(low, q.y); all4 += " " + q.ToString("F3"); }
    Log("tips" + all4); hold[s] = new Pose(hb.pos + new Vector3((th.x + ix.x) * .5f, low - .0055f, Mathf.Lerp(ix.z, th.z, .35f)), Quaternion.identity); var kn = B[l ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal].pos; fistAt[s] = new Vector3(kn.x + (l ? .004f : -.004f), kn.y - .0185f, hb.pos.z + .004f) - hb.pos; Log((l ? "left" : "right") + " fingertips: thumb " + th.ToString("F3") + ", first finger " + ix.ToString("F3")); }
  pose.muscles = keep0; hp.SetHumanPose(ref pose); reset(); }
```

3. Where hands reach for props. `EnvW` and `PageW` are the widths of two different sheets, so use your own width. `In` is how far the fingertips come over the edge:

```csharp
{ float arm = (B[LA[0]].pos - B[UA[0]].pos).magnitude + (B[HD[0]].pos - B[LA[0]].pos).magnitude, tm0 = f / m.fps; float half = ((tm0 < 6.5f || tm0 > 29) ? EnvW : PageW) / 2 - In; Func<int, Vector3> dir = q => Ri * new Vector3(d(q), d(q + 1), d(q + 2)); var C = axisB + dir(CARD) * arm; var near = dir(CARD + 3).normalized; var run = Vector3.ProjectOnPlane(dir(CARD + 6), near).normalized; var U = Vector3.Cross(run, near); hands.N[f] = Rr * near; hands.W[f] = Rr * run;
      for (int s = 0; s < 2; s++) { float w = S(d(s == 0 ? ONL : ONR)), sg = s == 0 ? -1 : 1; var at = C + run * sg * half; reach(s, hold[s], at, U * .80f - run * sg * .58f + near * -.10f, near, w); if (pass == 2) miss[s][f] = at * 1; if (pass == 3) target[s] += miss[s][f]; } }
```

4. After the pose is made, read the hands back from it. The last pass then puts right what the wrist limits pulled off:

```csharp
if (pass >= 2) { hp.SetHumanPose(ref pose); for (int s = 0; s < 2; s++) { var hb = B[HD[s]]; var dq = hb.t.rotation * Quaternion.Inverse(hb.rest); hands.turn[s][f] = dq; hands.wrist[s][f] = hb.t.position; hands.grip[s][f] = hb.t.position + dq * (hold[s].position - hb.pos); hands.fist[s][f] = hb.t.position + dq * fistAt[s]; if (pass == 2) miss[s][f] = Vector3.ClampMagnitude(miss[s][f] - (pb + Ri * (hands.grip[s][f] - pw)), .08f) * S(d(s == 0 ? ONL : ONR)); } }
```

5. Lay the sheet in the hand. Its x runs from left to right, and z points away from the reader:

```csharp
static Quaternion Sheet(Vector3 run, Vector3 near) { run.Normalize(); near = Vector3.ProjectOnPlane(near, run).normalized; return Quaternion.LookRotation(-near, Vector3.Cross(run, near)); } // run: which way x goes, near: the side towards the reader
```

- Held in one hand, use the palm's own direction for the near side and a direction from `motion.py` for the way it runs. Between two hands, run it from one grip to the other.
- Make folds from bones and crumpling from a blend shape. Bend the bones a little even when it's open, since folds never go quite flat.
- Anything pulled out of an envelope or pocket has to slide clear before it turns, or it cuts through.
- Set `keep` from the same weights as `ONR` and `ONL`.
