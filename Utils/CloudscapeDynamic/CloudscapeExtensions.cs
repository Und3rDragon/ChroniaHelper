namespace ChroniaHelper.Utils.CloudscapeDynamic;

public static class CloudscapeExtensions
{
    /// <summary>
    /// 读取实体数据中的枚举属性，缺失或无法解析时返回 <paramref name="defaultValue"/>。
    /// </summary>
    public static T AttrEnum<T>(this BinaryPacker.Element el, string name, T defaultValue) where T : struct, Enum
    {
        return el.Attributes.TryGetValue(name, out object value)
               && Enum.TryParse(value.ToString(), true, out T result) ? result : defaultValue;
    }
}
