"""合成动效用的短音效，写进 assets/sfx/。全部由噪声、正弦和滤波算出来，不用任何采样。
流血不配音：获得血痕时游戏自己会播原版的增益音效。
用法: python tools/synth.py（需要 numpy）"""
import wave, sys
from pathlib import Path
import numpy as np
SR = 44100
OUT = Path(__file__).resolve().parent.parent / 'assets/sfx'
rng = np.random.default_rng(4010)

def t(d): return np.arange(int(SR * d)) / SR
def noise(d): return rng.uniform(-1, 1, int(SR * d))
def env(x, a, d, p=1.0):
    """a 秒起音，之后按时间常数 d 衰减"""
    return np.minimum(1, x / max(a, 1e-4)) ** p * np.exp(-np.maximum(0, x - a) / d)
def curve(x, *pts): return np.interp(x, [p[0] for p in pts], [p[1] for p in pts])
def sweep(f): return np.sin(2 * np.pi * np.cumsum(f) / SR)
def svf(x, fc, q, mode='bp'):
    """状态变量滤波器，截止频率可以逐样本变化"""
    g = np.tan(np.pi * np.minimum(np.broadcast_to(fc, x.shape), SR * .45) / SR).tolist(); k = 1 / q
    out = np.empty(len(x)); a = b = 0.0
    for i, (v, gi) in enumerate(zip(x.tolist(), g)):
        h = (v - (gi + k) * a - b) / (1 + gi * (gi + k)); bp = gi * h + a; lp = gi * bp + b
        a, b = gi * h + bp, gi * bp + lp
        out[i] = bp * k if mode == 'bp' else lp if mode == 'lp' else h
    return out
def ring(x, base, ratios, decay, start=0.0):
    """金属余音：不成倍数的分音，越高的散得越快"""
    y = np.zeros_like(x); u = np.maximum(0, x - start)
    for i, r in enumerate(ratios): y += np.sin(2 * np.pi * base * r * u + rng.uniform(0, 6)) * np.exp(-u * (1 + i * .55) / decay) / (1 + i * .5)
    return y * (x >= start) * np.minimum(1, u / .002)
def room(x, tail=.25, wet=.2):
    n = int(SR * tail); ir = rng.normal(0, 1, n) * np.exp(-np.arange(n) / (n / 5)); ir = svf(ir, 3200., .7, 'lp'); ir /= np.sqrt((ir ** 2).sum())
    size = len(x) + n; y = np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(ir, size), size); y[:len(x)] += x / max(wet, 1e-6) ; return y * wet
def save(name, x, peak=.8):
    x = np.tanh(x / np.abs(x).max() * 1.25); x = x / np.abs(x).max() * peak; n = int(SR * .012); x[-n:] *= np.linspace(1, 0, n)
    OUT.mkdir(exist_ok=True)
    with wave.open(str(OUT / f'{name}.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes())
    print(f'{name}: {len(x) / SR:.2f}s rms {20 * np.log10(np.sqrt((x ** 2).mean())):.1f} dB')

STEEL = [1, 1.47, 2.09, 2.56, 3.39, 4.61]

def slash():
    x = t(.42); fc = curve(x, (0, 900), (.07, 5200), (.16, 1700), (.42, 700))
    air = svf(noise(.42), fc, 2.2) * curve(x, (0, 0), (.03, .35), (.075, 1), (.13, .45), (.42, 0))
    cut = svf(noise(.42), 7000., .8, 'hp') * env(np.maximum(0, x - .068), .001, .016) * (x > .068)
    thud = sweep(curve(x, (0, 150), (.08, 150), (.16, 58))) * env(np.maximum(0, x - .07), .003, .05) * (x > .07)
    return room(air * 1.5 + cut * .5 + thud * .55 + ring(x, 1870, STEEL, .10, .068) * .10, .22, .18)
def bleed():
    x = t(.5); wet = svf(noise(.5), curve(x, (0, 2600), (.05, 700), (.5, 400)), 3.0) * env(x, .004, .035)
    y = wet * 1.6
    for at, f, v in [(.07, 520, .55), (.15, 690, .4), (.245, 455, .5), (.36, 610, .25)]:  # 水滴：频率很快往上翘
        u = np.maximum(0, x - at); y += sweep(f * (1 + 1.1 * (1 - np.exp(-u / .018)))) * env(u, .002, .022) * (x > at) * v
    return room(y, .3, .25)
def siphon_in():
    x = t(.75); y = np.zeros_like(x)
    for at, v in [(0, 1), (.17, .6)]:  # 心跳两下
        u = np.maximum(0, x - at); y += sweep(48 + 62 * np.exp(-u / .022)) * env(u, .004, .075) * (x >= at) * v
    air = svf(noise(.75), curve(x, (0, 700), (.12, 2400), (.75, 900)), 3.5) * env(x, .02, .11) * .5
    glow = sum(np.sin(2 * np.pi * f * x + i) * v for i, (f, v) in enumerate([(440, 1), (523.25, .7), (659.25, .6), (880, .3)])) * env(x, .05, .2) * .10
    return room(y * 1.1 + air + glow, .4, .25)
def throw():
    x = t(.3); return svf(noise(.3), curve(x, (0, 500), (.14, 2300), (.3, 1100)), 2.5) * curve(x, (0, 0), (.12, 1), (.3, 0))
def burn():
    x = t(.95); whoomp = svf(noise(.95), curve(x, (0, 260), (.06, 950), (.3, 420), (.95, 180)), .9, 'lp') * env(x, .03, .17) * 2.2
    sub = sweep(curve(x, (0, 95), (.2, 46), (.95, 40))) * env(x, .012, .09) * .8
    pops = np.zeros_like(x); at = np.sort(rng.uniform(.03, .8, 26))
    for a in at: i = int(a * SR); n = int(SR * rng.uniform(.002, .006)); pops[i:i + n] += rng.uniform(-1, 1, n) * np.exp(-np.arange(n) / (n / 4)) * rng.uniform(.3, 1) * (1 - a)
    hiss = svf(noise(.95), 3400., .7) * env(x, .05, .2) * .35 * (1 + .5 * np.sin(2 * np.pi * 17 * x))
    return room(whoomp + sub + svf(pops, 2600., 1.4) * 2.2 + hiss, .2, .15)
def gather():
    x = t(.78); g = curve(x, (0, 0), (.6, 1), (.7, .8), (.78, 0)) ** 2
    drone = sum(np.sin(2 * np.pi * f * x * (1 + .10 * x)) for f in (55, 55.6, 82.4, 110.7)) * .28
    air = svf(noise(.78), curve(x, (0, 300), (.7, 3600), (.78, 4200)), 3.0) * 1.1
    back = ring(x, 930, STEEL, .3)[::-1] * .35  # 倒放的金属声，像刀在往一处收
    return room((drone + air + back) * g, .3, .2)
def clash():
    x = t(1.9); hit = svf(noise(1.9), curve(x, (0, 9000), (.08, 2400), (.5, 500)), .7, 'lp') * env(x, .001, .07) * 1.6
    sub = sweep(curve(x, (0, 125), (.09, 62), (.5, 36), (1.9, 32))) * env(x, .003, .30) * 1.3
    steel = (ring(x, 1240, STEEL, .55) + ring(x, 1317, STEEL, .62, .012)) * .22
    fall = svf(noise(1.9), curve(x, (0, 5200), (1.9, 1900)), 1.2) * curve(x, (0, 0), (.12, .32), (.5, .16), (1.9, 0)) * (1 + .4 * np.sin(2 * np.pi * 6 * x))
    return room(hit + sub + steel + fall, .7, .25)

def chord(x, fs): return sum(np.sin(2 * np.pi * f * x + i * 1.3) / (1 + i * .35) for i, f in enumerate(fs))
def thump(x, at, hi, lo, d, a=.010):
    """低沉的一下，起音放软，不带“哒”"""
    u = np.maximum(0, x - at); return sweep(lo + (hi - lo) * np.exp(-u / .03)) * env(u, a, d) * (x >= at)
def stab():
    x = t(.34); air = svf(noise(.34), curve(x, (0, 600), (.05, 3000), (.16, 1100), (.34, 600)), 1.8) * curve(x, (0, 0), (.035, 1), (.10, .42), (.34, 0))
    return room(air * 1.4 + thump(x, .022, 150, 54, .055) * .95 + ring(x, 1460, STEEL, .07, .03) * .05, .18, .16)
def rise():
    x = t(1.25); y = sum(thump(x, .10 + i * .085, 120 - i * 5, 50, .06) * (.55 + .08 * i) for i in range(6))
    air = svf(noise(1.25), curve(x, (0, 180), (.6, 900), (1.25, 260)), 1.1, 'lp') * curve(x, (0, 0), (.45, 1), (1.25, 0))
    drone = chord(x * (1 + .03 * x), (55, 82.4, 110.7)) * curve(x, (0, 0), (.5, .3), (1.25, 0))
    return room(y + air * 1.1 + drone, .5, .25)
def tide():
    x = t(1.9); swell = curve(x, (0, 0), (.42, 1), (.95, .62), (1.9, 0)) ** 1.4
    wash = svf(noise(1.9), curve(x, (0, 240), (.42, 1500), (1.0, 700), (1.9, 260)), .75) * swell * (1 + .22 * np.sin(2 * np.pi * 2.3 * x))
    sub = sweep(curve(x, (0, 62), (.42, 44), (1.9, 36))) * swell * .8
    return room(wash * 1.5 + sub + chord(x, (220, 261.6, 329.6, 440)) * curve(x, (0, 0), (.7, .11), (1.9, 0)), .7, .3)
def debt():
    x = t(1.1); y = thump(x, 0, 135, 42, .15) + thump(x, .20, 120, 38, .24) * .9
    air = svf(noise(1.1), curve(x, (0, 260), (.12, 1500), (1.1, 300)), 1.0) * curve(x, (0, 0), (.10, .8), (.4, .25), (1.1, 0))
    return room(y * 1.3 + air + chord(x, (110, 130.8, 164.8)) * env(x, .05, .3) * .16, .5, .25)
def soul():
    x = t(.95); breath = svf(noise(.95), curve(x, (0, 1500), (.25, 700), (.95, 1700)), 1.3) * curve(x, (0, 0), (.05, .8), (.2, .3), (.95, 0))
    glow = (chord(x, (523.25, 659.25, 987.8)) + chord(x * 1.004, (523.25, 659.25, 987.8))) * curve(x, (0, 0), (.22, 1), (.95, 0)) ** 1.5 * .16
    return room(breath * .9 + glow, .6, .4)
def bloom():
    x = t(.62); puff = svf(noise(.62), curve(x, (0, 420), (.07, 1900), (.62, 700)), 1.0) * curve(x, (0, 0), (.02, .16), (.075, 1), (.2, .3), (.62, 0))
    glow = chord(x, (659.25, 830.6, 1318.5)) * curve(x, (0, 0), (.07, 1), (.62, 0)) ** 2 * .12
    return room(puff * .8 + thump(x, .01, 110, 60, .06, .04) * .6 + glow, .4, .3)
def flicker(d, rate, depth):
    """火苗不规则的抖动。用随机起伏，不用正弦：规则的抖动听起来就是嗡嗡声"""
    n = int(d * rate) + 3; return 1 + depth * np.interp(t(d) * rate, np.arange(n), rng.uniform(-1, 1, n))
def crackle(d, n, a, b):
    """零星的噼啪"""
    y = np.zeros(int(SR * d))
    for at in rng.uniform(a, b, n): i = int(at * SR); m = int(SR * rng.uniform(.002, .005)); y[i:i + m] += (rng.uniform(-1, 1, m) * np.hanning(m) * rng.uniform(.3, 1))[:len(y) - i]
    return svf(y, 2400., .8)
# 心烛的声音只有气流和火：不垫和弦、不垫低音，也没有金属声。嗡嗡声只属于镰刀
def snuff():
    """吹熄一支烛：一口气，火苗扑地一晃"""
    d = .62; x = t(d); breath = svf(noise(d), curve(x, (0, 700), (.09, 1900), (.3, 1000), (d, 600)), .6) * curve(x, (0, 0), (.03, .2), (.10, 1), (.2, .45), (d, 0))
    flame = svf(noise(d), curve(x, (0, 300), (.16, 800), (d, 350)), .6) * curve(x, (0, 0), (.09, 0), (.17, 1), (.3, .4), (d, 0)) * flicker(d, 38, .5)
    return room(svf(breath * 1.1 + flame * 1.5, 160., .6, 'hp'), .25, .15)
def body(d, lo, hi, e):
    """低沉的火声底子。用窄低频噪声而不是正弦，有分量但没有音高"""
    return svf(svf(noise(d), hi, .6, 'lp'), lo, .6, 'hp') * e
def blaze():
    """惜别的最后一击，要和吹熄一支烛明显不同：先轰地一沉，两团火合拢后再猛地窜高一截，然后带着几声噼啪散掉"""
    d = 2.6; x = t(d)
    first = curve(x, (0, 0), (.02, .25), (.06, 1), (.2, .35), (.5, 0), (d, 0)); second = curve(x, (0, 0), (.16, 0), (.22, .35), (.32, 1), (.5, .5), (.8, .14), (1.1, 0), (d, 0))
    boom = body(d, 45., 190., first + second * .7) * 9
    roar = svf(noise(d), curve(x, (0, 350), (.06, 700), (.16, 420), (.32, 1100), (.9, 620), (d, 380)), .5, 'lp') * (first * .8 + second) * flicker(d, 22, .5) * 2.6
    air = svf(noise(d), curve(x, (0, 1500), (.32, 4200), (d, 1800)), .5) * second ** 1.2 * flicker(d, 40, .4) * .7
    # 先按原来的长度取噪声再截短，后面几个音效的随机数才不会跟着变
    return room((boom + roar + air + crackle(d, 15, .4, 1.15) * curve(x, (0, 0), (.4, 1), (.65, .8), (.8, .3), (.95, 0), (d, 0)) * 3.6)[:int(1.15 * SR)], .5, .16)

def stomp():
    """六足一起砸在地上：沉的一声，带一点尘土"""
    d = .85; x = t(d); hit = body(d, 40., 260., env(x, .014, .11)) * 9 + thump(x, .004, 120, 44, .10, .016) * 1.2
    dust = svf(noise(d), curve(x, (0, 1500), (.1, 900), (d, 400)), .6) * curve(x, (0, 0), (.02, .7), (.12, .5), (d, 0)) * .8
    return room(hit + dust + ring(x, 720, STEEL, .10, .012) * .10, .3, .18)
def glint():
    """镰刃停在喉前：钢音慢慢亮起来，镰刀才有的余韵"""
    d = 1.1; x = t(d); air = svf(noise(d), curve(x, (0, 2500), (.12, 5200), (d, 3000)), 1.2) * curve(x, (0, 0), (.02, .5), (.10, .3), (.3, 0), (d, 0))
    steel = (ring(x, 1560, STEEL, .30) + ring(x, 1571, STEEL, .34)) * np.minimum(1, x / .035) * .30
    return room(air * .7 + steel, .5, .28)
def surge():
    """一道血浪推过去。只有浪涌的气声，没有水声"""
    d = .8; x = t(d); e = curve(x, (0, 0), (.05, .15), (.19, 1), (.32, .6), (d, 0))
    return room(svf(noise(d), curve(x, (0, 260), (.19, 1300), (d, 320)), .55, 'lp') * e * 2.2 + body(d, 45., 200., e) * 4 + svf(noise(d), 3200., .6) * e ** 2 * .35, .35, .2)
def letter():
    """信封弹开，信纸散落：轻而脆的纸声"""
    d = .6; x = t(d); y = svf(noise(d), curve(x, (0, 900), (.05, 2600), (d, 1200)), .6) * curve(x, (0, 0), (.03, .7), (.09, .35), (.2, 0), (d, 0))
    for at, v in [(.13, 1), (.20, .7), (.29, .55), (.40, .35)]: y += svf(noise(d), 4200., .7) * env(np.maximum(0, x - at), .012, .022) * (x > at) * v * .7
    return room(y + body(d, 60., 300., env(x, .015, .06)) * 3, .25, .2)
def door():
    """门被猛地推开：一股风，后面跟着沉沉的一下"""
    d = .7; x = t(d); gust = svf(noise(d), curve(x, (0, 300), (.08, 1100), (d, 350)), .6) * curve(x, (0, 0), (.05, .8), (.14, .5), (d, 0))
    return room(gust * 1.2 + thump(x, .05, 130, 58, .07, .018) * 1.1 + body(d, 60., 320., env(np.maximum(0, x - .05), .014, .07) * (x > .05)) * 6, .3, .2)

# 新音效只能往后加：插在中间会改变随机数，前面那几个就不是原来的声音了
for f, peak in [(slash, .7), (bleed, .6), (siphon_in, .7), (throw, .4), (burn, .7), (gather, .65), (clash, .9),
                (stab, .55), (rise, .7), (tide, .7), (debt, .75), (soul, .45), (bloom, .5), (snuff, .5), (blaze, .92),
                (stomp, .85), (glint, .5), (surge, .6), (letter, .5), (door, .6)]:
    x = f()  # bleed、soul 已经不用了，照样算一遍只为保持随机数的顺序，这样其余音效不会变
    if f not in (bleed, soul): save(f.__name__, x, peak)
