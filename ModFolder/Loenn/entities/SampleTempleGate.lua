local utils = require("utils")
local drawableSprite = require("structs.drawable_sprite")

local SampleTempleGate = {}

SampleTempleGate.name = "ChroniaHelper/SampleTempleGate"
SampleTempleGate.depth = -9000
SampleTempleGate.fieldOrder = {
    "x", "y", "flag", "spriteName", "direction", "attached", "startOpen", "openOnHeartCollection", "silent"
}
SampleTempleGate.ignoredFieldsMultiple = {
    "x", "y", "width", "height", "nodes", "direction"
}
SampleTempleGate.ignoredFields = {
    "_name", "_id", "width", "height"
}
SampleTempleGate.fieldInformation = {
    spriteName = {
        options = {"templegate_default", "templegate_mirror", "templegate_theo"}
    },
    direction = {
        fieldType = "integer",
        options = {
            ["Up"] = 0,
            ["Right"] = 1,
            ["Down"] = 2,
            ["Left"] = 3
        },
        editable = false
    }
}
SampleTempleGate.canResize = {false, false}
SampleTempleGate.placements = {
    name = "SampleTempleGate",
    data = {
        width = 8,
        height = 48,
        flag = "flag",
        startOpen = false,
        spriteName = "templegate_default",
        openOnHeartCollection = false,
        direction = 0,
        attached = false,
        silent = false
    }
}

function SampleTempleGate.sprite(room, entity)
    local direction = entity.direction or 0
    local directory = {}
    directory["templegate_default"] = "objects/door/TempleDoor00"
    directory["templegate_mirror"] = "objects/door/TempleDoorB00"
    directory["templegate_theo"] = "objects/door/TempleDoorC00"
    local texture = directory[entity.spriteName] or directory["templegate_mirror"]

    local sprite = drawableSprite.fromTexture(texture, entity)

    if direction == 0 then
        sprite.rotation = 0
        sprite:addPosition(4, 24)
    elseif direction == 1 then
        sprite.rotation = math.pi / 2
        sprite:addPosition(24, 4)
    elseif direction == 2 then
        sprite.rotation = math.pi
        sprite:addPosition(4, 24)
    elseif direction == 3 then
        sprite.rotation = -math.pi / 2
        sprite:addPosition(24, 5)
    end

    return sprite
end

function SampleTempleGate.selection(room, entity)
    local direction = entity.direction or 0
    local horizontal = direction == 1 or direction == 3
    local width = horizontal and 48 or 8
    local height = horizontal and 8 or 48
    return utils.rectangle(entity.x, entity.y, width, height)
end

function SampleTempleGate.rotate(room, entity, direction)
    local nextDirection = ((entity.direction or 0) + 1) % 4
    entity.direction = nextDirection
    if nextDirection == 1 or nextDirection == 3 then
        entity.width, entity.height = 48, 8
    else
        entity.width, entity.height = 8, 48
    end
    return true
end

SampleTempleGate.offset = {4, 0}

return SampleTempleGate
