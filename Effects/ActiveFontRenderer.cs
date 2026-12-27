using Celeste.Mod.Backdrops;
using ChroniaHelper.Components;
using ChroniaHelper.Utils;
using ChroniaHelper.Utils.ChroniaSystem;

namespace ChroniaHelper.Effects;

[CustomBackdrop("ChroniaHelper/ActiveFontRenderer")]
public class ActiveFontRenderer : Backdrop
{
    private readonly string dialog;
    private readonly List<SelectiveSlider> scales = new();
    private readonly Dictionary<Language, List<SelectiveSlider>> languageScales = new();
    private readonly CColor fontColor;
    private readonly CColor outlineColor;
    private readonly float outlineThickness;
    private readonly float alpha;
    private readonly Vc2 origin;

    public ActiveFontRenderer(BinaryPacker.Element data)
    {
        dialog = data.Attr("dialogID", "");
        alpha = data.AttrFloat("alpha", 1f);

        var _scales = data.Attr("Scale", "1").Split(',', StringSplitOptions.TrimEntries);
        if (_scales.TryGet(0, out string scaleX))
        {
            scales.Add(new(scaleX, 1f));
        }
        if (_scales.TryGet(1, out string scaleY))
        {
            scales.Add(new(scaleY, 1f));
        }

        // Follow the same format as Custom Core Message: "language,X" or "language,X,Y", separated by ';'.
        var _languages = data.Attr("LanguageScaleSpecify", "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var lan in _languages)
        {
            var specifier = lan.Split(',', StringSplitOptions.TrimEntries);
            int length = specifier.Length;
            if (length < 2)
            {
                continue;
            }
            if ((LanguageWrapper)specifier[0] == 0)
            {
                continue;
            }
            Language language = (LanguageWrapper)specifier[0];
            languageScales.Create(language, new());
            languageScales[language].Add(new(specifier[1], 1f));
            if (length >= 3)
            {
                languageScales[language].Add(new(specifier[2], 1f));
            }
        }

        fontColor = new(data.Attr("fontColor", "ffffff"));
        outlineColor = new(data.Attr("outlineColor", "000000"));
        outlineThickness = data.AttrFloat("outlineThickness", 2f);
        origin = new Vc2(data.AttrFloat("originX", 0.5f), data.AttrFloat("originY", 0.5f));
    }

    private Vc2 CurrentScale()
    {
        if (languageScales.TryGetValue(Languages.Current, out List<SelectiveSlider> languageScale))
        {
            Vc2 value = Vc2.One * 1f;
            if (languageScale.TryGet(0, out SelectiveSlider x))
            {
                value = Vc2.One * (x?.Value ?? 1f);
            }
            if (languageScale.TryGet(1, out SelectiveSlider y))
            {
                value.Y = y?.Value ?? 1f;
            }
            return value;
        }

        Vc2 scale = Vc2.One * 1f;
        if (scales.TryGet(0, out SelectiveSlider scaleX))
        {
            scale = Vc2.One * (scaleX?.Value ?? 1f);
        }
        if (scales.TryGet(1, out SelectiveSlider scaleY))
        {
            scale.Y = scaleY?.Value ?? 1f;
        }
        return scale;
    }

    private string ParseText()
    {
        if (dialog.Length >= 2 && dialog.StartsWith("\"") && dialog.EndsWith("\""))
        {
            return dialog.Substring(1, dialog.Length - 2);
        }
        if (dialog.StartsWith("#"))
        {
            return Md.Session.keystrings.GetValueOrDefault(dialog.Substring(1), "");
        }

        return dialog.ParseDialogToString();
    }

    public void RenderHD(Level level)
    {
        if (alpha <= 0f || string.IsNullOrEmpty(dialog))
        {
            return;
        }

        string text = ParseText();
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        Vc2 position = ((Position - level.Camera.Position * Scroll) * Cons.HDScale).Floor();
        Vc2 scale = CurrentScale();

        if (outlineThickness > 0f)
        {
            ActiveFont.DrawOutline(text, position, origin, scale, fontColor.Parsed(alpha), outlineThickness, outlineColor.Parsed(alpha));
        }
        else
        {
            ActiveFont.Draw(text, position, origin, scale, fontColor.Parsed(alpha));
        }
    }
}
