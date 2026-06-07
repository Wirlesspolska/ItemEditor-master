using DarkUI.Forms;
using OTLib.Server.Items;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Diagnostics;

namespace ItemEditor.Dialogs
{
    public partial class ExportItemsForm : DarkForm
    {
        private List<ServerItem> itemsToExport;

        public ExportItemsForm(List<ServerItem> items)
        {
            InitializeComponent();
            this.itemsToExport = items ?? new List<ServerItem>();
            this.Text = $"Export Items - {this.itemsToExport.Count} items";
        }

        private void ExportButton_Click(object sender, EventArgs e)
        {
            if (itemsToExport.Count == 0)
            {
                MessageBox.Show("No items to export.", "Export Items", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog();
            
            if (siotbRadioButton.Checked)
            {
                saveDialog.Filter = "Single Item OTB files (*.siotb)|*.siotb";
                saveDialog.DefaultExt = "siotb";
            }
            else if (csvRadioButton.Checked)
            {
                saveDialog.Filter = "CSV files (*.csv)|*.csv";
                saveDialog.DefaultExt = "csv";
            }
            else if (xmlRadioButton.Checked)
            {
                saveDialog.Filter = "XML files (*.xml)|*.xml";
                saveDialog.DefaultExt = "xml";
            }

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    if (siotbRadioButton.Checked)
                    {
                        ExportToSIOTB(saveDialog.FileName);
                    }
                    else if (csvRadioButton.Checked)
                    {
                        ExportToCSV(saveDialog.FileName);
                    }
                    else if (xmlRadioButton.Checked)
                    {
                        ExportToXML(saveDialog.FileName);
                    }

                    MessageBox.Show($"Successfully exported {itemsToExport.Count} items to {saveDialog.FileName}", 
                        "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    
                    DialogResult = DialogResult.OK;
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error exporting items: {ex.Message}", "Export Error", 
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ExportToSIOTB(string filePath)
        {
            // Custom binary format: SIOTB (Single Item OTB)
            // Header: "SIOTB" (5 bytes) + Version (4 bytes) + ItemCount (4 bytes)
            // For each item: All properties in binary format
            
            using (BinaryWriter writer = new BinaryWriter(File.Create(filePath)))
            {
                // Header
                writer.Write(Encoding.ASCII.GetBytes("SIOTB"));
                writer.Write((uint)1); // Version
                writer.Write((uint)itemsToExport.Count);

                // Write each item
                foreach (var item in itemsToExport)
                {
                    WriteItemToBinary(writer, item);
                }
            }

            Trace.WriteLine($"Exported {itemsToExport.Count} items to SIOTB format: {filePath}");
        }

        private void WriteItemToBinary(BinaryWriter writer, ServerItem item)
        {
            // Write all item properties
            writer.Write(item.ID);
            writer.Write(item.ClientId);
            
            // Flags as packed bytes
            byte flags1 = 0;
            if (item.Unpassable) flags1 |= 0x01;
            if (item.Movable) flags1 |= 0x02;
            if (item.BlockMissiles) flags1 |= 0x04;
            if (item.BlockPathfinder) flags1 |= 0x08;
            if (item.Pickupable) flags1 |= 0x10;
            if (item.Stackable) flags1 |= 0x20;
            if (item.Readable) flags1 |= 0x40;
            if (item.Rotatable) flags1 |= 0x80;
            writer.Write(flags1);

            byte flags2 = 0;
            if (item.Hangable) flags2 |= 0x01;
            if (item.HookSouth) flags2 |= 0x02;
            if (item.HookEast) flags2 |= 0x04;
            if (item.HasElevation) flags2 |= 0x08;
            if (item.IgnoreLook) flags2 |= 0x10;
            if (item.FullGround) flags2 |= 0x20;
            if (item.ForceUse) flags2 |= 0x40;
            if (item.MultiUse) flags2 |= 0x80;
            writer.Write(flags2);

            // Numeric properties
            writer.Write(item.GroundSpeed);
            writer.Write(item.LightLevel);
            writer.Write(item.LightColor);
            writer.Write(item.MinimapColor);
            writer.Write(item.MaxReadChars);
            writer.Write(item.MaxReadWriteChars);
            writer.Write(item.TradeAs);

            // Enums
            writer.Write((byte)item.Type);
            writer.Write((byte)item.StackOrder);

            // String properties (length-prefixed)
            WriteString(writer, item.Name ?? "");
            WriteString(writer, item.NameXml ?? "");

            // Sprite hash
            writer.Write(item.SpriteHash ?? new byte[16]);
        }

        private void WriteString(BinaryWriter writer, string str)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(str);
            writer.Write((ushort)bytes.Length);
            writer.Write(bytes);
        }

        private void ExportToCSV(string filePath)
        {
            using (StreamWriter writer = new StreamWriter(filePath, false, Encoding.UTF8))
            {
                // Header
                writer.WriteLine("ServerID,ClientID,Type,StackOrder,Unpassable,Movable,BlockMissiles,BlockPathfinder," +
                    "Pickupable,Stackable,Readable,Rotatable,Hangable,HookSouth,HookEast,HasElevation," +
                    "IgnoreLook,FullGround,ForceUse,MultiUse,GroundSpeed,LightLevel,LightColor," +
                    "MinimapColor,MaxReadChars,MaxReadWriteChars,TradeAs,Name,NameXml");

                // Data
                foreach (var item in itemsToExport)
                {
                    writer.WriteLine($"{item.ID},{item.ClientId},{item.Type},{item.StackOrder}," +
                        $"{item.Unpassable},{item.Movable},{item.BlockMissiles},{item.BlockPathfinder}," +
                        $"{item.Pickupable},{item.Stackable},{item.Readable},{item.Rotatable}," +
                        $"{item.Hangable},{item.HookSouth},{item.HookEast},{item.HasElevation}," +
                        $"{item.IgnoreLook},{item.FullGround},{item.ForceUse},{item.MultiUse}," +
                        $"{item.GroundSpeed},{item.LightLevel},{item.LightColor},{item.MinimapColor}," +
                        $"{item.MaxReadChars},{item.MaxReadWriteChars},{item.TradeAs}," +
                        $"\"{EscapeCSV(item.Name)}\",\"{EscapeCSV(item.NameXml)}\"");
                }
            }

            Trace.WriteLine($"Exported {itemsToExport.Count} items to CSV format: {filePath}");
        }

        private string EscapeCSV(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return input.Replace("\"", "\"\"");
        }

        private void ExportToXML(string filePath)
        {
            using (StreamWriter writer = new StreamWriter(filePath, false, Encoding.UTF8))
            {
                writer.WriteLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
                writer.WriteLine("<items>");

                foreach (var item in itemsToExport)
                {
                    writer.WriteLine($"  <item id=\"{item.ID}\" clientid=\"{item.ClientId}\">");
                    writer.WriteLine($"    <type>{item.Type}</type>");
                    writer.WriteLine($"    <stackorder>{item.StackOrder}</stackorder>");
                    
                    // Flags
                    if (item.Unpassable) writer.WriteLine("    <flag key=\"unpassable\" />");
                    if (item.Movable) writer.WriteLine("    <flag key=\"movable\" />");
                    if (item.BlockMissiles) writer.WriteLine("    <flag key=\"blockmissiles\" />");
                    if (item.BlockPathfinder) writer.WriteLine("    <flag key=\"blockpathfinder\" />");
                    if (item.Pickupable) writer.WriteLine("    <flag key=\"pickupable\" />");
                    if (item.Stackable) writer.WriteLine("    <flag key=\"stackable\" />");
                    if (item.Readable) writer.WriteLine("    <flag key=\"readable\" />");
                    if (item.Rotatable) writer.WriteLine("    <flag key=\"rotatable\" />");
                    if (item.Hangable) writer.WriteLine("    <flag key=\"hangable\" />");
                    if (item.HookSouth) writer.WriteLine("    <flag key=\"hooksouth\" />");
                    if (item.HookEast) writer.WriteLine("    <flag key=\"hookeast\" />");
                    if (item.HasElevation) writer.WriteLine("    <flag key=\"haselevation\" />");
                    if (item.IgnoreLook) writer.WriteLine("    <flag key=\"ignorelook\" />");
                    if (item.FullGround) writer.WriteLine("    <flag key=\"fullground\" />");
                    if (item.ForceUse) writer.WriteLine("    <flag key=\"forceuse\" />");
                    if (item.MultiUse) writer.WriteLine("    <flag key=\"multiuse\" />");

                    // Attributes with values
                    if (item.GroundSpeed > 0) writer.WriteLine($"    <attribute key=\"groundspeed\" value=\"{item.GroundSpeed}\" />");
                    if (item.LightLevel > 0) writer.WriteLine($"    <attribute key=\"lightlevel\" value=\"{item.LightLevel}\" />");
                    if (item.LightColor > 0) writer.WriteLine($"    <attribute key=\"lightcolor\" value=\"{item.LightColor}\" />");
                    if (item.MinimapColor > 0) writer.WriteLine($"    <attribute key=\"minimapcolor\" value=\"{item.MinimapColor}\" />");
                    if (item.MaxReadChars > 0) writer.WriteLine($"    <attribute key=\"maxreadchars\" value=\"{item.MaxReadChars}\" />");
                    if (item.MaxReadWriteChars > 0) writer.WriteLine($"    <attribute key=\"maxreadwritechars\" value=\"{item.MaxReadWriteChars}\" />");
                    if (item.TradeAs > 0) writer.WriteLine($"    <attribute key=\"tradeas\" value=\"{item.TradeAs}\" />");

                    if (!string.IsNullOrEmpty(item.Name)) writer.WriteLine($"    <name>{System.Security.SecurityElement.Escape(item.Name)}</name>");
                    if (!string.IsNullOrEmpty(item.NameXml)) writer.WriteLine($"    <namexml>{System.Security.SecurityElement.Escape(item.NameXml)}</namexml>");

                    writer.WriteLine("  </item>");
                }

                writer.WriteLine("</items>");
            }

            Trace.WriteLine($"Exported {itemsToExport.Count} items to XML format: {filePath}");
        }

        private void CancelButton_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void xmlRadioButton_CheckedChanged(object sender, EventArgs e)
        {

        }
    }
}