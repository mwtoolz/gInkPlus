using Microsoft.Ink;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Input;

namespace gInkPlus	
{
	public partial class FormCollection : Form
	{
		public Root Root;
		public InkOverlay IC;

		public Button[] btPen;
		public Bitmap image_exit, image_clear, image_undo, image_snap, image_penwidth;
		public Bitmap image_dock, image_dockback;
		public Bitmap image_pencil, image_highlighter, image_pencil_act, image_highlighter_act;

        // Added by mwtoolz- Shape tools; Line, Dotted Line, Rect, RectFilled, Oval, OvalFilled, text, SelectMove tool
        public Button btLine, btDottedLine, btArrowLine, btRect, btRectFilled, btOval, btOvalFilled, btText, btSelectMove;
        public Bitmap image_line, image_line_act;
		public Bitmap image_dottedline, image_dottedline_act;
		public Bitmap image_arrowline, image_arrowline_act;
		public Bitmap image_rect, image_rect_act;  
        public Bitmap image_rect_filled, image_rect_filled_act;
		public Bitmap image_oval, image_oval_act;
		public Bitmap image_oval_filled, image_oval_filled_act;
		public Bitmap image_text, image_text_act;
		public Bitmap image_select_move, image_select_move_act;
        private bool SkipNextUndoSnapshot = false;

        // Select/Move tool tracking
        private bool IsMovingSelectedObject = false;
        private bool HasMovedSelectedObject = false;
        public bool IsSelectMoveDragging => IsMovingSelectedObject;
        private Point LastMoveScreenPoint;

        // Filled-shape eraser tracking
        public bool HasErasedFilledShape = false;


        // ===

        public Bitmap image_pointer, image_pointer_act;
		public Bitmap[] image_pen;
		public Bitmap[] image_pen_act;
		public Bitmap image_eraser_act, image_eraser;
		public Bitmap image_pan_act, image_pan;
		public Bitmap image_visible_not, image_visible;
		public System.Windows.Forms.Cursor cursorred, cursorsnap;
		public System.Windows.Forms.Cursor cursortip;

		public int ButtonsEntering = 0;  // -1 = exiting
		public int gpButtonsLeft, gpButtonsTop, gpButtonsWidth, gpButtonsHeight; // the default location, fixed

		public bool gpPenWidth_MouseOn = false;

		public int PrimaryLeft, PrimaryTop;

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

		public FormCollection(Root root)
		{
			Root = root;
			InitializeComponent();

            // Added by mwtoolz
            this.FormClosed += FormCollection_FormClosed;    


            PrimaryLeft = Screen.PrimaryScreen.Bounds.Left - SystemInformation.VirtualScreen.Left;
			PrimaryTop = Screen.PrimaryScreen.Bounds.Top - SystemInformation.VirtualScreen.Top;     
            gpButtons.Height = (int)(Screen.PrimaryScreen.Bounds.Height * Root.ToolbarHeight);

            // Modified by mwtooz- readability in declaring height, width and Position from top of toolbar for toolbar buttons
            // Added by mwtoolz- Shape tool; Buttons declaration and setup
			// ===
			btLine = new Button();
			btDottedLine = new Button();
			btArrowLine = new Button();
            btRect = new Button();
            btRectFilled = new Button();
			btOval = new Button();
			btOvalFilled = new Button();
			btText = new Button();
			btSelectMove = new Button();

            SetupShapeButton(btLine, this.btLine_Click);
			SetupShapeButton(btDottedLine, this.btDottedLine_Click);
			SetupShapeButton(btArrowLine, this.btArrowLine_Click);
            SetupShapeButton(btRect, this.btRect_Click);
            SetupShapeButton(btRectFilled, this.btRectFilled_Click);
            SetupShapeButton(btOval, this.btOval_Click);
            SetupShapeButton(btOvalFilled, this.btOvalFilled_Click);
            SetupShapeButton(btText, this.btText_Click);
			SetupShapeButton(btSelectMove, this.btSelectMove_Click);



            int buttonHeight = (int)(gpButtons.Height * 0.88);
            int buttonTop = (int)(gpButtons.Height * 0.06);
            Button[] buttons =
            {
				btDock, btEraser, btPan, btPointer, btInkVisible, btSnap, btUndo, btClear, btStop,
                btLine, btDottedLine, btArrowLine, btRect, btRectFilled, btOval, btOvalFilled, btText,
				btSelectMove
            };

            foreach (Button button in buttons)
            {
                button.Height = buttonHeight;
                button.Width = button == btDock
                    ? (int)(buttonHeight * 0.75)
                    : buttonHeight;
                button.Top = buttonTop;
            }


            // =====

            btPen = new Button[Root.MaxPenCount];

			// Comment by mwtoolz; Toolbar Button's visibility and positioning
			// == START HERE ==

			int cumulatedleft = (int)(btStop.Width * 1.2);

			for (int b = 0; b < Root.MaxPenCount; b++)
			{
				btPen[b] = new Button();
				btPen[b].Width = (int)(gpButtons.Height * 0.88);
				btPen[b].Height = (int)(gpButtons.Height * 0.88);               
                btPen[b].Top = (int)(gpButtons.Height * 0.08);
                btPen[b].FlatAppearance.BorderColor = System.Drawing.Color.WhiteSmoke;
				btPen[b].FlatAppearance.BorderSize = 3;
				btPen[b].FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(250, 50, 50);
				btPen[b].FlatStyle = System.Windows.Forms.FlatStyle.Flat;
				btPen[b].ForeColor = System.Drawing.Color.Transparent;
				//btPen[b].Name = "btPen" + b.ToString();
				btPen[b].UseVisualStyleBackColor = false;
				btPen[b].Click += new System.EventHandler(this.btColor_Click);
				btPen[b].BackColor = Root.PenAttr[b].Color;
				btPen[b].FlatAppearance.MouseDownBackColor = Root.PenAttr[b].Color;
				btPen[b].FlatAppearance.MouseOverBackColor = Root.PenAttr[b].Color;

				this.toolTip.SetToolTip(this.btPen[b], Root.Local.ButtonNamePen[b] + " (" + Root.Hotkey_Pens[b].ToString() + ")");

				btPen[b].MouseDown += gpButtons_MouseDown;
				btPen[b].MouseMove += gpButtons_MouseMove;
				btPen[b].MouseUp += gpButtons_MouseUp;

				gpButtons.Controls.Add(btPen[b]);		

                PositionButton(btPen[b], Root.PenEnabled[b], ref cumulatedleft);
            }
			

            cumulatedleft += (int)(btStop.Width * 0.8);

            PositionButton(btEraser, Root.EraserEnabled, ref cumulatedleft);

			// Added by mwtoolz- Shape tools; Adding Shape tool buttons after Eraser
			// Placement of this code decides the position of button in toolbar.
			// ===

			PositionButton(btLine, Root.LineEnabled, ref cumulatedleft);
			PositionButton(btDottedLine, Root.DottedLineEnabled, ref cumulatedleft);
			PositionButton(btArrowLine, Root.ArrowLineEnabled, ref cumulatedleft);
			PositionButton(btRect, Root.RectEnabled, ref cumulatedleft);
			PositionButton(btRectFilled, Root.RectFilledEnabled, ref cumulatedleft);   
			PositionButton(btOval, Root.OvalEnabled, ref cumulatedleft);
			PositionButton(btOvalFilled, Root.OvalFilledEnabled, ref cumulatedleft);
			PositionButton(btText, Root.TextEnabled, ref cumulatedleft);

            // ===	


            // Modified by mwtoolz- Readability; Adding helper method PositionButton() to handle Toolbar Button's Visibility and Positioning
            PositionButton(btPan, Root.PanEnabled, ref cumulatedleft);
			PositionButton(btSelectMove, Root.SelectMoveEnabled, ref cumulatedleft);
            PositionButton(btPointer, Root.PointerEnabled, ref cumulatedleft);

            cumulatedleft += (int)(btStop.Width * 0.8);

            PositionButton(btPenWidth, Root.PenWidthEnabled, ref cumulatedleft);
            PositionButton(btInkVisible, Root.InkVisibleEnabled, ref cumulatedleft);
            PositionButton(btSnap, Root.SnapEnabled, ref cumulatedleft);
            PositionButton(btUndo, Root.UndoEnabled, ref cumulatedleft);
            PositionButton(btClear, Root.ClearEnabled, ref cumulatedleft);

			cumulatedleft += (int)(btStop.Width * 0.8);

			btStop.Left = cumulatedleft;


            // Comment by mwtoolz; Toolbar visibility and positioning
            // == ENDS HERE = 

			// Comment by mwtoolz; Calculate toolbar container width
            gpButtons.Width = btStop.Right + (int)(btStop.Width * 0.5);
			
			// Comment by mwtoolz; Position and size the full-screen form
			this.Left = SystemInformation.VirtualScreen.Left;
			this.Top = SystemInformation.VirtualScreen.Top;
			this.Width = SystemInformation.VirtualScreen.Width;
			this.Height = SystemInformation.VirtualScreen.Height - 2;
			this.DoubleBuffered = true;
			gpButtonsWidth = gpButtons.Width;
			gpButtonsHeight = gpButtons.Height;

			// TODO by mwtoolz- check this? 
			if (true || Root.AllowDraggingToolbar)
			{
				// Comment by mwtoolz; Retrieves previously stored toolbar position
				gpButtonsLeft = Root.gpButtonsLeft;
				gpButtonsTop = Root.gpButtonsTop;
				if
				(
					!(IsInsideVisibleScreen(gpButtonsLeft, gpButtonsTop) &&
					IsInsideVisibleScreen(gpButtonsLeft + gpButtonsWidth, gpButtonsTop) &&
					IsInsideVisibleScreen(gpButtonsLeft, gpButtonsTop + gpButtonsHeight) &&
					IsInsideVisibleScreen(gpButtonsLeft + gpButtonsWidth, gpButtonsTop + gpButtonsHeight))
					||
					(gpButtonsLeft == 0 && gpButtonsTop == 0)
				)
				{
                    // Comment by mwtoolz; Set the default toolbar position
                    gpButtonsLeft = Screen.PrimaryScreen.WorkingArea.Right - gpButtons.Width + PrimaryLeft;
					gpButtonsTop = Screen.PrimaryScreen.WorkingArea.Bottom - gpButtons.Height - 15 + PrimaryTop;
				}
			}
			else
			{
				gpButtonsLeft = Screen.PrimaryScreen.WorkingArea.Right - gpButtons.Width + PrimaryLeft;
				gpButtonsTop = Screen.PrimaryScreen.WorkingArea.Bottom - gpButtons.Height - 15 + PrimaryTop;
			}

            // Comment by mwtoolz; Sets Penwidth Panel position
            gpButtons.Left = gpButtonsLeft + gpButtons.Width;
			gpButtons.Top = gpButtonsTop;
			gpPenWidth.Left = gpButtonsLeft + btPenWidth.Left - gpPenWidth.Width / 2 + btPenWidth.Width / 2;
			gpPenWidth.Top = gpButtonsTop - gpPenWidth.Height - 10;
			pboxPenWidthIndicator.Top = 0;
			pboxPenWidthIndicator.Left = (int)Math.Sqrt(Root.GlobalPenWidth * 30);
			gpPenWidth.Controls.Add(pboxPenWidthIndicator);


			IC = new InkOverlay(this.Handle);
			IC.CollectionMode = CollectionMode.InkOnly;
			IC.AutoRedraw = false;
			IC.DynamicRendering = false;
			IC.EraserMode = InkOverlayEraserMode.StrokeErase;
			
			IC.CursorInRange += IC_CursorInRange;
			IC.MouseDown += IC_MouseDown;
			IC.MouseMove += IC_MouseMove;
			IC.MouseUp += IC_MouseUp;
			IC.CursorDown += IC_CursorDown;
			IC.Stroke += IC_Stroke;
		
            IC.DefaultDrawingAttributes.Width = 80;
			IC.DefaultDrawingAttributes.Transparency = 30;
			IC.DefaultDrawingAttributes.AntiAliased = true;

			cursorred = new System.Windows.Forms.Cursor(gInkPlus.Properties.Resources.cursorred.Handle);
			//IC.Cursor = cursorred;
			IC.Enabled = true;

			// Modified by mwtoolz- Readability; replaced with helper method CreateToolbarImage() that implements graphics g
			// ===
			image_exit = CreateToolbarImage(global::gInkPlus.Properties.Resources.exit, btStop);
			btStop.Image = image_exit;

            image_clear = CreateToolbarImage(global::gInkPlus.Properties.Resources.garbage, btClear);
			btClear.Image = image_clear;

            image_undo = CreateToolbarImage(global::gInkPlus.Properties.Resources.undo, btUndo);
			btUndo.Image = image_undo;

            image_eraser_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.eraser_act, btEraser);
            image_eraser = CreateToolbarImage(global::gInkPlus.Properties.Resources.eraser, btEraser);
			btEraser.Image = image_eraser;

            image_pan_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.pan_act, btPan);
            image_pan = CreateToolbarImage(global::gInkPlus.Properties.Resources.pan, btPan);
            btPan.Image = image_pan;

            image_visible_not = CreateToolbarImage(global::gInkPlus.Properties.Resources.visible_not, btInkVisible);
            image_visible = CreateToolbarImage(global::gInkPlus.Properties.Resources.visible, btInkVisible);
            btInkVisible.Image = image_visible;

            image_snap = CreateToolbarImage(global::gInkPlus.Properties.Resources.snap, btSnap);
            btSnap.Image = image_snap;

            image_penwidth = CreateToolbarImage(global::gInkPlus.Properties.Resources.penwidth, btPenWidth);
            btPenWidth.Image = image_penwidth;

            image_dock = CreateToolbarImage(global::gInkPlus.Properties.Resources.dock, btDock);
            image_dockback = CreateToolbarImage(global::gInkPlus.Properties.Resources.dockback, btDock);
			if (Root.Docked) btDock.Image = image_dockback; else btDock.Image = image_dock;
            
			image_pencil = CreateToolbarImage(global::gInkPlus.Properties.Resources.pencil, btPen[2]);
            image_pencil_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.pencil_act, btPen[2]);
            image_highlighter = CreateToolbarImage(global::gInkPlus.Properties.Resources.highlighter, btPen[2]);
            image_highlighter_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.highlighter_act, btPen[2]);

			image_pointer = CreateToolbarImage(global::gInkPlus.Properties.Resources.pointer, btPointer);
            image_pointer_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.pointer_act, btPointer);

            // Added by mwtoolz- Shape Tools
            image_line_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_line_act, btLine);
            image_line = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_line, btLine);
			btLine.Image = image_line;

			image_dottedline_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_dotted_line_act, btDottedLine);
            image_dottedline = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_dotted_line, btDottedLine);
            btDottedLine.Image = image_dottedline;

			image_arrowline_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_arrow_line_act, btArrowLine);
			image_arrowline = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_arrow_line, btArrowLine);
			btArrowLine.Image = image_arrowline;

            image_rect_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_rect_act, btRect);
            image_rect = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_rect, btRect);
			btRect.Image = image_rect;

            image_rect_filled_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_rect_filled_act, btRectFilled);
            image_rect_filled = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_rect_filled, btRectFilled);
            btRectFilled.Image = image_rect_filled;

			image_oval_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_oval_act, btOval);
            image_oval = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_oval, btOval);
			btOval.Image = image_oval;

            image_oval_filled_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_oval_filled_act, btOvalFilled);
            image_oval_filled = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_oval_filled, btOvalFilled);
            btOvalFilled.Image = image_oval_filled;

            image_text_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_text_act, btText);
			image_text = CreateToolbarImage(global::gInkPlus.Properties.Resources.tool_text, btText);
			btText.Image = image_text;

            // Added by mwtoolz- SelectMove
            image_select_move_act = CreateToolbarImage(global::gInkPlus.Properties.Resources.select_move_act, btSelectMove);
            image_select_move = CreateToolbarImage(global::gInkPlus.Properties.Resources.select_move, btSelectMove);
			btSelectMove.Image = image_select_move;



            // ===

            image_pen = new Bitmap[Root.MaxPenCount];
			image_pen_act = new Bitmap[Root.MaxPenCount];

			for (int b = 0; b < Root.MaxPenCount; b++)
			{
				if (Root.PenAttr[b].Transparency >= 100)
				{

					// Modified by mwtoolz; Memory Leak here
					// image_pen[b] = new Bitmap(btPen[b].Width, btPen[b].Height);
					image_pen[b] = image_highlighter;
					// image_pen_act[b] = new Bitmap(btPen[b].Width, btPen[b].Height);
					image_pen_act[b] = image_highlighter_act;
				}
				else
				{
					// image_pen[b] = new Bitmap(btPen[b].Width, btPen[b].Height);
					image_pen[b] = image_pencil;
					// image_pen_act[b] = new Bitmap(btPen[b].Width, btPen[b].Height);
					image_pen_act[b] = image_pencil_act;
				}
			}

			LastTickTime = DateTime.Parse("1987-01-01");
			tiSlide.Enabled = true;

			ToTransparent();
			ToTopMost();

			this.toolTip.SetToolTip(this.btDock, Root.Local.ButtonNameDock);
			this.toolTip.SetToolTip(this.btPenWidth, Root.Local.ButtonNamePenwidth);
			this.toolTip.SetToolTip(this.btEraser, Root.Local.ButtonNameErasor + " (" + Root.Hotkey_Eraser.ToString() + ")");

			// Added by mwtoolz- ToolTips for additional tools
			this.toolTip.SetToolTip(this.btLine, Root.Local.ButtonNameLine + " (" + Root.Hotkey_Line.ToString() + ")");
            this.toolTip.SetToolTip(this.btDottedLine, Root.Local.ButtonNameDottedLine + " (" + Root.Hotkey_Dotted_Line.ToString() + ")");
            this.toolTip.SetToolTip(this.btArrowLine, Root.Local.ButtonNameArrowLine + " (" + Root.Hotkey_Arrow_Line.ToString() + ")");
            this.toolTip.SetToolTip(this.btRect, Root.Local.ButtonNameRectangle + " (" + Root.Hotkey_Rectangle.ToString() + ")");
            this.toolTip.SetToolTip(this.btRectFilled, Root.Local.ButtonNameFilledRectangle + " (" + Root.Hotkey_Filled_Rectangle.ToString() + ")");
            this.toolTip.SetToolTip(this.btOval, Root.Local.ButtonNameOval + " (" + Root.Hotkey_Oval.ToString() + ")");
            this.toolTip.SetToolTip(this.btOvalFilled, Root.Local.ButtonNameFilledOval + " (" + Root.Hotkey_Filled_Oval.ToString() + ")");
            this.toolTip.SetToolTip(this.btText, Root.Local.ButtonNameText + " (" + Root.Hotkey_Text.ToString() + ")");
            this.toolTip.SetToolTip(this.btSelectMove, Root.Local.ButtonNameSelectMove + " (" + Root.Hotkey_Select_Move.ToString() + ")");

            this.toolTip.SetToolTip(this.btPan, Root.Local.ButtonNamePan + " (" + Root.Hotkey_Pan.ToString() + ")");
			this.toolTip.SetToolTip(this.btPointer, Root.Local.ButtonNameMousePointer + " (" + Root.Hotkey_Pointer.ToString() + ")");
			this.toolTip.SetToolTip(this.btInkVisible, Root.Local.ButtonNameInkVisible + " (" + Root.Hotkey_InkVisible.ToString() + ")");
			this.toolTip.SetToolTip(this.btSnap, Root.Local.ButtonNameSnapshot + " (" + Root.Hotkey_Snap.ToString() + ")");
			this.toolTip.SetToolTip(this.btUndo, Root.Local.ButtonNameUndo + " (" + Root.Hotkey_Undo.ToString() + ")");
			this.toolTip.SetToolTip(this.btClear, Root.Local.ButtonNameClear + " (" + Root.Hotkey_Clear.ToString() + ")");
			this.toolTip.SetToolTip(this.btStop, Root.Local.ButtonNameExit + " (ESC)");

		}

        //Added  by mwtoolz- Readability; Helper method for Toolbar Button's Visibility and Positioning
        private void PositionButton(Button button, bool enabled, ref int left)
        {
            button.Visible = enabled;

            if (enabled)
            {
                button.Left = left;
                left += (int)(button.Width * 1.1);
            }
        }

        // Added by mwtoolz- Readability; Helper method for Shape Tool Button Attributes
        private void SetupShapeButton(Button button, EventHandler clickHandler)
        {	

            button.FlatAppearance.BorderColor = Color.WhiteSmoke;
            button.FlatAppearance.BorderSize = 3;
            button.FlatStyle = FlatStyle.Flat;

            button.FlatAppearance.MouseOverBackColor = Color.Transparent;
            button.FlatAppearance.MouseDownBackColor = Color.Transparent;

            button.ForeColor = Color.Transparent;
            button.UseVisualStyleBackColor = false;
            button.ImageAlign = ContentAlignment.MiddleCenter;

            button.Click += clickHandler;
            gpButtons.Controls.Add(button);
			
        }


        // Added by mwtoolz- Readability; Helper method CreateToolbarImage()
        private Bitmap CreateToolbarImage(Image resource, Button button)
        {
            Bitmap image = new Bitmap(button.Width, button.Height);

            using (Graphics g = Graphics.FromImage(image))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(resource, 0, 0, button.Width, button.Height);
            }

            return image;
        }

		        
        private void IC_Stroke(object sender, InkCollectorStrokeEventArgs e)
		{
            Debug.WriteLine($"IC_Stroke: Count={IC.Ink.Strokes.Count}, " + $"IsDrawingShape={Root.FormDisplay.IsDrawingGeometricShape}");
            // check whether it is just a dot
			Debug.WriteLine($"IC_Stroke -> PacketCount: {e.Stroke.PacketCount}");
            Debug.WriteLine($"IC_Stroke -> HasStrokeMovement: {Root.FormDisplay.HasStrokeMovement(e.Stroke)}");

            // Ignore Stroke event during erasing
            if (Root.EraserMode && HasErasedFilledShape)
            {
                Debug.WriteLine("IC_Stroke: EraserMode on filled shaped active - skipping undo snapshot.");
                return;
            }

            // Delete unwanted native strokes
            if (!Root.FormDisplay.HasStrokeMovement(e.Stroke))
            {
                Debug.WriteLine("IC_Stroke - Deleting zero-movement stroke!");

                IC.Ink.DeleteStroke(e.Stroke);
                SkipNextUndoSnapshot = true;
                Debug.WriteLine("IC_Stroke - Setting SkipNextUndoSnapshot to true!");
                return;
            }

            // Discard the unwanted native freehand stroke in ShapeMode
            if (Root.IsShapeMode && Root.FormDisplay.IsDrawingGeometricShape)
			{
                Debug.WriteLine($"IC_Stroke- Deleting Unwanted Shape Stroke.");
                IC.Ink.DeleteStroke(e.Stroke);
                Debug.WriteLine($"IC_Stroke- After delete: Count={IC.Ink.Strokes.Count}");
                return;
			}

            Debug.WriteLine($"SaveUndoStrokes called by: IC_Stroke");
            SaveUndoStrokes();
		}
		

        public void SaveUndoStrokes()
		{
            //debug
            Debug.WriteLine("--------------------------------");
            Debug.WriteLine("SaveUndoStrokes()");

            if (IC?.Ink?.Strokes == null)
            {
                Debug.WriteLine("**IC** or IC.Ink or Strokes was null.");
                return;
            }
			else
			{
                Debug.WriteLine($"Ink stroke count: {IC.Ink.Strokes.Count}");
            }
            Debug.WriteLine("--------------------------------");

            Debug.WriteLine($"Undo pointer: {Root.UndoP}");
            Debug.WriteLine($"Undo depth: {Root.UndoDepth}");

            // Undo pointer and depth management
            Root.RedoDepth = 0;
			if (Root.UndoDepth < Root.UndoStrokes.GetLength(0) - 1)
				Root.UndoDepth++;

			Root.UndoP++;
			if (Root.UndoP >= Root.UndoStrokes.GetLength(0))
				Root.UndoP = 0;

			// Existing Microsoft Ink snapshot
			if (Root.UndoStrokes[Root.UndoP] == null)
				Root.UndoStrokes[Root.UndoP] = new Ink();
			Root.UndoStrokes[Root.UndoP].DeleteStrokes();
			if (IC.Ink.Strokes.Count > 0)
				Root.UndoStrokes[Root.UndoP].AddStrokesAtRectangle(IC.Ink.Strokes, IC.Ink.Strokes.GetBoundingBox());

            //debug
            Debug.WriteLine($"Saved snapshot stroke count: {Root.UndoStrokes[Root.UndoP].Strokes.Count}");

            // Added by mwtoolz- text tool undo
			// Save text objects snapshot
            Root.UndoTexts[Root.UndoP] = Root.CloneTextObjects(Root.TextObjects);

            Debug.WriteLine($"Saved text snapshot count: {Root.UndoTexts[Root.UndoP].Count}");

        }

		// Refers to Stylus Pen & Mouse button down
		private void IC_CursorDown(object sender, InkCollectorCursorDownEventArgs e)
		{
            if (!Root.InkVisible && Root.Snapping <= 0)
			{
				Root.SetInkVisible(true);
            }

			// Added by mwtoolz
			// Skip native ink buffer preparation during geometric shape drawing, text and selectmove
			if (Root.IsShapeMode || Root.TextMode || Root.SelectMoveMode) return;

			Root.FormDisplay.ClearCanvus(Root.FormDisplay.gOneStrokeCanvus);
			Root.FormDisplay.DrawStrokes(Root.FormDisplay.gOneStrokeCanvus);
			Root.FormDisplay.DrawButtons(Root.FormDisplay.gOneStrokeCanvus, false);
		}

        // Refers only to Mouse button down
        private void IC_MouseDown(object sender, CancelMouseEventArgs e)
		{

            Debug.WriteLine($"Start MouseDown: CollectingInk={IC.CollectingInk}, " + $"Strokes={IC.Ink.Strokes.Count}");

            // Added by mwtoolz- Text tool
            // Text tool
            if (Root.TextMode)
            {
                e.Cancel = true;

                // Convert the mouse position to screen coordinates
                Point screenLocation = PointToScreen(new Point(e.X, e.Y));

                TextObject selectedText = Root.FormDisplay.GetTextObjectAt(screenLocation);

                // Create the input form if it does not exist
                if (Root.TextInputForm == null || Root.TextInputForm.IsDisposed)
                {
                    Root.TextInputForm = new FormTextInput(Root);

                    Root.TextInputForm.VisibleChanged += (s, args) =>
                    {
                        if (!Root.TextInputForm.Visible && Root.PointerMode)
                        {
                            Root.UnPointer();
                        }
                    };

					// Save committed text
                    Root.TextInputForm.TextCommitted += (text, location) =>
                    {
                        if (Root.EditingTextObject != null)
                        {
                            // Update existing text object
                            Root.EditingTextObject.Text = text;
                            Root.EditingTextObject.Color = IC?.DefaultDrawingAttributes?.Color ?? Color.Black;
                            Root.EditingTextObject = null;
                        }
                        else
                        {
							// Create a new text object
							Root.TextObjects.Add(new TextObject
							{
								Text = text,
								Location = location,
								Font = Root.DefaultTextFont,
								// Color = IC.DefaultDrawingAttributes.Color,
								Color = IC?.DefaultDrawingAttributes?.Color ?? Color.Black,
								Transparency = 0
							});
                        }

                        Root.EditingTextObject = null;
                        // Save Undo snapshot (ink + text)
                        Debug.WriteLine($"SaveUndoStrokes called by: IC_MouseDown");
                        SaveUndoStrokes();
                        // Reset this since MouseUp event is not run for committing text event
                        Debug.WriteLine("IC_MouseDown- Text committed event - Setting SkipNextUndoSnapshot to false!");
                        SkipNextUndoSnapshot = false;

                        // Redraw the canvas, including the newly committed text
                        Root.FormDisplay.ClearCanvus();
                        Root.FormDisplay.DrawStrokes();
                        Root.FormDisplay.DrawButtons(false);
                        Root.FormDisplay.UpdateFormDisplay(true);

                        Debug.WriteLine($"Text committed: {text}, Total objects: {Root.TextObjects.Count}");

                    };

                }

                // To allow input of text
                Root.Pointer();

                Root.EditingTextObject = selectedText;

                if (selectedText != null)
                {
                    // Editing existing text: retain its original colour
                    Root.TextInputForm.BeginTextInput(
                        selectedText.Location,
                        selectedText.Text,
                        IC.DefaultDrawingAttributes.Color);
                }
                else
                {
                    // New text: follow the currently selected pen colour
                    Root.TextInputForm.BeginTextInput(
                        screenLocation,
                        "",
                        IC.DefaultDrawingAttributes.Color);
                }

                return;
            }

            // Added by mwtoolz- Shape tools
            // Line, Dotted Line, ArrowLine Mode
            if (Root.LineMode || Root.DottedLineMode || Root.ArrowLineMode)
            {
                Root.FormDisplay.IsDrawingLine = true;
                Root.FormDisplay.LineStartPoint = new Point(e.X, e.Y);
                Root.FormDisplay.CurrentMousePoint = Root.FormDisplay.LineStartPoint;
                Root.FormDisplay.oldBoxValid = false;

                // CRITICAL: Prepare the background buffer (onestrokeDc / gOneStrokeCanvus) 
                // so BitBlt has a clean snapshot to restore from during the ticker loop.
                Root.FormDisplay.ClearCanvus(Root.FormDisplay.gOneStrokeCanvus);
                Root.FormDisplay.DrawStrokes(Root.FormDisplay.gOneStrokeCanvus);
                Root.FormDisplay.DrawButtons(Root.FormDisplay.gOneStrokeCanvus, false);

                // CRITICAL: Prevent gInkPlus from starting a normal freehand pencil stroke
                e.Cancel = true;
                return;
			}

			// Rectangle, RectFilled, Oval, OvalFilled Modes
			if (Root.RectMode || Root.RectFilledMode ||
				Root.OvalMode || Root.OvalFilledMode)
			{
				Root.FormDisplay.IsDrawingRectangle = Root.RectMode;
				Root.FormDisplay.IsDrawingRectFilled = Root.RectFilledMode;

                Root.FormDisplay.IsDrawingOval = Root.OvalMode;
                Root.FormDisplay.IsDrawingOvalFilled = Root.OvalFilledMode;

                Root.FormDisplay.RectStartPoint = new Point(e.X, e.Y);
				Root.FormDisplay.CurrentMousePoint = Root.FormDisplay.RectStartPoint;

				Root.FormDisplay.oldRectBoxValid = false;
                Root.FormDisplay.oldOvalBoxValid = false;

                Root.FormDisplay.ClearCanvus(Root.FormDisplay.gOneStrokeCanvus);
                Root.FormDisplay.DrawStrokes(Root.FormDisplay.gOneStrokeCanvus);
                Root.FormDisplay.DrawButtons(Root.FormDisplay.gOneStrokeCanvus, false);

				e.Cancel = true;
				return;
			}

            // Added by mwtoolz= SelectMove tool
            if (Root.SelectMoveMode)
            {
                // Selection and hit-testing will go here
                // Convert mouse position to screen coordinates
                Point screenLocation = PointToScreen(new Point(e.X, e.Y));

                // Clear previous selection
                Root.SelectedTextObject = null;
                Root.SelectedStroke = null;

				// Check text annotations first because they render above ink strokes
				Root.SelectedTextObject = Root.FormDisplay.GetTextObjectAt(screenLocation);

                // If no text was selected, check for an ink stroke
                if (Root.SelectedTextObject == null)
                {
                    Point inkLocation = new Point(e.X, e.Y);

                    IC.Renderer.PixelToInkSpace(Root.FormDisplay.gOneStrokeCanvus, ref inkLocation);
                    var hitStrokes = IC.Ink.HitTest(inkLocation, 10);
               
                    if (hitStrokes.Count > 0)
                    {
                        Root.SelectedStroke = hitStrokes[hitStrokes.Count - 1];
                    }
                    else
                    {
                        // Check the interior of filled geometric shapes
                        Root.SelectedStroke = GetFilledShapeAt(screenLocation);
                    }

                }

                // Initialise movement tracking
                IsMovingSelectedObject = Root.SelectedTextObject != null || Root.SelectedStroke != null;
                HasMovedSelectedObject = false;
                LastMoveScreenPoint = screenLocation;
                Root.FormDisplay.CurrentMousePoint = screenLocation;

                // Prevents Microsoft Ink from starting a new drawing stroke
                // Prepare the background buffer
                Root.FormDisplay.ClearCanvus(Root.FormDisplay.gOneStrokeCanvus);
                Root.FormDisplay.DrawStrokes(Root.FormDisplay.gOneStrokeCanvus);
                Root.FormDisplay.DrawButtons(Root.FormDisplay.gOneStrokeCanvus, false);
                e.Cancel = true;
                return;
            }


            // ======


            if (Root.gpPenWidthVisible)
			{
				Root.gpPenWidthVisible = false;
				Root.UponSubPanelUpdate = true;
			}

			Root.FingerInAction = true;
			if (Root.Snapping == 1)
			{
				Root.SnappingX = e.X;
				Root.SnappingY = e.Y;
				Root.SnappingRect = new Rectangle(e.X, e.Y, 0, 0);
				Root.Snapping = 2;
			}

			if (!Root.InkVisible && Root.Snapping <= 0)
			{
				Root.SetInkVisible(true);
			}

			LasteXY.X = e.X;
			LasteXY.Y = e.Y;
        
            IC.Renderer.PixelToInkSpace(Root.FormDisplay.gOneStrokeCanvus, ref LasteXY);

		}   


        public Point LasteXY;


        private void IC_MouseMove(object sender, CancelMouseEventArgs e)
		{

            // Added by mwtoolz- SelectMove tool
            // Select/Move tool
            if (Root.SelectMoveMode)
            {
                Debug.WriteLine($"SelectMove MouseMove: CollectingInk={IC.CollectingInk}, " + $"Strokes={IC.Ink.Strokes.Count}");
                // Record the latest mouse position in screen coordinates
                if (IsMovingSelectedObject)
                {
                    Root.FormDisplay.CurrentMousePoint =
                        PointToScreen(new Point(e.X, e.Y));
                }

                e.Cancel = true;
                return;
            }

            // Added by mwtoolz- Shape tools
            // New Code
            // Line, Rect, RectFilled Mode Tracking
            if (Root.IsShapeMode && Root.FormDisplay.IsDrawingGeometricShape)
			{
                Debug.WriteLine($"IsShapeMode MouseMove: CollectingInk={IC.CollectingInk}, " + $"Strokes={IC.Ink.Strokes.Count}");
                Root.FormDisplay.CurrentMousePoint = new Point(e.X, e.Y);
                e.Cancel = true;
                return;
            }

            // Text eraser tracking
            if (Root.EraserMode)
            {
                Root.FormDisplay.CurrentMousePoint =
                    PointToScreen(new Point(e.X, e.Y));
            }

            // ====

            if (LasteXY.X == 0 && LasteXY.Y == 0)
			{
				LasteXY.X = e.X;
				LasteXY.Y = e.Y;
				IC.Renderer.PixelToInkSpace(Root.FormDisplay.gOneStrokeCanvus, ref LasteXY);
			}
			Point currentxy = new Point(e.X, e.Y);
			IC.Renderer.PixelToInkSpace(Root.FormDisplay.gOneStrokeCanvus, ref currentxy);

			if (Root.Snapping == 2)
			{
				int left = Math.Min(Root.SnappingX, e.X);
				int top = Math.Min(Root.SnappingY, e.Y);
				int width = Math.Abs(Root.SnappingX - e.X);
				int height = Math.Abs(Root.SnappingY - e.Y);
				Root.SnappingRect = new Rectangle(left, top, width, height);

				if (LasteXY != currentxy)
					Root.MouseMovedUnderSnapshotDragging = true;
			}
			else if (Root.PanMode && Root.FingerInAction)
			{
				Root.Pan(currentxy.X - LasteXY.X, currentxy.Y - LasteXY.Y);
            }

			LasteXY = currentxy;
		}

		private void IC_MouseUp(object sender, CancelMouseEventArgs e)
		{

            // Added by mwtoolz- Shape tools
            // Capture and reset the flag for this mouse action.
            bool skipThisUndoSnapshot = SkipNextUndoSnapshot;
            SkipNextUndoSnapshot = false;
            Debug.WriteLine($"IC_MouseUp: skipThisUndoSnapshot = {skipThisUndoSnapshot}");
            Debug.WriteLine("IC_MouseUp: Setting SkipNextUndoSnapshot to false!");

            // Filled-shape eraser undo
            if (Root.EraserMode && HasErasedFilledShape)
            {
                Debug.WriteLine($"SaveUndoStrokes called by: IC_MouseUp- HasErasedFilledShape");
                SaveUndoStrokes();
                HasErasedFilledShape = false;
            }

            // Added by mwtoolz- SelectMove tool
            if (Root.SelectMoveMode)
            {
                Debug.WriteLine($"SelectMove MouseUp: CollectingInk={IC.CollectingInk}, " +
                    $"Strokes={IC.Ink.Strokes.Count}");

                // Save undo snapshot after completing the movement
                if (HasMovedSelectedObject)
                {
                    Debug.WriteLine($"SaveUndoStrokes called by: IC_MouseUp- SelectMoveMode");
                    SaveUndoStrokes();
                }

                IsMovingSelectedObject = false;
                HasMovedSelectedObject = false;

                e.Cancel = true;
                return;
            }


            // ===== LINE / DOTTED LINE / ARROW LINE TOOL - CREATE FINAL STROKE =====
            if ((Root.LineMode || Root.DottedLineMode || Root.ArrowLineMode) &&
                Root.FormDisplay.IsDrawingLine)
            {
                // 1. Capture the endpoints before resetting drawing state
                Point startPoint = Root.FormDisplay.LineStartPoint;
                Point endPoint = Root.FormDisplay.CurrentMousePoint;

                Root.FormDisplay.ResetLineDrawingState();

                // 2. Create the permanent stroke(s)
                if (Root.DottedLineMode)
                {
                    CreateDottedLine(startPoint, endPoint);
                }
                else if (Root.ArrowLineMode)
				{
                    CreateArrowLine(startPoint, endPoint);
                }
				else
				{
					Point p1 = startPoint;
					Point p2 = endPoint;

					IC.Renderer.PixelToInkSpace(
						Root.FormDisplay.gOneStrokeCanvus, ref p1);

					IC.Renderer.PixelToInkSpace(
						Root.FormDisplay.gOneStrokeCanvus, ref p2);

					Point[] points = { p1, p2 };

					Stroke lineStroke = IC.Ink.CreateStroke(points);

					if (Root.CurrentPen >= 0 && Root.CurrentPen < Root.PenAttr.Length)
						lineStroke.DrawingAttributes = Root.PenAttr[Root.CurrentPen].Clone();
					else
						lineStroke.DrawingAttributes = IC.DefaultDrawingAttributes.Clone();
				}

                // 3. Save undo history and refresh display
                
                if (skipThisUndoSnapshot)
                {
                    Debug.WriteLine($"SKIPPING SaveUndoStrokes in: IC_MouseUp- Line, Dotted, Arrow");
                }
                else
                {
                    Debug.WriteLine($"SaveUndoStrokes called by: IC_MouseUp- Line, Dotted, Arrow");
                    SaveUndoStrokes();
                }

                // SaveUndoStrokes();

                Root.FormDisplay.ClearCanvus();
                Root.FormDisplay.DrawStrokes();
                Root.FormDisplay.DrawButtons(true);
                Root.FormDisplay.UpdateFormDisplay(true);

                e.Cancel = true;
                return;
            }
            // ===== END LINE / DOTTED LINE TOOL =====	

            // ===== RECTANGLE & RECT FILLED TOOL - CREATE FINAL STROKE =====
            if ((Root.RectMode && Root.FormDisplay.IsDrawingRectangle) ||
				(Root.RectFilledMode && Root.FormDisplay.IsDrawingRectFilled))
            {
                // Determine if this specific shape is filled based on which mode is active
                bool isFilled = Root.RectFilledMode;

				if (!isFilled) 
				{ 
					Root.FormDisplay.ResetRectDrawingState();
				}
				else
				{
                    Root.FormDisplay.ResetRectFilledDrawingState();
                }				

                // 1. Calculate rectangle bounds in pixels (handles any drag direction)
                int rectX = Math.Min(Root.FormDisplay.RectStartPoint.X, Root.FormDisplay.CurrentMousePoint.X);
                int rectY = Math.Min(Root.FormDisplay.RectStartPoint.Y, Root.FormDisplay.CurrentMousePoint.Y);
                int rectWidth = Math.Abs(Root.FormDisplay.CurrentMousePoint.X - Root.FormDisplay.RectStartPoint.X);
                int rectHeight = Math.Abs(Root.FormDisplay.CurrentMousePoint.Y - Root.FormDisplay.RectStartPoint.Y);

                // Define the 4 corners + 1 to close the rectangle loop
                Point p1 = new Point(rectX, rectY);                          // Top-Left
                Point p2 = new Point(rectX + rectWidth, rectY);              // Top-Right
                Point p3 = new Point(rectX + rectWidth, rectY + rectHeight); // Bottom-Right
                Point p4 = new Point(rectX, rectY + rectHeight);             // Bottom-Left
                Point p5 = new Point(rectX, rectY);                          // Back to Top-Left to close

                // 2. Convert pixel points to ink space coordinates
                IC.Renderer.PixelToInkSpace(Root.FormDisplay.gOneStrokeCanvus, ref p1);
                IC.Renderer.PixelToInkSpace(Root.FormDisplay.gOneStrokeCanvus, ref p2);
                IC.Renderer.PixelToInkSpace(Root.FormDisplay.gOneStrokeCanvus, ref p3);
                IC.Renderer.PixelToInkSpace(Root.FormDisplay.gOneStrokeCanvus, ref p4);
                IC.Renderer.PixelToInkSpace(Root.FormDisplay.gOneStrokeCanvus, ref p5);

                // 3. Create the permanent Microsoft.Ink stroke using the 5 points
                Point[] points = new Point[] { p1, p2, p3, p4, p5 };
                Stroke rectStroke = IC.Ink.CreateStroke(points);           

                // 5. Apply fill property ONLY if it is the RectFilled mode
                if (isFilled)
                {                   
                    rectStroke.ExtendedProperties.Add(Root.FilledShapeGuid, true);
                }

                // 4. Apply current pen attributes
                if (Root.CurrentPen >= 0 && Root.CurrentPen < Root.PenAttr.Length)
                {
                    rectStroke.DrawingAttributes = Root.PenAttr[Root.CurrentPen].Clone();
                }
                else
                {
                    rectStroke.DrawingAttributes = IC.DefaultDrawingAttributes.Clone();
                }


                // 6. Save to undo history and refresh the display cleanly
                
                if (skipThisUndoSnapshot)
                {
                    Debug.WriteLine($"SKIPPING SaveUndoStrokes in: IC_MouseUp- Rect, RectFilled");
                }
                else
                {
                    Debug.WriteLine($"SaveUndoStrokes called by: IC_MouseUp- Rect, RectFilled");
                    SaveUndoStrokes();
                }
                // SaveUndoStrokes();

                Root.FormDisplay.ClearCanvus();
                Root.FormDisplay.DrawStrokes();
                Root.FormDisplay.DrawButtons(true);
                Root.FormDisplay.UpdateFormDisplay(true);

                e.Cancel = true;
                return;
            }
            // ===== END RECTANGLE & RECT FILLED TOOL =====


            // ===== OVAL & OVAL FILLED TOOL - CREATE FINAL STROKE =====
            if ((Root.OvalMode && Root.FormDisplay.IsDrawingOval) ||
                (Root.OvalFilledMode && Root.FormDisplay.IsDrawingOvalFilled))
            {
                // Determine whether this oval is filled
                bool isFilled = Root.OvalFilledMode;
				
                if (!isFilled)
                {
                    Root.FormDisplay.ResetOvalDrawingState();
                }
                else
                {
                    Root.FormDisplay.ResetOvalFilledDrawingState();
                }
				
                // 1. Calculate oval bounds in pixels
                int ovalX = Math.Min(Root.FormDisplay.RectStartPoint.X,
                                     Root.FormDisplay.CurrentMousePoint.X);

                int ovalY = Math.Min(Root.FormDisplay.RectStartPoint.Y,
                                     Root.FormDisplay.CurrentMousePoint.Y);

                int ovalWidth = Math.Abs(Root.FormDisplay.CurrentMousePoint.X -
                                         Root.FormDisplay.RectStartPoint.X);

                int ovalHeight = Math.Abs(Root.FormDisplay.CurrentMousePoint.Y -
                                          Root.FormDisplay.RectStartPoint.Y);

                // Ignore clicks without sufficient movement to create an oval
                if (ovalWidth == 0 || ovalHeight == 0)
                {
                    e.Cancel = true;
                    return;
                }


                // 2. Generate points along the ellipse circumference
                int segments = 100;
                Point[] points = new Point[segments + 1];

                double centerX = ovalX + ovalWidth / 2.0;
                double centerY = ovalY + ovalHeight / 2.0;

                double radiusX = ovalWidth / 2.0;
                double radiusY = ovalHeight / 2.0;

                for (int i = 0; i <= segments; i++)
                {
                    double angle = 2.0 * Math.PI * i / segments;

                    points[i] = new Point(
                        (int)Math.Round(centerX + radiusX * Math.Cos(angle)),
                        (int)Math.Round(centerY + radiusY * Math.Sin(angle))
                    );
                }

                // 3. Convert pixel coordinates to Ink space
                for (int i = 0; i < points.Length; i++)
                {
                    IC.Renderer.PixelToInkSpace(
                        Root.FormDisplay.gOneStrokeCanvus,
                        ref points[i]);
                }

                // 4. Create permanent Microsoft Ink stroke
                Stroke ovalStroke = IC.Ink.CreateStroke(points);

                // 5. Apply fill property ONLY for OvalFilled mode
                if (isFilled)
                {
                    ovalStroke.ExtendedProperties.Add(Root.FilledShapeGuid, true);
                }

                // 6. Apply current pen attributes
                if (Root.CurrentPen >= 0 && Root.CurrentPen < Root.PenAttr.Length)
                {
                    ovalStroke.DrawingAttributes =
                        Root.PenAttr[Root.CurrentPen].Clone();
                }
                else
                {
                    ovalStroke.DrawingAttributes =
                        IC.DefaultDrawingAttributes.Clone();
                }

                // 7. Save undo history and refresh display
                
                if (skipThisUndoSnapshot)
                {
                    Debug.WriteLine($"SKIPPING SaveUndoStrokes in: IC_MouseUp- Oval, OvalFilled");
                }
                else
                {
                    Debug.WriteLine($"SaveUndoStrokes called by: IC_MouseUp- Oval, OvalFilled");
                    SaveUndoStrokes();
                }
                // SaveUndoStrokes();

                Root.FormDisplay.ClearCanvus();
                Root.FormDisplay.DrawStrokes();
                Root.FormDisplay.DrawButtons(true);
                Root.FormDisplay.UpdateFormDisplay(true);

				// debug
				/*
                if (!isFilled)
                {
                    Root.FormDisplay.ResetOvalDrawingState();
                }
                else
                {
                    Root.FormDisplay.ResetOvalFilledDrawingState();
                }
				*/
                e.Cancel = true;
                return;
            }
            // ===== END OVAL & OVAL FILLED TOOL =====



            Root.FingerInAction = false;
			if (Root.Snapping == 2)
			{
				int left = Math.Min(Root.SnappingX, e.X);
				int top = Math.Min(Root.SnappingY, e.Y);
				int width = Math.Abs(Root.SnappingX - e.X);
				int height = Math.Abs(Root.SnappingY - e.Y);
				if (width < 5 || height < 5)
				{
					left = 0;
					top = 0;
					width = this.Width;
					height = this.Height;
				}
				Root.SnappingRect = new Rectangle(left + this.Left, top + this.Top, width, height);
				Root.UponTakingSnap = true;
				ExitSnapping();
			}
			else if (Root.PanMode)
			{
                Debug.WriteLine($"SaveUndoStrokes called by: IC_MouseUp- PanMode");
                SaveUndoStrokes();
			}
			else
			{
				Root.UponAllDrawingUpdate = true;
			}
		}

		private void IC_CursorInRange(object sender, InkCollectorCursorInRangeEventArgs e)
		{
			if (e.Cursor.Inverted && Root.CurrentPen != -1)
			{
				EnterEraserMode(true);			
			}
			else if (!e.Cursor.Inverted && Root.CurrentPen != -1)
			{
				EnterEraserMode(false);
			}
		}

        // Added by mwtoolz- Shape tools
        // ===
        // Dotted Line
        private void CreateDottedLine(Point startPixel, Point endPixel)
        {
            // Get the current pen attributes
            Microsoft.Ink.DrawingAttributes attr;

            if (Root.CurrentPen >= 0 && Root.CurrentPen < Root.PenAttr.Length)
                attr = Root.PenAttr[Root.CurrentPen].Clone();
            else
                attr = IC.DefaultDrawingAttributes.Clone();

            // Avoid zero-length lines
            if (startPixel == endPixel)
                return;

            // Convert endpoints from pixels to Ink Space
            Point p1 = startPixel;
            Point p2 = endPixel;

            IC.Renderer.PixelToInkSpace(
                Root.FormDisplay.gOneStrokeCanvus, ref p1);

            IC.Renderer.PixelToInkSpace(
                Root.FormDisplay.gOneStrokeCanvus, ref p2);

            // Create one Ink stroke representing the entire dotted line
            Point[] points = { p1, p2 };

            Stroke dottedStroke = IC.Ink.CreateStroke(points);

            // Apply drawing attributes
            dottedStroke.DrawingAttributes = attr.Clone();

            // Identify this stroke as a dotted line
            dottedStroke.ExtendedProperties.Add(
                Root.DottedLineGuid, true);
        }

        // ArrowLine
        private void CreateArrowLine(Point start, Point end)
        {
            Point p1 = start;
            Point p2 = end;

            IC.Renderer.PixelToInkSpace(
                Root.FormDisplay.gOneStrokeCanvus, ref p1);

            IC.Renderer.PixelToInkSpace(
                Root.FormDisplay.gOneStrokeCanvus, ref p2);

            Point[] points = { p1, p2 };

            Stroke arrowStroke = IC.Ink.CreateStroke(points);

            if (Root.CurrentPen >= 0 && Root.CurrentPen < Root.PenAttr.Length)
                arrowStroke.DrawingAttributes = Root.PenAttr[Root.CurrentPen].Clone();
            else
                arrowStroke.DrawingAttributes = IC.DefaultDrawingAttributes.Clone();

            arrowStroke.ExtendedProperties.Add(Root.ArrowLineGuid, true);
        }
        
        // Added by mwtoolz- SelectMove tool
        public Stroke GetFilledShapeAt(Point screenLocation)
        {
            Point clickLocation = PointToClient(screenLocation);

			// Old code
			//foreach (Stroke stroke in IC.Ink.Strokes)
			//{

			// Search in reverse order so the topmost shape is checked first
			for (int i = IC.Ink.Strokes.Count - 1; i >= 0; i--)
			{
				Stroke stroke = IC.Ink.Strokes[i];

				if (!stroke.ExtendedProperties.DoesPropertyExist(Root.FilledShapeGuid))
                    continue;

                // Get the shape's points in Ink Space
                Point[] inkPoints = stroke.GetPoints();
                Point[] screenPoints = (Point[])inkPoints.Clone();

                // Convert to pixel coordinates
                IC.Renderer.InkSpaceToPixel(Root.FormDisplay.gOneStrokeCanvus, ref screenPoints);

                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddPolygon(screenPoints);

                    if (path.IsVisible(clickLocation))
                        return stroke;
                }
            }

            return null;
        }

        public bool UpdateSelectedObjectPosition(Point currentScreenPoint)
        {
            if (!IsMovingSelectedObject)
                return false;

            int deltaX = currentScreenPoint.X - LastMoveScreenPoint.X;
            int deltaY = currentScreenPoint.Y - LastMoveScreenPoint.Y;

            if (deltaX == 0 && deltaY == 0)
                return false;

            // Move selected text annotation
            if (Root.SelectedTextObject != null)
            {
                Root.SelectedTextObject.Location = new Point(
                    Root.SelectedTextObject.Location.X + deltaX,
                    Root.SelectedTextObject.Location.Y + deltaY);
            }
            // Move selected ink stroke or geometric shape
            else if (Root.SelectedStroke != null)
            {
                Point previousPoint = PointToClient(LastMoveScreenPoint);
                Point currentPoint = PointToClient(currentScreenPoint);

                IC.Renderer.PixelToInkSpace(
                    Root.FormDisplay.gOneStrokeCanvus, ref previousPoint);

                IC.Renderer.PixelToInkSpace(
                    Root.FormDisplay.gOneStrokeCanvus, ref currentPoint);

                int inkDeltaX = currentPoint.X - previousPoint.X;
                int inkDeltaY = currentPoint.Y - previousPoint.Y;

                Root.SelectedStroke.Move(inkDeltaX, inkDeltaY);
            }
            else
            {
                return false;
            }

            HasMovedSelectedObject = true;
            LastMoveScreenPoint = currentScreenPoint;

            return true;
        }

        // ===

        public void ToTransparent()
		{
			UInt32 dwExStyle = GetWindowLong(this.Handle, -20);
			SetWindowLong(this.Handle, -20, dwExStyle | 0x00080000);
			SetLayeredWindowAttributes(this.Handle, 0x00FFFFFF, 1, 0x2);
		}

		public void ToTopMost()
		{
			SetWindowPos(this.Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x0002 | 0x0001 | 0x0020);
		}

		public void ToThrough()
		{
			// Comment by mwtoolz; -20 = GWL_EXSTYLE (Windows Extended styles)
			UInt32 dwExStyle = GetWindowLong(this.Handle, -20);

            //SetWindowLong(this.Handle, -20, dwExStyle | 0x00080000);
            //SetWindowPos(this.Handle, (IntPtr)0, 0, 0, 0, 0, 0x0002 | 0x0001 | 0x0004 | 0x0010 | 0x0020);
            //SetLayeredWindowAttributes(this.Handle, 0x00FFFFFF, 1, 0x2);
            //SetWindowPos(this.Handle, (IntPtr)(1), 0, 0, 0, 0, 0x0002 | 0x0001 | 0x0010 | 0x0020);

            // Comment by mwtoolz; 0x00080000 = WS_EX_LAYERED; Makes the window a layered window
            SetWindowLong(this.Handle, -20, dwExStyle | 0x00080000 | 0x00000020);
			
		}

		public void ToUnThrough()
		{
			UInt32 dwExStyle = GetWindowLong(this.Handle, -20);
			//SetWindowLong(this.Handle, -20, (uint)(dwExStyle & ~0x00080000 & ~0x0020));
			SetWindowLong(this.Handle, -20, (uint)(dwExStyle & ~0x0020));
			//SetWindowPos(this.Handle, (IntPtr)(-2), 0, 0, 0, 0, 0x0002 | 0x0001 | 0x0010 | 0x0020);

			//dwExStyle = GetWindowLong(this.Handle, -20);
			//SetWindowLong(this.Handle, -20, dwExStyle | 0x00080000);
			//SetLayeredWindowAttributes(this.Handle, 0x00FFFFFF, 1, 0x2);
			//SetWindowPos(this.Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x0002 | 0x0001 | 0x0020);
		}

		public void EnterEraserMode(bool enter)
		{
			int exceptiontick = 0;
			bool exc;
			do
			{
				exceptiontick++;
				exc = false;
				try
				{					
                    if (enter)
					{
                        IC.EditingMode = InkOverlayEditingMode.Delete;
                        Root.EraserMode = true;
					}
					else
					{
						IC.EditingMode = InkOverlayEditingMode.Ink;
						Root.EraserMode = false;
					}
				}
				catch
				{
					Thread.Sleep(50);
					exc = true;
				}
			}
			while (exc && exceptiontick < 3);
		}

		public void SelectPen(int pen)
		{

            // Added by mwtoolz- Shape tools
            // Reset all existing tool states and toolbar images
            ResetShapeToolsMode();
            ResetGeneralToolsMode();

			// SelectMove tool
			if (pen == Root.Tool.SelectMove)
			{
				btSelectMove.Image = image_select_move_act;
				Root.SelectMoveMode = true;
				// Workaround to prevent ink collection
                SetInkInputRectangle(new Rectangle(0, 0, 1, 1));
            }

			// Text tool
			else if (pen == Root.Tool.Text)
			{
				btText.Image = image_text_act;
				Root.TextMode = true;
                SetCanvasCursor();
                // Workaround to prevent ink collection
                SetInkInputRectangle(new Rectangle(0, 0, 1, 1));
            }

            // Oval Filled Tool
            else if (pen == Root.Tool.FilledOval)
            {
                btOvalFilled.Image = image_oval_filled_act;
                Root.OvalFilledMode = true;
                SetCanvasCursor();
                SetFullInputArea();
            }

            // Oval Tool
            else if (pen == Root.Tool.Oval)
			{
                btOval.Image = image_oval_act;
				Root.OvalMode = true;
                SetCanvasCursor();
                SetFullInputArea();
            }

			// Arrow Line Tool
			else if (pen == Root.Tool.ArrowLine)
			{
				btArrowLine.Image = image_arrowline_act;
				Root.ArrowLineMode = true;

				// Set Cursor
				SetCanvasCursor();

				// Keep FULL input area so we still receive mouse events
				SetFullInputArea();
			}

			// Dotted Line Tool
			else if (pen == Root.Tool.DottedLine)
			{
				btDottedLine.Image = image_dottedline_act;
				Root.DottedLineMode = true;

				// Set Cursor
				SetCanvasCursor();

				// Keep FULL input area so we still receive mouse events
				SetFullInputArea();
			}

			// Rect Filled tool
			else if (pen == Root.Tool.FilledRect)
			{
				// Activate RectFilled Mode
				btRectFilled.Image = image_rect_filled_act;
				Root.RectFilledMode = true;

				// Set Cursor
				SetCanvasCursor();

				// Keep FULL input area so we still receive mouse events
				SetFullInputArea();

			}

			// Rectangle tool
			else if (pen == Root.Tool.Rectangle)
			{
				// Activate Rectangle mode
				btRect.Image = image_rect_act;
				Root.RectMode = true;

				// Set Cursor
				SetCanvasCursor();

				// Keep FULL input area so we still receive mouse events
				SetFullInputArea();

			}

			// Line tool
			else if (pen == Root.Tool.Line)
			{
				// Activate Line tool
				btLine.Image = image_line_act;
				Root.LineMode = true;

				// Set Cursor
				SetCanvasCursor();

				// Keep FULL input area so we still receive mouse events
				SetFullInputArea();
			}

			// ==== END OF LINE TOOL ====

			// -3=pan, -2=pointer, -1=eraser, 0+=pens	
			else if (pen == Root.Tool.Pan)
			{
				// Activate Pan tool
				btPan.Image = image_pan_act;
				Root.PanMode = true;

				SetInkInputRectangle(new Rectangle(0, 0, 1, 1));

			}
			else if (pen == Root.Tool.Pointer)
			{
				// Activate Pointer tool
				btPointer.Image = image_pointer_act;
				Root.Pointer();
			}
			else if (pen == Root.Tool.Eraser)
			{

                // Modified by mwtoolz
                this.Cursor = System.Windows.Forms.Cursors.Default;

                // Activate Eraser tool
                btEraser.Image = image_eraser_act;
				EnterEraserMode(true);

				// Modified by mwtoolz- set cursor
				// Set Cursor
				SetCanvasCursor();
				// Eraser mode require this
                SetFullInputArea();

            }
			else if (pen >= 0)
			{
				if (this.Cursor != System.Windows.Forms.Cursors.Default) this.Cursor = System.Windows.Forms.Cursors.Default;

				IC.DefaultDrawingAttributes = Root.PenAttr[pen].Clone();
				if (Root.PenWidthEnabled) IC.DefaultDrawingAttributes.Width = Root.GlobalPenWidth;

				// Activate Selected Pen tool
				btPen[pen].Image = image_pen_act[pen];

				// Modified by mwtoolz- cursor
				// Set Cursor
				SetCanvasCursor();
				SetFullInputArea();

			}

			Root.CurrentPen = pen;

			if (Root.gpPenWidthVisible)
			{
				Root.gpPenWidthVisible = false;
				Root.UponSubPanelUpdate = true;
			}
			else Root.UponButtonsUpdate |= 0x2;

			if (pen != Root.Tool.Pointer) Root.LastPen = pen;
		}

		public void RetreatAndExit()
		{
			ToThrough();
			Root.ClearInk();
            Debug.WriteLine($"SaveUndoStrokes called by: RetreatAndExit");
            SaveUndoStrokes();
			Root.SaveOptions("config.ini");
			Root.gpPenWidthVisible = false;

			LastTickTime = DateTime.Now;
			ButtonsEntering = -9;
		}

		private void Form1_Load(object sender, EventArgs e)
		{
		}

		public void btDock_Click(object sender, EventArgs e)
		{
			if (ToolbarMoved)
			{
				ToolbarMoved = false;
				return;
			}

			LastTickTime = DateTime.Now;
			if (!Root.Docked) Root.Dock();
			else Root.UnDock();
		}

		public void btPointer_Click(object sender, EventArgs e)
		{
			if (ToolbarMoved)
			{
				ToolbarMoved = false;
				return;
			}

			SelectPen(Root.Tool.Pointer);
		}


		private void btPenWidth_Click(object sender, EventArgs e)
		{
			if (ToolbarMoved)
			{
				ToolbarMoved = false;
				return;
			}

			if (Root.PointerMode)
				return;

			Root.gpPenWidthVisible = !Root.gpPenWidthVisible;
			if (Root.gpPenWidthVisible)
				Root.UponButtonsUpdate |= 0x2;
			else
				Root.UponSubPanelUpdate = true;
		}

        // Added by mwtoolz- Shape tools
		// == Line tool ==
        private void btLine_Click(object sender, EventArgs e)
        {
            SelectPen(Root.Tool.Line); 
        }
		// Dotted Line 
		private void btDottedLine_Click(object sender, EventArgs e)
        {
            SelectPen(Root.Tool.DottedLine); 
        }
		// Arrow Line
		private void btArrowLine_Click(object sender, EventArgs e)
		{
			SelectPen(Root.Tool.ArrowLine);
		}
        // == Rectangle tool ==
        private void btRect_Click(object sender, EventArgs e)
        {
            SelectPen(Root.Tool.Rectangle);  
        }
        // == Rect_Filled tool
        private void btRectFilled_Click(object sender, EventArgs e)
        {
            SelectPen(Root.Tool.FilledRect);   
        }
        // == Oval tool ==
        private void btOval_Click(object sender, EventArgs e)
        {
            SelectPen(Root.Tool.Oval);   
        }
        // == Oval Filled tool ==
        private void btOvalFilled_Click(object sender, EventArgs e)
        {
            SelectPen(Root.Tool.FilledOval);
        }
		// == Text tool ==
		private void btText_Click(object sender, EventArgs e)
		{
			SelectPen(Root.Tool.Text);
		}
		// == SelectMove tool ==
		private void btSelectMove_Click(object sender, EventArgs e)
		{
			SelectPen(Root.Tool.SelectMove);
		}


        //==

        public void btSnap_Click(object sender, EventArgs e)
		{
			if (ToolbarMoved)
			{
				ToolbarMoved = false;
				return;
			}

			if (Root.Snapping > 0)
				return;

			cursorsnap = new System.Windows.Forms.Cursor(gInkPlus.Properties.Resources.cursorsnap.Handle);
			this.Cursor = cursorsnap;

			Root.gpPenWidthVisible = false;

            // Added by mwtoolz- Cancel any active shape drawing mode
            ResetShapeToolsMode();

            // Added by mwtoolz           
            SetInkInputRectangle(new Rectangle(0, 0, 1, 1));   

            Root.SnappingX = -1;
			Root.SnappingY = -1;
			Root.SnappingRect = new Rectangle(0, 0, 0, 0);
			Root.Snapping = 1;
			ButtonsEntering = -2;
			Root.UnPointer();
		}

		public void ExitSnapping()
		{

			SetFullInputArea();

            Root.SnappingX = -1;
			Root.SnappingY = -1;
			Root.Snapping = -60;
			ButtonsEntering = 1;
			Root.SelectPen(Root.CurrentPen);

			this.Cursor = System.Windows.Forms.Cursors.Default;
		}

		public void btStop_Click(object sender, EventArgs e)
		{
			if (ToolbarMoved)
			{
				ToolbarMoved = false;
				return;
			}

			RetreatAndExit();
		}

		DateTime LastTickTime;
		bool[] LastPenStatus = new bool[10];
		bool LastEraserStatus = false;
		bool LastVisibleStatus = false;
		bool LastPointerStatus = false;
		bool LastPanStatus = false;
		bool LastUndoStatus = false;
		bool LastRedoStatus = false;
		bool LastSnapStatus = false;
		bool LastClearStatus = false;

        // Added  by mwtoolz- Hotkeys       
		// ===
        bool LastLineStatus = false;
        bool LastDottedLineStatus = false;
        bool LastArrowLineStatus = false;
        bool LastRectangleStatus = false;
        bool LastFilledRectangleStatus = false;
        bool LastOvalStatus = false;
        bool LastFilledOvalStatus = false;
		bool LastTextStatus = false;
		bool LastSelectMoveStatus = false;


		//===

		private void gpPenWidth_MouseDown(object sender, MouseEventArgs e)
		{
			gpPenWidth_MouseOn = true;
		}

		private void gpPenWidth_MouseMove(object sender, MouseEventArgs e)
		{
			if (gpPenWidth_MouseOn)
			{
				if (e.X < 10 || gpPenWidth.Width - e.X < 10)
					return;

				Root.GlobalPenWidth = e.X * e.X / 30;
				pboxPenWidthIndicator.Left = e.X - pboxPenWidthIndicator.Width / 2;
				IC.DefaultDrawingAttributes.Width = Root.GlobalPenWidth;
				Root.UponButtonsUpdate |= 0x2;
			}
		}

		private void gpPenWidth_MouseUp(object sender, MouseEventArgs e)
		{
			if (e.X >= 10 && gpPenWidth.Width - e.X >= 10)
			{
				Root.GlobalPenWidth = e.X * e.X / 30;
				pboxPenWidthIndicator.Left = e.X - pboxPenWidthIndicator.Width / 2;
				IC.DefaultDrawingAttributes.Width = Root.GlobalPenWidth;
			}

			if (Root.CanvasCursor == 1)
				SetPenTipCursor();

			Root.gpPenWidthVisible = false;
			Root.UponSubPanelUpdate = true;
			gpPenWidth_MouseOn = false;
		}

		private void pboxPenWidthIndicator_MouseDown(object sender, MouseEventArgs e)
		{
			gpPenWidth_MouseOn = true;
		}

		private void pboxPenWidthIndicator_MouseMove(object sender, MouseEventArgs e)
		{
			if (gpPenWidth_MouseOn)
			{
				int x = e.X + pboxPenWidthIndicator.Left;
				if (x < 10 || gpPenWidth.Width - x < 10)
					return;

				Root.GlobalPenWidth = x * x / 30;
				pboxPenWidthIndicator.Left = x - pboxPenWidthIndicator.Width / 2;
				IC.DefaultDrawingAttributes.Width = Root.GlobalPenWidth;
				Root.UponButtonsUpdate |= 0x2;
			}
		}

		private void pboxPenWidthIndicator_MouseUp(object sender, MouseEventArgs e)
		{
			if (Root.CanvasCursor == 1)
				SetPenTipCursor();

			Root.gpPenWidthVisible = false;
			Root.UponSubPanelUpdate = true;
			gpPenWidth_MouseOn = false;
		}

		// Added by mwtoolz- Cursor
		private void SetCanvasCursor()
		{
            if (Root.CanvasCursor == 0)
            {
                cursorred = new System.Windows.Forms.Cursor(
                    gInkPlus.Properties.Resources.cursorred.Handle);

                IC.Cursor = cursorred;
            }
            else if (Root.CanvasCursor == 1)
            {
                SetPenTipCursor();
            }
        }

		private void SetPenTipCursor()
		{
			Bitmap bitmaptip = (Bitmap)(gInkPlus.Properties.Resources._null).Clone();
			Graphics g = Graphics.FromImage(bitmaptip);
			DrawingAttributes dda = IC.DefaultDrawingAttributes;
			Brush cbrush;
			Point widt;
			if (!Root.EraserMode)
			{
				cbrush = new SolidBrush(IC.DefaultDrawingAttributes.Color);
				//Brush cbrush = new SolidBrush(Color.FromArgb(255 - dda.Transparency, dda.Color.R, dda.Color.G, dda.Color.B));
				widt = new Point((int)IC.DefaultDrawingAttributes.Width, 0);
			}
			else
			{
				cbrush = new SolidBrush(Color.Black);
				widt = new Point(60, 0);
			}
			IC.Renderer.InkSpaceToPixel(IC.Handle, ref widt);

			IntPtr screenDc = GetDC(IntPtr.Zero);
			const int VERTRES = 10;
			const int DESKTOPVERTRES = 117;
			int LogicalScreenHeight = GetDeviceCaps(screenDc, VERTRES);
			int PhysicalScreenHeight = GetDeviceCaps(screenDc, DESKTOPVERTRES);
			float ScreenScalingFactor = (float)PhysicalScreenHeight / (float)LogicalScreenHeight;
			ReleaseDC(IntPtr.Zero, screenDc);

			int dia = Math.Max((int)(widt.X * ScreenScalingFactor), 2);
			g.FillEllipse(cbrush, 64 - dia / 2, 64 - dia / 2, dia, dia);
			if (dia <= 5)
			{
				Pen cpen = new Pen(Color.FromArgb(50, 128, 128, 128), 2);
				dia += 6;
				g.DrawEllipse(cpen, 64 - dia / 2, 64 - dia / 2, dia, dia);
			}
			IC.Cursor = new System.Windows.Forms.Cursor(bitmaptip.GetHicon());
			
		}

		short LastESCStatus = 0;
		private void tiSlide_Tick(object sender, EventArgs e)
		{
			// ignore the first tick
			if (LastTickTime.Year == 1987)
			{
				LastTickTime = DateTime.Now;
				return;
			}

			int aimedleft = gpButtonsLeft;
			if (ButtonsEntering == -9)
			{
				aimedleft = gpButtonsLeft + gpButtonsWidth;
			}
			else if (ButtonsEntering < 0)
			{
				if (Root.Snapping > 0)
					aimedleft = gpButtonsLeft + gpButtonsWidth + 0;
				else if (Root.Docked)
					aimedleft = gpButtonsLeft + gpButtonsWidth - btDock.Right;
			}
			else if (ButtonsEntering > 0)
			{
				if (Root.Docked)
					aimedleft = gpButtonsLeft + gpButtonsWidth - btDock.Right;
				else
					aimedleft = gpButtonsLeft;
			}
			else if (ButtonsEntering == 0)
			{
				aimedleft = gpButtons.Left; // stay at current location
			}

			if (gpButtons.Left > aimedleft)
			{
				float dleft = gpButtons.Left - aimedleft;
				dleft /= 70;
				if (dleft > 8) dleft = 8;
				dleft *= (float)(DateTime.Now - LastTickTime).TotalMilliseconds;
				if (dleft > 120) dleft = 230;
				if (dleft < 1) dleft = 1;
				gpButtons.Left -= (int)dleft;
				LastTickTime = DateTime.Now;
				if (gpButtons.Left < aimedleft)
				{
					gpButtons.Left = aimedleft;
				}
				gpButtons.Width = Math.Max(gpButtonsWidth - (gpButtons.Left - gpButtonsLeft), btDock.Width);
				Root.UponButtonsUpdate |= 0x1;
			}
			else if (gpButtons.Left < aimedleft)
			{
				float dleft = aimedleft - gpButtons.Left;
				dleft /= 70;
				if (dleft > 8) dleft = 8;
				// fast exiting when not docked
				if (ButtonsEntering == -9 && !Root.Docked)
					dleft = 8;
				dleft *= (float)(DateTime.Now - LastTickTime).TotalMilliseconds;
				if (dleft > 120) dleft = 120;
				if (dleft < 1) dleft = 1;
				// fast exiting when docked
				if (ButtonsEntering == -9 && dleft == 1)
					dleft = 2;
				gpButtons.Left += (int)dleft;
				LastTickTime = DateTime.Now;
				if (gpButtons.Left > aimedleft)
				{
					gpButtons.Left = aimedleft;
				}
				gpButtons.Width = Math.Max(gpButtonsWidth - (gpButtons.Left - gpButtonsLeft), btDock.Width);
				Root.UponButtonsUpdate |= 0x1;
				Root.UponButtonsUpdate |= 0x4;
			}

			if (ButtonsEntering == -9 && gpButtons.Left == aimedleft)
			{
				tiSlide.Enabled = false;
				Root.StopInk();
				return;
			}
			else if (ButtonsEntering < 0)
			{
				
                // Debug.WriteLine($"Toolbar closing: ButtonsEntering={ButtonsEntering}, gpButtons.Left={gpButtons.Left}");
                // This sets condition in timer_tick and DrawStrokes() gets called repeatedly when toolbar is closed.                
                Root.UponAllDrawingUpdate = true;
				Root.UponButtonsUpdate = 0;
				
            }
			if (gpButtons.Left == aimedleft)
			{
				ButtonsEntering = 0;
			}

			if (!Root.PointerMode && !this.TopMost)
				ToTopMost();

			// gpPenWidth status

			if (Root.gpPenWidthVisible != gpPenWidth.Visible)
				gpPenWidth.Visible = Root.gpPenWidthVisible;

			// hotkeys

			const int VK_LCONTROL = 0xA2;
			const int VK_RCONTROL = 0xA3;
			const int VK_LSHIFT = 0xA0;
			const int VK_RSHIFT = 0xA1;
			const int VK_LMENU = 0xA4;
			const int VK_RMENU = 0xA5;
			const int VK_LWIN = 0x5B;
			const int VK_RWIN = 0x5C;
			bool pressed;

            // Modified by mwtoolz; For text tool
            // new code
            short retVal = GetKeyState(27);

            if (Root.SuppressEscapeUntilReleased)
            {
                LastESCStatus = retVal;

                if ((retVal & 0x8000) == 0)
                    Root.SuppressEscapeUntilReleased = false;
            }
            else if (!Root.PointerMode && !Root.IsInputtingText)
            {
                // Your existing ESC handling code
                // ESC key : Exit                
                if ((retVal & 0x8000) == 0x8000 && (LastESCStatus & 0x8000) == 0x0000)
                {
                    if (Root.Snapping > 0)
                    {
                        ExitSnapping();
                    }
                    else if (Root.gpPenWidthVisible)
                    {
                        Root.gpPenWidthVisible = false;
                        Root.UponSubPanelUpdate = true;
                    }
                    else if (Root.Snapping == 0)
                        RetreatAndExit();
                }
                LastESCStatus = retVal;
            }

            // if (!Root.PointerMode)
            // old code
            /*
            System.Diagnostics.Debug.WriteLine($"tiSlide Ticker: PointerMode={Root.PointerMode} and IsInputtingText={Root.IsInputtingText}");
            if (!Root.PointerMode && !Root.IsInputtingText)
            {
                System.Diagnostics.Debug.WriteLine($"Monitoring for ESC key... PointerMode={Root.PointerMode} and IsInputtingText={Root.IsInputtingText}");
                // ESC key : Exit
                short retVal;
				retVal = GetKeyState(27);
				if ((retVal & 0x8000) == 0x8000 && (LastESCStatus & 0x8000) == 0x0000)
                {
                    System.Diagnostics.Debug.WriteLine($"ESC key pressed... PointerMode={Root.PointerMode} and IsInputtingText={Root.IsInputtingText}");
                    if (Root.Snapping > 0)
					{
						ExitSnapping();
					}
					else if (Root.gpPenWidthVisible)
					{
						Root.gpPenWidthVisible = false;
						Root.UponSubPanelUpdate = true;
					}
					else if (Root.Snapping == 0)
						RetreatAndExit();
				}
				LastESCStatus = retVal;
			}

			*/


            if (!Root.FingerInAction && (!Root.PointerMode || Root.AllowHotkeyInPointerMode) && Root.Snapping <= 0)
			{
				bool control = ((short)(GetKeyState(VK_LCONTROL) | GetKeyState(VK_RCONTROL)) & 0x8000) == 0x8000;
				bool alt = ((short)(GetKeyState(VK_LMENU) | GetKeyState(VK_RMENU)) & 0x8000) == 0x8000;
				bool shift = ((short)(GetKeyState(VK_LSHIFT) | GetKeyState(VK_RSHIFT)) & 0x8000) == 0x8000;
				bool win = ((short)(GetKeyState(VK_LWIN) | GetKeyState(VK_RWIN)) & 0x8000) == 0x8000;

				for (int p = 0; p < Root.MaxPenCount; p++)
				{
					pressed = (GetKeyState(Root.Hotkey_Pens[p].Key) & 0x8000) == 0x8000;
					if(pressed && !LastPenStatus[p] && Root.Hotkey_Pens[p].ModifierMatch(control, alt, shift, win))
					{
						SelectPen(p);
					}
					LastPenStatus[p] = pressed;
				}

				pressed = (GetKeyState(Root.Hotkey_Eraser.Key) & 0x8000) == 0x8000;
				if (pressed && !LastEraserStatus && Root.Hotkey_Eraser.ModifierMatch(control, alt, shift, win))
				{
					SelectPen(Root.Tool.Eraser);
				}
				LastEraserStatus = pressed;

				pressed = (GetKeyState(Root.Hotkey_InkVisible.Key) & 0x8000) == 0x8000;
				if (pressed && !LastVisibleStatus && Root.Hotkey_InkVisible.ModifierMatch(control, alt, shift, win))
				{
					btInkVisible_Click(null, null);
				}
				LastVisibleStatus = pressed;

				pressed = (GetKeyState(Root.Hotkey_Undo.Key) & 0x8000) == 0x8000;
				if (pressed && !LastUndoStatus && Root.Hotkey_Undo.ModifierMatch(control, alt, shift, win))
				{
					if (!Root.InkVisible)
						Root.SetInkVisible(true);

					Root.UndoInk();
				}
				LastUndoStatus = pressed;

				pressed = (GetKeyState(Root.Hotkey_Redo.Key) & 0x8000) == 0x8000;
				if (pressed && !LastRedoStatus && Root.Hotkey_Redo.ModifierMatch(control, alt, shift, win))
				{
					Root.RedoInk();
				}
				LastRedoStatus = pressed;

				pressed = (GetKeyState(Root.Hotkey_Pointer.Key) & 0x8000) == 0x8000;
				if (pressed && !LastPointerStatus && Root.Hotkey_Pointer.ModifierMatch(control, alt, shift, win))
				{
					SelectPen(Root.Tool.Pointer);
				}
				LastPointerStatus = pressed;

				pressed = (GetKeyState(Root.Hotkey_Pan.Key) & 0x8000) == 0x8000;
				if (pressed && !LastPanStatus && Root.Hotkey_Pan.ModifierMatch(control, alt, shift, win))
				{
					SelectPen(Root.Tool.Pan);
				}
				LastPanStatus = pressed;

                // Added by mwtoolz- Hotkeys
                // ===
				// Line
                pressed = (GetKeyState(Root.Hotkey_Line.Key) & 0x8000) == 0x8000;
                if (pressed && !LastLineStatus && Root.Hotkey_Line.ModifierMatch(control, alt, shift, win))
                {
                    SelectPen(Root.Tool.Line);
				}
				LastLineStatus = pressed;

                // Dotted Line
                pressed = (GetKeyState(Root.Hotkey_Dotted_Line.Key) & 0x8000) == 0x8000;
                if (pressed && !LastDottedLineStatus &&
                    Root.Hotkey_Dotted_Line.ModifierMatch(control, alt, shift, win))
                {
                    SelectPen(Root.Tool.DottedLine);
                }
                LastDottedLineStatus = pressed;

                // Arrow Line
                pressed = (GetKeyState(Root.Hotkey_Arrow_Line.Key) & 0x8000) == 0x8000;
                if (pressed && !LastArrowLineStatus &&
                    Root.Hotkey_Arrow_Line.ModifierMatch(control, alt, shift, win))
                {
                    SelectPen(Root.Tool.ArrowLine);
                }
                LastArrowLineStatus = pressed;

                // Rectangle
                pressed = (GetKeyState(Root.Hotkey_Rectangle.Key) & 0x8000) == 0x8000;
                if (pressed && !LastRectangleStatus &&
                    Root.Hotkey_Rectangle.ModifierMatch(control, alt, shift, win))
                {
                    SelectPen(Root.Tool.Rectangle);
                }
                LastRectangleStatus = pressed;

                // Filled Rectangle
                pressed = (GetKeyState(Root.Hotkey_Filled_Rectangle.Key) & 0x8000) == 0x8000;
                if (pressed && !LastFilledRectangleStatus &&
                    Root.Hotkey_Filled_Rectangle.ModifierMatch(control, alt, shift, win))
                {
                    SelectPen(Root.Tool.FilledRect);
                }
                LastFilledRectangleStatus = pressed;
         
                // Oval
                pressed = (GetKeyState(Root.Hotkey_Oval.Key) & 0x8000) == 0x8000;
                if (pressed && !LastOvalStatus &&
                    Root.Hotkey_Oval.ModifierMatch(control, alt, shift, win))
                {
                    SelectPen(Root.Tool.Oval);
                }
                LastOvalStatus = pressed;

                // Filled Oval
                pressed = (GetKeyState(Root.Hotkey_Filled_Oval.Key) & 0x8000) == 0x8000;
                if (pressed && !LastFilledOvalStatus &&
                    Root.Hotkey_Filled_Oval.ModifierMatch(control, alt, shift, win))
                {
                    SelectPen(Root.Tool.FilledOval);
                }
                LastFilledOvalStatus = pressed;

                // Text
                pressed = (GetKeyState(Root.Hotkey_Text.Key) & 0x8000) == 0x8000;
                if (pressed && !LastTextStatus &&
                    Root.Hotkey_Text.ModifierMatch(control, alt, shift, win))
                {
                    SelectPen(Root.Tool.Text);
                }
                LastTextStatus = pressed;

                // Select Move
                pressed = (GetKeyState(Root.Hotkey_Select_Move.Key) & 0x8000) == 0x8000;
                if (pressed && !LastSelectMoveStatus &&
                    Root.Hotkey_Select_Move.ModifierMatch(control, alt, shift, win))
                {
                    SelectPen(Root.Tool.SelectMove);
                }
                LastSelectMoveStatus = pressed;


                //===


                pressed = (GetKeyState(Root.Hotkey_Clear.Key) & 0x8000) == 0x8000;
				if (pressed && !LastClearStatus && Root.Hotkey_Clear.ModifierMatch(control, alt, shift, win))
				{
					btClear_Click(null, null);
				}
				LastClearStatus = pressed;

				pressed = (GetKeyState(Root.Hotkey_Snap.Key) & 0x8000) == 0x8000;
				if (pressed && !LastSnapStatus && Root.Hotkey_Snap.ModifierMatch(control, alt, shift, win))
				{
					btSnap_Click(null, null);
				}
				LastSnapStatus = pressed;
			}

			if (Root.Snapping < 0)
				Root.Snapping++;
		}

		private bool IsInsideVisibleScreen(int x, int y)
		{
			x -= PrimaryLeft;
			y -= PrimaryTop;
			//foreach (Screen s in Screen.AllScreens)
			//	Console.WriteLine(s.Bounds);
			//Console.WriteLine(x.ToString() + ", " + y.ToString());

			foreach (Screen s in Screen.AllScreens)
				if (s.Bounds.Contains(x, y))
					return true;
			return false;
		}

		int IsMovingToolbar = 0;
		Point HitMovingToolbareXY = new Point();
		bool ToolbarMoved = false;
		private void gpButtons_MouseDown(object sender, MouseEventArgs e)
		{
			if (!Root.AllowDraggingToolbar)
				return;
			if (ButtonsEntering != 0)
				return;

			ToolbarMoved = false;
			IsMovingToolbar = 1;
			HitMovingToolbareXY.X = e.X;
			HitMovingToolbareXY.Y = e.Y;
		}

		private void gpButtons_MouseMove(object sender, MouseEventArgs e)
		{
			if (IsMovingToolbar == 1)
			{
				if (Math.Abs(e.X - HitMovingToolbareXY.X) > 20 || Math.Abs(e.Y - HitMovingToolbareXY.Y) > 20)
					IsMovingToolbar = 2;
			}
			if (IsMovingToolbar == 2)
			{
				if (e.X != HitMovingToolbareXY.X || e.Y != HitMovingToolbareXY.Y)
				{
					/*
					gpButtonsLeft += e.X - HitMovingToolbareXY.X;
					gpButtonsTop += e.Y - HitMovingToolbareXY.Y;
					
					if (gpButtonsLeft + gpButtonsWidth > SystemInformation.VirtualScreen.Right)
						gpButtonsLeft = SystemInformation.VirtualScreen.Right - gpButtonsWidth;
					if (gpButtonsLeft < SystemInformation.VirtualScreen.Left)
						gpButtonsLeft = SystemInformation.VirtualScreen.Left;
					if (gpButtonsTop + gpButtonsHeight > SystemInformation.VirtualScreen.Bottom)
						gpButtonsTop = SystemInformation.VirtualScreen.Bottom - gpButtonsHeight;
					if (gpButtonsTop < SystemInformation.VirtualScreen.Top)
						gpButtonsTop = SystemInformation.VirtualScreen.Top;
					*/
					int newleft = gpButtonsLeft + e.X - HitMovingToolbareXY.X;
					int newtop = gpButtonsTop + e.Y - HitMovingToolbareXY.Y;

					bool continuemoving;
					bool toolbarmovedthisframe = false;
					int dleft = 0, dtop = 0;
					if
					(
						IsInsideVisibleScreen(newleft, newtop) &&
						IsInsideVisibleScreen(newleft + gpButtonsWidth, newtop) &&
						IsInsideVisibleScreen(newleft, newtop + gpButtonsHeight) &&
						IsInsideVisibleScreen(newleft + gpButtonsWidth, newtop + gpButtonsHeight)
					)
					{
						continuemoving = true;
						ToolbarMoved = true;
						toolbarmovedthisframe = true;
						dleft = newleft - gpButtonsLeft;
						dtop = newtop - gpButtonsTop;
					}
					else
					{
						do
						{
							if (dleft != newleft - gpButtonsLeft)
								dleft += Math.Sign(newleft - gpButtonsLeft);
							else
								break;
							if
							(
								IsInsideVisibleScreen(gpButtonsLeft + dleft, gpButtonsTop + dtop) &&
								IsInsideVisibleScreen(gpButtonsLeft + gpButtonsWidth + dleft, gpButtonsTop + dtop) &&
								IsInsideVisibleScreen(gpButtonsLeft + dleft, gpButtonsTop + gpButtonsHeight + dtop) &&
								IsInsideVisibleScreen(gpButtonsLeft + gpButtonsWidth + dleft, gpButtonsTop + gpButtonsHeight + dtop)
							)
							{
								continuemoving = true;
								ToolbarMoved = true;
								toolbarmovedthisframe = true;
							}
							else
							{
								continuemoving = false;
								dleft -= Math.Sign(newleft - gpButtonsLeft);
							}
						}
						while (continuemoving);
						do
						{
							if (dtop != newtop - gpButtonsTop)
								dtop += Math.Sign(newtop - gpButtonsTop);
							else
								break;
							if
							(
								IsInsideVisibleScreen(gpButtonsLeft + dleft, gpButtonsTop + dtop) &&
								IsInsideVisibleScreen(gpButtonsLeft + gpButtonsWidth + dleft, gpButtonsTop + dtop) &&
								IsInsideVisibleScreen(gpButtonsLeft + dleft, gpButtonsTop + gpButtonsHeight + dtop) &&
								IsInsideVisibleScreen(gpButtonsLeft + gpButtonsWidth + dleft, gpButtonsTop + gpButtonsHeight + dtop)
							)
							{
								continuemoving = true;
								ToolbarMoved = true;
								toolbarmovedthisframe = true;
							}
							else
							{
								continuemoving = false;
								dtop -= Math.Sign(newtop - gpButtonsTop);
							}
						}
						while (continuemoving);
					}

					if (toolbarmovedthisframe)
					{
						gpButtonsLeft += dleft;
						gpButtonsTop += dtop;
						Root.gpButtonsLeft = gpButtonsLeft;
						Root.gpButtonsTop = gpButtonsTop;
						if (Root.Docked)
							gpButtons.Left = gpButtonsLeft + gpButtonsWidth - btDock.Right;
						else
							gpButtons.Left = gpButtonsLeft;
						gpPenWidth.Left = gpButtonsLeft + btPenWidth.Left - gpPenWidth.Width / 2 + btPenWidth.Width / 2;
						gpPenWidth.Top = gpButtonsTop - gpPenWidth.Height - 10;
						gpButtons.Top = gpButtonsTop;
						Root.UponAllDrawingUpdate = true;
					}
				}
			}
		}

		private void gpButtons_MouseUp(object sender, MouseEventArgs e)
		{
			IsMovingToolbar = 0;
		}

		private void btInkVisible_Click(object sender, EventArgs e)
		{
			if (ToolbarMoved)
			{
				ToolbarMoved = false;
				return;
			}

			Root.SetInkVisible(!Root.InkVisible);
		}

		public void btClear_Click(object sender, EventArgs e)
		{
			if (ToolbarMoved)
			{
				ToolbarMoved = false;
				return;
			}

            Root.ClearInk();

			// Save the clearInk
            Debug.WriteLine($"SaveUndoStrokes called by: btClear_Click");
            SaveUndoStrokes();

        }

		private void btUndo_Click(object sender, EventArgs e)
		{
			if (ToolbarMoved)
			{
				ToolbarMoved = false;
				return;
			}

			if (!Root.InkVisible)
				Root.SetInkVisible(true);

			Root.UndoInk();
		}

		public void btColor_Click(object sender, EventArgs e)
		{
			if (ToolbarMoved)
			{
				ToolbarMoved = false;
				return;
			}

			for (int b = 0; b < Root.MaxPenCount; b++)
				if ((Button)sender == btPen[b])
				{
					SelectPen(b);
				}
		}

		public void btEraser_Click(object sender, EventArgs e)
		{
			if (ToolbarMoved)
			{
				ToolbarMoved = false;
				return;
			}

			SelectPen(Root.Tool.Eraser);
		}


		private void btPan_Click(object sender, EventArgs e)
		{
			if (ToolbarMoved)
			{
				ToolbarMoved = false;
				return;
			}

			SelectPen(Root.Tool.Pan);
		}

		short LastF4Status = 0;
		private void FormCollection_FormClosing(object sender, FormClosingEventArgs e)
		{
			// check if F4 key is pressed and we assume it's Alt+F4
			short retVal = GetKeyState(0x73);
			if ((retVal & 0x8000) == 0x8000 && (LastF4Status & 0x8000) == 0x0000)
			{
				e.Cancel = true;

				// the following block is copyed from tiSlide_Tick() where we check whether ESC is pressed
				if (Root.Snapping > 0)
				{
					ExitSnapping();
				}
				else if (Root.gpPenWidthVisible)
				{
					Root.gpPenWidthVisible = false;
					Root.UponSubPanelUpdate = true;
				}
				else if (Root.Snapping == 0)
					RetreatAndExit();
			}

			LastF4Status = retVal;       

        }

        // Added by mwtoolz for FormCollection memory cleanup
        // ===
        private void FormCollection_FormClosed(object sender, FormClosedEventArgs e)
        {

            // Unsubscribe InkOverlay events
            if (IC != null)
            {
                IC.CursorInRange -= IC_CursorInRange;
				IC.MouseDown -= IC_MouseDown;
                IC.MouseMove -= IC_MouseMove;
                IC.MouseUp -= IC_MouseUp;
                IC.CursorDown -= IC_CursorDown;
                IC.Stroke -= IC_Stroke;

                // Dispose InkOverlay
                IC.Dispose();
                IC = null;              
            }      

            // Dispose toolbar images
            image_exit?.Dispose();
            image_clear?.Dispose();
            image_undo?.Dispose();
            image_snap?.Dispose();
            image_penwidth?.Dispose();

            image_dock?.Dispose();
            image_dockback?.Dispose();

            image_pencil?.Dispose();
            image_highlighter?.Dispose();
            image_pencil_act?.Dispose();
            image_highlighter_act?.Dispose();

            image_pointer?.Dispose();
            image_pointer_act?.Dispose();

            image_eraser?.Dispose();
            image_eraser_act?.Dispose();

            image_pan?.Dispose();
            image_pan_act?.Dispose();

            image_visible?.Dispose();
            image_visible_not?.Dispose();

            // Dispose custom gInkPlus tool images
            image_line?.Dispose();
            image_line_act?.Dispose();

			image_dottedline?.Dispose();
			image_dottedline_act?.Dispose();

			image_arrowline?.Dispose();
			image_arrowline_act?.Dispose();

            image_rect?.Dispose();
            image_rect_act?.Dispose();

            image_rect_filled?.Dispose();
            image_rect_filled_act?.Dispose();

			image_oval?.Dispose();
			image_oval_act?.Dispose();

            image_oval_filled?.Dispose();
            image_oval_filled_act?.Dispose();

			image_text?.Dispose();
			image_text_act?.Dispose();

			image_select_move?.Dispose();
			image_select_move_act?.Dispose();

            // Dispose custom cursor
            cursorred?.Dispose();
            cursorred = null;
            cursorsnap?.Dispose();
			cursorsnap = null;
            cursortip?.Dispose();
			cursortip = null;            
        }

		// ===


		// Added by mwtoolz- Shape tools
        // Reset all custom shape tools
        private void ResetShapeToolsMode()
        {
            // Line, Dotted Line, Arrow Line
            Root.FormDisplay.ResetLineDrawingState();
            Root.LineMode = false;
            btLine.Image = image_line;
			Root.DottedLineMode = false;
			btDottedLine.Image = image_dottedline;
			Root.ArrowLineMode = false;
			btArrowLine.Image = image_arrowline;

            // Rectangle
            Root.FormDisplay.ResetRectDrawingState();
            Root.RectMode = false;
            btRect.Image = image_rect;

            // Filled Rectangle
            Root.FormDisplay.ResetRectFilledDrawingState();
            Root.RectFilledMode = false;
            btRectFilled.Image = image_rect_filled;

			// Oval
			Root.FormDisplay.ResetOvalDrawingState();
			Root.OvalMode = false;
			btOval.Image = image_oval;

			// Filled Oval
			Root.FormDisplay.ResetOvalFilledDrawingState();
			Root.OvalFilledMode = false;
			btOvalFilled.Image = image_oval_filled;

			// Text
			Root.FormDisplay.ResetTextInputState();
            Root.TextMode = false;
            btText.Image = image_text;

        }

        // Reset general toolbar buttons and modes
        private void ResetGeneralToolsMode()
        {
            // Restore all pen buttons
            for (int b = 0; b < Root.MaxPenCount; b++)
                btPen[b].Image = image_pen[b];

            // Restore other toolbar buttons
            btEraser.Image = image_eraser;
            btPointer.Image = image_pointer;
            btPan.Image = image_pan;
			btSelectMove.Image = image_select_move;

            // Deactivate other modes
            EnterEraserMode(false);
            Root.UnPointer();
            Root.PanMode = false;
			Root.SelectMoveMode = false;
			
        }

        // ===

        // Added by mwtoolz
        // Keep full input area so mouse events are received across the entire form     
        private void SetFullInputArea()
        {
            SetInkInputRectangle(new Rectangle(0, 0, Width, Height));
        }


        // Added by mwtoolz
        private void SetInkInputRectangle(Rectangle rect)
        {
            if (IsDisposed || Disposing || !IsHandleCreated || IC == null)
                return;

            if (IC.CollectingInk)
			{             
                return;
            }

            try
            {
                IC.SetWindowInputRectangle(rect);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("SetInkInputRectangle failed: " + ex.Message);
            }			         
        }

        

        [DllImport("user32.dll")]
		static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
		[DllImport("user32.dll", SetLastError = true)]
		static extern UInt32 GetWindowLong(IntPtr hWnd, int nIndex);
		[DllImport("user32.dll")]
		static extern int SetWindowLong(IntPtr hWnd, int nIndex, UInt32 dwNewLong);
		[DllImport("user32.dll")]
		public extern static bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);
		[DllImport("user32.dll", SetLastError = false)]
		static extern IntPtr GetDesktopWindow();
		[DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
		private static extern short GetKeyState(int keyCode);

		[DllImport("gdi32.dll")]
		static extern int GetDeviceCaps(IntPtr hdc, int nIndex);
		[DllImport("user32.dll")]
		static extern IntPtr GetDC(IntPtr hWnd);
		[DllImport("user32.dll")]
		static extern bool ReleaseDC(IntPtr hWnd, IntPtr hDC);
	}
}
