using Celeste.Mod.Entities;
using ChroniaHelper.Cores;
using ChroniaHelper.Utils;

namespace ChroniaHelper.Triggers;

[CustomEntity("ChroniaHelper/CameraTargetPinLerpFadeTimeTrigger")]
public class CameraTargetPinLerpFadeTimeTrigger : Trigger
{
    private readonly string pinTag;
    private readonly float lerpStart, lerpEnd, duration;
    private readonly Ease.Easer easing;
    private readonly bool adaptive;

    public CameraTargetPinLerpFadeTimeTrigger(EntityData data, Vc2 offset) : base(data, offset)
    {
        pinTag = data.Attr("pinTag", CameraTargetSystem.DefaultPinTag);
        lerpStart = data.Float("lerpStart", 0f);
        lerpEnd = data.Float("lerpEnd", 1f);
        duration = data.Float("duration", 1f);
        easing = CameraTargetSystem.ResolveEase(data.Enum("easing", EaseMode.Linear));
        adaptive = data.Bool("adaptive", false);
    }

    public override void OnEnter(Player player)
    {
        base.OnEnter(player);
        if (adaptive)
        {
            CameraTargetSystem.StartAdaptiveTimedLerp(this, pinTag, lerpStart, lerpEnd, duration, easing);
        }
        else
        {
            CameraTargetSystem.StartTimedLerp(this, pinTag, lerpStart, lerpEnd, duration, easing);
        }
        CameraTargetSystem.Refresh(player);
    }
}
