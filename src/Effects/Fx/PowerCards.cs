using Entelechia.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace EntelechiaFX;

/// <summary>能力牌的演出：背后张开一面圆盘，盘上是卡图里的那件东西。只在打出时放一次，之后每回合触发只有小动静。</summary>
internal static class PowerCards
{
    /// <summary>圆盘在她身后，原点在圆心。</summary>
    private static Act? Plate(Cast c, Color dark, Color light, Action<Act, Pen> draw, float life = 1.2f, params (float, Action<Act>)[] cues) =>
        c.Do(14, -204, life, (a, p) => { Props.Disc(p, 232 * a.Pop, dark.Lerp(Pal.Ink, .42f), light.Lerp(Pal.Ink, .34f), a.Age * .35f); if (a.Pop > .1f) p.M(Pal.Gold, 3, p.Arc(0, 0, 219 * a.Pop, 219 * a.Pop, 0, MathF.Tau, 64)); draw(a, p); }, true, cues);

    public static readonly Dictionary<Type, Action<Cast>> Start = new()
    {
        // 血镰回旋：三把镰在背后越转越快
        [typeof(WhirlingScythes)] = c => Plate(c, new("3a0c1c"), new("5a1428"), (a, p) =>
        {
            var turn = 9 * Ease.InOut(a.Age / 1.2f); for (var i = 0; i < 3; i++) Props.Scythe(p.At(0, 0, turn + MathF.Tau * i / 3, .92f * a.Late(.05f * i)).At(0, -232), .35f);
            p.O(Pal.Blood, 0, 0, 24 * a.Pop, 24 * a.Pop);
        }, 1.25f, (.08f, _ => Sound.Play("slash", .6f)), (.38f, _ => Sound.Play("slash", .7f)), (.62f, _ => Sound.Play("slash", .55f))),

        // 蜡烛匠人：架子上的蜡烛一支支点亮
        [typeof(CandleMaker)] = c => Plate(c, new("5a3520"), new("6e4228"), (a, p) =>
        {
            Color?[] wax = [null, new Color("f29bb0"), new Color("b9a6ee"), new Color("f6cf6a"), new Color("a8d8c8")]; var o = a.Open;
            for (var side = -1; side <= 1; side += 2)
            {
                p.F(new Color("8a4c2b"), side * 210 * o, -66, side * 92 * o, -66, side * 92 * o, -52, side * 210 * o, -52);
                for (var i = 0; i < 3; i++) Props.Candle(p.At(side * (112 + i * 40), -66, 0, a.Late(.08f + i * .06f) * 1.1f), a.Age * 11 + i, Ease.Back(a.U(.28f + i * .1f, .42f + i * .1f)), wax[(i + (side > 0 ? 3 : 0)) % 5]);
            }
            for (var i = 0; i < 3; i++) Props.Candle(p.At((i - 1) * 54, -158 - (i == 1 ? 14 : 0), 0, a.Late(.16f + i * .05f) * 1.25f), a.Age * 11 + i, Ease.Back(a.U(.5f + i * .06f, .64f + i * .06f)), wax[i]);
        }, 1.25f, (.3f, _ => Sound.Play("throw", .4f))),

        // 烛泪：蜡从上面淌下来
        [typeof(CandleWax)] = c => Plate(c, new("3f2150"), new("4d2a60"), (a, p) =>
        {
            float[] len = [70, 150, 96, 190, 120, 168, 84]; var o = a.Pop; if (o < .1f) return; var top = p.Arc(0, 0, 226 * o, 226 * o, MathF.PI + .42f, MathF.Tau - .42f, 40); var ink = p.K;
            for (var pass = 0; pass < 2; pass++) for (var i = 0; i < 7; i++) { var x = -168 + i * 56; var y0 = -MathF.Sqrt(Math.Max(0, 226 * 226 - x * x)); var h = len[i] * Ease.Out(a.U(.08f + i * .03f, .75f + i * .03f)) + 30; var w = 20 - i % 3 * 3; if (pass == 0) { p.O(new Color("f2a3b8"), x * o, (y0 + h) * o, w * o, w * 1.25f * o); p.F(new Color("f2a3b8"), (x - w * .72f) * o, (y0 + 8) * o, (x + w * .72f) * o, (y0 + 8) * o, (x + w * .8f) * o, (y0 + h) * o, (x - w * .8f) * o, (y0 + h) * o); } else { p.Q(new Color("f2a3b8"), x * o, (y0 + h) * o, w * o, w * 1.2f * o); p.M(Pal.Bone, 2.6f, (x - w * .4f) * o, (y0 + 34) * o, (x - w * .4f) * o, (y0 + h) * o); } }
            ink.Band(top, _ => 14 * o, _ => 30 * o, Pal.Ink, 3); ink.Band(top, _ => 14 * o, _ => 30 * o, new Color("f2a3b8")); ink.Band(top, _ => 12 * o, _ => -3 * o, Pal.Bone);
        }),

        // 长明：灯塔的光扫过全场
        [typeof(EverburningLight)] = c =>
        {
            c.Do(14, -330, 1.45f, (a, p) =>
            {
                var o = a.Open; var turn = -.5f + 3.4f * Ease.InOut(a.Age / 1.45f); for (var i = 0; i < 2; i++) { var d = turn + MathF.PI * i; Vector2 u = Stage.Dir(d - .12f) * 1900, v = Stage.Dir(d + .12f) * 1900; p.N(new Color("ffe6a0") with { A = .30f * o }, 0, 0, u.X, u.Y, v.X, v.Y); u = Stage.Dir(d - .05f) * 1900; v = Stage.Dir(d + .05f) * 1900; p.N(Pal.Cream with { A = .36f * o }, 0, 0, u.X, u.Y, v.X, v.Y); }
                Props.Disc(p, 128 * a.Pop, new("1c2f66"), new("2a4488"), -a.Age * .3f); p.Q(new Color("ffd98a") with { A = .5f }, 0, 0, 86 * o, 86 * o); var s = a.Pop;
                p.F(new Color("e2dcec"), -30 * s, 330 * s, -22 * s, 52 * s, 22 * s, 52 * s, 30 * s, 330 * s); p.F(Pal.Blood, -27 * s, 210 * s, -24.5f * s, 130 * s, 24.5f * s, 130 * s, 27 * s, 210 * s); p.F(new Color("37303f"), -42 * s, 52 * s, -42 * s, 38 * s, 42 * s, 38 * s, 42 * s, 52 * s); p.F(Pal.Gold, -27 * s, 38 * s, -27 * s, -30 * s, 27 * s, -30 * s, 27 * s, 38 * s); p.F(Pal.Blood, -40 * s, -30 * s, 0, -78 * s, 40 * s, -30 * s); p.Flame(0, 36 * s, 62 * s, 16 * s, a.Age * 12);
            }, true, (.1f, _ => Sound.Play("burn", .5f)));
        },

        // 坎德勒小姐：头上顶着三支蜡烛
        [typeof(MissCandler)] = c =>
        {
            Plate(c, new("c97a1c"), new("dd9030"), (a, p) => { for (var i = 0; i < 2; i++) { var x = i == 0 ? -186 : 186; var b = a.Late(.2f + i * .06f); p.Rose(x, 84, 40 * b, i, a.Age * .5f); p.Rose(x * .92f, 146, 28 * b, i + 1, 1); } });
            c.Do(28, -318, 1.2f, (a, p) => { var q = p.At(0, -60 * (1 - Ease.Out(a.Age / .18f)), .03f * MathF.Sin(a.Age * 9), a.Pop); q.O(Pal.Bone, 0, 0, 66, 12); for (var i = 0; i < 3; i++) Props.Candle(q.At((i - 1) * 38, i == 1 ? -6 : -3, (i - 1) * .05f, i == 1 ? 1.22f : 1), a.Age * 11 + i * 2, Ease.Back(a.U(.2f + i * .08f, .36f + i * .08f))); });
        },

        // 习惯告别：落日沉下去，城的影子留着
        [typeof(UsedToGoodbyes)] = c => Plate(c, new("e08a5a"), new("e69a68"), (a, p) =>
        {
            var o = a.Pop; if (o < .1f) return; p.O(Pal.Cream, 0, (-90 + 120 * Ease.InOut(a.U(.1f, 1.1f))) * o, 88 * o, 88 * o); float[] sky = [70, 104, 84, 150, 92, 118, 76, 138, 96, 64];
            for (var i = 0; i < 10; i++) { var x = -205 + i * 41; var edge = MathF.Sqrt(Math.Max(0, 228 * 228 - (x + 20.5f) * (x + 20.5f))); var top = 96 - sky[i]; p.N(new Color("4a2a5c"), x * o, Math.Min(edge, 200) * o, x * o, top * o, (x + 20.5f) * o, (top - (i % 3 == 0 ? 34 : 0)) * o, (x + 41.5f) * o, top * o, (x + 41.5f) * o, Math.Min(edge, 200) * o); }
        }, 1.2f, (.35f, a => a.Burst(-40, -60, 14, 460, 18, 1.5f, 0, 1.2f))),

        // 血的记忆：一滴很大的血，里面映着暖光
        [typeof(BloodMemory)] = c => c.Do(14, -190, 1.2f, (a, p) =>
        {
            var s = a.Pop * (1 + .03f * MathF.Sin(a.Age * 8)); if (s < .05f) return; Props.Blob(p.At(0, 30, 0, s), 168, Pal.Deep); p.Q(new Color("f2c27a"), 4 * s, 52 * s, 118 * s, 122 * s); p.Q(new Color("f9dca6"), -8 * s, 40 * s, 92 * s, 96 * s);
            for (var i = 0; i < 6; i++) { var t = a.Age * 1.7f + i * 1.05f; Props.Blob(p.At(MathF.Cos(t) * 216, -10 + MathF.Sin(t) * 190, 0, a.Late(.12f + i * .04f)), 12); } var g = MathF.Sin(MathF.PI * a.U(.3f, .9f)); p.Star(-170, -170, 34 * g, Pal.Bone, a.Age); p.Star(188, -140, 24 * g, Pal.Gold, -a.Age);
        }, true),

        // 玫瑰色故事：玫瑰色的圆眼镜，镜片里是心
        [typeof(RoseColoredTales)] = c =>
        {
            Plate(c, new("f3a7bb"), new("f8bccb"), (a, p) => { for (var i = 0; i < 5; i++) { var t = -2.75f + i * .62f; p.Rose(MathF.Cos(t) * 196, MathF.Sin(t) * 196, 32 * a.Late(.1f + i * .05f), i, a.Age * .6f + i); } });
            c.Do(26, -372, 1.15f, (a, p) => { var q = p.At(0, -70 * (1 - Ease.Out(a.Age / .2f)), .05f * MathF.Sin(a.Age * 7), 1.05f * a.Pop); q.L(Pal.Gold, 3.4f, -20, -4, 0, -12, 20, -4); foreach (var x in (float[])[-56, 56]) { q.O(Pal.Gold, x, 0, 45, 45); q.Q(Pal.Pink, x, 0, 37, 37); Props.Heart(q.At(x, 3, 0, .42f * (1 + .15f * MathF.Sin(a.Age * 11))), 1, 0, Pal.Blood); q.M(Colors.White, 3, q.Arc(x, 0, 29, 29, 3.4f, 4.2f, 8)); } });
        },

        // 机械足：齿轮咬合，机械足从裙下探出来又收回去
        [typeof(MechanicalLegs)] = c =>
        {
            Plate(c, new("7c4a12"), new("9a6018"), (a, p) => { var o = a.Pop; Props.Gear(p.At(-126, -96, 0, o), 66, a.Age * 2.6f, new Color("8b8496")); Props.Gear(p.At(-14, -168, 0, o), 48, -a.Age * 3.5f + .2f, new Color("a39cae")); Props.Gear(p.At(142, -84, 0, o), 78, a.Age * 2.2f, new Color("8b8496")); }, 1.15f);
            Aura.Ensure(c.Owner)?.Brace(.95f); Sound.Play("rise", .55f);
        },

        // 步步生花：花从她脚边一步一朵开到敌人面前
        [typeof(AGoodStory)] = c =>
        {
            var foes = c.Card.CombatState?.HittableEnemies.Select(Stage.Of).OfType<MegaCrit.Sts2.Core.Nodes.Combat.NCreature>().ToList() ?? []; var far = foes.Count == 0 ? 640 : Math.Max(260, foes.Min(n => Stage.Feet(n).X - Stage.Size(n).X / 2) - c.Feet.X - 40); const int n = 8;
            c.Do(0, -6, 1.3f, (a, p) => { for (var i = 0; i < n; i++) { var s = a.Late(.05f + i * .065f); if (s < .03f) continue; var x = 78 + (far - 78) * i / (n - 1f); var y = i % 2 == 0 ? -14 : -30; p.L(Props.LeafDark, 2.4f, x, y, x - 3, y + 26); p.Rose(x, y, (26 + i % 3 * 5) * s, i, .4f * i + 2 * Ease.Out(a.U(.05f + i * .065f, .4f + i * .065f))); } }, true, (.12f, _ => Sound.Play("bloom", .5f)), (.55f, a => a.Burst(far, -20, 6, 360, 15, 1)));
        },

        // 越舞越深：影子跟着她转，音符飞起来
        [typeof(DeeperTheDance)] = c =>
        {
            Plate(c, new("2c1240"), new("3d1a55"), (a, p) => { for (var i = 0; i < 2; i++) { var s = a.Late(.06f + i * .1f); if (s < .03f) continue; var side = i == 0 ? -1 : 1; Props.Shade(p.At(side * (128 + 16 * MathF.Sin(a.Age * 6)), 150, side * (.1f + .12f * MathF.Sin(a.Age * 6)), .74f * s), i == 0 ? new Color("b8447e") : new Color("7a3a96"), 0); } });
            c.Do(8, -84, 1.15f, (a, p) => { Skills.Swirl(a, p, 180, 38, 12, 11); Notes(a, p, -250); });
        },

        // 回忆不是假的：三张相片贴上来
        [typeof(MemoriesAreReal)] = c => Plate(c, new("a9784c"), new("b98858"), (a, p) =>
        {
            (float X, float Y, float R)[] at = [(-132, -128, -.16f), (136, -122, .15f), (4, -190, -.03f)];
            for (var i = 0; i < 3; i++) { var u = a.U(.08f + i * .12f, .2f + i * .12f); if (u <= 0) continue; Props.Photo(p.At(at[i].X, at[i].Y, at[i].R + .4f * (1 - u), (1.36f + .7f * (1 - Ease.In(u))) * (1 - a.Close), false, u), i == 2 ? 1 : i == 1 ? 2 : 0); }
        }, 1.3f, (.1f, _ => Sound.Play("letter", .45f))),

        // 不否认告别：雨里的一朵玫瑰
        [typeof(GoodbyesMatter)] = c => Plate(c, new("41546e"), new("4c617e"), (a, p) =>
        {
            for (var i = 0; i < 16; i++) { var x = -190 + i * 25.5f; var h = MathF.Sqrt(Math.Max(0, 215 * 215 - x * x)); var y = -h + Mathf.PosMod(a.Age * 560 + i * 97, Math.Max(20, 2 * h - 36)); p.M(new Color("bcd4f0") with { A = .85f * a.Open }, 2, x, y, x, y + 32); }
            foreach (var x in (float[])[-138, 138]) { var s = a.Late(.12f); p.L(Props.LeafDark, 4 * Math.Max(.1f, s), x, 150 - 60 * s, x * 1.03f, 176); p.Rose(x, 74, 52 * s, x < 0 ? 0 : 2, 1.6f * Ease.Out(a.Age / .6f)); }
        }),

        // 卓越规划：蓝图铺开，一条路线画到敌人那里，打上叉
        [typeof(FinePlanning)] = c =>
        {
            Plate(c, new("1d4680"), new("1d4680"), (a, p) => { var o = a.Pop; if (o < .1f) return; for (var i = -4; i <= 4; i++) { var h = MathF.Sqrt(226 * 226 - i * i * 48 * 48); var e = Ease.Out(a.U(.05f, .3f)); p.M(new Color("4f83c4"), 1.5f, i * 48 * o, -h * o * e, i * 48 * o, h * o * e); p.M(new Color("4f83c4"), 1.5f, -h * o * e, i * 48 * o, h * o * e, i * 48 * o); } });
            var foe = c.Card.CombatState?.HittableEnemies.Select(Stage.Of).FirstOrDefault(n => n != null); var to = foe == null ? new Vector2(620, -160) : Stage.Chest(foe) - c.Feet;
            c.Do(0, 0, 1.25f, (a, p) =>
            {
                var line = p.Bend(120, -30, to.X * .45f, 60 - 420, to.X, to.Y, 44); var u = a.U(.15f, .6f) * 44; for (var i = 0; i < 44; i += 3) if (i + 1.8f < u && 1 - a.Close > .1f) { var q = line.GetRange(i, 3); p.K.Band(q, _ => 4 * (1 - a.Close), Pal.Ink, 2); p.K.Band(q, _ => 4 * (1 - a.Close), Pal.Bone); }
                p.M(Pal.Bone, 4 * (1 - a.Close), p.Arc(120, -30, 13, 13, 0, MathF.Tau, 20)); var s = Ease.Back(a.U(.6f, .7f)) * (1 - a.Close); if (s > .05f) { p.L(Pal.Rose, 7 * s, to.X - 34 * s, to.Y - 34 * s, to.X + 34 * s, to.Y + 34 * s); p.L(Pal.Rose, 7 * s, to.X + 34 * s, to.Y - 34 * s, to.X - 34 * s, to.Y + 34 * s); }
            });
        },

        // 玫瑰盛放的山谷：一整片山谷在身后开满
        [typeof(ValleyOfRoses)] = c =>
        {
            Stage.Play(new Valley { Feet = c.Feet }, back: true, under: true); Sound.Play("bloom", .9f);
        },

        // 血镰附身：一把幽灵般的镰刀立到队友身后
        [typeof(HauntingScythe)] = c => { if (Stage.Of(c.Target) is { } n) Haunt(Stage.Feet(n)); },
    };

    public static void Haunt(Vector2 feet, float life = 1.1f) => Stage.Play(new Act
    {
        At = feet + new Vector2(20, 0), Life = life, Draw = (a, p) => { var s = a.Open; p.Q(Pal.SoulDeep with { A = .4f * s }, 0, -170, 210, 220); Props.Scythe(p.At(0, -10 - 12 * MathF.Sin(a.Age * 4), .22f + .05f * MathF.Sin(a.Age * 3), 1.12f * s, false, .92f).At(40, -330), 0, true); },
        Cues = [(.05f, _ => Sound.Play("glint", .45f))],
    }, back: true);

    public static void Notes(Act a, Pen p, float y)
    {
        for (var i = 0; i < 4; i++) { var s = a.Late(.1f + i * .09f); if (s < .03f) continue; var up = Ease.Out(a.U(.1f + i * .09f, 1.1f)); Props.Note(p.At((i % 2 == 0 ? -1 : 1) * (150 + i * 14), y + 90 - 130 * up, .18f * MathF.Sin(a.Age * 8 + i), 1.05f * s), i % 2 == 0); }
    }
}

/// <summary>玫瑰盛放的山谷：身后太阳升起，两道山坡，玫瑰从近到远一路开过去，花瓣漫天。</summary>
internal sealed class Valley : Fx
{
    public required Vector2 Feet;
    private Vector2 _at;
    private readonly List<Vector2> _line = [];
    private readonly Petals _petals = new() { Light = (Pal.Rose, Pal.Pink, Pal.Bone), PaleEvery = 2 };
    private (float X, float Y, float R, int Tint, float T)[] _r = [];
    private int _puffs;
    private const float End = 1.75f;

    public override void Start()
    {
        _at = L(Feet); var l = new List<(float, float, float, int, float)>();
        for (var row = 0; row < 3; row++) for (var x = -520; x <= 1500; x += 96) { var px = x + row * 43 + Stage.R(-14, 14); l.Add((px, -52 + row * 42 + Stage.R(-6, 6), 25 + row * 7 + Stage.R(-3, 3), Stage.Rng.Next(6) is var t && t < 3 ? 0 : t < 5 ? 1 : 2, .16f + Math.Abs(px) / 2300 + row * .05f)); }
        _r = l.ToArray();
    }
    public override void Step(float dt) { if (_puffs < 9 && Age > .4f + _puffs * .07f) { _petals.Burst(_at + new Vector2(-420 + _puffs * 230, -90), 90, 5, 620, 19, 1.7f, -MathF.PI / 2, .8f); _puffs++; } _petals.Step(dt); if (Age > End && !_petals.Any) Done = true; }

    protected override void Paint(Ink k)
    {
        if (Age < End)
        {
            var up = Ease.Out(Age / .4f); var fade = 1 - Ease.InOut(Ease.Span(Age, End - .45f, End)); var drop = 260 * (1 - fade);
            ReadOnlySpan<Vector2> sky = [_at + new Vector2(-4000, -3000), _at + new Vector2(4000, -3000), _at + new Vector2(4000, 3000), _at + new Vector2(-4000, 3000)]; k.Fill(sky, new Color("f0926a") with { A = .62f * Ease.Out(Age / .25f) * fade });
            var sun = _at + new Vector2(400, -170 - 190 * up); k.Oval(sun, 118, 118, Pal.Ink with { A = fade }, 4); k.Oval(sun, 118, 118, Pal.Cream with { A = fade });
            for (var i = 0; i < 2; i++)
            {
                var y = (i == 0 ? -170 : -84) * up + drop + 150 * (1 - up); _line.Clear(); for (var x = -1500; x <= 2400; x += 60) _line.Add(_at + new Vector2(x, y - (i == 0 ? 62 * MathF.Sin(x * .0041f + 1) : 26 * MathF.Sin(x * .0052f + 3))));
                k.Band(_line, _ => 0, _ => 1200, Pal.Ink with { A = fade }, 4); k.Band(_line, _ => 0, _ => 1200, (i == 0 ? new Color("5a4070") : new Color("35583a")) with { A = fade });
            }
            foreach (var (x, y, r, tint, t) in _r) { var s = Ease.Back((Age - t) / .22f) * (1 - Ease.In(Ease.Span(Age, End - .4f + t * .12f, End - .1f))); if (s > .04f) k.Rose(_at + new Vector2(x, y + drop * .3f), r * s, x + 1.5f * Ease.Out((Age - t) / .4f), Pal.Roses[tint], 2.6f); }
        }
        _petals.Paint(k);
    }
}
