"""Puts frames of the clip next to a stills sheet from the toggle's test, at the same times.
  python3 side_by_side.py clip.mp4 stills.jpg preview_times.txt out.jpg --start 18
Each picture on the sheet is --size pixels square, 6 to a row. --start is the clip time where the toggle begins."""
import argparse, cv2, re, numpy as np
a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
for n in ('clip', 'stills', 'times', 'out'): a.add_argument(n)
a.add_argument('--start', type=float, default=0); a.add_argument('--size', type=int, default=380); a.add_argument('--cols', type=int, default=3); a = a.parse_args()
s = cv2.imread(a.stills); c = cv2.VideoCapture(a.clip); assert s is not None and c.isOpened(), 'cannot open the clip or the stills'; fps = c.get(cv2.CAP_PROP_FPS); o = []; z = a.size
for i, w in enumerate(open(a.times).read().split()):
    t = float(re.match(r'[\d.]+', w).group()) + a.start; p = s[i // 6 * z:i // 6 * z + z, i % 6 * z:i % 6 * z + z]
    c.set(cv2.CAP_PROP_POS_FRAMES, int(t * fps)); ok, f = c.read()
    if not ok or p.shape[:2] != (z, z): continue
    f = cv2.resize(f, (int(240 * f.shape[1] / f.shape[0]), 240), interpolation=cv2.INTER_AREA); q = np.hstack([f, cv2.resize(p, (240, 240), interpolation=cv2.INTER_AREA)])
    for k, col in ((3, (0, 0, 0)), (1, (0, 255, 255))): cv2.putText(q, w, (4, 18), 0, .55, col, k, 16)
    o.append(q)
assert o, 'no times matched'
while len(o) % a.cols: o.append(o[0] * 0)
cv2.imwrite(a.out, np.vstack([np.hstack(o[j:j + a.cols]) for j in range(0, len(o), a.cols)]), [1, 88]); print(len(o), 'pairs in', a.out)
