return {
    name = "ChroniaHelper/ActiveFontRenderer",
    defaultData = {
        only = "*",
        exclude = "",
        flag = "",
        notflag = "",
        tag = "",
        x = 0.0,
        y = 0.0,
        scrollx = 1.0,
        scrolly = 1.0,
        alpha = 1.0,
        dialogID = "app_ending",
        Scale = "1",
        LanguageScaleSpecify = "",
        originX = 0.5,
        originY = 0.5,
        fontColor = "ffffff",
        outlineColor = "000000",
        outlineThickness = 2.0,
    },
    fieldOrder = {
        "only", "exclude", "flag", "notflag", "tag",
        "x", "y", "scrollx", "scrolly", "alpha",
        "dialogID", "fontColor", "outlineColor", "outlineThickness",
        "Scale", "LanguageScaleSpecify", "originX", "originY",
    },
    canBackground = true,
    canForeground = true,
    fieldInformation = {
        alpha = {
            minimumValue = 0.0,
            maximumValue = 1.0,
        },
        fontColor = {
            fieldType = "color",
            useAlpha = true,
        },
        outlineColor = {
            fieldType = "color",
            useAlpha = true,
        },
        outlineThickness = {
            minimumValue = 0.0,
        },
        originX = {
            minimumValue = 0.0,
            maximumValue = 1.0,
        },
        originY = {
            minimumValue = 0.0,
            maximumValue = 1.0,
        },
        LanguageScaleSpecify = {
            fieldType = "list",
            elementOptions = {
                fieldType = "list",
                elementOptions = {
                    options = {
                        "brazilian",
                        "french",
                        "german",
                        "italian",
                        "japanese",
                        "korean",
                        "russian",
                        "simplifiedchinese",
                        "spanish",
                    },
                    editable = true,
                },
                minimumElements = 2,
                maximumElements = 3,
            },
            elementSeparator = ';',
        },
    },
}
