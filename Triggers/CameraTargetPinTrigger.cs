using Celeste.Mod.Entities;
using ChroniaHelper.Cores;

namespace ChroniaHelper.Triggers;

[CustomEntity("ChroniaHelper/CameraTargetPinTrigger")]
public class CameraTargetPinTrigger : Trigger
{
    private readonly string pinTag;
    private readonly float lerp;
    private readonly bool adaptive;

    public CameraTargetPinTrigger(EntityData data, Vc2 offset) : base(data, offset)
    {
        pinTag = data.Attr("pinTag", CameraTargetSystem.DefaultPinTag);
        lerp = data.Float("lerp", 1f);
        adaptive = data.Bool("adaptive", false);
    }

    public override void OnEnter(Player player)
    {
        base.OnEnter(player);
        if (adaptive)
        {
            CameraTargetSystem.StartAdaptiveImmediateLerp(this, pinTag, lerp);
        }
        else
        {
            CameraTargetSystem.SetCameraTarget(this, pinTag, lerp);
        }
        CameraTargetSystem.Refresh(player);
    }
}
