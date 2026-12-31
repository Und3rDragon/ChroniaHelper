local state = require("loaded_state")
local celesteRender = require("celeste_render")
local sceneHandler = require("scene_handler")
local snapshot = require("structs.snapshot")

local script = {}

script.name = "roomNamesSwap"
script.displayName = "Room Names Swap"
script.tooltip = "Swaps the names of two rooms"
script.tooltips = {
    targetRoomA = "The first room. Pick one from the list or type a room name.",
    targetRoomB = "The second room. Pick one from the list or type a room name.",
}
script.parameters = {
    targetRoomA = "",
    targetRoomB = "",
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
script.fieldOrder = { "targetRoomA", "targetRoomB" }

local function findRoom(rooms, name)
    for _, room in ipairs(rooms) do
        if room.name == name then
            return room
        end
    end
    return nil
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

    local roomA = findRoom(map.rooms, args.targetRoomA)
    local roomB = findRoom(map.rooms, args.targetRoomB)

    if not roomA or not roomB or roomA == roomB or roomA.name == roomB.name then
        return nil
    end

    local changes = {
        { room = roomA, oldName = roomA.name, newName = roomB.name },
        { room = roomB, oldName = roomB.name, newName = roomA.name },
    }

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
