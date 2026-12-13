using ImGuiNET;
using Vector4 = System.Numerics.Vector4;

namespace ChroniaHelper.Utils;

/// <summary>
/// ImGui 界面通用辅助：颜色互转、带透明度条的颜色编辑控件、提示标记。
/// 仅在安装了 ImGuiHelper 时使用。
/// </summary>
public static class ImGuiUtils
{
    // ChroniaColor 转 ImGui 的 0~1 浮点颜色
    public static Vector4 ToImGuiColor(this CColor color)
    {
        return new Vector4(color.color.R / 255f, color.color.G / 255f, color.color.B / 255f, MathHelper.Clamp(color.alpha, 0f, 1f));
    }

    // XNA Color 转 ImGui 的 0~1 浮点颜色
    public static Vector4 ToImGuiColor(this Color color)
    {
        return new Vector4(color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f);
    }

    // ImGui 颜色转 ChroniaColor
    public static CColor ToChroniaColor(this Vector4 vector)
    {
        return new CColor(ToByte(vector.X), ToByte(vector.Y), ToByte(vector.Z), MathHelper.Clamp(vector.W, 0f, 1f));
    }

    // 带透明度条的颜色编辑控件，返回 true 表示本帧改动过
    public static bool ColorEdit(string label, ref CColor color)
    {
        Vector4 value = color.ToImGuiColor();

        if (!ImGui.ColorEdit4(label, ref value, ImGuiColorEditFlags.AlphaBar | ImGuiColorEditFlags.AlphaPreviewHalf | ImGuiColorEditFlags.NoInputs))
        {
            return false;
        }

        color = value.ToChroniaColor();
        return true;
    }

    // 颜色的 RRGGBBAA 十六进制文本
    public static string ToHexDigits(this CColor color)
    {
        return ColorUtils.RgbaToHex(color.color.R, color.color.G, color.color.B, ToByte(color.alpha), false);
    }

    // 控件旁的 “(?)”，悬停显示说明
    public static void HelpMarker(string description)
    {
        ImGui.TextDisabled("(?)");

        if (!ImGui.IsItemHovered())
        {
            return;
        }

        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(ImGui.GetFontSize() * 24f);
        ImGui.TextUnformatted(description);
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }

    // 用 ChroniaColor 上色的单行文本
    public static void TextColored(CColor color, string text)
    {
        ImGui.TextColored(color.ToImGuiColor(), text);
    }

    private static byte ToByte(float value)
    {
        return (byte)Math.Clamp((int)Math.Round(value * 255f), 0, 255);
    }
}
