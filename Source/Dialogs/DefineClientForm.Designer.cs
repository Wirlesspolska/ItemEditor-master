namespace ItemEditor.Dialogs
{
    partial class DefineClientForm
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
            this.datSignatureLabel = new DarkUI.Controls.DarkLabel();
            this.sprSignatureLabel = new DarkUI.Controls.DarkLabel();
            this.versionLabel = new DarkUI.Controls.DarkLabel();
            this.versionTextBox = new DarkUI.Controls.DarkTextBox();
            this.descriptionLabel = new DarkUI.Controls.DarkLabel();
            this.descriptionTextBox = new DarkUI.Controls.DarkTextBox();
            this.otbVersionLabel = new DarkUI.Controls.DarkLabel();
            this.otbVersionTextBox = new DarkUI.Controls.DarkTextBox();
            this.saveButton = new DarkUI.Controls.DarkButton();
            this.cancelButton = new DarkUI.Controls.DarkButton();
            this.SuspendLayout();
            //
            // infoLabel
            //
            this.infoLabel.Location = new System.Drawing.Point(12, 9);
            this.infoLabel.Name = "infoLabel";
            this.infoLabel.Size = new System.Drawing.Size(410, 32);
            this.infoLabel.TabIndex = 0;
            //
            // datSignatureLabel
            //
            this.datSignatureLabel.Location = new System.Drawing.Point(12, 44);
            this.datSignatureLabel.Name = "datSignatureLabel";
            this.datSignatureLabel.Size = new System.Drawing.Size(410, 17);
            this.datSignatureLabel.TabIndex = 1;
            //
            // sprSignatureLabel
            //
            this.sprSignatureLabel.Location = new System.Drawing.Point(12, 61);
            this.sprSignatureLabel.Name = "sprSignatureLabel";
            this.sprSignatureLabel.Size = new System.Drawing.Size(410, 17);
            this.sprSignatureLabel.TabIndex = 2;
            //
            // versionLabel
            //
            this.versionLabel.AutoSize = true;
            this.versionLabel.Location = new System.Drawing.Point(12, 88);
            this.versionLabel.Name = "versionLabel";
            this.versionLabel.Size = new System.Drawing.Size(45, 13);
            this.versionLabel.TabIndex = 3;
            this.versionLabel.Text = "Version";
            //
            // versionTextBox
            //
            this.versionTextBox.Location = new System.Drawing.Point(120, 85);
            this.versionTextBox.Name = "versionTextBox";
            this.versionTextBox.Size = new System.Drawing.Size(120, 20);
            this.versionTextBox.TabIndex = 4;
            //
            // descriptionLabel
            //
            this.descriptionLabel.AutoSize = true;
            this.descriptionLabel.Location = new System.Drawing.Point(12, 114);
            this.descriptionLabel.Name = "descriptionLabel";
            this.descriptionLabel.Size = new System.Drawing.Size(60, 13);
            this.descriptionLabel.TabIndex = 5;
            this.descriptionLabel.Text = "Description";
            //
            // descriptionTextBox
            //
            this.descriptionTextBox.Location = new System.Drawing.Point(120, 111);
            this.descriptionTextBox.Name = "descriptionTextBox";
            this.descriptionTextBox.Size = new System.Drawing.Size(302, 20);
            this.descriptionTextBox.TabIndex = 6;
            //
            // otbVersionLabel
            //
            this.otbVersionLabel.AutoSize = true;
            this.otbVersionLabel.Location = new System.Drawing.Point(12, 140);
            this.otbVersionLabel.Name = "otbVersionLabel";
            this.otbVersionLabel.Size = new System.Drawing.Size(66, 13);
            this.otbVersionLabel.TabIndex = 7;
            this.otbVersionLabel.Text = "OTB Version";
            //
            // otbVersionTextBox
            //
            this.otbVersionTextBox.Location = new System.Drawing.Point(120, 137);
            this.otbVersionTextBox.Name = "otbVersionTextBox";
            this.otbVersionTextBox.Size = new System.Drawing.Size(120, 20);
            this.otbVersionTextBox.TabIndex = 8;
            //
            // saveButton
            //
            this.saveButton.Location = new System.Drawing.Point(266, 173);
            this.saveButton.Name = "saveButton";
            this.saveButton.Size = new System.Drawing.Size(75, 23);
            this.saveButton.TabIndex = 9;
            this.saveButton.Text = "Save";
            this.saveButton.Click += new System.EventHandler(this.SaveButton_Click);
            //
            // cancelButton
            //
            this.cancelButton.Location = new System.Drawing.Point(347, 173);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(75, 23);
            this.cancelButton.TabIndex = 10;
            this.cancelButton.Text = "Cancel";
            this.cancelButton.Click += new System.EventHandler(this.CancelButton_Click);
            //
            // DefineClientForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(434, 208);
            this.Controls.Add(this.cancelButton);
            this.Controls.Add(this.saveButton);
            this.Controls.Add(this.otbVersionTextBox);
            this.Controls.Add(this.otbVersionLabel);
            this.Controls.Add(this.descriptionTextBox);
            this.Controls.Add(this.descriptionLabel);
            this.Controls.Add(this.versionTextBox);
            this.Controls.Add(this.versionLabel);
            this.Controls.Add(this.sprSignatureLabel);
            this.Controls.Add(this.datSignatureLabel);
            this.Controls.Add(this.infoLabel);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "DefineClientForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Define Client";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private DarkUI.Controls.DarkLabel infoLabel;
        private DarkUI.Controls.DarkLabel datSignatureLabel;
        private DarkUI.Controls.DarkLabel sprSignatureLabel;
        private DarkUI.Controls.DarkLabel versionLabel;
        private DarkUI.Controls.DarkTextBox versionTextBox;
        private DarkUI.Controls.DarkLabel descriptionLabel;
        private DarkUI.Controls.DarkTextBox descriptionTextBox;
        private DarkUI.Controls.DarkLabel otbVersionLabel;
        private DarkUI.Controls.DarkTextBox otbVersionTextBox;
        private DarkUI.Controls.DarkButton saveButton;
        private DarkUI.Controls.DarkButton cancelButton;
    }
}
