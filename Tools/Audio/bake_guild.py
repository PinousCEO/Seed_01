"""Bake the original guild action sounds. Run with Python 3 and NumPy."""
from pathlib import Path
import hashlib
import math
import uuid
import wave

import numpy as np

RATE = 32000
OUT = Path(__file__).resolve().parents[2] / "Codex_01/Assets/SevenBells/Content/Library/Audio/SFX/Guild"
# Bell, wood and glazed ceramic partials. All timings are in seconds.
GLASS = ((1, 1), (2.012, .22), (2.74, .13), (4.19, .09))
WOOD = ((1, 1), (1.52, .44), (2.63, .19), (4.7, .10))
METAL = ((1, .9), (1.49, .24), (2.31, .26), (3.88, .13), (5.09, .11))
SILK = ((1, 1), (1.007, .38), (2, .10))


class Cue:
    def __init__(self, name, duration):
        self.name = name
        self.samples = np.zeros(round(duration * RATE))
        self.rng = np.random.default_rng(int(hashlib.sha256(name.encode()).hexdigest()[:8], 16))

    def segment(self, at, length):
        start = round(at * RATE)
        data = self.samples[start:start + round(RATE * length)]
        return data, np.arange(len(data)) / RATE

    def note(self, at, hz, gain, decay, timbre=GLASS, attack=.0018, bend=0):
        data, t = self.segment(at, 6 * decay)
        edge = -np.expm1(-t / attack)
        phase = 2 * np.pi * hz * (t + .018 * bend * (1 - np.exp(-t / .018)))
        for index, (mult, volume) in enumerate(timbre):
            if mult * hz < RATE * .44:
                data += gain * volume * np.sin(phase * mult) * edge * np.exp(-(1 + index * .48) * t / decay)

    def air(self, at, length, gain, low, high, peak=.12):
        data, t = self.segment(at, length)
        noise = self.rng.normal(size=len(data))
        f = np.fft.rfftfreq(len(t), 1 / RATE)
        band = np.exp(-(f / high)**4) - np.exp(-(f / low)**4)
        signal = np.fft.irfft(np.fft.rfft(noise) * band, n=len(t))
        u = t / length
        env = np.sin(np.pi / 2 * np.minimum(u / peak, (1 - u) / (1 - peak)))**2
        data += gain * signal / signal.std() * env

    def slide(self, at, length, low, high, gain, curve=1.4):
        data, t = self.segment(at, length)
        u = t / length
        phase = 2 * np.pi * t * (low + (high - low) * u**curve / (curve + 1))
        data += gain * np.sin(np.pi * u)**1.6 * (np.sin(phase) + .18 * np.sin(2 * phase))

    def run(self, at, gap, notes, gain=.36, decay=.092, timbre=GLASS):
        for index, hz in enumerate(notes):
            self.note(at + gap * index, hz, gain * (.94 ** index), decay, timbre)

    def knock(self, at, root, force=1):
        self.note(at, root, force * .86, .034, WOOD, bend=.22)
        self.air(at, .063, .19 * force, 420, 3620, .039)

    def save(self, space=.05):
        data = self.samples
        for dt, a in ((.038, space), (.068, .6 * space), (.106, .42 * space)):
            shift = round(dt * RATE)
            data[shift:] += a * data[:-shift]
        data -= data.mean()
        data[:32] *= np.linspace(0, 1, 32)
        data[-790:] *= np.linspace(1, 0, 790)
        assert np.isfinite(data).all() and np.max(np.abs(data)) > .01
        # Match each short cue by energy while keeping headroom for simultaneous board voices.
        data = np.tanh(.245 * data / np.sqrt(np.mean(data * data)))
        data *= min(.60 / np.abs(data).max(), .131 / np.sqrt(np.mean(data * data)))
        path = OUT / (self.name + ".wav")
        with wave.open(str(path), "wb") as wav:
            wav.setparams((1, 2, RATE, 0, "NONE", ""))
            wav.writeframes(np.round(data * 32767).astype("<i2").tobytes())
        # Use this project's uncompressed short-effect settings with stable per-clip GUIDs.
        meta = Path(str(path) + ".meta")
        if not meta.exists():
            model = (OUT.parent / "Interface/tap.wav.meta").read_text(encoding="utf-8-sig")
            lines = model.splitlines()
            for i, line in enumerate(lines):
                if line.startswith("guid:"):
                    lines[i] = "guid: " + uuid.uuid5(uuid.NAMESPACE_URL, "sevenbells/guild/" + self.name).hex
                if line.strip().startswith("userData:"):
                    lines[i] = "  userData: SevenBells procedural Foley"
            meta.write_text("\n".join(lines) + "\n", encoding="utf8")


def prologue():
    # One short bronze strike, transposed by the reader. Leave space for
    # the answering note in the gem instead of baking a long audio track.
    c = Cue("prologue_bell", .83)
    c.note(0, 523.25, .72, .238, ((1, 1), (2.004, .34), (2.39, .21), (3.02, .25), (4.59, .12)))
    c.note(.004, 261.63, .35, .24, SILK, attack=.008)
    c.air(0, .04, .046, 900, 5800)
    c.save(.15)


def fanfare():
    # A pair of cork pops, a rising brass call and the guild bell on the downbeat.
    c = Cue("fanfare", 1.27)
    brass = ((1, 1), (2, .57), (3, .31), (4, .17), (5, .08))
    for at, root in ((0, 184), (.093, 229)):
        c.note(at, root, .76, .036, WOOD, bend=.57)
        c.air(at, .134, .12, 690, 5400, .055)
    for i, hz in enumerate((392, 493.88, 587.33, 783.99)):
        at = .018 + .096 * i
        c.note(at, hz, .74, .19 if i == 3 else .068, brass, attack=.009, bend=-.031)
        c.note(at, hz * 2, .18, .105)
    c.note(.306, 392, .48, .199, brass, attack=.014)
    c.note(.306, 587.33, .33, .17, brass, attack=.014)
    c.run(.319, .055, [987.77, 1174.66, 1567.98], .36, .154)
    c.save(.095)


def village():
    # Paper edge, folded chart and a small wax stamp.
    c = Cue("leaf", .24)
    c.air(0, .124, .23, 860, 6500, .62)
    c.air(.074, .143, .15, 490, 3300, .23)
    c.knock(.102, 338, .29)
    c.save(0)
    c = Cue("chart", .42)
    c.air(0, .26, .115, 460, 3500, .44)
    c.run(.084, .073, [392, 587, 784], .42, .047, WOOD)
    c.save()
    c = Cue("stamp", .23)
    c.knock(.008, 185)
    c.air(.006, .065, .12, 840, 5320)
    c.note(.039, 870, .14, .04, METAL)
    c.save(0)
    for upgrade in (False, True):
        c = Cue("improve" if upgrade else "build", .82)
        c.knock(0, 167 if upgrade else 209)
        c.knock(.131, 221 if upgrade else 261, .84)
        c.air(.08, .28, .07, 290, 4700, .58)
        c.run(.227, .068, [587, 784, 988, 1175] if upgrade else [392, 494, 587], .53, .123)
        c.save(.095)
    c = Cue("harvest", .59)
    c.air(.002, .29, .105, 710, 4400, .22)
    for i in range(17):
        c.note(c.rng.uniform(.02, .24), c.rng.uniform(340, 700), .15, .016, WOOD)
    c.run(.099, .073, [880, 1109, 1319], .44, .081, METAL)
    c.save()
    c = Cue("sail", .71)
    c.air(0, .5, .17, 200, 1840, .33)
    c.slide(.024, .24, 230, 515, .28)
    c.run(.146, .142, [659, 988], .34, .11, METAL)
    c.save()
    c = Cue("parcel", .52)
    c.air(0, .13, .14, 380, 2900)
    c.knock(.056, 198)
    c.run(.133, .077, [659, 880, 1319], .48, .072)
    c.save()
    c = Cue("trade", .37)
    c.knock(0, 370, .56)
    c.run(.05, .05, [1245, 933, 1661], .34, .065, METAL)
    c.save()
    c = Cue("research", .84)
    c.air(0, .50, .054, 690, 3900, .62)
    c.slide(.018, .30, 196, 784, .31)
    c.run(.075, .077, [587, 784, 1175, 1568], .38, .106)
    c.note(.333, 392, .32, .14, SILK)
    c.save(.11)
    for name, steps in (("pet", 1), ("train", 2), ("evolve", 3)):
        c = Cue(name, [.25, .50, .81][steps-1])
        for i in range(steps):
            pitch = [620, 829, 1046][i]
            c.slide(.006 + i * .124, .115, pitch, pitch * 1.52, .52, .55)
            c.knock(i * .124, pitch * .47, .29)
        if steps == 3:
            c.run(.313, .048, [784, 988, 1175, 1568], .37, .095)
        c.save()
    c = Cue("claim", .54)
    c.knock(0, 264, .48)
    c.run(.047, .064, [523, 659, 784, 1046], .44, .086)
    c.save()
    c = Cue("sweep", .84)
    c.air(0, .33, .135, 246, 4070, .59)
    c.knock(.188, 196, .66)
    c.run(.185, .058, [392, 587, 784, 988, 1175], .6, .092, METAL)
    c.save(.09)
    c = Cue("latch", .23)
    c.knock(0, 400, .45)
    c.knock(.058, 256, .59)
    c.note(.061, 1740, .20, .032, METAL)
    c.save(0)


def board():
    c = Cue("stage", .20)
    c.knock(.002, 414, .52)
    c.note(.017, 831, .16, .04, GLASS)
    c.save(0)
    c = Cue("depart", .76)
    c.knock(.001, 138)
    c.air(.042, .45, .082, 100, 1820, .46)
    c.run(.042, .119, [293.66, 440, 587.33], .50, .146, SILK)
    c.save(.086)
    c = Cue("deal", .33)
    for i in range(3):
        c.air(.054 * i, .121, .133, 620 + i * 420, 4420, .47)
        c.knock(.039 + .054 * i, 444 + i * 102, .245)
    c.save(.018)
    c = Cue("revive", .94)
    c.slide(0, .42, 131, 523, .32)
    c.air(.017, .59, .078, 290, 3250, .62)
    c.run(.23, .058, [392, 523, 659, 784, 1046], .48, .168)
    c.save(.15)
    c = Cue("coin", .43)
    c.run(.001, .08, [1175, 1760], .4, .094, METAL)
    c.note(.032, 518, .15, .034, WOOD)
    c.save()
    c = Cue("engrave", .41)
    c.air(0, .12, .12, 1090, 5280)
    c.knock(.069, 185)
    c.run(.068, .037, [622, 1245], .42, .09, METAL)
    c.save()
    c = Cue("chain", .38)
    for i in range(6):
        c.note(i * .026, 687 + c.rng.random() * 887, .31, .038, METAL)
    c.air(.047, .13, .095, 550, 5000)
    c.knock(.016, 208, .71)
    c.save(.06)
    c = Cue("stone", .33)
    c.knock(0, 128)
    c.air(.003, .21, .22, 165, 1570)
    for i in range(6):
        c.knock(.044 + i * .027, c.rng.uniform(280, 566), .45 - i * .059)
    c.save(.035)
    c = Cue("thaw", .45)
    c.air(0, .17, .112, 870, 6500)
    c.knock(.004, 307, .46)
    for i in range(9):
        c.note(.001 + i * .019, c.rng.uniform(1190, 2890), .24 - i * .01, .035 + .004 * i)
    c.save(.075)
    c = Cue("freeze", .51)
    c.air(.003, .394, .095, 980, 4680, .63)
    c.run(.104, .052, [1760, 1319, 988, 880], .35, .06)
    c.save(.095)
    c = Cue("lamp", .47)
    for j, f in enumerate([480, 660, 905]):
        c.slide(j * .047, .096, f * .56, f, .51, .23)
    c.note(.122, 1319, .32, .11)
    c.save(.06)
    c = Cue("water", .38)
    c.air(0, .24, .086, 180, 2420, .35)
    for i, root in enumerate([411, 738, 598, 911]):
        c.slide(.002 + i * .046, .070, root * .73, root * 1.39, .52, .42)
    c.save(.05)
    c = Cue("bloom", .58)
    c.slide(0, .172, 327, 619, .34)
    c.run(.104, .052, [784, 988, 1175], .4, .107)
    c.save(.10)
    c = Cue("wind", .53)
    c.air(0, .419, .175, 221, 1730, .29)
    c.air(.072, .17, .082, 510, 4470, .21)
    c.note(.154, 739, .32, .11, SILK)
    c.knock(.092, 298, .52)
    c.save()
    c = Cue("pause", .21)
    c.run(.003, .044, [659, 494], .4, .038, WOOD)
    c.save(0)
    c = Cue("resume", .24)
    c.run(.003, .045, [494, 740], .37, .036, GLASS)
    c.save(0)


def summoning():
    # B-flat family to resolve into the existing reveal chime.
    c = Cue("cut", .35)
    c.air(.007, .126, .092, 1230, 5300)
    c.note(0, 878, .27, .027, METAL)
    c.note(.009, 1397, .37, .074)
    c.save()
    c = Cue("shell", .36)
    for at, hz in ((.003, 452), (.056, 734), (.082, 523)):
        c.knock(at, hz, .57)
        c.air(at, .094, .094, 760, 5270)
    c.slide(.101, .125, 562, 1012, .29, .33)
    c.save()
    for i, theme in enumerate(("crystal", "orbit", "prism")):
        c = Cue(theme + "_rise", .61)
        c.air(0, .532, .075, 350, 2600 + 900 * i, .81)
        if i == 0:
            c.run(.047, .111, [587.33, 698.46, 932.33, 1174.66], .46, .061, GLASS)
        elif i == 1:
            for j in range(2):
                c.slide(.091*j, .408, 233*(1+j*.5), 698*(1+j*.5), .37)
            c.run(.19, .087, [698.46, 932.33, 1396.91], .28, .095)
        else:
            c.slide(0, .51, 146.83, 466.16, .38)
            c.run(.038, .054, [466.16, 587.33, 698.46, 932.33, 1174.66, 1396.91, 1864.66], .38, .078)
        c.save(.09)
    c = Cue("crystal_open", .65)
    c.run(0, .054, [698.46, 1174.66, 1396.91], .37, .137)
    c.save(.11)
    c = Cue("orbit_open", .77)
    c.slide(.008, .254, 466, 932, .33)
    c.slide(.046, .32, 1397, 699, .21)
    c.run(.084, .092, [587.33, 932.33, 1174.66], .52, .154, SILK)
    c.save(.12)
    c = Cue("prism_open", 1.05)
    c.air(.002, .343, .156, 214, 5600)
    c.note(.004, 146.83, .56, .162, WOOD, bend=.63)
    for hz in [233.08, 349.23, 587.33, 932.33]:
        c.note(.012, hz, .33, .266, SILK, attack=.018)
    c.run(.066, .063, [1864.66, 1396.91, 1174.66, 1396.91, 1864.66, 2349.32], .28, .122)
    c.save(.168)


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True, parents=True)
    village()
    prologue()
    fanfare()
    board()
    summoning()
