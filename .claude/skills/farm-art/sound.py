"""유니티 화면의 소리를 합성해 Assets/03_Resources/Sounds 에 WAV로 저장한다. 외부 패키지 없음.

python sound.py              전부
python sound.py Pop Roll     이름을 준 것만
"""
import math, random, struct, sys, wave
from pathlib import Path

OUT = Path(__file__).resolve().parents[3] / 'Assets/03_Resources/Sounds'
RATE = 44100
TAU = 2 * math.pi


def env(t, attack, decay):
    """빠르게 올라갔다 지수로 사라지는 소리의 모양."""
    return min(1, t / attack) * math.exp(-t / decay) if attack > 0 else math.exp(-t / decay)


def sweep(f0, f1, seconds, decay, attack=0.004):
    out, phase = [], 0.0
    for i in range(int(RATE * seconds)):
        t = i / RATE
        phase += TAU * (f0 + (f1 - f0) * t / seconds) / RATE
        out.append(math.sin(phase) * env(t, attack, decay))
    return out


def thump(freq, seconds=0.09):
    """나무 공이 땅에 닿는 듯한 낮은 소리."""
    return [(math.sin(TAU * freq * i / RATE * (1 - 0.25 * i / (RATE * seconds))) + 0.3 * math.sin(TAU * 2.1 * freq * i / RATE))
            * env(i / RATE, 0.002, 0.03) for i in range(int(RATE * seconds))]


def noise(seconds, decay, smooth=0.85, seed=1):
    r, y, out = random.Random(seed), 0.0, []
    for i in range(int(RATE * seconds)):
        y = smooth * y + (1 - smooth) * r.uniform(-1, 1)
        out.append(y * 3 * env(i / RATE, 0.005, decay))
    return out


def bell(freq, seconds=1.8):
    """맑은 종소리. 배음을 조금 어긋나게 섞는다."""
    parts = ((1, 1, 0.9), (2.0, 0.35, 0.5), (3.01, 0.18, 0.3), (5.4, 0.08, 0.15))
    return [sum(a * math.sin(TAU * freq * k * i / RATE) * env(i / RATE, 0.006, d) for k, a, d in parts)
            for i in range(int(RATE * seconds))]


def mix(*tracks):
    n = max(start + len(x) for start, x in tracks)
    out = [0.0] * n
    for start, x in tracks:
        for i, v in enumerate(x):
            out[start + i] += v
    return out


def at(seconds):
    return int(RATE * seconds)


def loop(x, fade):
    """끝 부분을 앞부분에 겹쳐 이음매 없이 반복되게 한다."""
    n = at(fade)
    body = x[:-n]
    for i in range(n):
        w = i / n
        body[i] = body[i] * w + x[len(x) - n + i] * (1 - w)
    return body


def chirp_bird(r):
    """새 한 마리가 짧게 지저귀는 소리."""
    base, notes, out = r.uniform(2600, 4200), r.randint(2, 5), []
    for _ in range(notes):
        out += sweep(base * r.uniform(0.9, 1.1), base * r.uniform(1.15, 1.4), r.uniform(0.05, 0.09), 0.05)
        out += [0.0] * at(r.uniform(0.03, 0.07))
    return out


def wind(seconds, seed, level):
    r, y, z, out = random.Random(seed), 0.0, 0.0, []
    for i in range(at(seconds)):
        y = 0.995 * y + 0.005 * r.uniform(-1, 1)
        z = 0.9 * z + 0.1 * y
        swell = 0.6 + 0.4 * math.sin(TAU * i / RATE / 7.3) * math.sin(TAU * i / RATE / 3.1 + 1)
        out.append(z * 18 * level * swell)
    return out


def ambient_day():
    r = random.Random(5)
    tracks = [(0, wind(21, 2, 0.6))]
    t = 0.5
    while t < 19.5:
        tracks.append((at(t), [v * r.uniform(0.15, 0.3) for v in chirp_bird(r)]))
        t += r.uniform(0.8, 2.6)
    return loop(mix(*tracks), 1)


def ambient_night():
    r = random.Random(9)
    tracks = [(0, wind(21, 4, 0.35))]
    for freq, every, level in ((4300, 0.9, 0.12), (3700, 1.3, 0.08)):
        t = r.uniform(0, every)
        while t < 20.5:
            pulse = [math.sin(TAU * freq * i / RATE) * math.sin(math.pi * i / at(0.022)) for i in range(at(0.022))]
            for k in range(3):
                tracks.append((at(t + k * 0.032), [v * level for v in pulse]))
            t += every * r.uniform(0.85, 1.15)
    return loop(mix(*tracks), 1)


PENTA = (523.25, 587.33, 659.25, 783.99, 880.00, 1046.5, 1174.7, 1318.5)  # 도 레 미 솔 라 도 레 미

SOUNDS = {
    'Pop': lambda: mix((0, sweep(260, 920, 0.16, 0.05)), (0, noise(0.03, 0.01, 0.3))),
    'Dirt': lambda: noise(0.35, 0.09, 0.7, seed=3),
    'Roll': lambda: mix(*((at(k * 0.105), [v * (1 - k * 0.15) for v in thump(150 + 12 * (k % 2))]) for k in range(5))),
    'Bump': lambda: mix((0, thump(110, 0.2)), (0, [v * 0.4 for v in noise(0.06, 0.02, 0.5, seed=7)])),
    'Hop': lambda: [v * 0.6 for v in sweep(420, 760, 0.1, 0.04)],
    'Sink': lambda: mix((0, sweep(760, 180, 0.28, 0.12)), (at(0.05), [v * 0.5 for v in noise(0.3, 0.08, 0.7, seed=4)])),
    'Arrive': lambda: mix(*((at(k * 0.09), bell(f, 1.4)) for k, f in enumerate((783.99, 1046.5, 1318.5, 1567.98)))),
    'AmbientDay': ambient_day,
    'AmbientNight': ambient_night,
    **{f'Chime_{k}': (lambda f=f: bell(f)) for k, f in enumerate(PENTA)},
}
PEAK = {'AmbientDay': 0.5, 'AmbientNight': 0.5}

names = sys.argv[1:] or list(SOUNDS)
if unknown := set(names) - set(SOUNDS):
    sys.exit(f'없는 이름: {unknown}. 가능한 이름: {list(SOUNDS)}')
OUT.mkdir(parents=True, exist_ok=True)
for name in names:
    x = SOUNDS[name]()
    if name not in PEAK:  # 반복하지 않는 소리는 끝을 줄여 딸깍 소리를 없앤다
        n = min(len(x), at(0.04))
        for i in range(n):
            x[len(x) - n + i] *= 1 - (i + 1) / n
    gain = PEAK.get(name, 0.8) / max(1e-9, max(abs(v) for v in x))
    data = b''.join(struct.pack('<h', int(max(-1, min(1, v * gain)) * 32767)) for v in x)
    path = OUT / f'{name}.wav'
    buf = Path(path.with_suffix('.tmp'))
    with wave.open(str(buf), 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(data)
    # 같은 소리면 건드리지 않는다 (art.py 와 같은 이유)
    changed = not path.exists() or path.read_bytes() != buf.read_bytes()
    if changed:
        buf.replace(path)
    else:
        buf.unlink()
    print(f'{path.name}  {len(x) / RATE:.2f}s  {"저장" if changed else "그대로"}')
