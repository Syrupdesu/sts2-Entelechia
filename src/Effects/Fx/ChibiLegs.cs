namespace EntelechiaFX;

/// <summary>
/// Q 版的机械足：左右各三只，深色弯臂接骨白的刃，和她的镰刀一个画法。全部用墨线画笔现画，没有贴图。
/// 只管某个姿势长什么样，什么时候抬、什么时候劈由 <see cref="Legs"/> 决定。
/// </summary>
internal static class ChibiLegs
{
    private static readonly Color Iron = new("4b4458"), Light = new("756b86"), Edge = new("f6f2ff"), Shade = new("bdb2dc");

    /// <summary>一只足：从腰后哪里伸出来、臂长、刃长、粗细，以及几个姿势下臂和刃的角度（度，0 朝外，正的朝下）。</summary>
    private readonly record struct Leg(Vector2 Root, float Arm, float Blade, float Wide, Vector2 Rest, Vector2 High, Vector2 Down, float Phase);
    // 画的顺序：下、中、上，大的压在前面。像翅膀一样往外张开，不撑地——撑地就成蜘蛛腿了
    private static readonly Leg[] All =
    [
        new(new(14, 12), 62, 78, .76f, new(16, 50), new(-6, 14), new(30, 72), 2.1f),
        new(new(18, 4), 82, 104, .86f, new(-14, 20), new(-38, -22), new(10, 56), 1.1f),
        new(new(20, -5), 104, 130, 1, new(-42, -4), new(-66, -52), new(-14, 44), 0),
    ];
    private static readonly Vector2 Tucked = new(84, 118);

    /// <summary>臂的根、肘、刃尖。</summary>
    private static (Vector2 Root, Vector2 Elbow, Vector2 Tip) Pose(in Leg l, float sign, Vector2 hip, float size, float form, float at, float idle)
    {
        // 时间轴和方舟那套相同：劈到底、高举、待机
        var pose = at < Legs.High ? l.Down.Lerp(l.High, Ease.Span(at, Legs.Down, Legs.High)) : l.High.Lerp(l.Rest, Ease.InOut(Ease.Span(at, Legs.High, Legs.Rest)));
        var calm = Ease.Span(at, Legs.High, Legs.Rest);
        pose += new Vector2(MathF.Sin(idle * 1.7f + l.Phase) * 2.2f, MathF.Sin(idle * 1.7f + l.Phase - .7f) * 4) * calm;
        // 从裙下一只接一只地弹出来：先垂着伸长，再向外打开
        var open = Ease.Back(Ease.Span(form, .12f + .1f * l.Phase / 2.1f, .88f + .12f * l.Phase / 2.1f)); var grow = .22f + .78f * Ease.Out(Ease.Span(form, 0, .7f));
        pose = Tucked.Lerp(pose, open);
        Vector2 Out(float deg) { var d = Stage.Dir(Mathf.DegToRad(deg)); return new(d.X * sign, d.Y); }
        var root = hip + new Vector2(l.Root.X * sign, l.Root.Y) * size; var elbow = root + Out(pose.X) * l.Arm * grow * size;
        return (root, elbow, elbow + Out(pose.Y) * l.Blade * grow * size);
    }

    /// <summary>最上面那只的刃尖，刀光跟着它走。</summary>
    public static Vector2 Tip(float sign, Vector2 hip, float size, float at) => Pose(All[^1], sign, hip, size, 1, at, 0).Tip;

    private static readonly List<Vector2> Line = [];
    private static List<Vector2> Bow(Vector2 a, Vector2 b, float bow, float sign)
    {
        var d = b - a; var mid = (a + b) / 2 + new Vector2(d.Y, -d.X) * sign * bow; Line.Clear();
        for (var i = 0; i <= 16; i++) { var u = i / 16f; Line.Add(a.Lerp(mid, u).Lerp(mid.Lerp(b, u), u)); }
        return Line;
    }

    public static void Paint(Ink k, float sign, Vector2 hip, float size, float form, float at, float idle)
    {
        if (form <= .02f) return;
        foreach (var l in All)
        {
            var (root, elbow, tip) = Pose(l, sign, hip, size, form, at, idle); var w = l.Wide * size; const float ink = 3;
            // 臂：根部细，到肘变粗
            var arm = Bow(root, elbow, .3f, sign); float Arm(float u) => (5.2f + 3.6f * u) * w;
            k.Band(arm, Arm, Pal.Ink, ink); k.Band(arm, Arm, Iron); Half(k, arm, sign, u => Arm(u) * .8f, u => -Arm(u) * .15f, Light);
            // 刃：背是铁的，往里弯的那一侧开刃，到尖收成一点
            var blade = Bow(elbow, tip, .34f, sign);
            float Body(float u) => MathF.Min(1, .55f + u * 2.2f) * MathF.Pow(1 - u, .62f);
            float Back(float u) => 7.5f * w * Body(u); float Cut(float u) => 15 * w * Body(u) * Ease.Span(u, .04f, .2f) + 3 * w * Body(u);
            Half(k, blade, sign, Back, Cut, Pal.Ink, ink); Half(k, blade, sign, u => -.5f * w * Body(u), Cut, Edge); Half(k, blade, sign, u => -.5f * w * Body(u), u => Cut(u) * .42f, Shade); Half(k, blade, sign, Back, u => .5f * w * Body(u), Iron);
            // 肘上一颗铆钉
            k.Oval(elbow, 11.5f * w, 11.5f * w, Pal.Ink, ink); k.Oval(elbow, 11.5f * w, 11.5f * w, Iron); k.Oval(elbow, 5.6f * w, 5.6f * w, Pal.Rose);
        }
    }

    /// <summary>左右两侧的足互为镜像，“刀背”那边也跟着换。</summary>
    private static void Half(Ink k, List<Vector2> line, float sign, Func<float, float> back, Func<float, float> cut, Color c, float grow = 0)
    {
        if (sign > 0) k.Band(line, back, cut, c, grow); else k.Band(line, cut, back, c, grow);
    }
}
