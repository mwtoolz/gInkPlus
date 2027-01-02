using System;
using System.Windows.Forms;

namespace gInkPlus
{
	public partial class FormAbout : Form
	{
		public FormAbout()
		{
			InitializeComponent();
		}

		private void FormAbout_Load(object sender, EventArgs e)
		{
			this.Icon = gInkPlus.Properties.Resources.icon_red;
            string version = Application.ProductVersion.Split('+')[0];
            string about = "gInkPlus v" + version + "\r\n";
            about += "\r\n";
            about += "gInkPlus (c) 2026-2027 Menuchah Waters\r\n";		
            about += "Based on gInk by (c) 2016-2020 Weizhi Nai\r\n";
            about += "\r\n";
            about += "https://github.com/mwtoolz/gInkPlus\r\n";
            about += "\r\n";
            about += "Original gInk source code is licensed under MIT.\r\n";
			about += "Additional modifications and features by mwtoolz.\r\n";
            about += "\r\n";
            about += "Credits:\r\n";
			about += "Some button icons are designed by Freepik.com.\r\n";
			textBox1.Text = about;
			textBox1.Select(textBox1.Text.Length, 0);
		}
	}
}
