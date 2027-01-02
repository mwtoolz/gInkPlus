using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace gInkPlus
{
    public partial class FormTextInput : Form
    {
        private Root root;
        private Point textLocation;
        private bool isEditing;
        public event Action<string, Point> TextCommitted;
        private bool isClosing;

        public FormTextInput(Root root)
        {
            InitializeComponent();
            Opacity = 0.75;
            txtInput.TextChanged += TxtInput_TextChanged;
            txtInput.WordWrap = true;

            this.root = root;
            KeyDown += FormTextInput_KeyDown;
            Deactivate += FormTextInput_Deactivate;

        }

        private void TxtInput_TextChanged(object sender, EventArgs e)
        {
            const int minWidth = 100;
            const int maxWidth = 700;
            const int padding = 10;
            const int formPadding = 12;

            using (Graphics g = txtInput.CreateGraphics())
            {
                SizeF textSize = g.MeasureString(
                    txtInput.Text + " ",
                    txtInput.Font);

                int newWidth = Math.Max(
                    minWidth,
                    Math.Min(maxWidth, (int)Math.Ceiling(textSize.Width) + padding));

                SizeF wrappedSize = g.MeasureString(
                    txtInput.Text + " ",
                    txtInput.Font,
                    newWidth - padding);

                int newHeight = Math.Max(
                    30,
                    (int)Math.Ceiling(wrappedSize.Height) + padding);

                txtInput.Size = new Size(newWidth, newHeight);

                ClientSize = new Size(
                    newWidth + formPadding * 2,
                    newHeight + formPadding * 2);
            }
        }

        public void BeginTextInput(Point location, string existingText = "", Color textColor = default)
        {

            isClosing = false;
            Root.IsInputtingText = true;

            textLocation = location;
            isEditing = !string.IsNullOrEmpty(existingText);

            txtInput.Text = existingText;
            txtInput.ForeColor = textColor == default ? Color.Black : textColor;
            txtInput.SelectionStart = txtInput.Text.Length;

            Location = location;
            Show();
            Activate();

            BeginInvoke(new Action(() =>
            {
                txtInput.Focus();
            }));
        }

        private void CommitText()
        {

            if (isClosing) return;

            isClosing = true;

            string text = txtInput.Text;

            if (!string.IsNullOrWhiteSpace(text))
            {
                TextCommitted?.Invoke(text, textLocation);

                // debug
                Debug.WriteLine($"Text committed: [{text}]");
                Debug.WriteLine($"Text location: {textLocation}");
            }
            else
            {
                // No text entered — refresh display anyway
                Debug.WriteLine($"No text entered");
                root.FormDisplay.ClearCanvus();
                root.FormDisplay.DrawStrokes();
                root.FormDisplay.DrawButtons(false);
                root.FormDisplay.UpdateFormDisplay(true);

                Root.EditingTextObject = null;
            }

            Root.IsInputtingText = false;
            Hide();
        }

        private void CancelText()
        {
            if (isClosing) return;
            
            isClosing = true;
            Root.IsInputtingText = false;
            Root.EditingTextObject = null;
            Hide();

            // Refresh display
            root.FormDisplay.ClearCanvus();
            root.FormDisplay.DrawStrokes();
            root.FormDisplay.DrawButtons(false);
            root.FormDisplay.UpdateFormDisplay(true);

        }

        private void FormTextInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                CommitText();
            }

            else if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                Root.SuppressEscapeUntilReleased = true;
                CancelText();
            }
        }

        private void FormTextInput_Deactivate(object sender, EventArgs e)
        {
            if (!isClosing)
            {
                CommitText();
            }
        }

    }
}
