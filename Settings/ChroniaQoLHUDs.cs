using static ChroniaHelper.Cores.ExtendedAttributes;
using ChroniaHelper.Modules;
using ChroniaHelper.Utils;
using System.Reflection;

namespace ChroniaHelper.Settings;

public static class ChroniaQoLHUDs
{
    public static void Attach(TextMenu menu, int start)
    {
        List<TextMenu.Item> section = new();
        for (int i = start; i < menu.Items.Count; i++)
        {
            section.Add(menu.Items[i]);
        }

        Dictionary<string, TextMenuExt.SubMenu> nodes = new();
        List<TextMenuExt.SubMenu> roots = new();
        List<(TextMenuExt.SubMenu node, TextMenu.Item item)> entries = new();
        int index = -1;

        foreach (PropertyInfo property in typeof(ChroniaHelperSettings).GetProperties())
        {
            string[] path = PathOf(property);
            if (path == null)
            {
                continue;
            }

            string label = LabelOf(property);

            TextMenu.Item item = Extract(section, label);
            if (item == null)
            {
                Explain(property, label);
                continue;
            }

            if (index < 0)
            {
                index = menu.Items.IndexOf(item);
            }

            TextMenuExt.SubMenu node = null;
            for (int depth = 0; depth < path.Length; depth++)
            {
                string key = string.Join("/", path.Take(depth + 1));
                if (!nodes.TryGetValue(key, out TextMenuExt.SubMenu current))
                {
                    current = new TextMenuExt.SubMenu(Clean(path[depth]), false);
                    nodes[key] = current;

                    if (node == null)
                    {
                        roots.Add(current);
                    }
                    else
                    {
                        node.Add(current);
                    }
                }
                node = current;
            }

            entries.Add((node, item));
        }

        if (entries.Count < 1)
        {
            return;
        }

        foreach (TextMenuExt.SubMenu root in roots)
        {
            menu.Insert(index++, root);
        }

        foreach ((TextMenuExt.SubMenu node, TextMenu.Item item) in entries)
        {
            menu.Items.Remove(item);
            node.Items.Add(item);

            if (item is TextMenuExt.SubMenu submenu)
            {
                submenu.Parent = node;
            }
        }

        foreach (TextMenuExt.SubMenu root in roots)
        {
            root.RecalculateSize();
        }

        menu.RecalculateSize();
    }

    private static void Explain(PropertyInfo property, string label)
    {
        Type type = property.PropertyType;

        if (property.GetCustomAttribute<SettingIgnoreAttribute>() != null)
        {
            Log.Warn($"[ChroniaSubMenu] {property.Name} is marked [SettingIgnore], there is no entry to move.");
        }
        else if (IsSettingsContainer(type) && type.GetCustomAttribute<SettingSubMenuAttribute>() == null)
        {
            Log.Warn($"[ChroniaSubMenu] {property.Name} generated no entry: a settings class needs [SettingSubMenu] to become a submenu.");
        }
        else
        {
            Log.Warn($"[ChroniaSubMenu] no entry found for {property.Name}, expected label \"{label}\".");
        }
    }

    private static bool IsSettingsContainer(Type type)
    {
        return type != typeof(bool) && type != typeof(int) && type != typeof(float) && type != typeof(string) && !type.IsEnum;
    }

    private static string[] PathOf(PropertyInfo property)
    {
        return property.GetCustomAttribute<ChroniaSubMenuAttribute>()?.Path
            ?? property.PropertyType.GetCustomAttribute<ChroniaSubMenuAttribute>()?.Path;
    }

    private static string LabelOf(PropertyInfo property)
    {
        string key = property.GetCustomAttribute<SettingNameAttribute>()?.Name
            ?? SettingsPrefix + property.Name.ToLowerInvariant();

        return Celeste.Mod.Extensions.DialogCleanOrNull(key) ?? Celeste.Mod.Extensions.SpacedPascalCase(property.Name);
    }

    private static string LabelOf(TextMenu.Item item)
    {
        return item switch
        {
            TextMenuExt.SubMenu submenu => submenu.Label,
            TextMenuExt.ButtonExt button => button.Label,
            TextMenu.Button button => button.Label,
            TextMenuExt.IntSlider slider => slider.Label,
            TextMenu.OnOff onOff => onOff.Label,
            TextMenu.Slider slider => slider.Label,
            TextMenu.Option<bool> option => option.Label,
            TextMenu.Option<int> option => option.Label,
            TextMenu.Option<string> option => option.Label,
            TextMenu.Option<float> option => option.Label,
            _ => null
        };
    }

    private static TextMenu.Item Extract(List<TextMenu.Item> section, string label)
    {
        if (label == null)
        {
            return null;
        }

        for (int i = 0; i < section.Count; i++)
        {
            if (LabelOf(section[i]) == label)
            {
                TextMenu.Item item = section[i];
                section.RemoveAt(i);
                return item;
            }
        }

        return null;
    }

    private static string Clean(string id)
    {
        return Celeste.Mod.Extensions.DialogCleanOrNull(id) ?? id;
    }

    private static string SettingsPrefix
    {
        get
        {
            string name = typeof(ChroniaHelperSettings).Name.ToLowerInvariant();

            if (name.EndsWith("settings"))
            {
                name = name.Substring(0, name.Length - 8);
            }

            return "modoptions_" + name + "_";
        }
    }
}
