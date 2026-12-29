local drawableSprite = require("structs.drawable_sprite")

local SampleDashSwitch = {}

SampleDashSwitch.name = "ChroniaHelper/SampleDashSwitch"
SampleDashSwitch.depth = 0
SampleDashSwitch.fieldOrder = {
    "x", "y", "direction", "spriteName", "particleColor1", "particleColor2", "flag", "forceInactiveFlag", "mode", "registerInSaveData", "saveDataOnlyAfterCheckpoint", "canSwapFlag", "inWall", "attached", "persistent"
}
SampleDashSwitch.ignoredFieldsMultiple = {
    "x", "y", "width", "height", "nodes", "direction"
}
SampleDashSwitch.fieldInformation = {
    direction = {
        fieldType = "integer",
        options = {
            ["Up"] = 0,
            ["Right"] = 1,
            ["Down"] = 2,
            ["Left"] = 3
        },
        editable = false
    },
    spriteName = {
        options = {"dashSwitch_default", "dashSwitch_mirror"}
    },
    mode = {
        options = {"SetTrue", "SetFalse", "SetInverted"},
        editable = false;
    },
    particleColor1 = {
        fieldType = "color"
    },
    particleColor2 = {
        fieldType = "color"
    }
}
SampleDashSwitch.placements = {
    {
        name = "single",
        data = {
            allRequired = false,
            direction = 0,
            persistent = false,
            spriteName = "dashSwitch_default",
            flag = "flag",
            registerInSaveData = false,
            saveDataOnlyAfterCheckpoint = false,
            canSwapFlag = false,
            particleColor1 = "99E550",
            particleColor2 = "D9FFB5",
            mode = "SetTrue",
            inWall = false,
            attached = true,
            forceInactiveFlag = ""
        }
    },
    {
        name = "allRequired",
        data = {
            allRequired = true,
            direction = 0,
            persistent = false,
            spriteName = "dashSwitch_default",
            flag = "flag",
            registerInSaveData = false,
            saveDataOnlyAfterCheckpoint = false,
            canSwapFlag = false,
            particleColor1 = "99E550",
            particleColor2 = "D9FFB5",
            mode = "SetTrue",
            inWall = false,
            attached = true,
            forceInactiveFlag = ""
        }
    }
}

function SampleDashSwitch.sprite(room, entity)
    local sprites = {}
    sprites["dashSwitch_default"] = "objects/temple/dashButton00"
    sprites["dashSwitch_mirror"] = "objects/temple/dashButtonMirror00"
    local texture = sprites[entity.spriteName] or sprites["dashSwitch_mirror"]
    local sprite = drawableSprite.fromTexture(texture, entity)
    local direction = entity.direction or 0
    local inWall = entity.inWall or false

    if direction == 0 then
        sprite:addPosition(8, inWall and 12 or 8)
        sprite.rotation = math.pi / 2
    elseif direction == 1 then
        sprite:addPosition(inWall and 12 or 8, 8)
        sprite.rotation = 0
    elseif direction == 2 then
        sprite:addPosition(8, inWall and -4 or 0)
        sprite.rotation = -math.pi / 2
    elseif direction == 3 then
        sprite:addPosition(inWall and -4 or 0, 8)
        sprite.rotation = math.pi
    end

    return sprite
end

function SampleDashSwitch.rotate(room, entity, direction)
    entity.direction = ((entity.direction or 0) + 1) % 4
    return true
end

return SampleDashSwitch
