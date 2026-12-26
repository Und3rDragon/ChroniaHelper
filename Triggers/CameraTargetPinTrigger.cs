using Celeste.Mod.Entities;
using ChroniaHelper.Cores;

namespace ChroniaHelper.Triggers;

[CustomEntity("ChroniaHelper/CameraTargetPinTrigger")]
public class CameraTargetPinTrigger : Trigger
{
    private readonly string pinTag;
    private readonly float lerp;

    public CameraTargetPinTrigger(EntityData data, Vc2 offset) : base(data, offset)
    {
        pinTag = data.Attr("pinTag", CameraTargetSystem.DefaultPinTag);
        lerp = data.Float("lerp", 1f);
    }

    public override void OnEnter(Player player)
    {
        base.OnEnter(player);
        CameraTargetSystem.SetCameraTarget(this, pinTag, lerp);
        CameraTargetSystem.Refresh(player);
    }
}
