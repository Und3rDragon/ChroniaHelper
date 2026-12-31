local state = require("loaded_state")
local celesteRender = require("celeste_render")
local sceneHandler = require("scene_handler")
local snapshot = require("structs.snapshot")

local script = {}

script.name = "roomNamesSerializer"
script.displayName = "Room Names Serializer"
script.tooltip = "Adds sequential numbers to matching room names"
script.tooltips = {
    targetRooms = "Room name pattern. Use * as a wildcard for any characters.",
    mode = "Whether to add the sequence number as a prefix or a suffix.",
    format = "The minimum number of digits. Use only zeros, for example: 00",
}
script.parameters = {
    targetRooms = "*",
    mode = 0,
    format = "00",
}

local function isValidFormat(value)
    return type(value) == "string" and value ~= "" and value:match("^0+$") ~= nil
end

script.fieldInformation = {
    mode = {
        fieldType = "integer",
        options = {
            ["Add as prefix"] = 0,
            ["Add as suffix"] = 1,
        },
        editable = false,
    },
    format = {
        fieldType = "string",
        validator = isValidFormat,
    },
}
script.fieldOrder = { "targetRooms", "mode", "format" }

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

local function formatSequenceNumber(number, width)
    local text = tostring(number)
    if #text < width then
        text = string.rep("0", width - #text) .. text
    end
    return text
end

local function applyNames(changes, useNewNames)
    for _, change in ipairs(changes) do
        celesteRender.invalidateRoomCache(change.oldName)
        celesteRender.invalidateRoomCache(change.newName)
    end

    for _, change in ipairs(changes) do
        if useNewNames then
            change.room.name = change.newName
        else
            change.room.name = change.oldName
        end
    end

    for _, change in ipairs(changes) do
        local room = change.room
        celesteRender.invalidateRoomCache(room)
        celesteRender.forceRoomBatchRender(room, state)
        sceneHandler.sendEvent("editorRoomChanged", room)
    end
end

function script.prerun(args)
    local map = state.map
    if not map or not map.rooms then
        return nil
    end

    local format = args.format or "00"
    if not isValidFormat(format) then
        return nil
    end

    local pattern = args.targetRooms or "*"
    local changes = {}
    local sequence = 0

    for _, room in ipairs(map.rooms) do
        if matchesPattern(pattern, room.name) then
            local number = formatSequenceNumber(sequence, #format)
            local newName
            if args.mode == 1 then
                newName = room.name .. number
            else
                newName = number .. room.name
            end

            table.insert(changes, {
                room = room,
                oldName = room.name,
                newName = newName,
            })
            sequence = sequence + 1
        end
    end

    if #changes == 0 then
        return nil
    end

    applyNames(changes, true)

    local function forward()
        applyNames(changes, true)
    end

    local function backward()
        applyNames(changes, false)
    end

    return snapshot.create(script.name, {}, backward, forward)
end

return script
