local drawableRect = require("structs.drawable_rectangle")
local drawableText = require("structs.drawable_text")

return {
    name = "ChroniaHelper/LightningMuter",
    placements = {
        name = "lightning",
        data = {
            width = 8,
            height = 8,
            flag = "LightningMuter",
            AudioPlayingClass = "",
        }
    },
    fieldOrder = {"x", "y", "width", "height", "flag", "AudioPlayingClass"},
    sprite = function(room, entity)
        return {
            drawableRect.fromRectangle("bordered", entity.x, entity.y, entity.width, entity.height,
            {0.55, 0.97, 0.96, 0.4}, {0.99, 0.96, 0.47, 1}),
            drawableText.fromText("Lightning Mute", entity.x, entity.y, entity.width, entity.height, nil, 0.5)
        }
    end,
    depth = -100000,
}
