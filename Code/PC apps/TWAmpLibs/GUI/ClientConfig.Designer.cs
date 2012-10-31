namespace TWAmpLibs.GUI
{
    partial class ClientConfig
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
            this.groupBoxClient = new System.Windows.Forms.GroupBox();
            this.buttonSaveDefault = new System.Windows.Forms.Button();
            this.buttonLoadDefault = new System.Windows.Forms.Button();
            this.buttonDisconnect = new System.Windows.Forms.Button();
            this.buttonConnect = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.textBoxServer = new System.Windows.Forms.TextBox();
            this.groupBoxServer = new System.Windows.Forms.GroupBox();
            this.buttonClosePort = new System.Windows.Forms.Button();
            this.buttonEnumerate = new System.Windows.Forms.Button();
            this.buttonUpdatePorts = new System.Windows.Forms.Button();
            this.comboBoxPorts = new System.Windows.Forms.ComboBox();
            this.numericUpDownBaud = new System.Windows.Forms.NumericUpDown();
            this.label3 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.toolStripStatusLabelStatus = new System.Windows.Forms.ToolStripStatusLabel();
            this.checkBoxServerLog = new System.Windows.Forms.CheckBox();
            this.checkBoxLogVerbose = new System.Windows.Forms.CheckBox();
            this.checkBoxClientLog = new System.Windows.Forms.CheckBox();
            this.groupBoxClient.SuspendLayout();
            this.groupBoxServer.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownBaud)).BeginInit();
            this.statusStrip1.SuspendLayout();
            this.SuspendLayout();
            // 
            // groupBoxClient
            // 
            this.groupBoxClient.Controls.Add(this.checkBoxClientLog);
            this.groupBoxClient.Controls.Add(this.buttonSaveDefault);
            this.groupBoxClient.Controls.Add(this.buttonLoadDefault);
            this.groupBoxClient.Controls.Add(this.buttonDisconnect);
            this.groupBoxClient.Controls.Add(this.buttonConnect);
            this.groupBoxClient.Controls.Add(this.label1);
            this.groupBoxClient.Controls.Add(this.textBoxServer);
            this.groupBoxClient.Location = new System.Drawing.Point(12, 12);
            this.groupBoxClient.Name = "groupBoxClient";
            this.groupBoxClient.Size = new System.Drawing.Size(302, 108);
            this.groupBoxClient.TabIndex = 0;
            this.groupBoxClient.TabStop = false;
            this.groupBoxClient.Text = "Client";
            // 
            // buttonSaveDefault
            // 
            this.buttonSaveDefault.Location = new System.Drawing.Point(214, 45);
            this.buttonSaveDefault.Name = "buttonSaveDefault";
            this.buttonSaveDefault.Size = new System.Drawing.Size(77, 23);
            this.buttonSaveDefault.TabIndex = 5;
            this.buttonSaveDefault.Text = "Save Default";
            this.buttonSaveDefault.UseVisualStyleBackColor = true;
            this.buttonSaveDefault.Click += new System.EventHandler(this.buttonSaveDefault_Click);
            // 
            // buttonLoadDefault
            // 
            this.buttonLoadDefault.Location = new System.Drawing.Point(213, 16);
            this.buttonLoadDefault.Name = "buttonLoadDefault";
            this.buttonLoadDefault.Size = new System.Drawing.Size(77, 23);
            this.buttonLoadDefault.TabIndex = 4;
            this.buttonLoadDefault.Text = "Load Default";
            this.buttonLoadDefault.UseVisualStyleBackColor = true;
            this.buttonLoadDefault.Click += new System.EventHandler(this.buttonLoadDefault_Click);
            // 
            // buttonDisconnect
            // 
            this.buttonDisconnect.Location = new System.Drawing.Point(110, 45);
            this.buttonDisconnect.Name = "buttonDisconnect";
            this.buttonDisconnect.Size = new System.Drawing.Size(98, 23);
            this.buttonDisconnect.TabIndex = 3;
            this.buttonDisconnect.Text = "Disconnect";
            this.buttonDisconnect.UseVisualStyleBackColor = true;
            this.buttonDisconnect.Click += new System.EventHandler(this.buttonDisconnect_Click);
            // 
            // buttonConnect
            // 
            this.buttonConnect.Location = new System.Drawing.Point(6, 45);
            this.buttonConnect.Name = "buttonConnect";
            this.buttonConnect.Size = new System.Drawing.Size(98, 23);
            this.buttonConnect.TabIndex = 2;
            this.buttonConnect.Text = "Connect";
            this.buttonConnect.UseVisualStyleBackColor = true;
            this.buttonConnect.Click += new System.EventHandler(this.buttonConnect_Click);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(6, 22);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(41, 13);
            this.label1.TabIndex = 1;
            this.label1.Text = "Server:";
            // 
            // textBoxServer
            // 
            this.textBoxServer.Location = new System.Drawing.Point(68, 19);
            this.textBoxServer.Name = "textBoxServer";
            this.textBoxServer.Size = new System.Drawing.Size(139, 20);
            this.textBoxServer.TabIndex = 0;
            // 
            // groupBoxServer
            // 
            this.groupBoxServer.Controls.Add(this.checkBoxLogVerbose);
            this.groupBoxServer.Controls.Add(this.checkBoxServerLog);
            this.groupBoxServer.Controls.Add(this.buttonClosePort);
            this.groupBoxServer.Controls.Add(this.buttonEnumerate);
            this.groupBoxServer.Controls.Add(this.buttonUpdatePorts);
            this.groupBoxServer.Controls.Add(this.comboBoxPorts);
            this.groupBoxServer.Controls.Add(this.numericUpDownBaud);
            this.groupBoxServer.Controls.Add(this.label3);
            this.groupBoxServer.Controls.Add(this.label2);
            this.groupBoxServer.Enabled = false;
            this.groupBoxServer.Location = new System.Drawing.Point(12, 126);
            this.groupBoxServer.Name = "groupBoxServer";
            this.groupBoxServer.Size = new System.Drawing.Size(357, 138);
            this.groupBoxServer.TabIndex = 1;
            this.groupBoxServer.TabStop = false;
            this.groupBoxServer.Text = "Server";
            // 
            // buttonClosePort
            // 
            this.buttonClosePort.Location = new System.Drawing.Point(110, 72);
            this.buttonClosePort.Name = "buttonClosePort";
            this.buttonClosePort.Size = new System.Drawing.Size(98, 23);
            this.buttonClosePort.TabIndex = 10;
            this.buttonClosePort.Text = "Close Port";
            this.buttonClosePort.UseVisualStyleBackColor = true;
            this.buttonClosePort.Click += new System.EventHandler(this.buttonClosePort_Click);
            // 
            // buttonEnumerate
            // 
            this.buttonEnumerate.Location = new System.Drawing.Point(10, 72);
            this.buttonEnumerate.Name = "buttonEnumerate";
            this.buttonEnumerate.Size = new System.Drawing.Size(94, 23);
            this.buttonEnumerate.TabIndex = 9;
            this.buttonEnumerate.Text = "Enumerate";
            this.buttonEnumerate.UseVisualStyleBackColor = true;
            this.buttonEnumerate.Click += new System.EventHandler(this.buttonEnumerate_Click);
            // 
            // buttonUpdatePorts
            // 
            this.buttonUpdatePorts.Location = new System.Drawing.Point(214, 17);
            this.buttonUpdatePorts.Name = "buttonUpdatePorts";
            this.buttonUpdatePorts.Size = new System.Drawing.Size(77, 23);
            this.buttonUpdatePorts.TabIndex = 8;
            this.buttonUpdatePorts.Text = "Update List";
            this.buttonUpdatePorts.UseVisualStyleBackColor = true;
            this.buttonUpdatePorts.Click += new System.EventHandler(this.buttonUpdatePorts_Click);
            // 
            // comboBoxPorts
            // 
            this.comboBoxPorts.FormattingEnabled = true;
            this.comboBoxPorts.Location = new System.Drawing.Point(68, 19);
            this.comboBoxPorts.Name = "comboBoxPorts";
            this.comboBoxPorts.Size = new System.Drawing.Size(139, 21);
            this.comboBoxPorts.TabIndex = 7;
            this.comboBoxPorts.SelectedIndexChanged += new System.EventHandler(this.comboBoxPorts_SelectedIndexChanged);
            // 
            // numericUpDownBaud
            // 
            this.numericUpDownBaud.Location = new System.Drawing.Point(68, 46);
            this.numericUpDownBaud.Maximum = new decimal(new int[] {
            10000000,
            0,
            0,
            0});
            this.numericUpDownBaud.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numericUpDownBaud.Name = "numericUpDownBaud";
            this.numericUpDownBaud.Size = new System.Drawing.Size(139, 20);
            this.numericUpDownBaud.TabIndex = 6;
            this.numericUpDownBaud.Value = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numericUpDownBaud.ValueChanged += new System.EventHandler(this.numericUpDownBaud_ValueChanged);
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(7, 48);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(32, 13);
            this.label3.TabIndex = 5;
            this.label3.Text = "Baud";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(7, 22);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(58, 13);
            this.label2.TabIndex = 3;
            this.label2.Text = "Comm Port";
            // 
            // statusStrip1
            // 
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripStatusLabelStatus});
            this.statusStrip1.Location = new System.Drawing.Point(0, 267);
            this.statusStrip1.Name = "statusStrip1";
            this.statusStrip1.Size = new System.Drawing.Size(512, 22);
            this.statusStrip1.TabIndex = 2;
            this.statusStrip1.Text = "statusStrip1";
            // 
            // toolStripStatusLabelStatus
            // 
            this.toolStripStatusLabelStatus.Name = "toolStripStatusLabelStatus";
            this.toolStripStatusLabelStatus.Size = new System.Drawing.Size(0, 17);
            // 
            // checkBoxServerLog
            // 
            this.checkBoxServerLog.AutoSize = true;
            this.checkBoxServerLog.Location = new System.Drawing.Point(214, 47);
            this.checkBoxServerLog.Name = "checkBoxServerLog";
            this.checkBoxServerLog.Size = new System.Drawing.Size(44, 17);
            this.checkBoxServerLog.TabIndex = 11;
            this.checkBoxServerLog.Text = "Log";
            this.checkBoxServerLog.UseVisualStyleBackColor = true;
            this.checkBoxServerLog.CheckedChanged += new System.EventHandler(this.checkBoxServerLog_CheckedChanged);
            // 
            // checkBoxLogVerbose
            // 
            this.checkBoxLogVerbose.AutoSize = true;
            this.checkBoxLogVerbose.Location = new System.Drawing.Point(213, 76);
            this.checkBoxLogVerbose.Name = "checkBoxLogVerbose";
            this.checkBoxLogVerbose.Size = new System.Drawing.Size(106, 17);
            this.checkBoxLogVerbose.TabIndex = 12;
            this.checkBoxLogVerbose.Text = "Verbose Logging";
            this.checkBoxLogVerbose.UseVisualStyleBackColor = true;
            this.checkBoxLogVerbose.CheckedChanged += new System.EventHandler(this.checkBoxLogVerbose_CheckedChanged);
            // 
            // checkBoxClientLog
            // 
            this.checkBoxClientLog.AutoSize = true;
            this.checkBoxClientLog.Location = new System.Drawing.Point(9, 74);
            this.checkBoxClientLog.Name = "checkBoxClientLog";
            this.checkBoxClientLog.Size = new System.Drawing.Size(44, 17);
            this.checkBoxClientLog.TabIndex = 12;
            this.checkBoxClientLog.Text = "Log";
            this.checkBoxClientLog.UseVisualStyleBackColor = true;
            this.checkBoxClientLog.CheckedChanged += new System.EventHandler(this.checkBoxClientLog_CheckedChanged);
            // 
            // ClientConfig
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(512, 289);
            this.Controls.Add(this.statusStrip1);
            this.Controls.Add(this.groupBoxServer);
            this.Controls.Add(this.groupBoxClient);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Name = "ClientConfig";
            this.Text = "Comms Config";
            this.groupBoxClient.ResumeLayout(false);
            this.groupBoxClient.PerformLayout();
            this.groupBoxServer.ResumeLayout(false);
            this.groupBoxServer.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownBaud)).EndInit();
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.GroupBox groupBoxClient;
        private System.Windows.Forms.Button buttonDisconnect;
        private System.Windows.Forms.Button buttonConnect;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.TextBox textBoxServer;
        private System.Windows.Forms.GroupBox groupBoxServer;
        private System.Windows.Forms.NumericUpDown numericUpDownBaud;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabelStatus;
        private System.Windows.Forms.Button buttonSaveDefault;
        private System.Windows.Forms.Button buttonLoadDefault;
        private System.Windows.Forms.ComboBox comboBoxPorts;
        private System.Windows.Forms.Button buttonUpdatePorts;
        private System.Windows.Forms.Button buttonEnumerate;
        private System.Windows.Forms.Button buttonClosePort;
        private System.Windows.Forms.CheckBox checkBoxLogVerbose;
        private System.Windows.Forms.CheckBox checkBoxServerLog;
        private System.Windows.Forms.CheckBox checkBoxClientLog;
    }
}