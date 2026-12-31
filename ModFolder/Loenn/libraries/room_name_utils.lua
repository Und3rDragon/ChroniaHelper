local state = require("loaded_state")
local celesteRender = require("celeste_render")
local sceneHandler = require("scene_handler")
local snapshot = require("structs.snapshot")

local roomNameUtils = {}

local function isProtectedKey(key)
    -- Internal/default fields such as _name, _id, _type and _editorLayer are structural.
    return type(key) == "string" and key:sub(1, 1) == "_"
end

local function replaceWholeReference(value, mapping)
    local replacement = mapping[value]
    if replacement ~= nil then
        return replacement
    end

    if value:sub(1, 4) == "lvl_" then
        replacement = mapping[value:sub(5)]
        if replacement ~= nil then
            return "lvl_" .. replacement
        end
    end
end

local function replaceReference(value, mapping)
    local direct = replaceWholeReference(value, mapping)
    if direct ~= nil then
        return direct
    end

    if not value:find("[,;|\r\n]") then
        return value
    end

    local result = {}
    local startIndex = 1
    local changed = false

    while true do
        local separatorStart, separatorEnd = value:find("[,;|\r\n]", startIndex)
        local part
        if separatorStart then
            part = value:sub(startIndex, separatorStart - 1)
        else
            part = value:sub(startIndex)
        end

        local leading, item, trailing = part:match("^(%s*)(.-)(%s*)$")
        local replacement
        if item ~= "" then
            replacement = replaceWholeReference(item, mapping)
        end

        if replacement ~= nil then
            table.insert(result, leading)
            table.insert(result, replacement)
            table.insert(result, trailing)
            changed = true
        else
            table.insert(result, part)
        end

        if not separatorStart then
            break
        end

        table.insert(result, value:sub(separatorStart, separatorEnd))
        startIndex = separatorEnd + 1
    end

    if changed then
        return table.concat(result)
    end
    return value
end

local function updateTable(container, mapping, roomSet, visited)
    if type(container) ~= "table" or visited[container] then
        return
    end
    visited[container] = true

    local renamedKeys = {}

    for key, value in pairs(container) do
        local isPrivateKey = isProtectedKey(key)

        if not isPrivateKey then
            local skipName = key == "name" and roomSet[container]
            local updatedValue = value

            if not skipName and type(value) == "string" then
                updatedValue = replaceReference(value, mapping)
                container[key] = updatedValue
            elseif type(value) == "table" then
                updateTable(value, mapping, roomSet, visited)
            end

            if not skipName and type(key) == "string" then
                local newKey = replaceReference(key, mapping)
                if newKey ~= key then
                    table.insert(renamedKeys, {
                        oldKey = key,
                        newKey = newKey,
                        value = updatedValue,
                    })
                end
            end
        end
    end

    for _, entry in ipairs(renamedKeys) do
        container[entry.oldKey] = nil
    end

    for _, entry in ipairs(renamedKeys) do
        container[entry.newKey] = entry.value
    end
end

local function updateReferences(mapping)
    local map = state.map
    local roomSet = {}

    if map and map.rooms then
        for _, room in ipairs(map.rooms) do
            roomSet[room] = true
        end
    end

    local visited = {}

    if state.side then
        updateTable(state.side, mapping, roomSet, visited)
    end

    if map then
        updateTable(map, mapping, roomSet, visited)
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
