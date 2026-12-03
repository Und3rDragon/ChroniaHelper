local cloudscapeDynamic = {}

cloudscapeDynamic.name = "ChroniaHelper/CloudscapeDynamic"
cloudscapeDynamic.canBackground = true
cloudscapeDynamic.canForeground = true

cloudscapeDynamic.associatedMods = {"ChroniaHelper", "CommunalHelper"}

--[[
cloudscapeDynamic.fieldOrder = {
    "seed", "colors", "bgColor", "hasBackgroundColor", "alpha", "additive",
    "innerRadius", "outerRadius", "rings",
    "innerDensity", "outerDensity", "innerRotation", "outerRotation", "rotationExponent",
    "offsetX", "offsetY", "parallaxX", "parallaxY", "deltaOffsetX", "deltaOffsetY", "zoomBehavior",
    "lightning", "lightningColors", "lightningFlashColor",
    "lightningMinDelay", "lightningMaxDelay", "lightningMinDuration", "lightningMaxDuration", "lightningIntensity"
}
]]

cloudscapeDynamic.fieldInformation = {
    colors = {
        fieldType = "list_scroll",
        elementSeparator = ",",
        elementDefault = "ffffffff",
        elementOptions = {
            fieldType = "color",
            useAlpha = true
        }
    },
    bgColor = {
        fieldType = "color",
        useAlpha = true
    },
    rings = {
        fieldType = "integer",
        minimumValue = 2
    },
    lightningColors = {
        fieldType = "list_scroll",
        elementSeparator = ",",
        elementDefault = "ffffff",
        elementOptions = {
            fieldType = "color",
            useAlpha = true
        }
    },
    lightningFlashColor = {
        fieldType = "color",
        useAlpha = true,
    },
    lightningMinDelay = {
        minimumValue = 0.0
    },
    lightningMaxDelay = {
        minimumValue = 0.0
    },
    lightningMinDuration = {
        minimumValue = 0.0
    },
    lightningMaxDuration = {
        minimumValue = 0.0
    },
    lightningIntensity = {
        minimumValue = 0.0,
        maximumValue = 1.0
    },
    innerDensity = {
        minimumValue = 0.0,
        maximumValue = 2.0
    },
    outerDensity = {
        minimumValue = 0.0,
        maximumValue = 2.0
    },
    rotationExponent = {
        minimumValue = 1.0
    },
    zoomBehavior = {
        fieldType = "integer",
        options = { 
            ["StaySame"] = 0, 
            ["Adjust"]  = 1,
        },
        editable = false
    }
}

cloudscapeDynamic.defaultData = {
    seed = "",
    colors = "6d8adaff,aea0c1ff,d9cbbcff",
    bgColor = "4f9af7ff",
    innerRadius = "40",
    outerRadius = "400",
    rings = 24,
    lightning = false,
    lightningColors = "384bc8ff,7a50d0ff,c84dddff,3397e2ff",
    lightningFlashColor = "ffffffff",
    lightningMinDelay = 5.0,
    lightningMaxDelay = 40.0,
    lightningMinDuration = 0.5,
    lightningMaxDuration = 1.0,
    lightningIntensity = 0.4,
    offsetX = "0",
    offsetY = "0",
    parallaxX = "0.05",
    parallaxY = "0.05",
    deltaOffsetX = "0",
    deltaOffsetY = "0",
    innerDensity = 1.0,
    outerDensity = 1.0,
    innerRotation = "0.002",
    outerRotation = "0.2",
    rotationExponent = 2.0,
    hasBackgroundColor = true,
    additive = false,
    alpha = "1",
    zoomBehavior = 0,
}

return cloudscapeDynamic
