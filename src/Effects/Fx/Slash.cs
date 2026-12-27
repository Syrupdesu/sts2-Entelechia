namespace EntelechiaFX;

/// <summary>一道镰刀弧光。</summary>
internal sealed class Slash : Fx
{
    /// <summary>弧心、刃口半径、朝向、张角的一半、压扁程度（1 = 正圆）。坐标是屏幕坐标。</summary>
    public required Vector2 Center;
    public required float Radius;
    public float Tilt, Span = 1.7f, Flat = 1, Width = .3f, Delay, Sweep = .13f, Linger = .24f, Line = 4.5f;
    public bool Mirror;
    /// <summary>刀动起来那一刻的声音。</summary>
    public string? Cue;
    public float CueVolume = .9f;

    private const float Edge = .8f;
    private ColorRect? _quad;
    private ShaderMaterial? _mat;

    public override void Start()
    {
        _mat = Stage.Material("slash");
        var half = Radius / Edge;
        _quad = new ColorRect { Size = Vector2.One * half * 2, Position = -Vector2.One * half, Material = _mat, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        Node.AddChild(_quad);
        Node.Position = L(Center);
        Node.Rotation = Tilt;
        Node.Scale = new Vector2(Mirror ? -1 : 1, Flat);
        _mat.SetShaderParameter("span", Span); _mat.SetShaderParameter("radius", Edge); _mat.SetShaderParameter("width", Width);
        _mat.SetShaderParameter("ink", Line / half); _mat.SetShaderParameter("seed", Stage.R(0, 50));
    }

    public override void Step(float dt)
    {
        var t = Age - Delay;
        if (t < 0) return;
        if (!_quad!.Visible) { _quad.Visible = true; if (Cue != null) Sound.Play(Cue, CueVolume, .07f); }
        var head = Ease.InOut(.12f + .88f * t / Sweep);
        var tail = Ease.InOut(Ease.Span(t, Sweep * .55f, Sweep + Linger)) * 1.02f;
        _mat!.SetShaderParameter("head", head); _mat.SetShaderParameter("tail", tail);
        _mat.SetShaderParameter("hot", 1 - Ease.Span(t, Sweep * .5f, Sweep * 1.1f));
        if (t > Sweep + Linger) Done = true;
    }
}

/// <summary>命中：一道骨白的刀口，血沿刀的方向甩出去，带一两片花瓣。</summary>
internal sealed class Cut : Fx
{
    public required Vector2 At;
    public required float Floor;
    /// <summary>刀走的方向（弧度）。</summary>
    public required float Angle;
    public float Power = 1;
    public int PetalCount = 2;

    private readonly Drops _drops = new();
    private readonly Petals _petals = new();
    private Vector2 _at;

    public override void Start()
    {
        _at = L(At); var floor = L(new Vector2(At.X, Floor)).Y;
        _drops.Spray(_at, Angle, .5f, (int)(9 * Power), 900, 8.5f * MathF.Sqrt(Power), floor);
        _drops.Spray(_at, Angle + MathF.PI, .8f, (int)(3 * Power), 420, 6, floor);
        _petals.Burst(_at, 20, PetalCount, 420, 13, 1.1f, Angle, .9f);
    }

    public override void Step(float dt)
    {
        _drops.Step(dt); _petals.Step(dt);
        if (Age > .2f && !_drops.Any && !_petals.Any) Done = true;
    }

    protected override void Paint(Ink k)
    {
        _drops.Paint(k); _petals.Paint(k);
        if (Age > .17f) return;
        var open = Ease.Out(Age / .05f); var close = 1 - Ease.Span(Age, .06f, .17f);
        var half = 150 * MathF.Sqrt(Power) * (.4f + .6f * open); var w = 11 * MathF.Sqrt(Power) * close; var dir = Stage.Dir(Angle);
        k.Needle(_at, dir, half, w, Pal.Ink, 3.5f * close);
        k.Needle(_at, dir, half, w, Pal.Bone);
    }
}
