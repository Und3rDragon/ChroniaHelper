using System.Reflection;
using Microsoft.Xna.Framework.Input;

namespace ChroniaHelper.Settings;

/// <summary>
/// 子菜单内的按键绑定：Everest 只为设置类顶层的 ButtonBinding 生成「键盘配置 / 手柄配置」入口，
/// 嵌套进 [SettingSubMenu] 的绑定是哑字段。这里补两件事：
/// 初始化这些绑定（OnInputInitialize 时调用），以及在该子菜单里挂出同样两行入口，
/// 打开的是 Everest 自己的按键配置界面（只是把范围限定到这个子菜单的绑定）。
/// </summary>
public static class SubMenuBindings
{
    private static readonly HashSet<TextMenuExt.SubMenu> attached = new();

    // 启动时初始化所有绑定（含子菜单里的），否则 .Pressed 没有 VirtualButton 可用
    public static void Initialize(object settings)
    {
        foreach ((object owner, PropertyInfo property) in BindingProperties(settings))
        {
            EnsureBinding(owner, property);
        }
    }

    // 把该子菜单里的绑定汇成「键盘配置 / 手柄配置」两行，点开是 Everest 那套配置界面
    public static void Attach(TextMenuExt.SubMenu menu, object owner)
    {
        if (!attached.Add(menu))
        {
            return;
        }

        List<(string label, PropertyInfo property)> properties = new();
        foreach (PropertyInfo property in owner.GetType().GetProperties())
        {
            if (typeof(ButtonBinding).IsAssignableFrom(property.PropertyType))
            {
                properties.Add((Name(property), property));
            }
        }

        if (properties.Count < 1)
        {
            return;
        }

        TextMenu.Button keyboard = new TextMenu.Button(Dialog("options_keyconfig", "Keyboard Config"));
        keyboard.Pressed(() => Open(menu, owner, properties, false));

        TextMenu.Button gamepad = new TextMenu.Button(Dialog("options_btnconfig", "Gamepad Config"));
        gamepad.Pressed(() => Open(menu, owner, properties, true));

        menu.Add(keyboard);
        menu.Add(gamepad);
    }

    // 打开配置界面：交出当前子菜单的焦点，关闭时还回来（层级靠 Focused 链，不能动根层）
    private static void Open(TextMenuExt.SubMenu menu, object owner, List<(string label, PropertyInfo property)> properties, bool gamepad)
    {
        if (Engine.Scene == null)
        {
            return;
        }

        List<(string label, ButtonBinding binding, DefaultButtonBindingAttribute defaults)> entries = new();
        foreach ((string label, PropertyInfo property) in properties)
        {
            entries.Add((label, EnsureBinding(owner, property), property.GetCustomAttribute<DefaultButtonBindingAttribute>()));
        }

        TextMenu ui = gamepad
            ? new ScopedButtonConfigUI(ChroniaHelperModule.Instance, entries)
            : new ScopedKeyboardConfigUI(ChroniaHelperModule.Instance, entries);

        ui.OnClose += () => menu.Focused = true;

        menu.Focused = false;
        Engine.Scene.Add(ui);
        Engine.Scene.OnEndOfFrame += () => Engine.Scene.Entities.UpdateLists();
    }

    // 绑定必须自己补 ButtonBinding 与 VirtualButton，嵌套绑定 Everest 不会处理
    private static ButtonBinding EnsureBinding(object owner, PropertyInfo property)
    {
        if (property.GetValue(owner) is ButtonBinding existing && existing.Button != null)
        {
            return existing;
        }

        bool created = property.GetValue(owner) is not ButtonBinding;
        ButtonBinding binding = property.GetValue(owner) as ButtonBinding ?? new ButtonBinding();
        DefaultButtonBindingAttribute attribute = property.GetCustomAttribute<DefaultButtonBindingAttribute>();

        if (created && attribute != null)
        {
            if (attribute.Button != 0)
            {
                binding.Binding.Add(attribute.Button);
            }

            if (attribute.Key != Keys.None)
            {
                binding.Binding.Add(attribute.Key);
            }

            if (attribute.Buttons != null)
            {
                foreach (Buttons button in attribute.Buttons)
                {
                    if (button != 0)
                    {
                        binding.Binding.Add(button);
                    }
                }
            }

            if (attribute.Keys != null)
            {
                foreach (Keys key in attribute.Keys)
                {
                    if (key != Keys.None)
                    {
                        binding.Binding.Add(key);
                    }
                }
            }
        }

        binding.Button = new VirtualButton(binding.Binding, Input.Gamepad, 0.08f, 0.2f);
        binding.Button.AutoConsumeBuffer = true;

        property.SetValue(owner, binding);
        return binding;
    }

    // 行名：优先 [SettingName] 的对话键，否则属性名的空格化写法
    private static string Name(PropertyInfo property)
    {
        string key = property.GetCustomAttribute<SettingNameAttribute>()?.Name;

        return key != null ? Dialog(key, property.Name.SpacedPascalCase()) : property.Name.SpacedPascalCase();
    }

    private static string Dialog(string key, string fallback)
    {
        return Extensions.DialogCleanOrNull(key) ?? fallback;
    }

    // 递归找出设置树里所有的 ButtonBinding 属性（含 [SettingSubMenu] 子类）
    private static IEnumerable<(object owner, PropertyInfo property)> BindingProperties(object settings)
    {
        if (settings == null)
        {
            yield break;
        }

        foreach (PropertyInfo property in settings.GetType().GetProperties())
        {
            if (typeof(ButtonBinding).IsAssignableFrom(property.PropertyType))
            {
                yield return (settings, property);
                continue;
            }

            if (property.PropertyType.GetCustomAttribute<SettingSubMenuAttribute>() == null || !property.CanRead)
            {
                continue;
            }

            object nested = property.GetValue(settings);
            if (nested == null)
            {
                continue;
            }

            foreach ((object owner, PropertyInfo nestedProperty) in BindingProperties(nested))
            {
                yield return (owner, nestedProperty);
            }
        }
    }

    // 限定到某个子菜单的键盘配置界面：复用 Everest 的行（含按键图标与捕获）
    private class ScopedKeyboardConfigUI : ModuleSettingsKeyboardConfigUI
    {
        private readonly List<(string label, ButtonBinding binding, DefaultButtonBindingAttribute defaults)> entries;

        public ScopedKeyboardConfigUI(EverestModule module,
            List<(string label, ButtonBinding binding, DefaultButtonBindingAttribute defaults)> entries)
            : base(module)
        {
            this.entries = entries;
            Reload();
        }

        public override void Reload(int index = -1)
        {
            base.Reload(index);

            if (entries == null || Items.Count < 1)
            {
                return;
            }

            // 基类已经把标题/说明/重置按钮铺好，这里把绑定行插到重置按钮之前
            TextMenu.Item reset = Items[Items.Count - 1];
            Items.Remove(reset);

            Bindings.Clear();

            foreach ((string label, ButtonBinding binding, DefaultButtonBindingAttribute defaults) in entries)
            {
                Bindings.Add(new ButtonBindingEntry(binding, defaults));
                AddMapForceLabel(label, binding.Binding);
            }

            Items.Add(reset);
        }
    }

    // 限定到某个子菜单的手柄配置界面
    private class ScopedButtonConfigUI : ModuleSettingsButtonConfigUI
    {
        private readonly List<(string label, ButtonBinding binding, DefaultButtonBindingAttribute defaults)> entries;

        public ScopedButtonConfigUI(EverestModule module,
            List<(string label, ButtonBinding binding, DefaultButtonBindingAttribute defaults)> entries)
            : base(module)
        {
            this.entries = entries;
            Reload();
        }

        public override void Reload(int index = -1)
        {
            base.Reload(index);

            if (entries == null || Items.Count < 1)
            {
                return;
            }

            TextMenu.Item reset = Items[Items.Count - 1];
            Items.Remove(reset);

            Bindings.Clear();

            foreach ((string label, ButtonBinding binding, DefaultButtonBindingAttribute defaults) in entries)
            {
                Bindings.Add(new ButtonBindingEntry(binding, defaults));
                AddMapForceLabel(label, binding.Binding);
            }

            Items.Add(reset);
        }
    }
}
