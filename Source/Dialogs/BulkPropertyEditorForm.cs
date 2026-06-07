using DarkUI.Config;
using DarkUI.Controls;
using DarkUI.Forms;
using OTLib.Server.Items;
using PluginInterface;
using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ItemEditor.Dialogs
{
    public partial class BulkPropertyEditorForm : DarkForm
    {
        private List<ServerItem> selectedItems;
        private bool ignoreEvents = false;

        public BulkPropertyEditorForm(List<ServerItem> items)
        {
            InitializeComponent();
            this.selectedItems = items ?? new List<ServerItem>();
            this.Text = $"Bulk Property Editor - {this.selectedItems.Count} items selected";
            InitializeValues();
        }

        private void InitializeValues()
        {
            if (selectedItems.Count == 0) return;

            ignoreEvents = true;

            // Analyze the selected items for common values
            AnalyzeItems();

            ignoreEvents = false;
        }

        private void AnalyzeItems()
        {
            if (selectedItems.Count == 0) return;

            // Check for consistent values across all items
            var firstItem = selectedItems[0];
            
            // Boolean flags analysis
            CheckConsistentBooleanFlag(unpassableCheckBox, item => item.Unpassable);
            CheckConsistentBooleanFlag(movableCheckBox, item => item.Movable);
            CheckConsistentBooleanFlag(blockMissilesCheckBox, item => item.BlockMissiles);
            CheckConsistentBooleanFlag(blockPathfinderCheckBox, item => item.BlockPathfinder);
            CheckConsistentBooleanFlag(pickupableCheckBox, item => item.Pickupable);
            CheckConsistentBooleanFlag(stackableCheckBox, item => item.Stackable);
            CheckConsistentBooleanFlag(readableCheckBox, item => item.Readable);
            CheckConsistentBooleanFlag(rotatableCheckBox, item => item.Rotatable);
            CheckConsistentBooleanFlag(hangableCheckBox, item => item.Hangable);
            CheckConsistentBooleanFlag(hookSouthCheckBox, item => item.HookSouth);
            CheckConsistentBooleanFlag(hookEastCheckBox, item => item.HookEast);
            CheckConsistentBooleanFlag(hasElevationCheckBox, item => item.HasElevation);
            CheckConsistentBooleanFlag(ignoreLookCheckBox, item => item.IgnoreLook);
            CheckConsistentBooleanFlag(fullGroundCheckBox, item => item.FullGround);
            CheckConsistentBooleanFlag(forceUseCheckBox, item => item.ForceUse);
            CheckConsistentBooleanFlag(multiUseCheckBox, item => item.MultiUse);

            // Numeric values analysis
            CheckConsistentNumericValue(groundSpeedTextBox, item => item.GroundSpeed);
            CheckConsistentNumericValue(lightLevelTextBox, item => item.LightLevel);
            CheckConsistentNumericValue(lightColorTextBox, item => item.LightColor);
            CheckConsistentNumericValue(minimapColorTextBox, item => item.MinimapColor);
            CheckConsistentNumericValue(maxReadCharsTextBox, item => item.MaxReadChars);
            CheckConsistentNumericValue(maxReadWriteCharsTextBox, item => item.MaxReadWriteChars);
            CheckConsistentNumericValue(wareIdTextBox, item => item.TradeAs);

            // Type analysis
            CheckConsistentEnumValue(typeComboBox, item => item.Type);
            CheckConsistentEnumValue(stackOrderComboBox, item => item.StackOrder);
        }

        private void CheckConsistentBooleanFlag(DarkCheckBox checkBox, Func<ServerItem, bool> getValue)
        {
            bool? commonValue = null;
            bool isConsistent = true;

            foreach (var item in selectedItems)
            {
                bool value = getValue(item);
                if (commonValue == null)
                {
                    commonValue = value;
                }
                else if (commonValue != value)
                {
                    isConsistent = false;
                    break;
                }
            }

            if (isConsistent && commonValue.HasValue)
            {
                checkBox.Checked = commonValue.Value;
                checkBox.ForeColor = Colors.LightText;
            }
            else
            {
                checkBox.CheckState = CheckState.Indeterminate;
                checkBox.ForeColor = Colors.WarningText;
            }
        }

        private void CheckConsistentNumericValue(DarkTextBox textBox, Func<ServerItem, ushort> getValue)
        {
            ushort? commonValue = null;
            bool isConsistent = true;

            foreach (var item in selectedItems)
            {
                ushort value = getValue(item);
                if (commonValue == null)
                {
                    commonValue = value;
                }
                else if (commonValue != value)
                {
                    isConsistent = false;
                    break;
                }
            }

            if (isConsistent && commonValue.HasValue)
            {
                textBox.Text = commonValue.Value.ToString();
                textBox.ForeColor = Colors.LightText;
            }
            else
            {
                textBox.Text = "Mixed Values";
                textBox.ForeColor = Colors.WarningText;
            }
        }

        private void CheckConsistentEnumValue<T>(DarkComboBox comboBox, Func<ServerItem, T> getValue) where T : Enum
        {
            T commonValue = default(T);
            bool isConsistent = true;
            bool first = true;

            foreach (var item in selectedItems)
            {
                T value = getValue(item);
                if (first)
                {
                    commonValue = value;
                    first = false;
                }
                else if (!commonValue.Equals(value))
                {
                    isConsistent = false;
                    break;
                }
            }

            if (isConsistent && !first)
            {
                comboBox.SelectedItem = commonValue.ToString();
                comboBox.ForeColor = Colors.LightText;
            }
            else
            {
                comboBox.SelectedIndex = -1;
                comboBox.ForeColor = Colors.WarningText;
            }
        }

        private void ApplyButton_Click(object sender, EventArgs e)
        {
            ApplyChanges();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void CancelButton_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void ApplyChanges()
        {
            foreach (var item in selectedItems)
            {
                // Apply boolean flags if they have definite values (not indeterminate)
                ApplyBooleanChange(unpassableCheckBox, value => item.Unpassable = value);
                ApplyBooleanChange(movableCheckBox, value => item.Movable = value);
                ApplyBooleanChange(blockMissilesCheckBox, value => item.BlockMissiles = value);
                ApplyBooleanChange(blockPathfinderCheckBox, value => item.BlockPathfinder = value);
                ApplyBooleanChange(pickupableCheckBox, value => item.Pickupable = value);
                ApplyBooleanChange(stackableCheckBox, value => item.Stackable = value);
                ApplyBooleanChange(readableCheckBox, value => item.Readable = value);
                ApplyBooleanChange(rotatableCheckBox, value => item.Rotatable = value);
                ApplyBooleanChange(hangableCheckBox, value => item.Hangable = value);
                ApplyBooleanChange(hookSouthCheckBox, value => item.HookSouth = value);
                ApplyBooleanChange(hookEastCheckBox, value => item.HookEast = value);
                ApplyBooleanChange(hasElevationCheckBox, value => item.HasElevation = value);
                ApplyBooleanChange(ignoreLookCheckBox, value => item.IgnoreLook = value);
                ApplyBooleanChange(fullGroundCheckBox, value => item.FullGround = value);
                ApplyBooleanChange(forceUseCheckBox, value => item.ForceUse = value);
                ApplyBooleanChange(multiUseCheckBox, value => item.MultiUse = value);

                // Apply numeric values if they're not "Mixed Values"
                ApplyNumericChange(groundSpeedTextBox, value => item.GroundSpeed = value);
                ApplyNumericChange(lightLevelTextBox, value => item.LightLevel = value);
                ApplyNumericChange(lightColorTextBox, value => item.LightColor = value);
                ApplyNumericChange(minimapColorTextBox, value => item.MinimapColor = value);
                ApplyNumericChange(maxReadCharsTextBox, value => item.MaxReadChars = value);
                ApplyNumericChange(maxReadWriteCharsTextBox, value => item.MaxReadWriteChars = value);
                ApplyNumericChange(wareIdTextBox, value => item.TradeAs = value);

                // Apply enum values if they're selected
                ApplyEnumChange(typeComboBox, value => item.Type = (ServerItemType)Enum.Parse(typeof(ServerItemType), value));
                ApplyEnumChange(stackOrderComboBox, value => {
                    item.StackOrder = (TileStackOrder)Enum.Parse(typeof(TileStackOrder), value);
                    item.HasStackOrder = item.StackOrder != TileStackOrder.None;
                });
            }
        }

        private void ApplyBooleanChange(DarkCheckBox checkBox, Action<bool> setValue)
        {
            if (checkBox.CheckState != CheckState.Indeterminate)
            {
                setValue(checkBox.Checked);
            }
        }

        private void ApplyNumericChange(DarkTextBox textBox, Action<ushort> setValue)
        {
            if (textBox.Text != "Mixed Values" && ushort.TryParse(textBox.Text, out ushort value))
            {
                setValue(value);
            }
        }

        private void ApplyEnumChange(DarkComboBox comboBox, Action<string> setValue)
        {
            if (comboBox.SelectedIndex >= 0 && comboBox.SelectedItem != null)
            {
                setValue(comboBox.SelectedItem.ToString());
            }
        }
    }
}