using Microsoft.Ink;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace gInkPlus
{
	public partial class FormDisplay : Form
	{
		public Root Root;
		IntPtr Canvus;
		IntPtr canvusDc;
		IntPtr OneStrokeCanvus;
		IntPtr onestrokeDc;
		// IntPtr BlankCanvus;
		IntPtr blankcanvusDc;
		Graphics gCanvus;
		public Graphics gOneStrokeCanvus;

        // Added by mwtoolz by Gemini
        // Add these public/internal tracking variables in FormDisplay.cs
        // Use properties instead of public fields to avoid marshal-by-ref warnings

        // == For Line and Dotted Line tool
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsDrawingLine { get; set; } = false;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Point LineStartPoint { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Point CurrentMousePoint { get; set; }
        private Rectangle oldLineBox;
		public bool oldBoxValid = false;

        // === For Rect tool        
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsDrawingRectangle { get; set; } = false;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Point RectStartPoint { get; set; }
		private Rectangle oldRectBox;
        public bool oldRectBoxValid = false;

        // === For RectFilled tool
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsDrawingRectFilled { get; set; } = false;

        // == For Oval tool
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsDrawingOval { get; set; } = false;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Point OvalStartPoint { get; set; }
        private Rectangle oldOvalBox;
        public bool oldOvalBoxValid = false;
        // == For OvalFilled tool
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsDrawingOvalFilled { get; set; } = false;
        public bool IsDrawingGeometricShape => IsDrawingLine || IsDrawingRectangle || IsDrawingRectFilled
			|| IsDrawingOval || IsDrawingOvalFilled;
        
		
		// ===

        //Bitmap ScreenBitmap;
        IntPtr hScreenBitmap;
		IntPtr memscreenDc;

		Bitmap gpButtonsImage;
		Bitmap gpPenWidthImage;
		SolidBrush TransparentBrush;
		SolidBrush SemiTransparentBrush;

		byte[] screenbits;
		byte[] lastscreenbits;

		// http://www.csharp411.com/hide-form-from-alttab/
		protected override CreateParams CreateParams
		{
			get
			{
				CreateParams cp = base.CreateParams;
				// turn on WS_EX_TOOLWINDOW style bit
				cp.ExStyle |= 0x80;
				return cp;
			}
		}

		public FormDisplay(Root root)
		{
			Root = root;
			InitializeComponent();

			this.Left = SystemInformation.VirtualScreen.Left;
			this.Top = SystemInformation.VirtualScreen.Top;	
			this.Width = SystemInformation.VirtualScreen.Width;
			this.Height = SystemInformation.VirtualScreen.Height - 2;

			Bitmap InitCanvus = new Bitmap(this.Width, this.Height);
			Canvus = InitCanvus.GetHbitmap(Color.FromArgb(0));
			OneStrokeCanvus = InitCanvus.GetHbitmap(Color.FromArgb(0));
            //BlankCanvus = InitCanvus.GetHbitmap(Color.FromArgb(0));

			IntPtr screenDc = GetDC(IntPtr.Zero);
			canvusDc = CreateCompatibleDC(screenDc);
			SelectObject(canvusDc, Canvus);
			onestrokeDc = CreateCompatibleDC(screenDc);
			SelectObject(onestrokeDc, OneStrokeCanvus);
			//blankcanvusDc = CreateCompatibleDC(screenDc);
			//SelectObject(blankcanvusDc, BlankCanvus);
			gCanvus = Graphics.FromHdc(canvusDc);
			gCanvus.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
			gOneStrokeCanvus = Graphics.FromHdc(onestrokeDc);
			gOneStrokeCanvus.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
			if (Root.AutoScroll)
			{
				hScreenBitmap = InitCanvus.GetHbitmap(Color.FromArgb(0));
				memscreenDc = CreateCompatibleDC(screenDc);
				SelectObject(memscreenDc, hScreenBitmap);
				screenbits = new byte[50000000];
				lastscreenbits = new byte[50000000];
			}
			ReleaseDC(IntPtr.Zero, screenDc);
			InitCanvus.Dispose();

			//this.DoubleBuffered = true;

			int gpheight = (int)(Screen.PrimaryScreen.Bounds.Height * Root.ToolbarHeight);
			gpButtonsImage = new Bitmap(2400, gpheight);
			gpPenWidthImage = new Bitmap(200, gpheight);
			TransparentBrush = new SolidBrush(Color.Transparent);
			SemiTransparentBrush = new SolidBrush(Color.FromArgb(120, 255, 255, 255));

			ToTopMostThrough();
		}

		public void ToTopMostThrough()
		{
			UInt32 dwExStyle = GetWindowLong(this.Handle, -20);
			SetWindowLong(this.Handle, -20, dwExStyle | 0x00080000);
			SetWindowPos(this.Handle, (IntPtr)0, 0, 0, 0, 0, 0x0002 | 0x0001 | 0x0004 | 0x0010 | 0x0020);
			//SetLayeredWindowAttributes(this.Handle, 0x00FFFFFF, 1, 0x2);
			SetWindowLong(this.Handle, -20, dwExStyle | 0x00080000 | 0x00000020);
			SetWindowPos(this.Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x0002 | 0x0001 | 0x0010 | 0x0020);
		}

		public void ClearCanvus()
		{
            // new code
            // gCanvus.Clear(Color.FromArgb(0, 0, 0, 0));
            // old code
            gCanvus.Clear(Color.Transparent);

        }
		public void ClearCanvus(Graphics g)
		{
			// new code
			// g.Clear(Color.FromArgb(0, 0, 0, 0));
            // old code
            g.Clear(Color.Transparent);
        }

		public void DrawSnapping(Rectangle rect)
		{
			gCanvus.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;
			if (rect.Width > 0 && rect.Height > 0)
			{
				gCanvus.FillRectangle(SemiTransparentBrush, new Rectangle(0, 0, rect.Left, this.Height));
				gCanvus.FillRectangle(SemiTransparentBrush, new Rectangle(rect.Right, 0, this.Width - rect.Right, this.Height));
				gCanvus.FillRectangle(SemiTransparentBrush, new Rectangle(rect.Left, 0, rect.Width, rect.Top));
				gCanvus.FillRectangle(SemiTransparentBrush, new Rectangle(rect.Left, rect.Bottom, rect.Width, this.Height - rect.Bottom));
				Pen pen = new Pen(Color.FromArgb(200, 80, 80, 80));
				pen.Width = 3;
				gCanvus.DrawRectangle(pen, rect);
			}
			else
			{
				gCanvus.FillRectangle(SemiTransparentBrush, new Rectangle(0, 0, this.Width, this.Height));
			}
			gCanvus.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
		}

		public void DrawButtons(bool redrawbuttons, bool exiting = false)
		{
			if (Root.AlwaysHideToolbar)
				return;

			int top, height, left, width;
			int fullwidth;
			int gpbl;
			int drawwidth;

			top = Root.FormCollection.gpButtons.Top;
			height = Root.FormCollection.gpButtons.Height;
			left = Root.FormCollection.gpButtons.Left;
			width = Root.FormCollection.gpButtons.Width;
			fullwidth = Root.FormCollection.gpButtonsWidth;
			drawwidth = width;
			gpbl = Root.FormCollection.gpButtonsLeft;
			if (left + width > gpbl + fullwidth)
				drawwidth = gpbl + fullwidth - left;

			if (redrawbuttons)
				Root.FormCollection.gpButtons.DrawToBitmap(gpButtonsImage, new Rectangle(0, 0, width, height));

			if (exiting)
			{
				int clearleft = Math.Max(left - 120, gpbl);
				//gCanvus.FillRectangle(TransparentBrush, clearleft, top, fullwidth * 2, height);
				gCanvus.FillRectangle(TransparentBrush, clearleft, top, drawwidth, height);
			}
			gCanvus.DrawImage(gpButtonsImage, left, top, new Rectangle(0, 0, drawwidth, height), GraphicsUnit.Pixel);

			if (Root.gpPenWidthVisible)
			{
				top = Root.FormCollection.gpPenWidth.Top;
				height = Root.FormCollection.gpPenWidth.Height;
				left = Root.FormCollection.gpPenWidth.Left;
				width = Root.FormCollection.gpPenWidth.Width;
				if (redrawbuttons)
					Root.FormCollection.gpPenWidth.DrawToBitmap(gpPenWidthImage, new Rectangle(0, 0, width, height));

				gCanvus.DrawImage(gpPenWidthImage, left, top);
			}
		}
		public void DrawButtons(Graphics g, bool redrawbuttons, bool exiting = false)
		{
			int top, height, left, width;
			int fullwidth;
			int gpbl;
			int drawwidth;

			top = Root.FormCollection.gpButtons.Top;
			height = Root.FormCollection.gpButtons.Height;
			left = Root.FormCollection.gpButtons.Left;
			width = Root.FormCollection.gpButtons.Width;
			fullwidth = Root.FormCollection.gpButtonsWidth;
			drawwidth = width;
			gpbl = Root.FormCollection.gpButtonsLeft;
			if (left + width > gpbl + fullwidth)
				drawwidth = gpbl + fullwidth - left;

			if (redrawbuttons)
				Root.FormCollection.gpButtons.DrawToBitmap(gpButtonsImage, new Rectangle(0, 0, width, height));

			if (exiting)
			{
				int clearleft = Math.Max(left - 120, gpbl);
				//g.FillRectangle(TransparentBrush, clearleft, top, width + 80, height);
				g.FillRectangle(TransparentBrush, clearleft, top, drawwidth, height);
			}
			g.DrawImage(gpButtonsImage, left, top);

			if (Root.gpPenWidthVisible)
			{
				top = Root.FormCollection.gpPenWidth.Top;
				height = Root.FormCollection.gpPenWidth.Height;
				left = Root.FormCollection.gpPenWidth.Left;
				width = Root.FormCollection.gpPenWidth.Width;
				if (redrawbuttons)
					Root.FormCollection.gpPenWidth.DrawToBitmap(gpPenWidthImage, new Rectangle(0, 0, width, height));

				g.DrawImage(gpPenWidthImage, left, top);
			}
		}

        // Added by mwtoolz- Shape tools; For filled polygons
		// ===
        public void DrawStrokes()
        {
            Debug.WriteLine($"DrawStrokes: Ink.Strokes.Count = {Root.FormCollection.IC.Ink.Strokes.Count}");
            if (!Root.InkVisible) return;
            DrawStrokes(gCanvus);
        }

        public void DrawStrokes(Graphics g)
        {
            if (!Root.InkVisible) return;

            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            // Removes white outlines on the filled polygons
            g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;

            // Loop through every stroke in the ink collection
            foreach (Stroke stroke in Root.FormCollection.IC.Ink.Strokes)
            {
                // debug
				Debug.WriteLine($"Rendering stroke: Packets={stroke.PacketCount}");

                if (stroke.PacketCount < 2)
                {
                    Debug.WriteLine($"Skipping invalid or insufficient stroke: Packets={stroke.PacketCount}");
                    continue;
                }

            
                if (!HasStrokeMovement(stroke))             
                {
                    Debug.WriteLine($"DrawStrokes: Skipping zero-movement stroke. Packets={stroke.PacketCount}");
                    continue;
                }

                // Check if this stroke was marked as a filled shape
                if (stroke.ExtendedProperties.DoesPropertyExist(Root.FilledShapeGuid))
                {

                    // 1. Get the 5 points making up the rectangle/polygon
                    Point[] inkPoints = stroke.GetPoints();
                    Point[] screenPoints = (Point[])inkPoints.Clone();

                    // 2. Convert from Ink Space coordinates back to Pixel/Screen space
                    Root.FormCollection.IC.Renderer.InkSpaceToPixel(g, ref screenPoints);

                    // 3. Get the color from the stroke's pen attributes
                    Color fillColor = Color.FromArgb(255 - stroke.DrawingAttributes.Transparency, stroke.DrawingAttributes.Color.R,
						stroke.DrawingAttributes.Color.G, stroke.DrawingAttributes.Color.B);

                    // 4. Fill the shape using GDI+
                    using (SolidBrush brush = new SolidBrush(fillColor))
                    {
                        g.FillPolygon(brush, screenPoints);
                    }
                }				

                // Arrow line
                else if (stroke.ExtendedProperties.DoesPropertyExist(Root.ArrowLineGuid))
                {
                    Point[] inkPoints = stroke.GetPoints();

                    if (inkPoints.Length >= 2)
                    {
						// do not render zero-length arrow lines
                        if (inkPoints[0] == inkPoints[1])
                            continue;

                        Point[] screenPoints = (Point[])inkPoints.Clone();

                        Root.FormCollection.IC.Renderer.InkSpaceToPixel(
                            g, ref screenPoints);

                        Color lineColor = Color.FromArgb(
                            255 - stroke.DrawingAttributes.Transparency,
                            stroke.DrawingAttributes.Color.R,
                            stroke.DrawingAttributes.Color.G,
                            stroke.DrawingAttributes.Color.B);

                        float width = Math.Max(
                            stroke.DrawingAttributes.Width / 30f, 1f);

                        using (Pen pen = new Pen(lineColor, width))
                        {
                            pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                            pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;

                            System.Diagnostics.Debug.WriteLine(
								$"Arrow stroke: Packets={stroke.PacketCount}, " +
								$"Points={inkPoints.Length}, " +
								$"Start={screenPoints[0]}, End={screenPoints[1]}");

                            DrawArrow(g, screenPoints[0], screenPoints[1], pen);
                        }

                    }
                }

                // Dotted line
                else if (stroke.ExtendedProperties.DoesPropertyExist(Root.DottedLineGuid))
                {
                    Point[] inkPoints = stroke.GetPoints();

                    if (inkPoints.Length >= 2)
                    {
                        Point[] screenPoints = (Point[])inkPoints.Clone();

                        Root.FormCollection.IC.Renderer.InkSpaceToPixel(g, ref screenPoints);

                        Point start = screenPoints[0];
                        Point end = screenPoints[1];

                        // Calculate line length in screen pixels
                        double dx = end.X - start.X;
                        double dy = end.Y - start.Y;
                        double length = Math.Sqrt(dx * dx + dy * dy);

                        if (length >= 1)
                        {
                            Color lineColor = Color.FromArgb(
                                255 - stroke.DrawingAttributes.Transparency,
                                stroke.DrawingAttributes.Color.R,
                                stroke.DrawingAttributes.Color.G,
                                stroke.DrawingAttributes.Color.B);

                            float width = Math.Max(stroke.DrawingAttributes.Width / 30f, 1f);

                            // Calculate dot and gap spacing
                            double dotLength = Math.Max(width, 2f);
                            double gapLength = Math.Max(width * 3, 3f);
                            double interval = dotLength + gapLength;

                            using (Pen pen = new Pen(lineColor, width))
                            {
                                pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                                pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;

                                // Draw individual dots along the line
                                for (double distance = 0; distance < length; distance += interval)
                                {
                                    double segmentEnd = Math.Min(distance + dotLength, length);

                                    float x1 = (float)(start.X + dx * distance / length);
                                    float y1 = (float)(start.Y + dy * distance / length);

                                    float x2 = (float)(start.X + dx * segmentEnd / length);
                                    float y2 = (float)(start.Y + dy * segmentEnd / length);

                                    g.DrawLine(pen, x1, y1, x2, y2);
                                }
                            }
                        }
                    }
                }
                else
                {
					// Draw normal freehand strokes or outlines using the standard Microsoft.Ink renderer
                    System.Diagnostics.Debug.WriteLine("Rendering normal Ink stroke");
                    Root.FormCollection.IC.Renderer.Draw(g, stroke);
                }
            }

            // Draw text objects
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            foreach (TextObject textObject in Root.TextObjects)
            {
                if (string.IsNullOrEmpty(textObject.Text))
                    continue;

                // Convert screen coordinates to FormDisplay client coordinates
                Point location = PointToClient(textObject.Location);

                // Apply text transparency
                int alpha = Math.Max(0, Math.Min(255, 255 - textObject.Transparency));

                Color textColor = Color.FromArgb(
                    alpha,
                    textObject.Color.R,
                    textObject.Color.G,
                    textObject.Color.B);

                using (SolidBrush brush = new SolidBrush(textColor))
                {
                    using (StringFormat format = new StringFormat())
                    {
                        format.FormatFlags = StringFormatFlags.LineLimit;

                        // new code
                        // Measure the actual text dimensions
                        SizeF textSize = g.MeasureString(textObject.Text, textObject.Font, 700, format);

                        // Draw using the measured dimensions
                        g.DrawString(textObject.Text, textObject.Font,brush,new RectangleF(location.X,location.Y, textSize.Width,textSize.Height),format);

                    }
                }
            }


        }

        // Old code
        /*
        public void DrawStrokes()
		{
			if (Root.InkVisible)
				Root.FormCollection.IC.Renderer.Draw(gCanvus, Root.FormCollection.IC.Ink.Strokes);
		}
		public void DrawStrokes(Graphics g)
		{
			if (Root.InkVisible)
				Root.FormCollection.IC.Renderer.Draw(g, Root.FormCollection.IC.Ink.Strokes);
		}
		*/

        // Added by mwtoolz; To prevent unwanted strokes for shape tools
        public bool HasStrokeMovement(Stroke stroke)
        {
            System.Diagnostics.Debug.WriteLine("Running HasStrokeMovement check");
            try
            {
                Point[] points = stroke.GetPoints();

                if (points == null || points.Length < 2)
                    return false;

                Point firstPoint = points[0];

                foreach (Point point in points)
                {
                    if (point != firstPoint)
                        return true;
                }

                return false;
            }
            catch (System.Runtime.InteropServices.COMException ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"HasStrokeMovement COMException: {ex.Message}");

                return false;
            }
            catch (InvalidOperationException ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"HasStrokeMovement InvalidOperationException: {ex.Message}");

                return false;
            }
        }

        // Added by mwtoolz- Text tool helper
        public TextObject GetTextObjectAt(Point screenLocation)
        {
            // Convert screen coordinates to FormDisplay client coordinates
            Point clickLocation = PointToClient(screenLocation);

            using (Graphics measureGraphics = Graphics.FromHwnd(IntPtr.Zero))
            {
                // Check in reverse order so the topmost text is selected first
                for (int i = Root.TextObjects.Count - 1; i >= 0; i--)
                {
                    TextObject textObject = Root.TextObjects[i];

                    if (string.IsNullOrEmpty(textObject.Text))
                        continue;

                    Point textLocation = PointToClient(textObject.Location);

                    SizeF textSize = measureGraphics.MeasureString(
                        textObject.Text,
                        textObject.Font);

                    // Add a little padding around the text
                    RectangleF textBounds = new RectangleF(
                        textLocation.X - 3,
                        textLocation.Y - 3,
                        textSize.Width + 6,
                        textSize.Height + 6);

                    if (textBounds.Contains(clickLocation))
                        return textObject;
                }
            }

            return null;
        }

        public void MoveStrokes(int dy)
		{
			Point pt1 = new Point(0, 0);
			Point pt2 = new Point(0, 100);
			Root.FormCollection.IC.Renderer.PixelToInkSpace(gCanvus, ref pt1);
			Root.FormCollection.IC.Renderer.PixelToInkSpace(gCanvus, ref pt2);
			float unitperpixel = (pt2.Y - pt1.Y) / 100.0f;
			float shouldmove = dy * unitperpixel;
			foreach (Stroke stroke in Root.FormCollection.IC.Ink.Strokes)
				if (!stroke.Deleted)
					stroke.Move(0, shouldmove);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			UpdateFormDisplay(true);
		}


		public uint N1(int i, int j)
		{
			//return BitConverter.ToUInt32(screenbits, (this.Width * j + i) * 4);
			Nlastp1 = (this.Width * j + i) * 4 + 1;
			return screenbits[Nlastp1];
		}
		public uint N2(int i, int j)
		{
			//return BitConverter.ToUInt32(screenbits, (this.Width * j + i) * 4);
			Nlastp2 = (this.Width * j + i) * 4 + 1;
			return screenbits[Nlastp2];
		}
		public uint L(int i, int j)
		{
			//return BitConverter.ToUInt32(lastscreenbits, (this.Width * j + i) * 4);
			Llastp = (this.Width * j + i) * 4 + 1;
			return lastscreenbits[Llastp];
		}
		int Nlastp1, Nlastp2, Llastp;
		public uint Nnext1()
		{
			Nlastp1 += 40;
			return screenbits[Nlastp1];
		}
		public uint Nnext2()
		{
			Nlastp2 += 40;
			return screenbits[Nlastp2];
		}
		public uint Lnext()
		{
			Llastp += 40;
			return lastscreenbits[Llastp];
		}

		public void SnapShot(Rectangle rect)
		{
			string snapbasepath = Root.SnapshotBasePath;
			snapbasepath = Environment.ExpandEnvironmentVariables(snapbasepath);
			if (Root.SnapshotBasePath == "%USERPROFILE%/Pictures/gInkPlus/")
				if (!System.IO.Directory.Exists(snapbasepath))
					System.IO.Directory.CreateDirectory(snapbasepath);

			if (System.IO.Directory.Exists(snapbasepath))
			{
				IntPtr screenDc = GetDC(IntPtr.Zero);

				const int VERTRES = 10;
				const int DESKTOPVERTRES = 117;
				int LogicalScreenHeight = GetDeviceCaps(screenDc, VERTRES);
				int PhysicalScreenHeight = GetDeviceCaps(screenDc, DESKTOPVERTRES);
				float ScreenScalingFactor = (float)PhysicalScreenHeight / (float)LogicalScreenHeight;

				rect.X = (int)(rect.X * ScreenScalingFactor);
				rect.Y = (int)(rect.Y * ScreenScalingFactor);
				rect.Width = (int)(rect.Width * ScreenScalingFactor);
				rect.Height = (int)(rect.Height * ScreenScalingFactor);


				Bitmap tempbmp = new Bitmap(rect.Width, rect.Height);
				Graphics g = Graphics.FromImage(tempbmp);
				g.Clear(Color.Red);

				IntPtr hDest = CreateCompatibleDC(screenDc);
				IntPtr hBmp = tempbmp.GetHbitmap();
				SelectObject(hDest, hBmp);
				bool b = BitBlt(hDest, 0, 0, rect.Width, rect.Height, screenDc, rect.Left, rect.Top, (uint)(CopyPixelOperation.SourceCopy | CopyPixelOperation.CaptureBlt));
				tempbmp = Bitmap.FromHbitmap(hBmp);

				if (!b)
				{
					g = Graphics.FromImage(tempbmp);
					g.Clear(Color.Blue);
					g.CopyFromScreen(rect.Left, rect.Top, 0, 0, new Size(rect.Width, rect.Height));
				}

				Clipboard.SetImage(tempbmp);
				DateTime now = DateTime.Now;
				string nowstr = now.Year.ToString() + "-" + now.Month.ToString("D2") + "-" + now.Day.ToString("D2") + " " + now.Hour.ToString("D2") + "-" + now.Minute.ToString("D2") + "-" + now.Second.ToString("D2");
				string savefilename = nowstr + ".png";
				Root.SnapshotFileFullPath = snapbasepath + savefilename;

				tempbmp.Save(Root.SnapshotFileFullPath, System.Drawing.Imaging.ImageFormat.Png);

				tempbmp.Dispose();
				DeleteObject(hBmp);
				ReleaseDC(IntPtr.Zero, screenDc);
				DeleteDC(hDest);

				Root.UponBalloonSnap = true;
			}
		}

		public int Test()
		{
			IntPtr screenDc = GetDC(IntPtr.Zero);

			// big time consuming, but not CPU consuming
			BitBlt(memscreenDc, Width / 4, 0, Width / 2, this.Height, screenDc, Width / 4, 0, 0x00CC0020);
			// <1% CPU
			GetBitmapBits(hScreenBitmap, this.Width * this.Height * 4, screenbits);

			int dj;
			int maxidpixels = 0;
			// float maxidchdrio = 0;
			int maxdj = 0;


			// 25% CPU with 1x10x10 sample rate?
			int istart = Width / 2 - Width / 4;
			int iend = Width / 2 + Width / 4;
			for (dj = -Height * 3 / 8 + 1; dj < Height * 3 / 8 - 1; dj++)
			{
				// int chdpixels = 0, idpixels = 0;
                int idpixels = 0;
                for (int j = Height / 2 - Height / 8; j < Height / 2 + Height / 8; j += 10)
				{
					L(istart - 10, j);
					N1(istart - 10, j);
					N2(istart - 10, j + dj);
					for (int i = istart; i < iend; i += 10)
					{
						//uint l = Lnext();
						//uint n1 = Nnext1();
						//uint n2 = Nnext2();
						//if (l != n1)
						//{
						//	chdpixels++;
						//	if (l == n2)
						//		idpixels++;
						//}


						if (Lnext() == Nnext2())
							idpixels++;
					}
				}

				//float idchdrio = (float)idpixels / chdpixels;
				if (idpixels > maxidpixels)
				//if (idchdrio > maxidchdrio)
				{
					//maxidchdrio = idchdrio;
					maxidpixels = idpixels;
					maxdj = dj;
				}
			}

			//if (maxidchdrio < 0.1 || maxidpixels < 30)
			if (maxidpixels < 100)
				maxdj = 0;


			// 2% CPU
			IntPtr pscreenbits = Marshal.UnsafeAddrOfPinnedArrayElement(screenbits, (int)(this.Width * this.Height * 4 * 0.375));
			IntPtr plastscreenbits = Marshal.UnsafeAddrOfPinnedArrayElement(lastscreenbits, (int)(this.Width * this.Height * 4 * 0.375));
			memcpy(plastscreenbits, pscreenbits, this.Width * this.Height * 4 / 4);

			ReleaseDC(IntPtr.Zero, screenDc);
			return maxdj;
		}

		public void UpdateFormDisplay(bool draw)
		{
			IntPtr screenDc = GetDC(IntPtr.Zero);			

            //Display-rectangle
            Size size = new Size(this.Width, this.Height);
			Point pointSource = new Point(0, 0);
			Point topPos = new Point(this.Left, this.Top);

			//Set up blending options
			BLENDFUNCTION blend = new BLENDFUNCTION();
			blend.BlendOp = AC_SRC_OVER;
			blend.BlendFlags = 0;
			blend.SourceConstantAlpha = 255;  // additional alpha multiplier to the whole image. value 255 means multiply with 1.
			blend.AlphaFormat = AC_SRC_ALPHA;

			if (draw)
				UpdateLayeredWindow(this.Handle, screenDc, ref topPos, ref size, canvusDc, ref pointSource, 0, ref blend, ULW_ALPHA);
			else
				UpdateLayeredWindow(this.Handle, screenDc, ref topPos, ref size, blankcanvusDc, ref pointSource, 0, ref blend, ULW_ALPHA);

			//Clean-up
			ReleaseDC(IntPtr.Zero, screenDc);
		}

		int stackmove = 0;
		int Tick = 0;
		// DateTime TickStartTime;

        private void timer1_Tick(object sender, EventArgs e)
		{
			Tick++;

			/*
			if (Tick == 1)
				TickStartTime = DateTime.Now;
			else if (Tick % 60 == 0)
			{
				Console.WriteLine(60 / (DateTime.Now - TickStartTime).TotalMilliseconds * 1000);
				TickStartTime = DateTime.Now;
			}
			*/

			if (Root.UponAllDrawingUpdate)
			{
				ClearCanvus();
                // Debug.WriteLine("DrawStrokes() CALLED FROM TIMER1_TICK Root.UponAllDrawingUpdate = true");
                // DrawStrokes() gets called repeatedly when toolbar is closed.
                DrawStrokes();
				DrawButtons(true);
				if (Root.Snapping > 0)
					DrawSnapping(Root.SnappingRect);
				UpdateFormDisplay(true);
				Root.UponAllDrawingUpdate = false;
			}

			else if (Root.UponTakingSnap)
			{
				if (Root.SnappingRect.Width == this.Width && Root.SnappingRect.Height == this.Height)
					System.Threading.Thread.Sleep(200);
				ClearCanvus();
				DrawStrokes();
				//DrawButtons(false);
				UpdateFormDisplay(true);
				SnapShot(Root.SnappingRect);
				Root.UponTakingSnap = false;
				if (Root.CloseOnSnap == "true")
				{
					Root.FormCollection.RetreatAndExit();
				}
				else if (Root.CloseOnSnap == "blankonly")
				{
					if ((Root.FormCollection.IC.Ink.Strokes.Count == 0))
						Root.FormCollection.RetreatAndExit();
				}
			}

			else if (Root.Snapping == 2)
			{
				if (Root.MouseMovedUnderSnapshotDragging)
				{
					ClearCanvus();
					DrawStrokes();
					DrawButtons(false);
					DrawSnapping(Root.SnappingRect);
					UpdateFormDisplay(true);
					Root.MouseMovedUnderSnapshotDragging = false;
				}
			}

            // Added by mwtoolz- SelectMove tool
            // Select/Move tool			
            else if (Root.SelectMoveMode && Root.FormCollection.IsSelectMoveDragging)
            {
                Debug.WriteLine($"timer1_Tick: in Root.SelectMoveMode && Root.FormCollection..");

                if (Root.FormCollection.UpdateSelectedObjectPosition(CurrentMousePoint))
                {
                    Debug.WriteLine($"timer1_Tick: in UpdateSelectedObjectPosition..");					
                    ClearCanvus();
                    DrawStrokes();
                    DrawButtons(false);
                    UpdateFormDisplay(true);
					
                }
            }
			

            else if (Root.FormCollection.IC.CollectingInk && Root.EraserMode == false && Root.InkVisible)
			{
				//ClearCanvus();
				//DrawStrokes();
				//DrawButtons(false);
				//UpdateFormDisplay();	

				// Added by mwtoolz- Shape tools
				// 1. DEFAULT STROKE RENDERING (Only runs when there ARE existing strokes and NOT drawing,moving shapes and creating text)
				if (Root.FormCollection.IC.Ink.Strokes.Count > 0 && !Root.IsShapeMode && !Root.TextMode && !Root.SelectMoveMode)	
				{

                    Debug.WriteLine($"timer1_Tick: Running Default Stroke Rendering...");

                    Stroke stroke = Root.FormCollection.IC.Ink.Strokes[Root.FormCollection.IC.Ink.Strokes.Count - 1];
					if (!stroke.Deleted)
					{
						Rectangle box = stroke.GetBoundingBox();
						Point lt = new Point(box.Left, box.Top);
						Point rb = new Point(box.Right + 1, box.Bottom + 1);
						Root.FormCollection.IC.Renderer.InkSpaceToPixel(gCanvus, ref lt);
						Root.FormCollection.IC.Renderer.InkSpaceToPixel(gCanvus, ref rb);
						BitBlt(canvusDc, lt.X, lt.Y, rb.X - lt.X, rb.Y - lt.Y, onestrokeDc, lt.X, lt.Y, (uint)CopyPixelOperation.SourceCopy);
						Root.FormCollection.IC.Renderer.Draw(gCanvus, stroke, Root.FormCollection.IC.DefaultDrawingAttributes);
					}
					UpdateFormDisplay(true);
				}

				// Added by mwtoolz for Line Tool
				// 2. LINE AND DOTTED LINE TOOL PREVIEW (Works even on a blank canvas)
				else if ((Root.LineMode || Root.DottedLineMode || Root.ArrowLineMode) && IsDrawingLine)
				{

					// a. Erase the old line position using BitBlt
					if (oldBoxValid)
					{
						BitBlt(canvusDc, oldLineBox.X, oldLineBox.Y, oldLineBox.Width, oldLineBox.Height,
							   onestrokeDc, oldLineBox.X, oldLineBox.Y, (uint)CopyPixelOperation.SourceCopy);
					}

					// b. Calculate new bounding box with padding
					int padding = 25;
					int minX = Math.Min(LineStartPoint.X, CurrentMousePoint.X) - padding;
					int minY = Math.Min(LineStartPoint.Y, CurrentMousePoint.Y) - padding;
					int maxX = Math.Max(LineStartPoint.X, CurrentMousePoint.X) + padding;
					int maxY = Math.Max(LineStartPoint.Y, CurrentMousePoint.Y) + padding;

					oldLineBox = new Rectangle(minX, minY, maxX - minX, maxY - minY);
					oldBoxValid = true;

					// c. Draw the new line preview using GDI+
					using (Graphics g = Graphics.FromHdc(canvusDc))
					{
						g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;

                        Color lineColor;
						float width;

						// Use the exact same pen attribute check as IC_MouseUp
						if (Root.CurrentPen >= 0 && Root.CurrentPen < Root.PenAttr.Length)
						{
							Microsoft.Ink.DrawingAttributes attr = Root.PenAttr[Root.CurrentPen];
                            lineColor = Color.FromArgb(255 - attr.Transparency, attr.Color.R, attr.Color.G, attr.Color.B);
                            width = Math.Max(attr.Width / 30f, 1f);
						}
						else
						{             
                            var attr = Root.FormCollection.IC.DefaultDrawingAttributes;
                            lineColor = Color.FromArgb(255 - attr.Transparency, attr.Color.R, attr.Color.G, attr.Color.B);
                            width = Math.Max(Root.FormCollection.IC.DefaultDrawingAttributes.Width / 30f, 1f);
						}

						using (Pen previewPen = new Pen(lineColor, width))
						{
							previewPen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
							previewPen.EndCap = System.Drawing.Drawing2D.LineCap.Round;

                            // Select line style
                            if (Root.DottedLineMode)
                            {
                                float penWidth = width;

                                float dotLength = (float)Math.Max(penWidth * 2f, 2f);
                                float gapLength = (float)Math.Max(penWidth * 3f, 3f);

                                previewPen.DashPattern = new float[]
                                {dotLength / penWidth, gapLength / penWidth};
                            }
                            else
                            {
                                previewPen.DashStyle = System.Drawing.Drawing2D.DashStyle.Solid;
                            }

							if (Root.ArrowLineMode)
                            {

                                DrawArrow(g, LineStartPoint, CurrentMousePoint, previewPen);
                                /*
                                Debug.WriteLine($"ArrowLineMode in timer1_Tick- Checking whether mouse move before drawing Arrow Line!");
								if (CurrentMousePoint != LineStartPoint)
								{
									// Debug
									Debug.WriteLine($"ArrowLineMode in timer1_Tick- Drawing Arrow!");
									DrawArrow(g, LineStartPoint, CurrentMousePoint, previewPen);
								}
								*/
                            }
                            else
                            {
                                g.DrawLine(previewPen,
                                    LineStartPoint.X, LineStartPoint.Y,
                                    CurrentMousePoint.X, CurrentMousePoint.Y);
                            }
                        }

                        // New code
                        // Ensure drawing operations are completed
                        g.Flush();
                    }

                    UpdateFormDisplay(true);
                }
                // ===End of Line Tool code==

                // Added by mwtoolz- Shape Tools; Rectangle and RectFilled Mode
                // 3. RECTANGLE & RECT_FILLED TOOL PREVIEW (Works even on a blank canvas)
                else if (Root.RectMode && IsDrawingRectangle || Root.RectFilledMode && IsDrawingRectFilled)
                {
                    bool isFilled = Root.RectFilledMode;

                    // a. Erase the old rectangle position using BitBlt
                    if (oldRectBoxValid)
                    {
                        BitBlt(canvusDc, oldRectBox.X, oldRectBox.Y, oldRectBox.Width, oldRectBox.Height,
                               onestrokeDc, oldRectBox.X, oldRectBox.Y, (uint)CopyPixelOperation.SourceCopy);
                    }

                    // b. Calculate new bounding box with padding (handles any drag direction)
                    int padding = 15;
                    int rectX = Math.Min(RectStartPoint.X, CurrentMousePoint.X);
                    int rectY = Math.Min(RectStartPoint.Y, CurrentMousePoint.Y);
                    int rectWidth = Math.Abs(CurrentMousePoint.X - RectStartPoint.X);
                    int rectHeight = Math.Abs(CurrentMousePoint.Y - RectStartPoint.Y);

                    int minX = rectX - padding;
                    int minY = rectY - padding;
                    int widthWithPadding = rectWidth + (padding * 2);
                    int heightWithPadding = rectHeight + (padding * 2);

                    oldRectBox = new Rectangle(minX, minY, widthWithPadding, heightWithPadding);
                    oldRectBoxValid = true;

					// c. Draw the new rectangle preview using GDI+
					
					// Skip preview if mouse has not moved sufficiently					
					if (rectWidth > 1 && rectHeight > 1)
					{
                        using (Graphics g = Graphics.FromHdc(canvusDc))
                        {
                            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                            g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;

                            Color rectColor;

                            if (Root.CurrentPen >= 0 && Root.CurrentPen < Root.PenAttr.Length)
                            {
                                Microsoft.Ink.DrawingAttributes attr = Root.PenAttr[Root.CurrentPen];
                                rectColor = Color.FromArgb(255 - attr.Transparency, attr.Color.R, attr.Color.G, attr.Color.B);
                            }
                            else
                            {
                                // New code
                                var attr = Root.FormCollection.IC.DefaultDrawingAttributes;
                                rectColor = Color.FromArgb(255 - attr.Transparency, attr.Color.R, attr.Color.G, attr.Color.B);
                            }

                            if (isFilled)
                            {
                                // Draw filled rectangle preview
                                using (SolidBrush previewBrush = new SolidBrush(rectColor))
                                {
                                    g.FillRectangle(previewBrush, rectX, rectY, rectWidth, rectHeight);
                                }
                            }
                            else
                            {
                                // Draw outline rectangle preview (using your original width logic)
                                float width;
                                if (Root.CurrentPen >= 0 && Root.CurrentPen < Root.PenAttr.Length)
                                {
                                    width = Math.Max(Root.PenAttr[Root.CurrentPen].Width / 30f, 1f);
                                }
                                else
                                {
                                    width = Math.Max(Root.FormCollection.IC.DefaultDrawingAttributes.Width / 30f, 1f);
                                }

                                using (Pen previewPen = new Pen(rectColor, width))
                                {
                                    previewPen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                                    previewPen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                                    g.DrawRectangle(previewPen, rectX, rectY, rectWidth, rectHeight);
                                }
                            }

                            // New code
                            // Ensure drawing operations are completed
                            g.Flush();

                            // ===
                            // 
                        }
                    }

                    UpdateFormDisplay(true);

                }
                // ===End of Rect Tool code

                // == ADD MORE PREVIEWS HERE and END with UpdateFormDisplay(true); ==

                // 4. OVAL & OVAL_FILLED TOOL PREVIEW (Works even on a blank canvas)
                else if ((Root.OvalMode && IsDrawingOval) ||
                         (Root.OvalFilledMode && IsDrawingOvalFilled))
                {
                    bool isFilled = Root.OvalFilledMode;

                    // a. Erase the old oval position using BitBlt
                    if (oldOvalBoxValid)
                    {
                        BitBlt(canvusDc, oldOvalBox.X, oldOvalBox.Y,
                               oldOvalBox.Width, oldOvalBox.Height,
                               onestrokeDc, oldOvalBox.X, oldOvalBox.Y,
                               (uint)CopyPixelOperation.SourceCopy);
                    }

                    // b. Calculate new bounding box with padding
                    int padding = 15;

                    int ovalX = Math.Min(RectStartPoint.X, CurrentMousePoint.X);
                    int ovalY = Math.Min(RectStartPoint.Y, CurrentMousePoint.Y);

                    int ovalWidth = Math.Abs(CurrentMousePoint.X - RectStartPoint.X);
                    int ovalHeight = Math.Abs(CurrentMousePoint.Y - RectStartPoint.Y);

                    int minX = ovalX - padding;
                    int minY = ovalY - padding;

                    int widthWithPadding = ovalWidth + (padding * 2);
                    int heightWithPadding = ovalHeight + (padding * 2);

                    oldOvalBox = new Rectangle(
                        minX, minY, widthWithPadding, heightWithPadding);

                    oldOvalBoxValid = true;

                    // c. Draw the new oval preview using GDI+
                    using (Graphics g = Graphics.FromHdc(canvusDc))
                    {
                        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;

                        Color ovalColor;

                        if (Root.CurrentPen >= 0 &&
                            Root.CurrentPen < Root.PenAttr.Length)
                        {
                            Microsoft.Ink.DrawingAttributes attr =
                                Root.PenAttr[Root.CurrentPen];

                            ovalColor = Color.FromArgb(
                                255 - attr.Transparency,
                                attr.Color.R,
                                attr.Color.G,
                                attr.Color.B);
                        }
                        else
                        {
                            var attr = Root.FormCollection.IC.DefaultDrawingAttributes;

                            ovalColor = Color.FromArgb(
                                255 - attr.Transparency,
                                attr.Color.R,
                                attr.Color.G,
                                attr.Color.B);
                        }

                        if (isFilled)
                        {
                            // Draw filled oval preview
                            using (SolidBrush previewBrush = new SolidBrush(ovalColor))
                            {
                                g.FillEllipse(
                                    previewBrush,
                                    ovalX, ovalY,
                                    ovalWidth, ovalHeight);
                            }
                        }
                        else
                        {
                            // Draw oval outline preview
                            float width;

                            if (Root.CurrentPen >= 0 &&
                                Root.CurrentPen < Root.PenAttr.Length)
                            {
                                width = Math.Max(
                                    Root.PenAttr[Root.CurrentPen].Width / 30f, 1f);
                            }
                            else
                            {
                                width = Math.Max(
                                    Root.FormCollection.IC.DefaultDrawingAttributes.Width / 30f,
                                    1f);
                            }

                            using (Pen previewPen = new Pen(ovalColor, width))
                            {
                                previewPen.StartCap =
                                    System.Drawing.Drawing2D.LineCap.Round;

                                previewPen.EndCap =
                                    System.Drawing.Drawing2D.LineCap.Round;

                                g.DrawEllipse(
                                    previewPen,
                                    ovalX, ovalY,
                                    ovalWidth, ovalHeight);
                            }
                        }

                        // Ensure drawing operations are completed
                        g.Flush();
                    }

                    UpdateFormDisplay(true);
                }
                // === End of Oval Tool code


                // == END OF PREVIEW OF NEW TOOLS
            }

            else if (Root.FormCollection.IC.CollectingInk && Root.EraserMode == true)
			{

                Debug.WriteLine($"timer1_Tick: EraserMode activated...");

                // Added by mwtoolz- Text tool
                // Check whether the eraser is touching a text annotation
                TextObject selectedText =
                    Root.FormDisplay.GetTextObjectAt(
                        Root.FormDisplay.CurrentMousePoint);

                if (selectedText != null)
                {
                    Root.TextObjects.Remove(selectedText);
                }

                // Check whether the eraser is touching the interior of a filled shape
                if (!Root.FormCollection.HasErasedFilledShape)
                {
                    Stroke selectedShape =
                        Root.FormCollection.GetFilledShapeAt(
                            Root.FormDisplay.CurrentMousePoint);

                    if (selectedShape != null)
                    {
                        Debug.WriteLine("timer1_Tick: EraserMode- Removing selected shape.");

                        int beforeCount = Root.FormCollection.IC.Ink.Strokes.Count;
                        Debug.WriteLine($"EditingMode before deletion: {Root.FormCollection.IC.EditingMode}");

                        Root.FormCollection.IC.Ink.DeleteStroke(selectedShape);

                        Debug.WriteLine($"EditingMode after deletion: {Root.FormCollection.IC.EditingMode}");

                        Root.FormCollection.HasErasedFilledShape = true;

                        int afterCount = Root.FormCollection.IC.Ink.Strokes.Count;

                        Debug.WriteLine($"Eraser: Strokes before={beforeCount}, after={afterCount}");
                    }
                }

                ClearCanvus();
				DrawStrokes();
				DrawButtons(false);
				UpdateFormDisplay(true);
			}

            else if (Root.Snapping < -58)
			{
				ClearCanvus();
				DrawStrokes();
				DrawButtons(false);
				UpdateFormDisplay(true);
			}

			else if (Root.UponButtonsUpdate > 0)
			{
				if ((Root.UponButtonsUpdate & 0x2) > 0)
					DrawButtons(true, (Root.UponButtonsUpdate & 0x4) > 0);
				else if ((Root.UponButtonsUpdate & 0x1) > 0)
					DrawButtons(false, (Root.UponButtonsUpdate & 0x4) > 0);
				UpdateFormDisplay(true);
				Root.UponButtonsUpdate = 0;
			}

			else if (Root.UponSubPanelUpdate)
			{
				ClearCanvus();
				DrawStrokes();
				DrawButtons(false);
				UpdateFormDisplay(true);
				Root.UponSubPanelUpdate = false;
			}

			if (Root.AutoScroll && Root.PointerMode)
			{
				int moved = Test();
				stackmove += moved;

				if (stackmove != 0 && Tick % 10 == 1)
				{
					MoveStrokes(stackmove);
					ClearCanvus();
					DrawStrokes();
					DrawButtons(false);
					UpdateFormDisplay(true);
					stackmove = 0;
				}
			}
		}

        // Added by mwtoolz- Shape tools
        // Draw Arrow Function
        private void DrawArrow(Graphics g, Point start, Point end, Pen pen)
        {
			// Debug
            // Ignore zero-length arrows
            //if (start == end)
            //    return;

            float thickness = pen.Width;

            // Arrowhead dimensions
            float arrowLength = Math.Max(10f, thickness * 4f);
            float arrowWidth = Math.Max(8f, thickness * 3f);

            double angle = Math.Atan2(
                end.Y - start.Y,
                end.X - start.X);

            // Calculate arrowhead base centre
            PointF basePoint = new PointF(
                end.X - arrowLength * (float)Math.Cos(angle),
                end.Y - arrowLength * (float)Math.Sin(angle));

            // Calculate perpendicular direction
            float perpendicularX = (float)-Math.Sin(angle);
            float perpendicularY = (float)Math.Cos(angle);

            // Calculate arrowhead corners
            PointF p1 = new PointF(
                basePoint.X + perpendicularX * arrowWidth / 2f,
                basePoint.Y + perpendicularY * arrowWidth / 2f);

            PointF p2 = new PointF(
                basePoint.X - perpendicularX * arrowWidth / 2f,
                basePoint.Y - perpendicularY * arrowWidth / 2f);

            PointF[] arrowPoints = { end, p1, p2 };

            // Draw line shaft
            g.DrawLine(pen, start, basePoint);

            // Draw filled arrowhead
            using (SolidBrush brush = new SolidBrush(pen.Color))
            {
                g.FillPolygon(brush, arrowPoints);
            }
        }


        // Call this from IC_MouseUp when line drawing ends to reset the tracking state
        // Line & Dotted Line tool
        public void ResetLineDrawingState()
		{
			IsDrawingLine = false;
			oldBoxValid = false;
		}	

		// Rect tool
		public void ResetRectDrawingState()
        {
            IsDrawingRectangle = false;
            oldRectBoxValid = false;    
        }

        // Rect_Filled tool
        public void ResetRectFilledDrawingState()
        {
			IsDrawingRectFilled = false;
            oldRectBoxValid = false;
        }

		// Oval tool
		public void ResetOvalDrawingState()
		{
			IsDrawingOval = false;
			oldOvalBoxValid = false;
		}

        // Oval Filled tool
        public void ResetOvalFilledDrawingState()
        {
            IsDrawingOvalFilled = false;
            oldOvalBoxValid = false;
        }

		// Text tool
		public void ResetTextInputState()
		{
            Root.IsInputtingText = false;
            Root.EditingTextObject = null;
        }

        // === 

        private void FormDisplay_FormClosed(object sender, FormClosedEventArgs e)
		{
            // Added by mwtoolz to try to fix IC cleanup
            timer1.Stop();
            DeleteObject(Canvus);
			//DeleteObject(BlankCanvus);
			DeleteDC(canvusDc);

			if (Root.AutoScroll)
			{
				DeleteObject(hScreenBitmap);
				DeleteDC(memscreenDc);
			}

            // Added by gInk-1.2.0
            gpButtonsImage.Dispose();
            gpPenWidthImage.Dispose();
        }

		[DllImport("user32.dll")]
		static extern IntPtr GetDC(IntPtr hWnd);
		[DllImport("user32.dll")]
		static extern bool ReleaseDC(IntPtr hWnd, IntPtr hDC);
		[DllImport("gdi32.dll", EntryPoint = "DeleteDC")]
		public static extern bool DeleteDC([In] IntPtr hdc);
		[DllImport("gdi32.dll", EntryPoint = "CreateCompatibleDC", SetLastError = true)]
		static extern IntPtr CreateCompatibleDC([In] IntPtr hdc);
		[DllImport("gdi32.dll", EntryPoint = "SelectObject")]
		public static extern IntPtr SelectObject([In] IntPtr hdc, [In] IntPtr hgdiobj);
		[DllImport("gdi32.dll", EntryPoint = "DeleteObject")]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool DeleteObject([In] IntPtr hObject);
		[DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
		static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref Point pptDst, ref Size psize, IntPtr hdcSrc, ref Point pptSrc, uint crKey, [In] ref BLENDFUNCTION pblend, uint dwFlags);
		[DllImport("gdi32.dll")]
		public static extern bool BitBlt(IntPtr hdcDest, int nXDest, int nYDest, int nWidth, int nHeight, IntPtr hdcSrc, int nXSrc, int nYSrc, uint dwRop);
		[DllImport("gdi32.dll")]
		public static extern bool StretchBlt(IntPtr hdcDest, int nXDest, int nYDest, int nWidth, int nHeight, IntPtr hdcSrc, int nXSrc, int nYSrc, int nWidthSrc, int nHeightSrc, long dwRop);


		[StructLayout(LayoutKind.Sequential)]
		public struct BLENDFUNCTION
		{
			public byte BlendOp;
			public byte BlendFlags;
			public byte SourceConstantAlpha;
			public byte AlphaFormat;

			public BLENDFUNCTION(byte op, byte flags, byte alpha, byte format)
			{
				BlendOp = op;
				BlendFlags = flags;
				SourceConstantAlpha = alpha;
				AlphaFormat = format;
			}
		}

		const int ULW_ALPHA = 2;
		const int AC_SRC_OVER = 0x00;
		const int AC_SRC_ALPHA = 0x01;


		[DllImport("user32.dll")]
		static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
		[DllImport("user32.dll", SetLastError = true)]
		static extern UInt32 GetWindowLong(IntPtr hWnd, int nIndex);
		[DllImport("user32.dll")]
		static extern int SetWindowLong(IntPtr hWnd, int nIndex, UInt32 dwNewLong);
		[DllImport("user32.dll")]
		public extern static bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

		[DllImport("gdi32.dll")]
		static extern int GetBitmapBits(IntPtr hbmp, int cbBuffer, [Out] byte[] lpvBits);
		[DllImport("gdi32.dll")]
		static extern uint GetPixel(IntPtr hdc, int nXPos, int nYPos);

		[DllImport("gdi32.dll")]
		static extern int GetDeviceCaps(IntPtr hdc, int nIndex);

		[DllImport("msvcrt.dll", EntryPoint = "memcpy", CallingConvention = CallingConvention.Cdecl, SetLastError = false)]
		public static extern IntPtr memcpy(IntPtr dest, IntPtr src, int count);

	}
}
