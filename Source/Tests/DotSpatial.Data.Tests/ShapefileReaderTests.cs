// Copyright (c) DotSpatial Team. All rights reserved.
// Licensed under the MIT license. See License.txt file in the project root for full license information.

using System;
using System.IO;
using NUnit.Framework;

namespace DotSpatial.Data.Tests
{
    /// <summary>
    /// Regression tests for corrupted shapefiles and DBF record offsets (issue #1572).
    /// </summary>
    [TestFixture]
    public class ShapefileReaderTests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "DotSpatial.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_directory, true);
        }

        [TestCase("InvalidRecordCount", 4, 10, 4)]
        [TestCase("InvalidHeaderLength", 8, 32, 2)]
        [TestCase("InvalidRecordLength", 10, 0, 2)]
        [TestCase("InvalidFieldLength", 48, 40, 1)]
        [Timeout(5000)]
        public void InvalidDbfHeaderIsRejected(string name, int offset, int value, int byteCount)
        {
            string path = ShapefileFixtures.Create(_directory, name);
            byte[] bytes = BitConverter.GetBytes(value);
            Array.Resize(ref bytes, byteCount);
            ShapefileFixtures.Patch(Path.ChangeExtension(path, ".dbf"), offset, bytes);

            Assert.Throws<InvalidDataException>(() => FeatureSet.OpenFile(path));
        }

        [Test]
        [Timeout(5000)]
        public void MissingDbfIsReportedAsFileNotFound()
        {
            string path = ShapefileFixtures.Create(_directory, "MissingDbf");
            string dbfPath = Path.ChangeExtension(path, ".dbf");
            File.Delete(dbfPath);

            var exception = Assert.Throws<FileNotFoundException>(() => FeatureSet.OpenFile(path));
            Assert.That(exception.FileName, Is.EqualTo(dbfPath));
        }

        [Test]
        [Timeout(5000)]
        public void TruncatedDbfIsRejected()
        {
            string path = ShapefileFixtures.Create(_directory, "TruncatedDbf");
            using (var stream = File.OpenWrite(Path.ChangeExtension(path, ".dbf")))
                stream.SetLength(ShapefileFixtures.HeaderLength + ShapefileFixtures.RecordLength);

            Assert.Throws<InvalidDataException>(() => FeatureSet.OpenFile(path));
        }

        [Test]
        [Timeout(5000)]
        public void UnsupportedShapeTypeIsRejected()
        {
            string path = ShapefileFixtures.Create(_directory, "InvalidShapeHeader");
            // MultiPatch is not supported by this version of DotSpatial.
            ShapefileFixtures.Patch(path, 32, BitConverter.GetBytes(31));

            Assert.Throws<NotImplementedException>(() => FeatureSet.OpenFile(path));
        }

        [TestCase(false)]
        [TestCase(true)]
        [Timeout(5000)]
        public void ValidRecordsCanBeReadWithOrWithoutInvalidTerminator(bool invalidTerminator)
        {
            string path = ShapefileFixtures.Create(_directory, "Valid");
            if (invalidTerminator)
                ShapefileFixtures.Patch(Path.ChangeExtension(path, ".dbf"), 64, new byte[] { 0 });

            using (var featureSet = FeatureSet.OpenFile(path))
            {
                Assert.That(featureSet, Is.Not.Null);
                featureSet.FillAttributes();
                Assert.That(featureSet.DataTable.Rows.Count, Is.EqualTo(3));
                Assert.That(featureSet.DataTable.Rows[0]["NAME"], Is.EqualTo("First"));
                Assert.That(featureSet.DataTable.Rows[1]["NAME"], Is.EqualTo("Second"));
                Assert.That(featureSet.DataTable.Rows[2]["NAME"], Is.EqualTo("Third"));
            }
        }

        [Test]
        [Timeout(5000)]
        public void DeletedRecordsDoNotShiftActiveAttributes()
        {
            string path = ShapefileFixtures.Create(_directory, "DeletedRecord", true);

            using (var featureSet = FeatureSet.OpenFile(path))
            {
                Assert.That(featureSet, Is.Not.Null);
                featureSet.FillAttributes();
                Assert.That(featureSet.DataTable.Rows.Count, Is.EqualTo(3));
                Assert.That(featureSet.DataTable.Rows[0]["NAME"], Is.EqualTo("First"));
                Assert.That(featureSet.DataTable.Rows[1]["NAME"], Is.EqualTo("Second"));
                Assert.That(featureSet.DataTable.Rows[2]["NAME"], Is.EqualTo("Third"));
            }
        }

        [Test]
        [Timeout(5000)]
        public void TruncatedRecordAfterOpeningProducesEmptyAttributeRow()
        {
            string path = ShapefileFixtures.Create(_directory, "TruncatedAfterOpen");
            var table = new AttributeTable(path);

            using (var stream = File.OpenWrite(Path.ChangeExtension(path, ".dbf")))
                stream.SetLength(ShapefileFixtures.HeaderLength + 2 * ShapefileFixtures.RecordLength + 3);

            table.Fill(3);
            Assert.That(table.Table.Rows.Count, Is.EqualTo(3));
            Assert.That(table.Table.Rows[0]["NAME"], Is.EqualTo("First"));
            Assert.That(table.Table.Rows[1]["NAME"], Is.EqualTo("Second"));
            Assert.That(table.Table.Rows[2]["NAME"], Is.EqualTo(DBNull.Value));
        }
    }
}
