using Entelechia.Cards;
using Entelechia.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace EntelechiaFX;

/// <summary>
/// 常驻在角色身边的东西：血痕是悬在背后的血珠，手里的每支心烛是一支绕着她转的蜡烛；
/// 六足形态的机械足、血河、玫瑰也在这里。
/// 数量每帧跟着真实的层数和手牌走，不自己记账。
/// </summary>
internal sealed class Aura
{
    private static readonly Dictionary<NCreature, Aura> All = [];

    public static void Sync(float dt)
    {
        if (Stage.Room is not { } room) { All.Clear(); return; }
        foreach (var n in room.CreatureNodes)
            if (n.Entity?.Player is { PlayerCombatState: not null } p && !All.ContainsKey(n) && Wanted(p))
                All[n] = new Aura(n, p);
        foreach (var (n, a) in All.ToList())
            if (!GodotObject.IsInstanceValid(n) || !n.IsInsideTree() || a._back.Done) All.Remove(n);
            else a.Step(dt);
    }

    public static void Forget() => All.Clear();

    private static bool Wanted(Player p) => global::Entelechia.Core.Blood.Trace(p) > 0 || Candle.InHand(p).Count > 0
        || p.Creature.HasPower<SixLeggedFormPower>() || p.Creature.HasPower<SheIsTheRiverPower>() || p.Creature.HasPower<WhereRosesBloomPower>();

    /// <summary>没有就现建一个（六足践踏要借用机械足）。</summary>
    public static Aura? Ensure(Player p)
    {
        if (Stage.Of(p.Creature) is not { } n) return null;
        return All.TryGetValue(n, out var a) ? a : All[n] = new Aura(n, p);
    }

    public static Aura? Of(Creature? c) => Stage.Of(c) is { } n ? All.GetValueOrDefault(n) : null;

    private sealed class Layer(Action<Ink> paint, Func<bool> alive) : Fx
    {
        public override void Step(float dt) { if (!alive()) Done = true; }
        protected override void Paint(Ink k) => paint(k);
        public Vector2 Local(Vector2 g) => L(g);
    }

    private sealed class Bead { public Vector2 P, V; public float R, Age, Phase, Leave = -1; public bool Dry; }
    private sealed class Wick { public Candle Card = null!; public float Angle, Age, Gone = -1, Phase, Flare; public Vector2 P; public bool Thrown; public float Depth; }

    private readonly NCreature _node;
    private readonly Player _player;
    private readonly Layer _back, _front;
    private readonly List<Bead> _beads = [];
    private readonly List<Wick> _wicks = [];
    private float _spin, _time;
    private bool _recovering;
    // 用后层的坐标记位置；前后两层的坐标系可能不同，画前层时再换算
    private Transform2D _toFront = Transform2D.Identity;

    private Aura(NCreature node, Player player)
    {
        (_node, _player) = (node, player);
        bool Alive() => GodotObject.IsInstanceValid(_node) && _node.IsInsideTree() && !_node.Entity.IsDead;
        _back = new Layer(PaintBack, Alive); _front = new Layer(PaintFront, Alive);
        _back.Node.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        Stage.Play(_back, back: true); Stage.Play(_front);
    }

    private Vector2 Chest => _back.Local(Stage.Chest(_node));
    private Vector2 Feet => _back.Local(Stage.Feet(_node));

    // ── 血痕 ──

    /// <summary>接下来减少的血痕是被收回的，不是干掉的。</summary>
    public void Recovering() => _recovering = true;

    private static int Shown(int trace) => trace <= 0 ? 0 : trace <= 10 ? trace : Math.Min(18, 10 + (trace - 10) / 3);

    private void Beads(float dt)
    {
        var want = _player.PlayerCombatState == null ? 0 : Shown(global::Entelechia.Core.Blood.Trace(_player));
        var held = _beads.Where(b => b.Leave < 0).ToList();
        for (var i = held.Count; i < want; i++)
            _beads.Add(new Bead { P = Chest, V = Stage.Dir(-MathF.PI / 2 + Stage.R(-1.5f, 1.5f)) * Stage.R(350, 700), R = Stage.R(8, 12), Phase = Stage.R(0, 6) });
        for (var i = held.Count - 1; i >= want; i--) { held[i].Leave = 0; held[i].Dry = !_recovering; }
        if (held.Count > want) _recovering = false;

        held = _beads.Where(b => b.Leave < 0).ToList();
        for (var i = 0; i < _beads.Count; i++)
        {
            var b = _beads[i]; b.Age += dt;
            if (b.Leave >= 0)
            {
                b.Leave += dt;
                if (b.Dry) { b.V.Y += 700 * dt; b.P += b.V * dt; if (b.Leave > .55f) _beads.RemoveAt(i--); }
                else { b.P = b.P.Lerp(Chest, 1 - MathF.Exp(-(6 + b.Leave * 70) * dt)); if (b.Leave > .28f) _beads.RemoveAt(i--); }
                continue;
            }
            // 排成背后的一道弧，像一弯没画完的月亮
            var slot = held.IndexOf(b); var n = Math.Max(1, held.Count); var u = n == 1 ? .5f : slot / (n - 1f);
            var open = Math.Min(1.25f, .22f * n); var a = -MathF.PI / 2 - .12f + open * (u * 2 - 1);
            var goal = Chest + new Vector2(0, -36) + Stage.Dir(a) * new Vector2(205, 215) * (1 + (slot % 2 == 0 ? .05f : -.04f)) + new Vector2(MathF.Sin(_time * 1.1f + b.Phase) * 5, MathF.Sin(_time * 1.7f + b.Phase * 2) * 8);
            var stiff = b.Age < .16f ? 0 : 60f;
            b.V += (goal - b.P) * stiff * dt; b.V *= MathF.Exp(-(b.Age < .16f ? 5 : 9.5f) * dt); b.P += b.V * dt;
        }
    }

    private void PaintBead(Ink k, Bead b, Color c, float grow)
    {
        var speed = b.V.Length(); var born = Ease.Back(b.Age / .2f); var gone = b.Leave < 0 ? 1 : b.Dry ? 1 - b.Leave / .55f : 1 - .6f * b.Leave / .28f;
        var dir = speed > 60 ? b.V / speed : Vector2.Down;
        k.Drop(b.P, dir, b.R * born * (b.Dry ? 1 : gone), 1.25f + Math.Min(2, speed / 380), c with { A = b.Dry ? gone : 1 }, grow);
    }

    // ── 心烛 ──

    private Wick? Find(Candle card) => _wicks.FirstOrDefault(w => w.Card == card);

    /// <summary>燃烧：这支烛的火猛地一窜，跳出一点火星。</summary>
    public Vector2? Flare(Candle card)
    {
        if (Find(card) is not { } w) return null;
        w.Flare = 1; if (w.Gone >= 0) w.Gone = Math.Min(w.Gone, .1f);
        return _back.Node.GetGlobalTransform() * (w.P + new Vector2(0, -52));
    }

    /// <summary>这支烛的火苗在哪（屏幕坐标）。</summary>
    public Vector2? Flame(Candle card) => Find(card) is { } w ? _back.Node.GetGlobalTransform() * (w.P + new Vector2(0, -44)) : null;

    /// <summary>打出：烛从身边飞出去，返回起点。</summary>
    public Vector2? Throw(Candle card)
    {
        if (Find(card) is not { } w) return null;
        w.Thrown = true;
        return _back.Node.GetGlobalTransform() * w.P;
    }

    private void Wicks(float dt)
    {
        var cards = _player.PlayerCombatState == null ? [] : Candle.InHand(_player);
        foreach (var c in cards)
            if (Find(c) is { } w) { w.Gone = -1; w.Thrown = false; }
            else _wicks.Add(new Wick { Card = c, Angle = _wicks.Count == 0 ? 1.9f : _wicks[^1].Angle + .5f, Phase = Stage.R(0, 6) });
        foreach (var w in _wicks) if (w.Gone < 0 && !cards.Contains(w.Card)) w.Gone = 0;
        _wicks.RemoveAll(w => w.Thrown || w.Gone > .7f);

        _spin += dt * .5f;
        var held = _wicks.Where(w => w.Gone < 0).ToList();
        for (var i = 0; i < held.Count; i++)
        {
            var goal = _spin + 1.9f + MathF.Tau * i / held.Count; var gap = Mathf.AngleDifference(held[i].Angle, goal);
            held[i].Angle += gap * (1 - MathF.Exp(-5 * dt)) ;
        }
        foreach (var w in _wicks)
        {
            w.Age += dt; w.Flare = Math.Max(0, w.Flare - dt * 2.6f);
            if (w.Gone >= 0) w.Gone += dt;
            w.Depth = MathF.Sin(w.Angle);
            w.P = Feet + new Vector2(MathF.Cos(w.Angle) * 200, -64 + w.Depth * 34 + MathF.Sin(_time * 1.5f + w.Phase) * 6);
        }
    }

    private static void PaintWick(Ink k, Wick w, Vector2 at, float time)
    {
        var s = Ease.Back(w.Age / .28f) * (1 + .13f * w.Depth) * 1.05f; var a = w.Gone < 0 ? 1 : 1 - Ease.Span(w.Gone, .25f, .7f);
        if (s <= .02f) return;
        // 蜡身：上沿有一道流下来的烛泪
        Vector2 At(float x, float y) => at + new Vector2(x, y) * s;
        ReadOnlySpan<Vector2> body = [At(-10, -21), At(-4, -24), At(5, -23), At(10, -20), At(10, 24), At(5, 27), At(-5, 27), At(-10, 24)];
        ReadOnlySpan<Vector2> shade = [At(3, -21), At(10, -19), At(10, 24), At(5, 27), At(1, 27), At(4, 8)];
        ReadOnlySpan<Vector2> drip = [At(-10, -20), At(-5, -21), At(-4, -4), At(-6.5f, 1), At(-9.5f, -3)];
        k.Fill(body, Pal.Ink with { A = a }, 2.6f); k.Fill(body, Pal.Wax with { A = a }); k.Fill(shade, Pal.WaxShade with { A = a });
        k.Fill(drip, Pal.Ink with { A = a * .8f }, 1.1f); k.Fill(drip, Pal.Cream with { A = a });
        ReadOnlySpan<Vector2> wick = [At(-1.4f, -31), At(1.4f, -31), At(1.4f, -22), At(-1.4f, -22)];
        k.Fill(wick, Pal.Ink with { A = a }, .6f);
        if (w.Gone >= 0)
        {
            // 吹熄：火缩掉，冒一缕烟
            var f = 1 - w.Gone / .1f;
            if (f > 0) k.Flame(At(0, -26), 34 * s * f, 9.5f * s * f, time * 12 + w.Phase);
            else for (var i = 0; i < 4; i++) { var u = Ease.Clamp(w.Gone / .7f - i * .1f); if (u > 0) k.Oval(At(MathF.Sin(u * 7 + i) * 8, -34 - u * 58), (3 + u * 7) * s, (3 + u * 6) * s, new Color(.72f, .66f, .68f, .45f * (1 - u))); }
            return;
        }
        var lit = Ease.Back(Ease.Span(w.Age, .2f, .45f)) * (1 + 1.1f * Ease.InOut(w.Flare));
        if (lit > .02f) k.Flame(At(0, -26), 34 * s * lit, 9.5f * s * (.75f + .25f * lit), time * 9 + w.Phase);
    }

    // ── 能力 ──

    private readonly Legs _legs = new();
    private readonly River _river = new();
    private readonly List<(float Age, float X, float R, float Turn, int Tint)> _roses = [];

    /// <summary>六足形态的回合开始：机械足先抬起来。</summary>
    public void Rear() => _legs.Rear();

    /// <summary>机械足原地挥一下，返回敌人身上刀口的方向；足还没展开就返回空。</summary>
    public float? Swing(float power) => _legs.On ? _legs.Swing(power) : null;

    /// <summary>六足践踏：机械足展开，<paramref name="lead"/> 秒后一起砸下。</summary>
    public void Stomp(float lead) => _legs.Stomp(lead);

    public void Brace(float hold) => _legs.Brace(hold);

    public void Splash() => _river.Splash();

    /// <summary>玫瑰又开了一次：她脚边多一朵，最多九朵。</summary>
    public void Rose()
    {
        if (_roses.Count >= 9) return;
        var i = _roses.Count; _roses.Add((0, (i % 2 == 0 ? 1 : -1) * (62 + i / 2 * 36 + Stage.R(-6, 6)), Stage.R(15, 21) - i, Stage.R(0, 6), i));
    }

    private void Powers(float dt)
    {
        var me = _node.Entity; var legs = me.HasPower<SixLeggedFormPower>() && !CombatManager.Instance.IsOverOrEnding; // 打完收回裙下
        if (legs && !_legs.On) { Stage.Play(new Rays { At = Stage.Chest(_node) }, back: true, under: true); Sound.Play("rise"); }
        var (hip, scale) = Waist.Of(_node); _legs.Step(dt, _back.Local(hip) + new Vector2(0, 8), scale * 1.32f, legs);
        if (_river.Step(dt, Feet, me.GetPowerAmount<SheIsTheRiverPower>())) { Stage.Play(new Tide { Feet = Stage.Feet(_node) }, back: true, under: true); Sound.Play("tide"); }
        if (!me.HasPower<WhereRosesBloomPower>()) _roses.Clear(); else if (_roses.Count == 0) { Rose(); Rose(); }
        for (var i = 0; i < _roses.Count; i++) _roses[i] = _roses[i] with { Age = _roses[i].Age + dt };
    }

    // ── 每帧 ──

    private void Step(float dt)
    {
        _time += dt;
        _toFront = _front.Node.GetGlobalTransform().AffineInverse() * _back.Node.GetGlobalTransform();
        Beads(dt); Wicks(dt); Powers(dt);
    }

    private void PaintBack(Ink k)
    {
        _legs.Paint(k, _back.Node.GetCanvasItem());
        _river.PaintBack(k);
        for (var i = _roses.Count - 1; i >= 0; i--) { var r = _roses[i]; k.Rose(Feet + new Vector2(r.X, -24 + i % 3 * 3), r.R * Ease.Back(r.Age / .3f), r.Turn + 1.6f * Ease.Out(r.Age / .4f), Pal.Roses[r.Tint % 3], 2.2f); }
        foreach (var b in _beads) PaintBead(k, b, Pal.Ink, 2.4f);
        foreach (var b in _beads) PaintBead(k, b, b.Dry ? Pal.Deep : Pal.Blood, 0);
        foreach (var b in _beads) if (b.Leave < 0) k.Oval(b.P + new Vector2(-.3f, -.25f) * b.R, b.R * .3f, b.R * .24f, Pal.Bone);
        foreach (var w in _wicks.Where(w => w.Depth < 0).OrderBy(w => w.Depth)) PaintWick(k, w, w.P, _time);
    }

    private void PaintFront(Ink k)
    {
        _river.PaintFront(k, _toFront);
        foreach (var w in _wicks.Where(w => w.Depth >= 0).OrderBy(w => w.Depth)) PaintWick(k, w, _toFront * w.P, _time);
    }
}

/// <summary>打出心烛：整支烛打着转飞过去，碎成一团火。</summary>
internal sealed class ThrownCandle : Fx
{
    public required Vector2 From, To;
    public required float Time;
    private Vector2 _a, _b;
    public override void Start() { _a = L(From); _b = L(To); }
    public override void Step(float dt) { if (Age > Time) Done = true; }
    protected override void Paint(Ink k)
    {
        var t = Ease.Clamp(Age / Time); var mid = (_a + _b) / 2 + new Vector2(0, -190);
        Vector2 Q(float s) => _a.Lerp(mid, s).Lerp(mid.Lerp(_b, s), s);
        List<Vector2> trail = []; var tail = Math.Max(0, t - .5f);
        for (var i = 0; i <= 12; i++) trail.Add(Q(tail + (t - tail) * i / 12));
        k.Band(trail, u => 13 * u, Pal.Deep, 2); k.Band(trail, u => 13 * u, Pal.Flame); k.Band(trail, u => 7 * u, Pal.Gold);
        var p = Q(t); var d = Stage.Dir(t * 11 - 1.4f); var n = new Vector2(-d.Y, d.X);
        ReadOnlySpan<Vector2> body = [p + d * 25 + n * 10, p + d * 25 - n * 10, p - d * 25 - n * 10, p - d * 25 + n * 10];
        k.Fill(body, Pal.Ink, 2.6f); k.Fill(body, Pal.Wax);
        k.Oval(p + d * 34, 13, 13, Pal.Deep, 2); k.Oval(p + d * 34, 13, 13, Pal.Flame); k.Oval(p + d * 34, 8, 8, Pal.Cream);
    }
}
