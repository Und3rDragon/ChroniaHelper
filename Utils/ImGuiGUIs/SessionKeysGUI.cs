using ImGuiNET;

namespace ChroniaHelper.Utils.ImGuiGUIs;

/// <summary>
/// 主窗口里的「Session Keys」页签：展示 Md.Session.keystrings，
/// 勾选 SaveData 时改为展示 Md.SaveData.keystrings。
/// </summary>
public class SessionKeysGUI : ImGuiTab
{
    private bool saveData;

    public override string Title => "Session Keys";

    public override void Draw()
    {
        if (Md.Session == null)
        {
            return;
        }

        ImGui.Checkbox("SaveData", ref saveData);
        ImGui.SameLine();
        ImGuiUtils.HelpMarker("Checked: show Md.SaveData.keystrings. Unchecked: show Md.Session.keystrings.");

        if (saveData && Md.SaveData == null)
        {
            ImGui.TextUnformatted("Save data is not available.");
            return;
        }

        Dictionary<string, string> keys = saveData ? Md.SaveData.keystrings : Md.Session.keystrings;

        ImGui.TextUnformatted($"{keys.Count} key(s) in {(saveData ? "SaveData" : "this session")}");

        ImGui.Separator();

        if (!ImGuiUtils.BeginTable("##keystrings", ("Key", 180f), ("Value", 0f)))
        {
            return;
        }

        foreach (KeyValuePair<string, string> item in keys)
        {
            ImGui.PushID(item.Key);

            ImGui.TableNextRow();

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(item.Key);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(item.Value ?? "");

            ImGui.PopID();
        }

        ImGuiUtils.EndTable();
    }
}
