local utils = require('utils')
local drawableSprite = require("structs.drawable_sprite")
local drawableText = require("structs.drawable_text")

local modifier = {}

local modeNames = { "Enable", "Disable", "Swap" }

modifier.name = "ChroniaHelper/FlagModifier"
modifier.placements = {
    name = "modifier",
    data = {
        flag = "flag",
        mode = 0,
        range = 32,
        titleDialog = "",
        offsetY = 8,
        indicatorY = -20,
        depth = -10001,
    },
}

modifier.fieldOrder = {
    "_x", "_y", "x", "y", "_id", "_name",
    "flag", "mode", "range", "titleDialog", "offsetY", "depth",
}

modifier.fieldInformation = {
    mode = {
        fieldType = "integer",
        options = {
            ["Enable"] = 0,
            ["Disable"] = 1,
            ["Swap"] = 2,
        },
        editable = false,
    },
    range = {
        fieldType = "integer",
    },
    depth = require("mods").requireFromPlugin("helpers.field_options").depths,
}

modifier.sprite = function(room, entity)
    local sprite = {}
    local iconSprite = drawableSprite.fromTexture("ChroniaHelper/LoennIcons/CounterModifier", entity)

    table.insert(sprite, iconSprite)

    local flagText = tostring(entity.flag or "")
    local modeText = modeNames[(entity.mode or 0) + 1] or "?"
    local _text = flagText .. " (" .. modeText .. ")"

    local text = drawableText.fromText(_text, entity.x + 12, entity.y - 12, 48, 24)

    table.insert(sprite, text)

    return sprite
end

modifier.selection = function(room, entity)
    return utils.rectangle(entity.x - 8, entity.y - 16, 16, 16)
end

return modifier