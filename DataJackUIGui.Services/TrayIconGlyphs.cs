using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace DataJackUIGui.Services;

public static class TrayIconGlyphs
{
	private static readonly FontFamily IconFamily = ResolveIconFontFamily();

	private static readonly Color DefaultForeground = Color.FromArgb(255, 255, 255);

	private static FontFamily ResolveIconFontFamily()
	{
		try
		{
			using Font test = new Font("Segoe MDL2 Assets", 10f);
			if (test.Name == "Segoe MDL2 Assets")
			{
				return new FontFamily("Segoe MDL2 Assets");
			}
		}
		catch
		{
		}
		try
		{
			using Font test2 = new Font("Segoe Fluent Icons", 10f);
			if (test2.Name == "Segoe Fluent Icons")
			{
				return new FontFamily("Segoe Fluent Icons");
			}
		}
		catch
		{
		}
		return FontFamily.GenericSansSerif;
	}

	public static Bitmap CreateIcon(string glyph, int size = 20, Color? color = null)
	{
		Color fg = color ?? DefaultForeground;
		Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
		using Graphics g = Graphics.FromImage(bmp);
		g.SmoothingMode = SmoothingMode.HighQuality;
		g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		g.PixelOffsetMode = PixelOffsetMode.HighQuality;
		g.InterpolationMode = InterpolationMode.HighQualityBicubic;
		using Font font = new Font(IconFamily, (float)size * 0.825f, FontStyle.Regular, GraphicsUnit.Pixel);
		StringFormat sf = new StringFormat
		{
			Alignment = StringAlignment.Center,
			LineAlignment = StringAlignment.Center
		};
		using SolidBrush brush = new SolidBrush(fg);
		RectangleF rect = new RectangleF(0f, 0f, size, size);
		g.DrawString(glyph, font, brush, rect, sf);
		return bmp;
	}
}
