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
using ItemEditor.Helpers;
using ItemEditor.Host;
using PluginInterface;
using System;
using System.Globalization;
using System.Windows.Forms;
#endregion

namespace ItemEditor.Dialogs
{
    public partial class DefineClientForm : DarkForm
    {
        #region Private Properties

        private uint defaultClientVersion;

        #endregion

        #region Constructor

        public DefineClientForm(Plugin plugin, uint otbVersion, uint datSignature, uint sprSignature, uint defaultClientVersion = 0)
        {
            this.Plugin = plugin;
            this.OtbVersion = otbVersion;
            this.DatSignature = datSignature;
            this.SprSignature = sprSignature;
            this.defaultClientVersion = defaultClientVersion;
            this.InitializeComponent();
            this.PopulateFields();
        }

        #endregion

        #region Public Properties

        public Plugin Plugin { get; private set; }

        public SupportedClient Client { get; private set; }

        public uint OtbVersion { get; private set; }

        public uint DatSignature { get; private set; }

        public uint SprSignature { get; private set; }

        #endregion

        #region Private Methods

        private void PopulateFields()
        {
            uint version = this.defaultClientVersion;

            if (version == 0 && this.OtbVersion > 0)
            {
                foreach (SupportedClient supportedClient in this.Plugin.Instance.SupportedClients)
                {
                    if (supportedClient.OtbVersion == this.OtbVersion)
                    {
                        version = supportedClient.Version;
                        break;
                    }
                }
            }

            if (version == 0 && this.Plugin.Instance.SupportedClients.Count > 0)
            {
                version = this.Plugin.Instance.SupportedClients[this.Plugin.Instance.SupportedClients.Count - 1].Version;
            }

            uint otbVersion = this.OtbVersion;
            if (otbVersion == 0)
            {
                otbVersion = ClientRegistrationHelper.ResolveNextOtbVersion(this.Plugin);
            }

            this.versionTextBox.Text = version.ToString(CultureInfo.InvariantCulture);
            this.otbVersionTextBox.Text = otbVersion.ToString(CultureInfo.InvariantCulture);
            this.descriptionTextBox.Text = version > 0
                ? string.Format("Client {0}.{1}", version / 100, version % 100)
                : string.Empty;
            this.datSignatureLabel.Text = string.Format("Dat Signature: {0:X}", this.DatSignature);
            this.sprSignatureLabel.Text = string.Format("Spr Signature: {0:X}", this.SprSignature);
            this.infoLabel.Text = "This client is not defined in the plugin XML. Enter the client details below to register it.";
        }

        private bool TryBuildClient(out SupportedClient client)
        {
            client = null;

            uint version;
            uint otbVersion;
            if (!uint.TryParse(this.versionTextBox.Text, out version) ||
                !uint.TryParse(this.otbVersionTextBox.Text, out otbVersion))
            {
                MessageBox.Show("Please enter valid numeric values for version and OTB version.");
                return false;
            }

            string description = this.descriptionTextBox.Text.Trim();
            if (string.IsNullOrEmpty(description))
            {
                MessageBox.Show("Please enter a client description.");
                return false;
            }

            client = new SupportedClient(version, description, otbVersion, this.DatSignature, this.SprSignature);
            return true;
        }

        #endregion

        #region Event Handlers

        private void SaveButton_Click(object sender, EventArgs e)
        {
            SupportedClient client;
            if (!this.TryBuildClient(out client))
            {
                return;
            }

            if (!this.Plugin.Instance.RegisterSupportedClient(client))
            {
                MessageBox.Show("Could not save the client definition to the plugin XML.");
                return;
            }

            this.Client = this.Plugin.Instance.GetClientBySignatures(this.DatSignature, this.SprSignature);
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void CancelButton_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        #endregion
    }
}
