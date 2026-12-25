using Celeste.Mod.Backdrops;
using ChroniaHelper.Cores.Graphical;
using ChroniaHelper.Utils;
using ChroniaHelper.Utils.ChroniaSystem;

namespace ChroniaHelper.Effects;

[CustomBackdrop("ChroniaHelper/DisplayFontRenderer")]
public class DisplayFontRenderer : Backdrop
{
    private readonly SerialImageGroup renderer;
    private readonly string content;
    private readonly string reference;
    private readonly CColor fontColor;
    private readonly float alpha;

    public DisplayFontRenderer(BinaryPacker.Element data)
    {
        Prm.SerialImageTemplate template = new();
        template.renderMode = data.AttrInt("renderMode", 0);
        template.origin = new Vc2(data.AttrFloat("lineOriginX", 0.5f), data.AttrFloat("lineOriginY", 0.5f));
        template.segmentOrigin = new Vc2(data.AttrFloat("letterOriginX", 0f), data.AttrFloat("letterOriginY", 0f));
        template.distance = data.AttrFloat("letterDistance", 0f) * Cons.HDScale;
        fontColor = new(data.Attr("fontColor", "ffffff"));
        template.color = fontColor;

        renderer = new SerialImageGroup(template, data.Attr("textures", Cons.DefaultDisplayerFontPath).Split(',', StringSplitOptions.TrimEntries));
        renderer.groupOrigin = new Vc2(data.AttrFloat("overallOriginX", 0.5f), data.AttrFloat("overallOriginY", 0.5f));
        renderer.memberDistance = data.AttrFloat("lineDistance", 2f) * Cons.HDScale;
        string[] _scales = data.Attr("scale", "1").Split(',', StringSplitOptions.TrimEntries);
        foreach (var scale in _scales)
        {
            renderer.scales.Add(scale.Parse(1f) * Cons.HDScale);
        }

        content = data.Attr("dialogID", "");
        reference = data.Attr("characterReference", Cons.DisplayFontsReference);
        alpha = data.AttrFloat("alpha", 1f);
    }

    private List<string> ParseRenderTarget()
    {
        string text = content.ParseDialogToString(Languages.English);
        bool isLiteral = content.Length >= 2 && content.StartsWith("\"") && content.EndsWith("\"");
        bool isKeystring = content.StartsWith("#");
        if (isLiteral)
        {
            text = content.Substring(1, content.Length - 2);
        }
        else if (isKeystring)
        {
            text = Md.Session.keystrings.GetValueOrDefault(content.Substring(1), "");
        }

        var lines = text.Split(new char[] { '\n', '\r' }, StringSplitOptions.TrimEntries);
        var result = new List<string>();
        foreach (string line in lines)
        {
            string trimmed = line.Trim();
            if (!string.IsNullOrEmpty(trimmed))
            {
                result.Add(trimmed);
            }
        }
        return result;
    }

    private int Reflection(char c)
    {
        return reference.Contains(c) ? reference.IndexOf(c) : reference.IndexOf(" ");
    }

    public void RenderHD(Level level)
    {
        if (alpha <= 0f || string.IsNullOrEmpty(content))
        {
            return;
        }

        List<string> lines = ParseRenderTarget();
        if (lines.Count == 0)
        {
            return;
        }

        renderer.template.color = new CColor(fontColor.color, fontColor.alpha * alpha);
        Vc2 position = ((Position - level.Camera.Position * Scroll) * Cons.HDScale).Floor();
        renderer.Render(lines, Reflection, position);
    }
}
