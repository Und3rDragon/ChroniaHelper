namespace ChroniaHelper.Utils.ImGuiGUIs;

/// <summary>
/// ChroniaHelper 的 ImGui 主窗口：把各个功能页签挂进来。需要安装 ImGuiHelper。
/// </summary>
public class ChroniaHelperWindow : ImGuiWindow
{
    public static ChroniaHelperWindow Instance { get; } = new();

    public override string Title => "ChroniaHelper";

    public ChroniaHelperWindow()
    {
        AddTab(new SessionChroniaColorGUI());
        AddTab(new SessionKeysGUI());
    }
}
