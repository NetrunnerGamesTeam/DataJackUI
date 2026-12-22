using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DataJackUIGui.Services;

public sealed class DarkAcrylicMenuRenderer : ToolStripProfessionalRenderer
{
	private struct WindowCompositionAttributeData
	{
		public int Attribute;

		public nint Data;

		public int SizeOfData;
	}

	private struct AccentPolicy
	{
		public int AccentState;

		public uint AccentFlags;

		public uint GradientColor;

		public uint AnimationId;
	}

	private sealed class DarkColorTable : ProfessionalColorTable
	{
		public override Color MenuBorder => BorderColor;

		public override Color MenuItemBorder => ItemHoverBorder;

		public override Color MenuItemSelected => ItemHoverBg;

		public override Color ToolStripDropDownBackground => BgColor;

		public override Color ImageMarginGradientBegin => BgColor;

		public override Color ImageMarginGradientMiddle => BgColor;

		public override Color ImageMarginGradientEnd => BgColor;

		public override Color SeparatorDark => SeparatorColor;

		public override Color SeparatorLight => Color.Transparent;
	}

	private static readonly Color BgColor = Color.FromArgb(244, 14, 15, 22);

	private static readonly Color ItemHoverBg = Color.FromArgb(255, 46, 50, 66);

	private static readonly Color ItemHoverBorder = Color.FromArgb(60, 6, 182, 212);

	private static readonly Color BorderColor = Color.FromArgb(220, 38, 42, 56);

	private static readonly Color SeparatorColor = Color.FromArgb(160, 32, 35, 48);

	private static readonly Color TextColor = Color.FromArgb(255, 255, 255);

	private static readonly Color DisabledTextColor = Color.FromArgb(120, 125, 140);

	private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

	private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;

	private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

	public DarkAcrylicMenuRenderer()
		: base(new DarkColorTable())
	{
		base.RoundedEdges = true;
	}

	[DllImport("user32.dll")]
	private static extern int SetWindowCompositionAttribute(nint hwnd, ref WindowCompositionAttributeData data);

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int attrValue, int attrSize);

	public static void EnableAcrylic(nint hwnd)
	{
		if (hwnd == IntPtr.Zero)
		{
			return;
		}
		try
		{
			int darkMode = 1;
			DwmSetWindowAttribute(hwnd, 20, ref darkMode, 4);
			int cornerPref = 2;
			DwmSetWindowAttribute(hwnd, 33, ref cornerPref, 4);
			int backdrop = 3;
			DwmSetWindowAttribute(hwnd, 38, ref backdrop, 4);
			AccentPolicy accent = new AccentPolicy
			{
				AccentState = 4,
				AccentFlags = 2u,
				GradientColor = 3641577238u,
				AnimationId = 0u
			};
			int accentSize = Marshal.SizeOf(accent);
			nint accentPtr = Marshal.AllocHGlobal(accentSize);
			try
			{
				Marshal.StructureToPtr(accent, accentPtr, fDeleteOld: false);
				WindowCompositionAttributeData data = new WindowCompositionAttributeData
				{
					Attribute = 19,
					Data = accentPtr,
					SizeOfData = accentSize
				};
				if (SetWindowCompositionAttribute(hwnd, ref data) == 0)
				{
					accent.AccentState = 3;
					Marshal.StructureToPtr(accent, accentPtr, fDeleteOld: false);
					SetWindowCompositionAttribute(hwnd, ref data);
				}
			}
			finally
			{
				Marshal.FreeHGlobal(accentPtr);
			}
		}
		catch
		{
		}
	}

	protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
	{
		e.Graphics.SmoothingMode = SmoothingMode.None;
		using SolidBrush brush = new SolidBrush(BgColor);
		e.Graphics.FillRectangle(brush, e.AffectedBounds);
	}

	protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
	{
		using Pen pen = new Pen(BorderColor, 1f);
		Rectangle r = new Rectangle(e.AffectedBounds.X, e.AffectedBounds.Y, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
		e.Graphics.DrawRectangle(pen, r);
	}

	protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
	{
		if (!(e.Item is ToolStripMenuItem item))
		{
			base.OnRenderMenuItemBackground(e);
			return;
		}
		Rectangle bounds = new Rectangle(6, 1, item.Width - 12, item.Height - 2);
		if (!item.Selected || !item.Enabled)
		{
			return;
		}
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using SolidBrush brush = new SolidBrush(ItemHoverBg);
		using GraphicsPath path = CreateRoundedRectangle(bounds, 4);
		e.Graphics.FillPath(brush, path);
		using Pen pen = new Pen(ItemHoverBorder, 1f);
		e.Graphics.DrawPath(pen, path);
	}

	protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
	{
		if (e.Image != null)
		{
			e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
			e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
			e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
			int y = (e.Item.Height - e.Image.Height) / 2;
			int x = 14;
			Rectangle destRect = new Rectangle(x, y, e.Image.Width, e.Image.Height);
			e.Graphics.DrawImage(e.Image, destRect);
		}
	}

	protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
	{
		e.TextColor = (e.Item.Enabled ? TextColor : DisabledTextColor);
		e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		Font font = e.TextFont ?? e.Item.Font;
		int textLeft = 46;
		int textWidth = Math.Max(0, e.Item.Width - textLeft - 14);
		Rectangle rect = new Rectangle(textLeft, -2, textWidth, e.Item.Height);
		TextFormatFlags format = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
		TextRenderer.DrawText(e.Graphics, e.Text, font, rect, e.TextColor, format);
	}

	protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
	{
		int y = e.Item.Height / 2;
		using Pen pen = new Pen(SeparatorColor, 1f);
		e.Graphics.DrawLine(pen, 14, y, e.Item.Width - 14, y);
	}

	protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
	{
	}

	private static GraphicsPath CreateRoundedRectangle(Rectangle rect, int radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		int diameter = radius * 2;
		Rectangle arc = new Rectangle(rect.Location, new Size(diameter, diameter));
		graphicsPath.AddArc(arc, 180f, 90f);
		arc.X = rect.Right - diameter;
		graphicsPath.AddArc(arc, 270f, 90f);
		arc.Y = rect.Bottom - diameter;
		graphicsPath.AddArc(arc, 0f, 90f);
		arc.X = rect.Left;
		graphicsPath.AddArc(arc, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}
}
