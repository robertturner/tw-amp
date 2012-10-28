namespace TWAmpRemote
{
    partial class Form1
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

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.listBoxCmds = new System.Windows.Forms.ListBox();
            this.buttonTest1 = new System.Windows.Forms.Button();
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.fileToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.viewLogToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.exitToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.numericUpDownVol = new System.Windows.Forms.NumericUpDown();
            this.buttonI2Ctx = new System.Windows.Forms.Button();
            this.numericUpDownAddr = new System.Windows.Forms.NumericUpDown();
            this.textBoxTxData = new System.Windows.Forms.TextBox();
            this.numericUpDownRxLen = new System.Windows.Forms.NumericUpDown();
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.devCmdToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.menuStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownVol)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownAddr)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownRxLen)).BeginInit();
            this.SuspendLayout();
            // 
            // listBoxCmds
            // 
            this.listBoxCmds.FormattingEnabled = true;
            this.listBoxCmds.Location = new System.Drawing.Point(366, 27);
            this.listBoxCmds.Name = "listBoxCmds";
            this.listBoxCmds.Size = new System.Drawing.Size(325, 121);
            this.listBoxCmds.TabIndex = 13;
            // 
            // buttonTest1
            // 
            this.buttonTest1.Location = new System.Drawing.Point(124, 64);
            this.buttonTest1.Name = "buttonTest1";
            this.buttonTest1.Size = new System.Drawing.Size(75, 23);
            this.buttonTest1.TabIndex = 14;
            this.buttonTest1.Text = "Test1";
            this.buttonTest1.UseVisualStyleBackColor = true;
            this.buttonTest1.Click += new System.EventHandler(this.buttonTest1_Click);
            // 
            // menuStrip1
            // 
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.fileToolStripMenuItem});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(738, 24);
            this.menuStrip1.TabIndex = 17;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // fileToolStripMenuItem
            // 
            this.fileToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.viewLogToolStripMenuItem,
            this.devCmdToolStripMenuItem,
            this.exitToolStripMenuItem});
            this.fileToolStripMenuItem.Name = "fileToolStripMenuItem";
            this.fileToolStripMenuItem.Size = new System.Drawing.Size(36, 20);
            this.fileToolStripMenuItem.Text = "&File";
            // 
            // viewLogToolStripMenuItem
            // 
            this.viewLogToolStripMenuItem.Name = "viewLogToolStripMenuItem";
            this.viewLogToolStripMenuItem.Size = new System.Drawing.Size(125, 22);
            this.viewLogToolStripMenuItem.Text = "View &Log";
            this.viewLogToolStripMenuItem.Click += new System.EventHandler(this.viewLogToolStripMenuItem_Click);
            // 
            // exitToolStripMenuItem
            // 
            this.exitToolStripMenuItem.Name = "exitToolStripMenuItem";
            this.exitToolStripMenuItem.Size = new System.Drawing.Size(125, 22);
            this.exitToolStripMenuItem.Text = "E&xit";
            this.exitToolStripMenuItem.Click += new System.EventHandler(this.exitToolStripMenuItem_Click);
            // 
            // numericUpDownVol
            // 
            this.numericUpDownVol.Location = new System.Drawing.Point(243, 216);
            this.numericUpDownVol.Maximum = new decimal(new int[] {
            17,
            0,
            0,
            0});
            this.numericUpDownVol.Minimum = new decimal(new int[] {
            200,
            0,
            0,
            -2147483648});
            this.numericUpDownVol.Name = "numericUpDownVol";
            this.numericUpDownVol.Size = new System.Drawing.Size(120, 20);
            this.numericUpDownVol.TabIndex = 18;
            this.numericUpDownVol.ValueChanged += new System.EventHandler(this.numericUpDownVol_ValueChanged);
            // 
            // buttonI2Ctx
            // 
            this.buttonI2Ctx.Location = new System.Drawing.Point(106, 332);
            this.buttonI2Ctx.Name = "buttonI2Ctx";
            this.buttonI2Ctx.Size = new System.Drawing.Size(75, 23);
            this.buttonI2Ctx.TabIndex = 19;
            this.buttonI2Ctx.Text = "I2C transfer";
            this.buttonI2Ctx.UseVisualStyleBackColor = true;
            this.buttonI2Ctx.Click += new System.EventHandler(this.buttonI2Ctx_Click);
            // 
            // numericUpDownAddr
            // 
            this.numericUpDownAddr.Location = new System.Drawing.Point(106, 361);
            this.numericUpDownAddr.Maximum = new decimal(new int[] {
            255,
            0,
            0,
            0});
            this.numericUpDownAddr.Name = "numericUpDownAddr";
            this.numericUpDownAddr.Size = new System.Drawing.Size(75, 20);
            this.numericUpDownAddr.TabIndex = 20;
            // 
            // textBoxTxData
            // 
            this.textBoxTxData.Location = new System.Drawing.Point(106, 387);
            this.textBoxTxData.Name = "textBoxTxData";
            this.textBoxTxData.Size = new System.Drawing.Size(114, 20);
            this.textBoxTxData.TabIndex = 21;
            // 
            // numericUpDownRxLen
            // 
            this.numericUpDownRxLen.Location = new System.Drawing.Point(106, 413);
            this.numericUpDownRxLen.Maximum = new decimal(new int[] {
            255,
            0,
            0,
            0});
            this.numericUpDownRxLen.Name = "numericUpDownRxLen";
            this.numericUpDownRxLen.Size = new System.Drawing.Size(75, 20);
            this.numericUpDownRxLen.TabIndex = 22;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(63, 363);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(29, 13);
            this.label1.TabIndex = 23;
            this.label1.Text = "Dest";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(63, 390);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(19, 13);
            this.label2.TabIndex = 24;
            this.label2.Text = "Tx";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(63, 415);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(37, 13);
            this.label3.TabIndex = 25;
            this.label3.Text = "Rx len";
            // 
            // devCmdToolStripMenuItem
            // 
            this.devCmdToolStripMenuItem.Name = "devCmdToolStripMenuItem";
            this.devCmdToolStripMenuItem.Size = new System.Drawing.Size(152, 22);
            this.devCmdToolStripMenuItem.Text = "&Dev Cmds";
            this.devCmdToolStripMenuItem.Click += new System.EventHandler(this.devCmdToolStripMenuItem_Click);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(738, 571);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.numericUpDownRxLen);
            this.Controls.Add(this.textBoxTxData);
            this.Controls.Add(this.numericUpDownAddr);
            this.Controls.Add(this.buttonI2Ctx);
            this.Controls.Add(this.numericUpDownVol);
            this.Controls.Add(this.buttonTest1);
            this.Controls.Add(this.listBoxCmds);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "Form1";
            this.Text = "Form1";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Form1_FormClosing);
            this.Load += new System.EventHandler(this.Form1_Load);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownVol)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownAddr)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownRxLen)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.ListBox listBoxCmds;
        private System.Windows.Forms.Button buttonTest1;
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem fileToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem viewLogToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exitToolStripMenuItem;
        private System.Windows.Forms.NumericUpDown numericUpDownVol;
        private System.Windows.Forms.Button buttonI2Ctx;
        private System.Windows.Forms.NumericUpDown numericUpDownAddr;
        private System.Windows.Forms.TextBox textBoxTxData;
        private System.Windows.Forms.NumericUpDown numericUpDownRxLen;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.ToolStripMenuItem devCmdToolStripMenuItem;
    }
}

