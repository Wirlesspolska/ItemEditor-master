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
using ItemEditor.Host;
using PluginInterface;
#endregion

namespace ItemEditor.Helpers
{
    public static class ClientRegistrationHelper
    {
        public static bool TryAutoRegister(
            string clientDirectory,
            uint datSignature,
            uint sprSignature,
            uint otbVersionHint,
            out Plugin plugin,
            out SupportedClient client)
        {
            plugin = null;
            client = null;

            if (datSignature == 0 || sprSignature == 0)
            {
                return false;
            }

            SupportedClient existingClient;
            plugin = Program.plugins.AvailablePlugins.FindPluginBySignatures(datSignature, sprSignature, out existingClient);
            if (plugin != null && existingClient != null)
            {
                client = existingClient;
                return true;
            }

            uint clientVersion = Utils.TryGetClientVersionFromPath(clientDirectory);
            if (clientVersion == 0)
            {
                return false;
            }

            if (plugin == null)
            {
                plugin = Program.plugins.AvailablePlugins.FindPluginForClientVersion(clientVersion);
            }

            if (plugin == null)
            {
                return false;
            }

            client = plugin.Instance.GetClientBySignatures(datSignature, sprSignature);
            if (client != null)
            {
                return true;
            }

            uint otbVersion = ResolveOtbVersion(plugin, otbVersionHint);
            int variantIndex = CountVariantsForVersion(plugin, clientVersion);
            string description = Utils.FormatClientDescription(clientVersion, variantIndex);

            SupportedClient newClient = new SupportedClient(
                clientVersion,
                description,
                otbVersion,
                datSignature,
                sprSignature);

            if (!plugin.Instance.RegisterSupportedClient(newClient))
            {
                client = plugin.Instance.GetClientBySignatures(datSignature, sprSignature);
                return client != null;
            }

            client = plugin.Instance.GetClientBySignatures(datSignature, sprSignature);
            return client != null;
        }

        private static uint ResolveOtbVersion(Plugin plugin, uint otbVersionHint)
        {
            if (otbVersionHint > 0)
            {
                return otbVersionHint;
            }

            return ResolveNextOtbVersion(plugin);
        }

        public static uint ResolveNextOtbVersion(Plugin plugin)
        {
            uint maxOtbVersion = 0;
            foreach (SupportedClient supportedClient in plugin.Instance.SupportedClients)
            {
                if (supportedClient.OtbVersion > maxOtbVersion)
                {
                    maxOtbVersion = supportedClient.OtbVersion;
                }
            }

            return maxOtbVersion + 1;
        }

        private static int CountVariantsForVersion(Plugin plugin, uint clientVersion)
        {
            int count = 0;
            foreach (SupportedClient supportedClient in plugin.Instance.SupportedClients)
            {
                if (supportedClient.Version == clientVersion)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
