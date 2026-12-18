using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MinecraftLauncher.Forms;

/// <summary>Анимированный снегопад новогодней темы: рисуется на фоновых панелях под элементами интерфейса.</summary>
public sealed class Snowfall : IDisposable
{
    const int FrameMs = 33;
    const float EdgeMargin = 14f;
    const int MinFlakes = 80;
    const int MaxFlakes = 160;
    const float AreaPerFlake = 5200f;

    sealed class Flake
    {
        public float X, Y, Radius, Speed, Wind, Sway, SwaySpeed, Phase;
        public Color CoreColor, HaloColor;
    }

    readonly Form owner;
    readonly System.Windows.Forms.Timer timer = new() { Interval = FrameMs };
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly List<Flake> flakes = new();
    readonly List<Control> surfaces = new();
    float lastTime;
    float fieldWidth, fieldHeight;
    bool disposed;

    public Snowfall(Form owner)
    {
        this.owner = owner ?? throw new ArgumentNullException(nameof(owner));
        fieldWidth = Math.Max(1, owner.ClientSize.Width);
        fieldHeight = Math.Max(1, owner.ClientSize.Height);
        BuildFlakes();
        owner.Resize += OnOwnerResize;
        timer.Tick += OnTick;
        timer.Start();
    }

    public void Attach(Control surface)
    {
        if (surface == null || disposed || surfaces.Contains(surface)) return;
        surfaces.Add(surface);
        surface.Paint += OnSurfacePaint;
    }

    /// <summary>Сразу перерисовать видимые поверхности (например, после переключения страницы).</summary>
    public void InvalidateAll()
    {
        if (disposed) return;
        foreach (var surface in surfaces)
        {
            if (!surface.IsDisposed && surface.Width > 0 && surface.Height > 0 && IsShown(surface))
                surface.Invalidate();
        }
    }

    void BuildFlakes()
    {
        var rng = new Random(20261215);
        int count = Math.Clamp((int)(fieldWidth * fieldHeight / AreaPerFlake), MinFlakes, MaxFlakes);
        float spanX = fieldWidth + EdgeMargin * 2;
        float spanY = fieldHeight + EdgeMargin * 2;

        for (int i = 0; i < count; i++)
        {
            double layer = rng.NextDouble();
            float radius, speed, sway, tint;
            int alpha;

            if (layer < 0.56)
            {
                // Дальние мелкие снежинки: медленнее и тусклее.
                radius = 1.1f + (float)rng.NextDouble() * 1.1f;
                speed = 15f + (float)rng.NextDouble() * 19f;
                sway = 4f + (float)rng.NextDouble() * 9f;
                alpha = 95 + rng.Next(65);
                tint = 212f + (float)rng.NextDouble() * 22f;
            }
            else if (layer < 0.88)
            {
                // Средний слой.
                radius = 2.0f + (float)rng.NextDouble() * 1.2f;
                speed = 28f + (float)rng.NextDouble() * 24f;
                sway = 8f + (float)rng.NextDouble() * 13f;
                alpha = 145 + rng.Next(62);
                tint = 232f + (float)rng.NextDouble() * 16f;
            }
            else
            {
                // Ближние крупные хлопья с мягким ореолом.
                radius = 3.0f + (float)rng.NextDouble() * 1.5f;
                speed = 48f + (float)rng.NextDouble() * 30f;
                sway = 13f + (float)rng.NextDouble() * 17f;
                alpha = 185 + rng.Next(50);
                tint = 244f + (float)rng.NextDouble() * 10f;
            }

            byte r = (byte)Math.Clamp(tint, 0f, 255f);
            byte g = (byte)Math.Clamp(tint + 9f, 0f, 255f);
            flakes.Add(new Flake
            {
                X = (float)rng.NextDouble() * spanX,
                Y = (float)rng.NextDouble() * spanY,
                Radius = radius,
                Speed = speed,
                Wind = -8f + (float)rng.NextDouble() * 16f,
                Sway = sway,
                SwaySpeed = 0.55f + (float)rng.NextDouble() * 0.95f,
                Phase = (float)(rng.NextDouble() * Math.PI * 2),
                CoreColor = Color.FromArgb(alpha, r, g, 255),
                HaloColor = Color.FromArgb((int)(alpha * 0.20f), 220, 238, 255),
            });
        }
    }

    void OnOwnerResize(object sender, EventArgs e)
    {
        if (disposed) return;

        int width = Math.Max(1, owner.ClientSize.Width);
        int height = Math.Max(1, owner.ClientSize.Height);
        if (width == fieldWidth && height == fieldHeight) return;

        float oldSpanX = fieldWidth + EdgeMargin * 2;
        float oldSpanY = fieldHeight + EdgeMargin * 2;
        float newSpanX = width + EdgeMargin * 2;
        float newSpanY = height + EdgeMargin * 2;
        float kx = newSpanX / oldSpanX;
        float ky = newSpanY / oldSpanY;

        foreach (var flake in flakes)
        {
            flake.X *= kx;
            flake.Y *= ky;
        }
        fieldWidth = width;
        fieldHeight = height;
        InvalidateAll();
    }

    void OnTick(object sender, EventArgs e)
    {
        if (disposed || !owner.IsHandleCreated) return;

        float now = (float)clock.Elapsed.TotalSeconds;
        float dt = Math.Clamp(now - lastTime, 0f, 0.1f);
        lastTime = now;

        if (!owner.Visible || owner.WindowState == FormWindowState.Minimized) return;

        fieldWidth = Math.Max(1, owner.ClientSize.Width);
        fieldHeight = Math.Max(1, owner.ClientSize.Height);
        float spanX = fieldWidth + EdgeMargin * 2;
        float spanY = fieldHeight + EdgeMargin * 2;

        foreach (var flake in flakes)
        {
            flake.X = Wrap(flake.X + flake.Wind * dt, spanX);
            flake.Y = Wrap(flake.Y + flake.Speed * dt, spanY);
        }
        InvalidateAll();
    }

    void OnSurfacePaint(object sender, PaintEventArgs e)
    {
        if (sender is Control surface)
            Paint(e.Graphics, surface);
    }

    void Paint(Graphics g, Control surface)
    {
        if (disposed) return;

        int width = surface.ClientSize.Width;
        int height = surface.ClientSize.Height;
        if (width <= 0 || height <= 0) return;

        var offset = OffsetInOwner(surface);
        float spanX = fieldWidth + EdgeMargin * 2;
        float spanY = fieldHeight + EdgeMargin * 2;
        float now = (float)clock.Elapsed.TotalSeconds;

        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(Color.White);

        foreach (var flake in flakes)
        {
            float x = Wrap(flake.X + (float)Math.Sin(flake.Phase + now * flake.SwaySpeed) * flake.Sway, spanX)
                      - EdgeMargin - offset.X;
            float y = Wrap(flake.Y, spanY) - EdgeMargin - offset.Y;
            float reach = flake.Radius * 2.2f;
            if (x < -reach || x > width + reach || y < -reach || y > height + reach) continue;

            if (flake.Radius >= 2.1f)
            {
                float halo = flake.Radius * 1.9f;
                brush.Color = flake.HaloColor;
                g.FillEllipse(brush, x - halo, y - halo, halo * 2f, halo * 2f);
            }
            brush.Color = flake.CoreColor;
            float r = flake.Radius;
            g.FillEllipse(brush, x - r, y - r, r * 2f, r * 2f);
        }

        g.Restore(state);
    }

    Point OffsetInOwner(Control control)
    {
        int x = 0, y = 0;
        for (var current = control; current != null && current != owner; current = current.Parent)
        {
            x += current.Left;
            y += current.Top;
        }
        return new Point(x, y);
    }

    static bool IsShown(Control control)
    {
        for (var current = control; current != null; current = current.Parent)
            if (!current.Visible) return false;
        return true;
    }

    static float Wrap(float value, float span)
    {
        value %= span;
        return value < 0 ? value + span : value;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        timer.Stop();
        timer.Tick -= OnTick;
        timer.Dispose();
        owner.Resize -= OnOwnerResize;
        foreach (var surface in surfaces)
        {
            if (!surface.IsDisposed)
                surface.Paint -= OnSurfacePaint;
        }
        surfaces.Clear();
        flakes.Clear();
    }
}

/// <summary>Панель с двойной буферизацией для плавной перерисовки фона со снегом.</summary>
public class BufferedPanel : Panel
{
    public BufferedPanel() => DoubleBuffered = true;
}
