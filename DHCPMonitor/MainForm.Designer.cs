namespace DHCPMonitor
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        // =====================================================
        // Kontrolki
        // =====================================================
        private System.Windows.Forms.RichTextBox richLog;
        private System.Windows.Forms.Panel       panelBottom;
        private System.Windows.Forms.Button      btnSendNow;
        private System.Windows.Forms.Button      btnStart;
        private System.Windows.Forms.Button      btnStop;
        private System.Windows.Forms.Label       lblStatus;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.richLog     = new System.Windows.Forms.RichTextBox();
            this.panelBottom = new System.Windows.Forms.Panel();
            this.btnSendNow  = new System.Windows.Forms.Button();
            this.btnStart    = new System.Windows.Forms.Button();
            this.btnStop     = new System.Windows.Forms.Button();
            this.lblStatus   = new System.Windows.Forms.Label();

            this.panelBottom.SuspendLayout();
            this.SuspendLayout();

            // -----------------------------------------------
            // richLog  (zamiennik Memo)
            // -----------------------------------------------
            this.richLog.Dock            = System.Windows.Forms.DockStyle.Fill;
            this.richLog.BackColor       = System.Drawing.Color.Black;
            this.richLog.ForeColor       = System.Drawing.Color.Lime;
            this.richLog.Font            = new System.Drawing.Font("Courier New", 9F);
            this.richLog.ReadOnly        = true;
            this.richLog.ScrollBars      = System.Windows.Forms.RichTextBoxScrollBars.Vertical;
            this.richLog.BorderStyle     = System.Windows.Forms.BorderStyle.None;
            this.richLog.TabStop         = false;
            this.richLog.WordWrap        = false;
            this.richLog.Name            = "richLog";

            // -----------------------------------------------
            // panelBottom
            // -----------------------------------------------
            this.panelBottom.Dock        = System.Windows.Forms.DockStyle.Bottom;
            this.panelBottom.Height      = 52;
            this.panelBottom.BackColor   = System.Drawing.SystemColors.Control;
            this.panelBottom.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.panelBottom.Padding     = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this.panelBottom.Controls.Add(this.btnSendNow);
            this.panelBottom.Controls.Add(this.btnStart);
            this.panelBottom.Controls.Add(this.btnStop);
            this.panelBottom.Controls.Add(this.lblStatus);
            this.panelBottom.Name        = "panelBottom";

            // -----------------------------------------------
            // btnSendNow
            // -----------------------------------------------
            this.btnSendNow.Location  = new System.Drawing.Point(8, 11);
            this.btnSendNow.Size      = new System.Drawing.Size(130, 30);
            this.btnSendNow.Text      = "Wyślij teraz";
            this.btnSendNow.Font      = new System.Drawing.Font("Segoe UI", 9F);
            this.btnSendNow.UseVisualStyleBackColor = true;
            this.btnSendNow.Click    += new System.EventHandler(this.btnSendNow_Click);
            this.btnSendNow.Name      = "btnSendNow";

            // -----------------------------------------------
            // btnStart
            // -----------------------------------------------
            this.btnStart.Location  = new System.Drawing.Point(150, 11);
            this.btnStart.Size      = new System.Drawing.Size(100, 30);
            this.btnStart.Text      = "Start";
            this.btnStart.Font      = new System.Drawing.Font("Segoe UI", 9F);
            this.btnStart.BackColor = System.Drawing.Color.FromArgb(198, 239, 206);
            this.btnStart.UseVisualStyleBackColor = false;
            this.btnStart.Click    += new System.EventHandler(this.btnStart_Click);
            this.btnStart.Name      = "btnStart";

            // -----------------------------------------------
            // btnStop
            // -----------------------------------------------
            this.btnStop.Location  = new System.Drawing.Point(262, 11);
            this.btnStop.Size      = new System.Drawing.Size(100, 30);
            this.btnStop.Text      = "Stop";
            this.btnStop.Font      = new System.Drawing.Font("Segoe UI", 9F);
            this.btnStop.BackColor = System.Drawing.Color.FromArgb(255, 199, 206);
            this.btnStop.UseVisualStyleBackColor = false;
            this.btnStop.Enabled   = false;
            this.btnStop.Click    += new System.EventHandler(this.btnStop_Click);
            this.btnStop.Name      = "btnStop";

            // -----------------------------------------------
            // lblStatus
            // -----------------------------------------------
            this.lblStatus.AutoSize  = false;
            this.lblStatus.Location  = new System.Drawing.Point(375, 17);
            this.lblStatus.Size      = new System.Drawing.Size(400, 18);
            this.lblStatus.Font      = new System.Drawing.Font("Segoe UI", 8F);
            this.lblStatus.ForeColor = System.Drawing.Color.DimGray;
            this.lblStatus.Text      = "Monitor serwerów DHCP  •  Wymaga uruchomienia jako Administrator";
            this.lblStatus.Name      = "lblStatus";

            // -----------------------------------------------
            // MainForm
            // -----------------------------------------------
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode       = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize          = new System.Drawing.Size(820, 540);
            this.MinimumSize         = new System.Drawing.Size(640, 400);
            this.Text                = "DHCP Monitor";
            this.StartPosition       = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Controls.Add(this.richLog);
            this.Controls.Add(this.panelBottom);
            this.Name                = "MainForm";

            this.panelBottom.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
