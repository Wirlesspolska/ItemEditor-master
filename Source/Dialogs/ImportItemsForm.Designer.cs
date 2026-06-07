using DarkUI.Controls;

namespace ItemEditor.Dialogs
{
    partial class ImportItemsForm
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
            this.instructionLabel = new DarkUI.Controls.DarkLabel();
            this.filePathGroupBox = new DarkUI.Controls.DarkGroupBox();
            this.browseButton = new DarkUI.Controls.DarkButton();
            this.filePathTextBox = new DarkUI.Controls.DarkTextBox();
            this.optionsGroupBox = new DarkUI.Controls.DarkGroupBox();
            this.preserveSidCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.replaceExistingCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.infoLabel = new DarkUI.Controls.DarkLabel();
            this.buttonPanel = new System.Windows.Forms.Panel();
            this.importButton = new DarkUI.Controls.DarkButton();
            this.cancelButton = new DarkUI.Controls.DarkButton();

            this.filePathGroupBox.SuspendLayout();
            this.optionsGroupBox.SuspendLayout();
            this.buttonPanel.SuspendLayout();
            this.SuspendLayout();

            // 
            // instructionLabel
            // 
            this.instructionLabel.AutoSize = true;
            this.instructionLabel.ForeColor = System.Drawing.Color.FromArgb(220, 220, 220);
            this.instructionLabel.Location = new System.Drawing.Point(12, 12);
            this.instructionLabel.Size = new System.Drawing.Size(400, 13);
            this.instructionLabel.Text = "Import items from a SIOTB file. You can replace existing items or add new ones.";

            // 
            // filePathGroupBox
            // 
            this.filePathGroupBox.BorderColor = System.Drawing.Color.FromArgb(51, 51, 55);
            this.filePathGroupBox.Location = new System.Drawing.Point(12, 35);
            this.filePathGroupBox.Size = new System.Drawing.Size(450, 80);
            this.filePathGroupBox.Text = "SIOTB File";
            this.filePathGroupBox.Controls.Add(this.filePathTextBox);
            this.filePathGroupBox.Controls.Add(this.browseButton);

            // 
            // filePathTextBox
            // 
            this.filePathTextBox.Location = new System.Drawing.Point(15, 30);
            this.filePathTextBox.Size = new System.Drawing.Size(340, 23);
            this.filePathTextBox.ReadOnly = true;

            // 
            // browseButton
            // 
            this.browseButton.Location = new System.Drawing.Point(365, 30);
            this.browseButton.Size = new System.Drawing.Size(70, 23);
            this.browseButton.Text = "Browse...";
            this.browseButton.Click += new System.EventHandler(this.BrowseButton_Click);

            // 
            // optionsGroupBox
            // 
            this.optionsGroupBox.BorderColor = System.Drawing.Color.FromArgb(51, 51, 55);
            this.optionsGroupBox.Location = new System.Drawing.Point(12, 125);
            this.optionsGroupBox.Size = new System.Drawing.Size(700, 160);
            this.optionsGroupBox.Text = "Import Options";
            this.optionsGroupBox.Controls.Add(this.preserveSidCheckBox);
            this.optionsGroupBox.Controls.Add(this.replaceExistingCheckBox);

            // 
            // preserveSidCheckBox
            // 
            this.preserveSidCheckBox.AutoSize = false;
            this.preserveSidCheckBox.Checked = true;
            this.preserveSidCheckBox.Location = new System.Drawing.Point(20, 40);
            this.preserveSidCheckBox.Size = new System.Drawing.Size(650, 40);
            this.preserveSidCheckBox.Text = "Preserve Server IDs (recommended) - keeps existing SIDs, only replaces properties";

            // 
            // replaceExistingCheckBox
            // 
            this.replaceExistingCheckBox.AutoSize = false;
            this.replaceExistingCheckBox.Checked = true;
            this.replaceExistingCheckBox.Location = new System.Drawing.Point(20, 100);
            this.replaceExistingCheckBox.Size = new System.Drawing.Size(650, 40);
            this.replaceExistingCheckBox.Text = "Replace existing items - unchecked means only add new items";

            // 
            // infoLabel
            // 
            this.infoLabel.ForeColor = System.Drawing.Color.FromArgb(180, 180, 180);
            this.infoLabel.Location = new System.Drawing.Point(12, 295);
            this.infoLabel.Size = new System.Drawing.Size(700, 80);
            this.infoLabel.Text = "When 'Preserve Server IDs' is checked, items will be matched by their original Server ID " +
                "and all properties (flags, CID, etc.) will be updated while keeping the SID unchanged. " +
                "This is useful for updating item properties without breaking save files.";

            // 
            // buttonPanel
            // 
            this.buttonPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.buttonPanel.Location = new System.Drawing.Point(0, 385);
            this.buttonPanel.Size = new System.Drawing.Size(850, 40);
            this.buttonPanel.Controls.Add(this.importButton);
            this.buttonPanel.Controls.Add(this.cancelButton);

            // 
            // importButton
            // 
            this.importButton.Location = new System.Drawing.Point(681, 8);
            this.importButton.Size = new System.Drawing.Size(75, 23);
            this.importButton.Text = "Import";
            this.importButton.Click += new System.EventHandler(this.ImportButton_Click);

            // 
            // cancelButton
            // 
            this.cancelButton.Location = new System.Drawing.Point(763, 8);
            this.cancelButton.Size = new System.Drawing.Size(75, 23);
            this.cancelButton.Text = "Cancel";
            this.cancelButton.Click += new System.EventHandler(this.CancelButton_Click);

            // 
            // ImportItemsForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(850, 425);
            this.Controls.Add(this.instructionLabel);
            this.Controls.Add(this.filePathGroupBox);
            this.Controls.Add(this.optionsGroupBox);
            this.Controls.Add(this.infoLabel);
            this.Controls.Add(this.buttonPanel);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Import Items";

            this.filePathGroupBox.ResumeLayout(false);
            this.optionsGroupBox.ResumeLayout(false);
            this.optionsGroupBox.PerformLayout();
            this.buttonPanel.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #region Windows Form Designer generated code

        private DarkUI.Controls.DarkLabel instructionLabel;
        private DarkUI.Controls.DarkGroupBox filePathGroupBox;
        private DarkUI.Controls.DarkTextBox filePathTextBox;
        private DarkUI.Controls.DarkButton browseButton;
        private DarkUI.Controls.DarkGroupBox optionsGroupBox;
        private DarkUI.Controls.DarkCheckBox preserveSidCheckBox;
        private DarkUI.Controls.DarkCheckBox replaceExistingCheckBox;
        private DarkUI.Controls.DarkLabel infoLabel;
        private System.Windows.Forms.Panel buttonPanel;
        private DarkUI.Controls.DarkButton importButton;
        private DarkUI.Controls.DarkButton cancelButton;

        #endregion
    }
}