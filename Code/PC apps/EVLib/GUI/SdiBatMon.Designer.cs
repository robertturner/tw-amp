namespace EVLibs.GUI
{
    partial class SdiBatMon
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
            this.components = new System.ComponentModel.Container();
            this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
            this.panel1 = new System.Windows.Forms.Panel();
            this.buttonTurnOffBalance = new System.Windows.Forms.Button();
            this.buttonReadTemps = new System.Windows.Forms.Button();
            this.numericUpDownTestRate = new System.Windows.Forms.NumericUpDown();
            this.checkBoxTestSequence = new System.Windows.Forms.CheckBox();
            this.checkBoxManualMode = new System.Windows.Forms.CheckBox();
            this.buttonReadAll = new System.Windows.Forms.Button();
            this.splitContainer1 = new System.Windows.Forms.SplitContainer();
            this.dataGridViewVoltages = new System.Windows.Forms.DataGridView();
            this.dataGridViewTemps = new System.Windows.Forms.DataGridView();
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.toolStripStatusLabel1 = new System.Windows.Forms.ToolStripStatusLabel();
            this.timer1 = new System.Windows.Forms.Timer(this.components);
            this.tableLayoutPanel1.SuspendLayout();
            this.panel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownTestRate)).BeginInit();
            this.splitContainer1.Panel1.SuspendLayout();
            this.splitContainer1.Panel2.SuspendLayout();
            this.splitContainer1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewVoltages)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewTemps)).BeginInit();
            this.statusStrip1.SuspendLayout();
            this.SuspendLayout();
            // 
            // tableLayoutPanel1
            // 
            this.tableLayoutPanel1.ColumnCount = 1;
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel1.Controls.Add(this.panel1, 0, 0);
            this.tableLayoutPanel1.Controls.Add(this.splitContainer1, 0, 1);
            this.tableLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel1.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanel1.Name = "tableLayoutPanel1";
            this.tableLayoutPanel1.RowCount = 2;
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 60F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanel1.Size = new System.Drawing.Size(656, 400);
            this.tableLayoutPanel1.TabIndex = 0;
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.buttonTurnOffBalance);
            this.panel1.Controls.Add(this.buttonReadTemps);
            this.panel1.Controls.Add(this.numericUpDownTestRate);
            this.panel1.Controls.Add(this.checkBoxTestSequence);
            this.panel1.Controls.Add(this.checkBoxManualMode);
            this.panel1.Controls.Add(this.buttonReadAll);
            this.panel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel1.Location = new System.Drawing.Point(3, 3);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(650, 54);
            this.panel1.TabIndex = 2;
            // 
            // buttonTurnOffBalance
            // 
            this.buttonTurnOffBalance.Location = new System.Drawing.Point(113, 28);
            this.buttonTurnOffBalance.Name = "buttonTurnOffBalance";
            this.buttonTurnOffBalance.Size = new System.Drawing.Size(104, 23);
            this.buttonTurnOffBalance.TabIndex = 5;
            this.buttonTurnOffBalance.Text = "Turn off all balance";
            this.buttonTurnOffBalance.UseVisualStyleBackColor = true;
            this.buttonTurnOffBalance.Click += new System.EventHandler(this.buttonTurnOffBalance_Click);
            // 
            // buttonReadTemps
            // 
            this.buttonReadTemps.Location = new System.Drawing.Point(3, 28);
            this.buttonReadTemps.Name = "buttonReadTemps";
            this.buttonReadTemps.Size = new System.Drawing.Size(104, 23);
            this.buttonReadTemps.TabIndex = 4;
            this.buttonReadTemps.Text = "Read Temps";
            this.buttonReadTemps.UseVisualStyleBackColor = true;
            this.buttonReadTemps.Click += new System.EventHandler(this.buttonReadTemps_Click);
            // 
            // numericUpDownTestRate
            // 
            this.numericUpDownTestRate.Increment = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.numericUpDownTestRate.Location = new System.Drawing.Point(319, 6);
            this.numericUpDownTestRate.Maximum = new decimal(new int[] {
            10000,
            0,
            0,
            0});
            this.numericUpDownTestRate.Minimum = new decimal(new int[] {
            10,
            0,
            0,
            0});
            this.numericUpDownTestRate.Name = "numericUpDownTestRate";
            this.numericUpDownTestRate.Size = new System.Drawing.Size(120, 20);
            this.numericUpDownTestRate.TabIndex = 3;
            this.numericUpDownTestRate.Value = new decimal(new int[] {
            500,
            0,
            0,
            0});
            this.numericUpDownTestRate.ValueChanged += new System.EventHandler(this.numericUpDownTestRate_ValueChanged);
            // 
            // checkBoxTestSequence
            // 
            this.checkBoxTestSequence.AutoSize = true;
            this.checkBoxTestSequence.Location = new System.Drawing.Point(211, 7);
            this.checkBoxTestSequence.Name = "checkBoxTestSequence";
            this.checkBoxTestSequence.Size = new System.Drawing.Size(102, 17);
            this.checkBoxTestSequence.TabIndex = 2;
            this.checkBoxTestSequence.Text = "Test Sequence!";
            this.checkBoxTestSequence.UseVisualStyleBackColor = true;
            this.checkBoxTestSequence.CheckedChanged += new System.EventHandler(this.checkBoxTestSequence_CheckedChanged);
            // 
            // checkBoxManualMode
            // 
            this.checkBoxManualMode.AutoSize = true;
            this.checkBoxManualMode.Location = new System.Drawing.Point(113, 7);
            this.checkBoxManualMode.Name = "checkBoxManualMode";
            this.checkBoxManualMode.Size = new System.Drawing.Size(92, 17);
            this.checkBoxManualMode.TabIndex = 1;
            this.checkBoxManualMode.Text = "Override BMS";
            this.checkBoxManualMode.UseVisualStyleBackColor = true;
            this.checkBoxManualMode.CheckedChanged += new System.EventHandler(this.checkBoxManualMode_CheckedChanged);
            // 
            // buttonReadAll
            // 
            this.buttonReadAll.Location = new System.Drawing.Point(3, 3);
            this.buttonReadAll.Name = "buttonReadAll";
            this.buttonReadAll.Size = new System.Drawing.Size(104, 23);
            this.buttonReadAll.TabIndex = 0;
            this.buttonReadAll.Text = "Read All";
            this.buttonReadAll.UseVisualStyleBackColor = true;
            this.buttonReadAll.Click += new System.EventHandler(this.buttonReadAll_Click);
            // 
            // splitContainer1
            // 
            this.splitContainer1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitContainer1.Location = new System.Drawing.Point(3, 63);
            this.splitContainer1.Name = "splitContainer1";
            // 
            // splitContainer1.Panel1
            // 
            this.splitContainer1.Panel1.Controls.Add(this.dataGridViewVoltages);
            // 
            // splitContainer1.Panel2
            // 
            this.splitContainer1.Panel2.Controls.Add(this.dataGridViewTemps);
            this.splitContainer1.Size = new System.Drawing.Size(650, 334);
            this.splitContainer1.SplitterDistance = 360;
            this.splitContainer1.TabIndex = 3;
            // 
            // dataGridViewVoltages
            // 
            this.dataGridViewVoltages.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridViewVoltages.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dataGridViewVoltages.Location = new System.Drawing.Point(0, 0);
            this.dataGridViewVoltages.Name = "dataGridViewVoltages";
            this.dataGridViewVoltages.Size = new System.Drawing.Size(360, 334);
            this.dataGridViewVoltages.TabIndex = 1;
            this.dataGridViewVoltages.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dataGridView1_CellContentClick);
            // 
            // dataGridViewTemps
            // 
            this.dataGridViewTemps.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridViewTemps.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dataGridViewTemps.Location = new System.Drawing.Point(0, 0);
            this.dataGridViewTemps.Name = "dataGridViewTemps";
            this.dataGridViewTemps.Size = new System.Drawing.Size(286, 334);
            this.dataGridViewTemps.TabIndex = 2;
            // 
            // statusStrip1
            // 
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripStatusLabel1});
            this.statusStrip1.Location = new System.Drawing.Point(0, 400);
            this.statusStrip1.Name = "statusStrip1";
            this.statusStrip1.Size = new System.Drawing.Size(656, 22);
            this.statusStrip1.TabIndex = 0;
            this.statusStrip1.Text = "statusStrip1";
            // 
            // toolStripStatusLabel1
            // 
            this.toolStripStatusLabel1.Name = "toolStripStatusLabel1";
            this.toolStripStatusLabel1.Size = new System.Drawing.Size(0, 17);
            // 
            // timer1
            // 
            this.timer1.Tick += new System.EventHandler(this.timer1_Tick);
            // 
            // SdiBatMon
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(656, 422);
            this.Controls.Add(this.tableLayoutPanel1);
            this.Controls.Add(this.statusStrip1);
            this.Name = "SdiBatMon";
            this.Text = "SdiBatMon";
            this.Load += new System.EventHandler(this.SdiBatMon_Load);
            this.tableLayoutPanel1.ResumeLayout(false);
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownTestRate)).EndInit();
            this.splitContainer1.Panel1.ResumeLayout(false);
            this.splitContainer1.Panel2.ResumeLayout(false);
            this.splitContainer1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewVoltages)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewTemps)).EndInit();
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Button buttonReadAll;
        protected System.Windows.Forms.DataGridView dataGridViewVoltages;
        protected System.Windows.Forms.StatusStrip statusStrip1;
        protected System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabel1;
        private System.Windows.Forms.CheckBox checkBoxManualMode;
        private System.Windows.Forms.CheckBox checkBoxTestSequence;
        private System.Windows.Forms.NumericUpDown numericUpDownTestRate;
        private System.Windows.Forms.Timer timer1;
        private System.Windows.Forms.SplitContainer splitContainer1;
        protected System.Windows.Forms.DataGridView dataGridViewTemps;
        private System.Windows.Forms.Button buttonReadTemps;
        private System.Windows.Forms.Button buttonTurnOffBalance;
    }
}