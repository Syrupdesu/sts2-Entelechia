using Entelechia.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace EntelechiaFX;

/// <summary>一次出牌：谁打的、打谁，和她身上几个位置（屏幕坐标）。</summary>
internal readonly struct Cast(CardModel card, Creature? target, NCreature me)
{
    public readonly CardModel Card = card;
    public readonly Creature? Target = target;
    public readonly NCreature Me = me;
    public Player Owner => Card.Owner;
    public Vector2 Feet => Stage.Feet(Me);
    public Vector2 Chest => Stage.Chest(Me);
    public static Cast? Of(CardModel card, Creature? target) => Stage.Of(card.Owner.Creature) is { } n ? new Cast(card, target, n) : null;

    /// <summary>以她脚底为原点摆一件道具。往右、往下为正，她大约 320 高。</summary>
    public Act? Do(float x, float y, float life, Action<Act, Pen> draw, bool back = false, params (float, Action<Act>)[] cues) =>
        Stage.Play(new Act { At = Feet + new Vector2(x, y), Life = life, Draw = draw, Cues = cues }, back: back);
    public void Energy(int n, float delay, float x = 0, float y = -150) => ToEnergy.From_(Owner, Feet + new Vector2(x, y), n, delay);
}

/// <summary>技能牌的演出。都照卡图来，不占用额外时间，也不配音：格挡、抽牌、能量，游戏自己有声音。</summary>
internal static class Skills
{
    private static readonly Color Dim = new("2a1020");

    /// <summary>开始结算时。</summary>
    public static readonly Dictionary<Type, Action<Cast>> Start = new()
    {
        // 防御：镰杆横在身前，两头溅出火星
        [typeof(DefendEntelechia)] = c => c.Do(24, -170, .46f, (a, p) =>
        {
            var q = p.At(0, 0, -.30f - 1.1f * (1 - Ease.Out(a.Age / .1f)), a.Open); q.L(new Color("4a4256"), 9, -190, 0, 190, 0); q.M(new Color("a99fb8"), 2.4f, -186, -4, 186, -4);
            foreach (var x in (float[])[-120, 40, 130]) q.F(new Color("6a5f7a"), x - 11, -11, x + 11, -11, x + 11, 11, x - 11, 11);
            var s = Ease.Back(a.U(.06f, .16f)) * (1 - a.U(.24f, .4f)); q.Star(176, -8, 54 * s, Pal.Gold, a.Age * 3); q.Star(176, -8, 24 * s, Pal.Cream, a.Age * 3 + .4f); q.Star(-150, -14, 34 * s, Pal.Bone, -a.Age * 3);
        }),

        // 以血为引：一滴血落地，漾开一圈，再化成能量
        [typeof(BloodPrimer)] = c =>
        {
            c.Do(96, -16, .62f, (a, p) =>
            {
                var fall = a.U(0, .17f); if (fall < 1) { Props.Blob(p.At(0, -190 * (1 - Ease.In(fall)) - 14), 21); return; }
                var u = a.U(.17f, .6f); p.O(Pal.Deep, 0, 0, 62 * Ease.Out(u * 2.4f) * (1 - Ease.In(u)), 14 * Ease.Out(u * 2.4f) * (1 - Ease.In(u))); p.M(Pal.Rose, 4 * (1 - u), p.Arc(0, 0, 30 + 96 * Ease.Out(u), 7 + 20 * Ease.Out(u), 0, MathF.Tau, 40));
                p.Star(34, -46, 30 * MathF.Sin(MathF.PI * Ease.Clamp(u * 1.6f)), Pal.Bone, u);
            }, false, (.17f, a => a.Spray(0, -4, 7, 360, 6)));
            c.Energy(1, .2f, 96, -20);
        },

        // 血的馈赠：礼盒弹开，血珠跳出来
        [typeof(BloodGift)] = c =>
        {
            var n = c.Card.DynamicVars.Energy.IntValue;
            c.Do(104, -4, .78f, (a, p) => { var q = p.At(0, 0, 0, a.Pop); Props.Blob(p.At(0, -72 - 96 * Ease.Out(a.U(.2f, .42f)), 0, a.U(.2f, .26f) * (1 - a.U(.4f, .5f))), 21); Props.Gift(q, Ease.Out(a.U(.18f, .4f))); p.Star(-48, -96, 26 * MathF.Sin(MathF.PI * a.U(.2f, .5f)), Pal.Gold); p.Star(52, -120, 20 * MathF.Sin(MathF.PI * a.U(.26f, .56f)), Pal.Bone); },
                false, (.2f, a => { a.Spray(0, -66, 6, 420, 7); a.Burst(0, -66, 4, 380, 13, .9f); }));
            c.Energy(n + 1, .4f, 104, -170);
        },

        // 圆满实现：背后一朵大花一层层绽开
        [typeof(BloodlessDeath)] = c =>
        {
            c.Do(16, -196, 1.05f, (a, p) =>
            {
                for (var ring = 0; ring < 3; ring++)
                {
                    var s = Ease.Back((a.Age - ring * .07f) / .26f) * (1 - a.Close); var n = 8 - ring; if (s < .03f) continue;
                    for (var i = 0; i < n; i++)
                    {
                        var q = p.At(0, 0, MathF.Tau * i / n + ring * .4f + .25f * Ease.Out(a.Age / .6f), s * (1.28f - ring * .32f));
                        q.F(ring == 2 ? Pal.Rose : ring == 1 ? Pal.Blood : Pal.Deep, 0, 0, 62, -46, 128, -42, 176, 0, 128, 42, 62, 46); q.N((ring == 2 ? Pal.Rose : ring == 1 ? Pal.Blood : Pal.Deep).Darkened(.22f), 10, 4, 170, 2, 126, 38, 62, 42);
                    }
                }
                var t = Ease.Back(a.U(.25f, .4f)) * (1 - a.Close); p.Star(-196, -150, 40 * t, Pal.Bone, a.Age); p.Star(206, -128, 30 * t, Pal.Gold, -a.Age); p.Star(188, 120, 24 * t, Pal.Bone, a.Age);
            }, true, (.3f, a => a.Burst(0, 0, 16, 760, 20, 1.4f, 0, MathF.PI)));
            c.Energy(c.Card.DynamicVars.Energy.IntValue + 1, .3f); Sound.Play("bloom", .7f);
        },

        // 收镰：镰刀转过一圈，停在身后，背后一轮落日
        [typeof(LowerTheScythe)] = c =>
        {
            c.Do(4, -196, .86f, (a, p) =>
            {
                var o = a.Open; p.O(new Color("f2b27a"), 0, 0, 168 * o, 168 * o); p.Q(Pal.Moon, -8, -8, 148 * o, 148 * o);
                var turn = -.34f - 5.4f * (1 - Ease.Out(a.Age / .36f)); var q = p.At(0, 0, turn, (.86f + .1f * o) * (1 - a.Close)).At(0, -176); Props.Scythe(q);
                var s = Ease.Back(a.U(.36f, .46f)) * (1 - a.U(.56f, .74f)); q.Star(-128, -26, 62 * s, Pal.Cream, a.Age * 2);
            }, true, (.05f, _ => Sound.Play("slash", .4f)), (.36f, _ => Sound.Play("glint", .5f)), (.36f, a => a.Burst(-40, -120, 4, 300, 14, 1)));
        },

        // 点烛：一根火柴划过去
        [typeof(LightCandles)] = c => c.Do(0, -100, .6f, (a, p) =>
        {
            var u = Ease.InOut(a.U(.02f, .42f)); var x = 236 - 470 * u; var y = -26 - 76 * MathF.Sin(u * MathF.PI); var s = a.Pop;
            for (var i = 1; i < 9; i++) { var v = u - i * .035f; if (v > 0) p.Q(i % 2 == 0 ? Pal.Gold : Pal.Flame, 236 - 470 * v, -40 - 76 * MathF.Sin(v * MathF.PI) - i * 2, 6.5f - i * .6f, 6.5f - i * .6f); }
            var q = p.At(x, y, 0, s); q.L(new Color("d9a768"), 3, 6, 4, 62, 26); q.O(Pal.Deep, 4, 3, 6, 6); q.Flame(2, 4, 46, 13, a.Age * 22);
        }, false, (.03f, _ => Sound.Play("throw", .35f))),

        // 烛影：她的影子被烛火投到身后，比人大得多
        [typeof(CandleShadow)] = c => c.Do(30, -6, .95f, (a, p) =>
        {
            var o = a.Open; var f = 1 + .025f * MathF.Sin(a.Age * 31) + .02f * MathF.Sin(a.Age * 19); p.Q(new Color("c96a1e") with { A = .85f }, 10, -230, 306 * o * f, 296 * o * f); p.Q(new Color("f0a23c") with { A = .9f }, 10, -224, 236 * o * f, 228 * o * f);
            Props.Shade(p.At(34, 8, .02f * MathF.Sin(a.Age * 9), (.75f + .9f * Ease.Out(a.Age / .34f)) * (1 - a.Close) * f), new Color("120810"), Ease.Back(a.U(.3f, .42f)));
        }, true),

        // 血幕：两片血色的幕布在身前合上，再拉开
        [typeof(BloodVeil)] = c => { Stage.Play(new Curtain { At = c.Feet + new Vector2(8, -2) }); },

        // 每一滴血：三滴血浮起来说话
        [typeof(EveryDropSpeaks)] = c => c.Do(196, -262, .95f, (a, p) =>
        {
            for (var i = 0; i < 3; i++)
            {
                var s = a.Late(.05f + i * .07f); if (s < .03f) continue; var x = (i - 1) * 88; var y = (i == 1 ? 46 : -12 * i) + MathF.Sin(a.Age * 6 + i * 2) * 5; Props.Blob(p.At(x, y, .1f * MathF.Sin(a.Age * 9 + i), s), 25);
                var b = a.Late(.2f + i * .08f); if (b > .03f) Props.Bubble(p.At(x + 22, y - 44, 0, b * .82f));
            }
        }),

        // 提裙致意：一束光打下来，花瓣绕着裙摆转一圈
        [typeof(Curtsy)] = c =>
        {
            c.Do(8, 0, .8f, (a, p) => { var o = a.Open; p.N(new Color("ff8fb4") with { A = .30f * o }, -42, -700, 42, -700, 190 * o, 0, -190 * o, 0); p.O(new Color("b84a78"), 0, -4, 186 * o, 24 * o); p.Q(new Color("e07aa0"), 0, -6, 160 * o, 18 * o); }, true);
            c.Do(8, -84, .8f, (a, p) => Swirl(a, p, 150, 34, 11, 7f));
        },

        // 假耳朵：戴上猫耳，敌人头顶冒出问号似的星星
        [typeof(FalseEars)] = c =>
        {
            c.Do(30, -304, 1f, (a, p) => { Props.Ears(p.At(0, 0, -.05f, 1.15f * a.Pop), .22f * MathF.Sin(a.Age * 22) * (1 - a.U(.35f, .75f))); p.Star(116, -40, 26 * MathF.Sin(MathF.PI * a.U(.15f, .5f)), Pal.Gold); p.Star(-108, -58, 20 * MathF.Sin(MathF.PI * a.U(.22f, .58f)), Pal.Bone); });
            if (Stage.Of(c.Target) is { } n) Stage.Play(new Act { At = Stage.Chest(n) - new Vector2(0, Stage.Size(n).Y / 2 + 26), Life = .95f, Draw = (a, p) => { for (var i = 0; i < 3; i++) { var t = a.Age * 5.5f + MathF.Tau * i / 3; p.Star(MathF.Cos(t) * 62, MathF.Sin(t) * 16, (16 + 4 * MathF.Sin(t)) * a.Late(.2f), i == 0 ? Pal.Pink : Pal.Gold, t); } } });
        },

        // 引血成刃：血顺着刃口从根漫到尖
        [typeof(WhetWithBlood)] = c => c.Do(178, -236, .92f, (a, p) =>
        {
            var q = p.At(0, 0, .5f + .8f * (1 - Ease.Out(a.Age / .16f)), 1.02f * a.Open); Props.Scythe(q, Ease.InOut(a.U(.18f, .52f))); var s = Ease.Back(a.U(.52f, .62f)) * (1 - a.U(.68f, .84f)); q.Star(-206, 48, 58 * s, Pal.Cream, a.Age * 2);
        }, false, (.5f, a => { a.Spray(-150, 60, 6, 300, 7, 236); Sound.Play("glint", .5f); })),

        // 整盒蜡烛：盒子落下，蜡烛一支支跳出来
        [typeof(BoxOfCandles)] = c => c.Do(118, -2, .85f, (a, p) =>
        {
            var q = p.At(0, 0, 0, a.Pop); Color?[] wax = [null, new Color("f29bb0"), new Color("f6cf6a"), new Color("b9a6ee"), null];
            for (var i = 0; i < 5; i++) { var up = Ease.Back(a.U(.12f + i * .045f, .32f + i * .045f)); Props.Candle(q.At((i - 2) * 27, -18 - 44 * up, (i - 2) * .1f, 1.05f), a.Age * 13 + i, Ease.Back(a.U(.4f + i * .04f, .55f + i * .04f)), wax[i]); }
            Props.Box(q);
        }),

        // 满室烛光：身后一排排烛火亮起来
        [typeof(RoomfulOfLight)] = c => c.Do(0, 0, 1.25f, (a, p) =>
        {
            for (var i = 0; i < 12; i++)
            {
                var side = i % 2 == 0 ? 1 : -1; var n = i / 2; var x = 20 + side * (150 + n * 62); var y = -6 - (n % 2) * 74 - (n % 3) * 34; var s = a.Late(.02f + n * .05f); if (s < .03f) continue;
                Props.Candle(p.At(x, y, 0, (1.55f - .1f * (n % 3)) * s), a.Age * 11 + i, Ease.Back(a.U(.12f + n * .06f, .3f + n * .06f)));
            }
        }, true, (0, a => { a.Halo(20, -170, 1500, new Color("f2902a") with { A = .55f }); a.Halo(20, -120, 900, new Color("ffb64a") with { A = .4f }); }), (.1f, _ => Sound.Play("burn", .45f))),

        // 续烛：风吹过来，绕开一支护住的烛
        [typeof(TendTheFlame)] = c => c.Do(122, -96, .85f, (a, p) =>
        {
            for (var i = 0; i < 4; i++)
            {
                // 从右边来的风，到光圈外分成上下两股
                var u = a.U(.02f + i * .04f, .6f + i * .04f); var up = i % 2 == 0 ? -1 : 1; var pts = new List<Vector2>(); for (var j = 0; j <= 18; j++) { var v = u * 1.35f - .35f * j / 18f; if (v is < 0 or > 1) continue; var x = 330 - 640 * v; pts.Add(p.P(x, -50 + up * ((20 + 14 * i) + 122 * MathF.Exp(-x * x / 13000)))); }
                if (pts.Count > 2) p.M(new Color("b9cdf0") with { A = .9f }, 3, pts);
            }
            Props.Candle(p.At(0, 0, 0, 1.6f * a.Pop), a.Age * 10, 1 + .5f * a.U(.35f, .55f));
        }, false, (0, a => { a.Halo(0, -70, 420, Pal.Gold with { A = .6f }); a.Halo(0, -80, 220, Pal.Cream with { A = .5f }); })),

        // 重逢：夜色裂开一道门，花瓣从那边过来
        [typeof(Reunion)] = c => c.Do(196, -170, .95f, (a, p) =>
        {
            var w = 74 * a.Pop; p.O(Props.Night, 0, 0, w, 168 * a.Open); if (w > 20) for (var i = 0; i < 9; i++) p.Q(Pal.SoulPale, MathF.Sin(i * 2.4f) * w * .62f, -120 + i * 30, 2.4f + i % 3, 2.4f + i % 3); p.M(Pal.SoulPale, 3, p.Arc(0, 0, w * .86f, 150 * a.Open, 2.2f, 4.1f, 20));
            var line = p.Bend(0, 0, -90, 70 * MathF.Sin(a.Age * 7), -196, 0); var u = (int)(line.Count * Ease.Out(a.U(.18f, .4f))); if (u > 2) p.L(Pal.Blood, 3, line.Take(u).ToList());
        }, true, (.2f, a => a.Burst(0, 0, 10, 560, 17, 1.2f, MathF.PI, .9f))),

        // 血痂：碎片在身前拼成一块，凝住
        [typeof(Scab)] = c => c.Do(30, -160, .82f, (a, p) =>
        {
            float[][] parts = [[-104, -34, -34, -96, 6, -8, -40, 34, -108, 30], [-28, -100, 66, -108, 82, -40, 12, -8], [72, -106, 122, -68, 106, 42, 88, -38], [12, 0, 84, -32, 100, 48, 36, 112, -32, 42], [-108, 38, -40, 42, 28, 116, -30, 126, -92, 90]];
            var hold = a.U(.26f, .34f); var off = Ease.In(a.U(.6f, .82f));
            for (var i = 0; i < parts.Length; i++)
            {
                var m = parts[i]; float cx = 0, cy = 0; for (var j = 0; j < m.Length; j += 2) { cx += m[j]; cy += m[j + 1]; } cx /= m.Length / 2; cy /= m.Length / 2;
                var come = 1 - Ease.Out(a.U(i * .03f, .17f + i * .03f)); var d = 2.4f * come + .5f * off; var q = p.At(cx * d, cy * d + 160 * off * off, (i - 2) * (.5f * come + .3f * off), 1, false, 1 - off); var col = i % 2 == 0 ? new Color("7a1226") : new Color("a01c36");
                q.F(col, m); if (come < .05f) q.At(cx * .35f, cy * .35f, 0, .62f).N(col.Lightened(.16f), m); if (hold > 0) q.M(Pal.Pink, 2.4f, m[0] * .8f + cx * .2f, m[1] * .8f + cy * .2f + 6, m[2] * .8f + cx * .2f, m[3] * .8f + cy * .2f + 6);
            }
            p.Star(70, -76, 44 * Ease.Back(a.U(.28f, .38f)) * (1 - a.U(.46f, .6f)), Pal.Bone, a.Age * 2);
        }),

        // 赊血：账单拉开，盖一个勾
        [typeof(BloodOnCredit)] = c => c.Do(170, -286, 1.05f, (a, p) =>
        {
            var q = p.At(0, 0, .07f + .03f * MathF.Sin(a.Age * 5), 1.15f * a.Open); Props.Paper(q, Ease.Out(a.U(.05f, .3f))); var s = a.U(.4f, .48f); if (s <= 0) return;
            var r = Mathf.Lerp(2.1f, 1, Ease.In(s)); var t = q.At(8, 116, -.15f, r, false, s); t.M(Pal.Blood, 4, t.Arc(0, 0, 26, 26, 0, MathF.Tau, 30)); t.M(Pal.Blood, 4.6f, -12, 0, -3, 10, 14, -12);
        }, false, (.05f, _ => Sound.Play("letter", .5f))),

        // 十分钟体检：一道心电图扫过，钟走了十分钟
        [typeof(TenMinuteCheckup)] = c =>
        {
            c.Do(178, -290, 1f, (a, p) => { var q = p.At(0, 0, 0, a.Pop); Props.Clock(q, 62, -MathF.PI / 2 + MathF.PI / 3 * Ease.InOut(a.U(.18f, .6f)), -MathF.PI / 2 - 1); });
            c.Do(10, -170, .95f, (a, p) =>
            {
                ReadOnlySpan<float> y = [0, 0, 0, -12, 0, 10, -92, 58, -14, 0, 0, -16, 0, 0, 0, 0, -12, 0, 10, -74, 44, -10, 0, 0, 0]; var head = a.U(.04f, .5f) * (y.Length - 1); var tail = a.U(.5f, .92f) * (y.Length - 1); var pts = new List<Vector2>();
                for (var t = tail; t <= head; t += .25f) { var i = Math.Min((int)t, y.Length - 2); pts.Add(p.P(-210 + 420 * t / (y.Length - 1), Mathf.Lerp(y[i], y[i + 1], t - i))); }
                if (pts.Count < 3) return; p.L(Pal.Rose, 4, pts); if (head < y.Length - 1) p.O(Pal.Bone, -210 + 420 * head / (y.Length - 1), Mathf.Lerp(y[(int)head], y[Math.Min((int)head + 1, y.Length - 1)], head - (int)head), 8, 8);
            });
        },

        // 披上血皮：血从脚下裹上来，成一件斗篷
        [typeof(DonTheSkin)] = c => c.Do(10, 2, .98f, (a, p) =>
        {
            var up = Ease.Out(a.Age / .24f) * (1 - a.Close); var w = 1 + .05f * MathF.Sin(a.Age * 10); var q = p.At(0, 0);
            q.F(Pal.Blood, -150 * w, 0, -132, -110 * up, -84, -212 * up, -34, -262 * up, 46, -262 * up, 96, -212 * up, 138, -110 * up, 158 * w, 0); q.N(Pal.Deep, 24, -2, 50, -258 * up, 94, -210 * up, 135, -108 * up, 154 * w, -2);
            foreach (var x in (float[])[-104, -50, 84]) q.M(x > 0 ? Pal.Blood : Pal.Rose, 4 * up, q.Bend(x * 1.15f, -8, x * .95f, -110 * up, x * .45f, -226 * up));
            for (var i = 0; i < 9; i++) q.O(i % 2 == 0 ? Pal.Blood : Pal.Deep, -140 + i * 36, 0, 20, 9);
        }, true, (.22f, a => a.Spray(0, -250, 9, 460, 8))),

        // 安全屋：屋子落下来把她罩住，雨打在外面
        [typeof(Safehouse)] = c => c.Do(10, 2, 1.05f, (a, p) =>
        {
            var land = a.U(0, .15f); var squash = 1 + .1f * MathF.Exp(-MathF.Max(0, a.Age - .15f) * 14) * MathF.Cos(MathF.Max(0, a.Age - .15f) * 34); var s = 1.32f * (1 - a.Close);
            for (var i = 0; i < 12; i++) { var x = -300 + i * 56; var y = -560 + Mathf.PosMod(a.Age * 1100 + i * 173, 520); if (Math.Abs(x) < 210 && y > -390) continue; p.M(new Color("9db8e8") with { A = .8f * a.Open }, 1.8f, x, y, x - 9, y + 34); }
            if (s > .03f) Props.House(p.At(0, -300 * (1 - Ease.In(land)), 0, s * squash), Ease.Out(a.U(.24f, .36f)));
        }, true),

        // 玫瑰河畔的情报：放大镜在地图上找到玫瑰
        [typeof(RoseRiverIntel)] = c => c.Do(160, -262, 1f, (a, p) =>
        {
            var u = Ease.InOut(a.U(.05f, .5f)); var q = p.At(-64 + 84 * u, -22 * MathF.Sin(u * MathF.PI * 2), .1f - .2f * u, 1.05f * a.Pop); Props.Lens(q); q.Star(22, -18, 38 * MathF.Sin(MathF.PI * a.U(.48f, .82f)), Pal.Bone, a.Age * 2);
        }),

        // 烛光晚宴：身后摆开烛台和桌布，心烛打完才撤
        [typeof(CandlelitDinner)] = c => Hold(c, 0, 0, .8f, (a, p) =>
        {
            var o = a.Open; Props.Candelabra(p.At(6, -128, 0, 1.62f * a.Pop), a.Age, Ease.Back(a.U(.14f, .32f)));
            p.F(Pal.Bone, -250 * o, -132, 262 * o, -132, 276 * o, -96, -264 * o, -96); p.F(Pal.Blood, -262 * o, -98, 274 * o, -98, 282 * o, -4, -270 * o, -4); for (var i = 0; i < 9; i++) p.O(Pal.Bone, (-238 + i * 61) * o, -96, 31 * o, 15 * o);
        }, true, null, (0, a => a.Halo(6, -340, 900, new Color("f2902a") with { A = .6f }))),

        // 如约归来：熄掉的心烛在身后重新亮起，一支支飞出去
        [typeof(AsPromised)] = Recalled.Rise,

        // 重盈：心里的血涨满，跳一下
        [typeof(Replenish)] = c => c.Do(178, -300, 1.05f, (a, p) =>
        {
            var beat = 1 + .16f * MathF.Exp(-MathF.Pow((a.Age - .62f) * 13, 2)) + .10f * MathF.Exp(-MathF.Pow((a.Age - .78f) * 13, 2)); Props.Heart(p.At(0, 0, 0, 1.12f * a.Pop * beat), .12f + .86f * Ease.InOut(a.U(.12f, .55f)), a.Age);
            var s = MathF.Sin(MathF.PI * a.U(.55f, .9f)); p.Star(84, -48, 28 * s, Pal.Bone, a.Age); p.Star(-86, 32, 20 * s, Pal.Gold, -a.Age);
        }),

        // 以血代酬：血币一枚枚落在桌上
        [typeof(PayInBlood)] = c => c.Do(132, -14, .95f, (a, p) =>
        {
            for (var i = 0; i < 6; i++)
            {
                var u = a.U(.03f + i * .05f, .22f + i * .05f); if (u <= 0) continue; var x = (i % 3 - 1) * 56 + i / 3 * 26; var y = -(i / 3) * 24 - 230 * (1 - Ease.In(u)); var turn = u < 1 ? Math.Abs(MathF.Cos(u * 9)) : 1; var s = 1 - a.Close; if (s < .05f) continue;
                p.O(new Color("d9962e"), x, y + 5, 29 * s, 14 * s * turn + 2); p.O(Pal.Cream, x, y, 29 * s, 14 * s * turn + 2); if (turn > .8f) p.Q(Pal.Blood, x, y, 8 * s, 6 * s);
            }
            Props.Blob(p.At(0, -150, 0, a.Late(.3f)), 20);
        }),

        // 放下镰刀：镰刀斜插在身边，脚下开花；回合结束化成花瓣
        [typeof(LayDownTheScythe)] = c => Hold(c, -152, 0, .9f, (a, p) =>
        {
            var u = a.U(0, .2f); var y = -330 * (1 - Ease.In(u)); var shake = .07f * MathF.Exp(-MathF.Max(0, a.Age - .2f) * 9) * MathF.Sin(a.Age * 46); Props.Scythe(p.At(0, y + 14, .14f + shake, 1 - a.Close).At(0, -326));
            for (var i = 0; i < 4; i++) { var s = a.Late(.24f + i * .07f); if (s > .03f) p.Rose(-54 + i * 36, -8 - i % 2 * 7, (19 - i % 2 * 4) * s, i); }
        }, true, m => m.Creature.HasPower<global::Entelechia.Powers.ScytheLaidDownPower>(), (.2f, a => { a.Spray(0, 0, 4, 220, 5); Sound.Play("stab", .6f); })),

        // 燃尽：先把手里的烛火全窜起来
        [typeof(BurnedOut)] = c => { foreach (var x in Candle.InHand(c.Owner)) Aura.Of(c.Owner.Creature)?.Flare(x); },

        // 依次道别：一束光里，玫瑰和信落下来
        [typeof(FarewellInTurn)] = c => c.Do(10, 0, 1f, (a, p) =>
        {
            var o = a.Open; p.N(new Color("ffe9c4") with { A = .26f * o }, -52, -760, 52, -760, 220 * o, 0, -220 * o, 0); p.Q(new Color("ffe9c4") with { A = .30f * o }, 0, -4, 220 * o, 24 * o);
            for (var i = 0; i < 4; i++) { var u = a.U(.02f + i * .08f, .34f + i * .08f); if (u <= 0) continue; var x = -168 + i * 112; var y = -24 - 330 * (1 - Ease.In(u)); var s = 1 - a.Close; if (i % 2 == 0) p.Rose(x, y, 27 * s, i / 2, u * 3); else Props.Letter(p.At(x, y, (1 - u) * 1.8f + .15f, .72f * s)); }
        }, true),
    };

    /// <summary>打出后先要选牌的，等真的有结果了再演。</summary>
    public static readonly Dictionary<Type, Action<Cast, int>> Block = new()
    {
        // 善后：东西收进筐里
        [typeof(TidyUp)] = (c, _) => c.Do(122, -2, .85f, (a, p) =>
        {
            var q = p.At(0, 0, 0, 1.05f * a.Pop); var u = Ease.In(a.U(.1f, .3f)); q.Rose(-12, -92 - 120 * (1 - u), 27, 0, u * 3); Props.Letter(q.At(34, -92 - 170 * (1 - Ease.In(a.U(.16f, .36f))), .35f, .6f)); Props.Basket(q);
            var s = MathF.Sin(MathF.PI * a.U(.36f, .75f)); p.Star(-70, -136, 24 * s, Pal.Bone, a.Age); p.Star(78, -152, 30 * s, Pal.Gold, -a.Age);
        }),

        // 妥善安置：墓碑立起，放上花
        [typeof(LayToRest)] = (c, _) => c.Do(-8, 2, 1.05f, (a, p) =>
        {
            var s = 1 - a.Close; var up = Ease.Out(a.Age / .2f); p.O(Props.Leaf, 0, 0, 178 * up * s, 24 * up * s); Props.Tomb(p.At(0, 0, 0, 1.72f * s * up)); p.O(Props.LeafDark, 0, 8, 150 * up * s, 12 * up * s);
            (float X, float R)[] f = [(-88, 26), (92, 25), (-46, 34), (50, 32)]; for (var i = 0; i < 4; i++) { var b = a.Late(.2f + i * .06f); if (b > .03f) p.Rose(f[i].X, -14, f[i].R * b, i); }
        }, true, (.3f, a => a.Burst(0, -330, 9, 320, 16, 1.4f, MathF.PI / 2, 1.6f))),

        // 整理遗物：每收好一件，亮一下
        [typeof(SortBelongings)] = (c, i) => c.Do(-70 + i % 3 * 92, -372, .72f, (a, p) =>
        {
            var q = p.At(0, -14 * a.U(0, .5f), 0, a.Pop);
            switch (i % 3) { case 0: Props.Letter(q.At(0, 0, -.12f, .82f)); break; case 1: q.Rose(0, 0, 34, 0, .5f + a.Age); break; default: q.L(Pal.Gold, 5, q.Arc(0, 10, 25, 25, 0, MathF.Tau, 30)); q.F(Pal.Blood, 0, -34, 14, -22, 0, -8, -14, -22); break; }
            p.Star(36, -40, 26 * MathF.Sin(MathF.PI * a.U(.12f, .45f)), Pal.Bone, a.Age * 2);
        }),

        // 浅尝：收回来的血倒进杯里
        [typeof(SmallSip)] = (c, _) => c.Do(126, -300, .95f, (a, p) =>
        {
            var tip = Ease.InOut(a.U(.55f, .72f)); Props.Glass(p.At(0, 0, -.62f * tip, .95f * a.Pop), .82f * Ease.InOut(a.U(.06f, .42f)) * (1 - tip), a.Age); if (a.Age < .4f) Props.Blob(p.At(0, -70 + 60 * Mathf.PosMod(a.Age * 6, 1), 0, a.Pop), 11);
        }),
    };

    /// <summary>整张牌结算完。</summary>
    public static readonly Dictionary<Type, Action<Cast>> End = new()
    {
        [typeof(AsPromised)] = _ => Recalled.End(),
        // 打捞残骸：钩子从水下吊起一只箱子
        [typeof(SalvageWreckage)] = c => c.Do(172, -4, 1f, (a, p) =>
        {
            var o = a.Open; var y = Mathf.Lerp(70, -150, Ease.Back(a.U(.08f, .42f))) - 260 * a.Close; var q = p.At(6 * MathF.Sin(a.Age * 7), y, .1f * MathF.Sin(a.Age * 7));
            q.L(new Color("d98a34"), 3, 0, -60, 0, -900); q.L(Pal.Bone, 5, q.Arc(-12, -36, 14, 18, -MathF.PI / 2, MathF.PI, 14)); if (a.Age > .06f) { q.F(new Color("8a5a2b"), -58, -10, 58, -10, 58, 62, -58, 62); q.N(new Color("5e3a1c"), 12, -8, 56, -8, 56, 60, 12, 60); q.M(Pal.Ink, 2.4f, -58, 22, 58, 22); q.F(Pal.Gold, -11, 14, 11, 14, 11, 34, -11, 34); q.L(new Color("5e3a1c"), 4, q.Arc(0, -10, 20, 15, MathF.PI, MathF.Tau, 12)); }
            var w = new List<Vector2>(); for (var i = 0; i <= 26; i++) w.Add(p.P((-150 + i * 11.6f) * o, 5 * MathF.Sin(i * .8f + a.Age * 9))); if (o > .1f) { p.K.Band(w, _ => 0, _ => 30 * o, Pal.Ink, 3.4f); p.K.Band(w, _ => 0, _ => 30 * o, new Color("2c6f7c")); p.K.Band(w, _ => 0, _ => 7 * o, new Color("6fb8bd")); }
        }),

        // 一一清点：五张牌在头顶排开，一张张数过去
        [typeof(CountEachOne)] = c =>
        {
            c.Do(20, -250, .95f, (a, p) =>
            {
                Color[] col = [Pal.Blood, new("dd8a22"), Props.Blue, new("7a52b8"), new("b0305e")];
                for (var i = 0; i < 5; i++) { var s = a.Late(i * .045f); if (s < .03f) continue; var hop = MathF.Sin(MathF.PI * a.U(.26f + i * .06f, .42f + i * .06f)); var q = p.At(0, 0, (i - 2) * .36f, 1).At(0, -172 - 22 * hop, 0, s); q.F(Pal.Bone, -31, -42, 31, -42, 31, 42, -31, 42); q.N(col[i], -25, -36, 25, -36, 25, 36, -25, 36); for (var j = 0; j <= Math.Min(i, 3); j++) q.M(Pal.Bone, 2.6f, -12 + j * 8, -14, -12 + j * 8, 14); if (i == 4) q.M(Pal.Bone, 2.6f, -18, 12, 18, -12); }
            });
            c.Energy(2, .34f, 20, -400);
        },

        // 另一个名字：一张牌照出另一张
        [typeof(AnotherName)] = c => c.Do(20, -392, .95f, (a, p) =>
        {
            var u = Ease.Back(a.U(.14f, .4f)); for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? -1 : 1; var q = p.At(side * 62 * u, 0, side * .1f * u, a.Pop, false, i == 1 ? .4f + .6f * u : 1); q.F(Pal.Bone, -44, -58, 44, -58, 44, 58, -44, 58); q.N(i == 0 ? new Color("b8cdf0") : new Color("f6b78e"), -37, -51, 37, -51, 37, 51, -37, 51); if (i == 0) Props.Shade(q.At(0, 50, 0, .27f), Pal.Ink, 0); else { Props.Shade(q.At(0, 50, 0, .27f), Pal.Ink, 0); Props.Ears(q.At(0, -28, 0, .42f), 0); }
            }
            var s = Ease.Back(a.U(.1f, .2f)) * (1 - a.U(.3f, .5f)); p.K.Needle(p.P(0, 0), p.D(-1.35f), 150 * s, 9 * s, Pal.Ink, 3); p.K.Needle(p.P(0, 0), p.D(-1.35f), 150 * s, 9 * s, Pal.Bone);
        }),

        // 燃尽之后，只剩一缕烟
        [typeof(BurnedOut)] = c => c.Do(116, -4, 1.15f, (a, p) =>
        {
            var s = a.Pop; p.O(Pal.Pink, 0, 0, 54 * s, 11 * s); p.F(Pal.Wax, -24 * s, -3, -26 * s, -22 * s, 20 * s, -26 * s, 24 * s, -3); p.M(Pal.Ink, 2, 0, -24 * s, 2, -36 * s); var pts = new List<Vector2>(); var h = 190 * Ease.Out(a.U(.05f, .7f));
            for (var i = 0; i <= 24; i++) { var u = i / 24f; pts.Add(p.P(2 + MathF.Sin(u * 7 - a.Age * 5) * 20 * u, -40 - h * u)); } p.K.Band(pts, u => 5.5f * (1 - .8f * u), new Color("d9d2e0") with { A = .85f * (1 - a.U(.7f, 1.15f)) });
            for (var i = 0; i < 5; i++) { var u = Ease.Clamp(a.Age / .9f - i * .08f); p.Q(Pal.Flame with { A = 1 - u }, -34 + i * 18 + 10 * MathF.Sin(u * 6 + i), -30 - 120 * u, 3, 3); }
        }),
    };

    /// <summary>一直摆到条件不再成立；没给条件就摆到这张牌结算完。</summary>
    private static void Hold(Cast c, float x, float y, float life, Action<Act, Pen> draw, bool back, Func<Player, bool>? on = null, params (float, Action<Act>)[] cues)
    {
        var card = c.Card; var me = c.Owner; Playing.Add(card);
        Stage.Play(new Act { At = c.Feet + new Vector2(x, y), Life = life, Draw = draw, Cues = cues, While = () => me.Creature.IsAlive && !MegaCrit.Sts2.Core.Combat.CombatManager.Instance.IsOverOrEnding && (Playing.Contains(card) || on?.Invoke(me) == true) }, back: back);
    }
    /// <summary>还在结算的牌。</summary>
    public static readonly HashSet<CardModel> Playing = [];

    /// <summary>花瓣拖着一条缎带绕着人转。</summary>
    public static void Swirl(Act a, Pen p, float rx, float ry, int n, float speed)
    {
        var o = a.Open; var turn = Ease.Out(a.Age / a.Life) * speed; var line = new List<Vector2>(); for (var i = 0; i <= 30; i++) { var t = turn - 2.6f * (1 - i / 30f); line.Add(p.P(MathF.Cos(t) * rx * o, MathF.Sin(t) * ry - 26 * (i / 30f))); }
        p.K.Band(line, u => 9 * u * o * (1 - a.U(a.Life * .55f, a.Life)), Pal.Ink, 2.4f); p.K.Band(line, u => 9 * u * o * (1 - a.U(a.Life * .55f, a.Life)), Pal.Pink);
        for (var i = 0; i < n; i++) { var t = turn - i * .42f; var s = 15 * o * (1 - i / (n + 4f)); var at = p.P(MathF.Cos(t) * rx * 1.08f * o, MathF.Sin(t) * ry * 1.15f - 18 * MathF.Sin(i * 1.7f)); p.K.Petal(at, t * 2 + i, s, MathF.Cos(t * 3 + i), Pal.Ink, 1.8f); p.K.Petal(at, t * 2 + i, s, MathF.Cos(t * 3 + i), i % 3 == 0 ? Pal.Bone : i % 3 == 1 ? Pal.Pink : Pal.Blood); }
    }
}

/// <summary>血幕：左右两片在身前合上，停一瞬，拉开退到两边，化成血滴。</summary>
internal sealed class Curtain : Fx
{
    public required Vector2 At;
    private Vector2 _at;
    private readonly Drops _drops = new();
    private readonly List<Vector2> _top = [];
    private bool _fell;
    private const float Shut = .13f, Open = .26f, Gone = .62f;
    public override void Start() => _at = L(At);
    public override void Step(float dt) { if (!_fell && Age > Open + .08f) { _fell = true; for (var i = -1; i <= 1; i += 2) _drops.Spray(_at + new Vector2(i * 150, -60), -MathF.PI / 2, 1.2f, 5, 300, 8, _at.Y); } _drops.Step(dt); if (Age > Gone && !_drops.Any) Done = true; }

    protected override void Paint(Ink k)
    {
        if (Age < Gone)
        {
            var shut = Ease.Out(Age / Shut); var open = Ease.InOut(Ease.Span(Age, Open, Gone - .1f)); var lift = Ease.In(Ease.Span(Age, Gone - .22f, Gone)); const float h = 372;
            foreach (var side in (float[])[-1, 1])
            {
                var inner = side * (Mathf.Lerp(210, 0, shut) + 158 * open); var outer = side * 196; var w = Math.Abs(outer - inner); if (w < 4) continue; var bottom = -h * lift;
                _top.Clear(); const int n = 40; for (var i = 0; i <= n; i++) _top.Add(_at + new Vector2(Mathf.Lerp(inner, outer, i / (float)n), -h));
                // 褶子：越往两边收得越密
                float Fold(float u) => MathF.Sin(u * MathF.PI * 7 + side * Age * 9);
                float Low(float u) => h + bottom + 7 * Fold(u); var (l, r) = side > 0 ? ((Func<float, float>)(_ => 0), (Func<float, float>)Low) : (Low, _ => 0);
                k.Band(_top, l, r, Pal.Ink, 4); k.Band(_top, l, r, Pal.Blood);
                for (var i = 0; i < 7; i++)
                {
                    var u = (i + .5f) / 7; var x = Mathf.Lerp(inner, outer, u); var fw = w / 7 * .42f; ReadOnlySpan<Vector2> fold = [_at + new Vector2(x - fw * .3f, -h + 2), _at + new Vector2(x + fw * .3f, -h + 2), _at + new Vector2(x + fw * .5f, bottom - 6), _at + new Vector2(x - fw * .5f, bottom - 6)]; k.Fill(fold, i % 3 == 1 ? Pal.Rose : Pal.Deep);
                }
            }
            var rod = (1 - lift) * 214 * shut; ReadOnlySpan<Vector2> bar = [_at + new Vector2(-rod, -h - 9), _at + new Vector2(rod, -h - 9), _at + new Vector2(rod, -h + 5), _at + new Vector2(-rod, -h + 5)]; k.Fill(bar, Pal.Ink, 3.4f); k.Fill(bar, Pal.Gold);
        }
        _drops.Paint(k);
    }
}

/// <summary>如约归来：熄掉的心烛从消耗牌堆里回来，在她身后重新亮起，再一支支飞向敌人。</summary>
internal static class Recalled
{
    private const int Most = 9;
    private static Act? _act;
    private static int _all, _gone;
    private static bool _over;

    public static void Rise(Cast c)
    {
        _all = MegaCrit.Sts2.Core.Entities.Cards.PileType.Exhaust.GetPile(c.Owner).Cards.Count(x => x is Candle); _gone = 0; _act = null; _over = false; if (_all == 0) return;
        var n = Math.Min(Most, _all);
        _act = Stage.Play(new Act { At = c.Feet + new Vector2(0, -160), Life = .3f, While = () => !_over && !MegaCrit.Sts2.Core.Combat.CombatManager.Instance.IsOverOrEnding, Draw = (a, p) =>
        {
            for (var i = 0; i < n; i++)
            {
                if (i < _gone - (_all - n)) continue; // 多出来的烛不单画，先飞的由它们顶上
                var pop = Ease.Back(Ease.Span(a.Age, i * .025f, .16f + i * .025f)) * (1 - a.Close); if (pop < .03f) continue;
                var at = Spot(i, n) + new Vector2(0, 26 * (1 - Ease.Out(a.Age / .3f)) + 5 * MathF.Sin(a.Age * 3 + i)); Props.Candle(p.At(at.X, at.Y, .05f * MathF.Sin(a.Age * 2.4f + i * 1.7f), 1.12f * pop), a.Age * 10 + i, Ease.Back(Ease.Span(a.Age, .1f + i * .025f, .3f + i * .025f)));
            }
        }, Cues = [(0, a => a.Halo(0, -60, 900, Pal.Gold with { A = .34f })), (.08f, _ => Sound.Play("burn", .45f))] }, back: true);
    }

    /// <summary>身后的一道弧，在血痕外圈；右边先飞，离敌人近。</summary>
    private static Vector2 Spot(int i, int n)
    {
        var a = n == 1 ? -MathF.PI / 2 : Mathf.Lerp(-.42f, -MathF.PI + .42f, i / (n - 1f)); return new Vector2(MathF.Cos(a) * 262, MathF.Sin(a) * 232 + 24);
    }

    /// <summary>下一支飞出去的烛从哪儿起飞（屏幕坐标）；没有就返回 null。</summary>
    public static Vector2? Take()
    {
        if (_act is not { Done: false } || _gone >= _all) return null;
        var n = Math.Min(Most, _all); var at = Spot(Math.Max(0, _gone - (_all - n)), n); _gone++; if (_gone == _all) End();
        return _act.At + at + new Vector2(0, -24);
    }

    public static void End() => _over = true;
}
