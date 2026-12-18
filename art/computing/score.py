"""Synthesize the stereo score for Stellar Mind. No external samples."""
import argparse
import wave

import numpy as np
from scipy import signal

SR = 48000
N = 24 * SR
MIX = np.zeros((N, 2))
RNG = np.random.default_rng(674)
TAU = 2 * np.pi


def hz(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def note(start, duration, midi, gain, pan=0, attack=1., partials=(1., .35, .1), decay=0):
    off = round(start * SR)
    n = min(N - off, int(duration * SR))
    t = np.arange(n) / SR
    f = hz(midi)
    hold = np.sin(np.pi * np.clip(t/attack, 0, 1) / 2)**2
    fade = np.cos(np.pi * np.clip((t-attack)/(duration-attack), 0, 1) / 2)**2
    env = gain * hold * fade * np.exp(-t * decay)
    for ch in range(2):
        out = np.zeros(n)
        for k, a in enumerate(partials):
            # Very slow pitch drift over a stable fundamental.
            phi = TAU * f * (k+1) * (t + .00016*np.sin(.93*t+2*k))
            drift = t * (2*ch-1) * (.28 if f > 110 else .04)
            phase = (k+1)*.7 + drift + .21*np.sin(t*1.73+k+ch)
            out += a * np.sin(phi + phase) * np.exp(-k*t*decay*.84)
        MIX[off:off+n, ch] += env * out * np.sqrt(.5+pan*(ch-.5))


def air(start, crest, tail, lo, hi, gain):
    off = int(start * SR)
    n = min(N-off, int(SR*(crest+tail)))
    t = np.arange(n)/SR
    envelope = np.sin(np.pi*.5*np.minimum(1., t/crest))**3
    envelope *= np.cos(np.pi*.5*np.maximum(0., (t-crest)/tail))**3
    for ch in range(2):
        sos = signal.butter(2, (lo, hi), fs=SR, output='sos', btype='bandpass')
        y = signal.sosfilt(sos, RNG.normal(size=n))
        MIX[off:off+n, ch] += gain * envelope * y / np.std(y)


def score():
    # D minor add 9. An ascending open fifth comes into focus at the zenith.
    note(.0, 23.9, 26, .21, 0., 3.3, (1., .32, .11, .035))
    note(.0, 22., 38, .12, 0., 2., (1., .24, .13, .035))
    for start, notes in [(0., (45, 52, 57, 62)), (3.8, (34, 53, 57, 60)),
                         (8., (29, 48, 55, 64)), (11.5, (36, 55, 60, 64)),
                         (15.5, (38, 52, 57, 65)), (18., (45, 57, 62, 64))]:
        for i, pitch in enumerate(notes):
            note(start + .22*i, 9.5, pitch, [.135, .087, .068, .044][i],
                 (.14, -.56, .43, -.21)[i], 3.45, (1., .27, .15, .05, .026, .008))
    for start, key, side, gain in [(1.9, 74, -.34, .067), (3.35, 76, .47, .042),
                                  (5.1, 69, -.31, .053), (7.74, 72, -.12, .042),
                                  (9.05, 76, .27, .060), (10.68, 81, -.22, .056),
                                  (11.97, 86, .1, .047), (14.96, 79, -.31, .035),
                                  (16.4, 77, .24, .048), (17.91, 76, -.32, .033),
                                  (19.05, 74, .06, .054)]:
        note(start, 4.7, key, gain, side, .026, (1., .29, .06, .015), 1.55)
        note(start+.39, 4.3, key+.037, gain*.35, -side, .08, (1., .11), 1.37)
        note(start+.86, 3.7, key-.038, gain*.25, side, .13, (1., .04), 1.54)
    for t in [2.48, 10.48, 18.48]:
        air(t-.84, .84, 1., 850, 4900, .0019)
        note(t, 1.16, 93, .008, .41, .019, (1., .05), 3.0)
    air(.12, 4.2, 6, 170, 1250, .005)
    air(4., 7.86, 4.2, 390, 3600, .0078)
    air(8., 3.98, 5.1, 41, 172, .026)
    air(15., 2.1, 6.3, 420, 2020, .0035)
    note(11.86, 6., 26, .21, 0., .31, (1., .39, .117, .019), .67)
    # Independent, damped stereo tails; no reverb in the desktop loop.
    t = np.arange(4*SR)/SR
    for ch in range(2):
        ir = RNG.normal(size=t.size)*np.exp(-t*1.69)*(1-np.exp(-t*47.))
        ir = signal.sosfilt(signal.butter(1, (340, 5800), fs=SR, output='sos', btype='bandpass'), ir)
        wet = signal.fftconvolve(MIX[:, ch], ir/np.linalg.norm(ir))[:N]
        MIX[:, ch] += .30*wet
    fade = np.clip((24 - np.arange(N)/SR)/3.3, 0., 1.)
    track = np.tanh(MIX * 1.72)*np.sin(np.pi*.5*fade[:, None])**2
    return .80 * track / np.max(np.abs(track))


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('output')
    with wave.open(p.parse_args().output, 'wb') as wav:
        wav.setparams((2, 2, SR, 0, 'NONE', 'not compressed'))
        wav.writeframes((score()*32767).astype('<i2').tobytes())
