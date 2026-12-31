local mods = require("mods")
local state = require("loaded_state")
local roomNameUtils = mods.requireFromPlugin("chroniaHelper.utils.room_name_utils")

local script = {}

script.name = "roomNamesCycle"
script.displayName = "Room Names Cycle"
script.tooltip = "Cycles the names of the listed rooms"
script.tooltips = {
    targetRooms = "Room names separated by |. For example: a|b|c",
    direction = "Forward sends each name to the next room; Backward sends it to the previous room.",
    updateQuotations = "Warning: updates every matching reference across the entire map, including entities, triggers, backgrounds, and metadata.",
}
script.parameters = {
    targetRooms = "",
    direction = 0,
    updateQuotations = false,
}
script.fieldInformation = {
    direction = {
        fieldType = "integer",
        options = {
            ["Forward"] = 0,
            ["Backward"] = 1,
        },
        editable = false,
    },
}
script.fieldOrder = { "targetRooms", "direction", "updateQuotations" }

local function splitRoomNames(text)
    local names = {}
    local startIndex = 1

    while true do
        local separatorIndex = string.find(text, "|", startIndex, true)
        if not separatorIndex then
            break
        end

        local name = text:sub(startIndex, separatorIndex - 1)
        if name ~= "" then
            table.insert(names, name)
        end
        startIndex = separatorIndex + 1
    end

    local lastName = text:sub(startIndex)
    if lastName ~= "" then
        table.insert(names, lastName)
    end

    return names
end

local function findRoom(rooms, name)
    for _, room in ipairs(rooms) do
        if room.name == name then
            return room
        end
    end
    return nil
end

function script.prerun(args)
    local map = state.map
    if not map or not map.rooms then
        return nil
    end

    local rooms = {}
    local seenRooms = {}

    for _, name in ipairs(splitRoomNames(args.targetRooms or "")) do
        local room = findRoom(map.rooms, name)
        if room and not seenRooms[room] then
            seenRooms[room] = true
            table.insert(rooms, room)
        end
    end

    if #rooms < 2 then
        return nil
    end

    local oldNames = {}
    for index, room in ipairs(rooms) do
        oldNames[index] = room.name
    end

    local changes = {}
    local offset = args.direction == 1 and -1 or 1

    for index, room in ipairs(rooms) do
        local sourceIndex = ((index - 1 + offset) % #rooms) + 1
        table.insert(changes, {
            room = room,
            oldName = oldNames[index],
            newName = oldNames[sourceIndex],
        })
    end

    return roomNameUtils.createSnapshot(script.name, changes, args.updateQuotations == true)
end

return script
