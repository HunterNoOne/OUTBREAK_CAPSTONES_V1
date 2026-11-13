using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

public class StandaloneIconConverter
{
    public static void ProcessItem(string srcPath, string dstPath, bool addCyanRim = true)
    {
        if (!File.Exists(srcPath))
        {
            Console.WriteLine("[Error] File not found: " + srcPath);
            return;
        }

        using (Bitmap srcBmp = (Bitmap)Image.FromFile(srcPath))
        {
            int w = srcBmp.Width;
            int h = srcBmp.Height;

            Bitmap target = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            Rectangle rect = new Rectangle(0, 0, w, h);
            BitmapData srcData = srcBmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            BitmapData dstData = target.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

            int bytes = w * h * 4;
            byte[] srcBytes = new byte[bytes];
            byte[] dstBytes = new byte[bytes];
            System.Runtime.InteropServices.Marshal.Copy(srcData.Scan0, srcBytes, 0, bytes);

            bool[] isBg = new bool[w * h];
            Queue<int> queue = new Queue<int>();

            Func<int, bool> isWhite = (idx) =>
            {
                byte b = srcBytes[idx];
                byte g = srcBytes[idx + 1];
                byte r = srcBytes[idx + 2];
                return (r > 230 && g > 230 && b > 230);
            };

            // Seed outer border
            for (int x = 0; x < w; x++)
            {
                int top = x;
                int bot = (h - 1) * w + x;
                if (isWhite(top * 4)) { isBg[top] = true; queue.Enqueue(top); }
                if (isWhite(bot * 4)) { isBg[bot] = true; queue.Enqueue(bot); }
            }
            for (int y = 0; y < h; y++)
            {
                int left = y * w;
                int right = y * w + (w - 1);
                if (isWhite(left * 4) && !isBg[left]) { isBg[left] = true; queue.Enqueue(left); }
                if (isWhite(right * 4) && !isBg[right]) { isBg[right] = true; queue.Enqueue(right); }
            }

            int[] dx = { -1, 1, 0, 0 };
            int[] dy = { 0, 0, -1, 1 };

            // BFS Flood Fill
            while (queue.Count > 0)
            {
                int curr = queue.Dequeue();
                int cx = curr % w;
                int cy = curr / w;

                for (int i = 0; i < 4; i++)
                {
                    int nx = cx + dx[i];
                    int ny = cy + dy[i];
                    if (nx >= 0 && nx < w && ny >= 0 && ny < h)
                    {
                        int nIdx = ny * w + nx;
                        if (!isBg[nIdx] && isWhite(nIdx * 4))
                        {
                            isBg[nIdx] = true;
                            queue.Enqueue(nIdx);
                        }
                    }
                }
            }

            int minX = w, maxX = 0, minY = h, maxY = 0;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    int bIdx = idx * 4;

                    if (isBg[idx])
                    {
                        dstBytes[bIdx] = 0;
                        dstBytes[bIdx + 1] = 0;
                        dstBytes[bIdx + 2] = 0;
                        dstBytes[bIdx + 3] = 0;
                    }
                    else
                    {
                        bool nearBg = false;
                        for (int i = 0; i < 4; i++)
                        {
                            int nx = x + dx[i];
                            int ny = y + dy[i];
                            if (nx >= 0 && nx < w && ny >= 0 && ny < h && isBg[ny * w + nx])
                            {
                                nearBg = true;
                                break;
                            }
                        }

                        byte b = srcBytes[bIdx];
                        byte g = srcBytes[bIdx + 1];
                        byte r = srcBytes[bIdx + 2];

                        if (nearBg)
                        {
                            float diff = Math.Max(255 - r, Math.Max(255 - g, 255 - b)) / 255f;
                            float alphaF = Math.Min(1f, diff * 3.5f);
                            byte alpha = (byte)(alphaF * 255);

                            dstBytes[bIdx] = b;
                            dstBytes[bIdx + 1] = g;
                            dstBytes[bIdx + 2] = r;
                            dstBytes[bIdx + 3] = alpha;
                        }
                        else
                        {
                            dstBytes[bIdx] = b;
                            dstBytes[bIdx + 1] = g;
                            dstBytes[bIdx + 2] = r;
                            dstBytes[bIdx + 3] = 255;
                        }

                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            System.Runtime.InteropServices.Marshal.Copy(dstBytes, 0, dstData.Scan0, bytes);
            srcBmp.UnlockBits(srcData);
            target.UnlockBits(dstData);

            int cropW = Math.Max(1, maxX - minX + 1);
            int cropH = Math.Max(1, maxY - minY + 1);

            using (Bitmap cropped = new Bitmap(cropW, cropH, PixelFormat.Format32bppArgb))
            {
                using (Graphics gCrop = Graphics.FromImage(cropped))
                {
                    gCrop.Clear(Color.Transparent);
                    gCrop.DrawImage(target, new Rectangle(0, 0, cropW, cropH), new Rectangle(minX, minY, cropW, cropH), GraphicsUnit.Pixel);
                }

                using (Bitmap final = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(final))
                    {
                        g.Clear(Color.Transparent);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                        float targetSize = 205f; // ~80% of 256
                        float scale = Math.Min(targetSize / cropW, targetSize / cropH);
                        float destW = cropW * scale;
                        float destH = cropH * scale;
                        float destX = (256f - destW) / 2f;
                        float destY = (256f - destH) / 2f;

                        // Subtle rim light
                        if (addCyanRim)
                        {
                            using (ImageAttributes ia = new ImageAttributes())
                            {
                                ColorMatrix cm = new ColorMatrix(new float[][] {
                                    new float[] { 0.2f, 0, 0, 0, 0 },
                                    new float[] { 0, 0.7f, 0, 0, 0 },
                                    new float[] { 0, 0, 1.0f, 0, 0 },
                                    new float[] { 0, 0, 0, 0.18f, 0 },
                                    new float[] { 0, 0.1f, 0.2f, 0, 1 }
                                });
                                ia.SetColorMatrix(cm);
                                for (int ox = -2; ox <= 2; ox += 2)
                                {
                                    for (int oy = -2; oy <= 2; oy += 2)
                                    {
                                        if (ox != 0 || oy != 0)
                                            g.DrawImage(cropped, new Rectangle((int)(destX + ox), (int)(destY + oy), (int)destW, (int)destH), 0, 0, cropW, cropH, GraphicsUnit.Pixel, ia);
                                    }
                                }
                            }
                        }

                        g.DrawImage(cropped, new RectangleF(destX, destY, destW, destH));
                    }

                    string dir = Path.GetDirectoryName(dstPath);
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    final.Save(dstPath, ImageFormat.Png);
                    Console.WriteLine("[Success] Created: " + dstPath);
                }
            }
            target.Dispose();
        }
    }

    public static void Generate3DGlove(string dstPath)
    {
        int W = 512, H = 512;
        using (Bitmap bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                g.TranslateTransform(256, 270);
                g.RotateTransform(-15f);

                Color cDeep = Color.FromArgb(12, 45, 88);
                Color cDark = Color.FromArgb(20, 80, 142);
                Color cBase = Color.FromArgb(36, 136, 220);
                Color cLight = Color.FromArgb(112, 202, 255);
                Color cSpec = Color.FromArgb(230, 248, 255);
                Color cRim = Color.FromArgb(160, 160, 245, 255);

                // Continuous hand contour points
                PointF[] pts = new PointF[] {
                    // Wrist bottom
                    new PointF(-42, 115),
                    // Thenar curve
                    new PointF(-68, 55),
                    new PointF(-82, 18),
                    // Thumb
                    new PointF(-102, -15),
                    new PointF(-112, -55),
                    new PointF(-106, -75), // Thumb tip outer
                    new PointF(-90, -82),  // Thumb tip apex
                    new PointF(-74, -72),  // Thumb tip inner
                    new PointF(-60, -32),
                    new PointF(-48, -18),  // Thumb-index web
                    // Index finger
                    new PointF(-56, -60),
                    new PointF(-54, -115),
                    new PointF(-44, -145), // Index tip outer
                    new PointF(-32, -148), // Index tip apex
                    new PointF(-20, -140), // Index tip inner
                    new PointF(-18, -100),
                    new PointF(-14, -62),  // Index-middle web
                    // Middle finger
                    new PointF(-14, -110),
                    new PointF(-10, -155),
                    new PointF(2, -172),   // Middle tip apex
                    new PointF(16, -165),
                    new PointF(18, -115),
                    new PointF(20, -60),   // Middle-ring web
                    // Ring finger
                    new PointF(22, -105),
                    new PointF(28, -142),
                    new PointF(40, -152),  // Ring tip apex
                    new PointF(52, -142),
                    new PointF(50, -100),
                    new PointF(46, -50),   // Ring-pinky web
                    // Pinky finger
                    new PointF(52, -80),
                    new PointF(62, -115),
                    new PointF(74, -122),  // Pinky tip apex
                    new PointF(84, -112),
                    new PointF(80, -75),
                    new PointF(72, -35),   // Pinky base
                    // Outer palm
                    new PointF(70, 15),
                    new PointF(62, 65),
                    new PointF(42, 115)    // Wrist right
                };

                using (GraphicsPath handPath = new GraphicsPath())
                {
                    handPath.AddClosedCurve(pts, 0.32f);

                    // 1. Base 3D Shading Fill
                    using (LinearGradientBrush lgb = new LinearGradientBrush(
                        new PointF(-120, -170), new PointF(90, 120), cLight, cDeep))
                    {
                        ColorBlend cb = new ColorBlend(4);
                        cb.Colors = new Color[] { cLight, cBase, cDark, cDeep };
                        cb.Positions = new float[] { 0f, 0.35f, 0.72f, 1f };
                        lgb.InterpolationColors = cb;
                        g.FillPath(lgb, handPath);
                    }

                    // 2. Volumetric Palm Core
                    using (GraphicsPath palmCore = new GraphicsPath())
                    {
                        palmCore.AddEllipse(-45, -20, 85, 90);
                        using (PathGradientBrush pgb = new PathGradientBrush(palmCore))
                        {
                            pgb.CenterColor = Color.FromArgb(170, cLight);
                            pgb.SurroundColors = new Color[] { Color.FromArgb(0, cBase) };
                            pgb.CenterPoint = new PointF(-10, 15);
                            g.FillPath(pgb, palmCore);
                        }
                    }

                    // 3. Finger Cylindrical Highlights & Depth Creases
                    PointF[][] fingerHighlights = new PointF[][] {
                        new PointF[] { new PointF(-95, -72), new PointF(-72, -22) }, // Thumb
                        new PointF[] { new PointF(-34, -140), new PointF(-32, -45) }, // Index
                        new PointF[] { new PointF(2, -162), new PointF(2, -40) },     // Middle
                        new PointF[] { new PointF(38, -142), new PointF(34, -35) },   // Ring
                        new PointF[] { new PointF(72, -112), new PointF(64, -30) }    // Pinky
                    };

                    using (Pen hlPen = new Pen(Color.FromArgb(160, cSpec), 5.5f))
                    {
                        hlPen.StartCap = LineCap.Round;
                        hlPen.EndCap = LineCap.Round;
                        foreach (var line in fingerHighlights)
                        {
                            g.DrawLine(hlPen, line[0], line[1]);
                        }
                    }

                    // 4. Fingertip Specular Dots
                    PointF[] tipSpecs = new PointF[] {
                        new PointF(-92, -75),
                        new PointF(-33, -142),
                        new PointF(2, -165),
                        new PointF(39, -144),
                        new PointF(73, -115)
                    };
                    using (Brush specBrush = new SolidBrush(Color.FromArgb(235, cSpec)))
                    {
                        foreach (var pt in tipSpecs)
                        {
                            g.FillEllipse(specBrush, pt.X - 5, pt.Y - 5, 10, 8);
                        }
                    }

                    // 5. Interdigital Shadow Creases
                    using (Pen creasePen = new Pen(Color.FromArgb(110, 10, 38, 70), 3.2f))
                    {
                        creasePen.StartCap = LineCap.Round;
                        creasePen.EndCap = LineCap.Round;
                        g.DrawLine(creasePen, -48, -18, -42, 5);   // Thumb web
                        g.DrawLine(creasePen, -14, -62, -16, -20);  // Index-middle
                        g.DrawLine(creasePen, 20, -60, 18, -15);   // Middle-ring
                        g.DrawLine(creasePen, 46, -50, 42, -10);   // Ring-pinky
                    }

                    // 6. Natural Knuckle and Palm Folds
                    using (Pen foldPen = new Pen(Color.FromArgb(85, 12, 42, 78), 2.2f))
                    {
                        foldPen.StartCap = LineCap.Round;
                        foldPen.EndCap = LineCap.Round;
                        // Knuckle arcs
                        g.DrawArc(foldPen, -45, -75, 24, 8, 20, 140);
                        g.DrawArc(foldPen, -10, -85, 24, 8, 20, 140);
                        g.DrawArc(foldPen, 24, -80, 22, 8, 20, 140);
                        g.DrawArc(foldPen, 58, -65, 20, 8, 20, 140);
                        // Palm life lines
                        g.DrawArc(foldPen, -48, -5, 65, 60, 20, 105);
                        g.DrawArc(foldPen, -30, 25, 55, 45, 30, 95);
                    }

                    // 7. Rolled Cuff at Wrist
                    using (GraphicsPath cuff = new GraphicsPath())
                    {
                        cuff.AddEllipse(-50, 100, 100, 32);
                        using (LinearGradientBrush cuffLgb = new LinearGradientBrush(
                            new PointF(-50, 115), new PointF(50, 115), cDeep, cLight))
                        {
                            ColorBlend cb = new ColorBlend(3);
                            cb.Colors = new Color[] { cDeep, cLight, cDark };
                            cb.Positions = new float[] { 0f, 0.45f, 1f };
                            cuffLgb.InterpolationColors = cb;
                            g.FillPath(cuffLgb, cuff);
                        }

                        using (Pen bead = new Pen(Color.FromArgb(240, cSpec), 4.5f))
                        {
                            g.DrawArc(bead, -50, 103, 100, 28, 0, 180);
                        }
                    }

                    // 8. Subtle Cyan Rim Light outlining entire silhouette
                    using (Pen rimPen = new Pen(cRim, 4.0f))
                    {
                        rimPen.LineJoin = LineJoin.Round;
                        g.DrawPath(rimPen, handPath);
                    }
                }
            }

            // Crop to contents & scale to 256x256 ~80%
            int minX = W, maxX = 0, minY = H, maxY = 0;
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    if (bmp.GetPixel(x, y).A > 15)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            int cw = Math.Max(1, maxX - minX + 1);
            int ch = Math.Max(1, maxY - minY + 1);

            using (Bitmap cropped = new Bitmap(cw, ch, PixelFormat.Format32bppArgb))
            {
                using (Graphics gc = Graphics.FromImage(cropped))
                {
                    gc.Clear(Color.Transparent);
                    gc.DrawImage(bmp, new Rectangle(0, 0, cw, ch), new Rectangle(minX, minY, cw, ch), GraphicsUnit.Pixel);
                }

                using (Bitmap final = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
                {
                    using (Graphics gf = Graphics.FromImage(final))
                    {
                        gf.Clear(Color.Transparent);
                        gf.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        gf.SmoothingMode = SmoothingMode.HighQuality;
                        gf.PixelOffsetMode = PixelOffsetMode.HighQuality;

                        float targetSize = 205f;
                        float scale = Math.Min(targetSize / cw, targetSize / ch);
                        float dw = cw * scale;
                        float dh = ch * scale;
                        float dx = (256f - dw) / 2f;
                        float dy = (256f - dh) / 2f;

                        gf.DrawImage(cropped, new RectangleF(dx, dy, dw, dh));
                    }

                    string dir = Path.GetDirectoryName(dstPath);
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    final.Save(dstPath, ImageFormat.Png);
                    Console.WriteLine("[Success] Created Realistic 3D Glove Icon: " + dstPath);
                }
            }
        }
    }
}
