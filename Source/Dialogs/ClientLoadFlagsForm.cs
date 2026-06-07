#region Licence
/**
* Copyright © 2014-2019 OTTools <https://github.com/ottools/ItemEditor/>
*
* This program is free software; you can redistribute it and/or modify
* it under the terms of the GNU General Public License as published by
* the Free Software Foundation; either version 2 of the License, or
* (at your option) any later version.
*
* This program is distributed in the hope that it will be useful,
* but WITHOUT ANY WARRANTY; without even the implied warranty of
* MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
* GNU General Public License for more details.
*
* You should have received a copy of the GNU General Public License along
* with this program; if not, write to the Free Software Foundation, Inc.,
* 51 Franklin Street, Fifth Floor, Boston, MA 02110-1301 USA.
*/
#endregion

#region Using Statements
using DarkUI.Forms;
using PluginInterface;
using System.Windows.Forms;
#endregion

namespace ItemEditor.Dialogs
{
    public partial class ClientLoadFlagsForm : DarkForm
    {
        #region Constructor

        public ClientLoadFlagsForm(SupportedClient client, bool extended, bool frameDurations, bool transparency)
        {
            this.InitializeComponent();
            this.infoLabel.Text = string.Format(
                "Failed to load {0}. Choose which flags to use when reading the client files.",
                client.Description);
            this.extendedCheckBox.Checked = extended;
            this.frameDurationsCheckBox.Checked = frameDurations;
            this.transparencyCheckBox.Checked = transparency;
            this.extendedCheckBox.Enabled = client.Version < 960;
            this.frameDurationsCheckBox.Enabled = client.Version < 1050;
        }

        #endregion

        #region Public Properties

        public bool Extended
        {
            get { return this.extendedCheckBox.Checked; }
        }

        public bool FrameDurations
        {
            get { return this.frameDurationsCheckBox.Checked; }
        }

        public bool Transparency
        {
            get { return this.transparencyCheckBox.Checked; }
        }

        #endregion

        #region Event Handlers

        private void RetryButton_Click(object sender, System.EventArgs e)
        {
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void CancelButton_Click(object sender, System.EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        #endregion
    }
}
