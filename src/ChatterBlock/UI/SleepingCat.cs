using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    internal sealed class SleepingCat : Control
    {
        private readonly Timer timer;
        private sealed class Animation
        {
            internal readonly List<Bitmap> Frames = new List<Bitmap>();
            internal readonly List<int> Delays = new List<int>();
        }

        private readonly Animation sleeping, active;
        private List<Bitmap> frames => IsActive ? active.Frames : sleeping.Frames;
        private List<int> delays => IsActive ? active.Delays : sleeping.Delays;
        internal bool IsActive { get; private set; }

        private int frame;
        internal SleepingCat(System.ComponentModel.IContainer owner)
        {
            Size = new Size(86, 48);
            TabStop = false;
            AccessibleName = "Sleeping pixel cat";
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            sleeping = LoadAnimation("SleepingCat.gif");
            active = LoadAnimation("ActiveCat.gif");
            timer = new Timer(owner)
            {
                Interval = delays[0]
            };
            timer.Tick += (s, e) => AdvanceFrame();
            VisibleChanged += (s, e) => UpdatePlayback();
            timer.Start();
        }

        private static bool IsBlue(byte red, byte green, byte blue)
        {
            return blue > 50 && blue > red * 1.5 && blue > green * 1.5;
        }

        internal void SetActive(bool enabled)
        {
            if (IsActive == enabled)
                return;
            IsActive = enabled;
            frame = 0;
            timer.Interval = delays[0];
            AccessibleName = enabled ? "Pixel cat swatting a fly" : "Sleeping pixel cat";
            Invalidate();
        }

        private static Animation LoadAnimation(string resource)
        {
            var animation = new Animation();
            using (var stream = typeof(SleepingCat).Assembly.GetManifestResourceStream("ChatterBlock.Assets." + resource))
            using (var source = Image.FromStream(stream))
            {
                byte[] timing = source.GetPropertyItem(0x5100).Value;
                int count = source.GetFrameCount(FrameDimension.Time);
                var fullFrames = new List<Bitmap>();
                Rectangle bounds = Rectangle.Empty;
                try
                {
                    for (int i = 0; i < count; i++)
                    {
                        source.SelectActiveFrame(FrameDimension.Time, i);
                        var bitmap = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
                        using (var graphics = Graphics.FromImage(bitmap))
                            graphics.DrawImageUnscaled(source, 0, 0);
                        fullFrames.Add(bitmap);
                        var data = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                        try
                        {
                            byte[] pixels = new byte[data.Stride * data.Height];
                            Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
                            for (int y = 0; y < bitmap.Height; y++)
                                for (int x = 0; x < bitmap.Width; x++)
                                {
                                    int p = y * data.Stride + x * 4;
                                    if (IsBlue(pixels[p + 2], pixels[p + 1], pixels[p]))
                                        pixels[p + 3] = 0;
                                    else if (pixels[p + 3] != 0)
                                    {
                                        var pixel = new Rectangle(x, y, 1, 1);
                                        bounds = bounds.IsEmpty ? pixel : Rectangle.Union(bounds, pixel);
                                    }
                                }

                            Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
                        }
                        finally
                        {
                            bitmap.UnlockBits(data);
                        }

                        animation.Delays.Add(Math.Max(20, BitConverter.ToInt32(timing, i * 4) * 10));
                    }

                    // Keep a shared crop across frames so the cat and fly do not jump during playback.
                    // The active canvas includes the fly, so its cat occupies only about 36 pixels of width.
                    bool breathing = resource == "SleepingCat.gif";
                    double scale = Math.Min((breathing ? 36.0 : 80.0) / bounds.Width, (breathing ? 24.0 : 44.0) / bounds.Height);
                    var size = new Size(Math.Max(1, (int)Math.Round(bounds.Width * scale)), Math.Max(1, (int)Math.Round(bounds.Height * scale)));
                    foreach (var bitmap in fullFrames)
                    {
                        var sprite = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);
                        using (var graphics = Graphics.FromImage(sprite))
                        {
                            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                            graphics.PixelOffsetMode = PixelOffsetMode.Half;
                            graphics.DrawImage(bitmap, new Rectangle(Point.Empty, size), bounds, GraphicsUnit.Pixel);
                        }

                        animation.Frames.Add(sprite);
                    }
                }
                finally
                {
                    foreach (var bitmap in fullFrames)
                        bitmap.Dispose();
                }
            }

            return animation;
        }

        internal void AdvanceFrame()
        {
            if (!Visible || FindForm()?.WindowState == FormWindowState.Minimized)
                return;
            frame = (frame + 1) % frames.Count;
            timer.Interval = delays[frame];
            Invalidate();
        }

        private void UpdatePlayback()
        {
            if (timer == null)
                return;
            timer.Enabled = Visible;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var sprite = frames[frame];
            e.Graphics.DrawImageUnscaled(sprite, Math.Max(0, (Width - sprite.Width) / 2), Math.Max(0, Height - sprite.Height - 3));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer?.Dispose();
                foreach (var bitmap in sleeping.Frames)
                    bitmap.Dispose();
                foreach (var bitmap in active.Frames)
                    bitmap.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
