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
using System;
using System.IO;
#endregion

namespace ItemEditor
{
    public class Utils
    {
        public static bool ByteArrayCompare(byte[] a1, byte[] a2)
        {
            if (a1.Length != a2.Length)
            {
                return false;
            }

            for (int i = 0; i < a1.Length; i++)
            {
                if (a1[i] != a2[i])
                {
                    return false;
                }
            }

            return true;
        }

        public static uint ReadFileSignature(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                return 0;
            }

            using (FileStream fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (BinaryReader reader = new BinaryReader(fileStream))
            {
                return reader.ReadUInt32();
            }
        }

        public static string FindClientFile(string directory, string extension)
        {
            if (Directory.Exists(directory))
            {
                string path = Path.Combine(directory, "Tibia" + extension);
                if (File.Exists(path))
                {
                    return path;
                }

                foreach (string fileOn in Directory.GetFiles(directory))
                {
                    FileInfo file = new FileInfo(fileOn);
                    if (file.Extension.Equals(extension))
                    {
                        return file.FullName;
                    }
                }
            }

            return string.Empty;
        }

        public static uint TryGetClientVersionFromPath(string directory)
        {
            if (string.IsNullOrEmpty(directory))
            {
                return 0;
            }

            string folderName = Path.GetFileName(directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            uint clientVersion;
            if (uint.TryParse(folderName, out clientVersion))
            {
                return clientVersion;
            }

            return 0;
        }

        public static string FormatClientDescription(uint version, int variantIndex)
        {
            string description = string.Format("Client {0}.{1}", version / 100, version % 100);
            if (variantIndex > 0)
            {
                description += string.Format(" v{0}", variantIndex);
            }

            return description;
        }
    }
}
