local utils = require('utils')
local vivUtilsMig = require('mods').requireFromPlugin('helpers.vivUtilsMig')
local drawableSprite = require("structs.drawable_sprite")
local drawableRectangle = require("structs.drawable_rectangle")
local drawableLine = require("structs.drawable_line")
local drawing = require("utils.drawing")
local depthOptions = require("mods").requireFromPlugin("consts.depths")

local controller = {}

controller.name = "ChroniaHelper/FlagCounterApproachingController"
controller.placements = {
    name = "controller",
    data = {
        parameters = "",
        mode = 17,
        targetName = "counter",
        valueWhenOff = "0",
        valueWhenOn = "0",
        timeOrSpeed = 1.0,
        curveMode = 0,
        cShape = 1.0,
        cTime = 1.0,
    },
}

controller.associatedMods = function(entity)
    return {"ChroniaHelper"}
end

controller.fieldOrder = {
    "_x", "_y", "x", "y", "_id", "_name",
}

controller.fieldInformation = {
    mode = {
        fieldType = "integer",
        options = {
            ["On Flags Enable"] = 9,
            ["On Chronia Expression Enable"] = 10,
            ["On Frost Session Expression Enable"] = 11,
            ["On Chronia Flag Logic Expression Enable"] = 12,
            ["On Flags Disable"] = 13,
            ["On Chronia Expression Disable"] = 14,
            ["On Frost Session Expression Disable"] = 15,
            ["On Chronia Flag Logic Expression Disable"] = 16,
            ["On Flags State"] = 17,
            ["On Chronia Expression State"] = 18,
            ["On Frost Session Expression State"] = 19,
            ["On Chronia Flag Logic Expression State"] = 20,
        },
        editable = false,
    },
    parameters = {
        fieldType = "list_scroll",
    },
    curveMode = {
        fieldType = "integer",
        options = {
            ["Time Curve"] = 0,
            ["Static Speed"] = 1,
        },
        editable = false,
    },
}

controller.sprite = function(room, entity)
    local sprite = {}
    local iconSprite = drawableSprite.fromTexture("ChroniaHelper/LoennIcons/Counter", entity)

    table.insert(sprite, iconSprite)

    local _text = entity.targetName .. "\n" .. entity.valueWhenOff .. " / " .. entity.valueWhenOn

    local text = require("structs.drawable_text").fromText(_text, entity.x + 12, entity.y - 12, 48, 24)

    table.insert(sprite, text)

    return sprite
end

return controller
