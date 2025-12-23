#define PATTERN1
//#define PATTERN2

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;


class Program
{
    static void Main(string[] args)
    {
#if PATTERN1
        string preDirectory = "OriginalImage";
        string postDirectory = "ProcessedImage";
#endif
#if PATTERN2
        string preDirectory = "ProcessedImage";
        string postDirectory = "PreviewImage";
#endif
        if (!Directory.Exists(preDirectory)) Directory.CreateDirectory(preDirectory);
        if (!Directory.Exists(postDirectory)) Directory.CreateDirectory(postDirectory);
        Directory.EnumerateFiles(preDirectory).ToList().ForEach(file =>
        {
            string fileName = Path.GetFileName(file);
            string outputPath = Path.Combine(postDirectory, fileName);
            ProcessImage(file, outputPath);
            Console.WriteLine($"Processed: {fileName}");
        });
    }

    /// <summary>
    /// 画像を開き、処理を行って保存するメイン関数
    /// </summary>
    static void ProcessImage(string inputPath, string savePath)
    {
        // 画像の読み込み
        using (Bitmap srcBitmap = new Bitmap(inputPath))
        {
            int width = srcBitmap.Width;
            int height = srcBitmap.Height;

            int dstMargin = 20;
            int dstWidth = srcBitmap.Width + dstMargin * 2;
            int dstHeight = srcBitmap.Height + dstMargin * 2;

            // 出力用の空のビットマップを作成
            using (Bitmap dstBitmap = new Bitmap(dstWidth, dstHeight, PixelFormat.Format32bppArgb))
            {
                BitmapData srcData = srcBitmap.LockBits(
                    new Rectangle(0, 0, width, height),
                    ImageLockMode.ReadOnly,
                    PixelFormat.Format32bppArgb); // 扱いやすい32bit(RGBA)に統一

                BitmapData dstData = dstBitmap.LockBits(
                    new Rectangle(0, 0, dstWidth, dstHeight),
                    ImageLockMode.WriteOnly,
                    PixelFormat.Format32bppArgb);

                // バイト数を計算
                int bytesPerPixel = 4; // 32bpp = 4bytes (B, G, R, A)
                int srcStride = srcData.Stride; // 横一列のバイト数
                int dstStride = dstData.Stride; // 横一列のバイト数

                unsafe
                {
                    byte* srcPtr = (byte*)srcData.Scan0;
                    byte* dstPtr = (byte*)dstData.Scan0;

                    // 全画素ループ (Y -> X)
                    for (int y = 0; y < dstHeight; y++)
                    {
                        for (int x = 0; x < dstWidth; x++)
                        {
                            int srcX = x - dstMargin;
                            int srcY = y - dstMargin;

                            // --- ここで独自の画素変換処理を呼び出す ---
                            Color newColor = CalculateNewPixel(x, y, srcX, srcY, dstWidth, dstHeight, width, height, srcStride, bytesPerPixel, srcPtr);
                            // ------------------------------------------

                            // 書き込み先のポインタ位置計算
                            byte* currentDstPtr = dstPtr + (y * dstStride) + (x * bytesPerPixel);

                            // メモリに書き込み (順序は B, G, R, A)
                            currentDstPtr[0] = newColor.B;
                            currentDstPtr[1] = newColor.G;
                            currentDstPtr[2] = newColor.R;
                            currentDstPtr[3] = newColor.A;
                        }
                    }
                }

                // ロック解除
                srcBitmap.UnlockBits(srcData);
                dstBitmap.UnlockBits(dstData);

                // 保存
                dstBitmap.Save(savePath, ImageFormat.Png);
            }
        }
    }

    static unsafe Color CalculateNewPixel(int x, int y, int srcX, int srcY, int width, int height, int srcWidth, int srcHeight, int srcStride, int bpp, byte* basePtr)
    {
        // 自分の色を取得
        Color self = GetPixelSafe(srcX, srcY, srcWidth, srcHeight, srcStride, bpp, basePtr);

#if PATTERN1
        byte maxA = 0;
        for(int dx = -20; dx <= 20; dx++)
        {
            for(int dy = -20; dy <= 20; dy++)
            {
                Color neighbor = GetPixelSafe(srcX + dx, srcY + dy, srcWidth, srcHeight, srcStride, bpp, basePtr);
                var a = (byte)((float)neighbor.A * (30f - (float)Math.Sqrt(dx * dx + dy * dy)) / 30f);
                if (a > maxA)
                {
                    maxA = a;
                }
            }
        }

        return Color.FromArgb(Math.Max(maxA, self.A), 
            (byte)((float)self.R * (float)self.A / 255f),
            (byte)((float)self.G * (float)self.A / 255f),
            (byte)((float)self.B * (float)self.A / 255f));
#endif

#if PATTERN2        
        float mainCoeff = (float)self.R / 255f;
        float subCoeff = (float)self.B / 255f;
        byte alpha = self.A;
        float alphaF = (float)alpha / 255f;
        var mainColor = Color.FromArgb(255, 255, 80, 80);
        var subColor = Color.FromArgb(255, 255, 255, 255);
        float distance = (float)self.A / 255f;
        //float outline = distance > 0.7f ? 1f : distance < 0.63f ? 0f : (distance - 0.63f) / 0.07f;
        float outline = distance > 0.4f ? 1f : distance < 0.33f ? 0f : (distance - 0.33f) / 0.07f;
        return Color.FromArgb((byte)(outline * 255f), 
            Math.Min(255, (byte)(mainCoeff * mainColor.R) + (byte)(subCoeff * subColor.R)),
            Math.Min(255, (byte)(mainCoeff * mainColor.G) + (byte)(subCoeff * subColor.G)),
            Math.Min(255, (byte)(mainCoeff * mainColor.B) + (byte)(subCoeff * subColor.B))
            );
#endif
    }

    static unsafe Color GetPixelSafe(int x, int y, int width, int height, int stride, int bpp, byte* basePtr)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return Color.FromArgb(0, 0, 0, 0);

        // ポインタ位置計算
        byte* pixelPtr = basePtr + (y * stride) + (x * bpp);

        // WindowsのBitmapは通常 BGR の順で格納されている
        byte b = pixelPtr[0];
        byte g = pixelPtr[1];
        byte r = pixelPtr[2];
        byte a = pixelPtr[3];

        return Color.FromArgb(a, r, g, b);
    }
}