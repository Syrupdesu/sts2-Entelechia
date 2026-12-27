using System.Reflection;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;

namespace EntelechiaFX;

/// <summary>一个动效：挂在战斗画面上的节点，每帧推进一步并重画。</summary>
/// <remarks>不派生 Godot 节点类：模组程序集里的派生节点收不到 _Process，改由 <see cref="Stage"/> 统一驱动。</remarks>
internal abstract class Fx
{
    public readonly Node2D Node = new();
    public float Age;
    public bool Done;
    private readonly Ink _ink = new();

    protected Fx() => Node.Draw += () => Main.Safe(GetType().Name + ".Paint", () => { _ink.Clear(); Paint(_ink); _ink.Flush(Node.GetCanvasItem()); });

    /// <summary>屏幕坐标换成本节点坐标。</summary>
    protected Vector2 L(Vector2 global) => Node.GetGlobalTransform().AffineInverse() * global;

    /// <summary>已经挂进画面，可以取坐标了。</summary>
    public virtual void Start() { }
    public abstract void Step(float dt);
    protected virtual void Paint(Ink k) { }

    protected Sprite2D Glow(Vector2 at, float size, Color color)
    {
        var s = new Sprite2D { Texture = Stage.Soft, Material = Stage.Add, Position = at, Scale = Vector2.One * size / 128f, Modulate = color };
        Node.AddChild(s);
        return s;
    }
}

/// <summary>舞台：找位置、挂动效、按帧驱动。</summary>
internal static class Stage
{
    private static readonly List<Fx> Live = [];
    public static int Playing => Live.Count;
    private static bool _ticking;
    public static readonly Random Rng = new();

    /// <summary>设置里的“卡牌动效”。</summary>
    public static bool On => Entelechia.Settings.Effects;

    /// <summary>可以演出的战斗画面。动效关掉时为空，所有入口都会让回游戏自带的特效。</summary>
    public static NCombatRoom? Room => On && !TestMode.IsOn && NCombatRoom.Instance is { } r && GodotObject.IsInstanceValid(r) && r.IsInsideTree() ? r : null;

    /// <param name="back">画在角色和敌人身后。</param>
    /// <param name="under">垫在同一层最底下，不压住常驻的蜡烛、血珠。</param>
    /// <param name="on">挂到别处，比如手牌所在的界面层。</param>
    public static T? Play<T>(T fx, bool back = false, bool under = false, Node? on = null) where T : Fx
    {
        if (Room is not { } room) { fx.Node.Free(); return null; }
        var home = on ?? (back ? room.BackCombatVfxContainer : room.CombatVfxContainer);
        home.AddChild(fx.Node);
        if (under) home.MoveChild(fx.Node, 0);
        Main.Safe(typeof(T).Name + ".Start", fx.Start);
        Live.Add(fx);
        Tick();
        return fx;
    }

    /// <summary>开始逐帧驱动（只挂一次）。</summary>
    public static void Tick()
    {
        if (_ticking || Engine.GetMainLoop() is not SceneTree tree) return;
        _ticking = true;
        tree.ProcessFrame += () => Main.Safe("Stage", () =>
        {
            if (!On) { Clear(); return; }
            var dt = (float)tree.Root.GetProcessDeltaTime();
            if (tree.Paused || dt <= 0) return;
            dt = Math.Min(dt, .1f);
            Main.Safe("Aura", () => Aura.Sync(dt));
            for (var i = Live.Count - 1; i >= 0; i--)
            {
                var fx = Live[i];
                if (!GodotObject.IsInstanceValid(fx.Node) || !fx.Node.IsInsideTree()) { Live.RemoveAt(i); continue; }
                fx.Age += dt;
                try { fx.Step(dt); }
                catch (Exception e) { fx.Done = true; Main.Safe(fx.GetType().Name, () => throw new InvalidOperationException("step", e)); }
                if (fx.Done) { Live.RemoveAt(i); fx.Node.QueueFree(); }
                else fx.Node.QueueRedraw();
            }
        });
    }

    /// <summary>战斗中途关掉动效：正在放的和常驻的都马上收走。</summary>
    private static void Clear()
    {
        if (Live.Count == 0) return;
        foreach (var fx in Live) { fx.Done = true; if (GodotObject.IsInstanceValid(fx.Node)) fx.Node.QueueFree(); }
        Live.Clear(); Aura.Forget();
    }

    // ── 位置（屏幕坐标） ──
    public static NCreature? Of(Creature? c) => c == null || Room == null ? null : c.GetCreatureNode() is { } n && GodotObject.IsInstanceValid(n) && n.IsInsideTree() ? n : null;
    public static Vector2 Chest(NCreature n) => n.VfxSpawnPosition;
    public static Vector2 Feet(NCreature n) => n.GetBottomOfHitbox();
    public static Vector2 Size(NCreature n) => n.Hitbox.GetGlobalRect().Size;

    /// <summary>挥击动作开始到命中的时间，跟着游戏的快速模式走。</summary>
    public static float Lead => SaveManager.Instance.PrefsSave.FastMode switch { FastModeType.Normal => .2f, FastModeType.Fast => .1f, _ => .02f };

    // ── 随机 ──
    public static float R(float a, float b) => a + (b - a) * Rng.NextSingle();
    public static Vector2 Dir(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));

    // ── 资源 ──
    private static Texture2D? _soft;
    public static Texture2D Soft => _soft ??= new GradientTexture2D
    {
        Gradient = new Gradient { Offsets = [0, .4f, 1], Colors = [Colors.White, new(1, 1, 1, .32f), new(1, 1, 1, 0)] },
        Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(.5f, .5f), FillTo = new(1, .5f),
    };
    private static CanvasItemMaterial? _add;
    public static CanvasItemMaterial Add => _add ??= new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

    private static readonly Dictionary<string, Shader> Shaders = [];
    public static ShaderMaterial Material(string name)
    {
        if (!Shaders.TryGetValue(name, out var s))
            Shaders[name] = s = new Shader { Code = System.Text.Encoding.UTF8.GetString(Asset(name + ".gdshader")) };
        return new ShaderMaterial { Shader = s };
    }

    public static byte[] Asset(string name)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name) ?? throw new FileNotFoundException(name);
        var b = new byte[s.Length]; s.ReadExactly(b); return b;
    }
}

/// <summary>缓动。</summary>
internal static class Ease
{
    public static float Clamp(float t) => Math.Clamp(t, 0, 1);
    public static float Out(float t) { t = 1 - Clamp(t); return 1 - t * t * t; }
    public static float In(float t) { t = Clamp(t); return t * t * t; }
    public static float InOut(float t) { t = Clamp(t); return t * t * (3 - 2 * t); }
    public static float Back(float t) { t = Clamp(t) - 1; return 1 + 2.7f * t * t * t + 1.7f * t * t; }
    /// <summary>从 a 到 b 的进度，截在 0–1。</summary>
    public static float Span(float t, float a, float b) => Clamp((t - a) / (b - a));
}
