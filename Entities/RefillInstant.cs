﻿using Celeste.Mod.Entities;
using ChroniaHelper.Utils;
using ChroniaHelper.Utils.ChroniaSystem;
using Microsoft.Xna.Framework;
using Monocle;
using System.Collections;
using System.Collections.Generic;
using static ChroniaHelper.Cores.ExtendedAttributes;

namespace ChroniaHelper.Entities;

[Tracked(false)]
[CustomEntity("ChroniaHelper/RefillInstant")]
public class RefillInstant : Entity
{
    private enum FewerMode
    {
        None,
        AnyOne,
        Dashes,
        Stamina,
        All
    }

    private enum ResetMode
    {
        None,
        Dashes,
        Stamina,
        All,
        RandomAnyOne,
        RandomDashes,
        RandomStamina,
        RandomAll
    }

    private enum WaveMode
    {
        None,
        Vertical,
        Horizontal,
        ForwardSlash,
        BackSlash,
        Clockwise,
        CounterClockwise
    }

    private static Random Random = new Random();

    private string spriteTag;

    private ChroniaColor spriteColor;

    private float freeze;

    private FewerMode fewerMode;

    private ResetMode resetMode;

    private int fewerDashes;

    private int resetDashes;

    private float fewerStamina;

    private float resetStamina;

    private bool changePlayerMax;

    private string touchSound;

    private ChroniaColor outlineColor;

    private int outlineWidth;

    private float bloomAlpha;

    private float bloomRadius;

    private ChroniaColor particleShatterColor1;

    private ChroniaColor particleShatterColor2;

    private ChroniaColor particleGlowColor1;

    private ChroniaColor particleGlowColor2;

    private float waveFrequency;

    private float waveRadius;

    private WaveMode waveMode;

    private string flagOnCollected;

    private bool twoDashes;

    private Sprite idle;

    private Sprite flash;

    private Wiggler wiggler;

    private BloomPoint bloomPoint;

    private VertexLight vertexLight;

    private SineWave sineWave;

    private Vector2 waveMoveOffset;

    private Vector2 centerPosition;

    private float rotateCounter;

    private float rotateSpriteCenterOffset;

    private Level level;

    private ParticleType particleShatter;

    private ParticleType particleRegen;

    private ParticleType particleGlow;

    private readonly Dictionary<FewerMode, FewerOperation> fewerDictionary;

    private readonly Dictionary<ResetMode, ResetOperation> resetDictionary;

    private delegate bool FewerOperation(int playerDashes, float playerStamina, int fewerDashes, float fewerStamina);

    private delegate void ResetOperation(ref int playerDashes, ref float playerStamina, int resetDashes, float resetStamina);

    public RefillInstant(EntityData data, Vector2 offset) : base(data.Position + offset)
    {
        resetDashes = data.Int("resetDashes", -1);
        twoDashes = resetDashes == 2;
        fewerDashes = data.Int("fewerDashes", -1);
        if (fewerDashes < 0)
        {
            fewerDashes = twoDashes ? 2 : -1;
        }
        fewerMode = data.Enum<FewerMode>("fewerMode", FewerMode.AnyOne);
        resetMode = data.Enum<ResetMode>("resetMode", ResetMode.All);
        fewerStamina = data.Float("fewerStamina", 20f);
        if (fewerStamina < 0)
        {
            fewerStamina = -20f;
        }
        resetStamina = data.Float("resetStamina", 110f);
        if (resetStamina < 0)
        {
            resetStamina = -110f;
        }
        changePlayerMax = data.Bool("changePlayerMax", false);
        if (changePlayerMax)
        {
            Ldm.LoadHookWithMethod<Refill>(Refill.Load);
        }
        freeze = data.Int("freeze", 3) / 60f;
        string customSprite = data.Attr("sprite", "");
        spriteTag = string.IsNullOrWhiteSpace(customSprite)
            ? (twoDashes ? "ChroniaHelper_RefillInstantTwo" : "ChroniaHelper_RefillInstant")
            : customSprite;
        spriteColor = data.PackColor("spriteColor");
        touchSound = !string.IsNullOrWhiteSpace(data.Attr("touchSound", null))
            ? data.Attr("touchSound")
            : (twoDashes ? "event:/new_content/game/10_farewell/pinkdiamond_touch" : "event:/game/general/diamond_touch");
        outlineColor = data.PackColor("outlineColor", "000000");
        outlineWidth = data.Int("outlineWidth", 1);
        bloomAlpha = data.Float("bloomAlpha", 0.8f);
        bloomRadius = data.Float("bloomRadius", 16f);
        particleShatterColor1 = !string.IsNullOrWhiteSpace(data.Attr("particleShatterColor1", null))
            ? data.Attr("particleShatterColor1").PackColor()
            : (twoDashes ? Refill.TwoDashesParticleShatterColor : Refill.OneDashesParticleShatterColor).PackColor();
        particleShatterColor2 = !string.IsNullOrWhiteSpace(data.Attr("particleShatterColor2", null))
            ? data.Attr("particleShatterColor2").PackColor()
            : (twoDashes ? Refill.TwoDashesParticleShatterColor : Refill.OneDashesParticleShatterColor).PackColor();
        particleGlowColor1 = !string.IsNullOrWhiteSpace(data.Attr("particleGlowColor1", null))
            ? data.Attr("particleGlowColor1").PackColor()
            : (twoDashes ? Refill.TwoDashesParticleShatterColor : Refill.OneDashesParticleRegenAndGlowColor).PackColor();
        particleGlowColor2 = !string.IsNullOrWhiteSpace(data.Attr("particleGlowColor2", null))
            ? data.Attr("particleGlowColor2").PackColor()
            : (twoDashes ? Refill.TwoDashesParticleShatterColor : Refill.OneDashesParticleRegenAndGlowColor).PackColor();
        waveFrequency = data.Float("waveFrequency", 0.6f);
        waveRadius = data.Float("waveRadius", 2f);
        waveMode = data.Enum<WaveMode>("waveMode", WaveMode.Vertical);
        Depth = data.Int("depth", -100);
        flagOnCollected = data.Attr("flagOnCollected", "Chronia_Refill_Flag_On_Collected");
        Collider = new Hitbox(16f, 16f, -8f, -8f);
        Add(new PlayerCollider(OnPlayer));
        centerPosition = Position;
        fewerDictionary = new Dictionary<FewerMode, FewerOperation>
        {
            { FewerMode.AnyOne, (dashes, stamina, fewerD, fewerS) => dashes < fewerD || stamina < fewerS },
            { FewerMode.Dashes, (dashes, stamina, fewerD, fewerS) => dashes < fewerD },
            { FewerMode.Stamina, (dashes, stamina, fewerD, fewerS) => stamina < fewerS },
            { FewerMode.All, (dashes, stamina, fewerD, fewerS) => dashes < fewerD && stamina < fewerS }
        };
        resetDictionary = new Dictionary<ResetMode, ResetOperation>
        {
            { ResetMode.Dashes, (ref int dashes, ref float stamina, int resetD, float resetS) => dashes = resetD },
            { ResetMode.Stamina, (ref int dashes, ref float stamina, int resetD, float resetS) => stamina = resetS },
            {
                ResetMode.All,
                (ref int dashes, ref float stamina, int resetD, float resetS) =>
                {
                    dashes = resetD;
                    stamina = resetS;
                }
            },
            {
                ResetMode.RandomAnyOne,
                (ref int dashes, ref float stamina, int resetD, float resetS) =>
                {
                    if (Random.Next(0, 2) == 0)
                    {
                        dashes = Random.Next(0, resetD + 1);
                    }
                    else
                    {
                        stamina = Random.NextFloat() * (resetS + 0.01f);
                    }
                }
            },
            { ResetMode.RandomDashes, (ref int dashes, ref float stamina, int resetD, float resetS) => dashes = Random.Next(0, resetD + 1) },
            { ResetMode.RandomStamina, (ref int dashes, ref float stamina, int resetD, float resetS) => stamina = Random.NextFloat() * (resetS + 0.01f) },
            {
                ResetMode.RandomAll,
                (ref int dashes, ref float stamina, int resetD, float resetS) =>
                {
                    dashes = Random.Next(0, resetD + 1);
                    stamina = Random.NextFloat() * (resetS + 0.01f);
                }
            }
        };
        Setup();
    }

    private void Setup()
    {
        particleShatter = new ParticleType(global::Celeste.Refill.P_Shatter)
        {
            Color = particleShatterColor1.Parsed(),
            Color2 = particleShatterColor2.Parsed()
        };
        particleRegen = new ParticleType(global::Celeste.Refill.P_Regen)
        {
            Color = particleGlowColor1.Parsed(),
            Color2 = particleGlowColor2.Parsed()
        };
        particleGlow = new ParticleType(global::Celeste.Refill.P_Glow)
        {
            Color = particleGlowColor1.Parsed(),
            Color2 = particleGlowColor2.Parsed()
        };
        Add(idle = GFX.SpriteBank.Create(spriteTag));
        idle.Color = spriteColor.Parsed();
        idle.Play("idle", false, false);
        Add(flash = GFX.SpriteBank.Create(spriteTag));
        flash.Play("flash", true, false);
        flash.Visible = false;
        flash.OnFinish = delegate (string anim)
        {
            flash.Visible = false;
        };
        rotateSpriteCenterOffset = idle.Width / 2f + idle.Width / 4f;
        Add(wiggler = Wiggler.Create(1f, 4f, delegate (float v)
        {
            idle.Scale = flash.Scale = Vector2.One * (1f + v * 0.02f);
        }, false, false));
        Add(new MirrorReflection());
        Add(bloomPoint = new BloomPoint(bloomAlpha, bloomRadius));
        Add(vertexLight = new VertexLight(Color.White, 1f, 16, 48));
        Add(sineWave = new SineWave(waveFrequency, 0f));
        if (waveMode != WaveMode.None)
        {
            waveMoveOffset = Vector2.One;
            sineWave.Randomize();
            WaveMove();
        }
        else
        {
            Remove(sineWave);
            sineWave.Counter = 0f;
        }
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);
        level = SceneAs<Level>();
    }

    public override void Update()
    {
        base.Update();
        centerPosition = Position + Collider.Center;
        if (waveMode != WaveMode.None)
        {
            WaveMove();
        }
        vertexLight.Alpha = Calc.Approach(vertexLight.Alpha, idle.Visible ? 1f : 0f, 4f * Engine.DeltaTime);
        bloomPoint.Alpha = vertexLight.Alpha * bloomAlpha;
        if (Scene.OnInterval(0.1f))
        {
            level.ParticlesFG.Emit(particleGlow, 1, centerPosition, Vector2.One * 5f);
        }
        if (Scene.OnInterval(2f) && idle.Visible)
        {
            flash.Play("flash", true, false);
            flash.Visible = true;
        }
    }

    private void WaveMove()
    {
        float xPosition = bloomPoint.X;
        float yPosition = bloomPoint.Y;
        float waveValue = sineWave.Value * waveRadius;
        switch (waveMode)
        {
            case WaveMode.Vertical:
                yPosition = waveValue + waveMoveOffset.Y;
                break;
            case WaveMode.Horizontal:
                xPosition = waveValue + waveMoveOffset.X;
                break;
            case WaveMode.ForwardSlash:
                xPosition = -waveValue + waveMoveOffset.X;
                yPosition = waveValue + waveMoveOffset.Y;
                break;
            case WaveMode.BackSlash:
                xPosition = waveValue + waveMoveOffset.X;
                yPosition = waveValue + waveMoveOffset.Y;
                break;
            case WaveMode.Clockwise:
            case WaveMode.CounterClockwise:
                rotateCounter += waveFrequency * Engine.DeltaTime * (waveMode == WaveMode.Clockwise ? -2f : 2f);
                if (rotateCounter >= 4)
                {
                    rotateCounter = 0;
                }
                double radian = (rotateCounter / 180.0) * (270 + rotateSpriteCenterOffset);
                xPosition = (float)(waveRadius * Math.Sin(radian)) + waveMoveOffset.X;
                yPosition = (float)(waveRadius * Math.Cos(radian)) + waveMoveOffset.Y;
                break;
            default:
                return;
        }
        flash.X = idle.X = bloomPoint.X = xPosition;
        flash.Y = idle.Y = bloomPoint.Y = yPosition;
    }

    public override void Render()
    {
        if (idle.Visible)
        {
            idle.DrawOutline(outlineColor.Parsed(), outlineWidth);
        }
        base.Render();
    }

    private void OnPlayer(Player player)
    {
        if (fewerMode == FewerMode.None)
        {
            return;
        }
        if (!fewerDictionary[fewerMode](player.Dashes, player.Stamina, fewerDashes < 0 ? player.MaxDashes : fewerDashes, fewerStamina < 0 ? 20f : fewerStamina))
        {
            return;
        }
        if (resetMode != ResetMode.None)
        {
            resetDictionary[resetMode](ref player.Dashes, ref player.Stamina, resetDashes < 0 ? player.MaxDashes : resetDashes, resetStamina < 0 ? 110f : resetStamina);
            if (changePlayerMax)
            {
                if (resetDashes >= 0)
                {
                    MaP.level.Session.Inventory.Dashes = resetDashes;
                }
                Md.Session.RefillMaxStamina = resetStamina < 0 ? null : resetStamina;
            }
        }
        Audio.Play(touchSound, centerPosition);
        Input.Rumble(RumbleStrength.Medium, RumbleLength.Medium);
        global::Celeste.Celeste.Freeze(freeze);
        Add(new Coroutine(RefillRoutine(player), true));
        SceneAs<Level>().Session.SetFlag(flagOnCollected);
    }

    private IEnumerator RefillRoutine(Player player)
    {
        yield return null;
        flash.Visible = false;
        yield return 0.05f;
        float num = player.Speed.Angle();
        level.ParticlesFG.Emit(particleShatter, 5, centerPosition, Vector2.One * 4f, num - 1.5707964f);
        level.ParticlesFG.Emit(particleShatter, 5, centerPosition, Vector2.One * 4f, num + 1.5707964f);
        level.ParticlesFG.Emit(particleRegen, 16, centerPosition, Vector2.One * 2f);
        SlashFx.Burst(centerPosition, num);
    }
}
