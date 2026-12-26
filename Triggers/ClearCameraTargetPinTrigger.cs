using Celeste.Mod.Entities;
using ChroniaHelper.Cores;

namespace ChroniaHelper.Triggers;

[CustomEntity("ChroniaHelper/ClearCameraTargetPinTrigger")]
public class ClearCameraTargetPinTrigger : Trigger
{
    public ClearCameraTargetPinTrigger(EntityData data, Vc2 offset) : base(data, offset)
    {
    }

    public override void OnEnter(Player player)
    {
        base.OnEnter(player);
        CameraTargetSystem.ClearCameraTarget();
        CameraTargetSystem.Refresh(player);
    }
}
