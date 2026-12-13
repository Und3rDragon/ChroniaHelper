using Celeste.Mod.ImGuiHelper;
using ChroniaHelper.Utils.ChroniaSystem;
using ImGuiNET;
using System.Text;
using Vector2 = System.Numerics.Vector2;

namespace ChroniaHelper.Utils.ImGuiGUIs;

/// <summary>
/// 会话颜色编辑器：用 ImGui 窗口增删改 ChroniaHelper 的 chroniaColors。
/// 颜色改动同时写回 ChroniaSystem 的颜色 counter 与 alpha slider，
/// 否则逐帧同步会把字典改回旧值。需要安装 ImGuiHelper。
/// </summary>
public static class SessionChroniaColorGUI
{
    private const string WindowName = "Chronia Colors";
    private const string ColorPrefix = "ChroniaHelper_ChroniaColor_";

    // 注册到 ImGuiHelper 的处理器，用 object 存放以免未安装时触碰其类型
    private static object handler;

    private static bool visible;

    private static readonly byte[] nameBuffer = new byte[128];
    private static readonly System.Collections.Generic.List<string> pendingRemoval = new();

    private static CColor newColor = CColor.White;

    public static bool Showing => visible;

    // 模组加载时把窗口注册进 ImGuiHelper，默认隐藏，靠设置里的热键唤出
    public static void Load()
    {
        if (!Md.ImGuiHelperLoaded || handler != null)
        {
            return;
        }

        handler = CreateHandler();
    }

    public static void Toggle()
    {
        if (!Md.ImGuiHelperLoaded)
        {
            Log.Warn("ImGuiHelper is not installed, the Chronia color editor is unavailable.");
            return;
        }
        
        if (handler == null)
        {
            handler = CreateHandler();
        }

        SetVisible(!visible);
    }

    public static void Unload()
    {
        if (handler is ImGuiHandler gui)
        {
            ImGuiManager.Handlers.Remove(gui);
        }

        handler = null;
        SetVisible(false);
    }

    private static object CreateHandler()
    {
        ImGuiHandler created = new ImGuiHandler(RenderWindow, UpdateWindow);
        created.Visible = false;
        ImGuiManager.Handlers.Add(created);

        return created;
    }

    // 每帧轮询一次热键，窗口没显示时也在跑
    private static void UpdateWindow(GameTime gameTime)
    {
        ChroniaHelper.Modules.ChroniaHelperSettings settings = Md.Settings;

        if (settings != null && settings.imGuiSetting != null
            && settings.imGuiSetting.GuiBinding != null && settings.imGuiSetting.GuiBinding.Button != null
            && settings.imGuiSetting.GuiBinding.Pressed)
        {
            Toggle();
        }
    }

    private static void SetVisible(bool value)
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

    private static void RenderWindow()
    {
        if (Md.Session == null)
        {
            return;
        }

        bool open = visible;
        ImGui.SetNextWindowSize(new Vector2(560f, 420f), ImGuiCond.FirstUseEver);

        if (ImGui.Begin(WindowName, ref open, ImGuiWindowFlags.NoCollapse))
        {
            DrawContents();
        }

        ImGui.End();

        if (!open)
        {
            SetVisible(false);
        }
    }

    private static void DrawContents()
    {
        System.Collections.Generic.Dictionary<string, CColor> colors = Md.Session.chroniaColors;

        ImGui.TextUnformatted($"{colors.Count} color(s) in this session");
        ImGui.SameLine();
        ImGuiUtils.HelpMarker("Edits are also written to the ChroniaHelper color counters and alpha slider, "
            + "because the level update copies those values back into the dictionary every frame.");

        ImGui.Separator();

        ImGui.SetNextItemWidth(180f);
        ImGui.InputText("##newName", nameBuffer, (uint)nameBuffer.Length);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(200f);
        ImGuiUtils.ColorEdit("##newValue", ref newColor);
        ImGui.SameLine();

        if (ImGui.Button("Add"))
        {
            AddColor(Encoding.UTF8.GetString(nameBuffer).TrimEnd('\0').Trim());
        }

        ImGui.Separator();

        if (ImGui.BeginTable("##chroniaColors", 4,
                ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.ScrollY | ImGuiTableFlags.SizingStretchProp,
                new Vector2(0f, -1f)))
        {
            ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch, 2f);
            ImGui.TableSetupColumn("Color", ImGuiTableColumnFlags.WidthFixed, 200f);
            ImGui.TableSetupColumn("Hex", ImGuiTableColumnFlags.WidthFixed, 90f);
            ImGui.TableSetupColumn("##action", ImGuiTableColumnFlags.WidthFixed, 70f);
            ImGui.TableHeadersRow();

            foreach (string key in new System.Collections.Generic.List<string>(colors.Keys))
            {
                CColor value = colors[key];

                ImGui.PushID(key);

                ImGui.TableNextRow();

                ImGui.TableNextColumn();
                ImGui.TextUnformatted(key);

                ImGui.TableNextColumn();
                ImGui.SetNextItemWidth(-1f);
                if (ImGuiUtils.ColorEdit("##value", ref value))
                {
                    Apply(key, value);
                }

                ImGui.TableNextColumn();
                ImGui.TextUnformatted(value.ToHexDigits());

                ImGui.TableNextColumn();
                if (ImGui.Button("Delete"))
                {
                    pendingRemoval.Add(key);
                }

                ImGui.PopID();
            }

            ImGui.EndTable();
        }

        if (pendingRemoval.Count == 0)
        {
            return;
        }

        foreach (string key in pendingRemoval)
        {
            RemoveColor(key);
        }

        pendingRemoval.Clear();
    }

    private static void AddColor(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return;
        }

        if (Md.Session.chroniaColors.ContainsKey(name))
        {
            Log.Warn($"Chronia color \"{name}\" already exists, overwriting its value.");
        }

        Apply(name, newColor);
        Array.Clear(nameBuffer, 0, nameBuffer.Length);
    }

    private static void Apply(string name, CColor color)
    {
        Md.Session.chroniaColors[name] = color;
        WriteColorValues(name, color);
    }

    // 颜色值实际由 counter/slider 逐帧同步回字典，所以改动要两边一起写
    private static void WriteColorValues(string name, CColor color)
    {
        $"{ColorPrefix}{name}_R".SetCounter(color.color.R);
        $"{ColorPrefix}{name}_G".SetCounter(color.color.G);
        $"{ColorPrefix}{name}_B".SetCounter(color.color.B);
        $"{ColorPrefix}{name}_A".SetSlider(color.alpha);
    }

    private static void RemoveColor(string name)
    {
        Md.Session.chroniaColors.Remove(name);

        Level level = MaP.level;

        if (level?.Session == null)
        {
            return;
        }

        level.Session.Counters.RemoveAll(counter => counter.Key.StartsWith($"{ColorPrefix}{name}_", StringComparison.Ordinal));

        if (MaP.sliders != null)
        {
            MaP.sliders.Remove($"{ColorPrefix}{name}_A");
        }
    }
}
