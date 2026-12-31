using Celeste.Mod.Entities;
using ChroniaHelper.Components.Graphical;
using ChroniaHelper.Cores;
using ChroniaHelper.Utils;
using ChroniaHelper.Utils.ChroniaSystem;
using static ChroniaHelper.Cores.ExtendedAttributes;

namespace ChroniaHelper.Entities;

[Tracked]
[CustomEntity("ChroniaHelper/FlagModifier")]
public class FlagModifier : BaseEntity
{
    private class TitleRenderer : Entity
    {
        public TitleRenderer(ActiveFontRenderPack pack)
        {
            Tag = Tags.HUD;
            Depth = int.MinValue;
            Add(pack);
        }
    }

    public static class Mode
    {
        public const int Enable = 0;
        public const int Disable = 1;
        public const int Swap = 2;
    }

    public FlagModifier(EntityData d, Vc2 o) : base(d, o)
    {
        Depth = d.Int("depth", -100);

        flag = d.Attr("flag");
        mode = d.Int("mode", Mode.Enable);
        range = d.Int("range", 32);
        titleDialog = d.Attr("titleDialog");
        offsetY = d.Float("offsetY", -24f);

        Collider = new Hitbox(4f, 4f, -2f, -4f);

        title = new(dynamicTitle)
        {
            RelativePosition = Vc2.Zero,
            Rendering = false,
            Outlined = true
        };
        titleHost = new TitleRenderer(title);
        titleHost.Depth = Depth;

        value = new()
        {
            RelativePosition = Vc2.Zero,
            Rendering = false,
        };
        Add(value);

        value.Main.distance = 0;
        value.Main.segmentOrigin = new Vc2(0.5f, 0f);

        Add(talk = new TalkComponent(new Rectangle(-range / 2, -4, range, 4), 
            new Vc2(0f, d.Float("indicatorY", -20f)), Interact));
        talk.PlayerMustBeFacing = false;
    }

    public string flag;
    public int mode;
    public int range;
    public string titleDialog;
    public float offsetY;

    private TalkComponent talk;
    private ActiveFontRenderPack title;
    private Entity titleHost;
    private SerialImageRenderPack value;

    /// <summary>
    /// The gap in screen pixels between the value and the title
    /// </summary>
    private const float TitleGap = 10f;

    private string dynamicTitle => titleDialog.HasValidContent() ?
        titleDialog.ParseDialogToString() :
        flag;

    public override void Added(Scene scene)
    {
        base.Added(scene);
        scene.Add(titleHost);
    }

    public override void Removed(Scene scene)
    {
        base.Removed(scene);
        scene.Remove(titleHost);
    }

    public override void Update()
    {
        base.Update();

        bool visible = TalkComponent.PlayerOver == talk;
        SetRendering(visible);

        if (visible)
        {
            UpdateDisplay();
        }
    }

    private void UpdateDisplay()
    {
        title.TargetText = dynamicTitle;

        value.RelativePosition = new Vc2(0f, offsetY);
        value.TargetText = SceneAs<Level>().Session.GetFlag(flag) ? "ON" : "OFF";

        value.Main.Measure(value.TargetText, value.TextureSelector);

        Vc2 screenPosition = (Position - SceneAs<Level>().Camera.Position) * Cons.HDScale;
        Vc2 valueScreenPosition = screenPosition + new Vc2(0f, offsetY * Cons.HDScale);

        float valueHalfHeight = value.Main.overallSize.Y * 0.5f;
        float titleHalfHeight = ActiveFont.LineHeight * title.Scale.Y * 0.5f;

        title.OverridePosition = valueScreenPosition
            + new Vc2(0f, -valueHalfHeight - TitleGap - titleHalfHeight);
    }

    private void SetRendering(bool visible)
    {
        title.Rendering = visible;
        value.Rendering = visible;
    }

    private void Interact(Player player)
    {
        Session session = SceneAs<Level>().Session;

        switch (mode)
        {
            case Mode.Enable:
                session.SetFlag(flag, true);
                break;
            case Mode.Disable:
                session.SetFlag(flag, false);
                break;
            case Mode.Swap:
                session.SetFlag(flag, !session.GetFlag(flag));
                break;
        }
    }
}