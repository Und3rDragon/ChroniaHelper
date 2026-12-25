using Celeste.Mod.MaxHelpingHand.Module;
using Celeste.Mod.MaxHelpingHand.Triggers;
using ChroniaHelper.Cores.Graphical;
using ChroniaHelper.Entities;
using ChroniaHelper.Imports;
using ChroniaHelper.Utils;
using ChroniaHelper.Utils.ChroniaSystem;
using Microsoft.Xna.Framework.Input;
using MonoMod.Cil;
using MonoMod.Utils;
using YoctoHelper.Hooks;
using static ChroniaHelper.Cores.ExtendedAttributes;

namespace ChroniaHelper.Cores;

public static class MapProcessor
{
    [LoadHook]
    public static void Load()
    {
        On.Celeste.Level.Begin += OnLevelBegin;
        On.Celeste.Level.End += OnLevelEnd;
        On.Celeste.SaveData.Start += OnSaveDataStart;
        On.Celeste.Level.LoadLevel += OnLevelLoadLevel;
        On.Celeste.MapData.Load += OnMapDataLoad;
        On.Celeste.LevelLoader.LoadingThread += OnLevelReload;
        On.Celeste.SaveData.LoadModSaveData += OnLoadModSaveData;
        On.Celeste.Level.Update += OnLevelUpdate;
        On.Celeste.Level.Reload += LevelReload;
        On.Monocle.Scene.Update += GlobalUpdate;
        On.Celeste.Player.IntroRespawnEnd += AfterRespawn;
        On.Celeste.LevelLoader.StartLevel += OnLevelStart;
        On.Celeste.LevelLoader.LoadingThread_Safe += OverrideLoadingThread;

        if (!Md.FrostHelperLoaded)
        {
            IL.Celeste.BloomRenderer.Apply += BloomRenderer_Apply;
        }
    }

    [UnloadHook]
    public static void Unload()
    {
        On.Celeste.Level.Begin -= OnLevelBegin;
        On.Celeste.Level.End -= OnLevelEnd;
        On.Celeste.SaveData.Start -= OnSaveDataStart;
        On.Celeste.Level.LoadLevel -= OnLevelLoadLevel;
        On.Celeste.MapData.Load -= OnMapDataLoad;
        On.Celeste.LevelLoader.LoadingThread -= OnLevelReload;
        On.Celeste.SaveData.LoadModSaveData -= OnLoadModSaveData;
        On.Celeste.Level.Update -= OnLevelUpdate;
        On.Celeste.Level.Reload -= LevelReload;
        On.Monocle.Scene.Update -= GlobalUpdate;
        On.Celeste.Player.IntroRespawnEnd -= AfterRespawn;
        On.Celeste.LevelLoader.StartLevel -= OnLevelStart;
        On.Celeste.LevelLoader.LoadingThread_Safe -= OverrideLoadingThread;

        if (!Md.FrostHelperLoaded)
        {
            IL.Celeste.BloomRenderer.Apply -= BloomRenderer_Apply;
        }
    }

    // Variables

    public static AreaKey areakey;
    public static MapData mapdata;
    public static int saveSlotIndex;
    public static Level level = null;

    public static Dictionary<int, Entity> SlicedEntities(List<Entity> specificList = null)
    {
        Dictionary<int, Entity> e = new();
        if (specificList == null)
        {
            foreach (var item in level.Entities)
            {
                e[item.GetID()] = item;
            }
        }
        else
        {
            foreach (var item in specificList)
            {
                e[item.GetID()] = item;
            }
        }

        return e;
    }

    /// <summary>
    /// Entity Dummies for Recycling Components
    /// </summary>
    public static BaseEntity dummyNormal = new(),
        dummyGlobal = new() { Tag = Tags.Global },
        dummyFrozenUpdate = new() { Tag = Tags.FrozenUpdate },
        dummyHUD = new() { Tag = Tags.HUD },
        dummyPersistent = new() { Tag = Tags.Persistent },
        dummyTransitionUpdate = new() { Tag = Tags.TransitionUpdate },
        dummyPauseUpdate = new() { Tag = Tags.PauseUpdate };
        

    public static bool isRespawning = false;
    public static Vector2 camOffset = Vector2.Zero;

    // Session
    
    public static Dictionary<string, Session.Slider> sliders = new();
    
    //BG Switch references
    
    public static Grid bgSolidTilesGrid (Level level) => CreateBgtileGrid(level);
    public static Solid bgModeSolidTiles(Level level) => new Solid(new Vector2((float)level.Bounds.Left, (float)level.Bounds.Top), 1f, 1f, true)
    {
        AllowStaticMovers = false,
        Collidable = bgMode,
        Collider = ((bgMode || BgEntityInLevel(level)) ? bgSolidTilesGrid(level) : null),
        EnableAssistModeChecks = false,
    };
    public static Entity bgSolidTiles(Level level) => new Entity(new Vector2((float)level.Bounds.Left, (float)level.Bounds.Top))
    {
        Collidable = true,
        Collider = bgSolidTilesGrid(level),
    };
    public static bool bgMode = false;

    // Hooks

    public static void OverrideLoadingThread(On.Celeste.LevelLoader.orig_LoadingThread_Safe orig,
        LevelLoader self)
    {
        orig(self);

        if (Md.Session != null)
        {
            if (Md.Session.OverrideLightingColor != null)
            {
                self.Level.Lighting.BaseColor = ((CColor)Md.Session.OverrideLightingColor).Parsed();
            }
        }
    }

    private static void OnLevelStart(On.Celeste.LevelLoader.orig_StartLevel orig, LevelLoader self)
    {
        if (Md.Session.OverrideBloomStrength.HasValue)
        {
            self.Level.Bloom.Strength = Md.Session.OverrideBloomStrength.Value;
        }

        orig(self);
    }

    public static void AfterRespawn(On.Celeste.Player.orig_IntroRespawnEnd orig, Player self)
    {
        orig(self);

        level.Add(dummyPersistent);
    }

    public static void OnLevelBegin(On.Celeste.Level.orig_Begin orig, Level self)
    {
        orig(self);

        level = self;
        
        Md.Session.LevelStartTime = DateTime.Now;

        Md.Session.RestoreScreenshake = Celeste.Settings.Instance.ScreenShake;
        Celeste.Settings.Instance.ScreenShake = Md.Session.ModifiedScreenshake;

        self.Add(dummyGlobal);
        self.Add(PlayerIndicatorZoneMonitor.Instance);

        Md.Session.SkipConfirmationThisSession = false;
    }
    
    public static void OnLevelEnd(On.Celeste.Level.orig_End orig, Level self)
    {
        level = self;
        
        dummyGlobal.RemoveSelf();
        PlayerIndicatorZoneMonitor.Instance.RemoveSelf();

        Celeste.Settings.Instance.ScreenShake = Md.Session.RestoreScreenshake;

        orig(self);
    }
    
    public static Tuple<int, SaveData> currentSaveData = null;
    private static void OnSaveDataStart(On.Celeste.SaveData.orig_Start orig, SaveData self, int index)
    {
        orig(self, index);

        currentSaveData = new (index, self);
    }

    public static int totalMaxID = -1;
    private static void OnLevelLoadLevel(On.Celeste.Level.orig_LoadLevel orig, Level level, Player.IntroTypes intro, bool isFromLoader)
    {
        MaP.level = level;
        camOffset = level.CameraOffset;
        mapdata = level.Session.MapData;
        areakey = level.Session.MapData.Area;
        
        // Apply Session Dynamic Data
        object _slider = new DynamicData(level.Session).Get("_Sliders");
        sliders = (Dictionary<string, Session.Slider>)_slider;
        
        level.Add(dummyNormal, dummyHUD, dummyTransitionUpdate, dummyFrozenUpdate, dummyPauseUpdate);

        // Apply Flag Timer Trigger flags
        foreach (var flag in Md.SaveData.FlagTimerS.Keys)
        {
            if (Md.SaveData.FlagTimerS[flag] > 0)
            {
                flag.SetFlag(true);
            }
        }
        
        // Pre whole-searching process
        Md.Session.FlagButtonRegistry.Clear();
        string flagName;
        HashSet<string> switches = new()
        { 
            "ChroniaHelper/RealFlagSwitch", 
            "ChroniaHelper/RealFlagSwitchAlt", 
            "ChroniaHelper/RealFlagSwitch2" 
        };
        HashSet<string> fntEntities = new()
        {
            "ChroniaHelper/FntDisplayZoneHD",
            "ChroniaHelper/FntDisplayZone",
            "ChroniaHelper/FntDisplayerHD",
            "ChroniaHelper/FntDisplayer"
        };
        List<string> fntSources = new();
        
        // Do a whole entity search
        var levels = level.Session.MapData.Levels;
        foreach (var lv in levels)
        {
            foreach (var item in lv.Entities)
            {
                totalMaxID = int.Max(totalMaxID, item.ID);

                if (switches.Contains(item.Name))
                {
                    // Can get the Entity ID here
                    flagName = item.Values["flag"].ToString().Trim();
                    RegisterSwitchFlags(flagName, item.ID);
                }

                if (fntEntities.Contains(item.Name))
                {
                    string[] paths = item.Values["textures"].ToString().Split(',', StringSplitOptions.TrimEntries);
                    foreach(var path in paths)
                    {
                        fntSources.Add(path);
                    }
                }
            }
        }
        
        // Post-whole-search process
        // Sort Flag Button lists
        foreach (var item in Md.Session.FlagButtonRegistry)
        {
            Md.Session.FlagButtonRegistry[item.Key] = item.Value.Distinct().ToList();
        }
        // Create Fnt Session Data
        foreach(var item in fntSources.Distinct())
        {
            new FntData.SessionData(item);
        }

        isRespawning = (intro != Player.IntroTypes.Transition);
        orig.Invoke(level, intro, isFromLoader);
        isRespawning = false;
        
        // level grid and bg switch
        level.Session.SetFlag("bg_mode", bgMode);
        level.SolidTiles.Collidable = !bgMode;

        // Apply level lighting
        if (Md.Session.OverrideLightingColor != null)
        {
            level.Lighting.BaseColor = ((CColor)Md.Session.OverrideLightingColor).Parsed();
        }
    }
    
    
    private static void OnMapDataLoad(On.Celeste.MapData.orig_Load orig, MapData map)
    {
        mapdata = map;

        orig.Invoke(map);
    }

    private static void OnLevelReload(On.Celeste.LevelLoader.orig_LoadingThread orig, LevelLoader self)
    {
        level = self.Level;
        
        orig(self);

        // Flag Carousel Trigger State reset
        foreach (var item in Md.Session.FlagCarouselState.Keys)
        {
            Md.Session.FlagCarouselState[item] = false;
        }
    }

    private static void LevelReload(On.Celeste.Level.orig_Reload orig, Level self)
    {
        level = self;

        // Only once after respawn, not when into the room
        orig(self);
    }

    public static void OnLoadModSaveData(On.Celeste.SaveData.orig_LoadModSaveData orig, int index)
    {
        saveSlotIndex = index;
        orig(index);
    }
    
    public static void OnLevelUpdate(On.Celeste.Level.orig_Update orig, Level self)
    {
        orig(self);
        
        level = self;

        string languageFlag = $"ChroniaHelper_Language_{Dialog.Language?.Id ?? "english"}";
        self.Session.Flags.RemoveWhere((flag) =>
            flag.IsNotNull() && flag.StartsWith("ChroniaHelper_Language_") && flag != languageFlag
        );
        languageFlag.SetFlag(true);
        
        // Flag Button Flag setup
        if (Md.Session.FlagButtonRegistry != null)
        {
            foreach (var item in Md.Session.FlagButtonRegistry)
            {
                if (IsSwitchFlagCompleted(item.Key))
                {
                    level.Session.SetFlag(item.Key, true);
                }
            }
        }

        // Flag Timer Trigger
        foreach (var timer in Md.Session.FlagTimer.Keys)
        {
            Md.Session.FlagTimer[timer] = Monocle.Calc.Approach(Md.Session.FlagTimer[timer], 0f, Monocle.Engine.DeltaTime);
            if (Md.Session.FlagTimer[timer] == 0f) {
                timer.SetFlag(false);
            }
        }
        
        // Screenshake update
        Md.Session.CurrentScreenshake = Celeste.Settings.Instance.ScreenShake;
        bool sc1 = Md.Session.CurrentScreenshake != Md.Session._CurrentScreenshake;
        bool sc2 = Md.Session.ModifiedScreenshake == Md.Session._ModifiedScreenshake;
        if (sc1 && sc2)
        {
            Md.Session.RestoreScreenshake = Md.Session.CurrentScreenshake;
        }
        Md.Session._CurrentScreenshake = Md.Session.CurrentScreenshake;
        Md.Session._ModifiedScreenshake = Md.Session.ModifiedScreenshake;
    }

    public static void GlobalUpdate(On.Monocle.Scene.orig_Update orig, Monocle.Scene self)
    {
        orig(self);

        if (Md.SaveData.IsNotNull())
        {
            // Flag Timer Trigger
            foreach (var timer in Md.SaveData.FlagTimerS.Keys)
            {
                Md.SaveData.FlagTimerS[timer] = Monocle.Calc.Approach(Md.SaveData.FlagTimerS[timer], 0f, Monocle.Engine.DeltaTime);
                if (Md.SaveData.FlagTimerS[timer] == 0f) {
                    timer.SetFlag(false);
                }
            }
        }
    }

    // Shortcuts and Properties

    public static Scene scene => Monocle.Engine.Scene;
    public static Level sceneAsLevel => scene is Level ? scene as Level : null;
    public static MouseState mouseState => Mouse.GetState();
    public static KeyboardState keyboardState => Keyboard.GetState();
    public static GamePadState gamePadState => GamePad.GetState(PlayerIndex.One);

    public static Vc2 cameraPos => level?.Camera?.Position ?? Vc2.Zero;
    public static Vc2 cameraCenter => cameraPos + Miscs.Screen.Size * 0.5f;
    public static Vc2 levelPos => new Vc2(level?.Bounds.Left ?? 0, level?.Bounds.Top ?? 0);
    /// <summary>
    /// Turns world position into a parallaxed position based on camera center
    /// Extended Camera concerned
    /// </summary>
    /// <param name="position"></param>
    /// <param name="parallax"></param>
    /// <returns></returns>
    public static Vc2 InParallax(this Vc2 position, Vc2 parallax)
    {
        return cameraCenter + (position - cameraCenter) * parallax;
    }
    /// <summary>
    /// Turns world position into a parallaxed position based on camera center
    /// But will set the position to a custom coordinates if parallax is zero
    /// Extended Camera concerned
    /// </summary>
    /// <param name="position"></param>
    /// <param name="parallax"></param>
    /// <param name="staticScreen"></param>
    /// <returns></returns>
    public static Vc2 InParallax(this Vc2 position, Vc2 parallax, Vc2 staticScreen)
    {
        Vc2 inparallax = position.InParallax(parallax);
        float X = parallax.X == 0 ? cameraPos.X + staticScreen.X : inparallax.X;
        float Y = parallax.Y == 0 ? cameraPos.Y + staticScreen.Y : inparallax.Y;
        return new Vc2(X, Y);
    }
    public static Vc2 CameraPos(this Level level) => level?.Camera.Position ?? Vc2.Zero;
    public static Vc2 CameraCenter(this Level level) => CameraPos(level) + new Vc2(160f, 90f);
    public static Vc2 LevelPos(this Level level) => new Vc2(level?.Bounds.Left ?? 0, level?.Bounds.Top ?? 0);
    public static Vc2 CameraPos(this Scene scene) => (scene as Level)?.Camera.Position ?? Vc2.Zero;
    public static Vc2 CameraCenter(this Scene scene) => CameraPos(scene as Level) + new Vc2(160f, 90f);
    public static Vc2 LevelPos(this Scene scene) => new Vc2((scene as Level)?.Bounds.Left ?? 0, (scene as Level)?.Bounds.Top ?? 0);
    
    // Methods and functions

    public static bool NormalRunCheck()
    {
        return level.Session.StartedFromBeginning || level.Session.RestartedFromGolden || PlayerCarryGolden();
    }
    
    public static bool PlayerCarryGolden()
    {
        Player entity = level.Tracker.GetEntity<Player>();
        if (entity == null)
            return false;

        foreach (Follower follower in entity.Leader.Followers)
        {
            if (follower.Entity is Strawberry && (follower.Entity as Strawberry).Golden && !(follower.Entity as Strawberry).Winged)
                return true;
        }
        return false;
    }
    
    // Touch Button
    
    // Check whether the group of touch switches is completed
    public static bool IsSwitchFlagCompleted(string flag)
    {
        if (!Md.Session.FlagButtonRegistry.ContainsKey(flag))
        {
            return true;
        }

        foreach (var item in Md.Session.FlagButtonRegistry[flag])
        {
            if (!item.GetFlag())
            {
                return false;
            }
        }
        
        return true;
    }

    // Creating slots for the flags
    public static void RegisterSwitchFlags(string name, int ID)
    {
        Md.Session.FlagButtonRegistry.Create(name, new());
        Md.Session.FlagButtonRegistry[name].Add($"ChroniaButtonFlag-{name}-ButtonID-{ID}");
    }

    // BG Tiles related
    
    public static Grid CreateBgtileGrid(this Level level)
    {
        Rectangle rectangle = new Rectangle(level.Bounds.Left / 8, level.Bounds.Y / 8, level.Bounds.Width / 8, level.Bounds.Height / 8);
        Rectangle tileBounds = level.Session.MapData.TileBounds;
        bool[,] array = new bool[rectangle.Width, rectangle.Height];
        for (int i = 0; i < rectangle.Width; i++)
        {
            for (int j = 0; j < rectangle.Height; j++)
            {
                array[i, j] = (level.BgData[i + rectangle.Left - tileBounds.Left, j + rectangle.Top - tileBounds.Top] != '0');
            }
        }
        return new Grid(8f, 8f, array);
    }

    private static bool BgEntityInLevel(Level level)
    {
        //return level.Entities.Any((Entity e) => e is BGModeToggle || e is BGModeTrigger);
        return false;
    }

    public static Color GetBloomColor()
    {
        if (Md.FrostHelperLoaded)
        {
            Color? frost = APIFrostHelper.GetBloomColor?.Invoke();
            if (frost.HasValue) return frost.Value;
        }

        return GetBloomChroniaColor().GetValueOrDefault(CColor.White).Parsed();
    }

    public static CColor? GetBloomChroniaColor()
    {
        if (Md.FrostHelperLoaded)
        {
            Color? frost = APIFrostHelper.GetBloomColor?.Invoke();
            if (frost.HasValue) return new CColor(frost.Value);
        }

        return Md.Session.LevelBloomColor;
    }

    public static void SetBloomColor(Color value)
    {
        if (Md.FrostHelperLoaded)
        {
            APIFrostHelper.SetBloomColor?.Invoke(value);
            return;
        }

        Md.Session.LevelBloomColor = new(value);
    }

    public static void SetBloomColor(CColor value)
    {
        if (Md.FrostHelperLoaded)
        {
            APIFrostHelper.SetBloomColor?.Invoke(value.Parsed());
            return;
        }

        Md.Session.LevelBloomColor = value;
    }

    private static void BloomRenderer_Apply(ILContext il)
    {
        ILCursor cursor = new(il);
        while (cursor.TryGotoNext(MoveType.After, instr => instr.MatchCall<Color>("get_White")))
        {
            cursor.EmitDelegate<Func<Color, Color>>(ReplaceBloomColor);
        }
    }

    private static Color ReplaceBloomColor(Color original) => GetBloomColor();

    public static void SetBloomBase(float value, Level level = null)
    {
        level = level ?? MaP.level;

        level.Bloom.Base = value;
        level.Session.BloomBaseAdd = value - AreaData.Get(level).BloomBase;
    }

    public static void SetBloomStrength(float value, Level level = null, bool clear = false)
    {
        level = level ?? MaP.level;

        level.Bloom.Strength = value;
        Md.Session.OverrideBloomStrength = clear ? null : value;
    }

    public static void SetLightingAlpha(float value, Level level = null)
    {
        level = level ?? MaP.level;

        level.Session.LightingAlphaAdd = value - level.BaseLightingAlpha;
        level.Lighting.Alpha = value;
    }

    public static void SetLightingColor(CColor value, Level level = null, bool clear = false)
    {
        level = level ?? MaP.level;

        Md.Session.OverrideLightingColor = clear ? null : new(MaP.level.Lighting.BaseColor = value.Parsed());
    }

    public static void SetLightingColor(Color value, Level level = null, bool clear = false)
    {
        level = level ?? MaP.level;

        Md.Session.OverrideLightingColor = clear ? null : new(MaP.level.Lighting.BaseColor = value);
    }

    public struct LevelEnvironmentData
    {
        public Color BloomColor;
        public float BloomBase;
        public float BloomStrength;
        public float LightingAlpha;
        public Color LightingColor;
    }
    public static LevelEnvironmentData FetchLevelEnvironment(Level level = null)
    {
        level = level ?? MaP.level;

        LevelEnvironmentData data = new();

        data.BloomColor = GetBloomColor();
        data.BloomBase = AreaData.Get(level).BloomBase + level.Session.BloomBaseAdd;
        data.BloomStrength = level.Bloom.Strength;
        data.LightingAlpha = level.BaseLightingAlpha + level.Session.LightingAlphaAdd;
        data.LightingColor = level.Lighting.BaseColor;

        return data;
    }
}
