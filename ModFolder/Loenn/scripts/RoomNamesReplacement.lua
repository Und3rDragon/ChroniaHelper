local mods = require("mods")
local state = require("loaded_state")
local roomNameUtils = mods.requireFromPlugin("chroniaHelper.utils.room_name_utils")

local script = {}

script.name = "roomNamesReplacement"
script.displayName = "Room Names Replacement"
script.tooltip = "Replaces matching text in room names"
script.tooltips = {
    targetRooms = "Room name pattern. Use * as a wildcard for any characters.",
    targetString = "The text to replace in each matching room name.",
    newString = "The text that replaces the target string.",
    updateQuotations = "Warning: updates every matching reference across the entire map, including entities, triggers, backgrounds, and metadata.",
}
script.parameters = {
    targetRooms = "*",
    targetString = "",
    newString = "",
    updateQuotations = false,
}
script.fieldOrder = { "targetRooms", "targetString", "newString", "updateQuotations" }

local function matchesPattern(pattern, name)
    local patternIndex = 1
    local nameIndex = 1
    local starIndex = nil
    local starNameIndex = nil

    while nameIndex <= #name do
        local patternChar = pattern:sub(patternIndex, patternIndex)

        if patternChar == "*" then
            starIndex = patternIndex
            starNameIndex = nameIndex
            patternIndex = patternIndex + 1
        elseif patternChar ~= "" and patternChar == name:sub(nameIndex, nameIndex) then
            patternIndex = patternIndex + 1
            nameIndex = nameIndex + 1
        elseif starIndex then
            patternIndex = starIndex + 1
            starNameIndex = starNameIndex + 1
            nameIndex = starNameIndex
        else
            return false
        end
    end

    while pattern:sub(patternIndex, patternIndex) == "*" do
        patternIndex = patternIndex + 1
    end

    return patternIndex > #pattern
end

local function replaceAll(text, target, replacement)
    if target == "" then
        return text
    end

    local parts = {}
    local startIndex = 1

    while true do
        local foundStart, foundEnd = string.find(text, target, startIndex, true)
        if not foundStart then
            break
        end

        table.insert(parts, text:sub(startIndex, foundStart - 1))
        table.insert(parts, replacement)
        startIndex = foundEnd + 1
    end

    table.insert(parts, text:sub(startIndex))
    return table.concat(parts)
end

function script.prerun(args)
    local map = state.map
    if not map or not map.rooms then
        return nil
    end

    local pattern = args.targetRooms or "*"
    local target = args.targetString or ""
    local replacement = args.newString or ""
    local changes = {}

    for _, room in ipairs(map.rooms) do
        if matchesPattern(pattern, room.name) then
            local newName = replaceAll(room.name, target, replacement)

            if newName ~= room.name then
                table.insert(changes, {
                    room = room,
                    oldName = room.name,
                    newName = newName,
                })
            end
        end
    end

    if #changes == 0 then
        return nil
    end

    return roomNameUtils.createSnapshot(script.name, changes, args.updateQuotations == true)
end

return script
