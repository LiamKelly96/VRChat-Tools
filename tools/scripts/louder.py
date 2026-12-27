"""Cuts the sound out of a video (or takes a sound file) and makes it loud for VRChat, without moving its timing.
  python3 louder.py clip.mp4 My_Audio.ogg --start 18 --length 38.5              talking
  python3 louder.py clip.mp4 My_Audio.ogg --music --target -9                   songs: gentler, keeps the bass
Always start from the original. Running it on its own output piles up distortion."""
import argparse, os, re, subprocess as sp, tempfile, numpy as np
from scipy.signal import fftconvolve
a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
a.add_argument('source'); a.add_argument('out'); a.add_argument('--start', type=float, default=0); a.add_argument('--length', type=float)
a.add_argument('--target', type=float, default=-7, help='LUFS; -7 is very loud, -10 is cleaner'); a.add_argument('--music', action='store_true'); a = a.parse_args()
assert os.path.abspath(a.source) != os.path.abspath(a.out), 'the output would overwrite the source'
tmp = tempfile.mkdtemp(); cut, t = tmp + '/cut.wav', tmp + '/t.ogg'
def lufs(p):
    s = sp.run(['ffmpeg', '-hide_banner', '-nostats', '-i', p, '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True).stderr.split('Summary')[1]
    return float(re.search(r'I:\s+(-?[\d.]+)', s)[1]), float(re.search(r'Peak:\s+(-?[\d.]+)', s)[1])
raw = lambda p: np.frombuffer(sp.run(['ffmpeg', '-v', 'error', '-i', p, '-ac', '1', '-ar', '44100', '-f', 'f32le', '-'], capture_output=True).stdout, 'f4')
sp.run(['ffmpeg', '-v', 'error', '-y', '-ss', str(a.start), '-i', a.source] + (['-t', str(a.length)] if a.length else []) + ['-vn', '-ac', '1', '-ar', '44100', '-c:a', 'pcm_f32le', cut], check=True)
i0, _ = lufs(cut); g, drive = -20 - i0, 9. if not a.music else 6.
for _ in range(12):
    if a.music: af = f'highpass=f=40,volume={g}dB,acompressor=threshold=-20dB:ratio=2.5:attack=12:release=160:knee=8:makeup=1,volume={drive}dB,alimiter=limit=1:attack=4:release=60:level=0:latency=1,aresample=176400,volume=2.5dB,asoftclip=type=tanh:threshold=0.95,aresample=44100,alimiter=limit=0.89:attack=2:release=50:level=0:latency=1'
    else: af = f'highpass=f=110,volume={g}dB,acompressor=threshold=-26dB:ratio=5:attack=4:release=110:knee=6:makeup=1,equalizer=f=2600:t=q:w=0.9:g=3,volume={drive}dB,aresample=176400,asoftclip=type=tanh:threshold=0.95,aresample=44100,alimiter=limit=0.89:attack=1.5:release=45:level=0:latency=1'
    sp.run(['ffmpeg', '-v', 'error', '-y', '-i', cut, '-af', af, '-ac', '1', '-ar', '44100', '-c:a', 'libvorbis', '-q:a', '6', t], check=True); i, p = lufs(t)
    if abs(i - a.target) < .2: break
    drive = min(drive + (a.target - i) * 1.2, 40)
x, y = raw(cut), raw(t); n = min(len(x), len(y), 44100 * 40); shift = (fftconvolve(y[:n], x[:n][::-1]).argmax() - n + 1) / 44.1
sp.run(['ffmpeg', '-v', 'error', '-y', '-i', t, '-c', 'copy', a.out], check=True)
print(f'{i0:.1f} -> {i:.1f} LUFS, peak {p:.1f} dB, length {len(x) / 44100:.3f} -> {len(y) / 44100:.3f} s, timing moved {shift:.2f} ms, {100 * (abs(y) > .85).mean():.1f}% at the ceiling')
if abs(i - a.target) > .5: print('Did not reach the target. That is as loud as this recording goes.')
if abs(shift) > 5: print('WARNING: the timing moved, so lip sync would be off.')
