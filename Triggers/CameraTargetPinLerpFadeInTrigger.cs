using Celeste.Mod.Entities;
using ChroniaHelper.Cores;

namespace ChroniaHelper.Triggers;

[CustomEntity("ChroniaHelper/CameraTargetPinLerpFadeInTrigger")]
public class CameraTargetPinLerpFadeInTrigger : Trigger
{
    private readonly string pinTag;
    private readonly float lerpStart, lerpEnd;
    private readonly PositionModes positionMode;
    private readonly bool stopPinningWhenLeave;
    private readonly bool adaptive;

    public CameraTargetPinLerpFadeInTrigger(EntityData data, Vc2 offset) : base(data, offset)
    {
        pinTag = data.Attr("pinTag", CameraTargetSystem.DefaultPinTag);
        lerpStart = data.Float("lerpStart", 0f);
        lerpEnd = data.Float("lerpEnd", 1f);
        positionMode = data.Enum("positionMode", PositionModes.NoEffect);
        stopPinningWhenLeave = data.Bool("stopPinningWhenLeave", true);
        adaptive = data.Bool("adaptive", false);
    }

    private float CurrentProgress(Player player)
    {
        return GetPositionLerp(player, positionMode);
    }

    private float CurrentLerp(Player player)
    {
        return MathHelper.Lerp(lerpStart, lerpEnd, CurrentProgress(player));
    }

    public override void OnEnter(Player player)
    {
        base.OnEnter(player);
        if (adaptive)
        {
            CameraTargetSystem.StartAdaptiveLerp(this, pinTag, lerpStart, lerpEnd, CurrentProgress(player));
        }
        else
        {
            CameraTargetSystem.SetCameraTarget(this, pinTag, CurrentLerp(player));
        }
        CameraTargetSystem.Refresh(player);
    }

    public override void OnStay(Player player)
    {
        base.OnStay(player);
        if (adaptive)
        {
            CameraTargetSystem.UpdateAdaptiveProgress(this, CurrentProgress(player));
        }
        else
        {
            CameraTargetSystem.SetCameraTarget(this, pinTag, CurrentLerp(player));
        }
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
