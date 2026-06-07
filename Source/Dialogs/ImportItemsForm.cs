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
    public partial class ImportItemsForm : DarkForm
    {
        private string selectedFilePath;
        
        public List<ServerItem> ImportedItems { get; private set; }
        public bool PreserveServerIds => preserveSidCheckBox.Checked;
        public bool ReplaceExisting => replaceExistingCheckBox.Checked;

        public ImportItemsForm()
        {
            InitializeComponent();
            ImportedItems = new List<ServerItem>();
        }

        private void BrowseButton_Click(object sender, EventArgs e)
        {
            OpenFileDialog openDialog = new OpenFileDialog();
            openDialog.Filter = "Single Item OTB files (*.siotb)|*.siotb|All files (*.*)|*.*";
            openDialog.DefaultExt = "siotb";
            openDialog.Title = "Select SIOTB file to import";

            if (openDialog.ShowDialog() == DialogResult.OK)
            {
                selectedFilePath = openDialog.FileName;
                filePathTextBox.Text = selectedFilePath;
                importButton.Enabled = true;
            }
        }

        private void ImportButton_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(selectedFilePath) || !File.Exists(selectedFilePath))
            {
                MessageBox.Show("Please select a valid SIOTB file.", "Import Items", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                ImportedItems = ImportFromSIOTB(selectedFilePath);
                
                if (ImportedItems.Count > 0)
                {
                    MessageBox.Show($"Successfully imported {ImportedItems.Count} items from {Path.GetFileName(selectedFilePath)}", 
                        "Import Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else
                {
                    MessageBox.Show("No items were found in the selected file.", "Import Items", 
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error importing items: {ex.Message}", "Import Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                Trace.WriteLine($"Import error: {ex}");
            }
        }

        private void CancelButton_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private List<ServerItem> ImportFromSIOTB(string filePath)
        {
            List<ServerItem> items = new List<ServerItem>();

            using (BinaryReader reader = new BinaryReader(File.OpenRead(filePath)))
            {
                // Verify header
                byte[] headerBytes = reader.ReadBytes(5);
                string header = Encoding.ASCII.GetString(headerBytes);
                if (header != "SIOTB")
                {
                    throw new InvalidDataException("Invalid SIOTB file format. Header mismatch.");
                }

                // Read version
                uint version = reader.ReadUInt32();
                if (version != 1)
                {
                    throw new InvalidDataException($"Unsupported SIOTB version: {version}. Expected version 1.");
                }

                // Read item count
                uint itemCount = reader.ReadUInt32();
                Trace.WriteLine($"Importing {itemCount} items from SIOTB file: {filePath}");

                // Read each item
                for (uint i = 0; i < itemCount; i++)
                {
                    ServerItem item = ReadItemFromBinary(reader);
                    items.Add(item);
                }
            }

            return items;
        }

        private ServerItem ReadItemFromBinary(BinaryReader reader)
        {
            ServerItem item = new ServerItem();

            // Read IDs
            item.ID = reader.ReadUInt16();
            item.ClientId = reader.ReadUInt16();

            // Read flags
            byte flags1 = reader.ReadByte();
            item.Unpassable = (flags1 & 0x01) != 0;
            item.Movable = (flags1 & 0x02) != 0;
            item.BlockMissiles = (flags1 & 0x04) != 0;
            item.BlockPathfinder = (flags1 & 0x08) != 0;
            item.Pickupable = (flags1 & 0x10) != 0;
            item.Stackable = (flags1 & 0x20) != 0;
            item.Readable = (flags1 & 0x40) != 0;
            item.Rotatable = (flags1 & 0x80) != 0;

            byte flags2 = reader.ReadByte();
            item.Hangable = (flags2 & 0x01) != 0;
            item.HookSouth = (flags2 & 0x02) != 0;
            item.HookEast = (flags2 & 0x04) != 0;
            item.HasElevation = (flags2 & 0x08) != 0;
            item.IgnoreLook = (flags2 & 0x10) != 0;
            item.FullGround = (flags2 & 0x20) != 0;
            item.ForceUse = (flags2 & 0x40) != 0;
            item.MultiUse = (flags2 & 0x80) != 0;

            // Read numeric properties
            item.GroundSpeed = reader.ReadUInt16();
            item.LightLevel = reader.ReadUInt16();
            item.LightColor = reader.ReadUInt16();
            item.MinimapColor = reader.ReadUInt16();
            item.MaxReadChars = reader.ReadUInt16();
            item.MaxReadWriteChars = reader.ReadUInt16();
            item.TradeAs = reader.ReadUInt16();

            // Read enums
            item.Type = (ServerItemType)reader.ReadByte();
            item.StackOrder = (TileStackOrder)reader.ReadByte();
            item.HasStackOrder = item.StackOrder != TileStackOrder.None;

            // Read string properties
            item.Name = ReadString(reader);
            item.NameXml = ReadString(reader);

            // Read sprite hash
            item.SpriteHash = reader.ReadBytes(16);

            return item;
        }

        private string ReadString(BinaryReader reader)
        {
            ushort length = reader.ReadUInt16();
            if (length == 0) return string.Empty;
            
            byte[] bytes = reader.ReadBytes(length);
            return Encoding.UTF8.GetString(bytes);
        }
    }
}