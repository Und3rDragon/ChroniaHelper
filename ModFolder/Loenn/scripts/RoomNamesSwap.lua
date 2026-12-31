local mods = require("mods")
local state = require("loaded_state")
local roomNameUtils = mods.requireFromPlugin("chroniaHelper.utils.room_name_utils")

local script = {}

script.name = "roomNamesSwap"
script.displayName = "Room Names Swap"
script.tooltip = "Swaps the names of two rooms"
script.tooltips = {
    targetRoomA = "The first room. Pick one from the list or type a room name.",
    targetRoomB = "The second room. Pick one from the list or type a room name.",
    updateQuotations = "Warning: updates every matching reference across the entire map, including entities, triggers, backgrounds, and metadata.",
}
script.parameters = {
    targetRoomA = "",
    targetRoomB = "",
    updateQuotations = false,
}

local function getRoomNames()
    local names = {}
    local map = state.map
    if map and map.rooms then
        for _, room in ipairs(map.rooms) do
            table.insert(names, room.name)
        end
    end
    return names
end

script.fieldInformation = {
    targetRoomA = {
        fieldType = "string",
        options = getRoomNames,
        editable = true,
    },
    targetRoomB = {
        fieldType = "string",
        options = getRoomNames,
        editable = true,
    },
}
script.fieldOrder = { "targetRoomA", "targetRoomB", "updateQuotations" }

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

    local roomA = findRoom(map.rooms, args.targetRoomA)
    local roomB = findRoom(map.rooms, args.targetRoomB)

    if not roomA or not roomB or roomA == roomB or roomA.name == roomB.name then
        return nil
    end

    local changes = {
        { room = roomA, oldName = roomA.name, newName = roomB.name },
        { room = roomB, oldName = roomB.name, newName = roomA.name },
    }

    return roomNameUtils.createSnapshot(script.name, changes, args.updateQuotations == true)
end

return script
