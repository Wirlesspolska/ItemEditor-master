using DarkUI.Controls;
using PluginInterface;
using OTLib.Server.Items;
using System;

namespace ItemEditor.Dialogs
{
    partial class BulkPropertyEditorForm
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
            this.flagsGroupBox = new DarkUI.Controls.DarkGroupBox();
            this.unpassableCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.movableCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.blockMissilesCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.blockPathfinderCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.pickupableCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.stackableCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.readableCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.rotatableCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.hangableCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.hookSouthCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.hookEastCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.hasElevationCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.ignoreLookCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.fullGroundCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.forceUseCheckBox = new DarkUI.Controls.DarkCheckBox();
            this.multiUseCheckBox = new DarkUI.Controls.DarkCheckBox();
            
            this.numericGroupBox = new DarkUI.Controls.DarkGroupBox();
            this.groundSpeedLabel = new DarkUI.Controls.DarkLabel();
            this.groundSpeedTextBox = new DarkUI.Controls.DarkTextBox();
            this.lightLevelLabel = new DarkUI.Controls.DarkLabel();
            this.lightLevelTextBox = new DarkUI.Controls.DarkTextBox();
            this.lightColorLabel = new DarkUI.Controls.DarkLabel();
            this.lightColorTextBox = new DarkUI.Controls.DarkTextBox();
            this.minimapColorLabel = new DarkUI.Controls.DarkLabel();
            this.minimapColorTextBox = new DarkUI.Controls.DarkTextBox();
            this.maxReadCharsLabel = new DarkUI.Controls.DarkLabel();
            this.maxReadCharsTextBox = new DarkUI.Controls.DarkTextBox();
            this.maxReadWriteCharsLabel = new DarkUI.Controls.DarkLabel();
            this.maxReadWriteCharsTextBox = new DarkUI.Controls.DarkTextBox();
            this.wareIdLabel = new DarkUI.Controls.DarkLabel();
            this.wareIdTextBox = new DarkUI.Controls.DarkTextBox();
            
            this.enumGroupBox = new DarkUI.Controls.DarkGroupBox();
            this.typeLabel = new DarkUI.Controls.DarkLabel();
            this.typeComboBox = new DarkUI.Controls.DarkComboBox();
            this.stackOrderLabel = new DarkUI.Controls.DarkLabel();
            this.stackOrderComboBox = new DarkUI.Controls.DarkComboBox();
            
            this.buttonPanel = new System.Windows.Forms.Panel();
            this.applyButton = new DarkUI.Controls.DarkButton();
            this.cancelButton = new DarkUI.Controls.DarkButton();
            this.instructionLabel = new DarkUI.Controls.DarkLabel();

            this.flagsGroupBox.SuspendLayout();
            this.numericGroupBox.SuspendLayout();
            this.enumGroupBox.SuspendLayout();
            this.buttonPanel.SuspendLayout();
            this.SuspendLayout();

            // 
            // instructionLabel
            // 
            this.instructionLabel.AutoSize = true;
            this.instructionLabel.ForeColor = System.Drawing.Color.FromArgb(220, 220, 220);
            this.instructionLabel.Location = new System.Drawing.Point(12, 12);
            this.instructionLabel.Size = new System.Drawing.Size(500, 13);
            this.instructionLabel.Text = "Check 'Change' for properties you want to modify, then set their values. Only checked properties will be applied to all selected items.";

            // 
            // flagsGroupBox
            // 
            this.flagsGroupBox.BorderColor = System.Drawing.Color.FromArgb(51, 51, 55);
            this.flagsGroupBox.Location = new System.Drawing.Point(12, 35);
            this.flagsGroupBox.Size = new System.Drawing.Size(260, 425);
            this.flagsGroupBox.Text = "Boolean Flags";
            this.flagsGroupBox.Controls.Add(this.unpassableCheckBox);
            this.flagsGroupBox.Controls.Add(this.movableCheckBox);
            this.flagsGroupBox.Controls.Add(this.blockMissilesCheckBox);
            this.flagsGroupBox.Controls.Add(this.blockPathfinderCheckBox);
            this.flagsGroupBox.Controls.Add(this.pickupableCheckBox);
            this.flagsGroupBox.Controls.Add(this.stackableCheckBox);
            this.flagsGroupBox.Controls.Add(this.readableCheckBox);
            this.flagsGroupBox.Controls.Add(this.rotatableCheckBox);
            this.flagsGroupBox.Controls.Add(this.hangableCheckBox);
            this.flagsGroupBox.Controls.Add(this.hookSouthCheckBox);
            this.flagsGroupBox.Controls.Add(this.hookEastCheckBox);
            this.flagsGroupBox.Controls.Add(this.hasElevationCheckBox);
            this.flagsGroupBox.Controls.Add(this.ignoreLookCheckBox);
            this.flagsGroupBox.Controls.Add(this.fullGroundCheckBox);
            this.flagsGroupBox.Controls.Add(this.forceUseCheckBox);
            this.flagsGroupBox.Controls.Add(this.multiUseCheckBox);

            // Boolean checkboxes
            int yPos = 25;
            SetupCheckBox(this.unpassableCheckBox, "Unpassable", yPos); yPos += 25;
            SetupCheckBox(this.movableCheckBox, "Movable", yPos); yPos += 25;
            SetupCheckBox(this.blockMissilesCheckBox, "Block Missiles", yPos); yPos += 25;
            SetupCheckBox(this.blockPathfinderCheckBox, "Block Pathfinder", yPos); yPos += 25;
            SetupCheckBox(this.pickupableCheckBox, "Pickupable", yPos); yPos += 25;
            SetupCheckBox(this.stackableCheckBox, "Stackable", yPos); yPos += 25;
            SetupCheckBox(this.readableCheckBox, "Readable", yPos); yPos += 25;
            SetupCheckBox(this.rotatableCheckBox, "Rotatable", yPos); yPos += 25;
            SetupCheckBox(this.hangableCheckBox, "Hangable", yPos); yPos += 25;
            SetupCheckBox(this.hookSouthCheckBox, "Hook South", yPos); yPos += 25;
            SetupCheckBox(this.hookEastCheckBox, "Hook East", yPos); yPos += 25;
            SetupCheckBox(this.hasElevationCheckBox, "Has Elevation", yPos); yPos += 25;
            SetupCheckBox(this.ignoreLookCheckBox, "Ignore Look", yPos); yPos += 25;
            SetupCheckBox(this.fullGroundCheckBox, "Full Ground", yPos); yPos += 25;
            SetupCheckBox(this.forceUseCheckBox, "Force Use", yPos); yPos += 25;
            SetupCheckBox(this.multiUseCheckBox, "Multi Use", yPos);

            // 
            // numericGroupBox
            // 
            this.numericGroupBox.BorderColor = System.Drawing.Color.FromArgb(51, 51, 55);
            this.numericGroupBox.Location = new System.Drawing.Point(285, 35);
            this.numericGroupBox.Size = new System.Drawing.Size(260, 200);
            this.numericGroupBox.Text = "Numeric Properties";

            yPos = 25;
            SetupNumericProperty(this.groundSpeedLabel, this.groundSpeedTextBox, "Ground Speed:", yPos); yPos += 25;
            SetupNumericProperty(this.lightLevelLabel, this.lightLevelTextBox, "Light Level:", yPos); yPos += 25;
            SetupNumericProperty(this.lightColorLabel, this.lightColorTextBox, "Light Color:", yPos); yPos += 25;
            SetupNumericProperty(this.minimapColorLabel, this.minimapColorTextBox, "Minimap Color:", yPos); yPos += 25;
            SetupNumericProperty(this.maxReadCharsLabel, this.maxReadCharsTextBox, "Max Read Chars:", yPos); yPos += 25;
            SetupNumericProperty(this.maxReadWriteCharsLabel, this.maxReadWriteCharsTextBox, "Max R/W Chars:", yPos); yPos += 25;
            SetupNumericProperty(this.wareIdLabel, this.wareIdTextBox, "Ware ID:", yPos);

            this.numericGroupBox.Controls.Add(this.groundSpeedLabel);
            this.numericGroupBox.Controls.Add(this.groundSpeedTextBox);
            this.numericGroupBox.Controls.Add(this.lightLevelLabel);
            this.numericGroupBox.Controls.Add(this.lightLevelTextBox);
            this.numericGroupBox.Controls.Add(this.lightColorLabel);
            this.numericGroupBox.Controls.Add(this.lightColorTextBox);
            this.numericGroupBox.Controls.Add(this.minimapColorLabel);
            this.numericGroupBox.Controls.Add(this.minimapColorTextBox);
            this.numericGroupBox.Controls.Add(this.maxReadCharsLabel);
            this.numericGroupBox.Controls.Add(this.maxReadCharsTextBox);
            this.numericGroupBox.Controls.Add(this.maxReadWriteCharsLabel);
            this.numericGroupBox.Controls.Add(this.maxReadWriteCharsTextBox);
            this.numericGroupBox.Controls.Add(this.wareIdLabel);
            this.numericGroupBox.Controls.Add(this.wareIdTextBox);

            // 
            // enumGroupBox
            // 
            this.enumGroupBox.BorderColor = System.Drawing.Color.FromArgb(51, 51, 55);
            this.enumGroupBox.Location = new System.Drawing.Point(285, 250);
            this.enumGroupBox.Size = new System.Drawing.Size(260, 80);
            this.enumGroupBox.Text = "Dropdown Properties";

            this.typeLabel.AutoSize = true;
            this.typeLabel.Location = new System.Drawing.Point(10, 25);
            this.typeLabel.Text = "Type:";
            this.typeComboBox.Location = new System.Drawing.Point(120, 22);
            this.typeComboBox.Size = new System.Drawing.Size(130, 23);
            this.typeComboBox.DataSource = Enum.GetNames(typeof(ServerItemType));

            this.stackOrderLabel.AutoSize = true;
            this.stackOrderLabel.Location = new System.Drawing.Point(10, 50);
            this.stackOrderLabel.Text = "Stack Order:";
            this.stackOrderComboBox.Location = new System.Drawing.Point(120, 47);
            this.stackOrderComboBox.Size = new System.Drawing.Size(130, 23);
            this.stackOrderComboBox.DataSource = Enum.GetNames(typeof(TileStackOrder));

            this.enumGroupBox.Controls.Add(this.typeLabel);
            this.enumGroupBox.Controls.Add(this.typeComboBox);
            this.enumGroupBox.Controls.Add(this.stackOrderLabel);
            this.enumGroupBox.Controls.Add(this.stackOrderComboBox);

            // 
            // buttonPanel
            // 
            this.buttonPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.buttonPanel.Location = new System.Drawing.Point(0, 470);
            this.buttonPanel.Size = new System.Drawing.Size(557, 40);
            this.buttonPanel.Controls.Add(this.applyButton);
            this.buttonPanel.Controls.Add(this.cancelButton);

            // 
            // applyButton
            // 
            this.applyButton.Location = new System.Drawing.Point(380, 8);
            this.applyButton.Size = new System.Drawing.Size(75, 23);
            this.applyButton.Text = "Apply";
            this.applyButton.Click += new System.EventHandler(this.ApplyButton_Click);

            // 
            // cancelButton
            // 
            this.cancelButton.Location = new System.Drawing.Point(470, 8);
            this.cancelButton.Size = new System.Drawing.Size(75, 23);
            this.cancelButton.Text = "Cancel";
            this.cancelButton.Click += new System.EventHandler(this.CancelButton_Click);

            // 
            // BulkPropertyEditorForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(557, 510);
            this.Controls.Add(this.instructionLabel);
            this.Controls.Add(this.flagsGroupBox);
            this.Controls.Add(this.numericGroupBox);
            this.Controls.Add(this.enumGroupBox);
            this.Controls.Add(this.buttonPanel);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Bulk Property Editor";

            this.flagsGroupBox.ResumeLayout(false);
            this.numericGroupBox.ResumeLayout(false);
            this.enumGroupBox.ResumeLayout(false);
            this.buttonPanel.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private void SetupCheckBox(DarkCheckBox checkBox, string text, int yPos)
        {
            checkBox.AutoSize = true;
            checkBox.Location = new System.Drawing.Point(10, yPos);
            checkBox.Text = text;
        }

        private void SetupNumericProperty(DarkLabel label, DarkTextBox textBox, string labelText, int yPos)
        {
            label.AutoSize = true;
            label.Location = new System.Drawing.Point(10, yPos + 3);
            label.Text = labelText;
            
            textBox.Location = new System.Drawing.Point(120, yPos);
            textBox.Size = new System.Drawing.Size(130, 20);
        }

        #region Windows Form Designer generated code

        private DarkUI.Controls.DarkGroupBox flagsGroupBox;
        private DarkUI.Controls.DarkCheckBox unpassableCheckBox;
        private DarkUI.Controls.DarkCheckBox movableCheckBox;
        private DarkUI.Controls.DarkCheckBox blockMissilesCheckBox;
        private DarkUI.Controls.DarkCheckBox blockPathfinderCheckBox;
        private DarkUI.Controls.DarkCheckBox pickupableCheckBox;
        private DarkUI.Controls.DarkCheckBox stackableCheckBox;
        private DarkUI.Controls.DarkCheckBox readableCheckBox;
        private DarkUI.Controls.DarkCheckBox rotatableCheckBox;
        private DarkUI.Controls.DarkCheckBox hangableCheckBox;
        private DarkUI.Controls.DarkCheckBox hookSouthCheckBox;
        private DarkUI.Controls.DarkCheckBox hookEastCheckBox;
        private DarkUI.Controls.DarkCheckBox hasElevationCheckBox;
        private DarkUI.Controls.DarkCheckBox ignoreLookCheckBox;
        private DarkUI.Controls.DarkCheckBox fullGroundCheckBox;
        private DarkUI.Controls.DarkCheckBox forceUseCheckBox;
        private DarkUI.Controls.DarkCheckBox multiUseCheckBox;

        private DarkUI.Controls.DarkGroupBox numericGroupBox;
        private DarkUI.Controls.DarkLabel groundSpeedLabel;
        private DarkUI.Controls.DarkTextBox groundSpeedTextBox;
        private DarkUI.Controls.DarkLabel lightLevelLabel;
        private DarkUI.Controls.DarkTextBox lightLevelTextBox;
        private DarkUI.Controls.DarkLabel lightColorLabel;
        private DarkUI.Controls.DarkTextBox lightColorTextBox;
        private DarkUI.Controls.DarkLabel minimapColorLabel;
        private DarkUI.Controls.DarkTextBox minimapColorTextBox;
        private DarkUI.Controls.DarkLabel maxReadCharsLabel;
        private DarkUI.Controls.DarkTextBox maxReadCharsTextBox;
        private DarkUI.Controls.DarkLabel maxReadWriteCharsLabel;
        private DarkUI.Controls.DarkTextBox maxReadWriteCharsTextBox;
        private DarkUI.Controls.DarkLabel wareIdLabel;
        private DarkUI.Controls.DarkTextBox wareIdTextBox;

        private DarkUI.Controls.DarkGroupBox enumGroupBox;
        private DarkUI.Controls.DarkLabel typeLabel;
        private DarkUI.Controls.DarkComboBox typeComboBox;
        private DarkUI.Controls.DarkLabel stackOrderLabel;
        private DarkUI.Controls.DarkComboBox stackOrderComboBox;

        private System.Windows.Forms.Panel buttonPanel;
        private DarkUI.Controls.DarkButton applyButton;
        private DarkUI.Controls.DarkButton cancelButton;
        private DarkUI.Controls.DarkLabel instructionLabel;

        #endregion
    }
}