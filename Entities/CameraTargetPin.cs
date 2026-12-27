using Celeste.Mod.Entities;
using ChroniaHelper.Cores;
using ChroniaHelper.Utils;

namespace ChroniaHelper.Entities;

[Tracked]
[CustomEntity("ChroniaHelper/CameraTargetPin")]
public class CameraTargetPin : Entity
{
    public readonly string pinTag;
    public readonly float cameraOffsetX, cameraOffsetY, cameraZoom;

    public CameraTargetPin(EntityData data, Vc2 offset) : base(data.Position + offset)
    {
        pinTag = data.Attr("pinTag", CameraTargetSystem.DefaultPinTag);
        cameraOffsetX = data.Float("cameraOffsetX", 0f);
        cameraOffsetY = data.Float("cameraOffsetY", 0f);
        cameraZoom = Math.Max(0.0001f, data.Float("cameraZoom", 1f));
    }

    public Vc2 CameraOffset => new Vc2(cameraOffsetX, cameraOffsetY) * new Vc2(48f, 32f);
}
