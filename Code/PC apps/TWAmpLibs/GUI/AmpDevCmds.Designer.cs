namespace TWAmpLibs.GUI
{
    partial class AmpDevCmds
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
            PresentationControls.CheckBoxProperties checkBoxProperties1 = new PresentationControls.CheckBoxProperties();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.label3 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.numericUpDownRxLen = new System.Windows.Forms.NumericUpDown();
            this.textBoxTxData = new System.Windows.Forms.TextBox();
            this.numericUpDownAddr = new System.Windows.Forms.NumericUpDown();
            this.buttonI2Ctx = new System.Windows.Forms.Button();
            this.textBoxLog = new System.Windows.Forms.TextBox();
            this.buttonClearLog = new System.Windows.Forms.Button();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.comboBoxParams = new System.Windows.Forms.ComboBox();
            this.label6 = new System.Windows.Forms.Label();
            this.buttonGetParam = new System.Windows.Forms.Button();
            this.groupBox3 = new System.Windows.Forms.GroupBox();
            this.comboBoxVars = new System.Windows.Forms.ComboBox();
            this.label4 = new System.Windows.Forms.Label();
            this.buttonGetVar = new System.Windows.Forms.Button();
            this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
            this.panel1 = new System.Windows.Forms.Panel();
            this.groupBox6 = new System.Windows.Forms.GroupBox();
            this.numericUpDownEventRate = new System.Windows.Forms.NumericUpDown();
            this.label8 = new System.Windows.Forms.Label();
            this.buttonSetEvents = new System.Windows.Forms.Button();
            this.checkBoxComboBoxEvents = new PresentationControls.CheckBoxComboBox();
            this.buttonGetEvents = new System.Windows.Forms.Button();
            this.groupBox5 = new System.Windows.Forms.GroupBox();
            this.numericUpDownUserAddr = new System.Windows.Forms.NumericUpDown();
            this.label7 = new System.Windows.Forms.Label();
            this.buttonGetUser = new System.Windows.Forms.Button();
            this.groupBox4 = new System.Windows.Forms.GroupBox();
            this.numericUpDownSetParamVal = new System.Windows.Forms.NumericUpDown();
            this.comboBoxSetParams = new System.Windows.Forms.ComboBox();
            this.label5 = new System.Windows.Forms.Label();
            this.buttonSetParam = new System.Windows.Forms.Button();
            this.groupBox7 = new System.Windows.Forms.GroupBox();
            this.comboBoxForceEvent = new System.Windows.Forms.ComboBox();
            this.label9 = new System.Windows.Forms.Label();
            this.buttonForceEvent = new System.Windows.Forms.Button();
            this.groupBox1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownRxLen)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownAddr)).BeginInit();
            this.groupBox2.SuspendLayout();
            this.groupBox3.SuspendLayout();
            this.tableLayoutPanel1.SuspendLayout();
            this.panel1.SuspendLayout();
            this.groupBox6.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownEventRate)).BeginInit();
            this.groupBox5.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownUserAddr)).BeginInit();
            this.groupBox4.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownSetParamVal)).BeginInit();
            this.groupBox7.SuspendLayout();
            this.SuspendLayout();
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.label3);
            this.groupBox1.Controls.Add(this.label2);
            this.groupBox1.Controls.Add(this.label1);
            this.groupBox1.Controls.Add(this.numericUpDownRxLen);
            this.groupBox1.Controls.Add(this.textBoxTxData);
            this.groupBox1.Controls.Add(this.numericUpDownAddr);
            this.groupBox1.Controls.Add(this.buttonI2Ctx);
            this.groupBox1.Location = new System.Drawing.Point(4, 118);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(236, 109);
            this.groupBox1.TabIndex = 0;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "I2C Transfer";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(11, 81);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(43, 13);
            this.label3.TabIndex = 32;
            this.label3.Text = "Rx num";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(11, 48);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(43, 13);
            this.label2.TabIndex = 31;
            this.label2.Text = "Tx data";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(11, 21);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(53, 13);
            this.label1.TabIndex = 30;
            this.label1.Text = "Dest addr";
            // 
            // numericUpDownRxLen
            // 
            this.numericUpDownRxLen.Location = new System.Drawing.Point(70, 77);
            this.numericUpDownRxLen.Maximum = new decimal(new int[] {
            255,
            0,
            0,
            0});
            this.numericUpDownRxLen.Name = "numericUpDownRxLen";
            this.numericUpDownRxLen.Size = new System.Drawing.Size(75, 20);
            this.numericUpDownRxLen.TabIndex = 29;
            // 
            // textBoxTxData
            // 
            this.textBoxTxData.Location = new System.Drawing.Point(70, 48);
            this.textBoxTxData.Name = "textBoxTxData";
            this.textBoxTxData.Size = new System.Drawing.Size(156, 20);
            this.textBoxTxData.TabIndex = 28;
            // 
            // numericUpDownAddr
            // 
            this.numericUpDownAddr.Location = new System.Drawing.Point(70, 19);
            this.numericUpDownAddr.Maximum = new decimal(new int[] {
            255,
            0,
            0,
            0});
            this.numericUpDownAddr.Name = "numericUpDownAddr";
            this.numericUpDownAddr.Size = new System.Drawing.Size(75, 20);
            this.numericUpDownAddr.TabIndex = 27;
            // 
            // buttonI2Ctx
            // 
            this.buttonI2Ctx.Location = new System.Drawing.Point(151, 76);
            this.buttonI2Ctx.Name = "buttonI2Ctx";
            this.buttonI2Ctx.Size = new System.Drawing.Size(75, 23);
            this.buttonI2Ctx.TabIndex = 26;
            this.buttonI2Ctx.Text = "Transfer";
            this.buttonI2Ctx.UseVisualStyleBackColor = true;
            this.buttonI2Ctx.Click += new System.EventHandler(this.buttonI2Ctx_Click);
            // 
            // textBoxLog
            // 
            this.textBoxLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBoxLog.Location = new System.Drawing.Point(3, 243);
            this.textBoxLog.Multiline = true;
            this.textBoxLog.Name = "textBoxLog";
            this.textBoxLog.ReadOnly = true;
            this.textBoxLog.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.textBoxLog.Size = new System.Drawing.Size(853, 539);
            this.textBoxLog.TabIndex = 1;
            // 
            // buttonClearLog
            // 
            this.buttonClearLog.Location = new System.Drawing.Point(246, 198);
            this.buttonClearLog.Name = "buttonClearLog";
            this.buttonClearLog.Size = new System.Drawing.Size(75, 23);
            this.buttonClearLog.TabIndex = 27;
            this.buttonClearLog.Text = "Clear Log";
            this.buttonClearLog.UseVisualStyleBackColor = true;
            this.buttonClearLog.Click += new System.EventHandler(this.buttonClearLog_Click);
            // 
            // groupBox2
            // 
            this.groupBox2.Controls.Add(this.comboBoxParams);
            this.groupBox2.Controls.Add(this.label6);
            this.groupBox2.Controls.Add(this.buttonGetParam);
            this.groupBox2.Location = new System.Drawing.Point(4, 3);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Size = new System.Drawing.Size(282, 50);
            this.groupBox2.TabIndex = 28;
            this.groupBox2.TabStop = false;
            this.groupBox2.Text = "Get Param";
            // 
            // comboBoxParams
            // 
            this.comboBoxParams.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxParams.FormattingEnabled = true;
            this.comboBoxParams.Location = new System.Drawing.Point(51, 18);
            this.comboBoxParams.Name = "comboBoxParams";
            this.comboBoxParams.Size = new System.Drawing.Size(140, 21);
            this.comboBoxParams.TabIndex = 31;
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(11, 21);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(37, 13);
            this.label6.TabIndex = 30;
            this.label6.Text = "Param";
            // 
            // buttonGetParam
            // 
            this.buttonGetParam.Location = new System.Drawing.Point(197, 17);
            this.buttonGetParam.Name = "buttonGetParam";
            this.buttonGetParam.Size = new System.Drawing.Size(75, 23);
            this.buttonGetParam.TabIndex = 26;
            this.buttonGetParam.Text = "Get Param";
            this.buttonGetParam.UseVisualStyleBackColor = true;
            this.buttonGetParam.Click += new System.EventHandler(this.buttonGetParam_Click);
            // 
            // groupBox3
            // 
            this.groupBox3.Controls.Add(this.comboBoxVars);
            this.groupBox3.Controls.Add(this.label4);
            this.groupBox3.Controls.Add(this.buttonGetVar);
            this.groupBox3.Location = new System.Drawing.Point(4, 62);
            this.groupBox3.Name = "groupBox3";
            this.groupBox3.Size = new System.Drawing.Size(282, 50);
            this.groupBox3.TabIndex = 29;
            this.groupBox3.TabStop = false;
            this.groupBox3.Text = "Get Var";
            // 
            // comboBoxVars
            // 
            this.comboBoxVars.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxVars.FormattingEnabled = true;
            this.comboBoxVars.Location = new System.Drawing.Point(51, 18);
            this.comboBoxVars.Name = "comboBoxVars";
            this.comboBoxVars.Size = new System.Drawing.Size(140, 21);
            this.comboBoxVars.TabIndex = 32;
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(11, 21);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(23, 13);
            this.label4.TabIndex = 30;
            this.label4.Text = "Var";
            // 
            // buttonGetVar
            // 
            this.buttonGetVar.Location = new System.Drawing.Point(197, 17);
            this.buttonGetVar.Name = "buttonGetVar";
            this.buttonGetVar.Size = new System.Drawing.Size(75, 23);
            this.buttonGetVar.TabIndex = 26;
            this.buttonGetVar.Text = "Get Var";
            this.buttonGetVar.UseVisualStyleBackColor = true;
            this.buttonGetVar.Click += new System.EventHandler(this.buttonGetVar_Click);
            // 
            // tableLayoutPanel1
            // 
            this.tableLayoutPanel1.ColumnCount = 1;
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tableLayoutPanel1.Controls.Add(this.panel1, 0, 0);
            this.tableLayoutPanel1.Controls.Add(this.textBoxLog, 0, 1);
            this.tableLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel1.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanel1.Name = "tableLayoutPanel1";
            this.tableLayoutPanel1.RowCount = 2;
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 240F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel1.Size = new System.Drawing.Size(859, 785);
            this.tableLayoutPanel1.TabIndex = 30;
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.groupBox7);
            this.panel1.Controls.Add(this.groupBox6);
            this.panel1.Controls.Add(this.groupBox5);
            this.panel1.Controls.Add(this.groupBox4);
            this.panel1.Controls.Add(this.buttonClearLog);
            this.panel1.Controls.Add(this.groupBox3);
            this.panel1.Controls.Add(this.groupBox1);
            this.panel1.Controls.Add(this.groupBox2);
            this.panel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel1.Location = new System.Drawing.Point(3, 3);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(853, 234);
            this.panel1.TabIndex = 0;
            // 
            // groupBox6
            // 
            this.groupBox6.Controls.Add(this.numericUpDownEventRate);
            this.groupBox6.Controls.Add(this.label8);
            this.groupBox6.Controls.Add(this.buttonSetEvents);
            this.groupBox6.Controls.Add(this.checkBoxComboBoxEvents);
            this.groupBox6.Controls.Add(this.buttonGetEvents);
            this.groupBox6.Location = new System.Drawing.Point(246, 118);
            this.groupBox6.Name = "groupBox6";
            this.groupBox6.Size = new System.Drawing.Size(276, 74);
            this.groupBox6.TabIndex = 32;
            this.groupBox6.TabStop = false;
            this.groupBox6.Text = "Get User Data";
            // 
            // numericUpDownEventRate
            // 
            this.numericUpDownEventRate.Location = new System.Drawing.Point(60, 46);
            this.numericUpDownEventRate.Maximum = new decimal(new int[] {
            65535,
            0,
            0,
            0});
            this.numericUpDownEventRate.Name = "numericUpDownEventRate";
            this.numericUpDownEventRate.Size = new System.Drawing.Size(75, 20);
            this.numericUpDownEventRate.TabIndex = 34;
            // 
            // label8
            // 
            this.label8.AutoSize = true;
            this.label8.Location = new System.Drawing.Point(11, 51);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(30, 13);
            this.label8.TabIndex = 33;
            this.label8.Text = "Rate";
            // 
            // buttonSetEvents
            // 
            this.buttonSetEvents.Location = new System.Drawing.Point(190, 43);
            this.buttonSetEvents.Name = "buttonSetEvents";
            this.buttonSetEvents.Size = new System.Drawing.Size(75, 23);
            this.buttonSetEvents.TabIndex = 32;
            this.buttonSetEvents.Text = "Set Events";
            this.buttonSetEvents.UseVisualStyleBackColor = true;
            this.buttonSetEvents.Click += new System.EventHandler(this.buttonSetEvents_Click);
            // 
            // checkBoxComboBoxEvents
            // 
            checkBoxProperties1.ForeColor = System.Drawing.SystemColors.ControlText;
            this.checkBoxComboBoxEvents.CheckBoxProperties = checkBoxProperties1;
            this.checkBoxComboBoxEvents.DisplayMemberSingleItem = "";
            this.checkBoxComboBoxEvents.FormattingEnabled = true;
            this.checkBoxComboBoxEvents.Location = new System.Drawing.Point(14, 17);
            this.checkBoxComboBoxEvents.Name = "checkBoxComboBoxEvents";
            this.checkBoxComboBoxEvents.Size = new System.Drawing.Size(170, 21);
            this.checkBoxComboBoxEvents.TabIndex = 31;
            // 
            // buttonGetEvents
            // 
            this.buttonGetEvents.Location = new System.Drawing.Point(190, 16);
            this.buttonGetEvents.Name = "buttonGetEvents";
            this.buttonGetEvents.Size = new System.Drawing.Size(75, 23);
            this.buttonGetEvents.TabIndex = 26;
            this.buttonGetEvents.Text = "Get Events";
            this.buttonGetEvents.UseVisualStyleBackColor = true;
            this.buttonGetEvents.Click += new System.EventHandler(this.buttonGetEvents_Click);
            // 
            // groupBox5
            // 
            this.groupBox5.Controls.Add(this.numericUpDownUserAddr);
            this.groupBox5.Controls.Add(this.label7);
            this.groupBox5.Controls.Add(this.buttonGetUser);
            this.groupBox5.Location = new System.Drawing.Point(292, 62);
            this.groupBox5.Name = "groupBox5";
            this.groupBox5.Size = new System.Drawing.Size(282, 50);
            this.groupBox5.TabIndex = 31;
            this.groupBox5.TabStop = false;
            this.groupBox5.Text = "Get User Data";
            // 
            // numericUpDownUserAddr
            // 
            this.numericUpDownUserAddr.Location = new System.Drawing.Point(46, 19);
            this.numericUpDownUserAddr.Maximum = new decimal(new int[] {
            65535,
            0,
            0,
            0});
            this.numericUpDownUserAddr.Name = "numericUpDownUserAddr";
            this.numericUpDownUserAddr.Size = new System.Drawing.Size(147, 20);
            this.numericUpDownUserAddr.TabIndex = 32;
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Location = new System.Drawing.Point(11, 21);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(29, 13);
            this.label7.TabIndex = 30;
            this.label7.Text = "Addr";
            // 
            // buttonGetUser
            // 
            this.buttonGetUser.Location = new System.Drawing.Point(199, 17);
            this.buttonGetUser.Name = "buttonGetUser";
            this.buttonGetUser.Size = new System.Drawing.Size(75, 23);
            this.buttonGetUser.TabIndex = 26;
            this.buttonGetUser.Text = "Get Word";
            this.buttonGetUser.UseVisualStyleBackColor = true;
            this.buttonGetUser.Click += new System.EventHandler(this.buttonGetUser_Click);
            // 
            // groupBox4
            // 
            this.groupBox4.Controls.Add(this.numericUpDownSetParamVal);
            this.groupBox4.Controls.Add(this.comboBoxSetParams);
            this.groupBox4.Controls.Add(this.label5);
            this.groupBox4.Controls.Add(this.buttonSetParam);
            this.groupBox4.Location = new System.Drawing.Point(292, 3);
            this.groupBox4.Name = "groupBox4";
            this.groupBox4.Size = new System.Drawing.Size(370, 50);
            this.groupBox4.TabIndex = 30;
            this.groupBox4.TabStop = false;
            this.groupBox4.Text = "Set Param";
            // 
            // numericUpDownSetParamVal
            // 
            this.numericUpDownSetParamVal.DecimalPlaces = 3;
            this.numericUpDownSetParamVal.Location = new System.Drawing.Point(199, 19);
            this.numericUpDownSetParamVal.Maximum = new decimal(new int[] {
            65535,
            0,
            0,
            0});
            this.numericUpDownSetParamVal.Minimum = new decimal(new int[] {
            65535,
            0,
            0,
            -2147483648});
            this.numericUpDownSetParamVal.Name = "numericUpDownSetParamVal";
            this.numericUpDownSetParamVal.Size = new System.Drawing.Size(80, 20);
            this.numericUpDownSetParamVal.TabIndex = 31;
            // 
            // comboBoxSetParams
            // 
            this.comboBoxSetParams.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxSetParams.FormattingEnabled = true;
            this.comboBoxSetParams.Location = new System.Drawing.Point(54, 18);
            this.comboBoxSetParams.MaxDropDownItems = 99;
            this.comboBoxSetParams.Name = "comboBoxSetParams";
            this.comboBoxSetParams.Size = new System.Drawing.Size(140, 21);
            this.comboBoxSetParams.TabIndex = 31;
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Location = new System.Drawing.Point(11, 21);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(37, 13);
            this.label5.TabIndex = 30;
            this.label5.Text = "Param";
            // 
            // buttonSetParam
            // 
            this.buttonSetParam.Location = new System.Drawing.Point(285, 17);
            this.buttonSetParam.Name = "buttonSetParam";
            this.buttonSetParam.Size = new System.Drawing.Size(75, 23);
            this.buttonSetParam.TabIndex = 26;
            this.buttonSetParam.Text = "Set Param";
            this.buttonSetParam.UseVisualStyleBackColor = true;
            this.buttonSetParam.Click += new System.EventHandler(this.buttonSetParam_Click);
            // 
            // groupBox7
            // 
            this.groupBox7.Controls.Add(this.comboBoxForceEvent);
            this.groupBox7.Controls.Add(this.label9);
            this.groupBox7.Controls.Add(this.buttonForceEvent);
            this.groupBox7.Location = new System.Drawing.Point(528, 118);
            this.groupBox7.Name = "groupBox7";
            this.groupBox7.Size = new System.Drawing.Size(282, 50);
            this.groupBox7.TabIndex = 33;
            this.groupBox7.TabStop = false;
            this.groupBox7.Text = "Force UI Event";
            // 
            // comboBoxForceEvent
            // 
            this.comboBoxForceEvent.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxForceEvent.FormattingEnabled = true;
            this.comboBoxForceEvent.Location = new System.Drawing.Point(51, 18);
            this.comboBoxForceEvent.Name = "comboBoxForceEvent";
            this.comboBoxForceEvent.Size = new System.Drawing.Size(140, 21);
            this.comboBoxForceEvent.TabIndex = 32;
            // 
            // label9
            // 
            this.label9.AutoSize = true;
            this.label9.Location = new System.Drawing.Point(11, 21);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(35, 13);
            this.label9.TabIndex = 30;
            this.label9.Text = "Event";
            // 
            // buttonForceEvent
            // 
            this.buttonForceEvent.Location = new System.Drawing.Point(197, 17);
            this.buttonForceEvent.Name = "buttonForceEvent";
            this.buttonForceEvent.Size = new System.Drawing.Size(75, 23);
            this.buttonForceEvent.TabIndex = 26;
            this.buttonForceEvent.Text = "Send Event";
            this.buttonForceEvent.UseVisualStyleBackColor = true;
            this.buttonForceEvent.Click += new System.EventHandler(this.buttonForceEvent_Click);
            // 
            // AmpDevCmds
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(859, 785);
            this.Controls.Add(this.tableLayoutPanel1);
            this.Name = "AmpDevCmds";
            this.Text = "Dev Cmds";
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownRxLen)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownAddr)).EndInit();
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            this.groupBox3.ResumeLayout(false);
            this.groupBox3.PerformLayout();
            this.tableLayoutPanel1.ResumeLayout(false);
            this.tableLayoutPanel1.PerformLayout();
            this.panel1.ResumeLayout(false);
            this.groupBox6.ResumeLayout(false);
            this.groupBox6.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownEventRate)).EndInit();
            this.groupBox5.ResumeLayout(false);
            this.groupBox5.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownUserAddr)).EndInit();
            this.groupBox4.ResumeLayout(false);
            this.groupBox4.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownSetParamVal)).EndInit();
            this.groupBox7.ResumeLayout(false);
            this.groupBox7.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.NumericUpDown numericUpDownRxLen;
        private System.Windows.Forms.TextBox textBoxTxData;
        private System.Windows.Forms.NumericUpDown numericUpDownAddr;
        private System.Windows.Forms.Button buttonI2Ctx;
        private System.Windows.Forms.TextBox textBoxLog;
        private System.Windows.Forms.Button buttonClearLog;
        private System.Windows.Forms.GroupBox groupBox2;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.Button buttonGetParam;
        private System.Windows.Forms.GroupBox groupBox3;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Button buttonGetVar;
        private System.Windows.Forms.ComboBox comboBoxParams;
        private System.Windows.Forms.ComboBox comboBoxVars;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.GroupBox groupBox4;
        private System.Windows.Forms.ComboBox comboBoxSetParams;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Button buttonSetParam;
        private System.Windows.Forms.NumericUpDown numericUpDownSetParamVal;
        private System.Windows.Forms.GroupBox groupBox5;
        private System.Windows.Forms.NumericUpDown numericUpDownUserAddr;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.Button buttonGetUser;
        private System.Windows.Forms.GroupBox groupBox6;
        private System.Windows.Forms.Button buttonGetEvents;
        private PresentationControls.CheckBoxComboBox checkBoxComboBoxEvents;
        private System.Windows.Forms.Button buttonSetEvents;
        private System.Windows.Forms.NumericUpDown numericUpDownEventRate;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.GroupBox groupBox7;
        private System.Windows.Forms.ComboBox comboBoxForceEvent;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.Button buttonForceEvent;
    }
}