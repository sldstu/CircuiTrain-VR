"""Create original, short mono PCM workshop feedback. No downloaded recordings."""
import math
import random
import struct
import wave
from pathlib import Path

DEST = Path(__file__).resolve().parents[1] / "Assets/_CircuiTrain/Resources/WorkshopAudio"
RATE = 22050
random.seed(141)


def tone(t, start, frequency, decay, gain):
    age = t - start
    return 0 if age < 0 else gain * math.sin(2 * math.pi * frequency * age) * math.exp(-age * decay)


def render(name, duration, profile):
    data = []
    previous = 0
    for n in range(int(duration * RATE)):
        t = n / RATE
        noise = random.uniform(-1, 1)
        high = noise - previous
        previous = noise
        value = profile(t, high)
        # Smooth the very first and last samples to avoid unrelated playback pops.
        value *= min(1, t / .002, (duration - t) / .012)
        data.append(value)
    peak = max(abs(v) for v in data) or 1
    pcm = b"".join(struct.pack("<h", int(v / peak * .58 * 32767)) for v in data)
    with wave.open(str(DEST / (name + ".wav")), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(pcm)


def knock(t, noise, frequency=650):
    return tone(t, 0, frequency, 65, .8) + noise * math.exp(-t * 110) * .3


def metal(t, noise, frequency=2200):
    return knock(t, noise, frequency) + tone(t, .022, frequency * .61, 45, .25)


def rasp(t, noise):
    envelope = math.sin(math.pi * min(1, t / .19)) ** .6
    texture = .35 + .3 * max(0, math.sin(2 * math.pi * 78 * t))
    return noise * envelope * texture + tone(t, 0, 270, 25, .1)


def strip(t, noise):
    envelope = math.sin(math.pi * min(1, t / .26)) ** .5
    return noise * envelope * (.18 + .25 * max(0, math.sin(2 * math.pi * 113 * t))) + tone(t, .19, 1200, 65, .28)


def notes(frequencies, spacing, decay=12):
    return lambda t, _: sum(tone(t, i * spacing, f, decay, .65) + tone(t, i * spacing, f * 2, decay * 2, .07) for i, f in enumerate(frequencies))


if __name__ == "__main__":
    DEST.mkdir(parents=True, exist_ok=True)
    profiles = [
        ("Select", .1, knock), ("Lock", .18, metal),
        ("ScrewTurn", .19, rasp), ("Grip", .18, lambda t, n: metal(t, n, 1150)),
        ("Strip", .26, strip), ("Seat", .18, lambda t, n: metal(t, n, 850)),
        ("Clip", .15, lambda t, n: metal(t, n, 2800)),
        ("Meter", .3, notes([1000, 1000], .13, 28)),
        ("Done", .55, notes([660, 990], .16)),
        ("MissionStart", .8, notes([392, 523, 659], .16, 9)),
        ("MissionEnd", 1.1, notes([523, 659, 784, 1047], .18, 8)),
        ("Cancel", .25, notes([650, 430], .075, 23)),
        ("Error", .3, notes([220, 200], .12, 23)),
        ("Switch", .12, lambda t, n: knock(t, n, 1600)),
    ]
    for args in profiles:
        render(*args)
    print(f"Created {len(profiles)} original PCM cues in {DEST}")
