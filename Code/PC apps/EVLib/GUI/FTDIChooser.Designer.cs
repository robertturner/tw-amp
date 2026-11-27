namespace EVLibs.GUI
{
    partial class FTDIChooser
    {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.groupBoxMain = new System.Windows.Forms.GroupBox();
            this.listBoxDevice = new System.Windows.Forms.ListBox();
            this.groupBoxMain.SuspendLayout();
            this.SuspendLayout();
            // 
            // groupBoxMain
            // 
            this.groupBoxMain.Controls.Add(this.listBoxDevice);
            this.groupBoxMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.groupBoxMain.Location = new System.Drawing.Point(0, 0);
            this.groupBoxMain.Name = "groupBoxMain";
            this.groupBoxMain.Size = new System.Drawing.Size(280, 118);
            this.groupBoxMain.TabIndex = 0;
            this.groupBoxMain.TabStop = false;
            this.groupBoxMain.Text = "FTDI Devices";
            // 
            // listBoxDevice
            // 
            this.listBoxDevice.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listBoxDevice.FormattingEnabled = true;
            this.listBoxDevice.Location = new System.Drawing.Point(3, 16);
            this.listBoxDevice.Name = "listBoxDevice";
            this.listBoxDevice.Size = new System.Drawing.Size(274, 95);
            this.listBoxDevice.TabIndex = 1;
            this.listBoxDevice.SelectedIndexChanged += new System.EventHandler(this.listBoxDevice_SelectedIndexChanged);
            this.listBoxDevice.DoubleClick += new System.EventHandler(this.listBoxDevice_DoubleClick);
            // 
            // FTDIChooser
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.groupBoxMain);
            this.Name = "FTDIChooser";
            this.Size = new System.Drawing.Size(280, 118);
            this.groupBoxMain.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.GroupBox groupBoxMain;
        private System.Windows.Forms.ListBox listBoxDevice;
    }
}
