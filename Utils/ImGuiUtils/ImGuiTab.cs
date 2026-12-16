namespace ChroniaHelper.Utils;

/// <summary>
/// ImGui 窗口里的标签页基类：继承后在 Draw 里画自己的内容，
/// 再用 ImGuiWindow.AddTab 挂进窗口即可成为一个 Tab。
/// </summary>
public abstract class ImGuiTab
{
    // 标签页标题，同时用作 ImGui 的标签 ID，需要唯一
    public abstract string Title { get; }

    // 每帧绘制标签页内容
    public abstract void Draw();
}
