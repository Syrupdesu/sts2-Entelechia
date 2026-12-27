"""给样片配音并剪辑：按日志里的 cue 行把合成音效放到对应的帧上。
用法: python tools/mix.py 段目录... 输出.mp4（需要 numpy、ffmpeg）。录像里没有游戏自己的声音，听到的都是合成音效。"""
import re, subprocess, sys, tempfile, wave
from pathlib import Path
import numpy as np
SR, FPS = 44100, 60
sfx = Path(__file__).resolve().parent.parent / 'assets/sfx'
def load(n):
    with wave.open(str(sfx / f'{n}.wav')) as w: return np.frombuffer(w.readframes(w.getnframes()), '<i2') / 32768
*segs, out = map(Path, sys.argv[1:]); tmp = Path(tempfile.mkdtemp()); jobs = []
for i, d in enumerate(segs):
    log = (d / 'godot.log').read_text(errors='ignore')
    a, b = int(re.search(r'\[FX\] (\d+) begin ', log)[1]), int(re.findall(r'\[FX\] (\d+) end ', log)[-1])
    a += 20; track = np.zeros(int((b - a) / FPS * SR) + SR * 3)
    for f, n, pitch, vol in re.findall(r'\[FX\] (\d+) cue (\w+) ([\d.]+) ([\d.]+)', log):
        if int(f) < a: continue
        x = load(n); x = np.interp(np.arange(0, len(x) - 1, float(pitch)), np.arange(len(x)), x) * float(vol) * .8
        at = int((int(f) - a) / FPS * SR); x = x[:max(0, len(track) - at)]; track[at:at + len(x)] += x
    track = np.tanh(track)[:int((b - a) / FPS * SR)]
    with wave.open(str(tmp / f'{i}.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((track * 32000).astype('<i2').tobytes())
    jobs.append(subprocess.Popen(['ffmpeg', '-v', 'error', '-y', '-ss', str(a / FPS), '-t', str((b - a) / FPS), '-i', d / 'raw.avi', '-i', tmp / f'{i}.wav', '-map', '0:v', '-map', '1:a',
        '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '23', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '192k', tmp / f'{i}.mp4']))
assert not any(j.wait() for j in jobs), 'ffmpeg 失败'
(tmp / 'list').write_text(''.join(f"file '{tmp}/{i}.mp4'\n" for i in range(len(segs))))
out.parent.mkdir(parents=True, exist_ok=True)
subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', tmp / 'list', '-c', 'copy', '-movflags', '+faststart', out], check=True); print(out)
