using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Entelechia.Relics;

namespace Entelechia.Character;

public sealed class TheEntelechia : PlaceholderCharacterModel
{
    public static readonly Color Ink = new("1D1117");
    public static readonly Color Crimson = new("A3122F");
    public static readonly Color Bone = new("F0DDD8");

    // 音效、选角背景等其余场景借用亡灵契约师的资源
    public override string PlaceholderID => "necrobinder";

    public override NCreatureVisuals? CreateCustomVisuals() => Model.Available ? Model.Create() : base.CreateCustomVisuals();
    public override string CustomRestSiteAnimPath => Model.Available ? "res://Entelechia/scenes/rest.tscn" : base.CustomRestSiteAnimPath;
    public override string CustomMerchantAnimPath => Model.Available ? "res://Entelechia/scenes/shop.tscn" : base.CustomMerchantAnimPath;
    public override string CustomCharacterSelectBg => "res://Entelechia/scenes/select_bg.tscn";
    public override float AttackAnimDelay => 0.2f;
    public override string? CustomIconTexturePath => Main.Image("character/icon");
    public override string? CustomIconOutlineTexturePath => Main.Image("character/icon_outline");
    public override string? CustomMapMarkerPath => Main.Image("character/map_marker");
    public override string? CustomCharacterSelectIconPath => Main.Image("character/select");
    public override string? CustomCharacterSelectLockedIconPath => Main.Image("character/select_locked");
    public override CustomEnergyCounter? CustomEnergyCounter =>
        new(static layer => Main.Image($"ui/energy_{layer}"), new Color("4a0716"), new Color("f2b866"));
    public override Control CustomIcon
    {
        get
        {
            var icon = new TextureRect
            {
                Texture = ResourceLoader.Load<Texture2D>(Main.Image("character/icon")),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            icon.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }

    public override Color NameColor => Bone;
    public override CharacterGender Gender => CharacterGender.Feminine;
    public override int StartingHp => 72;
    public override Color EnergyLabelOutlineColor => new("4A0716FF");
    public override Color DialogueColor => new("4A1826");
    public override Color MapDrawingColor => Crimson;
    public override Color RemoteTargetingLineColor => Bone;
    public override Color RemoteTargetingLineOutline => Ink;

    public override CardPoolModel CardPool => ModelDb.CardPool<EntelechiaCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<EntelechiaRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<EntelechiaPotionPool>();

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<StrikeEntelechia>(), ModelDb.Card<StrikeEntelechia>(), ModelDb.Card<StrikeEntelechia>(), ModelDb.Card<StrikeEntelechia>(),
        ModelDb.Card<DefendEntelechia>(), ModelDb.Card<DefendEntelechia>(), ModelDb.Card<DefendEntelechia>(), ModelDb.Card<DefendEntelechia>(),
        ModelDb.Card<BloodPrimer>(), ModelDb.Card<Extract>(),
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<BareSilverChain>()];
}

public sealed class EntelechiaCardPool : CustomCardPoolModel
{
    public override string Title => "entelechia";
    public override Color DeckEntryCardColor => new("8C1D35");
    public override Color EnergyOutlineColor => new("4A0716");
    public override bool IsColorless => false;

    // 绯红卡框
    public override float H => 0.965f;
    public override float S => 0.75f;
    public override float V => 0.62f;

    public override string? BigEnergyIconPath => Main.Image("ui/energy_big");
    public override string? TextEnergyIconPath => Main.Image("ui/energy_text");
}

public sealed class EntelechiaRelicPool : CustomRelicPoolModel
{
    public override Color LabOutlineColor => TheEntelechia.Bone;
    public override string? BigEnergyIconPath => Main.Image("ui/energy_big");
    public override string? TextEnergyIconPath => Main.Image("ui/energy_text");
}

public sealed class EntelechiaPotionPool : CustomPotionPoolModel
{
    public override Color LabOutlineColor => TheEntelechia.Bone;
    public override string? BigEnergyIconPath => Main.Image("ui/energy_big");
    public override string? TextEnergyIconPath => Main.Image("ui/energy_text");
}
