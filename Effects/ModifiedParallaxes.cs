using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Celeste.Mod.Backdrops;
using ChroniaHelper.Cores;
using ChroniaHelper.Imports;
using ChroniaHelper.Utils;
using ChroniaHelper.Utils.ChroniaSystem;
using ChroniaHelper.Utils.MathExpression;
using Microsoft.Xna.Framework.Graphics;
using MonoMod.Cil;
using static ChroniaHelper.Cores.ExtendedAttributes;
using Credits = ChroniaHelper.Cores.ExtendedAttributes.Credits;

namespace ChroniaHelper.Effects;

public static class ModifiedParallaxUtils
{
    [LoadHook]
    public static void Load()
    {
        IL.Celeste.MapData.ParseBackdrop += onParseBackdrop;
    }
    [UnloadHook]
    public static void Unload()
    {
        IL.Celeste.MapData.ParseBackdrop -= onParseBackdrop;
    }

    private static void onParseBackdrop(ILContext il)
    {
        ILCursor cursor = new ILCursor(il);
        while (cursor.TryGotoNext(MoveType.After, instr => instr.MatchNewobj(typeof(Parallax))))
        {
            Log.Info($"[ChroniaHelper Modification: MaxHelpingHand/AnimatedParallax]Handling animated parallaxes at {cursor.Index} in IL for MapData.ParseBackdrop");

            cursor.EmitDelegate<Func<Parallax, Parallax>>(orig => {
                // This part is for avoiding conflict with Maddie's Anim Parallax
                // But the paths are now differentiated
                if (orig.Texture?.AtlasPath?.StartsWith("bgs/ChroniaHelper/modifiedParallax/") ?? false)
                {
                    return new ModifiedAnimatedParallax(orig.Texture);
                }
                
                if (orig.Texture?.AtlasPath?.StartsWith("bgs/ChroniaHelper/sessionParallax/") ?? false)
                {
                    return new ModifiedStaticParallax(orig.Texture);
                }
                
                return orig;
            });
        }
    }

    
    public static float EvaluateExpression(this string expression, int expressionType)
    {
        if (expressionType == 1 && expression.tryCreateSessionExpression(out var exp))
        {
            return exp.getFloatSessionExpressionValue();
        }

        return expression.ParseMathExpression();
    }

    public static MTexture ResolveTexture(BinaryPacker.Element child)
    {
        string id = child.Attr("texture");
        string atlas = child.Attr("atlas", "game");

        if (atlas == "game" && GFX.Game.Has(id))
        {
            return GFX.Game[id];
        }
        if (atlas == "gui" && GFX.Gui.Has(id))
        {
            return GFX.Gui[id];
        }

        return GFX.Misc[id];
    }

    public static string ReadString(BinaryPacker.Element child, string key)
    {
        string value = child.Attr(key);
        return string.IsNullOrEmpty(value) ? null : value;
    }

    public static List<string> ReadList(BinaryPacker.Element child, string key)
    {
        string value = child.Attr(key);
        if (string.IsNullOrEmpty(value))
        {
            return new List<string>();
        }

        return value.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
    }

    public static void ApplyParallaxData(Parallax parallax, BinaryPacker.Element child)
    {
        if (child.Attr("blendmode", "alphablend").ToLower() == "additive")
        {
            parallax.BlendState = BlendState.Additive;
        }
        parallax.DoFadeIn = child.AttrBool("fadeIn", false);
    }

    public static void RotatedRender(Parallax parallax, Scene scene, float rotation, float? originX, float? originY)
    {
        Level level = scene as Level;

        if (level == null || parallax.Texture == null)
        {
            return;
        }

        Vector2 camera = (level.Camera.Position + parallax.CameraOffset).Floor();
        Vector2 position = (parallax.Position - camera * parallax.Scroll).Floor();

        float alpha = parallax.fadeIn * parallax.Alpha * parallax.FadeAlphaMultiplier;
        if (parallax.FadeX != null)
        {
            alpha *= parallax.FadeX.Value(camera.X + 160f);
        }
        if (parallax.FadeY != null)
        {
            alpha *= parallax.FadeY.Value(camera.Y + 90f);
        }

        Color color = parallax.Color;
        if (alpha < 1f)
        {
            color *= alpha;
        }

        if (color.A <= 1)
        {
            return;
        }

        MTexture texture = parallax.Texture;
        float scale = texture.ScaleFix;

        // 旋转中心使用画布坐标（画布左上角为 0, 0），未设置时取画布中心
        Vector2 rotationOrigin = new Vector2(texture.Width, texture.Height) / 2f;
        rotationOrigin.X = originX ?? rotationOrigin.X;
        rotationOrigin.Y = originY ?? rotationOrigin.Y;

        // 绘制原点保持原版取值，使旋转中心不会连带改变贴图位置
        Vector2 drawOrigin = -texture.DrawOffset / scale;

        SpriteEffects flip = SpriteEffects.None;
        if (parallax.FlipX)
        {
            flip |= SpriteEffects.FlipHorizontally;
        }
        if (parallax.FlipY)
        {
            flip |= SpriteEffects.FlipVertically;
        }

        // 缩放后的重复间距，与贴图缩放后的循环保持一致
        float stepX = Math.Max(1f, texture.Width * scale), stepY = Math.Max(1f, texture.Height * scale);

        // 画布左上角：循环时把绘制位置折叠进一格，取当前覆盖屏幕的那一格
        Vector2 canvasTopLeft = position;
        if (parallax.LoopX)
        {
            canvasTopLeft.X -= (float)Math.Floor(canvasTopLeft.X / stepX) * stepX;
        }
        if (parallax.LoopY)
        {
            canvasTopLeft.Y -= (float)Math.Floor(canvasTopLeft.Y / stepY) * stepY;
        }

        Vector2 pivot = canvasTopLeft + rotationOrigin * scale;
        Vector2 topLeft = position;

        // 屏幕四角绕旋转中心反向旋转，求出旋转后仍需覆盖的区域
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            Vector2 corner = new Vector2(i % 2 == 0 ? 0f : 320f, i < 2 ? 0f : 180f);
            Vector2 unrotated = pivot + Rotate(corner - pivot, -rotation);

            minX = Math.Min(minX, unrotated.X);
            maxX = Math.Max(maxX, unrotated.X);
            minY = Math.Min(minY, unrotated.Y);
            maxY = Math.Max(maxY, unrotated.Y);
        }

        int minI = 0, maxI = 0, minJ = 0, maxJ = 0;

        if (parallax.LoopX)
        {
            minI = (int)Math.Floor((minX - topLeft.X) / stepX) - 1;
            maxI = (int)Math.Ceiling((maxX - topLeft.X) / stepX) + 1;
        }
        if (parallax.LoopY)
        {
            minJ = (int)Math.Floor((minY - topLeft.Y) / stepY) - 1;
            maxJ = (int)Math.Ceiling((maxY - topLeft.Y) / stepY) + 1;
        }

        for (int i = minI; i <= maxI; i++)
        {
            for (int j = minJ; j <= maxJ; j++)
            {
                Vector2 anchor = position + new Vector2(i * stepX, j * stepY);
                Vector2 drawPosition = pivot + Rotate(anchor - pivot, rotation);

                Draw.SpriteBatch.Draw(texture.Texture.Texture_Safe, drawPosition, null, color, rotation, drawOrigin, scale, flip, 0f);
            }
        }
    }

    private static Vector2 Rotate(Vector2 value, float radians)
    {
        float cos = (float)Math.Cos(radians), sin = (float)Math.Sin(radians);

        return new Vector2(value.X * cos - value.Y * sin, value.X * sin + value.Y * cos);
    }
}

public class ParallaxMeta
{
    public float? FPS { get; set; } = null;
    public string Frames { get; set; } = null;
    public string TriggerFlag { get; set; } = null;
    public bool? PlayOnce { get; set; } = null;
    public string ResetFlag { get; set; } = null;
    public int? ResetFrame { get; set; } = null;
    public string SpeedSlider { get; set; } = null;
    public string AlphaExpression { get; set; } = null;
    public List<string> FrameIndexFlag { get; set; } = new();
    public List<string> TextureIndexFlag { get; set; } = new();
    public string OverrideFrameCounter { get; set; } = null;
    public string OverrideTextureCounter { get; set; } = null;
    public string OverridePositionX { get; set; } = null;
    public string OverridePositionY { get; set; } = null;
    public string OverrideSpeedX { get; set; } = null;
    public string OverrideSpeedY { get; set; } = null;
    public string DeltaPositionX { get; set; } = null;
    public string DeltaPositionY { get; set; } = null;
    public string OverrideScrollX { get; set; } = null;
    public string OverrideScrollY { get; set; } = null;
    public string OverrideScale { get; set; } = null;
    public string OverrideRotationOriginX { get; set; } = null;
    public string OverrideRotationOriginY { get; set; } = null;
    public string OverrideRotation { get; set; } = null;
    public string OverrideRotationSpeed { get; set; } = null;
    public int? ExpressionType { get; set; } = null;
}

[Credits("Maddie for Maddie's Helping Hand codes")]
[CustomBackdrop("ChroniaHelper/ModifiedAnimatedParallax")]
public class ModifiedAnimatedParallax : Parallax
{
    private string alphaExpression = null;
    private string triggerFlag, resetFlag;
    private string speedSlider = null;
    private bool playOnce = false;
    private int resetFrame = 0;

    private List<MTexture> frames;
    private int[] frameOrder;
    private float fps, orig_fps, last_fps = 12f;

    private int currentFrame;
    private float currentFrameTimer, orig_currentFrameTimer;

    private List<string> frameIndexFlag = new(), textureIndexFlag = new();

    private string overrideFrameCounter = null;
    private string overrideTextureCounter = null;
    private string overridePositionX = null;
    private string overridePositionY = null;
    private string overrideSpeedX = null;
    private string overrideSpeedY = null;
    private string deltaPosX = null, deltaPosY = null;
    private string overrideScrollX = null, overrideScrollY = null;
    private string overrideScale = null;
    /// <summary>
    /// Chronia Expression as 0, Frost Session Expression as 1
    /// </summary>
    private int expressionType = 0;

    private string overrideRotationOriginX = null, overrideRotationOriginY = null;
    private string overrideRotation = null, overrideRotationSpeed = null;
    private float rotationRadians = 0f, rotationOffset = 0f;
    private bool rotationEnabled = false;

    public ModifiedAnimatedParallax(MTexture texture) : this(texture, true)
    {
    }

    private ModifiedAnimatedParallax(MTexture texture, bool readMeta) : base(texture)
    {
        // remove the frame number, much like decals do.
        string texturePath = Regex.Replace(texture.AtlasPath, "\\d+$", string.Empty);

        // then load all frames from that prefix.
        frames = GFX.Game.GetAtlasSubtextures(texturePath);

        // by default, the frames are just in order and last the same duration.
        frameOrder = new int[frames.Count];
        for (int i = 0; i < frameOrder.Length; i++)
        {
            frameOrder[i] = i;
        }

        Match fpsCount = Regex.Match(texturePath, "[^0-9]((?:[0-9]+\\.)?[0-9]+)fps$");
        if (fpsCount.Success)
        {
            // we found an FPS count! use it.
            orig_fps = fps = float.Parse(fpsCount.Groups[1].Value);
        }
        else
        {
            // use 12 FPS by default, like decals.
            orig_fps = fps = 12f;
        }

        if (readMeta && Everest.Content.Map.TryGetValue("Graphics/Atlases/Gameplay/" + texturePath + ".meta", out ModAsset metaYaml) && metaYaml.Type == typeof(AssetTypeYaml))
        {
            // the styleground has a metadata file! we should read it.
            ParallaxMeta meta;
            using (TextReader r = new StreamReader(metaYaml.Stream))
            {
                meta = YamlHelper.Deserializer.Deserialize<ParallaxMeta>(r);
            }

            if (meta.FPS != null)
            {
                orig_fps = fps = meta.FPS.Value;
            }

            if (meta.Frames != null)
            {
                frameOrder = Calc.ReadCSVIntWithTricks(meta.Frames);
            }
            
            if(meta.TriggerFlag != null)
            {
                triggerFlag = meta.TriggerFlag;
            }
            
            if(meta.PlayOnce != null)
            {
                playOnce = meta.PlayOnce.Value;
            }
            
            if(meta.ResetFlag != null)
            {
                resetFlag = meta.ResetFlag;
            }
            
            if(meta.ResetFrame != null)
            {
                resetFrame = meta.ResetFrame.Value;
            }
            
            if(meta.SpeedSlider != null)
            {
                speedSlider = meta.SpeedSlider;
            }
            
            if(meta.AlphaExpression != null)
            {
                alphaExpression = meta.AlphaExpression;
            }

            frameIndexFlag = meta.FrameIndexFlag;
            textureIndexFlag = meta.TextureIndexFlag;

            if(meta.OverrideFrameCounter != null)
            {
                overrideFrameCounter = meta.OverrideFrameCounter;
            }

            if(meta.OverrideTextureCounter != null)
            {
                overrideTextureCounter = meta.OverrideTextureCounter;
            }

            if(meta.OverridePositionX != null)
            {
                overridePositionX = meta.OverridePositionX;
            }

            if(meta.OverridePositionY != null)
            {
                overridePositionY = meta.OverridePositionY;
            }

            if(meta.OverrideSpeedX != null)
            {
                overrideSpeedX = meta.OverrideSpeedX;
            }

            if(meta.OverrideSpeedY != null)
            {
                overrideSpeedY = meta.OverrideSpeedY;
            }

            if(meta.DeltaPositionX != null)
            {
                deltaPosX = meta.DeltaPositionX;
            }

            if(meta.DeltaPositionY != null)
            {
                deltaPosY = meta.DeltaPositionY;
            }
            
            if(meta.OverrideScrollX != null)
            {
                overrideScrollX = meta.OverrideScrollX;
            }

            if (meta.OverrideScrollY != null)
            {
                overrideScrollY = meta.OverrideScrollY;
            }

            if(meta.OverrideScale != null)
            {
                overrideScale = meta.OverrideScale;
            }

            if(meta.OverrideRotationOriginX != null)
            {
                overrideRotationOriginX = meta.OverrideRotationOriginX;
            }

            if(meta.OverrideRotationOriginY != null)
            {
                overrideRotationOriginY = meta.OverrideRotationOriginY;
            }

            if(meta.OverrideRotation != null)
            {
                overrideRotation = meta.OverrideRotation;
            }

            if(meta.OverrideRotationSpeed != null)
            {
                overrideRotationSpeed = meta.OverrideRotationSpeed;
            }

            if(meta.ExpressionType != null)
            {
                expressionType = meta.ExpressionType.Value;
            }
        }

        rotationEnabled = overrideRotation != null || overrideRotationSpeed != null;
        
        AnalyzeIndexFlags();
        
        Texture = frames[frameOrder[0]];
        currentFrame = 0;
        orig_currentFrameTimer = currentFrameTimer = 1f / fps;
    }

    public static Backdrop Load(BinaryPacker.Element child)
    {
        ModifiedAnimatedParallax parallax = new ModifiedAnimatedParallax(ModifiedParallaxUtils.ResolveTexture(child), false);
        parallax.ApplyData(child);
        ModifiedParallaxUtils.ApplyParallaxData(parallax, child);
        return parallax;
    }

    private void ApplyData(BinaryPacker.Element child)
    {
        orig_fps = fps = child.AttrFloat("fps", 12f);
        orig_currentFrameTimer = currentFrameTimer = 1f / fps;

        string frameData = child.Attr("frames");
        if (!string.IsNullOrEmpty(frameData))
        {
            frameOrder = Calc.ReadCSVIntWithTricks(frameData);
            Texture = frames[frameOrder[0]];
            currentFrame = 0;
        }

        triggerFlag = ModifiedParallaxUtils.ReadString(child, "triggerFlag");
        playOnce = child.AttrBool("playOnce", false);
        resetFlag = ModifiedParallaxUtils.ReadString(child, "resetFlag");
        resetFrame = child.AttrInt("resetFrame", 0);
        speedSlider = ModifiedParallaxUtils.ReadString(child, "speedSlider");
        alphaExpression = ModifiedParallaxUtils.ReadString(child, "alphaExpression");
        frameIndexFlag = ModifiedParallaxUtils.ReadList(child, "frameIndexFlag");
        textureIndexFlag = ModifiedParallaxUtils.ReadList(child, "textureIndexFlag");

        frameIndexFlags.Clear();
        textureIndexFlags.Clear();
        AnalyzeIndexFlags();

        overrideFrameCounter = ModifiedParallaxUtils.ReadString(child, "overrideFrameCounter");
        overrideTextureCounter = ModifiedParallaxUtils.ReadString(child, "overrideTextureCounter");
        overridePositionX = ModifiedParallaxUtils.ReadString(child, "overridePositionX");
        overridePositionY = ModifiedParallaxUtils.ReadString(child, "overridePositionY");
        overrideSpeedX = ModifiedParallaxUtils.ReadString(child, "overrideSpeedX");
        overrideSpeedY = ModifiedParallaxUtils.ReadString(child, "overrideSpeedY");
        deltaPosX = ModifiedParallaxUtils.ReadString(child, "deltaPositionX");
        deltaPosY = ModifiedParallaxUtils.ReadString(child, "deltaPositionY");
        overrideScrollX = ModifiedParallaxUtils.ReadString(child, "overrideScrollX");
        overrideScrollY = ModifiedParallaxUtils.ReadString(child, "overrideScrollY");
        overrideScale = ModifiedParallaxUtils.ReadString(child, "overrideScale");
        overrideRotationOriginX = ModifiedParallaxUtils.ReadString(child, "overrideRotationOriginX");
        overrideRotationOriginY = ModifiedParallaxUtils.ReadString(child, "overrideRotationOriginY");
        overrideRotation = ModifiedParallaxUtils.ReadString(child, "overrideRotation");
        overrideRotationSpeed = ModifiedParallaxUtils.ReadString(child, "overrideRotationSpeed");
        expressionType = child.AttrInt("expressionType", 0);

        rotationEnabled = overrideRotation != null || overrideRotationSpeed != null;
    }

    private Dictionary<int, List<string>> frameIndexFlags = new(),
        textureIndexFlags = new();
    private void AnalyzeIndexFlags()
    {
        foreach (var item in frameIndexFlag)
        {
            string[] pair = item.Split(';', StringSplitOptions.TrimEntries);
            if (pair.Length < 2)
            {
                continue;
            }

            string[] indexes = pair[0].Split(',', StringSplitOptions.TrimEntries);
            string[] flags = pair[1].Split(',', StringSplitOptions.TrimEntries);
            foreach (var index in indexes)
            {
                if (int.TryParse(index, out int n))
                {
                    frameIndexFlags.Create(n, new());
                    foreach (var flag in flags)
                    {
                        frameIndexFlags[n].Create(flag);
                    }
                }
            }
        }
        
        foreach (var item in textureIndexFlag)
        {
            string[] pair = item.Split(';', StringSplitOptions.TrimEntries);
            if (pair.Length < 2)
            {
                continue;
            }

            string[] indexes = pair[0].Split(',', StringSplitOptions.TrimEntries);
            string[] flags = pair[1].Split(',', StringSplitOptions.TrimEntries);
            foreach (var index in indexes)
            {
                if (int.TryParse(index, out int n))
                {
                    textureIndexFlags.Create(n, new());
                    foreach (var flag in flags)
                    {
                        textureIndexFlags[n].Create(flag);
                    }
                }
            }
        }
    }

    public Vc2? originalPosition = null;
    public override void Update(Scene scene)
    {
        if(originalPosition != null)
        {
            Position = (Vc2)originalPosition;
        }
        
        base.Update(scene);

        // override speed and position first
        if (overridePositionX.HasValidContent())
        {
            if (expressionType == 1 && overridePositionX.tryCreateSessionExpression(out var exp))
            {
                Position.X = exp.getFloatSessionExpressionValue();
            }
            else if(expressionType == 0)
            {
                Position.X = overridePositionX.ParseMathExpression();
            }
        }
        if (overridePositionY.HasValidContent())
        {
            if (expressionType == 1 && overridePositionY.tryCreateSessionExpression(out var exp))
            {
                Position.Y = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Position.Y = overridePositionY.ParseMathExpression();
            }
        }
        if (overrideSpeedX.HasValidContent())
        {
            if (expressionType == 1 && overrideSpeedX.tryCreateSessionExpression(out var exp))
            {
                Speed.X = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Speed.X = overrideSpeedX.ParseMathExpression();
            }
        }
        if (overrideSpeedY.HasValidContent())
        {
            if (expressionType == 1 && overrideSpeedY.tryCreateSessionExpression(out var exp))
            {
                Speed.Y = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Speed.Y = overrideSpeedY.ParseMathExpression();
            }
        }

        if (overrideScrollX.HasValidContent())
        {
            if (expressionType == 1 && overrideScrollX.tryCreateSessionExpression(out var exp))
            {
                Scroll.X = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Scroll.X = overrideScrollX.ParseMathExpression();
            }
        }
        if (overrideScrollY.HasValidContent())
        {
            if (expressionType == 1 && overrideScrollY.tryCreateSessionExpression(out var exp))
            {
                Scroll.Y = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Scroll.Y = overrideScrollY.ParseMathExpression();
            }
        }

        // bugfix: setting new position
        originalPosition = Position;

        if (deltaPosX.HasValidContent())
        {
            if (expressionType == 1 && deltaPosX.tryCreateSessionExpression(out var exp))
            {
                Position.X += exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Position.X += deltaPosX.ParseMathExpression();
            }
        }
        if (deltaPosY.HasValidContent())
        {
            if (expressionType == 1 && deltaPosY.tryCreateSessionExpression(out var exp))
            {
                Position.Y += exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Position.Y += deltaPosY.ParseMathExpression();
            }
        }

        if (!resetFlag.IsNullOrEmpty())
        {
            if (resetFlag.GetFlag())
            {
                currentFrame = resetFrame >= 0 ? resetFrame : frameOrder.Length + resetFrame; // For calculation priority
                resetFlag.SetFlag(false);
            }
        }

        if (rotationEnabled)
        {
            if (overrideRotationSpeed.HasValidContent())
            {
                rotationOffset += MathHelper.ToRadians(overrideRotationSpeed.EvaluateExpression(expressionType)) * Engine.DeltaTime;
            }

            float angle = 0f;
            if (overrideRotation.HasValidContent())
            {
                angle = MathHelper.ToRadians(overrideRotation.EvaluateExpression(expressionType));
            }

            rotationRadians = angle + rotationOffset;
        }
        
        if (alphaExpression != null)
        {
            if (expressionType == 1 && alphaExpression.tryCreateSessionExpression(out var exp))
            {
                Alpha = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Alpha = alphaExpression.ParseMathExpression();
            }
        }
        
        if (!IsVisible(scene as Level))
        {
            return;
        }

        float? scale = null;

        if(overrideScale.HasValidContent())
        {
            if (expressionType == 1 && overrideScale.tryCreateSessionExpression(out var exp))
            {
                scale = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                scale = overrideScale.ParseMathExpression();
            }
        }

        // If frame or index is overrided by counter
        if(overrideFrameCounter.HasValidContent())
        {
            int n = overrideFrameCounter.GetCounter();
            n = NumberUtils.Mod(n, frameOrder.Length);
            Texture = frames[frameOrder[n]];
            if(scale != null)
            {
                Texture.ScaleFix = (float)scale;
            }

            return;
        }
        if (overrideTextureCounter.HasValidContent())
        {
            int n = overrideTextureCounter.GetCounter();
            n %= frames.Count;
            Texture = frames[n];
            if (scale != null)
            {
                Texture.ScaleFix = (float)scale;
            }

            return;
        }

        if (speedSlider != null)
        {
            float multiplier = (speedSlider.GetSlider() + 1f).ClampMin(0f);
            fps = orig_fps * multiplier;
            if (fps != last_fps)
            {
                currentFrameTimer *= fps / last_fps;
            }
        }
        last_fps = fps;
        
        currentFrameTimer -= Engine.DeltaTime;

        if (currentFrameTimer < 0f)
        {
            while (currentFrameTimer < 0f)
            {
                currentFrameTimer += (1f / fps).Clamp(Engine.DeltaTime, 2592000f);
            }
            
            currentFrame = currentFrame.ClampMin(0); // For frame index protection
            currentFrame %= frameOrder.Length;
            Texture = frames[frameOrder[currentFrame]];
            if (scale != null)
            {
                Texture.ScaleFix = (float)scale;
            }

            if (frameIndexFlags.ContainsKey(currentFrame))
            {
                foreach (var indexFlag in frameIndexFlags[currentFrame])
                {
                    indexFlag.SetFlag(true);
                }
            }
            
            if (textureIndexFlags.ContainsKey(frameOrder[currentFrame]))
            {
                foreach (var indexFlag in textureIndexFlags[frameOrder[currentFrame]])
                {
                    indexFlag.SetFlag(true);
                }
            }

            if (!triggerFlag.IsNullOrEmpty())
            {
                if (!triggerFlag.GetFlag())
                {
                    return;
                }
            }
            
            if (!playOnce || currentFrame != frameOrder.Length - 1)
            {
                currentFrame++;
            }
        }
    }

    public override void Render(Scene scene)
    {
        if (!rotationEnabled)
        {
            base.Render(scene);
            return;
        }

        ModifiedParallaxUtils.RotatedRender(this, scene, rotationRadians,
            overrideRotationOriginX.HasValidContent() ? overrideRotationOriginX.EvaluateExpression(expressionType) : null,
            overrideRotationOriginY.HasValidContent() ? overrideRotationOriginY.EvaluateExpression(expressionType) : null);
    }
}

[Credits("Maddie for Maddie's Helping Hand codes")]
[CustomBackdrop("ChroniaHelper/ModifiedStaticParallax")]
public class ModifiedStaticParallax : Parallax
{
    private string alphaExpression = null;
    private string overridePositionX = null;
    private string overridePositionY = null;
    private string overrideSpeedX = null;
    private string overrideSpeedY = null;
    private string deltaPosX = null, deltaPosY = null;
    private string overrideScrollX = null, overrideScrollY = null;
    private string overrideScale = null;
    /// <summary>
    /// Chronia Expression as 0, Frost Session Expression as 1
    /// </summary>
    private int expressionType = 0;

    private string overrideRotationOriginX = null, overrideRotationOriginY = null;
    private string overrideRotation = null, overrideRotationSpeed = null;
    private float rotationRadians = 0f, rotationOffset = 0f;
    private bool rotationEnabled = false;

    public ModifiedStaticParallax(MTexture texture) : this(texture, true)
    {
    }

    private ModifiedStaticParallax(MTexture texture, bool readMeta) : base(texture)
    {
        // remove the frame number, much like decals do.
        string texturePath = Regex.Replace(texture.AtlasPath, "\\d+$", string.Empty);

        if (readMeta && Everest.Content.Map.TryGetValue("Graphics/Atlases/Gameplay/" + texturePath + ".meta", out ModAsset metaYaml) && metaYaml.Type == typeof(AssetTypeYaml))
        {
            // the styleground has a metadata file! we should read it.
            ParallaxMeta meta;
            using (TextReader r = new StreamReader(metaYaml.Stream))
            {
                meta = YamlHelper.Deserializer.Deserialize<ParallaxMeta>(r);
            }

            if(meta.AlphaExpression != null)
            {
                alphaExpression = meta.AlphaExpression;
            }

            if(meta.OverridePositionX != null)
            {
                overridePositionX = meta.OverridePositionX;
            }

            if(meta.OverridePositionY != null)
            {
                overridePositionY = meta.OverridePositionY;
            }

            if(meta.OverrideSpeedX != null)
            {
                overrideSpeedX = meta.OverrideSpeedX;
            }

            if(meta.OverrideSpeedY != null)
            {
                overrideSpeedY = meta.OverrideSpeedY;
            }

            if(meta.DeltaPositionX != null)
            {
                deltaPosX = meta.DeltaPositionX;
            }

            if(meta.DeltaPositionY != null)
            {
                deltaPosY = meta.DeltaPositionY;
            }
            
            if(meta.OverrideScrollX != null)
            {
                overrideScrollX = meta.OverrideScrollX;
            }

            if (meta.OverrideScrollY != null)
            {
                overrideScrollY = meta.OverrideScrollY;
            }

            if(meta.OverrideScale != null)
            {
                overrideScale = meta.OverrideScale;
            }

            if(meta.OverrideRotationOriginX != null)
            {
                overrideRotationOriginX = meta.OverrideRotationOriginX;
            }

            if(meta.OverrideRotationOriginY != null)
            {
                overrideRotationOriginY = meta.OverrideRotationOriginY;
            }

            if(meta.OverrideRotation != null)
            {
                overrideRotation = meta.OverrideRotation;
            }

            if(meta.OverrideRotationSpeed != null)
            {
                overrideRotationSpeed = meta.OverrideRotationSpeed;
            }

            if (meta.ExpressionType != null)
            {
                expressionType = meta.ExpressionType.Value;
            }
        }

        rotationEnabled = overrideRotation != null || overrideRotationSpeed != null;
    }

    public static Backdrop Load(BinaryPacker.Element child)
    {
        ModifiedStaticParallax parallax = new ModifiedStaticParallax(ModifiedParallaxUtils.ResolveTexture(child), false);
        parallax.ApplyData(child);
        ModifiedParallaxUtils.ApplyParallaxData(parallax, child);
        return parallax;
    }

    private void ApplyData(BinaryPacker.Element child)
    {
        alphaExpression = ModifiedParallaxUtils.ReadString(child, "alphaExpression");
        overridePositionX = ModifiedParallaxUtils.ReadString(child, "overridePositionX");
        overridePositionY = ModifiedParallaxUtils.ReadString(child, "overridePositionY");
        overrideSpeedX = ModifiedParallaxUtils.ReadString(child, "overrideSpeedX");
        overrideSpeedY = ModifiedParallaxUtils.ReadString(child, "overrideSpeedY");
        deltaPosX = ModifiedParallaxUtils.ReadString(child, "deltaPositionX");
        deltaPosY = ModifiedParallaxUtils.ReadString(child, "deltaPositionY");
        overrideScrollX = ModifiedParallaxUtils.ReadString(child, "overrideScrollX");
        overrideScrollY = ModifiedParallaxUtils.ReadString(child, "overrideScrollY");
        overrideScale = ModifiedParallaxUtils.ReadString(child, "overrideScale");
        overrideRotationOriginX = ModifiedParallaxUtils.ReadString(child, "overrideRotationOriginX");
        overrideRotationOriginY = ModifiedParallaxUtils.ReadString(child, "overrideRotationOriginY");
        overrideRotation = ModifiedParallaxUtils.ReadString(child, "overrideRotation");
        overrideRotationSpeed = ModifiedParallaxUtils.ReadString(child, "overrideRotationSpeed");
        expressionType = child.AttrInt("expressionType", 0);

        rotationEnabled = overrideRotation != null || overrideRotationSpeed != null;
    }

    public Vc2? originalPosition = null;
    public override void Update(Scene scene)
    {
        if(originalPosition != null)
        {
            Position = (Vc2)originalPosition;
        }
        
        base.Update(scene);

        // override speed and position first
        if (overridePositionX.HasValidContent())
        {
            if (expressionType == 1 && overridePositionX.tryCreateSessionExpression(out var exp))
            {
                Position.X = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Position.X = overridePositionX.ParseMathExpression();
            }
        }
        if (overridePositionY.HasValidContent())
        {
            if (expressionType == 1 && overridePositionY.tryCreateSessionExpression(out var exp))
            {
                Position.Y = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Position.Y = overridePositionY.ParseMathExpression();
            }
        }
        if (overrideSpeedX.HasValidContent())
        {
            if (expressionType == 1 && overrideSpeedX.tryCreateSessionExpression(out var exp))
            {
                Speed.X = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Speed.X = overrideSpeedX.ParseMathExpression();
            }
        }
        if (overrideSpeedY.HasValidContent())
        {
            if (expressionType == 1 && overrideSpeedY.tryCreateSessionExpression(out var exp))
            {
                Speed.Y = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Speed.Y = overrideSpeedY.ParseMathExpression();
            }
        }

        if (overrideScrollX.HasValidContent())
        {
            if (expressionType == 1 && overrideScrollX.tryCreateSessionExpression(out var exp))
            {
                Scroll.X = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Scroll.X = overrideScrollX.ParseMathExpression();
            }
        }
        if (overrideScrollY.HasValidContent())
        {
            if (expressionType == 1 && overrideScrollY.tryCreateSessionExpression(out var exp))
            {
                Scroll.Y = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Scroll.Y = overrideScrollY.ParseMathExpression();
            }
        }

        // bugfix: setting new position
        originalPosition = Position;

        if (deltaPosX.HasValidContent())
        {
            if (expressionType == 1 && deltaPosX.tryCreateSessionExpression(out var exp))
            {
                Position.X += exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Position.X += deltaPosX.ParseMathExpression();
            }
        }
        if (deltaPosY.HasValidContent())
        {
            if (expressionType == 1 && deltaPosY.tryCreateSessionExpression(out var exp))
            {
                Position.Y += exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Position.Y += deltaPosY.ParseMathExpression();
            }
        }

        if (alphaExpression != null)
        {
            if (expressionType == 1 && alphaExpression.tryCreateSessionExpression(out var exp))
            {
                Alpha = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                Alpha = alphaExpression.ParseMathExpression();
            }
        }
        
        if (!IsVisible(scene as Level))
        {
            return;
        }

        float? scale = null;

        if(overrideScale.HasValidContent())
        {
            if (expressionType == 1 && overrideScale.tryCreateSessionExpression(out var exp))
            {
                scale = exp.getFloatSessionExpressionValue();
            }
            else if (expressionType == 0)
            {
                scale = overrideScale.ParseMathExpression();
            }
        }

        if (rotationEnabled)
        {
            if (overrideRotationSpeed.HasValidContent())
            {
                rotationOffset += MathHelper.ToRadians(overrideRotationSpeed.EvaluateExpression(expressionType)) * Engine.DeltaTime;
            }

            float angle = 0f;
            if (overrideRotation.HasValidContent())
            {
                angle = MathHelper.ToRadians(overrideRotation.EvaluateExpression(expressionType));
            }

            rotationRadians = angle + rotationOffset;
        }
    }

    public override void Render(Scene scene)
    {
        if (!rotationEnabled)
        {
            base.Render(scene);
            return;
        }

        ModifiedParallaxUtils.RotatedRender(this, scene, rotationRadians,
            overrideRotationOriginX.HasValidContent() ? overrideRotationOriginX.EvaluateExpression(expressionType) : null,
            overrideRotationOriginY.HasValidContent() ? overrideRotationOriginY.EvaluateExpression(expressionType) : null);
    }
}