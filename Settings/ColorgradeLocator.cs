using ChroniaHelper.Utils;
using Microsoft.Xna.Framework.Graphics;

namespace ChroniaHelper.Settings;

public static class ColorgradeLocator
{
    public const string VanillaGroup = "Celeste";

    private const string Folder = "Graphics/ColorGrading";

    public static TextMenuExt.SubMenu CreateMenu()
    {
        TextMenuExt.SubMenu root = new(Celeste.Mod.Extensions.DialogClean("ChroniaHelper_colorgradeLocator"), false);

        foreach (KeyValuePair<string, List<string>> group in CollectColorgrades()
            .OrderBy(g => g.Key == VanillaGroup ? 0 : 1)
            .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            TextMenuExt.SubMenu mod = new(group.Key, false);

            foreach (string name in group.Value)
            {
                string colorgrade = name;

                TextMenu.Button item = new(colorgrade);
                item.OnPressed = () =>
                {
                    TextInput.SetClipboardText(colorgrade);
                    Audio.Play("event:/ui/main/button_select");
                };

                mod.Add(item);
            }

            root.Add(mod);
        }

        return root;
    }

    private static Dictionary<string, List<string>> CollectColorgrades()
    {
        Dictionary<string, List<string>> groups = new();
        if (GFX.ColorGrades == null)
        {
            return groups;
        }

        Dictionary<string, string> owners = new();
        LoopThroughAssets(Everest.Content.Get(Folder, includeDirs: true), owners);

        foreach (string key in GFX.ColorGrades.Textures.Keys)
        {
            string group = owners.TryGetValue(key, out string owner) ? owner : VanillaGroup;

            if (!groups.TryGetValue(group, out List<string> list))
            {
                groups[group] = list = new();
            }
            list.Add(key);
        }

        foreach (List<string> list in groups.Values)
        {
            list.Sort(StringComparer.OrdinalIgnoreCase);
        }

        return groups;
    }

    private static void LoopThroughAssets(ModAsset asset, Dictionary<string, string> owners)
    {
        if (asset == null)
        {
            return;
        }

        foreach (ModAsset child in asset.Children)
        {
            if (child.Type == typeof(AssetTypeDirectory))
            {
                LoopThroughAssets(child, owners);
            }
            else if (child.Type == typeof(Texture2D) && child.PathVirtual.StartsWith(Folder))
            {
                owners[child.PathVirtual.Substring(Folder.Length + 1)] = CreateDescriptions(child.Source);
            }
        }
    }

    private static string CreateDescriptions(ModContent source)
    {
        if (source == null)
        {
            return VanillaGroup;
        }

        string name = source.Mod?.Name;
        if (string.IsNullOrWhiteSpace(name))
        {
            name = source.Name;
        }
        if (string.IsNullOrWhiteSpace(name))
        {
            name = "Unknown";
        }

        string path = source switch
        {
            ZipModContent zip => Path.GetFileName(zip.Path),
            FileSystemModContent dir => GetRelativePath(dir.Path),
            _ => null
        };

        return string.IsNullOrEmpty(path) ? name : $"{name}({path})";
    }

    private static string GetRelativePath(string path)
    {
        try
        {
            return Path.GetRelativePath(Everest.PathGame, path).Replace('\\', '/');
        }
        catch (Exception e)
        {
            Log.Info($"[Colorgrade Locator] {e}");
            return Path.GetFileName(path);
        }
    }
}
