using DarkUI.Forms;
using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ItemEditor.Dialogs
{
    public partial class XmlGenerationForm : DarkForm
    {
        public string XmlContent { get; set; }

        public XmlGenerationForm(string xmlContent)
        {
            InitializeComponent();
            this.XmlContent = xmlContent;
            this.xmlTextBox.Text = xmlContent;
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            int lineCount = xmlTextBox.Lines.Length;
            statusLabel.Text = $"Generated {lineCount} lines of XML";
        }

        private void CopyButton_Click(object sender, EventArgs e)
        {
            try
            {
                Clipboard.SetText(XmlContent);
                statusLabel.Text = "XML content copied to clipboard!";
                
                // Reset status after 3 seconds
                Timer timer = new Timer();
                timer.Interval = 3000;
                timer.Tick += (s, ea) => {
                    timer.Stop();
                    UpdateStatus();
                };
                timer.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to copy to clipboard: {ex.Message}", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveButton_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveDialog = new SaveFileDialog();
            saveDialog.Filter = "XML files (*.xml)|*.xml|All files (*.*)|*.*";
            saveDialog.DefaultExt = "xml";
            saveDialog.FileName = "generated_items.xml";

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    File.WriteAllText(saveDialog.FileName, XmlContent, Encoding.UTF8);
                    statusLabel.Text = $"XML saved to: {Path.GetFileName(saveDialog.FileName)}";
                    
                    // Reset status after 3 seconds
                    Timer timer = new Timer();
                    timer.Interval = 3000;
                    timer.Tick += (s, ea) => {
                        timer.Stop();
                        UpdateStatus();
                    };
                    timer.Start();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to save file: {ex.Message}", "Error", 
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void CloseButton_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}