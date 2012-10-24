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
            this.buttonRun = new System.Windows.Forms.Button();
            this.listBoxCmds = new System.Windows.Forms.ListBox();
            this.buttonTest1 = new System.Windows.Forms.Button();
            this.buttonTest2 = new System.Windows.Forms.Button();
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.configToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.commsConfigToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.connectOnStartupToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.dataGridViewKnownNodes = new System.Windows.Forms.DataGridView();
            this.Address = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Type = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Sig = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.selectDevToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.menuStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewKnownNodes)).BeginInit();
            this.SuspendLayout();
            // 
            // buttonRun
            // 
            this.buttonRun.Location = new System.Drawing.Point(255, 64);
            this.buttonRun.Name = "buttonRun";
            this.buttonRun.Size = new System.Drawing.Size(75, 23);
            this.buttonRun.TabIndex = 2;
            this.buttonRun.Text = "Run Cmd";
            this.buttonRun.UseVisualStyleBackColor = true;
            this.buttonRun.Click += new System.EventHandler(this.buttonRun_Click);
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
            // buttonTest2
            // 
            this.buttonTest2.Location = new System.Drawing.Point(124, 93);
            this.buttonTest2.Name = "buttonTest2";
            this.buttonTest2.Size = new System.Drawing.Size(75, 23);
            this.buttonTest2.TabIndex = 15;
            this.buttonTest2.Text = "Test2";
            this.buttonTest2.UseVisualStyleBackColor = true;
            this.buttonTest2.Click += new System.EventHandler(this.buttonTest2_Click);
            // 
            // menuStrip1
            // 
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.configToolStripMenuItem});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(738, 24);
            this.menuStrip1.TabIndex = 17;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // configToolStripMenuItem
            // 
            this.configToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.commsConfigToolStripMenuItem,
            this.connectOnStartupToolStripMenuItem,
            this.selectDevToolStripMenuItem});
            this.configToolStripMenuItem.Name = "configToolStripMenuItem";
            this.configToolStripMenuItem.Size = new System.Drawing.Size(58, 20);
            this.configToolStripMenuItem.Text = "&Comms";
            // 
            // commsConfigToolStripMenuItem
            // 
            this.commsConfigToolStripMenuItem.Name = "commsConfigToolStripMenuItem";
            this.commsConfigToolStripMenuItem.Size = new System.Drawing.Size(185, 22);
            this.commsConfigToolStripMenuItem.Text = "Comms Config";
            this.commsConfigToolStripMenuItem.Click += new System.EventHandler(this.commsConfigToolStripMenuItem_Click);
            // 
            // connectOnStartupToolStripMenuItem
            // 
            this.connectOnStartupToolStripMenuItem.CheckOnClick = true;
            this.connectOnStartupToolStripMenuItem.Name = "connectOnStartupToolStripMenuItem";
            this.connectOnStartupToolStripMenuItem.Size = new System.Drawing.Size(185, 22);
            this.connectOnStartupToolStripMenuItem.Text = "Connect On Startup";
            this.connectOnStartupToolStripMenuItem.CheckedChanged += new System.EventHandler(this.connectOnStartupToolStripMenuItem_CheckedChanged);
            // 
            // dataGridViewKnownNodes
            // 
            this.dataGridViewKnownNodes.AllowUserToAddRows = false;
            this.dataGridViewKnownNodes.AllowUserToDeleteRows = false;
            this.dataGridViewKnownNodes.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridViewKnownNodes.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.Address,
            this.Type,
            this.Sig});
            this.dataGridViewKnownNodes.Location = new System.Drawing.Point(49, 214);
            this.dataGridViewKnownNodes.MultiSelect = false;
            this.dataGridViewKnownNodes.Name = "dataGridViewKnownNodes";
            this.dataGridViewKnownNodes.ReadOnly = true;
            this.dataGridViewKnownNodes.Size = new System.Drawing.Size(335, 179);
            this.dataGridViewKnownNodes.TabIndex = 1;
            this.dataGridViewKnownNodes.SelectionChanged += new System.EventHandler(this.dataGridViewKnownNodes_SelectionChanged);
            // 
            // Address
            // 
            this.Address.DataPropertyName = "Address";
            this.Address.HeaderText = "Address";
            this.Address.Name = "Address";
            this.Address.ReadOnly = true;
            this.Address.Width = 70;
            // 
            // Type
            // 
            this.Type.DataPropertyName = "Type";
            this.Type.HeaderText = "Type";
            this.Type.Name = "Type";
            this.Type.ReadOnly = true;
            this.Type.Width = 130;
            // 
            // Sig
            // 
            this.Sig.DataPropertyName = "SignatureString";
            this.Sig.HeaderText = "Signature";
            this.Sig.Name = "Sig";
            this.Sig.ReadOnly = true;
            this.Sig.Width = 120;
            // 
            // selectDevToolStripMenuItem
            // 
            this.selectDevToolStripMenuItem.Name = "selectDevToolStripMenuItem";
            this.selectDevToolStripMenuItem.Size = new System.Drawing.Size(185, 22);
            this.selectDevToolStripMenuItem.Text = "Select Dev";
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(738, 571);
            this.Controls.Add(this.dataGridViewKnownNodes);
            this.Controls.Add(this.buttonTest2);
            this.Controls.Add(this.buttonTest1);
            this.Controls.Add(this.listBoxCmds);
            this.Controls.Add(this.buttonRun);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "Form1";
            this.Text = "Form1";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Form1_FormClosing);
            this.Load += new System.EventHandler(this.Form1_Load);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewKnownNodes)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Button buttonRun;
        private System.Windows.Forms.ListBox listBoxCmds;
        private System.Windows.Forms.Button buttonTest1;
        private System.Windows.Forms.Button buttonTest2;
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem configToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem commsConfigToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem connectOnStartupToolStripMenuItem;
        private System.Windows.Forms.DataGridView dataGridViewKnownNodes;
        private System.Windows.Forms.DataGridViewTextBoxColumn Address;
        private System.Windows.Forms.DataGridViewTextBoxColumn Type;
        private System.Windows.Forms.DataGridViewTextBoxColumn Sig;
        private System.Windows.Forms.ToolStripMenuItem selectDevToolStripMenuItem;
    }
}

