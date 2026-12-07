// Copyright (c) DotSpatial Team. All rights reserved.
// Licensed under the MIT license. See License.txt file in the project root for full license information.

using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using DotSpatial.Data;
using DotSpatial.Symbology;
using NUnit.Framework;

namespace DotSpatial.Controls.Tests
{
    /// <summary>
    /// Tests for the MapGroup class.
    /// </summary>
    [TestFixture]
    public class MapGroupTest
    {
        /// <summary>
        /// Verifies that layers within a group are drawn according to
        /// their dynamic visibility settings.
        /// </summary>
        /// <param name="mode">The dynamic visibility mode.</param>
        /// <param name="extentWidth">The width of the map extent.</param>
        /// <param name="expected">Whether the layer should be drawn.</param>
        [TestCase(DynamicVisibilityMode.ZoomedIn, 500, true)]
        [TestCase(DynamicVisibilityMode.ZoomedIn, 1000, true)]
        [TestCase(DynamicVisibilityMode.ZoomedIn, 1500, false)]
        [TestCase(DynamicVisibilityMode.ZoomedOut, 500, false)]
        [TestCase(DynamicVisibilityMode.ZoomedOut, 1000, true)]
        [TestCase(DynamicVisibilityMode.ZoomedOut, 1500, true)]
        public void DrawRegionsDynamicVisibilityTest(DynamicVisibilityMode mode, double extentWidth, bool expected)
        {
            using var parent = new Control
            {
                Size = new Size(100, 100)
            };

            using var frame = new MapFrame(parent, new Extent(0, 0, extentWidth, extentWidth));

            var group = new MapGroup();
            frame.Layers.Add(group);

            var layer = new TestPointLayer
            {
                IsVisible = true,
                UseDynamicVisibility = true,
                DynamicVisibilityMode = mode,
                DynamicVisibilityWidth = 1000
            };

            group.Layers.Add(layer);

            var args = new MapArgs(new Rectangle(0, 0, 100, 100), frame.ViewExtents);

            var regions = new List<Extent>
            {
                frame.ViewExtents
            };

            layer.DrawCount = 0;
            group.DrawRegions(args, regions, false);
            Assert.AreEqual(expected ? 1 : 0, layer.DrawCount);
        }

        /// <summary>
        /// A point layer that records drawing calls without
        /// performing actual rendering.
        /// </summary>
        private class TestPointLayer : MapPointLayer
        {
            /// <summary>
            /// Gets or sets the number of DrawRegions calls.
            /// </summary>
            public int DrawCount { get; set; }

            /// <inheritdoc />
            public override void DrawRegions(MapArgs args, List<Extent> regions, bool selected)
            {
                DrawCount++;
            }
        }
    }
}
