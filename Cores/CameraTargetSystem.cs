using System.Reflection;
using ChroniaHelper.Entities;
using ChroniaHelper.Imports;
using ChroniaHelper.Utils;
using static ChroniaHelper.Cores.ExtendedAttributes;

namespace ChroniaHelper.Cores;

public static class CameraTargetSystem
{
    public const string DefaultPinTag = "cameraTarget";
    private const float ViewWidth = 320f;
    private const float ViewHeight = 180f;
    private const float AdaptiveBlendSeconds = 0.25f;

    private static bool animating;
    private static float animElapsed, animDuration, animFrom, animTo;
    private static Ease.Easer animEase = Ease.Linear;
    private static object animSession;
    private static bool animAdaptive;

    private static object currentOwner;

    private static bool zoomSaved;
    private static Level savedLevel;
    private static float savedZoom, savedZoomTarget;
    private static Vc2 savedZoomFocus;
    private static Vc2 savedOffset;

    private static bool exCamFieldSearched;
    private static FieldInfo exCamOverrideField;
    private static bool exCamOverrideSaved;
    private static float exCamOverrideBefore;

    private static bool anchorApplied;
    private static Player anchorPlayer;

    // Current effective state, represented as Base * (1 - weight) + anchor * weight.
    private static Vc2 lastEffectiveAnchor;
    private static float lastEffectiveWeight;
    private static float lastEffectiveZoom;
    private static Vc2 lastEffectiveOffsetMix;

    private static bool adaptiveActive;
    private static object adaptiveOwner;
    private static float adaptiveProgress;
    private static float adaptiveBlend;
    private static bool adaptivePositional;
    private static bool adaptiveConverging;
    private static float adaptiveFromWeight;
    private static Vc2 adaptiveFromAnchor;
    private static float adaptiveFromZoom;
    private static Vc2 adaptiveFromOffsetMix;
    private static string adaptiveTargetTag;
    private static float adaptiveLerpStart, adaptiveLerpEnd;

    [LoadHook]
    public static void Load()
    {
        On.Celeste.Player.Update += PlayerUpdate;
    }

    [UnloadHook]
    public static void Unload()
    {
        On.Celeste.Player.Update -= PlayerUpdate;
        RestoreAndReset();
    }

    private static void PlayerUpdate(On.Celeste.Player.orig_Update orig, Player self)
    {
        AdvanceTimedLerp();
        AdvanceAdaptiveConvergence();
        Refresh(self);
        orig(self);
    }

    private static void AdvanceTimedLerp()
    {
        if (!animating)
        {
            return;
        }
        if (Md.Session == null || animSession != Md.Session)
        {
            animating = false;
            animAdaptive = false;
            return;
        }

        animElapsed += Engine.DeltaTime;
        float progress = Math.Clamp(animElapsed / animDuration, 0f, 1f);
        float eased = animEase(progress);
        float lerp = MathHelper.Lerp(animFrom, animTo, eased);
        if (progress >= 1f)
        {
            lerp = animTo;
            animating = false;
            animAdaptive = false;
            adaptiveActive = false;
        }
        else if (animAdaptive && adaptiveActive)
        {
            adaptiveProgress = eased;
        }
        Md.Session.CameraTargetPinLerp = lerp;
    }

    private static void AdvanceAdaptiveConvergence()
    {
        if (!adaptiveActive || !adaptiveConverging)
        {
            return;
        }
        if (Md.Session == null)
        {
            adaptiveActive = false;
            adaptiveConverging = false;
            return;
        }

        float factor = 1f - (float)Math.Pow(0.01f, Engine.DeltaTime / AdaptiveBlendSeconds);
        adaptiveBlend += (1f - adaptiveBlend) * factor;
        if (adaptiveBlend >= 0.9999f)
        {
            adaptiveBlend = 1f;
            adaptiveConverging = false;
            if (!adaptivePositional)
            {
                adaptiveActive = false;
            }
        }
    }

    public static Ease.Easer ResolveEase(EaseMode mode)
    {
        if (mode == EaseMode.None)
        {
            return Ease.Linear;
        }
        return EaseUtils.EaseMatch.TryGetValue(mode, out Ease.Easer easer) ? easer : Ease.Linear;
    }

    public static void SetCameraTarget(object owner, string pinTag, float lerp)
    {
        if (Md.Session == null)
        {
            return;
        }
        animating = false;
        animAdaptive = false;
        adaptiveActive = false;
        adaptiveOwner = null;
        adaptiveConverging = false;
        adaptivePositional = false;
        adaptiveBlend = 0f;
        currentOwner = owner;
        Md.Session.ActiveCameraTargetPin = pinTag ?? "";
        Md.Session.CameraTargetPinLerp = lerp;
    }

    public static void StartTimedLerp(object owner, string pinTag, float lerpStart, float lerpEnd, float duration, Ease.Easer easing)
    {
        SetCameraTarget(owner, pinTag, lerpStart);
        if (duration <= 0f)
        {
            if (Md.Session != null)
            {
                Md.Session.CameraTargetPinLerp = lerpEnd;
            }
            return;
        }

        animating = true;
        animElapsed = 0f;
        animDuration = duration;
        animFrom = lerpStart;
        animTo = lerpEnd;
        animEase = easing ?? Ease.Linear;
        animSession = Md.Session;
        animAdaptive = false;
    }

    public static void StartAdaptiveLerp(object owner, string pinTag, float lerpStart, float lerpEnd, float initialProgress)
    {
        if (Md.Session == null)
        {
            return;
        }
        CaptureAdaptiveSource(owner, pinTag, lerpStart, lerpEnd);
        adaptivePositional = true;
        adaptiveConverging = true;
        adaptiveProgress = initialProgress;
        adaptiveBlend = 0f;
        Md.Session.CameraTargetPinLerp = MathHelper.Lerp(lerpStart, lerpEnd, initialProgress);
    }

    public static void UpdateAdaptiveProgress(object owner, float progress)
    {
        if (!adaptiveActive || Md.Session == null || !ReferenceEquals(adaptiveOwner, owner) || !ReferenceEquals(currentOwner, owner))
        {
            return;
        }
        adaptiveProgress = progress;
        Md.Session.CameraTargetPinLerp = MathHelper.Lerp(adaptiveLerpStart, adaptiveLerpEnd, progress);
    }

    public static void StartAdaptiveTimedLerp(object owner, string pinTag, float lerpStart, float lerpEnd, float duration, Ease.Easer easing)
    {
        if (Md.Session == null)
        {
            return;
        }
        CaptureAdaptiveSource(owner, pinTag, lerpStart, lerpEnd);
        adaptivePositional = false;
        if (duration <= 0f)
        {
            adaptiveActive = false;
            adaptiveOwner = null;
            Md.Session.CameraTargetPinLerp = lerpEnd;
            return;
        }

        animating = true;
        animElapsed = 0f;
        animDuration = duration;
        animFrom = lerpStart;
        animTo = lerpEnd;
        animEase = easing ?? Ease.Linear;
        animSession = Md.Session;
        animAdaptive = true;
    }

    public static void StartAdaptiveImmediateLerp(object owner, string pinTag, float lerp)
    {
        if (Md.Session == null)
        {
            return;
        }
        CaptureAdaptiveSource(owner, pinTag, lerp, lerp);
        adaptivePositional = false;
        adaptiveConverging = true;
        adaptiveProgress = 0f;
        adaptiveBlend = 0f;
        Md.Session.CameraTargetPinLerp = lerp;
    }

    public static void StartAdaptiveClear(object owner)
    {
        if (Md.Session == null)
        {
            return;
        }
        CaptureAdaptiveSource(owner, "", 0f, 0f);
        adaptivePositional = false;
        adaptiveConverging = true;
        adaptiveProgress = 0f;
        adaptiveBlend = 0f;
    }

    private static void CaptureAdaptiveSource(object owner, string pinTag, float lerpStart, float lerpEnd)
    {
        animating = false;
        animAdaptive = false;
        currentOwner = owner;
        adaptiveActive = true;
        adaptiveOwner = owner;
        adaptiveConverging = false;
        adaptivePositional = false;
        adaptiveProgress = 0f;
        adaptiveBlend = 0f;
        adaptiveFromAnchor = lastEffectiveAnchor;
        adaptiveFromWeight = lastEffectiveWeight;
        adaptiveFromZoom = lastEffectiveZoom;
        adaptiveFromOffsetMix = lastEffectiveOffsetMix;
        adaptiveTargetTag = pinTag ?? "";
        adaptiveLerpStart = lerpStart;
        adaptiveLerpEnd = lerpEnd;
        Md.Session.ActiveCameraTargetPin = adaptiveTargetTag;
        Md.Session.CameraTargetPinLerp = lerpStart;
    }

    public static void ClearCameraTarget()
    {
        if (Md.Session == null)
        {
            return;
        }
        animating = false;
        animAdaptive = false;
        animSession = null;
        adaptiveActive = false;
        adaptiveOwner = null;
        adaptiveConverging = false;
        adaptivePositional = false;
        adaptiveBlend = 0f;
        currentOwner = null;
        Md.Session.ActiveCameraTargetPin = "";
        Md.Session.CameraTargetPinLerp = 0f;
    }

    public static bool ClearIfOwner(object owner)
    {
        if (Md.Session == null || !ReferenceEquals(currentOwner, owner))
        {
            return false;
        }
        ClearCameraTarget();
        return true;
    }

    public static CameraTargetPin FindPin(Level level, string pinTag)
    {
        foreach (CameraTargetPin pin in level.Tracker.GetEntities<CameraTargetPin>())
        {
            if (pin.pinTag == pinTag)
            {
                return pin;
            }
        }
        return null;
    }

    public static void Refresh(Player player)
    {
        if (player?.Scene is not Level level || Md.Session == null)
        {
            return;
        }

        if (savedLevel != null && savedLevel != level)
        {
            RestoreExCamOverride();
            zoomSaved = false;
            savedLevel = null;
        }
        if (anchorApplied && anchorPlayer != player)
        {
            anchorApplied = false;
            anchorPlayer = null;
        }

        string tag = Md.Session.ActiveCameraTargetPin;
        float lerp = Md.Session.CameraTargetPinLerp;
        bool adaptiveRendered = false;

        if (adaptiveActive)
        {
            bool clearingTarget = string.IsNullOrEmpty(adaptiveTargetTag);
            CameraTargetPin targetPin = clearingTarget ? null : FindPin(level, adaptiveTargetTag);
            if (targetPin != null || clearingTarget)
            {
                EnsureZoomSaved(level);
                float baseZoom = ExCamZoomActive ? GetExCamSettingZoom(level, player) : savedZoom;

                Vc2 targetAnchor = targetPin != null ? GetAnchor(targetPin) : Vc2.Zero;
                Vc2 targetOffsetMix = targetPin != null ? targetPin.CameraOffset : savedOffset;
                float targetZoom = targetPin != null ? targetPin.cameraZoom : baseZoom;
                float fromW = adaptiveFromWeight;
                float toW;
                float u;

                if (adaptivePositional)
                {
                    toW = MathHelper.Lerp(adaptiveLerpStart, adaptiveLerpEnd, adaptiveProgress);
                    u = adaptiveBlend;
                }
                else if (adaptiveConverging)
                {
                    toW = adaptiveLerpEnd;
                    u = adaptiveBlend;
                }
                else
                {
                    toW = adaptiveLerpEnd;
                    u = adaptiveProgress;
                }

                float keep = 1f - u;
                float weight = keep * fromW + u * toW;
                Vc2 weightedAnchor = keep * fromW * adaptiveFromAnchor + u * toW * targetAnchor;
                Vc2 weightedOffsetMix = keep * fromW * adaptiveFromOffsetMix + u * toW * targetOffsetMix;
                float weightedZoom = keep * fromW * adaptiveFromZoom + u * toW * targetZoom;

                Vc2 anchorMix = weight != 0f ? weightedAnchor / weight : Vc2.Zero;
                Vc2 offsetMix = weight != 0f ? weightedOffsetMix / weight : savedOffset;
                float zoomMix = weight != 0f ? weightedZoom / weight : baseZoom;
                float zoom = baseZoom * (1f - weight) + weightedZoom;

                ApplyCamera(player, level, anchorMix, weight, offsetMix, zoom);
                lastEffectiveAnchor = anchorMix;
                lastEffectiveWeight = weight;
                lastEffectiveZoom = zoomMix;
                lastEffectiveOffsetMix = offsetMix;
                adaptiveRendered = true;
            }
        }

        if (!adaptiveRendered)
        {
            CameraTargetPin pin = string.IsNullOrEmpty(tag) || lerp == 0f ? null : FindPin(level, tag);
            if (pin != null)
            {
                EnsureZoomSaved(level);
                float baseZoom = ExCamZoomActive ? GetExCamSettingZoom(level, player) : savedZoom;
                Vc2 pinAnchor = GetAnchor(pin);
                Vc2 pinOffsetMix = pin.CameraOffset;

                ApplyCamera(player, level, pinAnchor, lerp, pinOffsetMix, MathHelper.Lerp(baseZoom, pin.cameraZoom, lerp));
                lastEffectiveAnchor = pinAnchor;
                lastEffectiveWeight = lerp;
                lastEffectiveZoom = pin.cameraZoom;
                lastEffectiveOffsetMix = pinOffsetMix;
            }
            else
            {
                if (anchorApplied && anchorPlayer == player)
                {
                    RestoreAnchor(player);
                }
                if (zoomSaved && savedLevel == level)
                {
                    RestoreZoom(level);
                }
                lastEffectiveAnchor = Vc2.Zero;
                lastEffectiveWeight = 0f;
                lastEffectiveZoom = level.Zoom;
                lastEffectiveOffsetMix = savedOffset;
            }
        }
    }

    private static Vc2 GetAnchor(CameraTargetPin pin)
    {
        return pin.Position + pin.CameraOffset - new Vc2(ViewWidth * 0.5f, ViewHeight * 0.5f);
    }

    private static void EnsureZoomSaved(Level level)
    {
        if (zoomSaved)
        {
            return;
        }
        zoomSaved = true;
        savedLevel = level;
        savedZoom = level.Zoom;
        savedZoomTarget = level.ZoomTarget;
        savedZoomFocus = level.ZoomFocusPoint;
        savedOffset = level.CameraOffset;
        if (ExCamZoomActive)
        {
            exCamOverrideSaved = true;
            exCamOverrideBefore = GetExCamZoomOverride();
        }
    }

    private static bool ExCamZoomActive => APICameraDynamics.extendedCameraHooksEnabled;

    private static FieldInfo FindExCamOverrideField()
    {
        if (exCamFieldSearched)
        {
            return exCamOverrideField;
        }
        exCamFieldSearched = true;
        Type type = Type.GetType("Celeste.Mod.ExCameraDynamics.Code.Hooks.CameraZoomHooks, ExCameraDynamics");
        if (type == null)
        {
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = asm.GetType("Celeste.Mod.ExCameraDynamics.Code.Hooks.CameraZoomHooks", false);
                if (type != null)
                {
                    break;
                }
            }
        }
        exCamOverrideField = type?.GetField("TriggerZoomOverride", BindingFlags.Public | BindingFlags.Static);
        return exCamOverrideField;
    }

    private static float GetExCamZoomOverride()
    {
        FieldInfo field = FindExCamOverrideField();
        return field != null ? (float)field.GetValue(null) : -1f;
    }

    private static void SetExCamZoomOverride(float value)
    {
        FindExCamOverrideField()?.SetValue(null, value);
    }

    private static void RestoreExCamOverride()
    {
        if (!exCamOverrideSaved)
        {
            return;
        }
        SetExCamZoomOverride(exCamOverrideBefore);
        exCamOverrideSaved = false;
    }

    private static float GetExCamSettingZoom(Level level, Player player)
    {
        FieldInfo field = FindExCamOverrideField();
        if (field == null)
        {
            return level.Zoom;
        }
        float previous = (float)field.GetValue(null);
        field.SetValue(null, -1f);
        float zoom = APICameraDynamics.levelGetTriggerZoomAt(level, player.Position);
        field.SetValue(null, previous);
        return zoom > 0f ? zoom : level.Zoom;
    }

    private static void ApplyCamera(Player player, Level level, Vc2 anchor, float weight, Vc2 offsetMix, float zoom)
    {
        Vc2 effectiveOffset = savedOffset + (offsetMix - savedOffset) * weight;
        Vc2 adjustedAnchor = anchor + (savedOffset - offsetMix) * (1f - weight);

        player.CameraAnchor = adjustedAnchor;
        player.CameraAnchorLerp = Vc2.One * weight;
        player.CameraAnchorIgnoreX = false;
        player.CameraAnchorIgnoreY = false;
        anchorApplied = true;
        anchorPlayer = player;

        level.CameraOffset = effectiveOffset;

        float appliedZoom = Math.Max(0.0001f, zoom);
        if (ExCamZoomActive)
        {
            if (!exCamOverrideSaved)
            {
                exCamOverrideSaved = true;
                exCamOverrideBefore = GetExCamZoomOverride();
            }
            SetExCamZoomOverride(appliedZoom);
            level.Zoom = level.ZoomTarget = appliedZoom;
        }
        else
        {
            level.ZoomFocusPoint = new Vc2(ViewWidth * 0.5f, ViewHeight * 0.5f);
            level.Zoom = level.ZoomTarget = appliedZoom;
        }
    }

    private static void RestoreAnchor(Player player)
    {
        player.CameraAnchor = Vc2.Zero;
        player.CameraAnchorLerp = Vc2.Zero;
        player.CameraAnchorIgnoreX = false;
        player.CameraAnchorIgnoreY = false;
        anchorApplied = false;
        anchorPlayer = null;
    }

    private static void RestoreZoom(Level level)
    {
        level.CameraOffset = savedOffset;
        RestoreExCamOverride();
        if (!ExCamZoomActive)
        {
            level.Zoom = savedZoom;
            level.ZoomTarget = savedZoomTarget;
            level.ZoomFocusPoint = savedZoomFocus;
        }
        zoomSaved = false;
        savedLevel = null;
    }

    private static void RestoreAndReset()
    {
        if (anchorApplied && anchorPlayer != null)
        {
            RestoreAnchor(anchorPlayer);
        }
        if (zoomSaved && savedLevel != null)
        {
            RestoreZoom(savedLevel);
        }
        RestoreExCamOverride();
        animating = false;
        animAdaptive = false;
        animSession = null;
        adaptiveActive = false;
        adaptiveOwner = null;
        adaptivePositional = false;
        adaptiveConverging = false;
        adaptiveBlend = 0f;
        adaptiveTargetTag = null;
        currentOwner = null;
        lastEffectiveAnchor = Vc2.Zero;
        lastEffectiveWeight = 0f;
        lastEffectiveZoom = 0f;
        lastEffectiveOffsetMix = Vc2.Zero;
    }
}
