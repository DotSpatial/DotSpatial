using System.Collections.Generic;
using System.Drawing;
using DotSpatial.Data;
using DotSpatial.Symbology;
using NUnit.Framework;

namespace DotSpatial.Controls.Tests
{
    [TestFixture]
    public class MapGroupTest
    {
        [TestCase(DynamicVisibilityMode.ZoomedIn, 500, true)]
        [TestCase(DynamicVisibilityMode.ZoomedIn, 1000, true)]
        [TestCase(DynamicVisibilityMode.ZoomedIn, 1500, false)]
        [TestCase(DynamicVisibilityMode.ZoomedOut, 500, false)]
        [TestCase(DynamicVisibilityMode.ZoomedOut, 1000, true)]
        [TestCase(DynamicVisibilityMode.ZoomedOut, 1500, true)]
        public void DrawRegionsDynamicVisibilityTest(
            DynamicVisibilityMode mode,
            double extentWidth,
            bool expected)
        {
            using var frame = new MapFrame();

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

            frame.ViewExtents = new Extent(
                0, 0, extentWidth, extentWidth);

            var args = new MapArgs(
                new Rectangle(0, 0, 100, 100),
                frame.ViewExtents);

            var regions = new List<Extent>
            {
                frame.ViewExtents
            };

            layer.DrawCount = 0;

            group.DrawRegions(args, regions, false);

            Assert.AreEqual(expected ? 1 : 0, layer.DrawCount);
        }

        private class TestPointLayer : MapPointLayer
        {
            public int DrawCount { get; set; }

            public override void DrawRegions(
                MapArgs args,
                List<Extent> regions,
                bool selected)
            {
                DrawCount++;
            }
        }
    }
}
