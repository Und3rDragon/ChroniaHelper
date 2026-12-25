local mods = require("mods")
local menubar = require("ui.menubar")
local loadedState = require("loaded_state")
local dependencyFinder = require("dependencies")
local languageRegistry = require("language_registry")
local notifications = require("ui.notification")
local utils = require("utils")
local filesystem = require("utils.filesystem")
local tasks = require("utils.tasks")
local mapcoder = require("mapcoder")
local sideStruct = require("structs.side")
local yaml = require("lib.yaml")

local library = {}

-- Menu entry key, shared by the language file and the injected button.
local MENU_KEY = "ChroniaHelper_completeDependencies"
local INJECT_FLAG = "ChroniaHelper_HaveCompleteDependencies"

-- Reads a localized menubar text, falling back to the given default.
local function lang(key, fallback)
    local text = languageRegistry.getLanguage().ui.menubar[key]

    if type(text) == "table" and text._exists == false then
        return fallback
    end

    return tostring(text)
end

local function notify(key, fallback, ...)
    notifications.notify(string.format(lang(key, fallback), ...))
end

-- Walks the real folder tree, collecting every map file of the mod that is currently opened.
local function collectMapFiles(folder, files)
    files = files or {}

    if not filesystem.isDirectory(folder) then
        return files
    end

    for entry, _ in filesystem.listDir(folder) do
        if entry ~= "." and entry ~= ".." then
            local path = utils.joinpath(folder, entry)
            local attributes = filesystem.pathAttributes(path)

            if attributes then
                if attributes.mode == "directory" then
                    collectMapFiles(path, files)
                elseif attributes.mode == "file" and utils.fileExtension(entry) == "bin" then
                    table.insert(files, path)
                end
            end
        end
    end

    return files
end

-- Collects the mods used by all the given maps. Runs as a task, map decoding yields.
local function analyzeMaps(files, callback)
    return tasks.newTask(function(task)
        local usedMods = {}
        local decoded = 0

        for _, filename in ipairs(files) do
            local data = mapcoder.decodeFile(filename)

            if data then
                local mapSide = sideStruct.decode(data)

                if mapSide then
                    mapSide.meta = mapSide.meta or {}
                    decoded = decoded + 1

                    for modName, _ in pairs(dependencyFinder.analyzeSide(mapSide)) do
                        usedMods[modName] = true
                    end

                    -- Rooms named "_bb_global" (or starting with it) belong to bitsbolts, which map content alone cannot reveal.
                    for _, room in ipairs(mapSide.map.rooms or {}) do
                        if room.name and utils.startsWith(room.name, "_bb_global") then
                            usedMods["bitsbolts"] = true
                        end
                    end
                end
            end
        end

        tasks.update({ mods = usedMods, maps = decoded })
    end, callback)
end

-- Writes every dependency the maps use into the mod's everest.yaml.
local function applyDependencies(metadata, scanned)
    local ownNames = table.flip(mods.getModNamesFromMetadata(metadata))
    local declaredNames = table.flip(mods.getDependencyModNames(metadata))

    local newDependencies = {}
    local added = {}

    for _, dependency in ipairs(metadata[1].Dependencies or {}) do
        table.insert(newDependencies, dependency)
    end

    local missing = {}

    local usedMods = scanned.mods

    for modName, _ in pairs(usedMods) do
        if not ownNames[modName] and not declaredNames[modName] then
            table.insert(missing, modName)
        end
    end

    table.sort(missing)

    for _, modName in ipairs(missing) do
        local modInfo = mods.findLoadedMod(modName)

        -- Version stays empty for a mod that is used by the maps but not installed.
        table.insert(newDependencies, {
            Name = modName,
            Version = modInfo and modInfo.Version or nil,
        })
        table.insert(added, modName)
    end

    -- Same rule as the vanilla dependency window: Everest must be declared, with a version.
    local everestVersion = mods.getEverestVersion()
    local everestCoreName = mods.everestCoreModName or mods.everestCoreName
    local hasEverest = false

    for _, dependency in ipairs(newDependencies) do
        if dependency.Name == mods.everestModName or dependency.Name == everestCoreName then
            hasEverest = true

            if not dependency.Version then
                dependency.Version = everestVersion
            end
        end
    end

    if not hasEverest then
        table.insert(newDependencies, {
            Name = mods.everestModName,
            Version = everestVersion,
        })
        table.insert(added, mods.everestModName)
    end

    if #added == 0 then
        notify("ChroniaHelper_completeDeps_none", "Scanned %d maps, no missing dependencies.", scanned.maps)
        return false
    end

    local newMetadata = utils.deepcopy(metadata)

    -- Editor only information must not reach the yaml file.
    for key, _ in pairs(newMetadata) do
        if type(key) == "string" and utils.startsWith(key, "_") then
            newMetadata[key] = nil
        end
    end

    newDependencies = table.sortby(newDependencies, function(dependency)
        return dependency.Name or ""
    end)()

    newMetadata[1].Dependencies = newDependencies

    local yamlName = mods.findEverestYamlOrDefault(metadata._mountPoint)

    if not yamlName then
        notify("ChroniaHelper_completeDeps_failed", "Failed to write everest.yaml.")
        return false
    end

    local realFilename = utils.joinpath(love.filesystem.getRealDirectory(metadata._mountPoint), yamlName)
    local success = yaml.write(realFilename, newMetadata)

    -- The mod metadata cache has to be reloaded, otherwise the editor keeps the old list.
    mods.readModMetadata(metadata._path, metadata._mountPoint, metadata._folderName)

    if not success then
        notify("ChroniaHelper_completeDeps_failed", "Failed to write everest.yaml.")
        return false
    end

    notify("ChroniaHelper_completeDeps_added", "Scanned %d maps, added %d dependencies: %s",
        scanned.maps, #added, table.concat(added, ", "))

    return true
end

-- Scans every map of the opened mod and completes its everest.yaml dependencies.
local function completeDependencies()
    local filename = loadedState.filename

    if not loadedState.side then
        notify("ChroniaHelper_completeDeps_noMap", "No map is loaded.")
        return false
    end

    local modPath = mods.getFilenameModPath(filename)

    if not modPath then
        notify("ChroniaHelper_completeDeps_unpackaged", "This map is not inside a mod folder.")
        return false
    end

    local metadata = mods.getModMetadataFromPath(modPath)

    if not metadata or not metadata[1] then
        notify("ChroniaHelper_completeDeps_noYaml", "This mod has no everest.yaml.")
        return false
    end

    local modRoot = love.filesystem.getRealDirectory(metadata._mountPoint)

    if not modRoot then
        notify("ChroniaHelper_completeDeps_noYaml", "This mod has no everest.yaml.")
        return false
    end

    local files = collectMapFiles(utils.joinpath(modRoot, "Maps"))

    if #files == 0 then
        notify("ChroniaHelper_completeDeps_noMaps", "No maps found in the mod's Maps folder.")
        return false
    end

    analyzeMaps(files, function(task)
        if not task.success or not task.result or task.result.maps < 1 then
            notify("ChroniaHelper_completeDeps_failed", "Failed to write everest.yaml.")
            return
        end

        applyDependencies(metadata, task.result)
    end)

    return true
end

library.completeDependencies = completeDependencies

-- Injects the plain text button at the end of the Edit menu.
local function inject()
    local editMenu = nil

    for _, menu in ipairs(menubar.menubar) do
        if menu[1] == "edit" then
            editMenu = menu[2]
            break
        end
    end

    if not editMenu then
        return
    end

    table.insert(editMenu, {})
    table.insert(editMenu, { MENU_KEY, completeDependencies })
end

if not rawget(menubar, INJECT_FLAG) then
    rawset(menubar, INJECT_FLAG, true)
    inject()
end

return library
