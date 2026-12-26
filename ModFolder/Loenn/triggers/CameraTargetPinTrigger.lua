return {
    name = "ChroniaHelper/CameraTargetPinTrigger",
    placements = {
        name = "trigger",
        data = {
            width = 8,
            height = 8,
            pinTag = "cameraTarget",
            lerp = 1.0,
            adaptive = false,
        },
    },
    fieldInformation = {
        lerp = {
            fieldType = "number",
        },
    },
    fieldOrder = {
        "x", "y", "width", "height",
        "pinTag", "lerp", "adaptive",
    },
}
