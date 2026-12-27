namespace EntelechiaFX;

/// <summary>合成音效（tools/synth.py 生成）。走游戏的 SFX 总线，跟随音量设置。</summary>
internal static class Sound
{
    private static readonly Dictionary<string, AudioStreamWav?> Cache = [];
    private static readonly List<AudioStreamPlayer> Pool = [];
    /// <summary>录样片用：每次播放时报告名字、音高和音量，好在后期按帧混音。</summary>
    public static Action<string, float, float>? Trace;

    public static void Play(string name, float volume = 1, float jitter = .04f) => Main.Safe("Sound." + name, () =>
    {
        if (!Stage.On) return;
        var pitch = 1 + Stage.R(-jitter, jitter);
        Trace?.Invoke(name, pitch, volume);
        if (Entelechia.Settings.EffectVolume <= 0 || Engine.GetMainLoop() is not SceneTree tree) return;
        if (!Cache.TryGetValue(name, out var wav)) Cache[name] = wav = AudioStreamWav.LoadFromBuffer(Stage.Asset(name + ".wav"));
        if (wav == null) return;
        Pool.RemoveAll(p => !GodotObject.IsInstanceValid(p));
        var player = Pool.FirstOrDefault(p => !p.Playing);
        if (player == null)
        {
            if (Pool.Count >= 16) return;
            player = new AudioStreamPlayer { Bus = "SFX" };
            tree.Root.AddChild(player); Pool.Add(player);
        }
        (player.Stream, player.PitchScale, player.VolumeLinear) = (wav, pitch, volume * Entelechia.Settings.EffectVolume / 100);
        player.Play();
    });
}
