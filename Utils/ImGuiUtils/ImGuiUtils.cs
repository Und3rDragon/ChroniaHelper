using ImGuiNET;
using System.Text;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace ChroniaHelper.Utils;

/// <summary>
/// ImGui 界面通用辅助：颜色互转、常用控件（列表 / 表格 / 文本输入、提示标记）。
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

    // 开一个带边框、可滚动的列表区域；画完条目后必须调用 EndList
    public static bool BeginList(string id, Vector2 size = default)
    {
        return ImGui.BeginChild(id, size, ImGuiChildFlags.Border);
    }

    public static void EndList()
    {
        ImGui.EndChild();
    }

    // 占满剩余高度的列表表格：width <= 0 的列按比例拉伸，其余走固定宽度；表头自动生成。
    // 返回 true 时必须在画完行后调用 EndTable
    public static bool BeginTable(string id, params (string title, float width)[] columns)
    {
        if (!ImGui.BeginTable(id, columns.Length,
                ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.ScrollY | ImGuiTableFlags.SizingStretchProp,
                new Vector2(0f, -1f)))
        {
            return false;
        }

        foreach ((string title, float width) in columns)
        {
            if (width > 0f)
            {
                ImGui.TableSetupColumn(title, ImGuiTableColumnFlags.WidthFixed, width);
                continue;
            }

            ImGui.TableSetupColumn(title, ImGuiTableColumnFlags.WidthStretch, 1f);
        }

        ImGui.TableHeadersRow();
        return true;
    }

    public static void EndTable()
    {
        ImGui.EndTable();
    }

    // 固定宽度的单行文本输入框，缓冲由调用方持有并复用
    public static void TextInput(string id, byte[] buffer, float width = 0f)
    {
        if (width > 0f)
        {
            ImGui.SetNextItemWidth(width);
        }

        ImGui.InputText(id, buffer, (uint)buffer.Length);
    }

    // 取出文本输入缓冲里的当前内容
    public static string GetText(byte[] buffer)
    {
        return Encoding.UTF8.GetString(buffer).TrimEnd('\0').Trim();
    }

    private static byte ToByte(float value)
    {
        return (byte)Math.Clamp((int)Math.Round(value * 255f), 0, 255);
    }
}
