using DarkUI.Controls;

namespace ItemEditor.Dialogs
{
    partial class ExportItemsForm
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
            this.formatGroupBox = new DarkUI.Controls.DarkGroupBox();
            this.siotbRadioButton = new DarkUI.Controls.DarkRadioButton();
            this.csvRadioButton = new DarkUI.Controls.DarkRadioButton();
            this.xmlRadioButton = new DarkUI.Controls.DarkRadioButton();
            this.descriptionLabel = new DarkUI.Controls.DarkLabel();
            this.buttonPanel = new System.Windows.Forms.Panel();
            this.exportButton = new DarkUI.Controls.DarkButton();
            this.cancelButton = new DarkUI.Controls.DarkButton();
            this.instructionLabel = new DarkUI.Controls.DarkLabel();

            this.formatGroupBox.SuspendLayout();
            this.buttonPanel.SuspendLayout();
            this.SuspendLayout();

            // 
            // instructionLabel
            // 
            this.instructionLabel.AutoSize = true;
            this.instructionLabel.ForeColor = System.Drawing.Color.FromArgb(220, 220, 220);
            this.instructionLabel.Location = new System.Drawing.Point(12, 12);
            this.instructionLabel.Name = "instructionLabel";
            this.instructionLabel.Size = new System.Drawing.Size(460, 13);
            this.instructionLabel.TabIndex = 0;
            this.instructionLabel.Text = "Choose the format to export the selected items:";

            // 
            // formatGroupBox
            // 
            this.formatGroupBox.BorderColor = System.Drawing.Color.FromArgb(51, 51, 55);
            this.formatGroupBox.Location = new System.Drawing.Point(12, 35);
            this.formatGroupBox.Name = "formatGroupBox";
            this.formatGroupBox.Size = new System.Drawing.Size(580, 180);
            this.formatGroupBox.TabIndex = 1;
            this.formatGroupBox.TabStop = false;
            this.formatGroupBox.Text = "Export Format";
            this.formatGroupBox.Controls.Add(this.siotbRadioButton);
            this.formatGroupBox.Controls.Add(this.csvRadioButton);
            this.formatGroupBox.Controls.Add(this.xmlRadioButton);

                        // 
            // siotbRadioButton
            // 
            this.siotbRadioButton.AutoSize = true;
            this.siotbRadioButton.Checked = true;
            this.siotbRadioButton.Location = new System.Drawing.Point(15, 30);
            this.siotbRadioButton.MaximumSize = new System.Drawing.Size(540, 0);
            this.siotbRadioButton.Name = "siotbRadioButton";
            this.siotbRadioButton.Size = new System.Drawing.Size(455, 17);
            this.siotbRadioButton.TabIndex = 0;
            this.siotbRadioButton.TabStop = true;
            this.siotbRadioButton.Text = "SIOTB (Single Item OTB) - Custom binary format with all item data";
            

            // 
            // csvRadioButton
            // 
            this.csvRadioButton.AutoSize = true;
            this.csvRadioButton.Location = new System.Drawing.Point(15, 65);
            this.csvRadioButton.MaximumSize = new System.Drawing.Size(540, 0);
            this.csvRadioButton.Name = "csvRadioButton";
            this.csvRadioButton.Size = new System.Drawing.Size(386, 17);
            this.csvRadioButton.TabIndex = 1;
            this.csvRadioButton.TabStop = true;
            this.csvRadioButton.Text = "CSV - Comma-separated values for spreadsheet applications";
          

            // 
            // xmlRadioButton
            // 
            this.xmlRadioButton.AutoSize = true;
            this.xmlRadioButton.Location = new System.Drawing.Point(15, 100);
            this.xmlRadioButton.MaximumSize = new System.Drawing.Size(540, 0);
            this.xmlRadioButton.Name = "xmlRadioButton";
            this.xmlRadioButton.Size = new System.Drawing.Size(378, 17);
            this.xmlRadioButton.TabIndex = 2;
            this.xmlRadioButton.TabStop = true;
            this.xmlRadioButton.Text = "XML - Structured format compatible with OTServ items.xml";
       


            // 
            // descriptionLabel
            // 
            this.descriptionLabel.ForeColor = System.Drawing.Color.FromArgb(180, 180, 180);
            this.descriptionLabel.Location = new System.Drawing.Point(12, 230);
            this.descriptionLabel.Name = "descriptionLabel";
            this.descriptionLabel.Size = new System.Drawing.Size(580, 60);
            this.descriptionLabel.TabIndex = 2;
            this.descriptionLabel.Text = "SIOTB format preserves all data including sprite hashes and can be used for backup/restore. " +
                "CSV is good for analysis in Excel/etc. XML is compatible with OTServ items.xml format.";

            // 
            // buttonPanel
            // 
            this.buttonPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.buttonPanel.Location = new System.Drawing.Point(0, 305);
            this.buttonPanel.Name = "buttonPanel";
            this.buttonPanel.Size = new System.Drawing.Size(604, 50);
            this.buttonPanel.TabIndex = 3;
            this.buttonPanel.Controls.Add(this.exportButton);
            this.buttonPanel.Controls.Add(this.cancelButton);

            // 
            // exportButton
            // 
            this.exportButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.exportButton.Location = new System.Drawing.Point(439, 14);
            this.exportButton.Name = "exportButton";
            this.exportButton.Size = new System.Drawing.Size(75, 23);
            this.exportButton.TabIndex = 0;
            this.exportButton.Text = "Export";
          
            this.exportButton.Click += new System.EventHandler(this.ExportButton_Click);

            // 
            // cancelButton
            // 
            this.cancelButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.cancelButton.Location = new System.Drawing.Point(520, 14);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(75, 23);
            this.cancelButton.TabIndex = 1;
            this.cancelButton.Text = "Cancel";
          
            this.cancelButton.Click += new System.EventHandler(this.CancelButton_Click);

            // 
            // ExportItemsForm
            // 
            this.AcceptButton = this.exportButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.cancelButton;
            this.ClientSize = new System.Drawing.Size(604, 355);
            this.Controls.Add(this.instructionLabel);
            this.Controls.Add(this.formatGroupBox);
            this.Controls.Add(this.descriptionLabel);
            this.Controls.Add(this.buttonPanel);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ExportItemsForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Export Items";

            this.formatGroupBox.ResumeLayout(false);
            this.formatGroupBox.PerformLayout();
            this.buttonPanel.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #region Windows Form Designer generated code

        private DarkUI.Controls.DarkGroupBox formatGroupBox;
        private DarkUI.Controls.DarkRadioButton siotbRadioButton;
        private DarkUI.Controls.DarkRadioButton csvRadioButton;
        private DarkUI.Controls.DarkRadioButton xmlRadioButton;
        private DarkUI.Controls.DarkLabel descriptionLabel;
        private System.Windows.Forms.Panel buttonPanel;
        private DarkUI.Controls.DarkButton exportButton;
        private DarkUI.Controls.DarkButton cancelButton;
        private DarkUI.Controls.DarkLabel instructionLabel;

        #endregion
    }
}