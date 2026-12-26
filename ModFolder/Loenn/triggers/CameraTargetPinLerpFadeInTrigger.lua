local fieldOptions = require("mods").requireFromPlugin("helpers.field_options")

return {
    name = "ChroniaHelper/CameraTargetPinLerpFadeInTrigger",
    placements = {
        name = "trigger",
        data = {
            width = 8,
            height = 8,
            pinTag = "cameraTarget",
            lerpStart = 0.0,
            lerpEnd = 1.0,
            positionMode = "NoEffect",
            stopPinningWhenLeave = true,
            adaptive = false,
        },
    },
    fieldInformation = {
        positionMode = fieldOptions.positionMode,
        lerpStart = {
            fieldType = "number",
        },
        lerpEnd = {
            fieldType = "number",
        },
    },
    fieldOrder = {
        "x", "y", "width", "height",
        "pinTag", "lerpStart", "lerpEnd", "positionMode", "stopPinningWhenLeave", "adaptive",
    },
}
