namespace ItemEditor.Dialogs
{
    partial class ClientLoadFlagsForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.infoLabel = new DarkUI.Controls.DarkLabel();
            this.extendedCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.frameDurationsCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.transparencyCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.retryButton = new DarkUI.Controls.DarkButton();
            this.cancelButton = new DarkUI.Controls.DarkButton();
            this.SuspendLayout();
            //
            // infoLabel
            //
            this.infoLabel.Location = new System.Drawing.Point(12, 9);
            this.infoLabel.Name = "infoLabel";
            this.infoLabel.Size = new System.Drawing.Size(410, 40);
            this.infoLabel.TabIndex = 0;
            //
            // extendedCheckBox
            //
            this.extendedCheckBox.AutoSize = true;
            this.extendedCheckBox.Location = new System.Drawing.Point(15, 58);
            this.extendedCheckBox.Name = "extendedCheckBox";
            this.extendedCheckBox.Size = new System.Drawing.Size(71, 17);
            this.extendedCheckBox.ForeColor = DarkUI.Config.Colors.LightText;
            this.extendedCheckBox.TabIndex = 1;
            this.extendedCheckBox.Text = "Extended";
            //
            // frameDurationsCheckBox
            //
            this.frameDurationsCheckBox.AutoSize = true;
            this.frameDurationsCheckBox.Location = new System.Drawing.Point(15, 81);
            this.frameDurationsCheckBox.Name = "frameDurationsCheckBox";
            this.frameDurationsCheckBox.Size = new System.Drawing.Size(103, 17);
            this.frameDurationsCheckBox.ForeColor = DarkUI.Config.Colors.LightText;
            this.frameDurationsCheckBox.TabIndex = 2;
            this.frameDurationsCheckBox.Text = "Frame Durations";
            //
            // transparencyCheckBox
            //
            this.transparencyCheckBox.AutoSize = true;
            this.transparencyCheckBox.Location = new System.Drawing.Point(15, 104);
            this.transparencyCheckBox.Name = "transparencyCheckBox";
            this.transparencyCheckBox.Size = new System.Drawing.Size(91, 17);
            this.transparencyCheckBox.ForeColor = DarkUI.Config.Colors.LightText;
            this.transparencyCheckBox.TabIndex = 3;
            this.transparencyCheckBox.Text = "Transparency";
            //
            // retryButton
            //
            this.retryButton.Location = new System.Drawing.Point(266, 136);
            this.retryButton.Name = "retryButton";
            this.retryButton.Size = new System.Drawing.Size(75, 23);
            this.retryButton.TabIndex = 4;
            this.retryButton.Text = "Retry";
            this.retryButton.Click += new System.EventHandler(this.RetryButton_Click);
            //
            // cancelButton
            //
            this.cancelButton.Location = new System.Drawing.Point(347, 136);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(75, 23);
            this.cancelButton.TabIndex = 5;
            this.cancelButton.Text = "Cancel";
            this.cancelButton.Click += new System.EventHandler(this.CancelButton_Click);
            //
            // ClientLoadFlagsForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(434, 171);
            this.Controls.Add(this.cancelButton);
            this.Controls.Add(this.retryButton);
            this.Controls.Add(this.transparencyCheckBox);
            this.Controls.Add(this.frameDurationsCheckBox);
            this.Controls.Add(this.extendedCheckBox);
            this.Controls.Add(this.infoLabel);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ClientLoadFlagsForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Client Load Options";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private DarkUI.Controls.DarkLabel infoLabel;
        private DarkUI.Controls.DarkCheckBox extendedCheckBox;
        private DarkUI.Controls.DarkCheckBox frameDurationsCheckBox;
        private DarkUI.Controls.DarkCheckBox transparencyCheckBox;
        private DarkUI.Controls.DarkButton retryButton;
        private DarkUI.Controls.DarkButton cancelButton;
    }
}
