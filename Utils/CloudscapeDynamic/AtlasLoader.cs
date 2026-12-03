using System.Xml;

namespace ChroniaHelper.Utils.CloudscapeDynamic;

public static class AtlasLoader
{
    /// <summary>
    /// 创建一个不包含任何贴图源的空白图集，用于从文本加载图集数据。
    /// </summary>
    public static Atlas CreateEmptyAtlas()
    {
        return new() { Sources = new() };
    }

    /// <summary>
    /// 从 Mod 内的 atlas.xml 加载图集。
    /// </summary>
    /// <param name="path">图集 xml 的虚拟路径，不带扩展名</param>
    public static Atlas LoadAtlasFromMod(string path)
    {
        Atlas atlas = CreateEmptyAtlas();

        if (!Everest.Content.Map.TryGetValue(path, out ModAsset asset))
            throw new Exception($"Could not find mod asset with path '{path}'!");

        XmlDocument xml = new();
        xml.Load(asset.Stream);
        atlas.LoadXmlData(xml, Path.GetDirectoryName(path));

        return atlas;
    }

    /// <summary>
    /// 将 atlas.xml 的节点内容读入图集，贴图路径相对于 <paramref name="directory"/>。
    /// </summary>
    /// <param name="atlas">空图集</param>
    /// <param name="xml">图集 xml 文档</param>
    /// <param name="directory">贴图所在目录的虚拟路径</param>
    public static void LoadXmlData(this Atlas atlas, XmlDocument xml, string directory)
    {
        foreach (XmlElement tex in xml["atlas"])
        {
            string sourcePath = Path.Combine(directory, tex.GetAttribute("n")).Replace('\\', '/');

            if (!Everest.Content.Map.TryGetValue(sourcePath, out ModAsset asset))
                throw new Exception($"Could not find atlas source image at '{sourcePath}'!");

            VirtualTexture virtualTexture = VirtualContent.CreateTexture(asset);
            MTexture source = new(virtualTexture)
            {
                Atlas = atlas
            };
            atlas.Sources.Add(virtualTexture);

            foreach (XmlElement img in tex)
            {
                string name = img.Attr("n");
                int x = img.AttrInt("x");
                int y = img.AttrInt("y");
                int w = img.AttrInt("w");
                int h = img.AttrInt("h");
                Rectangle rect = new(x, y, w, h);

                if (img.HasAttr("fx"))
                {
                    int fx = img.AttrInt("fx");
                    int fy = img.AttrInt("fy");
                    int fw = img.AttrInt("fw");
                    int fh = img.AttrInt("fh");
                    atlas.Textures[name] = new(source, name, rect, new Vector2(-fx, -fy), fw, fh);
                }
                else
                    atlas.Textures[name] = new(source, name, rect);
            }
        }
    }
}
