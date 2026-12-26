using ChroniaHelper.Entities;
using ChroniaHelper.Utils;
using static ChroniaHelper.Cores.ExtendedAttributes;

namespace ChroniaHelper.Cores;

public static class CameraTargetSystem
{
    public const string DefaultPinTag = "cameraTarget";
    private const float ViewWidth = 320f;
    private const float ViewHeight = 180f;

    private static bool animating;
    private static float animElapsed, animDuration, animFrom, animTo;
    private static Ease.Easer animEase = Ease.Linear;
    private static object animSession;

    private static object currentOwner;

    private static bool zoomSaved;
    private static Level savedLevel;
    private static float savedZoom, savedZoomTarget;
    private static Vc2 savedZoomFocus;

    private static bool anchorApplied;
    private static Player anchorPlayer;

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
            return;
        }

        animElapsed += Engine.DeltaTime;
        float progress = Math.Clamp(animElapsed / animDuration, 0f, 1f);
        float lerp = MathHelper.Lerp(animFrom, animTo, animEase(progress));
        if (progress >= 1f)
        {
            lerp = animTo;
            animating = false;
        }
        Md.Session.CameraTargetPinLerp = lerp;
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
    }

    public static void ClearCameraTarget()
    {
        if (Md.Session == null)
        {
            return;
        }
        animating = false;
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
        CameraTargetPin pin = string.IsNullOrEmpty(tag) || lerp == 0f ? null : FindPin(level, tag);

        if (pin != null)
        {
            if (!zoomSaved)
            {
                zoomSaved = true;
                savedLevel = level;
                savedZoom = level.Zoom;
                savedZoomTarget = level.ZoomTarget;
                savedZoomFocus = level.ZoomFocusPoint;
            }

            player.CameraAnchor = pin.Position + pin.CameraOffset - new Vc2(ViewWidth * 0.5f, ViewHeight * 0.5f);
            player.CameraAnchorLerp = Vc2.One * lerp;
            player.CameraAnchorIgnoreX = false;
            player.CameraAnchorIgnoreY = false;
            anchorApplied = true;
            anchorPlayer = player;

            level.ZoomFocusPoint = new Vc2(ViewWidth * 0.5f, ViewHeight * 0.5f);
            level.Zoom = level.ZoomTarget = MathHelper.Lerp(savedZoom, pin.cameraZoom, lerp);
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
        level.Zoom = savedZoom;
        level.ZoomTarget = savedZoomTarget;
        level.ZoomFocusPoint = savedZoomFocus;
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
        animating = false;
        animSession = null;
        currentOwner = null;
    }
}
