local state = require("loaded_state")
local celesteRender = require("celeste_render")
local sceneHandler = require("scene_handler")
local snapshot = require("structs.snapshot")

local roomNameUtils = {}

local function isProtectedKey(key)
    -- Internal/default fields such as _name, _id, _type and _editorLayer are structural.
    return type(key) == "string" and key:sub(1, 1) == "_"
end

local function buildReplacementOrder(mapping)
    local names = {}

    for name in pairs(mapping) do
        if name ~= "" then
            table.insert(names, name)
        end
    end

    table.sort(names, function(a, b)
        if #a ~= #b then
            return #a > #b
        end
        return a < b
    end)

    return names
end

local function replaceNamesInString(value, mapping, names)
    if value == "" or #names == 0 then
        return value
    end

    local result = {}
    local index = 1
    local changed = false

    while index <= #value do
        local matchedName

        for _, name in ipairs(names) do
            if value:sub(index, index + #name - 1) == name then
                matchedName = name
                break
            end
        end

        if matchedName then
            table.insert(result, mapping[matchedName])
            index = index + #matchedName
            changed = true
        else
            table.insert(result, value:sub(index, index))
            index = index + 1
        end
    end

    if changed then
        return table.concat(result)
    end
    return value
end

local function isRoomPropertyKey(key, insideBackground)
    if type(key) ~= "string" then
        return false
    end

    local lowerKey = string.lower(key)
    if lowerKey:find("room", 1, true) ~= nil then
        return true
    end

    return insideBackground and (lowerKey == "only" or lowerKey == "exclude")
end

local function collectBackgroundTables(value, backgroundTables, visited)
    if type(value) ~= "table" or visited[value] then
        return
    end

    visited[value] = true
    backgroundTables[value] = true

    for _, child in pairs(value) do
        if type(child) == "table" then
            collectBackgroundTables(child, backgroundTables, visited)
        end
    end
end

local function updateTable(container, mapping, names, roomSet, backgroundTables, visited, insideRoomProperty, insideBackground)
    if type(container) ~= "table" or visited[container] then
        return
    end
    visited[container] = true

    if roomSet[container] then
        insideRoomProperty = false
    end

    local inBackground = insideBackground or backgroundTables[container] == true

    for key, value in pairs(container) do
        local isPrivateKey = isProtectedKey(key)

        if not isPrivateKey then
            local skipName = key == "name" and roomSet[container]
            local replaceValue = not skipName and (insideRoomProperty or isRoomPropertyKey(key, inBackground))

            if replaceValue and type(value) == "string" then
                container[key] = replaceNamesInString(value, mapping, names)
            elseif type(value) == "table" then
                updateTable(value, mapping, names, roomSet, backgroundTables, visited, replaceValue, inBackground)
            end
        end
    end
end

local function updateReferences(mapping)
    local map = state.map
    local roomSet = {}
    local backgroundTables = {}
    local names = buildReplacementOrder(mapping)

    if #names == 0 then
        return
    end

    if map and map.rooms then
        for _, room in ipairs(map.rooms) do
            roomSet[room] = true
        end
    end

    if map then
        local backgroundVisited = {}
        collectBackgroundTables(map.stylesFg, backgroundTables, backgroundVisited)
        collectBackgroundTables(map.stylesBg, backgroundTables, backgroundVisited)
    end

    local visited = {}

    if state.side then
        updateTable(state.side, mapping, names, roomSet, backgroundTables, visited, false, false)
    end

    if map then
        updateTable(map, mapping, names, roomSet, backgroundTables, visited, false, false)
    end
end

function roomNameUtils.applyChanges(changes, useNewNames, updateQuotations)
    local mapping = {}

    for _, change in ipairs(changes) do
        local fromName
        local toName

        if useNewNames then
            fromName = change.oldName
            toName = change.newName
        else
            fromName = change.newName
            toName = change.oldName
        end

        if fromName ~= toName then
            mapping[fromName] = toName
        end
    end

    for _, change in ipairs(changes) do
        celesteRender.invalidateRoomCache(change.oldName)
        celesteRender.invalidateRoomCache(change.newName)
    end

    if updateQuotations and next(mapping) then
        updateReferences(mapping)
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

function roomNameUtils.createSnapshot(name, changes, updateQuotations)
    roomNameUtils.applyChanges(changes, true, updateQuotations)

    local function forward()
        roomNameUtils.applyChanges(changes, true, updateQuotations)
    end

    local function backward()
        roomNameUtils.applyChanges(changes, false, updateQuotations)
    end

    return snapshot.create(name, {}, backward, forward)
end

return roomNameUtils
