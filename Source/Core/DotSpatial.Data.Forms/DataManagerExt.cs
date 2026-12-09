// Copyright (c) DotSpatial Team. All rights reserved.
// Licensed under the MIT license. See License.txt file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace DotSpatial.Data.Forms
{
    /// <summary>
    /// Extend the data manager with some convenient dialog spawning options.
    /// </summary>
    public static class DataManagerExt
    {
        /// <summary>
        /// This opens a file, but populates the dialog filter with only vector formats.
        /// </summary>
        /// <param name="self">this.</param>
        /// <returns>An IFeatureSet with the data from the file specified in a dialog, or null if nothing load.</returns>
        public static IFeatureSet OpenVector(this IDataManager self)
        {
            var ofd = new OpenFileDialog { Filter = self.VectorReadFilter };
            if (ofd.ShowDialog() != DialogResult.OK) return null;
            return self.OpenFile(ofd.FileName, self.LoadInRam, self.ProgressHandler) as IFeatureSet;
        }

        /// <summary>
        /// This uses an open dialog filter with only vector extensions but where multi-select is
        /// enabled, hence allowing multiple vectors to be returned in this list.
        /// </summary>
        /// <param name="self">this.</param>
        /// <returns>The enumerable or vectors.</returns>
        public static IEnumerable<IFeatureSet> OpenVectors(this IDataManager self)
        {
            var ofd = new OpenFileDialog { Filter = self.VectorReadFilter, Multiselect = true };
            if (ofd.ShowDialog() != DialogResult.OK) yield break;
            foreach (var name in ofd.FileNames)
            {
                var ds = self.OpenVector(name, self.LoadInRam, self.ProgressHandler);
                if (ds != null) yield return ds;
            }
        }

        /// <summary>
        /// This opens a file, but populates the dialog filter with only raster formats.
        /// </summary>
        /// <param name="self">this.</param>
        /// <returns>for now an IDataSet.</returns>
        public static IImageData OpenImage(this IDataManager self)
        {
            var ofd = new OpenFileDialog { Filter = self.ImageReadFilter };
            if (ofd.ShowDialog() != DialogResult.OK) return null;
            return self.OpenFile(ofd.FileName, self.LoadInRam, self.ProgressHandler) as IImageData;
        }

        /// <summary>
        /// This uses an open dialog filter with only image extensions for supported image formats,
        /// but where multi-select is enabled, and so allowing multiple images to be returned at once.
        /// </summary>
        /// <param name="self">this.</param>
        /// <returns>An Enumerable with the opened IImageData objects.</returns>
        public static IEnumerable<IImageData> OpenImages(this IDataManager self)
        {
            var ofd = new OpenFileDialog { Filter = self.ImageReadFilter, Multiselect = true };
            if (ofd.ShowDialog() != DialogResult.OK) yield break;
            foreach (var name in ofd.FileNames)
            {
                var id = self.OpenImage(name, self.ProgressHandler);
                if (id != null) yield return id;
            }
        }

        /// <summary>
        /// This launches an open file dialog and attempts to load the specified file.
        /// </summary>
        /// <param name="self">this.</param>
        /// <returns>An IDataSet with the data from the file specified in an open file dialog.</returns>
        public static IDataSet OpenFile(this IDataManager self)
        {
            var ofd = new OpenFileDialog { Filter = self.DialogReadFilter };
            if (ofd.ShowDialog() != DialogResult.OK) return null;
            return self.OpenFile(ofd.FileName, self.LoadInRam, self.ProgressHandler);
        }

        /// <summary>
        /// This launches an open file dialog that allows loading of several files at once
        /// and returns the datasets in a list.
        /// </summary>
        /// <param name="self">this.</param>
        /// <returns>An enumerable of all the files that were opened.</returns>
        public static IEnumerable<IDataSet> OpenFiles(this IDataManager self)
        {
            List<string> errors = new List<string>();
            foreach (IDataSet dataSet in self.OpenFiles(errors))
            {
                yield return dataSet;
            }

            ScrollableQuest.ShowLoadErrors(errors);
        }

        /// <summary>
        /// Opens selected files and collects errors without interrupting the remaining files.
        /// </summary>
        /// <param name="self">The data manager.</param>
        /// <param name="errors">The collection of loading errors.</param>
        /// <returns>The datasets that were opened successfully.</returns>
        public static IEnumerable<IDataSet> OpenFiles(this IDataManager self, ICollection<string> errors)
        {
            if (errors == null)
            {
                throw new ArgumentNullException(nameof(errors));
            }

            using (OpenFileDialog ofd = new OpenFileDialog { Multiselect = true, Filter = self.DialogReadFilter })
            {
                if (ofd.ShowDialog() != DialogResult.OK)
                {
                    yield break;
                }

                string[] filterparts = ofd.Filter.Split('|');
                int pos = (ofd.FilterIndex - 1) * 2;
                int index = filterparts[pos].IndexOf(" - ", StringComparison.Ordinal);
                string filterName = index > 0 ? filterparts[pos].Remove(index) : string.Empty; // provider entries contain a -, entries without - aren't specific providers but lists that contain endings more than one provider can open

                foreach (string name in ofd.FileNames)
                {
                    IDataSet ds;
                    try
                    {
                        ds = self.OpenFile(name, self.LoadInRam, self.ProgressHandler, filterName);
                    }
                    catch (Exception ex)
                    {
                        errors.Add(GetLoadErrorMessage(name, ex));
                        continue;
                    }

                    if (ds != null)
                    {
                        yield return ds;
                    }
                    else
                    {
                        errors.Add(string.Format(DataFormsMessageStrings.ScrollableQuest_NoData, name));
                    }
                }
            }
        }

        /// <summary>
        /// This opens a file, but populates the dialog filter with only raster formats.
        /// </summary>
        /// <param name="self">this.</param>
        /// <returns>An IRaster with the data from the file specified in an open file dialog.</returns>
        public static IRaster OpenRaster(this IDataManager self)
        {
            var ofd = new OpenFileDialog { Filter = self.RasterReadFilter };
            if (ofd.ShowDialog() != DialogResult.OK) return null;
            return self.OpenFile(ofd.FileName, self.LoadInRam, self.ProgressHandler) as IRaster;
        }

        /// <summary>
        /// This uses an open dialog filter with only raster extensions but where multi-select is
        /// enabled, hence allowing multiple rasters to be returned in this list.
        /// </summary>
        /// <param name="self">this.</param>
        /// <returns>An enumerable or rasters.</returns>
        public static IEnumerable<IRaster> OpenRasters(this IDataManager self)
        {
            var ofd = new OpenFileDialog { Filter = self.RasterReadFilter, Multiselect = true };
            if (ofd.ShowDialog() != DialogResult.OK) yield break;
            foreach (var name in ofd.FileNames)
            {
                var ds = self.OpenRaster(name, self.LoadInRam, self.ProgressHandler);
                if (ds != null) yield return ds;
            }
        }
        /// <summary>
        /// Returns a complete loading error, adding the selected file only if the exception
        /// does not already identify that file or its associated shapefile components.
        /// </summary>
        /// <param name="fileName">The selected file.</param>
        /// <param name="exception">The exception raised while loading the file.</param>
        /// <returns>A message suitable for displaying independently.</returns>
        public static string GetLoadErrorMessage(string fileName, Exception exception)
        {
            string message = exception.Message;
            if (string.IsNullOrEmpty(fileName))
            {
                return message;
            }

            if (message.IndexOf(fileName, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return message;
            }

            // A shapefile reader may identify the DBF or SHX instead of the selected SHP.
            string extension = System.IO.Path.GetExtension(fileName);
            if (string.Equals(extension, ".shp", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(extension, ".dbf", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(extension, ".shx", StringComparison.OrdinalIgnoreCase))
            {
                foreach (string component in new[] { ".shp", ".dbf", ".shx" })
                {
                    if (message.IndexOf(System.IO.Path.ChangeExtension(fileName, component), StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return message;
                    }
                }
            }

            return string.Format(DataFormsMessageStrings.ScrollableQuest_LoadErrorFormat, fileName, message);
        }

        /// <summary>
        /// Returns a localized message when a dataset cannot be converted into a map layer.
        /// </summary>
        /// <param name="fileName">The file associated with the dataset.</param>
        /// <returns>The error message.</returns>
        public static string GetLayerCreationErrorMessage(string fileName)
        {
            return string.Format(DataFormsMessageStrings.ScrollableQuest_NoLayer, fileName);
        }
    }
}