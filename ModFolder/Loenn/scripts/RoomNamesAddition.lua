local mods = require("mods")
local state = require("loaded_state")
local roomNameUtils = mods.requireFromPlugin("chroniaHelper.utils.room_name_utils")

local script = {}

script.name = "roomNamesAddition"
script.displayName = "Room Names Addition"
script.tooltip = "Adds a string to the beginning or end of matching room names"
script.tooltips = {
    targetRooms = "Room name pattern. Use * as a wildcard for any characters.",
    newString = "The string to add to each matching room name.",
    mode = "Whether to add the string as a prefix or a suffix.",
    updateQuotations = "Warning: updates every matching reference across the entire map, including entities, triggers, backgrounds, and metadata.",
}
script.parameters = {
    targetRooms = "*",
    newString = "",
    mode = 0,
    updateQuotations = false,
}
script.fieldInformation = {
    mode = {
        fieldType = "integer",
        options = {
            ["Add as prefix"] = 0,
            ["Add as suffix"] = 1,
        },
        editable = false,
    },
}
script.fieldOrder = { "targetRooms", "newString", "mode", "updateQuotations" }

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

function script.prerun(args)
    local map = state.map
    if not map or not map.rooms then
        return nil
    end

    local pattern = args.targetRooms or "*"
    local addition = args.newString or ""
    local changes = {}

    for _, room in ipairs(map.rooms) do
        if matchesPattern(pattern, room.name) then
            local newName
            if args.mode == 1 then
                newName = room.name .. addition
            else
                newName = addition .. room.name
            end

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
