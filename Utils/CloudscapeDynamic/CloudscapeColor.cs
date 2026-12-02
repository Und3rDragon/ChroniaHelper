namespace ChroniaHelper.Utils.CloudscapeDynamic;

public static class CloudscapeColor
{
    /// <summary>
    /// 解析 6 位或 8 位十六进制颜色，可带 # 前缀。<br/>
    /// 8 位时 alpha 会乘进 RGB，其余位数返回白色。
    /// </summary>
    public static Color HexToColorWithAlphaNonPremultiplied(string hex)
    {
        int num = 0;
        if (hex.Length >= 1 && hex[0] == '#')
            num = 1;

        switch (hex.Length - num)
        {
            case 6:
            {
                int r2 = Calc.HexToByte(hex[num++]) * 16 + Calc.HexToByte(hex[num++]);
                int g = Calc.HexToByte(hex[num++]) * 16 + Calc.HexToByte(hex[num++]);
                int b = Calc.HexToByte(hex[num++]) * 16 + Calc.HexToByte(hex[num++]);
                return new Color(r2, g, b);
            }
            case 8:
            {
                int r = Calc.HexToByte(hex[num++]) * 16 + Calc.HexToByte(hex[num++]);
                int g = Calc.HexToByte(hex[num++]) * 16 + Calc.HexToByte(hex[num++]);
                int b = Calc.HexToByte(hex[num++]) * 16 + Calc.HexToByte(hex[num++]);
                int alpha = Calc.HexToByte(hex[num++]) * 16 + Calc.HexToByte(hex[num++]);
                return new Color(r, g, b) * (alpha / 255f);
            }
            default:
                return Color.White;
        }
    }
}
