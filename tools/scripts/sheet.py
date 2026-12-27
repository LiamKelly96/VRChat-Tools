"""Makes one picture out of many frames of a video, each marked with its time, for studying a clip or checking a result.
  python3 sheet.py clip.mp4 out.jpg --from 10 --to 12 --fps 10
  python3 sheet.py clip.mp4 out.jpg --at 3.2,5,7.75 --crop 100,50,500,450      (crop = left,top,right,bottom in pixels)"""
import argparse, cv2, numpy as np
a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
a.add_argument('clip'); a.add_argument('out'); a.add_argument('--from', dest='a', type=float, default=0); a.add_argument('--to', dest='b', type=float)
a.add_argument('--fps', type=float, default=2, help='pictures per second of video'); a.add_argument('--at', help='exact times instead, with commas'); a.add_argument('--crop')
a.add_argument('--width', type=int, default=300, help='width of each picture'); a.add_argument('--cols', type=int, default=6); a = a.parse_args()
c = cv2.VideoCapture(a.clip); assert c.isOpened(), 'cannot open ' + a.clip
fps = c.get(cv2.CAP_PROP_FPS); end = c.get(cv2.CAP_PROP_FRAME_COUNT) / fps
T = sorted(float(x) for x in a.at.split(',')) if a.at else np.arange(a.a, min(a.b or end, end), 1 / a.fps)
if len(T) > 120: raise SystemExit(f'{len(T)} pictures is too many for one sheet. Use a shorter stretch or a lower --fps.')
o = []; i = -1; x = None
for t in T:
    n = int(round(t * fps))
    while i < n:
        ok, y = c.read()
        if not ok: break
        x = y; i += 1
    if i < n: break
    y = x
    if a.crop: l, u, r, d = map(int, a.crop.split(',')); y = x[u:d, l:r]
    h, w = y.shape[:2]; y = cv2.resize(y, (a.width, int(a.width * h / w)), interpolation=cv2.INTER_AREA)
    cv2.putText(y, f'{n / fps:.2f}', (4, 18), 0, .55, (0, 0, 0), 3, 16); cv2.putText(y, f'{n / fps:.2f}', (4, 18), 0, .55, (0, 255, 255), 1, 16); o.append(y)
assert o, 'no frames in that stretch'
k = len(o)
while len(o) % a.cols and k > a.cols: o.append(o[0] * 0)
cols = min(a.cols, k); cv2.imwrite(a.out, np.vstack([np.hstack(o[j:j + cols]) for j in range(0, len(o), cols)]), [1, 90]); print(k, 'pictures in', a.out)
