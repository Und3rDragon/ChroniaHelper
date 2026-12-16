using ChroniaHelper.Utils.ChroniaSystem;
using ImGuiNET;

namespace ChroniaHelper.Utils.ImGuiGUIs;

/// <summary>
/// 主窗口里的「Chronia Colors」页签：用 ImGui 增删改当前会话的 chroniaColors。
/// 颜色改动同时写回 ChroniaSystem 的颜色 counter 与 alpha slider，
/// 否则逐帧同步会把字典改回旧值。
/// </summary>
public class SessionChroniaColorGUI : ImGuiTab
{
    private const string ColorPrefix = "ChroniaHelper_ChroniaColor_";

    private readonly byte[] nameBuffer = new byte[128];

    private readonly List<string> pendingRemoval = new();

    private CColor newColor = CColor.White;

    public override string Title => "Chronia Colors";

    public override void Draw()
    {
        if (Md.Session == null)
        {
            return;
        }

        Dictionary<string, CColor> colors = Md.Session.chroniaColors;

        ImGui.TextUnformatted($"{colors.Count} color(s) in this session");
        ImGui.SameLine();
        ImGuiUtils.HelpMarker("Edits are also written to the ChroniaHelper color counters and alpha slider, "
            + "because the level update copies those values back into the dictionary every frame.");

        ImGui.Separator();

        ImGuiUtils.TextInput("##newName", nameBuffer, 180f);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(200f);
        ImGuiUtils.ColorEdit("##newValue", ref newColor);
        ImGui.SameLine();

        if (ImGui.Button("Add"))
        {
            AddColor(ImGuiUtils.GetText(nameBuffer));
        }

        ImGui.Separator();

        if (ImGuiUtils.BeginTable("##chroniaColors",
                ("Name", 0f), ("Color", 200f), ("Hex", 90f), ("##action", 70f)))
        {
            foreach (string key in new List<string>(colors.Keys))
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

            ImGuiUtils.EndTable();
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

    private void AddColor(string name)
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

    private void Apply(string name, CColor color)
    {
        Md.Session.chroniaColors[name] = color;
        WriteColorValues(name, color);
    }

    // 颜色值实际由 counter/slider 逐帧同步回字典，所以改动要两边一起写
    private void WriteColorValues(string name, CColor color)
    {
        $"{ColorPrefix}{name}_R".SetCounter(color.color.R);
        $"{ColorPrefix}{name}_G".SetCounter(color.color.G);
        $"{ColorPrefix}{name}_B".SetCounter(color.color.B);
        $"{ColorPrefix}{name}_A".SetSlider(color.alpha);
    }

    private void RemoveColor(string name)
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
