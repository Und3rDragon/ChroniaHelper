local refill = {}

refill.name = "ChroniaHelper/RefillInstant"
refill.depth = -100
refill.placements = {
    {
        name = "default",
        data = {
            freeze = 3,
            fewerMode = "AnyOne",
            resetMode = "All",
            fewerDashes = -1,
            resetDashes = -1,
            fewerStamina = 20,
            resetStamina = 110,
            changePlayerMax = false,
            sprite = "",
            spriteColor = "ffffff",
            touchSound = "",
            outlineColor = "000000",
            outlineWidth = 1,
            bloomAlpha = 0.8,
            bloomRadius = 16,
            particleShatterColor1 = "",
            particleShatterColor2 = "",
            particleGlowColor1 = "",
            particleGlowColor2 = "",
            waveFrequency = 0.6,
            waveRadius = 2,
            waveMode = "Vertical",
            depth = -100,
            flagOnCollected = "Chronia_Refill_Flag_On_Collected",
            moreCustomOptions = false
        }
    }
}

refill.fieldOrder = {
    "x",
    "y",
    "sprite",
    "depth",
    "resetDashes",
    "fewerMode",
    "fewerDashes",
    "resetMode",
    "fewerStamina",
    "resetStamina",
    "freeze",
    "changePlayerMax",
    "flagOnCollected",
    "moreCustomOptions",
    "spriteColor",
    "touchSound",
    "outlineColor",
    "outlineWidth",
    "bloomAlpha",
    "bloomRadius",
    "particleShatterColor1",
    "particleShatterColor2",
    "particleGlowColor1",
    "particleGlowColor2",
    "waveFrequency",
    "waveRadius",
    "waveMode"
}

refill.fieldInformation = {
    freeze = {
        fieldType = "integer",
        allowEmpty = false,
        minimumValue = 0
    },
    fewerMode = {
        fieldType = "string",
        allowEmpty = false,
        options = {
            "None",
            "AnyOne",
            "Dashes",
            "Stamina",
            "All"
        },
        editable = false
    },
    resetMode = {
        fieldType = "string",
        allowEmpty = false,
        options = {
            "None",
            "Dashes",
            "Stamina",
            "All",
            "RandomAnyOne",
            "RandomDashes",
            "RandomStamina",
            "RandomAll"
        },
        editable = false
    },
    fewerDashes = {
        fieldType = "integer",
        allowEmpty = false
    },
    resetDashes = {
        fieldType = "integer",
        allowEmpty = false
    },
    fewerStamina = {
        fieldType = "number",
        allowEmpty = false
    },
    resetStamina = {
        fieldType = "number",
        allowEmpty = false
    },
    spriteColor = {
        fieldType = "color",
        allowXNAColors = true,
        allowEmpty = false,
        useAlpha = true
    },
    outlineColor = {
        fieldType = "color",
        allowXNAColors = true,
        allowEmpty = true,
        useAlpha = true
    },
    outlineWidth = {
        fieldType = "integer",
        allowEmpty = false,
        minimumValue = 0
    },
    bloomAlpha = {
        fieldType = "number",
        allowEmpty = false,
        minimumValue = 0
    },
    bloomRadius = {
        fieldType = "number",
        allowEmpty = false,
        minimumValue = 0
    },
    particleShatterColor1 = {
        fieldType = "color",
        allowXNAColors = true,
        allowEmpty = true,
        useAlpha = true
    },
    particleShatterColor2 = {
        fieldType = "color",
        allowXNAColors = true,
        allowEmpty = true,
        useAlpha = true
    },
    particleGlowColor1 = {
        fieldType = "color",
        allowXNAColors = true,
        allowEmpty = true,
        useAlpha = true
    },
    particleGlowColor2 = {
        fieldType = "color",
        allowXNAColors = true,
        allowEmpty = true,
        useAlpha = true
    },
    waveFrequency = {
        fieldType = "number",
        allowEmpty = false,
        minimumValue = 0
    },
    waveRadius = {
        fieldType = "number",
        allowEmpty = false
    },
    waveMode = {
        fieldType = "string",
        allowEmpty = false,
        options = {
            "None",
            "Vertical",
            "Horizontal",
            "ForwardSlash",
            "BackSlash",
            "Clockwise",
            "CounterClockwise"
        },
        editable = false
    }
}

refill.ignoredFields = function(entity)
    local attrs = {
        "_id",
        "_name"
    }

    if entity.fewerMode == "None" then
        table.insert(attrs, "fewerDashes")
        table.insert(attrs, "fewerStamina")
    end

    if entity.resetMode == "None" then
        table.insert(attrs, "resetDashes")
        table.insert(attrs, "resetStamina")
    end

    if not entity.moreCustomOptions then
        local customAttrs = {
            "spriteColor",
            "touchSound",
            "outlineColor",
            "outlineWidth",
            "bloomAlpha",
            "bloomRadius",
            "particleShatterColor1",
            "particleShatterColor2",
            "particleGlowColor1",
            "particleGlowColor2",
            "waveFrequency",
            "waveRadius",
            "waveMode"
        }
        for _, attr in ipairs(customAttrs) do
            table.insert(attrs, attr)
        end
    end

    return attrs
end

refill.texture = function(room, entity)
    return entity.resetDashes == 2 and "objects/refillTwo/idle00" or "objects/refill/idle00"
end

refill.depth = function(room, entity)
    return entity.depth
end

return refill
