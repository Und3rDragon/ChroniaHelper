using Celeste.Mod.Entities;
using ChroniaHelper.Components;
using ChroniaHelper.Cores;
using ChroniaHelper.Utils;
using static ChroniaHelper.Cores.ExtendedAttributes;
using Credits = ChroniaHelper.Cores.ExtendedAttributes.Credits;

namespace ChroniaHelper.Entities;

/// <summary>
/// 让碰撞框内指定类型的实体不再发出声音。Types 为空时匹配全部实体，
/// 以 <c>*</c> 开头表示匹配该类型及其子类，多条用逗号分隔。
/// </summary>
[Credits("Original code from VivHelper")]
[Tracked]
[CustomEntity("ChroniaHelper/EntityMuter")]
public class EntityMuter : Entity, IPostAwake
{
    public List<Type> Types;

    public List<Type> assignableTypes;

    /// <summary>
    /// 是否作用于碰撞框内的全部匹配实体，关闭时只作用于第一个匹配的实体。
    /// </summary>
    public bool all;

    public EntityMuter(EntityData data, Vector2 offset) : base(data.Position + offset)
    {
        Collidable = false;
        Collider = new Hitbox(data.Width, data.Height);
        Depth = int.MinValue;

        all = data.Bool("all", true);

        Types = new List<Type>();
        assignableTypes = new List<Type>();
        TypeUtils.AppendTypesToList(data.Attr("Types", ""), ref Types, ref assignableTypes);
    }

    public void PostAwake(Scene scene)
    {
        foreach (Entity entity in scene.Entities.ToList())
        {
            if (entity == this || entity.Collider == null)
            {
                continue;
            }

            bool collidable = entity.Collidable;
            entity.Collidable = true;
            bool overlapping = Collide.Check(this, entity);
            entity.Collidable = collidable;

            if (!overlapping || !TypeUtils.MatchTypeFromTypeSet(entity.GetType(), Types, assignableTypes))
            {
                continue;
            }

            if (entity.Get<EntityMuterComponent>() == null)
            {
                entity.Add(new EntityMuterComponent());
            }

            if (!all)
            {
                break;
            }
        }

        RemoveSelf();
    }
}
