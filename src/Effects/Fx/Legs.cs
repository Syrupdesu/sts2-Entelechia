using Spine38;
using Figure = Entelechia.Character.EntelechiaFigure;

namespace EntelechiaFX;

/// <summary>
/// 六足形态：原设里收在裙下的机械足从腰后展开。方舟小人用方舟默认皮肤三技能的部件和骨骼动画，Q 版用 <see cref="ChibiLegs"/>。
/// 出击时在原地挥动，一侧高举、劈下，刀光落在敌人身上；战斗结束收回裙下。
/// </summary>
/// <remarks>由 <see cref="Aura"/> 持有，坐标都在它的后层里。</remarks>
internal sealed class Legs
{
    private const float Unfold = .6f, Fold = .5f; // 展开、收起各用几秒（原动画都是 0.33 秒）
    public const float High = .86f, Down = .47f, Rest = 1.33f; // Skill_3_Loop_A 里高举、劈到底、回到待机的时刻
    private const float Hold = .10f, Trail = .22f; // 劈到底停多久；身边的刀光留多久

    private sealed class Side { public float Sign, At = Rest, Goal = Rest, Hit = 9, Power = 1, Size; public readonly Mesh Body = new(); public readonly List<Vector2> Tips = []; }
    private readonly Side[] _sides = [new Side { Sign = 1 }, new Side { Sign = -1 }];
    private float _form, _idle, _quiet, _borrow, _rush, _slam = -1;
    private int _next;
    private Vector2 _hip;
    private Rig? _rig;
    public bool On { get; private set; }

    /// <summary>回合开始，两侧的足高高抬起。</summary>
    public void Rear() { foreach (var s in _sides) s.Goal = High; _quiet = 0; }

    /// <summary>左右轮流挥一下。返回敌人身上那道刀口的方向。</summary>
    public float Swing(float power)
    {
        var s = _sides[_next++ % 2]; _quiet = 0; _form = Math.Max(_form, .9f);
        (s.Hit, s.Power, s.Goal) = (0, .8f + .4f * power, High); s.Tips.Clear();
        return s.Sign > 0 ? Stage.R(.5f, .9f) : MathF.PI - Stage.R(.5f, .9f);
    }

    /// <summary>六足践踏：没展开就赶在 <paramref name="lead"/> 秒内展开，两侧高举，一起砸下，随后收回。</summary>
    public void Stomp(float lead)
    {
        _borrow = lead + .75f; _slam = lead; _rush = Math.Max(.03f, lead * .6f); _quiet = 0;
        foreach (var s in _sides) { s.Goal = High; if (_form < 1) s.At = High; }
    }

    /// <summary>机械足：探出来张开一下，护在两侧，不挥，随后收回。</summary>
    public void Brace(float hold) { _borrow = Math.Max(_borrow, hold); _rush = .22f; _quiet = 9; foreach (var s in _sides) s.Goal = Rest; }

    public void Step(float dt, Vector2 hip, float scale, bool on)
    {
        On = on; _idle += dt; _quiet += dt; _borrow -= dt; on |= _borrow > 0;
        if (_slam >= 0 && (_slam -= dt) < 0) { _form = 1; _quiet = 0; foreach (var s in _sides) { (s.Hit, s.Power, s.Goal) = (0, 1.25f, High); s.Tips.Clear(); } }
        _form = on ? Math.Min(1, _form + dt / (On || _borrow <= 0 ? Unfold : _rush)) : Math.Max(0, _form - dt / Fold);
        _hip = hip; _rig = Figure.IsChibi ? null : Rig.Get(); // 外观可以在战斗中途换
        if (_form <= 0) { foreach (var s in _sides) s.Body.Clear(); return; }
        if (_quiet > .55f) foreach (var s in _sides) s.Goal = Rest;
        foreach (var s in _sides)
        {
            s.Hit += dt;
            var size = scale * (1 + .16f * s.Power * (1 - Ease.Span(s.Hit, .06f, .3f))); // 挥动的一瞬略微放大
            s.Size = size; if (s.Hit < Trail && s.Tips.Count == 0) Arc(_rig, s, hip, size);
            // 瞬间劈到底，之后抬回去
            if (s.Hit < Hold) s.At = Mathf.Lerp(s.At, Down, 1 - MathF.Exp(-60 * dt)); else s.At = Mathf.Lerp(s.At, s.Goal, 1 - MathF.Exp(-(s.Goal == Rest ? 7 : 13) * dt));
            if (_rig is not { } rig) { s.Body.Clear(); continue; }
            if (!on) rig.Pose("Skill_3_End", (1 - _form) * rig.Length("Skill_3_End"));
            else if (_form < 1) rig.Pose("Skill_3_Begin", _form * rig.Length("Skill_3_Begin"));
            else if (s.At > Rest - .02f) rig.Pose("Skill_3_Idle", _idle % rig.Length("Skill_3_Idle"));
            else rig.Pose("Skill_3_Loop_A", s.At);
            rig.Collect(s.Body, s.Sign, hip, size);
        }
    }

    /// <summary>足刃从高举劈到底，刃尖扫过的弧。</summary>
    private static void Arc(Rig? rig, Side s, Vector2 hip, float scale)
    {
        s.Tips.Clear();
        for (var i = 0; i <= 24; i++)
        {
            var at = Mathf.Lerp(High, Down, i / 24f); if (rig == null) { s.Tips.Add(ChibiLegs.Tip(s.Sign, hip, scale, at)); continue; }
            rig.Pose("Skill_3_Loop_A", at);
            if (rig.Tip(s.Sign, hip, scale) is { } tip) s.Tips.Add(tip);
        }
    }

    /// <summary>机械足直接画贴图，压在同一层墨线的下面；刀光是墨线画的，叠在足上。</summary>
    public void Paint(Ink k, Rid canvas)
    {
        foreach (var s in _sides)
        {
            if (_rig == null) ChibiLegs.Paint(k, s.Sign, _hip, s.Size, _form, s.At, _idle); else s.Body.Paint(canvas);
            if (s.Hit >= Trail || s.Tips.Count < 3) continue;
            // 刀光从起手处开始消散，追着刃尖收拢
            var tail = Ease.Span(s.Hit, .03f, Trail); var fade = 1 - Ease.Span(s.Hit, .12f, Trail);
            Crescent(k, s, tail, 1, Pal.Ink with { A = fade }, 2.4f); Crescent(k, s, tail, 1, Pal.Rose with { A = fade }, 0); Crescent(k, s, tail, .5f, Pal.Bone with { A = fade }, 0);
        }
    }

    private void Crescent(Ink k, Side s, float tail, float width, Color c, float grow)
    {
        _line.Clear(); var n = s.Tips.Count - 1;
        for (var i = 0; i <= 28; i++) _line.Add(At(s.Tips, tail + (1 - tail) * i / 28f));
        float Wide(float u) => 40 * s.Power * width * MathF.Pow(u, 1.3f) * MathF.Sqrt(Math.Min(1, (1 - u) * 4)) * (1 - .5f * tail);
        // 往里收的那一侧：左右两边的弧绕向相反
        if (s.Sign < 0) k.Band(_line, _ => 0, Wide, c, grow); else k.Band(_line, Wide, _ => 0, c, grow);
        Vector2 At(List<Vector2> p, float q) { q *= n; var i = Math.Min((int)q, n - 1); return p[i].Lerp(p[i + 1], q - i); }
    }
    private readonly List<Vector2> _line = [];

    /// <summary>一批带贴图的三角形。</summary>
    internal sealed class Mesh
    {
        public readonly List<Vector2> P = [], Uv = []; private readonly List<Color> _c = []; private readonly List<int> _i = [];
        public void Clear() { P.Clear(); Uv.Clear(); _c.Clear(); _i.Clear(); }
        public void Add(ReadOnlySpan<int> tri, int start, Color c, int count) { foreach (var t in tri) _i.Add(start + t); for (var i = 0; i < count; i++) _c.Add(c); }
        public void Paint(Rid canvas) { if (_i.Count > 0) RenderingServer.CanvasItemAddTriangleArray(canvas, _i.ToArray(), P.ToArray(), _c.ToArray(), Uv.ToArray(), null, null, Rig.Texture!.GetRid()); }
    }

    /// <summary>方舟骨骼里的机械足部分。</summary>
    private sealed class Rig
    {
        private static Rig? _one; private static bool _tried;
        public static Texture2D? Texture;
        public static Rig? Get()
        {
            if (_tried) return _one; _tried = true;
            if (System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceInfo("legs.png") == null) return null;
            Main.Safe("Legs.Load", () => _one = new Rig()); return _one;
        }

        private readonly Skeleton _sk = new(Stage.Asset("legs.skel"));
        private readonly Dictionary<string, Region> _atlas = Region.Load(System.Text.Encoding.UTF8.GetString(Stage.Asset("legs.atlas")).Split('\n'));
        private readonly Dictionary<string, Anim> _anims;
        private readonly Bone _root; private readonly Vector2 _size;

        private Rig()
        {
            var image = new Image(); image.LoadPngFromBuffer(Stage.Asset("legs.png")); image.FixAlphaEdges(); image.GenerateMipmaps();
            Texture = ImageTexture.CreateFromImage(image); _size = Texture.GetSize();
            _root = _sk.Bones.First(b => b.Name == "L_Wing");
            // 只留机械足和它的上级骨头的动作，身体其余部分不用算
            var keep = new HashSet<int>(); for (var i = 0; i < _sk.Bones.Count; i++) for (var b = _sk.Bones[i]; b != null; b = b.Parent) if (b.Name == "Wing_All") keep.Add(i);
            for (var b = _root.Parent; b != null; b = b.Parent) keep.Add(_sk.Bones.IndexOf(b));
            foreach (var a in _sk.Anims) a.Lines.RemoveAll(t => t.Kind switch { "rot" or "pos" or "scale" or "shear" => !keep.Contains(t.Index), "att" or "color" or "deform" => !Mine(_sk.Slots[t.Index]), "order" => false, _ => true });
            _anims = _sk.Anims.ToDictionary(a => a.Name);
        }

        private static bool Mine(Slot s) => s.Name.StartsWith("C_Wing");
        public float Length(string anim) => _anims[anim].Duration;
        public void Pose(string anim, float time) => _sk.Pose(_anims[anim], Math.Clamp(time, 0, _anims[anim].Duration));

        /// <summary>取出一侧的足。原动画在不同片段里会左右对调，所以按实际位置分侧，不看名字。</summary>
        public void Collect(Mesh to, float sign, Vector2 at, float scale)
        {
            to.Clear();
            foreach (var n in _sk.DrawOrder)
            {
                var slot = _sk.Slots[n]; if (!Mine(slot) || _sk.Find(slot, n) is not { Type: 0 or 2 } a || slot.Rgba[3] <= .004f) continue;
                var region = _atlas[a.Path]; var (p, uv, tri) = _sk.Shape(slot, a, region); var count = p.Length / 2;
                var mid = 0f; for (var i = 0; i < count; i++) mid += p[i * 2] - _root.WX; if (mid * sign < 0) continue;
                var c = Skeleton.Rgba(a.Color); var s = slot.Rgba; var start = to.P.Count;
                for (var i = 0; i < count; i++)
                {
                    var (u, v) = region.Map(uv[i * 2], uv[i * 2 + 1]); to.Uv.Add(new Vector2(u, v) / _size);
                    to.P.Add(at + new Vector2(p[i * 2] - _root.WX, _root.WY - p[i * 2 + 1]) * scale);
                }
                to.Add(tri, start, new Color(c[0] * s[0], c[1] * s[1], c[2] * s[2], c[3] * s[3]), count);
            }
        }

        /// <summary>这一侧大足刃的尖在哪。</summary>
        public Vector2? Tip(float sign, Vector2 at, float scale)
        {
            foreach (var n in _sk.DrawOrder)
            {
                var slot = _sk.Slots[n]; if (_sk.Find(slot, n) is not { Path: "C_Wing_L_D" or "C_Wing_R_D" } a) continue;
                var (p, uv, _) = _sk.Shape(slot, a, _atlas[a.Path]); var left = a.Path == "C_Wing_L_D"; Vector2 tip = default; var best = -1f;
                if ((p[0] - _root.WX) * sign < 0) continue;
                for (var i = 0; i < p.Length / 2; i++)
                {
                    var u = left ? 1 - uv[i * 2] : uv[i * 2]; var q = at + new Vector2(p[i * 2] - _root.WX, _root.WY - p[i * 2 + 1]) * scale; // 左刃的尖在图左边，右刃的在右边
                    if (u > best) { best = u; tip = q; }
                }
                return tip;
            }
            return null;
        }
    }
}

/// <summary>战斗小人此刻的腰在哪，机械足跟着她的动作走。</summary>
internal static class Waist
{
    /// <summary>腰的屏幕坐标，和小人在屏幕上的缩放。外观可以在战斗中途换，所以每次都重新问。</summary>
    public static (Vector2 At, float Scale) Of(MegaCrit.Sts2.Core.Nodes.Combat.NCreature n)
    {
        var chibi = Figure.IsChibi; var size = chibi ? .76f : .8f; // Q 版个子矮，足也收小一点
        if (n.Visuals?.GetNodeOrNull("%Visuals") is AnimatedSprite2D s && Figure.Waist(s) is { } p) { var t = s.GetGlobalTransform(); return (t * p, t.Y.Length() * size); }
        return (Stage.Feet(n) + (chibi ? new Vector2(0, -104) : new Vector2(20, -132)), size);
    }
}

/// <summary>六足形态打出时背后张开的放射光带，和卡面一样。</summary>
internal sealed class Rays : Fx
{
    public required Vector2 At;
    private Vector2 _at;
    public override void Start() => _at = L(At);
    public override void Step(float dt) { if (Age > 1.35f) Done = true; }
    protected override void Paint(Ink k)
    {
        var a = .76f * Ease.Out(Age / .14f) * (1 - Ease.Span(Age, .85f, 1.35f)); var open = Ease.Out(Age / .4f); const int n = 14;
        ReadOnlySpan<Vector2> all = [_at + new Vector2(-4000, -3000), _at + new Vector2(4000, -3000), _at + new Vector2(4000, 3000), _at + new Vector2(-4000, 3000)];
        k.Fill(all, new Color("2a0716") with { A = a });
        for (var i = 0; i < n; i++)
        {
            var c = MathF.Tau * i / n + Age * .16f; var w = MathF.PI / n * .52f * open;
            ReadOnlySpan<Vector2> ray = [_at, _at + Stage.Dir(c - w) * 3600, _at + Stage.Dir(c + w) * 3600];
            k.Fill(ray, new Color("6f1236") with { A = a });
        }
    }
}
