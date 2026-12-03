local drawableRect = require("structs.drawable_rectangle")
local drawableText = require("structs.drawable_text")

return {
    name = "ChroniaHelper/EntityMuter",
    placements = {
        name = "main",
        data = {
            width = 8,
            height = 8,
            Types = "",
            all = true,
        }
    },
    fieldOrder = {"x", "y", "width", "height", "Types", "all"},
    sprite = function(room, entity)
        return {
            drawableRect.fromRectangle("bordered", entity.x, entity.y, entity.width, entity.height,
            {0.4, 0.4, 0.4, 0.3}, {0.4, 0.4, 0.4, 1}),
            drawableText.fromText("Mute", entity.x, entity.y, entity.width, entity.height, nil, 0.5)
        }
    end,
    depth = -100000,
}
