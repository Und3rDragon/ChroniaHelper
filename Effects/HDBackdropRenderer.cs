using ChroniaHelper.Utils;
using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using static ChroniaHelper.Cores.ExtendedAttributes;

namespace ChroniaHelper.Effects;

public static class HDBackdropRenderer
{
    public static bool Active { get; private set; }

    [LoadHook]
    public static void Load()
    {
        IL.Celeste.Level.Render += LevelRender;
    }

    [UnloadHook]
    public static void Unload()
    {
        IL.Celeste.Level.Render -= LevelRender;
        Active = false;
    }

    private static void LevelRender(ILContext il)
    {
        ILCursor cursor = new(il);
        if (!cursor.TryGotoNext(instr => instr.MatchLdnull(), instr => instr.MatchCallvirt<GraphicsDevice>("SetRenderTarget"))
            || !cursor.TryGotoNext(instr => instr.MatchCallvirt<SpriteBatch>("Begin")))
        {
            Log.Warn("ChroniaHelper/HDBackdropRenderer: Level.Render anchor was not found, HD backdrops will not render.");
            return;
        }
        cursor.EmitDelegate<Action>(RenderHDBackgrounds);
        Active = true;

        if (cursor.TryGotoNext(MoveType.After, instr => instr.MatchCallvirt<SpriteBatch>("End")))
        {
            cursor.EmitDelegate<Action>(RenderHDForegrounds);
        }
        else
        {
            Log.Warn("ChroniaHelper/HDBackdropRenderer: Level.Render foreground anchor was not found.");
        }
    }

    private static void RenderHDBackgrounds() => RenderHDBackdrops(false);

    private static void RenderHDForegrounds() => RenderHDBackdrops(true);

    private static void RenderHDBackdrops(bool foreground)
    {
        if (Engine.Scene is not Level level)
        {
            return;
        }

        List<Backdrop> backdrops = foreground ? level.Foreground.Backdrops : level.Background.Backdrops;
        bool started = false;
        foreach (Backdrop backdrop in backdrops)
        {
            if (!backdrop.Visible || backdrop is not (ActiveFontRenderer or DisplayFontRenderer))
            {
                continue;
            }

            if (!started)
            {
                if (!foreground)
                {
                    level.BackgroundColor = Color.Transparent;
                }

                Matrix matrix = Engine.ScreenMatrix;
                if (SaveData.Instance != null && SaveData.Instance.Assists.MirrorMode)
                {
                    matrix *= Matrix.CreateTranslation(-Engine.Viewport.Width, 0f, 0f);
                    matrix *= Matrix.CreateScale(-1f, 1f, 1f);
                }
                Draw.SpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, ColorGrade.Effect, matrix);
                started = true;
            }

            if (backdrop is ActiveFontRenderer afr)
            {
                afr.RenderHD(level);
            }
            else if (backdrop is DisplayFontRenderer dfr)
            {
                dfr.RenderHD(level);
            }
        }

        if (started)
        {
            Draw.SpriteBatch.End();
        }
    }
}
