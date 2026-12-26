using Celeste.Mod.Entities;
using ChroniaHelper.Cores;

namespace ChroniaHelper.Triggers;

[CustomEntity("ChroniaHelper/ClearCameraTargetPinTrigger")]
public class ClearCameraTargetPinTrigger : Trigger
{
    private readonly bool adaptive;

    public ClearCameraTargetPinTrigger(EntityData data, Vc2 offset) : base(data, offset)
    {
        adaptive = data.Bool("adaptive", false);
    }

    public override void OnEnter(Player player)
    {
        base.OnEnter(player);
        if (adaptive)
        {
            CameraTargetSystem.StartAdaptiveClear(this);
        }
        else
        {
            CameraTargetSystem.ClearCameraTarget();
        }
        CameraTargetSystem.Refresh(player);
    }
}
