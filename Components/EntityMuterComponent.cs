using ChroniaHelper.Cores;
using FMOD.Studio;
using static ChroniaHelper.Cores.ExtendedAttributes;

namespace ChroniaHelper.Components;

/// <summary>
/// 让挂载该组件的实体不再发出声音。flag 为空时始终静音，否则在 flag 成立时静音。
/// </summary>
[Tracked(false)]
public class EntityMuterComponent : BaseComponent
{
    #region 静态钩子

    private const string MutePath = "event:/none";

    private static Entity currentSpeaker;

    [SelectiveLoadHook]
    public static void Load()
    {
        On.Celeste.SoundSource.Update += SoundSourceUpdate;
        On.Celeste.Audio.CreateInstance += AudioCreateInstance;
    }

    [SelectiveUnloadHook]
    public static void Unload()
    {
        On.Celeste.SoundSource.Update -= SoundSourceUpdate;
        On.Celeste.Audio.CreateInstance -= AudioCreateInstance;
        currentSpeaker = null;
    }

    private static EventInstance AudioCreateInstance(On.Celeste.Audio.orig_CreateInstance orig, string path, Vector2? position)
    {
        if (path == null)
        {
            return orig(path, position);
        }

        return orig(IsMuted(currentSpeaker) ? MutePath : path, position);
    }

    private static void SoundSourceUpdate(On.Celeste.SoundSource.orig_Update orig, SoundSource self)
    {
        EntityMuterComponent component = self.Entity?.Get<EntityMuterComponent>();
        if (component == null)
        {
            orig(self);
            return;
        }

        EventInstance instance = self.instance;
        if (instance != null && instance.getVolume(out _, out float volume) == FMOD.RESULT.OK)
        {
            if (component.Muted)
            {
                if (volume != 0f)
                {
                    instance.setVolume(0f);
                }
            }
            else if (volume == 0f)
            {
                instance.setVolume(1f);
            }
        }

        orig(self);
    }

    private static bool IsMuted(Entity entity)
    {
        return entity?.Get<EntityMuterComponent>() is { } component && component.Muted;
    }

    #endregion

    /// <summary>
    /// 静音条件，为空表示始终静音。
    /// </summary>
    public string flag;

    private Dictionary<PlayerCollider, Action<Player>> wrappedColliders = new();

    public EntityMuterComponent(string flag = null) : base(true, false)
    {
        this.flag = flag;
        Ldm.LoadHookWithMethod(this, Load);
    }

    public bool Muted => string.IsNullOrWhiteSpace(flag) || (Entity?.SceneAs<Level>()?.Session?.GetFlag(flag) ?? false);

    public override void Added(Entity entity)
    {
        base.Added(entity);
        entity.PreUpdate += EntityPreUpdate;
        entity.PostUpdate += EntityPostUpdate;

        foreach (Component component in entity.Components)
        {
            if (component is not PlayerCollider collider || collider.OnCollide == null)
            {
                continue;
            }

            Action<Player> original = collider.OnCollide;
            wrappedColliders[collider] = original;
            collider.OnCollide = player => WrapCollide(entity, original, player);
        }
    }

    public override void Removed(Entity entity)
    {
        entity.PreUpdate -= EntityPreUpdate;
        entity.PostUpdate -= EntityPostUpdate;

        foreach (KeyValuePair<PlayerCollider, Action<Player>> pair in wrappedColliders)
        {
            pair.Key.OnCollide = pair.Value;
        }

        wrappedColliders.Clear();

        if (currentSpeaker == entity)
        {
            currentSpeaker = null;
        }

        base.Removed(entity);
    }

    private void EntityPreUpdate(Entity entity)
    {
        currentSpeaker = entity;
    }

    private void EntityPostUpdate(Entity entity)
    {
        if (currentSpeaker == entity)
        {
            currentSpeaker = null;
        }
    }

    private static void WrapCollide(Entity entity, Action<Player> original, Player player)
    {
        Entity previous = currentSpeaker;
        currentSpeaker = entity;

        try
        {
            original(player);
        }
        finally
        {
            currentSpeaker = previous;
        }
    }
}
