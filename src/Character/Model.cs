using System.Reflection;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Spine38;

namespace Entelechia.Character;

/// <summary>角色模型：战斗小人，以及火堆、商店里的基建小人。在游戏里实时计算 Spine 3.8 骨骼并画出来，帧率跟随屏幕。</summary>
/// <remarks>
/// 游戏自带的 Spine 只认 4.2，所以用 tools/spinebake/Skeleton.cs 自己算。
/// <see cref="AnimatedSprite2D"/> 只当计时器（它的每一帧都是空图），游戏和 BaseLib 照常对它播放动画。
/// </remarks>
internal static class Model
{
    /// <summary>战斗里每个骨骼单位占多少像素。</summary>
    public const float Scale = 0.8f;
    private const int Ticks = 30; // 计时器每秒几格；画面用格内进度插值，不受它限制

    // 游戏发出的动画触发名 → 依次播放的片段（名字，起，止）。普攻原动画 0.40 秒挥中，从 0.2 秒放起正好对上 AttackAnimDelay
    private static readonly Dictionary<string, (string Name, float From, float To)[]> Clips = new()
    {
        ["Idle"] = [("Idle", 0, 2)], ["Relaxed"] = [("Idle", 0, 2)], ["Revive"] = [("Idle", 0, 2)],
        ["Attack"] = [("Attack", .2f, 1.33f)],
        ["Cast"] = [("Skill_2_Begin", 0, .33f), ("Skill_2_Loop", 0, .3f), ("Skill_2_End", 0, .33f)],
        ["PowerUp"] = [("Skill_1", .2f, 1.33f)],
        ["Hit"] = [("Die", 0, .3f)],
        ["Die"] = [("Die", 0, 1)],
        // 基建小人：各段首尾姿势相同，可以无缝连播。整理衣帽那段很宽，联机时会挡住队友，只在单人时播
        ["Sit"] = [("Sit", 0, 4)],
        ["Browse"] = [Relax, Relax, ("Interact", 0, 3.6667f), Relax, Relax, ("Special", 0, 10.8333f)],
        ["BrowseTogether"] = [Relax, Relax, ("Interact", 0, 3.6667f), Relax],
    };
    private static (string, float, float) Relax => ("Relax", 0, 4);
    private static bool InRoom(string animation) => animation is "Sit" or "Browse" or "BrowseTogether";

    /// <summary>一套骨骼和它的图集坐标。两套共用一张贴图。</summary>
    private sealed class Rig(string name)
    {
        public readonly Skeleton Bones = new(Asset(name + ".skel"));
        public readonly Dictionary<string, Region> Atlas = Region.Load(System.Text.Encoding.UTF8.GetString(Asset(name + ".atlas")).Split('\n'));
    }

    private static SpriteFrames? _clock;
    private static Rig? _battle, _room;
    private static Texture2D? _texture;
    private static Vector2 _size;

    public static NCreatureVisuals Create()
    {
        var root = new NCreatureVisuals { Name = "EntelechiaVisuals" };
        root.AddUnique(new Control { MouseFilter = Control.MouseFilterEnum.Ignore }, "FormVfx");
        root.AddUnique(new Control { Position = new(-120, -290), Size = new(240, 290) }, "Bounds");
        root.AddUnique(Sprite("Idle"), "Visuals");
        root.AddUnique(new Marker2D { Position = new(0, -130) }, "CenterPos");
        root.AddUnique(new Marker2D { Position = new(0, -380) }, "IntentPos");
        root.AddUnique(new Marker2D { Position = new(60, -230) }, "TalkPos");
        return root;
    }

    /// <summary>脚底在原点的小人，播完回到待机；倒下则停在最后一帧。</summary>
    /// <param name="offset">从循环的随机位置开始，联机时几个人的动作才不会整齐划一。</param>
    public static AnimatedSprite2D Sprite(string animation, bool offset = false)
    {
        var sprite = new AnimatedSprite2D { SpriteFrames = _clock ??= Load(), TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps };
        sprite.AnimationFinished += () => { if (sprite.Animation != "Die") sprite.Play("Idle"); };
        sprite.Draw += () => Paint(sprite);
        var shown = ("", -1f);
        void Tick()
        {
            var now = (sprite.Animation.ToString(), sprite.Frame + sprite.FrameProgress);
            if (now == shown || !sprite.IsVisibleInTree()) return;
            shown = now; sprite.QueueRedraw();
        }
        sprite.TreeEntered += () => sprite.GetTree().ProcessFrame += Tick;
        sprite.TreeExiting += () => sprite.GetTree().ProcessFrame -= Tick;
        sprite.Play(animation);
        if (offset) sprite.Frame = (int)(GD.Randi() % (uint)sprite.SpriteFrames.GetFrameCount(animation));
        return sprite;
    }

    public static AnimatedSprite2D? Find(NCreatureVisuals v) => v.GetNodeOrNull("%Visuals") is AnimatedSprite2D s && s.SpriteFrames == _clock ? s : null;

    /// <summary>方舟素材不随源码分发；没有它编译出来的版本用原版角色占位。</summary>
    public static bool Available { get; } = Assembly.GetExecutingAssembly().GetManifestResourceInfo("build.skel") != null;

    private static byte[] Asset(string name)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name) ?? throw new FileNotFoundException(name);
        var b = new byte[s.Length]; s.ReadExactly(b); return b;
    }

    private static SpriteFrames Load()
    {
        (_battle, _room) = (new("model"), new("build"));
        var image = new Image(); image.LoadPngFromBuffer(Asset("model.png")); image.FixAlphaEdges(); image.GenerateMipmaps();
        _texture = ImageTexture.CreateFromImage(image); _size = _texture.GetSize();

        var blank = ImageTexture.CreateFromImage(Image.CreateEmpty(1, 1, false, Image.Format.Rgba8));
        var o = new SpriteFrames();
        o.RemoveAnimation("default");
        foreach (var (name, parts) in Clips)
        {
            o.AddAnimation(name);
            o.SetAnimationSpeed(name, Ticks);
            o.SetAnimationLoop(name, name is "Idle" or "Relaxed" || InRoom(name));
            for (var n = Math.Max(1, (int)MathF.Round(parts.Sum(p => p.To - p.From) * Ticks)); n > 0; n--) o.AddFrame(name, blank);
        }
        return o;
    }

    private static readonly List<Vector2> Points = [], Uvs = [];
    private static readonly List<Color> Colors = [];
    private static readonly List<int> Indices = [];

    private static void Paint(AnimatedSprite2D sprite)
    {
        if ((InRoom(sprite.Animation) ? _room : _battle) is not { Bones: var sk } rig || !Clips.TryGetValue(sprite.Animation, out var parts)) return;
        var time = (sprite.Frame + sprite.FrameProgress) / Ticks; var i = 0;
        while (i < parts.Length - 1 && time >= parts[i].To - parts[i].From) { time -= parts[i].To - parts[i].From; i++; }
        sk.Pose(sk.Anims.First(a => a.Name == parts[i].Name), Math.Min(parts[i].From + time, parts[i].To));

        Points.Clear(); Uvs.Clear(); Colors.Clear(); Indices.Clear();
        List<Vector2[]>? clip = null; var clipEnd = -1;
        foreach (var n in sk.DrawOrder)
        {
            var slot = sk.Slots[n]; var a = sk.Find(slot, n);
            if (a is { Type: 6 }) { clip = Ears(sk.Points(slot, a)); clipEnd = a.End; }
            else if (a is { Type: 0 or 2 } && slot.Rgba[3] > .004f) Add(rig, slot, a, clip);
            if (clip != null && n == clipEnd) clip = null;
        }
        if (Indices.Count > 0)
            RenderingServer.CanvasItemAddTriangleArray(sprite.GetCanvasItem(), Indices.ToArray(), Points.ToArray(), Colors.ToArray(), Uvs.ToArray(), null, null, _texture!.GetRid());
    }

    private static void Add(Rig rig, Slot slot, Att a, List<Vector2[]>? clip)
    {
        var region = rig.Atlas[a.Path]; var c = Skeleton.Rgba(a.Color); var s = slot.Rgba;
        var (pts, uv, tri) = rig.Bones.Shape(slot, a, region);
        var color = new Color(c[0] * s[0], c[1] * s[1], c[2] * s[2], c[3] * s[3]);
        (Vector2 P, Vector2 T) At(int i) { var (u, v) = region.Map(uv[i * 2], uv[i * 2 + 1]); return (new(pts[i * 2] * Scale, -pts[i * 2 + 1] * Scale), new Vector2(u, v) / _size); }
        void Put((Vector2 P, Vector2 T) v) { Points.Add(v.P); Uvs.Add(v.T); Colors.Add(color); }

        if (clip == null)
        {
            var start = Points.Count;
            for (var i = 0; i < pts.Length / 2; i++) Put(At(i));
            foreach (var t in tri) Indices.Add(start + t);
            return;
        }
        // 裁剪（眼珠只露在眼眶里）：每个三角形与裁剪形状的每一块求交
        for (var i = 0; i < tri.Length; i += 3)
            foreach (var ear in clip)
            {
                List<(Vector2 P, Vector2 T)> poly = [At(tri[i]), At(tri[i + 1]), At(tri[i + 2])];
                for (var e = 0; e < 3 && poly.Count > 0; e++)
                {
                    var (from, edge) = (ear[e], ear[(e + 1) % 3] - ear[e]); var next = new List<(Vector2, Vector2)>();
                    for (var k = 0; k < poly.Count; k++)
                    {
                        var (p, q) = (poly[k], poly[(k + 1) % poly.Count]); var (dp, dq) = (edge.Cross(p.P - from), edge.Cross(q.P - from));
                        if (dp >= 0) next.Add(p);
                        if (dp >= 0 != dq >= 0) { var f = dp / (dp - dq); next.Add((p.P.Lerp(q.P, f), p.T.Lerp(q.T, f))); }
                    }
                    poly = next;
                }
                var start = Points.Count;
                foreach (var v in poly) Put(v);
                for (var k = 2; k < poly.Count; k++) Indices.AddRange([start, start + k - 1, start + k]);
            }
    }

    /// <summary>把（可能是凹的）裁剪多边形切成三角形，统一成同一绕向。</summary>
    private static List<Vector2[]> Ears(float[] raw)
    {
        var p = Enumerable.Range(0, raw.Length / 2).Select(i => new Vector2(raw[i * 2], -raw[i * 2 + 1]) * Scale).ToList(); var o = new List<Vector2[]>();
        var area = 0f; for (var i = 0; i < p.Count; i++) area += p[i].Cross(p[(i + 1) % p.Count]);
        if (area < 0) p.Reverse();
        while (p.Count > 2)
        {
            var cut = -1;
            for (var i = 0; i < p.Count && cut < 0; i++)
            {
                var (a, b, c) = (p[(i + p.Count - 1) % p.Count], p[i], p[(i + 1) % p.Count]);
                if ((b - a).Cross(c - b) <= 0) continue;
                if (!p.Any(q => q != a && q != b && q != c && (b - a).Cross(q - a) > 0 && (c - b).Cross(q - b) > 0 && (a - c).Cross(q - c) > 0)) cut = i;
            }
            if (cut < 0) { p.RemoveAt(0); continue; } // 剩下的都在一条线上
            o.Add([p[(cut + p.Count - 1) % p.Count], p[cut], p[(cut + 1) % p.Count]]); p.RemoveAt(cut);
        }
        return o;
    }
}
