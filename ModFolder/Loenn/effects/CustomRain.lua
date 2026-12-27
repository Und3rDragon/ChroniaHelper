return {
    name = "ChroniaHelper/CustomRain",
    defaultData = { 
        only ="*", 
        exclude="", 
        flag = "", 
        notflag = "", 
        tag="",
        Scrollx=1.0, 
        Scrolly=1.0, 
        angle=270.0, 
        angleDiff=2.86, 
        speedMult=1.0, 
        Amount="240", 
        Colors="161933", 
        alpha=1.0,
        windStrength = 0,
        updateInterval = -1,
        fadingX = "", 
        fadingY = "",
    },
    fieldOrder = {
        "only", "exclude", "flag", "notflag", "Scrollx","Scrolly","speedMult","updateInterval","Amount","Colors","alpha"
    },
    canBackground = true,
    fieldInformation = {
        Colors = {
            fieldType = "list_scroll",
            elementOptions = {
                fieldType = "color",
            },
        },
        fadingX = {
            fieldType = "list_scroll",
            elementOptions = {
                fieldType = "list_scroll",
                minimumElements = 4,
                maximumElements = 4,
            },
            elementSeparator = ";",
        },
        fadingY = {
            fieldType = "list_scroll",
            elementOptions = {
                fieldType = "list_scroll",
                minimumElements = 4,
                maximumElements = 4,
            },
            elementSeparator = ";",
        },
        updateInterval = {
            fieldType = "integer",
            minimumValue = -1,
        },
        --[[
        Amount = {
            fieldType = "integer",
            minimumValue = 0,
        },
        ]]
    },
}