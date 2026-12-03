namespace ChroniaHelper.Settings;

/// <summary>
/// Places the settings entry into a submenu, or a chain of submenus, described by the id.
/// Every segment of the id is a dialog key, separated by '/', so "aaa/bbb" puts the entry
/// into the "bbb" submenu which is nested in the "aaa" submenu.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property, AllowMultiple = false)]
public class ChroniaSubMenuAttribute : Attribute
{
    public string[] Path { get; }

    public ChroniaSubMenuAttribute(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("ChroniaSubMenu id cannot be empty.", nameof(id));
        }

        Path = id.Split('/');

        foreach (string segment in Path)
        {
            if (string.IsNullOrWhiteSpace(segment))
            {
                throw new ArgumentException($"ChroniaSubMenu id \"{id}\" contains an empty segment.", nameof(id));
            }
        }
    }
}
