namespace ChroniaHelper.Utils.CloudscapeDynamic;

public static class ChroniaColorUtils
{
    /// <summary>
    /// 解析十六进制颜色，不足 8 位时补满不透明度。
    /// </summary>
    public static CColor ParseHex(string hex)
    {
        hex = hex.Trim().TrimStart('#');
        if (hex.Length == 6)
            hex += "ff";
        return new CColor(hex);
    }

    /// <summary>
    /// 颜色与不透明度分别插值。
    /// </summary>
    public static CColor Lerp(CColor from, CColor to, float lerp)
    {
        return new(Color.Lerp(from.color, to.color, lerp), MathHelper.Lerp(from.alpha, to.alpha, lerp));
    }

    /// <summary>
    /// 在颜色数组中按索引循环取色并插值。
    /// </summary>
    public static CColor ColorArrayLerp(float lerp, params CColor[] colors)
    {
        float m = NumberUtils.Mod(lerp, colors.Length);
        int fromIndex = (int) Math.Floor(m);
        int toIndex = NumberUtils.Mod(fromIndex + 1, colors.Length);

        return Lerp(colors[fromIndex], colors[toIndex], m - fromIndex);
    }
}
