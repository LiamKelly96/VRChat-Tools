"""Looks for flipping forearms and over-bent wrists in finished animations. Run it after building.
  python3 hand_check.py "path/to/Unity project"                       every Assets/*/Generated/*_Body.anim
  python3 hand_check.py Assets/NobodyLook/Generated/Look_Body.anim    just one"""
import glob, os, re, sys, numpy as np
if len(sys.argv) < 2: raise SystemExit(__doc__)
fs = [f for p in sys.argv[1:] for f in ([p] if os.path.isfile(p) else sorted(glob.glob(os.path.join(glob.escape(p), 'Assets/*/Generated/*_Body.anim'))))]
if not fs: raise SystemExit('No *_Body.anim files found there.')
def load(p):
    s = open(p, encoding='utf8').read(); s = s[s.index('m_FloatCurves:'):]; s = s[:s.index('m_PPtrCurves')]; o = {}
    for b in s.split('  - serializedVersion: 2\n    curve:')[1:]:
        o[re.search(r'attribute: (.*)', b).group(1).strip()] = np.array([(float(t), float(v)) for t, v in re.findall(r'\n        time: (\S+)\n        value: (\S+)', b)])
    return o
for f in fs:
    o = load(f); T = max(v[-1, 0] for v in o.values()); t = np.arange(0, T, 1 / 30); print(f'\n{os.path.basename(f)}  {T:.1f} s')
    for s in ('Left ', 'Right '):
        g = lambda k: np.interp(t, o[s + k][:, 0], o[s + k][:, 1]); y = g('Forearm Twist In-Out') * 90; d = abs(y[12:] - y[:-12]); ev = []; i = 0
        while i < len(d):
            if d[i] > 100: j = i + d[i:i + 15].argmax(); ev.append(f'{t[j]:.1f}s'); i = j + 12
            else: i += 1
        w = max(abs(g('Hand Down-Up')).max(), abs(g('Hand In-Out')).max()); lim = abs(y).max(); fast = np.percentile(abs(np.diff(y)) * 30, 99)
        bad = ' <- TWISTED TOO FAR' * bool(lim > 95) + ' <- FLIPPING' * bool(fast > 600) + ' <- WRIST BENT TOO FAR' * bool(w > 1.15)
        print(f'  {s.strip():5}  forearm up to {lim:3.0f} deg, fastest {fast:3.0f} deg/s, wrist {w:.2f} of its limit, {len(ev)} big quick turns {" ".join(ev)}{bad}')
