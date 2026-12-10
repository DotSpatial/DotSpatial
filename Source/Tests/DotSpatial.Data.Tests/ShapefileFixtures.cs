// Copyright (c) DotSpatial Team. All rights reserved.
// Licensed under the MIT license. See License.txt file in the project root for full license information.

using System;
using System.IO;
using System.Text;

namespace DotSpatial.Data.Tests
{
    /// <summary>
    /// Creates small, deterministic point shapefiles without relying on the reader or writer under test.
    /// </summary>
    internal static class ShapefileFixtures
    {
        internal const int HeaderLength = 65;
        internal const int RecordLength = 9;

        /// <summary>
        /// Writes three points and their attributes. A deleted physical record can be inserted between
        /// the first and second active records, matching DotSpatial's active-record header convention.
        /// </summary>
        internal static string Create(string directory, string name, bool withDeletedRecord = false)
        {
            string path = Path.Combine(directory, name + ".shp");

            using (var writer = new BinaryWriter(File.Create(path)))
            {
                WriteShapeHeader(writer, 92);
                for (int i = 0; i < 3; i++)
                {
                    WriteBigEndian(writer, i + 1);
                    WriteBigEndian(writer, 10);
                    writer.Write(1);
                    writer.Write(10d + i);
                    writer.Write(20d + i);
                }
            }

            using (var writer = new BinaryWriter(File.Create(Path.ChangeExtension(path, ".shx"))))
            {
                WriteShapeHeader(writer, 62);
                for (int i = 0; i < 3; i++)
                {
                    WriteBigEndian(writer, 50 + i * 14);
                    WriteBigEndian(writer, 10);
                }
            }

            using (var writer = new BinaryWriter(File.Create(Path.ChangeExtension(path, ".dbf"))))
            {
                writer.Write((byte)3);
                writer.Write(new byte[] { 126, 1, 1 });
                writer.Write(3);
                writer.Write((short)HeaderLength);
                writer.Write((short)RecordLength);
                writer.Write(new byte[20]);

                // A single character field named NAME with an eight-byte value.
                var fieldName = new byte[11];
                Encoding.ASCII.GetBytes("NAME").CopyTo(fieldName, 0);
                writer.Write(fieldName);
                writer.Write((byte)'C');
                writer.Write(0);
                writer.Write((byte)8);
                writer.Write((byte)0);
                writer.Write(new byte[14]);
                writer.Write((byte)0x0D);

                WriteRecord(writer, "First", false);
                if (withDeletedRecord) WriteRecord(writer, "Deleted", true);
                WriteRecord(writer, "Second", false);
                WriteRecord(writer, "Third", false);
                writer.Write((byte)0x1A);
            }

            return path;
        }

        /// <summary>
        /// Overwrites bytes at the specified offset without changing the rest of the file.
        /// </summary>
        internal static void Patch(string path, int offset, byte[] bytes)
        {
            using (var stream = File.Open(path, FileMode.Open, FileAccess.Write))
            {
                stream.Position = offset;
                stream.Write(bytes, 0, bytes.Length);
            }
        }

        private static void WriteRecord(BinaryWriter writer, string value, bool deleted)
        {
            writer.Write((byte)(deleted ? '*' : ' '));
            writer.Write(Encoding.ASCII.GetBytes(value.PadRight(8)));
        }

        private static void WriteShapeHeader(BinaryWriter writer, int lengthInWords)
        {
            WriteBigEndian(writer, 9994);
            writer.Write(new byte[20]);
            WriteBigEndian(writer, lengthInWords);
            writer.Write(1000);
            writer.Write(1);
            writer.Write(10d);
            writer.Write(20d);
            writer.Write(12d);
            writer.Write(22d);
            writer.Write(new byte[32]);
        }

        private static void WriteBigEndian(BinaryWriter writer, int value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            if (BitConverter.IsLittleEndian) Array.Reverse(bytes);
            writer.Write(bytes);
        }
    }
}
