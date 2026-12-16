using Celeste.Mod.ImGuiHelper;
using ImGuiNET;
using Microsoft.Xna.Framework.Input;
using Vector2 = System.Numerics.Vector2;

namespace ChroniaHelper.Utils;

/// <summary>
/// ImGui 窗口基类：负责向 ImGuiHelper 注册处理器、热键开关、窗口本体与标签页。
/// 继承后重写 Title，并在构造函数里用 AddTab 挂上自己的 ImGuiTab。需要安装 ImGuiHelper。
/// </summary>
public abstract class ImGuiWindow
{
    private readonly List<ImGuiTab> tabs = new();

    // 注册到 ImGuiHelper 的处理器，用 object 存放以免未安装时触碰其类型
    private object handler;

    private bool visible;

    private KeyboardState previousKeyboard;

    public abstract string Title { get; }

    // 窗口首次打开时的尺寸，之后由 ImGui 自己记住用户拖过的尺寸
    protected virtual Vector2 DefaultSize => new Vector2(560f, 420f);

    public bool Showing => visible;

    public IReadOnlyList<ImGuiTab> Tabs => tabs;

    public void AddTab(ImGuiTab tab)
    {
        if (tab != null)
        {
            tabs.Add(tab);
        }
    }

    // 模组加载时把窗口注册进 ImGuiHelper，默认隐藏，靠热键或命令唤出
    public void Load()
    {
        if (!Md.ImGuiHelperLoaded || handler != null)
        {
            return;
        }

        handler = CreateHandler();
    }

    public void Toggle()
    {
        if (!Md.ImGuiHelperLoaded)
        {
            Log.Warn("ImGuiHelper is not installed, the ChroniaHelper ImGui window is unavailable.");
            return;
        }

        if (handler == null)
        {
            handler = CreateHandler();
        }

        SetVisible(!visible);
    }

    public void Unload()
    {
        if (handler is ImGuiHandler gui)
        {
            ImGuiManager.Handlers.Remove(gui);
        }

        handler = null;
        SetVisible(false);
    }

    private object CreateHandler()
    {
        ImGuiHandler created = new ImGuiHandler(RenderWindow, UpdateWindow);
        created.Visible = false;
        ImGuiManager.Handlers.Add(created);

        return created;
    }

    // 每帧轮询一次热键，窗口没显示时也在跑
    private void UpdateWindow(GameTime gameTime)
    {
        ChroniaHelper.Modules.ChroniaHelperSettings settings = Md.Settings;

        if (settings == null || settings.imGuiSetting == null)
        {
            return;
        }

        ButtonBinding binding = settings.imGuiSetting.GuiToggleBinding;

        if (binding == null)
        {
            return;
        }

        bool pressed = binding.Button != null && binding.Pressed;

        // 窗口被 ImGui 捕获键盘后 ImGuiHelper 会禁用 MInput，ButtonBinding.Pressed 恒为 false，
        // 所以再用原始键盘状态检测同一颗键，保证能用它把窗口关掉
        if (PollRawKeyboard(binding))
        {
            pressed = true;
        }

        if (pressed)
        {
            Toggle();
        }
    }

    // 绕过 MInput 直接读键盘做边沿检测
    private bool PollRawKeyboard(ButtonBinding binding)
    {
        KeyboardState current = Keyboard.GetState();
        bool pressed = false;

        if (binding.Binding != null)
        {
            foreach (Keys key in binding.Binding.Keyboard)
            {
                if (current.IsKeyDown(key) && previousKeyboard.IsKeyUp(key))
                {
                    pressed = true;
                    break;
                }
            }
        }

        previousKeyboard = current;

        return pressed;
    }

    private void SetVisible(bool value)
    {
        if (visible == value)
        {
            return;
        }

        visible = value;

        if (handler is ImGuiHandler gui)
        {
            gui.Visible = value;
        }
    }

    // 每帧画窗口本体：标题栏（带关闭按钮）里套一层标签栏，标签内容由各 ImGuiTab 自己画
    private void RenderWindow()
    {
        bool open = visible;
        ImGui.SetNextWindowSize(DefaultSize, ImGuiCond.FirstUseEver);

        if (ImGui.Begin(Title, ref open, ImGuiWindowFlags.NoCollapse))
        {
            DrawTabs();
        }

        ImGui.End();

        if (!open)
        {
            SetVisible(false);
        }
    }

    private void DrawTabs()
    {
        if (tabs.Count < 1 || !ImGui.BeginTabBar("##tabs"))
        {
            return;
        }

        foreach (ImGuiTab tab in tabs)
        {
            if (!ImGui.BeginTabItem(tab.Title))
            {
                continue;
            }

            tab.Draw();
            ImGui.EndTabItem();
        }

        ImGui.EndTabBar();
    }
}
