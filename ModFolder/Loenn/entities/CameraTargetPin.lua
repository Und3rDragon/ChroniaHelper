local drawableRectangle = require("structs.drawable_rectangle")
local utils = require("utils")

local pin = {}

pin.name = "ChroniaHelper/CameraTargetPin"

pin.placements = {
    name = "pin",
    data = {
        pinTag = "cameraTarget",
        cameraOffsetX = 0.0,
        cameraOffsetY = 0.0,
        cameraZoom = 1.0,
    },
}

pin.fieldInformation = {
    cameraOffsetX = {
        fieldType = "number",
    },
    cameraOffsetY = {
        fieldType = "number",
    },
    cameraZoom = {
        fieldType = "number",
        minimumValue = 0.0001,
    },
}

pin.selection = function(room, entity)
    return utils.rectangle(entity.x - 12, entity.y - 12, 24, 24)
end

local FRAME_WIDTH = 320
local FRAME_HEIGHT = 180
local BORDER_THICKNESS = 2
local INDICATOR_SIZE = 16
local INDICATOR_THICKNESS = 1
local BORDER_COLOR = { 1.0, 1.0, 1.0, 0.9 }
local INDICATOR_COLOR = { 1.0, 1.0, 1.0, 1.0 }
local INDICATOR_FILL = { 1.0, 1.0, 1.0, 0.1 }

local function addRectangle(sprites, x, y, width, height, color)
    if width <= 0 or height <= 0 then
        return
    end

    table.insert(sprites, drawableRectangle.fromRectangle("fill", x, y, width, height, color))
end

local function addFrameBorder(sprites, left, top, width, height, color)
    local thickness = math.min(BORDER_THICKNESS, width / 2, height / 2)
    if thickness <= 0 then
        return
    end

    addRectangle(sprites, left, top, width, thickness, color)
    addRectangle(sprites, left, top + height - thickness, width, thickness, color)
    addRectangle(sprites, left, top + thickness, thickness, height - thickness * 2, color)
    addRectangle(sprites, left + width - thickness, top + thickness, thickness, height - thickness * 2, color)
end

local function addIndicator(sprites, x, y)
    local left = x - INDICATOR_SIZE / 2
    local top = y - INDICATOR_SIZE / 2

    addRectangle(sprites, left, top, INDICATOR_SIZE, INDICATOR_SIZE, INDICATOR_FILL)
    addRectangle(sprites, left, top, INDICATOR_SIZE, INDICATOR_THICKNESS, INDICATOR_COLOR)
    addRectangle(sprites, left, top + INDICATOR_SIZE - INDICATOR_THICKNESS, INDICATOR_SIZE, INDICATOR_THICKNESS, INDICATOR_COLOR)
    addRectangle(sprites, left, top + INDICATOR_THICKNESS, INDICATOR_THICKNESS, INDICATOR_SIZE - INDICATOR_THICKNESS * 2, INDICATOR_COLOR)
    addRectangle(sprites, left + INDICATOR_SIZE - INDICATOR_THICKNESS, top + INDICATOR_THICKNESS, INDICATOR_THICKNESS, INDICATOR_SIZE - INDICATOR_THICKNESS * 2, INDICATOR_COLOR)
end

function pin.sprite(room, entity)
    local sprites = {}

    local zoom = tonumber(entity.cameraZoom) or 1.0
    if zoom < 0.0001 then
        zoom = 0.0001
    end

    local offsetX = tonumber(entity.cameraOffsetX) * 48 or 0.0
    local offsetY = tonumber(entity.cameraOffsetY) * 32 or 0.0

    local width = FRAME_WIDTH / zoom
    local height = FRAME_HEIGHT / zoom

    addFrameBorder(sprites, entity.x + offsetX - width / 2, entity.y + offsetY - height / 2, width, height, BORDER_COLOR)
    addIndicator(sprites, entity.x, entity.y)

    return sprites
end

return pin
