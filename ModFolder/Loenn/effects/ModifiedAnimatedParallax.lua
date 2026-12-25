local parallax = require("parallax")

local modifiedAnimatedParallax = {}

modifiedAnimatedParallax.name = "ChroniaHelper/ModifiedAnimatedParallax"
modifiedAnimatedParallax.canBackground = true
modifiedAnimatedParallax.canForeground = true

modifiedAnimatedParallax.defaultData = {
    texture = "",
    x = 0.0,
    y = 0.0,
    scrollx = 1.0,
    scrolly = 1.0,
    speedx = 0.0,
    speedy = 0.0,
    alpha = 1.0,
    color = "FFFFFF",
    only = "*",
    exclude = "",
    flipx = false,
    flipy = false,
    loopx = true,
    loopy = true,
    flag = "",
    notflag = "",
    blendmode = "alphablend",
    instantIn = false,
    instantOut = false,
    fadeIn = false,
    fadex = "",
    fadey = "",
    tag = "",
    fps = 12,
    frames = "",
    triggerFlag = "",
    playOnce = false,
    resetFlag = "",
    resetFrame = 0,
    speedSlider = "",
    alphaExpression = "",
    frameIndexFlag = "",
    textureIndexFlag = "",
    overrideFrameCounter = "",
    overrideTextureCounter = "",
    overridePositionX = "",
    overridePositionY = "",
    overrideSpeedX = "",
    overrideSpeedY = "",
    deltaPositionX = "",
    deltaPositionY = "",
    overrideScrollX = "",
    overrideScrollY = "",
    overrideScale = "",
    overrideRotation = "",
    overrideRotationSpeed = "",
    overrideRotationOriginX = "",
    overrideRotationOriginY = "",
    expressionType = 0,
}

--[[
modifiedAnimatedParallax.fieldOrder = {
    "texture", "only", "exclude", "tag",
    "flag", "notflag", "blendmode", "color",
    "x", "y", "scrollx", "scrolly",
    "speedx", "speedy", "fadex", "fadey",
    "alpha",
    "fps", "frames", "triggerFlag", "playOnce", "resetFlag", "resetFrame",
    "speedSlider", "alphaExpression",
    "frameIndexFlag", "textureIndexFlag",
    "overrideFrameCounter", "overrideTextureCounter",
    "overridePositionX", "overridePositionY", "overrideSpeedX", "overrideSpeedY",
    "deltaPositionX", "deltaPositionY",
    "overrideScrollX", "overrideScrollY", "overrideScale",
    "overrideRotation", "overrideRotationSpeed", "overrideRotationOriginX", "overrideRotationOriginY",
    "expressionType",
}
]]

local fieldInformation = table.shallowcopy(parallax.fieldInformation())
fieldInformation.fps = {
    fieldType = "number",
}
fieldInformation.resetFrame = {
    fieldType = "integer",
}
fieldInformation.frameIndexFlag = {
    fieldType = "list_scroll",
    elementSeparator = "|",
    elementDefault = "",
}
fieldInformation.textureIndexFlag = {
    fieldType = "list_scroll",
    elementSeparator = "|",
    elementDefault = "",
}
fieldInformation.expressionType = {
    fieldType = "integer",
    options = {
        ["Chronia Math Expression"] = 0,
        ["Frost Session Expression"] = 1,
    },
    editable = false,
}
modifiedAnimatedParallax.fieldInformation = fieldInformation

modifiedAnimatedParallax.associatedMods = function(style)
    local result = { "ChroniaHelper" }
    local textureMods = parallax.associatedMods(style)
    if textureMods then
        for _, modName in ipairs(textureMods) do
            if modName ~= "ChroniaHelper" then
                table.insert(result, modName)
            end
        end
    end
    return result
end

return modifiedAnimatedParallax
