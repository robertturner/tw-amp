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
            this.button1 = new System.Windows.Forms.Button();
            this.buttonRun = new System.Windows.Forms.Button();
            this.textBox2 = new System.Windows.Forms.TextBox();
            this.textBoxCommPort = new System.Windows.Forms.TextBox();
            this.textBoxBaud = new System.Windows.Forms.TextBox();
            this.textBoxServer = new System.Windows.Forms.TextBox();
            this.splitContainer1 = new System.Windows.Forms.SplitContainer();
            this.dataGridViewKnownNodes = new System.Windows.Forms.DataGridView();
            this.Address = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Type = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Sig = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.listBoxCmds = new System.Windows.Forms.ListBox();
            this.buttonTest1 = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).BeginInit();
            this.splitContainer1.Panel1.SuspendLayout();
            this.splitContainer1.Panel2.SuspendLayout();
            this.splitContainer1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewKnownNodes)).BeginInit();
            this.SuspendLayout();
            // 
            // button1
            // 
            this.button1.Location = new System.Drawing.Point(164, 38);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(75, 23);
            this.button1.TabIndex = 0;
            this.button1.Text = "Connect";
            this.button1.UseVisualStyleBackColor = true;
            this.button1.Click += new System.EventHandler(this.button1_Click);
            // 
            // buttonRun
            // 
            this.buttonRun.Location = new System.Drawing.Point(253, 38);
            this.buttonRun.Name = "buttonRun";
            this.buttonRun.Size = new System.Drawing.Size(75, 23);
            this.buttonRun.TabIndex = 2;
            this.buttonRun.Text = "Run Cmd";
            this.buttonRun.UseVisualStyleBackColor = true;
            this.buttonRun.Click += new System.EventHandler(this.buttonRun_Click);
            // 
            // textBox2
            // 
            this.textBox2.Location = new System.Drawing.Point(51, 39);
            this.textBox2.Multiline = true;
            this.textBox2.Name = "textBox2";
            this.textBox2.ReadOnly = true;
            this.textBox2.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.textBox2.Size = new System.Drawing.Size(318, 295);
            this.textBox2.TabIndex = 3;
            // 
            // textBoxCommPort
            // 
            this.textBoxCommPort.Location = new System.Drawing.Point(12, 12);
            this.textBoxCommPort.Name = "textBoxCommPort";
            this.textBoxCommPort.Size = new System.Drawing.Size(100, 20);
            this.textBoxCommPort.TabIndex = 4;
            this.textBoxCommPort.Text = "COM4";
            // 
            // textBoxBaud
            // 
            this.textBoxBaud.Location = new System.Drawing.Point(12, 38);
            this.textBoxBaud.Name = "textBoxBaud";
            this.textBoxBaud.Size = new System.Drawing.Size(100, 20);
            this.textBoxBaud.TabIndex = 5;
            this.textBoxBaud.Text = "9600";
            // 
            // textBoxServer
            // 
            this.textBoxServer.Location = new System.Drawing.Point(164, 12);
            this.textBoxServer.Name = "textBoxServer";
            this.textBoxServer.Size = new System.Drawing.Size(100, 20);
            this.textBoxServer.TabIndex = 6;
            this.textBoxServer.Text = "localhost";
            // 
            // splitContainer1
            // 
            this.splitContainer1.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.splitContainer1.Location = new System.Drawing.Point(0, 185);
            this.splitContainer1.Name = "splitContainer1";
            // 
            // splitContainer1.Panel1
            // 
            this.splitContainer1.Panel1.Controls.Add(this.dataGridViewKnownNodes);
            // 
            // splitContainer1.Panel2
            // 
            this.splitContainer1.Panel2.Controls.Add(this.textBox2);
            this.splitContainer1.Size = new System.Drawing.Size(738, 386);
            this.splitContainer1.SplitterDistance = 328;
            this.splitContainer1.TabIndex = 7;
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
            this.dataGridViewKnownNodes.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dataGridViewKnownNodes.Location = new System.Drawing.Point(0, 0);
            this.dataGridViewKnownNodes.MultiSelect = false;
            this.dataGridViewKnownNodes.Name = "dataGridViewKnownNodes";
            this.dataGridViewKnownNodes.ReadOnly = true;
            this.dataGridViewKnownNodes.Size = new System.Drawing.Size(328, 386);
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
            // listBoxCmds
            // 
            this.listBoxCmds.FormattingEnabled = true;
            this.listBoxCmds.Location = new System.Drawing.Point(345, 12);
            this.listBoxCmds.Name = "listBoxCmds";
            this.listBoxCmds.Size = new System.Drawing.Size(325, 121);
            this.listBoxCmds.TabIndex = 13;
            // 
            // buttonTest1
            // 
            this.buttonTest1.Location = new System.Drawing.Point(154, 110);
            this.buttonTest1.Name = "buttonTest1";
            this.buttonTest1.Size = new System.Drawing.Size(75, 23);
            this.buttonTest1.TabIndex = 14;
            this.buttonTest1.Text = "Test1";
            this.buttonTest1.UseVisualStyleBackColor = true;
            this.buttonTest1.Click += new System.EventHandler(this.buttonTest1_Click);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(738, 571);
            this.Controls.Add(this.buttonTest1);
            this.Controls.Add(this.listBoxCmds);
            this.Controls.Add(this.splitContainer1);
            this.Controls.Add(this.textBoxServer);
            this.Controls.Add(this.textBoxBaud);
            this.Controls.Add(this.textBoxCommPort);
            this.Controls.Add(this.buttonRun);
            this.Controls.Add(this.button1);
            this.Name = "Form1";
            this.Text = "Form1";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Form1_FormClosing);
            this.splitContainer1.Panel1.ResumeLayout(false);
            this.splitContainer1.Panel2.ResumeLayout(false);
            this.splitContainer1.Panel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).EndInit();
            this.splitContainer1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewKnownNodes)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Button button1;
        private System.Windows.Forms.Button buttonRun;
        private System.Windows.Forms.TextBox textBox2;
        private System.Windows.Forms.TextBox textBoxCommPort;
        private System.Windows.Forms.TextBox textBoxBaud;
        private System.Windows.Forms.TextBox textBoxServer;
        private System.Windows.Forms.SplitContainer splitContainer1;
        private System.Windows.Forms.DataGridView dataGridViewKnownNodes;
        private System.Windows.Forms.DataGridViewTextBoxColumn Address;
        private System.Windows.Forms.DataGridViewTextBoxColumn Type;
        private System.Windows.Forms.DataGridViewTextBoxColumn Sig;
        private System.Windows.Forms.ListBox listBoxCmds;
        private System.Windows.Forms.Button buttonTest1;
    }
}

