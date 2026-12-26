local fieldOptions = require("mods").requireFromPlugin("helpers.field_options")

return {
    name = "ChroniaHelper/CameraTargetPinLerpFadeTimeTrigger",
    placements = {
        name = "trigger",
        data = {
            width = 8,
            height = 8,
            pinTag = "cameraTarget",
            lerpStart = 0.0,
            lerpEnd = 1.0,
            duration = 1.0,
            easing = "Linear",
            adaptive = false,
        },
    },
    fieldInformation = {
        lerpStart = {
            fieldType = "number",
        },
        lerpEnd = {
            fieldType = "number",
        },
        duration = {
            fieldType = "number",
            minimumValue = 0.0,
        },
        easing = fieldOptions.easeMode,
    },
    fieldOrder = {
        "x", "y", "width", "height",
        "pinTag", "lerpStart", "lerpEnd", "duration", "easing", "adaptive",
    },
}
