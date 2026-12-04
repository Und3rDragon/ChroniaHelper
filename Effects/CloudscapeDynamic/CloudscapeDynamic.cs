using Celeste.Mod.Backdrops;
using Celeste.Mod.Core;
using ChroniaHelper.Components;
using ChroniaHelper.Utils.CloudscapeDynamic;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using System.Linq;

namespace ChroniaHelper.Effects.CloudscapeDynamic;

[ExA.Credits("CommunalHelper for open source code")]
[CustomBackdrop("ChroniaHelper/CloudscapeDynamic")]
public class CloudscapeDynamic : Backdrop
{
    private const uint LEVEL_OF_DETAIL = 16;

    private static MTexture[] cloudTextures;

    // using one buffer even if there are multiple cloudscapes;
    // cleared when rendering another cloudscape.
    // This buffer gets resized when GameplayBuffers.Gameplay gets resized.
    private static VirtualRenderTarget bufferFullscreen;
    // This buffer stays at 320x180 regardless of zoom, used by ZoomBehavior=StaySame
    private static VirtualRenderTarget buffer320x180;

    private static Atlas cloudAtlas;
    private static Effect cloudShader;

    public enum ZoomBehaviors
    {
        StaySame,
        Adjust,
    }

    public class Options
    {
        public int Seed { get; } = 0;

        public ChroniaColor[] Colors { get; } = new[]
        {
            ChroniaColorUtils.ParseHex("6d8adaff"),
            ChroniaColorUtils.ParseHex("aea0c1ff"),
            ChroniaColorUtils.ParseHex("d9cbbcff"),
        };
        public ChroniaColor Sky { get; } = ChroniaColorUtils.ParseHex("4f9af7ff");

        public string InnerRadius { get; } = "40";
        public string OuterRadius { get; } = "400";
        public int Count { get; } = 24;

        public bool Lightning { get; } = false;

        public ChroniaColor[] LightningColors { get; } = new[]
        {
            ChroniaColorUtils.ParseHex("384bc8ff"),
            ChroniaColorUtils.ParseHex("7a50d0ff"),
            ChroniaColorUtils.ParseHex("c84dddff"),
            ChroniaColorUtils.ParseHex("3397e2ff"),
        };
        public ChroniaColor LightningFlashColor { get; } = ChroniaColor.White;

        public float LightningMinDelay { get; } = 5.0f;
        public float LightningMaxDelay { get; } = 40.0f;
        public float LightningMinDuration { get; } = 0.5f;
        public float LightningMaxDuration { get; } = 1.0f;
        public float LightningIntensity { get; } = 0.4f;

        public string OffsetX { get; } = "0";
        public string OffsetY { get; } = "0";
        public string DeltaOffsetX { get; } = "0";
        public string DeltaOffsetY { get; } = "0";

        public string ParallaxX { get; } = "0.05";
        public string ParallaxY { get; } = "0.05";

        public float InnerDensity { get; } = 1.0f;
        public float OuterDensity { get; } = 1.0f;
        public string InnerRotation { get; } = "0.002";
        public string OuterRotation { get; } = "0.2";
        public float RotationExponent { get; } = 2.0f;

        public bool HasBackgroundColor { get; } = true;
        public bool Additive { get; } = false;
        public string Alpha { get; } = "1";

        public ZoomBehaviors ZoomBehavior { get; } = ZoomBehaviors.StaySame;

        public Options() { }

        public Options(BinaryPacker.Element child)
        {
            Seed = child.Attr("seed").GetHashCode();

            Colors = child.Attr("colors", "6d8adaff,aea0c1ff,d9cbbcff")
                          .Split(',')
                          .Select(str => ChroniaColorUtils.ParseHex(str))
                          .ToArray();
            Sky = ChroniaColorUtils.ParseHex(child.Attr("bgColor", "4f9af7ff"));

            InnerRadius = child.Attr("innerRadius", "40");
            OuterRadius = child.Attr("outerRadius", "400");
            Count = child.AttrInt("rings", 24);

            Lightning = child.AttrBool("lightning", false);
            LightningColors = child.Attr("lightningColors", "384bc8ff,7a50d0ff,c84dddff,3397e2ff")
                                   .Split(',')
                                   .Select(str => ChroniaColorUtils.ParseHex(str))
                                   .ToArray();
            LightningFlashColor = ChroniaColorUtils.ParseHex(child.Attr("lightningFlashColor", "ffffffff"));

            LightningMinDelay = MathHelper.Max(child.AttrFloat("lightningMinDelay", 5.0f), 0);
            LightningMaxDelay = MathHelper.Max(child.AttrFloat("lightningMaxDelay", 40.0f), 0);
            LightningMinDuration = MathHelper.Max(child.AttrFloat("lightningMinDuration", 0.5f), 0);
            LightningMaxDuration = MathHelper.Max(child.AttrFloat("lightningMaxDuration", 1.0f), 0);
            LightningIntensity = MathHelper.Clamp(child.AttrFloat("lightningIntensity", 0.5f), 0f, 1f);

            OffsetX = child.Attr("offsetX", "0");
            OffsetY = child.Attr("offsetY", "0");
            DeltaOffsetX = child.Attr("deltaOffsetX", "0");
            DeltaOffsetY = child.Attr("deltaOffsetY", "0");

            ParallaxX = child.Attr("parallaxX", "0.05");
            ParallaxY = child.Attr("parallaxY", "0.05");

            InnerDensity = MathHelper.Clamp(child.AttrFloat("innerDensity", 1f), 0f, 2f);
            OuterDensity = MathHelper.Clamp(child.AttrFloat("outerDensity", 1f), 0f, 2f);
            InnerRotation = child.Attr("innerRotation", "0.002");
            OuterRotation = child.Attr("outerRotation", "0.2");
            RotationExponent = MathHelper.Max(child.AttrFloat("rotationExponent", 2f), 1f);

            HasBackgroundColor = child.AttrBool("hasBackgroundColor", true);
            Additive = child.AttrBool("additive", false);
            Alpha = child.Attr("alpha", "1");
            ZoomBehavior = (ZoomBehaviors)child.AttrInt("zoomBehavior", 0);
        }
    }

    private class WarpedCloud
    {
        private readonly CloudscapeDynamic parent;

        public ChroniaColor IdleColor { get; set; }
        private ChroniaColor targetColorA, targetColorB, flashColor;

        private float timer = 0f;
        private float flashDuration = 1f, flashTimer = 0f;
        private float intensity;

        private float oldPercent;

        private ChroniaColor color;

        public WarpedCloud(CloudscapeDynamic parent, ChroniaColor idleColor)
        {
            this.parent = parent;
            IdleColor = color = idleColor;
            timer = Calc.Random.Range(parent.lightningMinDelay, parent.lightningMaxDelay) * Calc.Random.NextFloat();
        }

        public ChroniaColor CalculateColor(bool force = false)
        {
            float percent = flashTimer / flashDuration;
            if (oldPercent == percent && !force)
                return color;

            float sin = ((float) Math.Sin(percent * 10) + 1) / 2f;
            ChroniaColor target = ChroniaColorUtils.Lerp(targetColorA, targetColorB, sin);
            ChroniaColor lightning = ChroniaColorUtils.Lerp(IdleColor, target, Ease.BounceIn(percent) * (1 - Ease.CubeIn(percent)));
            color = intensity > 0 ? ChroniaColorUtils.Lerp(lightning, flashColor, intensity * Ease.ExpoIn(percent)) : lightning;

            oldPercent = percent;

            return color;
        }

        public void Update(bool allowLightning)
        {
            if (allowLightning)
            {
                timer -= Engine.DeltaTime;
                if (timer <= 0)
                {
                    timer = Calc.Random.Range(parent.lightningMinDelay, parent.lightningMaxDelay);
                    flashColor = parent.lightningFlashColor;
                    flashTimer = flashDuration = Calc.Random.Range(parent.lightningMinDuration, parent.lightningMaxDuration);
                    intensity = CoreModule.Settings.AllowLightning ? parent.lightningIntensity * Ease.CubeIn(Calc.Random.NextFloat()) : 0;
                    targetColorA = ChroniaColorUtils.ColorArrayLerp(Calc.Random.NextFloat() * (parent.lightningColors.Length - 1), parent.lightningColors);
                    targetColorB = ChroniaColorUtils.ColorArrayLerp(Calc.Random.NextFloat() * (parent.lightningColors.Length - 1), parent.lightningColors);
                }
            }

            if (flashTimer > 0)
                flashTimer = Calc.Approach(flashTimer, 0, Engine.DeltaTime);
        }
    }

    private class Ring
    {
        public float Lerp { get; }
        private readonly WarpedCloud[] clouds;

        public Ring(float lerp, WarpedCloud[] clouds)
        {
            Lerp = lerp;
            this.clouds = clouds;
        }

        public void ApplyIdleColor(ChroniaColor color, ChroniaColor[] array)
        {
            for (int i = 0; i < clouds.Length; i++)
            {
                var cloud = clouds[i];
                cloud.IdleColor = color;
                array[i] = cloud.CalculateColor(force: true);
            }
        }
    }

    private ChroniaColor sky;

    private readonly SelectiveMathExpression innerRadius, outerRadius;
    private readonly SelectiveMathExpression offsetX, offsetY, deltaOffsetX, deltaOffsetY;
    private readonly SelectiveMathExpression parallaxX, parallaxY;

    private bool lightning;
    private float lightningMinDelay, lightningMaxDelay;
    private float lightningMinDuration, lightningMaxDuration;
    private float lightningIntensity;
    private ChroniaColor[] lightningColors;
    private ChroniaColor lightningFlashColor;

    private readonly SelectiveMathExpression innerRotation, outerRotation;
    private readonly float rotationExponent;

    private readonly BlendState blend;

    // 变化检测数值
    private const float deltaRadiusThreshold = 0.5f;
    private const float deltaRotationThreshold = 0.000001f;
    private float deltaTimeThreshold => 0.5f * Engine.DeltaTime;

    // 一次性布局：每朵云属于哪个环、用哪张贴图、相对圆心的角度；重建时只改远近不改角度
    private struct CloudSlot
    {
        public short Ring;
        public short Texture;
        public float Angle;
    }

    private readonly Options options;

    private Texture2D colorBuffer;
    private Mesh<CloudscapeVertex> mesh;
    private WarpedCloud[] clouds;
    private Ring[] rings;

    private ChroniaColor[] colors;
    private Color[] colorBufferData;

    private float builtInnerRadius, builtOuterRadius;
    private float nextRebuildTime;

    private CloudSlot[] slots;

    // 各环已经"还清"的旋转角度：旋转速度变化时折算进顶点角度，避免画面瞬移
    private readonly float[] ringAngle;
    private float bakedTime;
    private float lastInnerRotation, lastOuterRotation;
    private readonly SelectiveMathExpression alpha;

    private readonly ZoomBehaviors ZoomBehavior;

    private float age;

    public CloudscapeDynamic(BinaryPacker.Element child)
        : this(new Options(child)) { }

    public CloudscapeDynamic(Options options)
        : base()
    {
        UseSpritebatch = false;

        sky = options.HasBackgroundColor
            ? options.Sky
            : new ChroniaColor(Color.Transparent, 0f);

        blend = options.Additive
            ? BlendState.Additive
            : BlendState.AlphaBlend;

        innerRadius = new(options.InnerRadius, 40f, new Clamper.Float(10f, 1000000f));
        outerRadius = new(options.OuterRadius, 400f, new Clamper.Float(10f, 1000000f));

        offsetX = new(options.OffsetX);
        offsetY = new(options.OffsetY);
        deltaOffsetX = new(options.DeltaOffsetX);
        deltaOffsetY = new(options.DeltaOffsetY);

        parallaxX = new(options.ParallaxX);
        parallaxY = new(options.ParallaxY);

        lightning = options.Lightning;
        lightningMinDelay = options.LightningMinDelay;
        lightningMaxDelay = options.LightningMaxDelay;
        lightningMinDuration = options.LightningMinDuration;
        lightningMaxDuration = options.LightningMaxDuration;
        lightningIntensity = options.LightningIntensity;
        lightningColors = options.LightningColors;
        lightningFlashColor = options.LightningFlashColor;

        innerRotation = new(options.InnerRotation);
        outerRotation = new(options.OuterRotation);
        rotationExponent = options.RotationExponent;

        alpha = new(options.Alpha, 1f, new Clamper.Float(0f, 1f));
        ZoomBehavior = options.ZoomBehavior;

        this.options = options;

        ringAngle = new float[options.Count];
        lastInnerRotation = innerRotation.Value;
        lastOuterRotation = outerRotation.Value;

        Build(innerRadius.Value, outerRadius.Value);
    }

    /// <summary>
    /// 按内外半径烘焙云层网格并重建颜色缓冲。
    /// </summary>
    private void Build(float inner, float outer)
    {
        builtInnerRadius = inner;
        builtOuterRadius = outer;

        float a = MathHelper.Min(inner, outer);
        float b = MathHelper.Max(inner, outer);
        float d = b - a;

        if (slots is null)
            GenerateSlots(a, d);

        mesh?.Dispose();
        mesh = new();

        int count = options.Count;

        List<WarpedCloud> clouds = new();
        List<Ring> rings = new();

        List<WarpedCloud> cloudsInRing = new();
        short currentRing = -1;

        for (int i = 0; i < slots.Length; i++)
        {
            CloudSlot slot = slots[i];
            float percent = (float) slot.Ring / count;

            if (slot.Ring != currentRing)
            {
                if (cloudsInRing.Count > 0)
                    rings.Add(new((float) currentRing / count, cloudsInRing.ToArray()));

                cloudsInRing = new();
                currentRing = slot.Ring;
            }

            ChroniaColor color = ChroniaColorUtils.ColorArrayLerp(percent * (options.Colors.Length - 1), options.Colors);

            float radius = a + (d * percent);

            MTexture texture = cloudTextures[slot.Texture];
            float halfHeight = texture.Height / 2f;

            // 角度宽度按像素宽度换算，半径变化时每朵云在屏幕上保持同样的宽窄，只有离圆心的距离改变
            float halfAngle = texture.Width / 2f / radius;
            float step = halfAngle * 2f / LEVEL_OF_DETAIL;
            float startTh = slot.Angle + ringAngle[slot.Ring] - halfAngle;

            WarpedCloud cloud = new(this, color);
            clouds.Add(cloud);
            cloudsInRing.Add(cloud);

            int index = mesh.VertexCount;
            short id = (short) i;

            for (int j = 0; j < LEVEL_OF_DETAIL; j++)
            {
                float th = startTh + (step * j);

                // custom vertices hold polar coordinates. cartesian coordinates are computed in the shader.
                float uvx = MathHelper.Lerp(texture.LeftUV, texture.RightUV, (float) j / (LEVEL_OF_DETAIL - 1));
                CloudscapeVertex closer = new(th, radius - halfHeight, new(uvx, texture.TopUV), id, slot.Ring);
                CloudscapeVertex farther = new(th, radius + halfHeight, new(uvx, texture.BottomUV), id, slot.Ring);
                mesh.AddVertices(closer, farther);

                if (j != LEVEL_OF_DETAIL - 1)
                {
                    int o = index + (j * 2);
                    mesh.AddTriangle(o + 0, o + 1, o + 2);
                    mesh.AddTriangle(o + 1, o + 2, o + 3);
                }
            }
        }

        if (cloudsInRing.Count > 0)
            rings.Add(new((float) currentRing / count, cloudsInRing.ToArray()));

        mesh.Bake();

        this.clouds = clouds.ToArray();
        this.rings = rings.ToArray();

        EnsureValidColorBuffer();
        colors = new ChroniaColor[this.clouds.Length];
        colorBufferData = new Color[this.clouds.Length];
    }

    /// <summary>
    /// 生成一次性的云片布局（环号、贴图、角度）。<br/>
    /// 之后所有重建都沿用这份布局，数值变化时云片不会重新洗牌。
    /// </summary>
    private void GenerateSlots(float a, float d)
    {
        List<CloudSlot> result = new();

        int count = options.Count;

        Calc.PushRandom(options.Seed);

        for (short r = 0; r < count; r++)
        {
            float percent = (float) r / count;

            float radius = a + (d * percent);
            float density = MathHelper.Lerp(options.InnerDensity, options.OuterDensity, percent);

            if (density == 0 || radius <= 0)
                continue;

            float rotation = Calc.Random.NextFloat(MathHelper.TwoPi);

            float angle = 0f;

            while (angle < MathHelper.TwoPi)
            {
                int texture = (int) (Calc.Random.NextFloat() * cloudTextures.Length);
                MTexture tex = cloudTextures[texture];

                result.Add(new CloudSlot
                {
                    Ring = r,
                    Texture = (short) texture,
                    Angle = rotation + angle
                });

                angle += (tex.Width / radius) / density;
            }
        }

        Calc.PopRandom();

        slots = result.ToArray();
    }

    /// <summary>
    /// 某个环当前的旋转速度（弧度 / 秒），与 shader 里的算法保持一致。
    /// </summary>
    private float RingSpeed(float percent, float inner, float outer)
    {
        return (outer - inner) * (float) Math.Pow(Math.Abs(percent), rotationExponent) + inner;
    }

    /// <summary>
    /// 旋转速度改变时，把各环到现在为止已经转过的角度折算进顶点角度，并把 shader 使用的时间归零，避免画面瞬移。
    /// </summary>
    private void RebaseRotation(float inner, float outer)
    {
        float local = age - bakedTime;

        for (int r = 0; r < ringAngle.Length; r++)
        {
            float percent = (float) r / options.Count;
            ringAngle[r] += RingSpeed(percent, lastInnerRotation, lastOuterRotation) * local;
        }

        bakedTime = age;
        lastInnerRotation = inner;
        lastOuterRotation = outer;
    }

    /// <summary>
    /// 判断半径或旋转速度是否真的变化，并处理重建间隔。
    /// </summary>
    private bool RebuildNeeded(float inner, float outer, float innerRot, float outerRot)
    {
        bool radiusChanged = Math.Abs(inner - builtInnerRadius) >= deltaRadiusThreshold
                          || Math.Abs(outer - builtOuterRadius) >= deltaRadiusThreshold;

        bool rotationChanged = Math.Abs(innerRot - lastInnerRotation) >= deltaRotationThreshold
                            || Math.Abs(outerRot - lastOuterRotation) >= deltaRotationThreshold;

        if ((!radiusChanged && !rotationChanged) || age < nextRebuildTime)
            return false;

        nextRebuildTime = age + deltaTimeThreshold;
        return true;
    }

    private void EnsureValidColorBuffer()
    {
        int width = Math.Max(clouds.Length, 1);

        if (colorBuffer is null || colorBuffer.IsDisposed || colorBuffer.Width != width)
        {
            colorBuffer?.Dispose();
            colorBuffer = new(Engine.Graphics.GraphicsDevice, width, 1);
        }
    }

    private VirtualRenderTarget EnsureValidBuffer()
    {
        var gpBuffer = GameplayBuffers.Gameplay;

        int targetWidth = gpBuffer?.Width ?? 320;
        int targetHeight = gpBuffer?.Height ?? 180;

        // By default, use `buffer320x180` for everything until we need to zoom out.
        if (ZoomBehavior == ZoomBehaviors.StaySame || gpBuffer is null || gpBuffer.Width == 320)
        {
            // recreate the buffer if it is disposed
            if (buffer320x180 is { IsDisposed: true })
                buffer320x180 = null;

            buffer320x180 ??= VirtualContent.CreateRenderTarget("chronia_helper/shared_cloudscape_buffer_320x180", 320, 180);
            return buffer320x180;
        }

        // We need a bigger buffer due to zoomout.
        // We'll keep the 320x180 buffer around, in case some other cloudscape wants to render with ZoomBehavior=StaySame
        if (bufferFullscreen is null || bufferFullscreen.IsDisposed || bufferFullscreen.Width != gpBuffer.Width)
        {
            bufferFullscreen?.Dispose();
            bufferFullscreen = VirtualContent.CreateRenderTarget("chronia_helper/shared_cloudscape_buffer", targetWidth, targetHeight);
        }

        return bufferFullscreen;
    }

    /// <summary>
    /// 直接设置背景色与整条颜色梯度的起止色。
    /// </summary>
    /// <param name="bg">天空底色</param>
    /// <param name="gradientFrom">内圈颜色</param>
    /// <param name="gradientTo">外圈颜色</param>
    /// <param name="lerp">两者的插值比例</param>
    public void ConfigureColors(ChroniaColor bg, ChroniaColor[] gradientFrom, ChroniaColor[] gradientTo, float lerp)
    {
        sky = bg;
        foreach (Ring ring in rings)
        {
            ChroniaColor from = ChroniaColorUtils.ColorArrayLerp(ring.Lerp * (gradientFrom.Length - 1), gradientFrom);
            ChroniaColor to = ChroniaColorUtils.ColorArrayLerp(ring.Lerp * (gradientTo.Length - 1), gradientTo);
            ring.ApplyIdleColor(ChroniaColorUtils.Lerp(from, to, lerp), colors);
        }
    }

    /// <summary>
    /// 设置闪电效果参数。
    /// </summary>
    public void ConfigureLightning(
        bool enable,
        ChroniaColor[] lightningColors, ChroniaColor lightningFlashColor,
        float lightningMinDelay, float lightningMaxDelay,
        float lightningMinDuration, float lightningMaxDuration,
        float lightningIntensity)
    {
        lightning = enable;
        if (!lightning)
            return;

        this.lightningColors = lightningColors;
        this.lightningFlashColor = lightningFlashColor;
        this.lightningMinDelay = lightningMinDelay;
        this.lightningMaxDelay = lightningMaxDelay;
        this.lightningMinDuration = lightningMinDuration;
        this.lightningMaxDuration = lightningMaxDuration;
        this.lightningIntensity = lightningIntensity;
    }

    public override void Update(Scene scene)
    {
        base.Update(scene);

        if (!Visible)
            return;

        age += Engine.DeltaTime;

        float inner = innerRadius.Value;
        float outer = outerRadius.Value;
        float innerRot = innerRotation.Value;
        float outerRot = outerRotation.Value;

        if (RebuildNeeded(inner, outer, innerRot, outerRot))
        {
            RebaseRotation(innerRot, outerRot);
            Build(inner, outer);
        }

        // calculate colors once for each cloud, and store them in the color buffer texture.
        // it will be sent to the gpu so it can be sampled, instead of changing the color of each vertex (old & slow method)
        for (int i = 0; i < clouds.Length; i++)
        {
            var cloud = clouds[i];
            cloud.Update(lightning);
            colors[i] = cloud.CalculateColor();
        }
    }

    public override void BeforeRender(Scene scene)
    {
        base.BeforeRender(scene);

        EnsureValidColorBuffer();

        for (int i = 0; i < colors.Length; i++)
            colorBufferData[i] = colors[i].Parsed();

        colorBuffer.SetData(colorBufferData);
    }

    public override void Render(Scene scene)
    {
        if (scene is not Level level)
            return;
        var camera = level.Camera;

        // i think camera.Viewport.Width should be reliable for checking if zoom out is enabled?
        var nonVanillaZoom = camera.Viewport.Width != 320;
        var zoom = nonVanillaZoom ? level.Zoom : 1f;
        var cameraZoomOutOffset = new Vector2(160f / zoom - 160f, 90f / zoom - 90f);

        var offset = new Vector2(offsetX.Value, offsetY.Value);
        var parallax = new Vector2(parallaxX.Value, parallaxY.Value);
        var deltaOffset = new Vector2(deltaOffsetX.Value, deltaOffsetY.Value);

        // deltaOffset 作用在视差计算之后的最终位置，不参与视差
        var translate = offset - (camera.Position + cameraZoomOutOffset) * parallax + deltaOffset;

        // assuming that GameplayBuffers.Level is the buffer the styleground is being rendered to is wrong.
        // in some cases, (with styleground masks for instance), the backdrop is redirected to be rendered onto another buffer.
        // so we can use GraphicsDevice.GetRenderTargets and select the first one to render it here.
        // in most cases, that'll just end up being GameplayBuffers.Level anyway.
        RenderTarget2D rt = GameplayBuffers.Level;
        RenderTargetBinding[] renderTargets = Engine.Graphics.GraphicsDevice.GetRenderTargets();
        if (renderTargets.Length > 0)
            rt = renderTargets[0].RenderTarget as RenderTarget2D ?? rt;

        var buffer = EnsureValidBuffer();

        Engine.Graphics.GraphicsDevice.SetRenderTarget(buffer);
        Engine.Graphics.GraphicsDevice.Clear(sky.Parsed());
        Engine.Graphics.GraphicsDevice.BlendState = BlendState.AlphaBlend;
        Engine.Graphics.GraphicsDevice.RasterizerState = RasterizerState.CullNone;

        EffectParameterCollection parameters = cloudShader.Parameters;

        // passing the textures to the shader via Graphics.Textures does not work on XNA.
        parameters["atlas_texture"].SetValue(cloudAtlas.Sources[0].Texture_Safe);
        parameters["color_texture"].SetValue(colorBuffer);

        // rotation is calculated in the shader, since we're only doing one draw call now.
        // 用环的总数而不是实际建出来的环数，保证 shader 里的 percent 与 RingSpeed 的算法一致
        parameters["ring_count"].SetValue(options.Count);
        parameters["color_buffer_size"].SetValue(colorBuffer.Width);
        parameters["offset"].SetValue(ZoomBehavior switch
        {
            ZoomBehaviors.Adjust => translate + cameraZoomOutOffset,
            ZoomBehaviors.StaySame => translate,
            _ => translate,
        });
        parameters["inner_rotation"].SetValue(innerRotation.Value);
        parameters["outer_rotation"].SetValue(outerRotation.Value);
        parameters["rotation_exponent"].SetValue(rotationExponent);
        parameters["time"].SetValue(age - bakedTime);
        parameters["dimensions"].SetValue(new Vector2(buffer.Width, buffer.Height));

        var technique = cloudShader.Techniques[0];
        foreach (var pass in technique.Passes)
        {
            pass.Apply();
            mesh.Draw();
        }

        // important because used by some vanilla celeste shader
        Engine.Graphics.GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
        Engine.Graphics.GraphicsDevice.SamplerStates[1] = SamplerState.LinearWrap;

        // present onto RT
        Engine.Instance.GraphicsDevice.SetRenderTarget(rt);

        Renderer.StartSpritebatch(blend);
        Color bufferTint = ChroniaColor.White.Parsed(alpha.Value);
        switch (ZoomBehavior)
        {
            case ZoomBehaviors.StaySame:
                Draw.SpriteBatch.Draw(buffer, Vector2.Zero, null, bufferTint, 0f, Vector2.Zero, 1f / zoom, SpriteEffects.None, 0f);
                break;
            case ZoomBehaviors.Adjust:
                Draw.SpriteBatch.Draw(buffer, Vector2.Zero, bufferTint);
                break;
        }
        Renderer.EndSpritebatch();
    }

    public override void Ended(Scene scene)
    {
        base.Ended(scene);

        colorBuffer.Dispose();
        colorBuffer = null;
    }

    /// <summary>
    /// 加载云层图集与 shader，只能在图形设备就绪后调用。
    /// </summary>
    public static void LoadContent()
    {
        cloudAtlas = AtlasLoader.LoadAtlasFromMod("ChroniaHelper:/Graphics/Atlases/ChroniaHelper/CloudscapeDynamic/atlas");
        cloudShader = new Effect(Engine.Graphics.GraphicsDevice, Everest.Content.Get("ChroniaHelper:/Effects/CloudscapeDynamic/cloudscape.cso").Data);
        cloudTextures = cloudAtlas.GetAtlasSubtextures(string.Empty).ToArray();
    }

    /// <summary>
    /// 释放图集、shader 与共享的渲染目标。
    /// </summary>
    public static void Unload()
    {
        cloudAtlas?.Dispose();
        cloudAtlas = null;

        cloudShader?.Dispose();
        cloudShader = null;

        cloudTextures = null;

        bufferFullscreen?.Dispose();
        bufferFullscreen = null;
        buffer320x180?.Dispose();
        buffer320x180 = null;
    }
}
