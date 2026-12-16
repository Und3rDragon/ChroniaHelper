using Celeste.Mod.Entities;
using ChroniaHelper.Cores.SampleJumpThrough;
using ChroniaHelper.Imports;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using MonoMod.Utils;
using System.Collections;
using System.Reflection;
using static ChroniaHelper.Cores.ExtendedAttributes;

namespace ChroniaHelper.Entities;

[CustomEntity("ChroniaHelper/SampleJumpThroughDown")]
[Tracked]
[ExA.Credits("Maddie for Sideways and Upside-down Jumpthru codes" +
    "pixelator for VortexHelper attached jumpthru codes")]
public class SampleJumpThroughDown : JumpThru {

    private static FieldInfo playerVarJumpTimer = typeof(Player).GetField("varJumpTimer", BindingFlags.Instance | BindingFlags.NonPublic);
    private static MethodInfo playerJumpthruBoostBlockedCheck = typeof(Player).GetMethod("JumpThruBoostBlockedCheck", BindingFlags.Instance | BindingFlags.NonPublic);

    private static ILHook playerOrigUpdateHook;
    private static Hook canUnDuckHook;

    private static readonly Hitbox normalHitbox = new Hitbox(8f, 11f, -4f, -11f);

    [SelectiveLoadHook]
    public static void Load() {
        activateHooks();
    }

    [SelectiveUnloadHook]
    public static void Unload() {
        deactivateHooks();
    }

    public static void activateHooks() 
    {
        // fix general actor/platform behavior to make them comply with jumpthrus.
        IL.Celeste.Actor.MoveVExact += addUpsideDownJumpthrusInMoveVExact;
        IL.Celeste.Platform.MoveVExactCollideSolids += addUpsideDownJumpthrusInCollideSolids;

        using (new DetourConfigContext(new DetourConfig("ChroniaHelper", before: new[] { "*" })).Use()) {
            // fix player specific behavior allowing them to go through upside-down jumpthrus.
            On.Celeste.Player.OnCollideV += onPlayerOnCollideV;

            // block player if they try to climb past an upside-down jumpthru.
            IL.Celeste.Player.ClimbUpdate += patchPlayerClimbUpdate;

            // ignore upside-down jumpthrus in select places.
            playerOrigUpdateHook = new ILHook(typeof(Player).GetMethod("orig_Update"), filterOutJumpThrusFromCollideChecks);
            IL.Celeste.Platform.MoveVExactCollideSolids += filterOutJumpThrusFromCollideChecks;
            IL.Celeste.Player.DashUpdate += filterOutJumpThrusFromCollideChecks;
            IL.Celeste.Player.RedDashUpdate += filterOutJumpThrusFromCollideChecks;
            IL.Celeste.Actor.MoveVExact += filterOutJumpThrusFromCollideChecks;

            // listen for the player unducking, to knock the player down before they would go through upside down jumpthrus.
            On.Celeste.Player.Update += onPlayerUpdate;

            // upside-down jumpthrus never have a player rider.
            On.Celeste.JumpThru.HasPlayerRider += onJumpthruHasPlayerRider;

            canUnDuckHook = new Hook(typeof(Player).GetMethod("get_CanUnDuck"), typeof(SampleJumpThroughDown).GetMethod("modCanUnDuck", BindingFlags.NonPublic | BindingFlags.Static));
        }
    }

    public static void deactivateHooks() 
    {
        IL.Celeste.Actor.MoveVExact -= addUpsideDownJumpthrusInMoveVExact;
        IL.Celeste.Platform.MoveVExactCollideSolids -= addUpsideDownJumpthrusInCollideSolids;

        On.Celeste.Player.OnCollideV -= onPlayerOnCollideV;
        IL.Celeste.Player.ClimbUpdate -= patchPlayerClimbUpdate;

        playerOrigUpdateHook?.Dispose();
        IL.Celeste.Platform.MoveVExactCollideSolids -= filterOutJumpThrusFromCollideChecks;
        IL.Celeste.Player.DashUpdate -= filterOutJumpThrusFromCollideChecks;
        IL.Celeste.Player.RedDashUpdate -= filterOutJumpThrusFromCollideChecks;
        IL.Celeste.Actor.MoveVExact -= filterOutJumpThrusFromCollideChecks;

        On.Celeste.Player.Update -= onPlayerUpdate;

        On.Celeste.JumpThru.HasPlayerRider -= onJumpthruHasPlayerRider;

        canUnDuckHook?.Dispose();
        canUnDuckHook = null;
    }

    private static void addUpsideDownJumpthrusInMoveVExact(ILContext il) {
        ILCursor cursor = new ILCursor(il);

        VariableDefinition localPlatform = null;
        foreach (VariableDefinition local in il.Method.Body.Variables) {
            if (local.VariableType.FullName == "Celeste.Platform") {
                localPlatform = local;
                break;
            }
        }

        // position before the moveY > 0 check
        if (cursor.TryGotoNext(MoveType.AfterLabel, instr => instr.MatchLdarg(1), instr => instr.MatchLdcI4(0))) {
            // look for the code setting movementCounter
            ILCursor cursor2 = cursor.Clone();
            if (cursor2.TryGotoNext(MoveType.AfterLabel, instr => instr.MatchLdarg(0), instr => instr.MatchLdflda<Actor>("movementCounter"))) {

                // insert our check for upside-down jumpthrus
                cursor.Emit(OpCodes.Ldarg_0);
                cursor.Emit(OpCodes.Ldarg_1);
                cursor.EmitDelegate<Func<Actor, int, JumpThru>>((self, moveV) => {
                    int moveDirection = Math.Sign(moveV);
                    if (moveV < 0 && !self.IgnoreJumpThrus) {
                        JumpThru jumpthru = self.CollideFirstOutside<SampleJumpThroughDown>(self.Position + Vector2.UnitY * moveDirection);
                        if (jumpthru != null) {
                            // hit upside-down jumpthru while going up
                            return jumpthru;
                        }
                    }

                    return null;
                });

                // store the platform in the local variable dedicated to it: if it is non-null, the variable will be used
                // to build the collision data.
                cursor.Emit(OpCodes.Stloc, localPlatform);
                cursor.Emit(OpCodes.Ldloc, localPlatform);

                // if non-null, jump to the same code vanilla uses when the actor hits something.
                cursor.Emit(OpCodes.Brtrue, cursor2.Next);
            }
        }
    }

    private static void addUpsideDownJumpthrusInCollideSolids(ILContext il) {
        ILCursor cursor = new ILCursor(il);

        VariableDefinition localPlatform = null;
        foreach (VariableDefinition local in il.Method.Body.Variables) {
            if (local.VariableType.FullName == "Celeste.Platform") {
                localPlatform = local;
                break;
            }
        }

        // position before the moveY > 0 check
        if (cursor.TryGotoNext(MoveType.AfterLabel, instr => instr.MatchLdarg(1), instr => instr.MatchLdcI4(0))) {
            // look for the next platform != null check to figure out the target
            ILCursor cursor2 = cursor.Clone();
            if (cursor2.TryGotoNext(MoveType.After, instr => instr.MatchLdloc(localPlatform.Index), instr => instr.OpCode == OpCodes.Brtrue_S)) {

                // inject our check for jumpthrus
                cursor.Emit(OpCodes.Ldarg_0);
                cursor.Emit(OpCodes.Ldarg_1);
                cursor.EmitDelegate<Func<Platform, int, Platform>>((self, moveV) => {
                    int moveDirection = Math.Sign(moveV);
                    if (moveV < 0) {
                        return self.CollideFirstOutside<SampleJumpThroughDown>(self.Position + Vector2.UnitY * moveDirection);
                    }
                    return null;
                });

                // store the platform in the local variable dedicated to it: if it is non-null, the variable will be used
                // to build the collision data.
                cursor.Emit(OpCodes.Stloc, localPlatform);
                cursor.Emit(OpCodes.Ldloc, localPlatform);

                // if the check passes, jump to the same target as vanilla.
                cursor.Emit(OpCodes.Brtrue_S, cursor2.Prev.Operand);
            }
        }
    }

    // those 2 methods are extracted for easier hooking by Gravity Helper. (see https://github.com/maddie480/MaddieHelpingHand/pull/1)

    private static bool playerMovingUp(Player player) => player.Speed.Y < 0;

    private static int updateClimbMove(Player player, int lastClimbMove) {
        if (Input.MoveY.Value == -1 && player.CollideCheckOutside<SampleJumpThroughDown>(player.Position - Vector2.UnitY)) {
            player.Speed.Y = 0;
            return 0;
        }
        return lastClimbMove;
    }

    private static void onPlayerOnCollideV(On.Celeste.Player.orig_OnCollideV orig, Player self, CollisionData data) {
        // we just want to kill a piece of code that executes in these conditions (supposed to push the player left or right when hitting a wall angle).
        if (self.StateMachine.State != 19 && self.StateMachine.State != 3 && self.StateMachine.State != 9 && playerMovingUp(self)
            && self.CollideCheckOutside<SampleJumpThroughDown>(self.Position - Vector2.UnitY)) {

            // kill the player's vertical speed.
            self.Speed.Y = 0;

            // reset varJumpTimer to prevent a weird "stuck on ceiling" effect.
            playerVarJumpTimer.SetValue(self, 0);
        }

        orig(self, data);
    }

    private static void filterOutJumpThrusFromCollideChecks(ILContext il) {
        ILCursor cursor = new ILCursor(il);

        // create a Vector2 temporary variable
        VariableDefinition checkAtPositionStore = new VariableDefinition(il.Import(typeof(Vector2)));
        il.Body.Variables.Add(checkAtPositionStore);

        while (cursor.Next != null) {
            Instruction nextInstruction = cursor.Next;
            if (nextInstruction.OpCode == OpCodes.Call || nextInstruction.OpCode == OpCodes.Callvirt) {
                switch ((nextInstruction.Operand as MethodReference)?.FullName ?? "") {
                    case "T Monocle.Entity::CollideFirstOutside<Celeste.JumpThru>(Microsoft.Xna.Framework.Vector2)":
                        cursor.Index++;

                        // nullify if mod jumpthru.
                        cursor.EmitDelegate<Func<JumpThru, JumpThru>>(jumpThru => {
                            if (jumpThru?.GetType() == typeof(SampleJumpThroughDown))
                                return null;
                            return jumpThru;
                        });
                        break;
                    case "System.Boolean Monocle.Entity::CollideCheckOutside<Celeste.JumpThru>(Microsoft.Xna.Framework.Vector2)":

                        callOrigMethodKeepingEverythingOnStack(cursor, checkAtPositionStore);

                        // check if colliding with a jumpthru but not an upside-down jumpthru.
                        cursor.EmitDelegate<Func<bool, Entity, Vector2, bool>>((orig, self, at) => orig && !self.CollideCheckOutside<SampleJumpThroughDown>(at));
                        break;
                    case "System.Boolean Monocle.Entity::CollideCheck<Celeste.JumpThru>()":

                        // we want stack to be: CollideCheck result, this
                        cursor.Index++;
                        cursor.Emit(OpCodes.Ldarg_0);

                        // turn check to false if colliding with an upside-down jumpthru.
                        cursor.EmitDelegate<Func<bool, Player, bool>>((vanillaCheck, self) => vanillaCheck && !self.CollideCheck<SampleJumpThroughDown>());
                        break;

                    case "System.Collections.Generic.List`1<Monocle.Entity> Monocle.Tracker::GetEntities<Celeste.JumpThru>()":

                        cursor.Index++;

                        // remove all mod jumpthrus from the returned list.
                        cursor.EmitDelegate<Func<List<Entity>, List<Entity>>>(matches => {
                            for (int i = 0; i < matches.Count; i++) {
                                if (matches[i].GetType() == typeof(SampleJumpThroughDown)) {
                                    matches.RemoveAt(i);
                                    i--;
                                }
                            }
                            return matches;
                        });
                        break;
                }
            }

            cursor.Index++;
        }
    }

    private static void callOrigMethodKeepingEverythingOnStack(ILCursor cursor, VariableDefinition checkAtPositionStore) {
        // store the position in the local variable
        cursor.Emit(OpCodes.Stloc, checkAtPositionStore);
        cursor.Emit(OpCodes.Ldloc, checkAtPositionStore);

        // let vanilla call CollideCheck
        cursor.Index++;

        // reload the parameters
        cursor.Emit(OpCodes.Ldarg_0);
        cursor.Emit(OpCodes.Ldloc, checkAtPositionStore);
    }

    private static void patchPlayerClimbUpdate(ILContext il) {
        ILCursor cursor = new ILCursor(il);

        // in decompiled code, we want to get ourselves just before the last occurrence of "if (climbNoMoveTimer <= 0f)".
        while (cursor.TryGotoNext(
            instr => instr.MatchStfld<Vector2>("Y"),
            instr => instr.MatchLdarg(0),
            instr => instr.MatchLdfld<Player>("climbNoMoveTimer"),
            instr => instr.MatchLdcR4(0f))) {

            cursor.Index += 2;

            FieldInfo f_lastClimbMove = typeof(Player).GetField("lastClimbMove", BindingFlags.NonPublic | BindingFlags.Instance);

            cursor.Emit(OpCodes.Ldarg_0);
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.Emit(OpCodes.Ldfld, f_lastClimbMove);

            // if climbing is blocked by an upside down jumpthru, cancel the climb (lastClimbMove = 0 and Speed.Y = 0).
            // injecting that at that point in the method allows it to drain stamina as if the player was not climbing.
            cursor.EmitDelegate<Func<Player, int, int>>(updateClimbMove);

            cursor.Emit(OpCodes.Stfld, f_lastClimbMove);
            cursor.Emit(OpCodes.Ldarg_0);
        }
    }

    private static void onPlayerUpdate(On.Celeste.Player.orig_Update orig, Player self) {
        bool unduckWouldGoThroughPlatform = self.Ducking && !self.CollideCheck<SampleJumpThroughDown>();
        if (unduckWouldGoThroughPlatform) {
            Collider bak = self.Collider;
            self.Collider = normalHitbox;
            unduckWouldGoThroughPlatform = self.CollideCheck<SampleJumpThroughDown>();
            self.Collider = bak;
        }

        orig(self);

        if (unduckWouldGoThroughPlatform && !self.Ducking) {
            // we just unducked, and are now inside an upside-down jumpthru. aaaaaaaaa
            // knock the player down if possible!
            while (self.CollideCheck<SampleJumpThroughDown>() && !self.CollideCheck<Solid>(self.Position + new Vector2(0f, 1f))) {
                self.Position.Y++;
            }
        }
    }

    private delegate bool orig_get_CanUnDuck(Player self);
    private static bool modCanUnDuck(orig_get_CanUnDuck orig, Player self) {
        bool result = orig(self);
        if (!result || !self.Ducking || self.CollideCheck<SampleJumpThroughDown>()) {
            return result;
        }

        // if we're here, vanilla allows un-ducking, we're currently ducking, and aren't hitting an upside-down jumpthru.
        // so, we want to virtually unduck Madeline and see if she would go through any upside-down jumpthru.

        Collider bakCollider = self.Collider;
        float bakPositionY = self.Position.Y;

        self.Collider = normalHitbox;
        if (self.CollideCheck<SampleJumpThroughDown>()) {
            // unducking would make it go through an upside-down jumpthru. aaaaaaaaa
            // knock the player down if possible!
            while (self.CollideCheck<SampleJumpThroughDown>() && !self.CollideCheck<Solid>(self.Position + new Vector2(0f, 1f))
                && !self.CollideCheckOutside<JumpThru>(self.Position + new Vector2(0f, 1f))) {

                self.Position.Y++;
            }

            // allow un-ducking if we can knock the player low enough for them not to be inside the jumpthru anymore.
            result = !self.CollideCheck<SampleJumpThroughDown>();
        }

        self.Collider = bakCollider;
        self.Position.Y = bakPositionY;

        return result;
    }

    private int columns;
    protected string overrideTexture;
    private float animationDelay;
    private bool pushPlayer;
    private bool squishPlayer;
    private bool cornerCorrect;
    private bool attached;

    private float crumbleDelay;
    private bool createDebris;
    private bool destroyAttached;
    private string crumbleSfx;

    private Vector2 shakeOffset;

    public SampleJumpThroughDown(EntityData data, Vector2 offset)
        : base(data.Position + offset, data.Width, true) {

        Ldm.LoadHook(typeof(SampleJumpThroughDown));

        columns = data.Width / 8;
        Depth = -60;
        overrideTexture = data.Attr("texture", "default");
        animationDelay = data.Float("animationDelay", -1f);
        pushPlayer = data.Bool("pushPlayer", false);
        cornerCorrect = data.Bool("cornerCorrect", false);
        attached = data.Bool("attached", defaultValue: false);
        squishPlayer = data.Bool("squishPlayer", defaultValue: attached);

        crumbleDelay = data.Float("crumbleDelay", -1f);
        createDebris = data.Bool("createDebris", defaultValue: true);
        destroyAttached = data.Bool("destroyAttached", defaultValue: false);
        crumbleSfx = data.Attr("crumbleSfx", SFX.game_10_quake_rockbreak);

        if (crumbleDelay >= 0f) {
            Add(new Coroutine(CrumbleSequence()));
        }

        if (attached) {
            Add(new StaticMover {
                SolidChecker = solid => CollideCheck(solid, Position - Vector2.UnitX) || CollideCheck(solid, Position + Vector2.UnitX),
                OnMove = amount => {
                    MoveH(amount.X);
                    MoveV(amount.Y);
                },
                OnShake = amount => shakeOffset += amount
            });
        }

        // shift the hitbox a bit to match the graphic
        Collider.Top += 3;
    }

    public override void Awake(Scene scene) {

        AreaData areaData = AreaData.Get(scene);
        string jumpthru = areaData.Jumpthru;
        if (!string.IsNullOrEmpty(overrideTexture) && !overrideTexture.Equals("default")) {
            jumpthru = overrideTexture;
        }

        // 贴图名可能带编号序列：不带编号时直接命中，带编号时取第一帧
        MTexture[] atlasFrames = GFX.Game.GetAtlasSubtextures("objects/jumpthru/" + jumpthru).ToArray();
        MTexture mTexture = atlasFrames.Length > 0
            ? atlasFrames[0]
            : GFX.Game["objects/jumpthru/" + jumpthru];

        int textureWidthInTiles = mTexture.Width / 8;

        // 逐格决定使用图集中的哪一块，动画与静态绘制共用同一套取块规则
        Point[] blocks = new Point[columns];

        for (int i = 0; i < columns; i++) {
            int xTilePosition;
            int yTilePosition;
            if (i == 0) {
                xTilePosition = 0;
                yTilePosition = ((!CollideCheck<Solid>(Position + new Vector2(-1f, 0f))) ? 1 : 0);
            } else if (i == columns - 1) {
                xTilePosition = textureWidthInTiles - 1;
                yTilePosition = ((!CollideCheck<Solid>(Position + new Vector2(1f, 0f))) ? 1 : 0);
            } else {
                xTilePosition = 1 + Calc.Random.Next(textureWidthInTiles - 2);
                yTilePosition = Calc.Random.Choose(0, 1);
            }

            blocks[i] = new Point(xTilePosition, yTilePosition);
        }

        if (animationDelay > 0f) {
            if (atlasFrames.Length > 0) {
                Add(new JumpThroughAnimator(
                    atlasFrames, columns, horizontal: true, animationDelay, blocks,
                    flipY: true, yOffset: 8f)
                {
                    Depth = Depth
                });
            }
        } else {
            for (int i = 0; i < columns; i++) {
                Image image = new Image(mTexture.GetSubtexture(blocks[i].X * 8, blocks[i].Y * 8, 8, 8));
                image.X = i * 8;
                image.Y = 8;
                image.Scale.Y = -1;
                Add(image);
            }
        }

        if (attached) {
            // 收集吸附在本板上的 StaticMover，使其随板一同移动
            // 原版 Spike / Spring 的检查器只认「朝上」的面，这里补一段几何判定，
            // 让贴着下表面的附属性实体也能挂上本板
            foreach (StaticMover component in scene.Tracker.GetComponents<StaticMover>()) {
                if (component.Platform is not null) {
                    continue;
                }

                if (component.IsRiding(this) || IsRestingUnderBoard(component)) {
                    staticMovers.Add(component);
                    component.Platform = this;
                    component.OnAttach?.Invoke(this);
                }
            }
        }
    }

    /// <summary>
    /// 附属实体的检查器是否把它判在板的下表面一侧（朝下的板专有）。
    /// 原版尖刺与弹簧的 StaticMover 只按「自己脚下」找平台，朝下的板上永远命中不了，
    /// 因此这里改用几何重叠来收编它们。
    /// </summary>
    private bool IsRestingUnderBoard(StaticMover component) {
        Entity entity = component.Entity;
        return entity is not null
            && entity.Bottom <= Top + 2f
            && entity.Bottom >= Top - 8f
            && entity.Left >= Left - 8f
            && entity.Right <= Right + 8f
            && CollideCheck(entity);
    }

    public override void MoveVExact(int move) {
        bool playerInverted = APIGravityHelper.playerInverted;

        if (!playerInverted) {
            // if we are going to hit the player while moving down... this means we are pushing them down. So... we need to push them down :theoreticalwoke:
            // we give up pushing them down if that would be through a wall, though. This makes jumpthru clip possible, but vanilla jumpthrus don't do better.
            Player p;
            while (move > 0 && !CollideCheck<Player>() && (p = CollideFirst<Player>(Position + Vector2.UnitY * move)) != null) {
                if (p.MoveVExact(1)) {
                    if (squishPlayer) {
                        // player will die instead of clipping through the jumpthru
                        p.Die(Vector2.Zero);
                    }
                    break;
                }
            }
        }

        base.MoveVExact(move);
    }

    private static bool onJumpthruHasPlayerRider(On.Celeste.JumpThru.orig_HasPlayerRider orig, JumpThru self) {
        if (self is SampleJumpThroughDown) {
            // upside-down jumpthrus never have a player rider because... well, they're upside-down.
            return false;
        }
        return orig(self);
    }

    /// <summary>
    /// 玩家站上（或反重力下贴上）板面后开始倒计时，时间到后板体碎裂。
    /// </summary>
    private IEnumerator CrumbleSequence() {
        while (!PlayerOnBoard()) {
            yield return null;
        }

        for (float time = 0f; time < crumbleDelay; time += Engine.DeltaTime) {
            yield return null;
        }

        Break();
    }

    /// <summary>
    /// 玩家是否正站在（反重力下则是贴在）板面上。
    /// 反重力时玩家位于板上方，正常重力时玩家位于板下方。
    /// </summary>
    private bool PlayerOnBoard() {
        Player p = CollideFirst<Player>();
        if (p is null) {
            return false;
        }

        // 板体材质面在下边缘，玩家贴着哪一侧取决于重力方向
        bool playerAbove = p.Center.Y <= Center.Y;
        bool inverted = APIGravityHelper.playerInverted;

        return inverted ? playerAbove : !playerAbove;
    }

    /// <summary>
    /// 碎裂：播放音效、关闭碰撞、按需生成碎屑并销毁吸附的实体。
    /// </summary>
    public void Break() {
        if (!Collidable) {
            return;
        }

        Audio.Play(crumbleSfx, Position);
        Collidable = false;

        if (createDebris) {
            for (int i = 0; i < Width; i += 8) {
                if (!Scene.CollideCheck<Solid>(new Rectangle((int) X + i, (int) Y, 8, 8))) {
                    Scene.Add(Engine.Pooler.Create<Debris>().Init(Position + new Vector2(i + 4, 4), '9', true).BlastFrom(TopCenter));
                }
            }
        }

        if (destroyAttached) {
            DestroyStaticMovers();
        }

        RemoveSelf();
    }

    public override void Update() {
        base.Update();

        // if we are supposed to push the player and the player is hitting us...
        Player p;
        if (pushPlayer && (p = CollideFirst<Player>()) != null) {
            DynData<Player> playerData = new DynData<Player>(p);

            // player is moving down, not on the ground, not climbing, not blocked => push them down
            if (p.Speed.Y >= 0f && !playerData.Get<bool>("onGround") && (p.StateMachine.State != 1 || playerData.Get<int>("lastClimbMove") == -1)
                && !((bool) playerJumpthruBoostBlockedCheck.Invoke(p, new object[0]))) {

                p.MoveV(40f * Engine.DeltaTime);
            }
        }

        // 冲刺角修正：玩家水平冲刺贴向板的下表面时，把玩家吸附到板的材质表面
        // 吸附范围与目标以实体位置为基准，取自板体一侧的 6 像素区间
        if (cornerCorrect && (p = CollideFirst<Player>()) != null
            && (p.StateMachine.State == Player.StDash || p.StateMachine.State == Player.StRedDash)
            && Math.Abs(p.DashDir.Y) < 0.1f) {

            // 表面在下边缘：玩家上边缘落在 [Y+2, Bottom] 内即吸附到 Bottom
            if (p.Top >= Y + 2f && p.Top <= Bottom)
                p.MoveVExact((int) (Bottom - p.Top));
        }
    }

    public override void Render() {
        Position += shakeOffset;
        base.Render();
        Position -= shakeOffset;
    }
}