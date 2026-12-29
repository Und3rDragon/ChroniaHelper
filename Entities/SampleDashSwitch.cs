using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;
using static ChroniaHelper.Cores.ExtendedAttributes;

namespace ChroniaHelper.Entities;

[Tracked(true)]
[CustomEntity("ChroniaHelper/SampleDashSwitch")]
public class SampleDashSwitch : Solid
{
    private const int DirectionUp = 0;
    private const int DirectionRight = 1;
    private const int DirectionDown = 2;
    private const int DirectionLeft = 3;

    private int direction;

    private bool allRequired;

    private bool groupCompleted;

    private bool groupResetPending;

    private string activationFlag;

    private int entityDataId;

    private readonly List<SampleDashSwitch> group = new();

    private Vector2 pressedTarget;

    private bool pressed;

    public bool wasPressed;

    private Vector2 pressDirection;

    private float speedY;

    private float speedX;

    private float startY;

    private float startX;

    public bool persistent;

    private bool playerWasOn;

    private Sprite sprite;

    private string spriteName;

    public string flag;

    private bool canSwapFlag;

    private bool attached;

    private string forceInactiveFlag;

    public string mode;

    public bool flagState;

    public bool registerInSaveData;

    public bool saveDataOnlyAfterCheckpoint;

    public Hitbox originHitBox;

    public string particleColor1;

    public string particleColor2;

    public ParticleType P_PressA;

    public ParticleType P_PressB;

    private StaticMover staticMover;

    private Vector2 spriteOffset;

    private Vector2 initialPosition;

    private static bool haveGolden;

    public Color EnabledColor = Color.White;

    public Color DisabledColor = Color.White;

    public bool VisibleWhenDisabled;

    public bool FlagRegiseredInSaveData()
    {
        return Md.SaveData.flags.Contains(GetSaveDataFlagKey());
    }

    private string GetSaveDataFlagKey()
    {
        Session session = SceneAs<Level>().Session;
        return $"{session.Area.LevelSet}_Ch{session.Area.ChapterIndex}_{flag}";
    }

    public Vector2? startSpawnPoint;

    private bool inWall;

    private Tween tween;

    public SampleDashSwitch(EntityData data, Vector2 offset, EntityID eid) : base(data.Position + offset, data.Width, data.Height, safe: true)
    {
        Ldm.LoadHook(typeof(SampleDashSwitch));
        Tag = Tags.TransitionUpdate;
        direction = data.Int("direction", DirectionUp);
        allRequired = data.Bool("allRequired");
        entityDataId = data.ID;
        persistent = data.Bool("persistent");
        spriteName = data.Attr("spriteName", "dashSwitch_default");
        flag = data.Attr("flag");
        canSwapFlag = data.Bool("canSwapFlag");
        forceInactiveFlag = data.Attr("forceInactiveFlag");
        mode = data.Attr("mode", "SetTrue");
        registerInSaveData = data.Bool("registerInSaveData");
        saveDataOnlyAfterCheckpoint = data.Bool("saveDataOnlyAfterCheckpoint");
        particleColor1 = data.Attr("particleColor1");
        particleColor2 = data.Attr("particleColor2");
        inWall = data.Bool("inWall");
        attached = data.Bool("attached", true);
        if (string.IsNullOrEmpty(particleColor1))
        {
            particleColor1 = "99e550";
        }
        if (string.IsNullOrEmpty(particleColor2))
        {
            particleColor2 = "d9ffb5";
        }
        P_PressA = new ParticleType
        {
            Color = Calc.HexToColor(particleColor1),
            Color2 = Calc.HexToColor(particleColor2),
            ColorMode = ParticleType.ColorModes.Blink,
            Size = 1f,
            SizeRange = 0f,
            SpeedMin = 60f,
            SpeedMax = 80f,
            LifeMin = 0.8f,
            LifeMax = 1.2f,
            DirectionRange = 0.6981317f,
            SpeedMultiplier = 0.2f
        };
        P_PressB = new ParticleType(P_PressA)
        {
            SpeedMin = 100f,
            SpeedMax = 110f,
            DirectionRange = 0.34906584f
        };
        if (canSwapFlag)
        {
            persistent = false;
        }
        Add(sprite = GFX.SpriteBank.Create(spriteName));
        sprite.Play("idle");
        if (direction == DirectionUp || direction == DirectionDown)
        {
            Collider.Width = 16f;
            Collider.Height = inWall ? 4f : 8f;
            if (canSwapFlag)
            {
                originHitBox = new Hitbox(16f, inWall ? 4f : 8f);
            }
        }
        else
        {
            Collider.Width = inWall ? 4f : 8f;
            Collider.Height = 16f;
        }
        staticMover = new StaticMover();
        switch (direction)
        {
            case DirectionUp:
                if (attached)
                {
                    staticMover.SolidChecker = ((Solid s) => CollideCheckOutside(s, Position + Vector2.UnitY * 4f));
                }
                sprite.Position = new Vector2(8f, 8f);
                sprite.Rotation = (float)Math.PI / 2f;
                if (inWall)
                {
                    Position += Vector2.UnitY * 4f;
                    Add(new ClimbBlocker(edge: true));
                }
                pressedTarget = Position + Vector2.UnitY * (inWall ? 4f : 8f);
                pressDirection = Vector2.UnitY;
                startY = Y;
                break;
            case DirectionDown:
                if (attached)
                {
                    staticMover.SolidChecker = ((Solid s) => CollideCheckOutside(s, Position - Vector2.UnitY * 4f));
                }
                sprite.Position = new Vector2(8f, inWall ? -4f : 0f);
                sprite.Rotation = -(float)Math.PI / 2f;
                if (inWall)
                {
                    Add(new ClimbBlocker(edge: true));
                }
                pressedTarget = Position + Vector2.UnitY * -(inWall ? 4f : 8f);
                pressDirection = -Vector2.UnitY;
                startY = Y;
                break;
            case DirectionRight:
                if (attached)
                {
                    staticMover.SolidChecker = ((Solid s) => CollideCheckOutside(s, Position + Vector2.UnitX * 2f));
                }
                sprite.Position = new Vector2(8f, 8f);
                sprite.Rotation = 0f;
                if (inWall)
                {
                    Position += Vector2.UnitX * 4f;
                    Add(new LedgeBlocker());
                }
                pressedTarget = Position + Vector2.UnitX * (inWall ? 4f : 8f);
                pressDirection = Vector2.UnitX;
                startX = X;
                break;
            case DirectionLeft:
                if (attached)
                {
                    staticMover.SolidChecker = ((Solid s) => CollideCheckOutside(s, Position - Vector2.UnitX * 2f));
                }
                sprite.Position = new Vector2(inWall ? -4f : 0f, 8f);
                sprite.Rotation = (float)Math.PI;
                if (inWall)
                {
                    Add(new LedgeBlocker());
                }
                pressedTarget = Position + Vector2.UnitX * -(inWall ? 4f : 8f);
                pressDirection = -Vector2.UnitX;
                startX = X;
                break;
        }
        OnDashCollide = OnDashed;
        if (attached)
        {
            staticMover.OnAttach = delegate (Platform p)
            {
                Depth = p.Depth + 1;
            };
            staticMover.OnEnable = onEnable;
            staticMover.OnDisable = onDisable;
            staticMover.OnShake = onShake;
            staticMover.OnMove = onMove;
            Add(staticMover);
        }
        initialPosition = Position;
    }

    [SelectiveLoadHook]
    public static void Load()
    {
        On.Celeste.Glider.OnCollideH += onGliderCollideH;
        On.Celeste.Seeker.SlammedIntoWall += onSeekerSlammedIntoWall;
        On.Celeste.TheoCrystal.OnCollideH += onTheoCrystalCollideH;
        On.Celeste.TheoCrystal.OnCollideV += onTheoCrystalCollideV;
        On.Celeste.ChangeRespawnTrigger.OnEnter += onChangeRespawnTriggerOnEnter;
        On.Celeste.Level.UnloadLevel += onLevelUnloadLevel;
    }

    [SelectiveUnloadHook]
    public static void Unload()
    {
        On.Celeste.Glider.OnCollideH -= onGliderCollideH;
        On.Celeste.Seeker.SlammedIntoWall -= onSeekerSlammedIntoWall;
        On.Celeste.TheoCrystal.OnCollideH -= onTheoCrystalCollideH;
        On.Celeste.TheoCrystal.OnCollideV -= onTheoCrystalCollideV;
        On.Celeste.ChangeRespawnTrigger.OnEnter -= onChangeRespawnTriggerOnEnter;
        On.Celeste.Level.UnloadLevel -= onLevelUnloadLevel;
    }

    [LoadHook]
    public static void LoadSavedFlagRestore()
    {
        On.Celeste.Level.LoadLevel += onLevelLoadRestoreSavedFlags;
    }

    [UnloadHook]
    public static void UnloadSavedFlagRestore()
    {
        On.Celeste.Level.LoadLevel -= onLevelLoadRestoreSavedFlags;
    }

    private static void onLevelLoadRestoreSavedFlags(On.Celeste.Level.orig_LoadLevel orig, Level self, Player.IntroTypes intro, bool fromLoader)
    {
        orig(self, intro, fromLoader);
        if (Md.SaveData == null)
        {
            return;
        }
        string prefix = $"{self.Session.Area.LevelSet}_Ch{self.Session.Area.ChapterIndex}_";
        foreach (string savedFlag in Md.SaveData.flags)
        {
            if (savedFlag.StartsWith(prefix, StringComparison.Ordinal))
            {
                string flagName = savedFlag.Substring(prefix.Length);
                if (!string.IsNullOrEmpty(flagName))
                {
                    self.Session.SetFlag(flagName, true);
                }
            }
        }
    }

    private static void onGliderCollideH(On.Celeste.Glider.orig_OnCollideH orig, Glider self, CollisionData data)
    {
        if (data.Hit is SampleDashSwitch)
        {
            (data.Hit as SampleDashSwitch).OnDashCollide(null, Vector2.UnitX * Math.Sign(self.Speed.X));
        }
        orig(self, data);
    }

    private static void onSeekerSlammedIntoWall(On.Celeste.Seeker.orig_SlammedIntoWall orig, Seeker self, CollisionData data)
    {
        if (data.Hit is SampleDashSwitch)
        {
            (data.Hit as SampleDashSwitch).OnDashCollide(null, Vector2.UnitX * Math.Sign(self.Speed.X));
        }
        orig(self, data);
    }

    private static void onTheoCrystalCollideH(On.Celeste.TheoCrystal.orig_OnCollideH orig, TheoCrystal self, CollisionData data)
    {
        if (data.Hit is SampleDashSwitch)
        {
            (data.Hit as SampleDashSwitch).OnDashCollide(null, Vector2.UnitX * Math.Sign(self.Speed.X));
        }
        orig(self, data);
    }

    private static void onTheoCrystalCollideV(On.Celeste.TheoCrystal.orig_OnCollideV orig, TheoCrystal self, CollisionData data)
    {
        if (data.Hit is SampleDashSwitch)
        {
            (data.Hit as SampleDashSwitch).OnDashCollide(null, Vector2.UnitY * Math.Sign(self.Speed.Y));
        }
        orig(self, data);
    }

    private static void onChangeRespawnTriggerOnEnter(On.Celeste.ChangeRespawnTrigger.orig_OnEnter orig, ChangeRespawnTrigger self, Player player)
    {
        bool onSolid = true;
        Vector2 point = self.Target + Vector2.UnitY * -4f;
        Session session = self.SceneAs<Level>().Session;
        if (self.Scene.CollideCheck<Solid>(point))
        {
            onSolid = self.Scene.CollideCheck<FloatySpaceBlock>(point);
        }
        if (onSolid && (!session.RespawnPoint.HasValue || session.RespawnPoint.Value != self.Target))
        {
            foreach (SampleDashSwitch dashSwitch in self.SceneAs<Level>().Tracker.GetEntities<SampleDashSwitch>())
            {
                if (!string.IsNullOrEmpty(dashSwitch.flag))
                {
                    dashSwitch.startSpawnPoint = session.RespawnPoint;
                    dashSwitch.flagState = session.GetFlag(dashSwitch.flag);
                    int chapterIndex = self.SceneAs<Level>().Session.Area.ChapterIndex;
                    self.SceneAs<Level>().Session.SetFlag("Ch" + chapterIndex + "_" + dashSwitch.flag + "_true", false);
                    self.SceneAs<Level>().Session.SetFlag("Ch" + chapterIndex + "_" + dashSwitch.flag + "_false", false);
                    if (dashSwitch.wasPressed && dashSwitch.registerInSaveData && dashSwitch.saveDataOnlyAfterCheckpoint)
                    {
                        Md.SaveData.flags.Add(dashSwitch.GetSaveDataFlagKey());
                    }
                }
            }
        }
        orig(self, player);
    }

    private static void onLevelUnloadLevel(On.Celeste.Level.orig_UnloadLevel orig, Level self)
    {
        Player player = self.Tracker.GetEntity<Player>();
        if (self.Session.Area.LevelSet != "Celeste" && (player == null || player.Dead))
        {
            var switches = self.Tracker.GetEntities<SampleDashSwitch>();
            if (switches.Count > 0 && !self.Session.GrabbedGolden)
            {
                int chapterIndex = self.Session.Area.ChapterIndex;
                foreach (SampleDashSwitch dashSwitch in switches)
                {
                    self.Session.SetFlag("Ch" + chapterIndex + "_" + dashSwitch.flag + "_true", false);
                    self.Session.SetFlag("Ch" + chapterIndex + "_" + dashSwitch.flag + "_false", false);
                    if (!dashSwitch.persistent && !dashSwitch.FlagRegiseredInSaveData() && dashSwitch.startSpawnPoint == self.Session.RespawnPoint)
                    {
                        self.Session.SetFlag(dashSwitch.flag, dashSwitch.flagState);
                    }
                }
            }
        }
        orig(self);
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);
        Session session = SceneAs<Level>().Session;
        int chapterIndex = session.Area.ChapterIndex;
        activationFlag = $"ChroniaHelper_DashSwitch_{session.Area.LevelSet}_{chapterIndex}_{session.Level}_{entityDataId}";
        if (SceneAs<Level>().Session.GetFlag("Ch" + chapterIndex + "_" + flag + "_true"))
        {
            flagState = true;
            SceneAs<Level>().Session.SetFlag(flag, true);
        }
        else if (SceneAs<Level>().Session.GetFlag("Ch" + chapterIndex + "_" + flag + "_false"))
        {
            flagState = false;
            SceneAs<Level>().Session.SetFlag(flag, false);
        }
        else
        {
            flagState = SceneAs<Level>().Session.GetFlag(flag);
            SceneAs<Level>().Session.SetFlag("Ch" + chapterIndex + "_" + flag + "_true", false);
            SceneAs<Level>().Session.SetFlag("Ch" + chapterIndex + "_" + flag + "_false", false);
            SceneAs<Level>().Session.SetFlag("Ch" + chapterIndex + "_" + flag + "_" + (flagState ? "true" : "false"), true);
        }
        if (SceneAs<Level>().Session.GetFlag(flag) && canSwapFlag)
        {
            pressed = false;
        }
        if (persistent && session.GetFlag(activationFlag))
        {
            sprite.Play("pushed");
            Position = pressedTarget;
            Position -= pressDirection * 2f;
            pressed = true;
            wasPressed = true;
        }
    }

    public override void Awake(Scene scene)
    {
        base.Awake(scene);
        foreach (Strawberry item in Scene.Entities.FindAll<Strawberry>())
        {
            if (item.Golden && item.Follower.Leader != null)
            {
                haveGolden = true;
                break;
            }
        }
        if (allRequired)
        {
            group.Clear();
            foreach (SampleDashSwitch dashSwitch in SceneAs<Level>().Tracker.GetEntities<SampleDashSwitch>())
            {
                if (dashSwitch.allRequired && dashSwitch.flag == flag)
                {
                    group.Add(dashSwitch);
                }
            }
            groupCompleted = group.Count > 0 && group.All(dashSwitch => dashSwitch.pressed);
        }
    }

    public override void Update()
    {
        base.Update();
        if (!string.IsNullOrEmpty(forceInactiveFlag) && SceneAs<Level>().Session.GetFlag(forceInactiveFlag))
        {
            sprite.Rate = 0f;
        }
        else
        {
            sprite.Rate = 1f;
        }
        if (!haveGolden)
        {
            if ((((mode == "SetTrue" && SceneAs<Level>().Session.GetFlag(flag)) || (mode == "SetFalse" && !SceneAs<Level>().Session.GetFlag(flag))) || FlagRegiseredInSaveData()) && !canSwapFlag)
            {
                sprite.Play("pushed");
                Position = pressedTarget;
                Position -= pressDirection * 2f;
                pressed = true;
            }
        }
        else
        {
            if (((mode == "SetTrue" && SceneAs<Level>().Session.GetFlag(flag)) || (mode == "SetFalse" && !SceneAs<Level>().Session.GetFlag(flag))) && !canSwapFlag)
            {
                sprite.Play("pushed");
                Position = pressedTarget;
                Position -= pressDirection * 2f;
                pressed = true;
            }
        }
        if (groupResetPending)
        {
            Player resetPlayer = SceneAs<Level>().Tracker.GetEntity<Player>();
            if (CanRestoreSwitch(resetPlayer))
            {
                ResetSwappedSwitch();
            }
        }
        if (allRequired && group.Count > 0)
        {
            bool allPressed = group.All(dashSwitch => dashSwitch.pressed);
            if (allPressed && !groupCompleted)
            {
                CompleteGroup();
            }
            else if (!allPressed)
            {
                groupCompleted = false;
            }
        }
        if (inWall && (direction == DirectionLeft || direction == DirectionRight))
        {
            DisplacePlayerOnTop();
        }
        if (SceneAs<Level>().Transitioning && wasPressed)
        {
            flagState = SceneAs<Level>().Session.GetFlag(flag);
            int chapterIndex = SceneAs<Level>().Session.Area.ChapterIndex;
            SceneAs<Level>().Session.SetFlag("Ch" + chapterIndex + "_" + flag + "_true", false);
            SceneAs<Level>().Session.SetFlag("Ch" + chapterIndex + "_" + flag + "_false", false);
            if (registerInSaveData && saveDataOnlyAfterCheckpoint)
            {
                Md.SaveData.flags.Add(GetSaveDataFlagKey());
            }
        }
        if (pressed)
        {
            Collidable = false;
            Player player = SceneAs<Level>().Tracker.GetEntity<Player>();
            if (player != null && canSwapFlag && !allRequired && CanRestoreSwitch(player))
            {
                ResetSwappedSwitch();
            }
            return;
        }
        Player playerOnTop = GetPlayerOnTop();
        if (direction == DirectionUp && playerOnTop != null)
        {
            if (playerOnTop.Holding != null)
            {
                OnDashed(playerOnTop, Vector2.UnitY);
            }
            else
            {
                if (speedY < 0f)
                {
                    speedY = 0f;
                }
                Collider.Height = 4f;
                speedY = Calc.Approach(speedY, 70f, 200f * Engine.DeltaTime);
                MoveTowardsY(startY + 2f, speedY * Engine.DeltaTime);
                if (!playerWasOn)
                {
                    Audio.Play("event:/game/05_mirror_temple/button_depress", Position);
                }
            }
        }
        else if (direction == DirectionDown || direction == DirectionUp)
        {
            if (speedY > 0f)
            {
                speedY = 0f;
            }
            speedY = Calc.Approach(speedY, -150f, 200f * Engine.DeltaTime);
            MoveTowardsY(startY, (0f - speedY) * Engine.DeltaTime);
            if (playerWasOn && direction != DirectionDown)
            {
                Audio.Play("event:/game/05_mirror_temple/button_return", Position);
            }
        }
        else if (direction == DirectionLeft)
        {
            if (speedX > 0f)
            {
                speedX = 0f;
            }
            speedX = Calc.Approach(speedX, -150f, 200f * Engine.DeltaTime);
            MoveTowardsX(startX, (0f - speedX) * Engine.DeltaTime);
        }
        else if (direction == DirectionRight)
        {
            if (speedX < 0f)
            {
                speedX = 0f;
            }
            speedX = Calc.Approach(speedX, 70f, 200f * Engine.DeltaTime);
            MoveTowardsX(startX, speedX * Engine.DeltaTime);
        }
        playerWasOn = (playerOnTop != null);
    }

    private void DisplacePlayerOnTop()
    {
        if (!HasPlayerOnTop())
        {
            return;
        }
        Player player = GetPlayerOnTop();
        if (player == null)
        {
            return;
        }
        else if (player.Bottom == Top && player.Speed.Y >= 0)
        {
            if (direction == DirectionLeft)
            {
                if (player.Left >= Left)
                {
                    player.Left = Right;
                    player.Y += 1f;
                }
            }
            else if (player.Right <= Right)
            {
                player.Right = Left;
                player.Y += 1f;
            }
        }
    }

    public IEnumerator MoveSwitch(Vector2 pushDirection)
    {
        sprite.Play("push");
        pressed = true;
        if (persistent && !string.IsNullOrEmpty(activationFlag))
        {
            SceneAs<Level>().Session.SetFlag(activationFlag, true);
        }
        tween = Tween.Create(Tween.TweenMode.Oneshot, Ease.CubeOut, 0.2f, start: true);
        tween.OnUpdate = delegate (Tween t)
        {
            MoveTo(Vector2.Lerp(Position, pressedTarget, t.Eased));
        };
        Add(tween);
        if (canSwapFlag)
        {
            if (direction == DirectionLeft)
            {
                Collider.Width = 16f;
            }
            else if (direction == DirectionRight)
            {
                Collider.Position -= new Vector2(8f, 0f);
                Collider.Width = 16f;
            }
            else if (direction == DirectionDown)
            {
                Collider.Height = 16f;
            }
        }
        Position -= pressDirection * 2f;
        yield return null;
    }

    public DashCollisionResults OnDashed(Player player, Vector2 dashDirection)
    {
        if (!pressed && dashDirection == pressDirection && (string.IsNullOrEmpty(forceInactiveFlag) || (!string.IsNullOrEmpty(forceInactiveFlag) && !SceneAs<Level>().Session.GetFlag(forceInactiveFlag))))
        {
            startSpawnPoint = SceneAs<Level>().Session.RespawnPoint;
            Input.Rumble(RumbleStrength.Medium, RumbleLength.Medium);
            Audio.Play("event:/game/05_mirror_temple/button_activate", Position);
            sprite.Play("push");
            pressed = true;
            wasPressed = true;
            if (persistent && !string.IsNullOrEmpty(activationFlag))
            {
                SceneAs<Level>().Session.SetFlag(activationFlag, true);
            }
            tween = Tween.Create(Tween.TweenMode.Oneshot, Ease.CubeOut, 0.2f, start: true);
            tween.OnUpdate = delegate (Tween t)
            {
                MoveTo(Vector2.Lerp(Position, pressedTarget, t.Eased));
            };
            Add(tween);
            Collidable = false;
            if (canSwapFlag)
            {
                if (direction == DirectionLeft)
                {
                    Collider.Width = 16f;
                }
                else if (direction == DirectionRight)
                {
                    Collider.Position -= new Vector2(8f, 0f);
                    Collider.Width = 16f;
                }
                else if (direction == DirectionDown)
                {
                    Collider.Height = 16f;
                }
            }
            Position -= pressDirection * 2f;
            SceneAs<Level>().ParticlesFG.Emit(P_PressA, 10, Position + sprite.Position, dashDirection.Perpendicular() * 6f, sprite.Rotation - (float)Math.PI);
            SceneAs<Level>().ParticlesFG.Emit(P_PressB, 4, Position + sprite.Position, dashDirection.Perpendicular() * 6f, sprite.Rotation - (float)Math.PI);
            if (allRequired)
            {
                if (!groupCompleted && group.Count > 0 && group.All(dashSwitch => dashSwitch.pressed))
                {
                    CompleteGroup();
                }
            }
            else
            {
                ActivateFlag();
            }
        }
        if (direction == DirectionUp)
        {
            return DashCollisionResults.Ignore;
        }
        return DashCollisionResults.NormalCollision;
    }

    private void CompleteGroup()
    {
        foreach (SampleDashSwitch dashSwitch in group)
        {
            dashSwitch.groupCompleted = true;
        }
        ActivateFlag();
        if (allRequired && canSwapFlag)
        {
            foreach (SampleDashSwitch dashSwitch in group)
            {
                dashSwitch.groupResetPending = true;
            }
        }
    }

    private void ActivateFlag()
    {
        if (canSwapFlag || mode == "SetInverted")
        {
            SceneAs<Level>().Session.SetFlag(flag, !SceneAs<Level>().Session.GetFlag(flag));
            if (allRequired && canSwapFlag)
            {
                return;
            }
            foreach (SampleDashSwitch dashSwitch in SceneAs<Level>().Tracker.GetEntities<SampleDashSwitch>())
            {
                if (dashSwitch != this && dashSwitch.allRequired == allRequired && dashSwitch.pressed && dashSwitch.flag == flag)
                {
                    if (dashSwitch.mode == "SetInverted" || (dashSwitch.mode == "SetFalse" && SceneAs<Level>().Session.GetFlag(flag)) || (dashSwitch.mode == "SetTrue" && !SceneAs<Level>().Session.GetFlag(flag)))
                        dashSwitch.ResetSwitch();
                }
            }
        }
        else
        {
            if (mode == "SetTrue")
            {
                SceneAs<Level>().Session.SetFlag(flag, true);
                if (registerInSaveData && !saveDataOnlyAfterCheckpoint)
                {
                    Md.SaveData.flags.Add(GetSaveDataFlagKey());
                }
                foreach (SampleDashSwitch dashSwitch in SceneAs<Level>().Tracker.GetEntities<SampleDashSwitch>())
                {
                    if (dashSwitch.allRequired != allRequired)
                    {
                        continue;
                    }
                    if (dashSwitch != this && dashSwitch.pressed && dashSwitch.flag == flag && (dashSwitch.mode == "SetFalse" || dashSwitch.mode == "SetInverted"))
                    {
                        dashSwitch.ResetSwitch();
                    }
                    if (dashSwitch != this && dashSwitch.flag == flag && dashSwitch.mode == "SetTrue" && (!allRequired || !dashSwitch.pressed))
                    {
                        Add(new Coroutine(dashSwitch.MoveSwitch(dashSwitch.pressDirection)));
                    }
                }
            }
            else if (mode == "SetFalse" && !FlagRegiseredInSaveData())
            {
                SceneAs<Level>().Session.SetFlag(flag, false);
                foreach (SampleDashSwitch dashSwitch in SceneAs<Level>().Tracker.GetEntities<SampleDashSwitch>())
                {
                    if (dashSwitch.allRequired != allRequired)
                    {
                        continue;
                    }
                    if (dashSwitch != this && dashSwitch.pressed && dashSwitch.flag == flag && (dashSwitch.mode == "SetTrue" || dashSwitch.mode == "SetInverted"))
                    {
                        dashSwitch.ResetSwitch();
                    }
                    if (dashSwitch != this && dashSwitch.flag == flag && dashSwitch.mode == "SetFalse" && (!allRequired || !dashSwitch.pressed))
                    {
                        Add(new Coroutine(dashSwitch.MoveSwitch(dashSwitch.pressDirection)));
                    }
                }
            }
        }
    }

    public void AutoPress()
    {
        Collidable = false;
        pressed = true;
        sprite.Play("push");
        if (persistent && !string.IsNullOrEmpty(activationFlag))
        {
            SceneAs<Level>().Session.SetFlag(activationFlag, true);
        }
    }

    public void ResetSwitch(bool silent = false)
    {
        groupResetPending = false;
        Collidable = true;
        pressed = false;
        if (persistent && !string.IsNullOrEmpty(activationFlag))
        {
            SceneAs<Level>().Session.SetFlag(activationFlag, false);
        }
        sprite.Play("idle");
        if (!SceneAs<Level>().Transitioning && !silent)
        {
            Audio.Play("event:/game/05_mirror_temple/button_return", Position);
        }
    }

    private void ResetSwappedSwitch()
    {
        if (tween != null)
        {
            Remove(tween);
            tween = null;
        }
        ApplyRestoredTransform();
        ResetSwitch();
    }

    private void ApplyRestoredTransform()
    {
        Position = initialPosition;
        if (direction == DirectionLeft)
        {
            Collider.Width = inWall ? 4f : 8f;
        }
        else if (direction == DirectionRight)
        {
            Collider.Position += new Vector2(8f, 0f);
            Collider.Width = inWall ? 4f : 8f;
        }
        else if (direction == DirectionDown)
        {
            Collider.Height = inWall ? 4f : 8f;
        }
        else if (direction == DirectionUp)
        {
            Collider.Height = inWall ? 4f : 8f;
        }
    }

    private bool CanRestoreSwitch(Player player)
    {
        if (player == null)
        {
            return true;
        }
        if (direction == DirectionUp)
        {
            float restBottom = initialPosition.Y + (inWall ? 4f : 8f);
            bool horizontallyOver = player.Right > initialPosition.X && player.Left < initialPosition.X + 16f;
            if (horizontallyOver && player.Top < restBottom)
            {
                return false;
            }
        }
        if (CollideCheck(player))
        {
            return false;
        }
        Vector2 pressedPosition = Position;
        Vector2 colliderPosition = Collider.Position;
        float colliderWidth = Collider.Width;
        float colliderHeight = Collider.Height;
        ApplyRestoredTransform();
        bool collidesAtRestoredPosition = CollideCheck(player);
        Position = pressedPosition;
        Collider.Position = colliderPosition;
        Collider.Width = colliderWidth;
        Collider.Height = colliderHeight;
        return !collidesAtRestoredPosition;
    }

    public void SetSwitchColor(Color color)
    {
        foreach (Component component in Components)
        {
            if (component is Sprite sprite)
            {
                sprite.Color = color;
            }
        }
    }

    private void onEnable()
    {
        Visible = (Collidable = true);
        SetSwitchColor(EnabledColor);
    }

    private void onDisable()
    {
        Collidable = false;
        if (VisibleWhenDisabled)
        {
            SetSwitchColor(DisabledColor);
            return;
        }
        Visible = false;
    }

    private void onShake(Vector2 amount)
    {
        spriteOffset += amount;
    }

    private void onMove(Vector2 amount)
    {
        startY += amount.Y;
        startX += amount.X;
        initialPosition += amount;
        Vector2 vector = pressedTarget;
        pressedTarget = vector + amount;
        if (Collidable)
        {
            MoveV(amount.Y);
            MoveH(amount.X);
        }
        else
        {
            Position += amount;
        }
    }

    public override void Render()
    {
        Vector2 position = Position;
        Position += spriteOffset;
        base.Render();
        Position = position;
    }
}
