using Celeste.Mod.Entities;
using ChroniaHelper.Components;
using ChroniaHelper.Cores;
using ChroniaHelper.Utils;
using static ChroniaHelper.Cores.ExtendedAttributes;
using Credits = ChroniaHelper.Cores.ExtendedAttributes.Credits;

namespace ChroniaHelper.Entities;

/// <summary>
/// 按 flag 静音当前房间的雷电环境音。填充 AudioPlayingClass 时改为静音该类实体的音频。
/// flag 留空表示始终静音。
/// </summary>
[Credits("Original code from VivHelper")]
[Tracked]
[CustomEntity("ChroniaHelper/LightningMuter")]
public class LightningMuter : Entity
{
    private string flag;

    private string audioPlayingClass;

    private LightningRenderer renderer;

    private EntityMuterComponent component;

    private bool muted;

    public LightningMuter(EntityData data, Vector2 offset) : base(data.Position + offset)
    {
        Depth = 1000000000;

        flag = data.Attr("flag", "LightningMuter");
        audioPlayingClass = data.Attr("AudioPlayingClass", "");
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);

        if (string.IsNullOrWhiteSpace(audioPlayingClass))
        {
            renderer = scene.Tracker.GetEntity<LightningRenderer>();
            return;
        }

        if (TypeUtils.TryGetType(audioPlayingClass, out Type type))
        {
            Entity target = scene.Entities.FirstOrDefault(entity => entity != null && entity.GetType() == type);
            if (target != null && target.Get<EntityMuterComponent>() == null)
            {
                target.Add(component = new EntityMuterComponent(flag));
            }
        }
    }

    public override void Update()
    {
        base.Update();

        renderer ??= Scene?.Tracker.GetEntity<LightningRenderer>();
        if (renderer?.Scene == null)
        {
            return;
        }

        bool mute = string.IsNullOrWhiteSpace(flag) || (SceneAs<Level>()?.Session?.GetFlag(flag) ?? false);
        if (muted == mute)
        {
            return;
        }

        muted = mute;
        if (mute)
        {
            renderer.StopAmbience();
        }
        else
        {
            renderer.StartAmbience();
        }
    }

    public override void Removed(Scene scene)
    {
        base.Removed(scene);

        if (component != null)
        {
            component.Entity?.Remove(component);
            component = null;
        }

        renderer = null;
    }
}
