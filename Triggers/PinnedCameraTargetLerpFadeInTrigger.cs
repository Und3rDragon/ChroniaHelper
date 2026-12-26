using Celeste.Mod.Entities;
using ChroniaHelper.Cores;

namespace ChroniaHelper.Triggers;

[CustomEntity("ChroniaHelper/PinnedCameraTargetLerpFadeInTrigger")]
public class PinnedCameraTargetLerpFadeInTrigger : Trigger
{
    private readonly string pinTag;
    private readonly float lerpStart, lerpEnd;
    private readonly PositionModes positionMode;
    private readonly bool stopPinningWhenLeave;

    public PinnedCameraTargetLerpFadeInTrigger(EntityData data, Vc2 offset) : base(data, offset)
    {
        pinTag = data.Attr("pinTag", CameraTargetSystem.DefaultPinTag);
        lerpStart = data.Float("lerpStart", 0f);
        lerpEnd = data.Float("lerpEnd", 1f);
        positionMode = data.Enum("positionMode", PositionModes.NoEffect);
        stopPinningWhenLeave = data.Bool("stopPinningWhenLeave", true);
    }

    private float CurrentLerp(Player player)
    {
        return MathHelper.Lerp(lerpStart, lerpEnd, GetPositionLerp(player, positionMode));
    }

    public override void OnEnter(Player player)
    {
        base.OnEnter(player);
        CameraTargetSystem.SetCameraTarget(this, pinTag, CurrentLerp(player));
        CameraTargetSystem.Refresh(player);
    }

    public override void OnStay(Player player)
    {
        base.OnStay(player);
        CameraTargetSystem.SetCameraTarget(this, pinTag, CurrentLerp(player));
        CameraTargetSystem.Refresh(player);
    }

    public override void OnLeave(Player player)
    {
        base.OnLeave(player);
        if (stopPinningWhenLeave && CameraTargetSystem.ClearIfOwner(this))
        {
            CameraTargetSystem.Refresh(player);
        }
    }

    public override void Removed(Scene scene)
    {
        base.Removed(scene);
        if (stopPinningWhenLeave)
        {
            CameraTargetSystem.ClearIfOwner(this);
        }
    }

    public override void SceneEnd(Scene scene)
    {
        base.SceneEnd(scene);
        if (stopPinningWhenLeave)
        {
            CameraTargetSystem.ClearIfOwner(this);
        }
    }
}
