using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Framework.Utilities;

internal sealed class ProbeGame : Game
{
    private readonly GraphicsDeviceManager graphics;
    private RenderTarget2D target;
    private int frame;

    public ProbeGame()
    {
        graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 640,
            PreferredBackBufferHeight = 360,
            SynchronizeWithVerticalRetrace = false,
        };
        IsFixedTimeStep = false;
    }

    protected override void LoadContent()
    {
        Console.WriteLine($"backend={PlatformInfo.GraphicsBackend}");
        target = new RenderTarget2D(
            GraphicsDevice,
            640,
            360,
            false,
            SurfaceFormat.Color,
            DepthFormat.None);
        Console.WriteLine("rt-created");
    }

    protected override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        base.Draw(gameTime);

        GraphicsDevice.SetRenderTarget(target);
        GraphicsDevice.Clear(Color.Crimson);
        GraphicsDevice.SetRenderTarget(null);

        var pixels = new Color[640 * 360];
        try
        {
            target.GetData(pixels);
            Console.WriteLine(
                $"frame={frame} read-ok first={pixels[0]} center={pixels[640 * 180 + 320]}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"frame={frame} read-error {ex.GetType().Name}: {ex.Message}");
        }

        frame++;
        Console.WriteLine($"frame={frame} draw-done");

        if (frame >= 5)
        {
            Console.WriteLine("request-exit");
            Exit();
        }
    }
}

internal static class Program
{
    private static int Main()
    {
        using var game = new ProbeGame();
        game.Run();
        Console.WriteLine("exited");
        return 0;
    }
}
