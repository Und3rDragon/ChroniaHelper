using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using Celeste.Mod.ChroniaHelperIndicatorZone;
using Celeste.Mod.Helpers;
using Celeste.Mod.Meta;
using ChroniaHelper.Components;
using ChroniaHelper.Cores;
using ChroniaHelper.Effects.CloudscapeDynamic;
using ChroniaHelper.Imports;
using ChroniaHelper.Modules;
using ChroniaHelper.Settings;
using ChroniaHelper.Utils;
using FMOD.Studio;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.ModInterop;
using YoctoHelper.Hooks;
using Extensions = Celeste.Mod.Extensions;

namespace ChroniaHelper;

public class ChroniaHelperModule : EverestModule
{

    public const string Name = "ChroniaHelper";

    public static ChroniaHelperModule Instance { get; private set; }

    public override Type SettingsType => typeof(ChroniaHelperSettings);

    public static ChroniaHelperSettings Settings => (ChroniaHelperSettings)ChroniaHelperModule.Instance._Settings;

    public override Type SessionType => typeof(ChroniaHelperSession);

    public static ChroniaHelperSession Session => (ChroniaHelperSession)ChroniaHelperModule.Instance._Session;

    public override Type SaveDataType => typeof(ChroniaHelperSaveData);

    public static ChroniaHelperSaveData SaveData => (ChroniaHelperSaveData)ChroniaHelperModule.Instance._SaveData;

    public static ChroniaHelperGlobalSaveData GlobalData { get; private set; }
    
    public ChroniaHelperHandle ChroniaHelperHandle { get; private set; }

    public HookManager HookManager { get; private set; }
    
    public string ModDirectory
    {
        get => Path.Combine(Path.GetDirectoryName(FakeAssembly.GetFakeEntryAssembly().Location), $"Mods\\{ChroniaHelperModule.Name}");
    }

    public static bool teraMode = false;

    public ChroniaHelperModule()
    {
        Instance = this;
    }

    public static bool InstanceReady => Session != null && SaveData != null;

    public static bool FrostHelperLoaded => CheckDependency("FrostHelper", "1.81.0");
    public static bool CommunalHelperLoaded => CheckDependency("CommunalHelper", "1.23.0");
    public static bool MaddieLoaded => CheckDependency("MaxHelpingHand", "1.38.0");
    public static bool XaphanHelperLoaded => CheckDependency("XaphanHelper", "1.0.78");
    public static bool MoreDashelineLoaded => CheckDependency("MoreDasheline", "1.7.1");
    public static bool LakeSideLoaded => CheckDependency("LakeSideCode", "0.1.0");
    public static bool ExCamLoaded => CheckDependency("ExtendedCameraDynamics", "1.2.0");
    public static bool BounceHelperLoaded => CheckDependency("BounceHelper", "1.14.0");
    public static bool ImGuiHelperLoaded => CheckDependency("ImGuiHelper", "0.1.0");

    public static bool CheckDependency(string modName, string minimumVersion)
    {
        EverestModuleMetadata meta = new()
        {
            Name = modName,
            Version = new Version(minimumVersion)
        };

        return Everest.Loader.DependencyLoaded(meta);
    }

    public static bool CheckDependency(string modName, string minimumVersion,
        out EverestModule module)
    {
        EverestModuleMetadata meta = new()
        {
            Name = modName,
            Version = new Version(minimumVersion)
        };

        return Everest.Loader.TryGetDependency(meta, out module);
    }

    public override void Load()
    {
        Log.Info("Welcome to use ChroniaHelper!");
        ChroniaHelperModule.Instance = this;
        this.ChroniaHelperHandle = new ChroniaHelperHandle();
        this.HookManager = new HookManager();
        ChroniaHelperModule.Instance.ChroniaHelperHandle.LoadHandle();

        GlobalData = new ChroniaHelperGlobalSaveData();
        GlobalData.LoadAll();
        
        On.Celeste.Celeste.OnExiting += OnGameExiting;
        
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

        LoadingManager.Load();
        
        Everest.Events.LevelLoader.OnLoadingThread += LevelLoader_OnLoadingThread;

        // migrated from VivHelper
        On.Celeste.GameLoader.Begin += LateInitialize;

        // API Imports
        typeof(APIFrostHelper).ModInterop();
        typeof(APICameraDynamics).ModInterop();
        typeof(APIGravityHelper).ModInterop();
        typeof(APICommunalHelperDashStates).ModInterop();
        typeof(APICommunalHelperElytra).ModInterop();
        typeof(APICommunalHelperEntities).ModInterop();
        typeof(APICommunalHelperShape3DExports).ModInterop();

        // Map Hider?
        IL.Celeste.AreaData.Load += HookAreaDataLoad;

        // BounceHelper 兼容：上冲反弹后的处理
        LoadingManager.LoadHook(typeof(References.BounceHelperUtils));
        Everest.Events.Level.OnExit += OnLevelExit;

        // ImGui 窗口：装了 ImGuiHelper 才注册
        if (ChroniaHelperModule.ImGuiHelperLoaded)
        {
            ChroniaHelper.Utils.ImGuiGUIs.ChroniaHelperWindow.Instance.Load();
        }
    }

    public override void OnInputInitialize()
    {
        base.OnInputInitialize();

        // 子菜单里的按键绑定：Everest 只初始化顶层绑定，这里补嵌套的那些
        ChroniaHelper.Settings.SubMenuBindings.Initialize(ChroniaHelperModule.Settings);
    }

    public override void Unload()
    {
        ChroniaHelperModule.Instance.ChroniaHelperHandle.UnloadHandle();
        
        LoadingManager.Unload();

        CloudscapeDynamic.Unload();

        On.Celeste.Celeste.OnExiting -= OnGameExiting;

        Everest.Events.LevelLoader.OnLoadingThread -= LevelLoader_OnLoadingThread;
        
        // migrated from VivHelper
        On.Celeste.GameLoader.Begin -= LateInitialize;

        IL.Celeste.AreaData.Load -= HookAreaDataLoad;

        Everest.Events.Level.OnExit -= OnLevelExit;

        if (ChroniaHelperModule.ImGuiHelperLoaded)
        {
            ChroniaHelper.Utils.ImGuiGUIs.ChroniaHelperWindow.Instance.Unload();
        }
    }

    public override void LoadContent(bool firstLoad)
    {
        CloudscapeDynamic.LoadContent();
    }

    private static bool IsFromHelpers(ModAsset asset)
    {
        if (GlobalData.IsNull()) { return false; }
        
        foreach(var item in GlobalData.HelperMapsToHide)
        {
            if (item.ToLower() == asset?.Source?.Name.ToLower()) { return true; }
        }
        
        return false;
    }

    private static void HookAreaDataLoad(ILContext il)
    {
        ILCursor cursor = new ILCursor(il);
        int i = 0;
        if (cursor.TryGotoNext(MoveType.Before, instr => instr.MatchLdloc(out i),
                instr => instr.MatchLdfld<ModAsset>("PathVirtual"))
            && cursor.TryGotoPrev(MoveType.After, instr => instr.MatchStloc(i)))
        {
            cursor.Emit(OpCodes.Ldloc, i);
            cursor.EmitDelegate(IsFromHelpers);
            ILLabel target = cursor.DefineLabel();
            cursor.Emit(OpCodes.Brtrue, target);
            cursor.GotoNext(MoveType.After, instr => instr.MatchStfld<AreaData>("OnLevelBegin")).MarkLabel(target);
        }
    }

    private static void OnGameExiting(On.Celeste.Celeste.orig_OnExiting orig, Celeste.Celeste self, object sender, EventArgs args)
    {
        GlobalData.SaveAll();
        
        orig(self, sender, args);
    }
    
    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        try
        {
            Log.Error("Emergency save due to crash...");
            GlobalData?.SaveAll();
        }
        catch (Exception ex)
        {
            Log.Error($"Emergency save failed: {ex}");
        }
    }

    public static void LateInitialize(On.Celeste.GameLoader.orig_Begin orig, GameLoader self)
    {
        orig(self);

        // ImGui 窗口：加载期没挂上时在这里补挂一次
        if (ChroniaHelperModule.ImGuiHelperLoaded)
        {
            ChroniaHelper.Utils.ImGuiGUIs.ChroniaHelperWindow.Instance.Load();
        }

        // Temporary.
        SolidModifierComponent.player_WallJumpCheck_getNum = (player, dir) =>
        {
            int num = 3;
            bool flag = player.DashAttacking && player.DashDir.X == 0f && player.DashDir.Y == -1f;
            if (flag)
            {
                Spikes.Directions directions = ((dir <= 0) ? Spikes.Directions.Right : Spikes.Directions.Left);
                foreach (Spikes entity in player.Scene.Tracker.GetEntities<Spikes>())
                {
                    if (entity.Direction == directions && player.CollideCheck(entity, player.Position + Vc2.UnitX * dir * 5f))
                    {
                        flag = false;
                        break;
                    }
                }
            }
            if (flag)
            {
                num = 5;
            }
            return num;
        };
    }

    private static void LevelLoader_OnLoadingThread(Level level)
    {
        level.Add(new PlayerIndicatorZone.IconRenderer());
    }

    public override void PrepareMapDataProcessors(MapDataFixup context)
    {
        base.PrepareMapDataProcessors(context);

        context.Add<Modules.MaxHelpingHandMapDataProcessor>();
    }
    private void OnLevelExit(Level level, LevelExit exit, LevelExit.Mode mode, Session session, HiresSnow snow)
    {
        CircleTextureCache.Clear();
    }

    // Create Custom ChroniaHelper Menu
    public override void CreateModMenuSection(TextMenu menu, bool inGame, EventInstance snapshot)
    {
        int start = menu.Items.Count;

        base.CreateModMenuSection(menu, inGame, snapshot);

        ChroniaQoLHUDs.Attach(menu, start);

        menu.Add(CelesteWikiSet.CreateWikiMenu());
        menu.Add(ColorgradeLocator.CreateMenu());
    }
    
    private static void HideSubMenu(TextMenu menu, int start, string dialogKey, string fallback)
    {
        string label = Extensions.DialogCleanOrNull(dialogKey) ?? fallback;

        for (int i = menu.Items.Count - 1; i >= start; i--)
        {
            if (menu.Items[i] is TextMenuExt.SubMenu submenu && submenu.Label == label)
                menu.Items.RemoveAt(i);
        }

        menu.RecalculateSize();
    }
}
