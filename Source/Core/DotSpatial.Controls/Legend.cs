// Copyright (c) DotSpatial Team. All rights reserved.
// Licensed under the MIT license. See License.txt file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using DotSpatial.Data;
using DotSpatial.Data.Forms;
using DotSpatial.Symbology;
using DotSpatial.Symbology.Forms;

namespace DotSpatial.Controls
{
    /// <summary>
    /// The legend is used to show a list of all the layers inside of Map. It describes the different categories of each layer with the help of a symbol and the categories legend text.
    /// </summary>
    [ToolboxItem(true)]
    public class Legend : ScrollingControl, ILegend
    {
        #region Fields

        private readonly ContextMenuStrip _contextMenu;
        private readonly TextBox _editBox;
        private readonly Icon _icoChecked;
        private readonly Icon _icoUnchecked;
        private readonly HashSet<ILegendItem> _selection;
        private ILayer _dragItem;
        private IGroup _dropGroup;
        private int _dropIndex;
        private Point _dragStart;
        private IColorCategory _editCategory;
        private Pen _highlightBorderPen;
        private bool _ignoreHide;
        private bool _isDragging;
        private List<LegendBox> _legendBoxes; // for hit-testing
        private Rectangle _previousLine;
        private LegendBox _previousMouseDown;
        private Brush _selectionFontBrush;
        private Color _selectionFontColor;
        private Color _selectionHighlight;
        private TabColorDialog _tabColorDialog;
        private bool _wasDoubleClick;

        #endregion

        #region  Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="Legend"/> class.
        /// </summary>
        public Legend()
        {
            RootNodes = new List<ILegendItem>();
            _icoChecked = Images.Checked;
            _icoUnchecked = Images.Unchecked;
            _contextMenu = new ContextMenuStrip();
            _selection = new HashSet<ILegendItem>();
            _editBox = new TextBox
            {
                Parent = this,
                Visible = false
            };
            _editBox.LostFocus += EditBoxLostFocus;
            Indentation = 30;
            _legendBoxes = new List<LegendBox>();

            BackColor = Color.White;
            SelectionFontColor = Color.Black;
            SelectionHighlight = Color.FromArgb(215, 238, 252);

            // Adding a legend ensures that symbology dialogs will be properly launched.
            // Otherwise, an ordinary map may not even need them.
            SharedEventHandlers = new SymbologyEventManager
            {
                Owner = FindForm()
            };
        }

        #endregion

        #region Events

        /// <summary>
        /// Occurs when a mouse up is initiated within a checkbox.
        /// </summary>
        public event EventHandler<ItemMouseEventArgs> CheckBoxMouseUp;

        /// <summary>
        /// Occurs when a mouse down is initiated within an expand box.
        /// </summary>
        public event EventHandler<ItemMouseEventArgs> ExpandBoxMouseDown;

        /// <summary>
        /// Occurs when a mousedown is initiated within an existing legend item
        /// </summary>
        public event EventHandler<ItemMouseEventArgs> ItemMouseDown;

        /// <summary>
        /// Occurs when the mouse is moving over an item.
        /// </summary>
        public event EventHandler<ItemMouseEventArgs> ItemMouseMove;

        /// <summary>
        /// Occurs when a mouse up occurs insize of a specific item.
        /// </summary>
        public event EventHandler<ItemMouseEventArgs> ItemMouseUp;

        /// <summary>
        /// Occurs when the drag method is used to alter the order of layers or
        /// groups in the legend.
        /// </summary>
        public event EventHandler OrderChanged;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets an integer representing how far child nodes are indented when compared to the parent nodes.
        /// </summary>
        [Category("Appearance")]
        [Description("Gets or sets the indentation in pixels between a parent item and its children.")]
        public int Indentation { get; set; }

        /// <summary>
        /// Gets a height for each item based on the height of the font.
        /// </summary>
        [Category("Appearance")]
        [Description("Gets the height (which depends on the font) for each item.")]
        public int ItemHeight
        {
            get
            {
                if (Font.Height < 20) return 20;
                return Font.Height + 4;
            }
        }

        /// <summary>
        /// Gets or sets the progress handler for any progress messages like re-drawing images for rasters.
        /// </summary>
        [Category("Controls")]
        [Description("Gets or sets the progress handler for any progress messages like re-drawing images for rasters")]
        public IProgressHandler ProgressHandler { get; set; }

        /// <summary>
        /// Gets or sets the list of map frames being displayed by this legend.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public List<ILegendItem> RootNodes { get; set; }

        /// <summary>
        /// Gets or sets the selection font color.
        /// </summary>
        [Category("Appearance")]
        [Description("Specifies the color of the font in selected legend items.")]
        public Color SelectionFontColor
        {
            get
            {
                return _selectionFontColor;
            }

            set
            {
                _selectionFontColor = value;
                _selectionFontBrush?.Dispose();
                _selectionFontBrush = new SolidBrush(_selectionFontColor);
                IsInitialized = false;
            }
        }

        /// <summary>
        /// Gets or sets the principal color that a selected text box is highlighted with.
        /// </summary>
        [Category("Appearance")]
        [Description("Specifies the color that a selected text box is highlighted with.")]
        public Color SelectionHighlight
        {
            get
            {
                return _selectionHighlight;
            }

            set
            {
                _selectionHighlight = value;
                _highlightBorderPen?.Dispose();
                float med = _selectionHighlight.GetBrightness();
                float border = med - .25f;
                if (border < 0f) border = 0f;
                _highlightBorderPen = new Pen(SymbologyGlobal.ColorFromHsl(_selectionHighlight.GetHue(), _selectionHighlight.GetSaturation(), border));
            }
        }

        /// <summary>
        /// Gets or sets the SharedEventHandler that is used for working with shared layer events.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public SymbologyEventManager SharedEventHandlers { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the legend is used to determine whether a layer is selectable.
        /// If true, a layer is only selectable if it or a superior object (parental group, mapframe) is selected in legend.
        /// If false, the selectable state of the layers gets either determined by a plugin like SetSelectable or developers handle the selectable state by code.
        /// By default legend is used, but if the SetSelectable plugin gets loaded this is used instead of the legend.
        /// </summary>
        public bool UseLegendForSelection { get; set; } = true;

        #endregion

        #region Methods

        /// <summary>
        /// Adds a map frame as a root node, and links an event handler to update
        /// when the mapframe triggers an ItemChanged event.
        /// </summary>
        /// <param name="mapFrame">The map frame that gets added.</param>
        public void AddMapFrame(IFrame mapFrame)
        {
            mapFrame.IsSelected = true;
            if (!RootNodes.Contains(mapFrame))
            {
                OnIncludeMapFrame(mapFrame);
            }

            RootNodes.Add(mapFrame);
            RefreshNodes();
        }

        /// <summary>
        /// Un-selects any selected items in the legend.
        /// </summary>
        public void ClearSelection()
        {
            var list = _selection.ToList();
            IFrame parentMap = null;
            if (list.Count > 0)
            {
                parentMap = list[0].ParentMapFrame();
                parentMap?.SuspendEvents();
            }

            foreach (var lb in list)
            {
                lb.IsSelected = false;
            }

            _selection.Clear();
            parentMap?.ResumeEvents();
            RefreshNodes();
        }

        /// <summary>
        /// Given the current list of Maps or 3DMaps, it rebuilds the treeview nodes.
        /// </summary>
        public void RefreshNodes()
        {
            // do any code that needs to happen if content changes
            HideEditBox(false); // Hide the EditBox to avoid memory leaks, because _previousMouseDown contains reference to Layer. Do not simply set _previousMouseDown to null, because this would detach the EditBox from _previousMouseDown.
            IsInitialized = false;
            Invalidate();
        }

        /// <summary>
        /// Removes the specified map frame if it is a root node.
        /// </summary>
        /// <param name="mapFrame">Map frame that gets removed.</param>
        /// <param name="preventRefresh">Boolean, if true, removing the map frame will not automatically force a refresh of the legend.</param>
        public void RemoveMapFrame(IFrame mapFrame, bool preventRefresh)
        {
            RootNodes.Remove(mapFrame);
            if (!RootNodes.Contains(mapFrame)) OnExcludeMapFrame(mapFrame);
            if (preventRefresh) return;
            RefreshNodes();
        }

        /// <summary>
        /// Overrides the drawing method to account for drawing lines when an item is being dragged to a new position.
        /// </summary>
        /// <param name="e">A PaintEventArgs.</param>
        protected override void OnDraw(PaintEventArgs e)
        {
            base.OnDraw(e);

            using (var pen = new Pen(BackColor))
            {
                e.Graphics.DrawRectangle(pen, e.ClipRectangle);
            }

            if (_isDragging && !_previousLine.IsEmpty)
            {
                e.Graphics.DrawLine(Pens.Black, _previousLine.X, _previousLine.Y + 2, _previousLine.Right, _previousLine.Y + 2);
            }
        }

        /// <summary>
        /// Occurs when we need to no longer listen to the map frame events.
        /// </summary>
        /// <param name="mapFrame">Map frame that gets excluded.</param>
        protected virtual void OnExcludeMapFrame(IFrame mapFrame)
        {
            mapFrame.ItemChanged -= MapFrameItemChanged;
            mapFrame.LayerSelected -= LayersLayerSelected;
            mapFrame.LayerRemoved -= MapFrameOnLayerRemoved;
        }

        /// <summary>
        /// Also hides the edit box so that it doesn't seem displaced from the item.
        /// </summary>
        /// <param name="sender">Sender that raised the event.</param>
        /// <param name="e">The event args.</param>
        protected override void OnHorizontalScroll(object sender, ScrollEventArgs e)
        {
            HideEditBox(true);
            base.OnHorizontalScroll(sender, e);
        }

        /// <summary>
        /// Occurs when linking the map frame.
        /// </summary>
        /// <param name="mapFrame">Map frame that gets included.</param>
        protected virtual void OnIncludeMapFrame(IFrame mapFrame)
        {
            mapFrame.ItemChanged += MapFrameItemChanged;
            mapFrame.LayerSelected += LayersLayerSelected;
            mapFrame.LayerRemoved += MapFrameOnLayerRemoved;
        }

        /// <summary>
        /// Extends initialize to draw "non-selected" elements.
        /// </summary>
        /// <param name="e">The event args.</param>
        protected override void OnInitialize(PaintEventArgs e)
        {
            // draw standard background image to buffer
            base.OnInitialize(e);
            PointF topLeft = new Point(0, 0);
            if (RootNodes == null || RootNodes.Count == 0) return;
            _legendBoxes = new List<LegendBox>();
            foreach (var item in RootNodes)
            {
                var args = new DrawLegendItemArgs(e.Graphics, item, ClientRectangle, topLeft);
                OnInitializeItem(args);
                topLeft.Y += SizeItem((int)topLeft.X, item, e.Graphics).Height;
            }
        }

        /// <summary>
        /// Draws the legend item from the DrawLegendItemArgs with all its child items.
        /// </summary>
        /// <param name="e">DrawLegendItemArgs that are needed to draw the legend item.</param>
        /// <returns>The position where the next LegendItem can be drawn.</returns>
        protected virtual PointF OnInitializeItem(DrawLegendItemArgs e)
        {
            if (!e.Item.LegendItemVisible) return e.TopLeft;

            UpdateActions(e.Item);

            PointF topLeft = e.TopLeft;
            PointF tempTopLeft = topLeft;
            if (topLeft.Y > ControlRectangle.Bottom)
            {
                return topLeft; // drawing would be below the screen
            }

            if (topLeft.Y > ControlRectangle.Top - ItemHeight)
            {
                // Draw the item itself
                var itemBox = new LegendBox
                {
                    Item = e.Item,
                    Bounds = new Rectangle(0, (int)topLeft.Y, Width, ItemHeight),
                    Indent = (int)topLeft.X / Indentation
                };
                _legendBoxes.Add(itemBox);

                DrawPlusMinus(e.Graphics, ref tempTopLeft, itemBox);

                int ih = ItemHeight;

                if (e.Item.LegendSymbolMode == SymbolMode.Symbol)
                {
                    Size s = e.Item.GetLegendSymbolSize();
                    if (s.Height > ih) tempTopLeft.Y += 3;
                }

                if (e.Item.LegendSymbolMode == SymbolMode.Symbol || e.Item.LegendSymbolMode == SymbolMode.GroupSymbol)
                {
                    DrawSymbol(e.Graphics, ref tempTopLeft, itemBox);
                }

                if (e.Item.LegendSymbolMode == SymbolMode.Checkbox)
                {
                    DrawCheckBoxes(e.Graphics, ref tempTopLeft, itemBox);
                }

                int width = (int)e.Graphics.MeasureString(e.Item.LegendText, Font).Width;
                int dY = 0;
                if (e.Item.LegendSymbolMode == SymbolMode.Symbol)
                {
                    Size s = e.Item.GetLegendSymbolSize();
                    if (s.Height > ih) dY = (s.Height - ih) / 2;
                    tempTopLeft.Y += dY;
                }

                tempTopLeft.Y += (ih - Font.Height) / 2F;

                itemBox.Textbox = new Rectangle((int)tempTopLeft.X, (int)topLeft.Y + dY, width, ItemHeight);
                if (itemBox.Item.IsSelected)
                {
                    _selection.Add(itemBox.Item);
                    Rectangle innerBox = itemBox.Textbox;
                    innerBox.Inflate(-1, -1);
                    using (var b = HighlightBrush(innerBox))
                    {
                        e.Graphics.FillRectangle(b, innerBox);
                    }

                    SymbologyGlobal.DrawRoundedRectangle(e.Graphics, _highlightBorderPen, itemBox.Textbox);
                    e.Graphics.DrawString(e.Item.LegendText, Font, _selectionFontBrush, tempTopLeft);
                }
                else
                {
                    e.Graphics.DrawString(e.Item.LegendText, Font, Brushes.Black, tempTopLeft);
                }
            }

            int h = ItemHeight;
            if (e.Item.LegendSymbolMode == SymbolMode.Symbol)
            {
                Size s = e.Item.GetLegendSymbolSize();
                if (s.Height > h) h = s.Height + 6;
            }

            topLeft.Y += h;

            if (e.Item.IsExpanded)
            {
                topLeft.X += Indentation;
                if (e.Item.LegendItems != null)
                {
                    List<ILegendItem> items = e.Item.LegendItems.ToList();
                    if (e.Item is IGroup) items.Reverse(); // reverse layers because of drawing order, don't bother reversing categories.
                    foreach (var item in items)
                    {
                        var args = new DrawLegendItemArgs(e.Graphics, item, e.ClipRectangle, topLeft);
                        topLeft = OnInitializeItem(args);
                        if (topLeft.Y > ControlRectangle.Bottom) break;
                    }
                }

                topLeft.X -= Indentation;
            }

            return topLeft;
        }

        /// <summary>
        /// The coordinates are in legend coordinates, but a LegendBox is provided to define the
        /// coordinates of the specified object.
        /// </summary>
        /// <param name="e">An ItemMouseEventArgs.</param>
        protected virtual void OnItemMouseDown(ItemMouseEventArgs e)
        {
            ItemMouseDown?.Invoke(this, e);
        }

        /// <summary>
        /// Fires the ItemMouseMove Event, which handles the mouse moving over one of the legend items.
        /// </summary>
        /// <param name="e">An ItemMouseEventArgs.</param>
        protected virtual void OnItemMouseMove(ItemMouseEventArgs e)
        {
            ItemMouseMove?.Invoke(this, e);
        }

        /// <summary>
        /// Checks for checkbox changes and fires the ItemMouseUp event.
        /// </summary>
        /// <param name="e">The event  args.</param>
        protected virtual void OnItemMouseUp(ItemMouseEventArgs e)
        {
            ItemMouseUp?.Invoke(this, e);
        }

        /// <inheritdoc />
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            _wasDoubleClick = true;
            Point loc = new(e.X + ControlRectangle.X, e.Location.Y + ControlRectangle.Top);
            foreach (LegendBox lb in _legendBoxes)
            {
                if (!lb.Bounds.Contains(loc) || lb.CheckBox.Contains(loc)) continue;
                if (lb.Item is ILineCategory lc)
                {
                    using var lsDialog = new DetailedLineSymbolDialog(lc.Symbolizer);
                    lsDialog.ShowDialog();
                }

                if (lb.Item is IPointCategory pc)
                {
                    using var dlg = new DetailedPointSymbolDialog(pc.Symbolizer);
                    dlg.ShowDialog();
                }

                if (lb.Item is IPolygonCategory polyCat)
                {
                    using var dlg = new DetailedPolygonSymbolDialog(polyCat.Symbolizer);
                    dlg.ShowDialog();
                }

                if (lb.Item is IFeatureLayer fl)
                {
                    using var layDialog = new LayerDialog(fl, new FeatureCategoryControl());
                    layDialog.ShowDialog();
                }

                if (lb.Item is IRasterLayer rl)
                {
                    using var dlg = new LayerDialog(rl, new RasterCategoryControl());
                    dlg.ShowDialog();
                }

                if (lb.Item is IColorCategory cb)
                {
                    _tabColorDialog = new TabColorDialog();
                    _tabColorDialog.ChangesApplied += TabColorDialogChangesApplied;
                    _tabColorDialog.StartColor = cb.LowColor;
                    _tabColorDialog.EndColor = cb.HighColor;
                    _editCategory = cb;
                    _tabColorDialog.ShowDialog(this);
                }
            }

            base.OnMouseDoubleClick(e);
        }

        /// <summary>
        /// Handles the case where the mouse down occurs.
        /// </summary>
        /// <param name="e">A MouseEventArgs.</param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            ClearDragState();
            HideEditBox(true);
            if (_legendBoxes == null || _legendBoxes.Count == 0)
            {
                return;
            }

            Point loc = new Point(e.X + ControlRectangle.X, e.Location.Y + ControlRectangle.Top);
            LegendBox box = _legendBoxes.FirstOrDefault(b => b.Bounds.Contains(loc));
            if (box != null)
            {
                ItemMouseEventArgs args = new ItemMouseEventArgs(e, box);
                DoItemMouseDown(args);
            }

            base.OnMouseDown(e);
        }

        /// <summary>
        /// Performs the default handling for mouse movememnt, and decides
        /// whether or not to fire an ItemMouseMove event.
        /// </summary>
        /// <param name="e">A MouseEventArgs.</param>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_legendBoxes == null)
            {
                return;
            }

            Point loc = new Point(e.X + ControlRectangle.X, e.Location.Y + ControlRectangle.Top);
            LegendBox currentBox = _legendBoxes.FirstOrDefault(b => b.Bounds.Contains(loc));
            if (currentBox != null)
            {
                ItemMouseEventArgs args = new ItemMouseEventArgs(e, currentBox);
                DoItemMouseMove(args);
            }

            if ((e.Button & MouseButtons.Left) == 0)
            {
                ClearDragState();
            }
            else if (_dragItem != null)
            {
                // A click must not become a drag because of a tiny mouse movement.
                Size dragSize = SystemInformation.DragSize;
                var dragBounds = new Rectangle(_dragStart.X - (dragSize.Width / 2), _dragStart.Y - (dragSize.Height / 2), dragSize.Width, dragSize.Height);

                if (!_isDragging && !dragBounds.Contains(e.Location))
                {
                    _isDragging = true;
                    InitializeDropTarget();
                }

                if (_isDragging && ClientRectangle.Contains(e.Location))
                {
                    // Keep the last valid target when the mouse is over an invalid position.
                    if (TryGetDropTarget(loc, currentBox, out IGroup group, out int index, out Rectangle line))
                    {
                        SetDropTarget(group, index, line);
                    }
                }
            }

            base.OnMouseMove(e);
        }

        /// <summary>
        /// Checks the Mouse Up event to see if it occurs inside a legend item.
        /// </summary>
        /// <param name="e">The event args.</param>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            try
            {
                // if the item was dragged it has to be moved to the new position
                if (_isDragging)
                {
                    // Use the exact target represented by the insertion line.
                    if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location) &&
                        _dragItem != null && _dropGroup != null)
                    {
                        if (MoveLayer(_dragItem, _dropGroup, _dropIndex))
                        {
                            OnOrderChanged();
                        }
                    }
                }
                else if (!_wasDoubleClick && _legendBoxes != null) // if it was neither dragged nor double clicked, process the click on the item
                {
                    Point loc = new Point(e.X + ControlRectangle.X, e.Location.Y + ControlRectangle.Top);
                    LegendBox box = _legendBoxes.FirstOrDefault(b => b.Bounds.Contains(loc));
                    if (box != null)
                    {
                        ItemMouseEventArgs args = new ItemMouseEventArgs(e, box);
                        DoItemMouseUp(args);
                    }
                }
            }
            finally
            {
                ClearDragState();
                _wasDoubleClick = false;
                base.OnMouseUp(e);
            }
        }

        /// <summary>
        /// Fires the OrderChanged Event.
        /// </summary>
        protected virtual void OnOrderChanged()
        {
            OrderChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Also hides the edit box so that it doesn't seme displaced from the item.
        /// </summary>
        /// <param name="sender">Sender that raised the event.</param>
        /// <param name="e">The event args.</param>
        protected override void OnVerticalScroll(object sender, ScrollEventArgs e)
        {
            HideEditBox(true);
            base.OnVerticalScroll(sender, e);
        }

        /// <summary>
        /// Recursive add method to handle nesting of menu items.
        /// </summary>
        /// <param name="parent">The parent.</param>
        /// <param name="mi">The menu item.</param>
        private static void AddMenuItem(ToolStripItemCollection parent, SymbologyMenuItem mi)
        {
            ToolStripMenuItem m = new(mi.Name, mi.Image, mi.ClickHandler);
            parent.Add(m);
            foreach (SymbologyMenuItem child in mi.MenuItems)
            {
                AddMenuItem(m.DropDownItems, child);
            }
        }

        /// <summary>
        /// Gets the child items in legend display order, reversing the collection order for groups.
        /// </summary>
        /// <param name="item">The parent legend item.</param>
        /// <returns>The child items in display order.</returns>
        private static IEnumerable<ILegendItem> GetLegendChildren(ILegendItem item)
        {
            var children = item.LegendItems ?? Enumerable.Empty<ILegendItem>();
            return item is IGroup ? children.Reverse() : children;
        }

        /// <summary>
        /// Sets SelectionEnabled true for all the children of the given collection.
        /// </summary>
        /// <param name="layers">Collection whose items SelectionEnabled state should be set to true.</param>
        private static void SetSelectionEnabledForChildren(IMapLayerCollection layers)
        {
            foreach (var mapLayer in layers)
            {
                mapLayer.SelectionEnabled = true;
                mapLayer.IsSelected = false; // the selection comes from higher up, so the layers gets deselected, so the user doesn't assume that only the selected items in the group are used for selection

                if (mapLayer is IMapGroup gr)
                {
                    SetSelectionEnabledForChildren(gr.Layers);
                }
                else
                {
                    if (mapLayer is IFeatureLayer fl)
                    {
                        // all categories get selection enabled
                        foreach (var cat in fl.Symbology.GetCategories())
                        {
                            cat.SelectionEnabled = true;
                            cat.IsSelected = false; // the selection comes from higher up, so the category gets deselected, so the user doesn't assume that only the selected categories of the layer get used for selection
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Updates the SelectionEnabled property of all the layers in the given collection.
        /// </summary>
        /// <param name="layers">The collection that gets updated.</param>
        private static void UpdateSelectionEnabled(IEnumerable<object> layers)
        {
            foreach (var mapLayer in layers.OfType<ILayer>())
            {
                mapLayer.SelectionEnabled = mapLayer.IsSelected; // enable selection if the current item is selected

                if (mapLayer is IMapGroup gr)
                {
                    // this is a group
                    if (gr.IsSelected)
                    {
                        SetSelectionEnabledForChildren(gr.Layers); // group is the selected item, so everything below is selected
                    }
                    else
                    {
                        UpdateSelectionEnabled(gr.Layers); // group is not the selected item, so find the selected item
                    }
                }
                else
                {
                    if (mapLayer is IFeatureLayer fl)
                    {
                        var cats = fl.Symbology.GetCategories().ToList();

                        // this is a layer with categories
                        if (mapLayer.IsSelected)
                        {
                            // all categories get selection enabled
                            foreach (var cat in cats)
                            {
                                cat.SelectionEnabled = true;
                                cat.IsSelected = false; // layer is selected, so the category gets deselected, so the user doesn't assume that only the selected categories of the layer get used for selection
                            }
                        }
                        else
                        {
                            // only selected categories get selection enabled
                            foreach (var cat in cats)
                            {
                                cat.SelectionEnabled = cat.IsSelected;
                            }

                            mapLayer.SelectionEnabled = cats.Any(_ => _.SelectionEnabled);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Clears the current drag state and removes the insertion line.
        /// </summary>
        private void ClearDragState()
        {
            if (!_previousLine.IsEmpty)
            {
                Invalidate(_previousLine);
            }

            _previousLine = Rectangle.Empty;
            _dragItem = null;
            _dropGroup = null;
            _dropIndex = -1;
            _isDragging = false;
        }

        /// <summary>
        /// Sets the original layer position as the initial drop target.
        /// </summary>
        private void InitializeDropTarget()
        {
            if (!(_dragItem.GetParentItem() is IGroup group))
            {
                return;
            }

            int index = group.IndexOf(_dragItem);
            if (!IsValidDropTarget(_dragItem, group, index))
            {
                return;
            }

            LegendBox box = _legendBoxes.FirstOrDefault(b => ReferenceEquals(b.Item, _dragItem));
            if (box == null)
            {
                return;
            }

            Rectangle line = GetDropLine(box.Bounds.Top, box.Indent);
            if (!line.IsEmpty)
            {
                SetDropTarget(group, index + 1, line);
            }
        }

        /// <summary>
        /// Updates the drop target and redraws the insertion line only if its position changes.
        /// </summary>
        /// <param name="group">The target group.</param>
        /// <param name="index">The insertion index before removing the dragged layer.</param>
        /// <param name="line">The insertion line in client coordinates.</param>
        private void SetDropTarget(IGroup group, int index, Rectangle line)
        {
            _dropGroup = group;
            _dropIndex = index;

            if (_previousLine == line)
            {
                return;
            }

            if (!_previousLine.IsEmpty)
            {
                Invalidate(_previousLine);
            }

            // draw the line on the position the layer would be moved to
            _previousLine = line;
            Invalidate(_previousLine);
        }

        /// <summary>
        /// Prepares a drag operation by storing the movable layer and the initial mouse position.
        /// </summary>
        /// <param name="e">The item mouse event args.</param>
        private void BeginDrag(ItemMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (!(e.ItemBox.Item is ILayer lyr))
            {
                // this is a category, it may be renamed but not moved
                return;
            }

            if (RootNodes.Contains(lyr))
            {
                // this is a root node, it may not be renamed or moved
                return;
            }

            // this is a layer, it may be moved and renamed
            if (lyr.GetParentItem() is IGroup)
            {
                _dragItem = lyr;
                _dragStart = e.Location;
            }
        }

        /// <summary>
        /// Handles expansion, selection and preparation of layer dragging when a legend item is clicked.
        /// </summary>
        /// <param name="e">The item mouse event args.</param>
        private void DoItemMouseDown(ItemMouseEventArgs e)
        {
            Point loc = new Point(e.X + ControlRectangle.X, e.Location.Y + ControlRectangle.Top);

            // Toggle expansion
            if (e.ItemBox.ExpandBox.Contains(loc))
            {
                e.ItemBox.Item.IsExpanded = !e.ItemBox.Item.IsExpanded;
                ExpandBoxMouseDown?.Invoke(this, e);

                ResetLegend();
                return;
            }

            // Checkboxes must not start a drag or rename operation.
            if (e.ItemBox.CheckBox.Contains(loc))
            {
                return;
            }

            // if the item was already selected
            if (e.ItemBox.Item.IsSelected)
            {
                // and the left mouse button is clicked while the control key is held, we deselect the item
                if (ModifierKeys == Keys.Control && e.Button == MouseButtons.Left)
                {
                    e.ItemBox.Item.IsSelected = false;
                    return;
                }

                // Start dragging
                if (e.Button == MouseButtons.Left)
                {
                    // otherwise we prepare to edit in textbox
                    if (_previousMouseDown == null)
                    {
                        ClearSelection();

                        e.ItemBox.Item.IsSelected = true;
                        _previousMouseDown = e.ItemBox;
                    }

                    BeginDrag(e);
                }
            }
            else
            {
                // Check for textbox clicking
                if (e.ItemBox.Textbox.Contains(loc))
                {
                    if (ModifierKeys != Keys.Control)
                    {
                        ClearSelection();
                    }

                    e.ItemBox.Item.IsSelected = true;
                    _previousMouseDown = null;

                    if (UseLegendForSelection)
                    {
                        UpdateSelectionEnabled(RootNodes.OfType<IMapFrame>().AsEnumerable());
                    }

                    // Selecting and dragging a layer can be done in a single mouse gesture.
                    if (ModifierKeys != Keys.Control)
                    {
                        BeginDrag(e);
                    }
                }
            }
        }

        /// <summary>
        /// Determines a valid layer insertion position from the mouse location and the legend item under the cursor.
        /// </summary>
        /// <param name="loc">The mouse position in document coordinates.</param>
        /// <param name="box">The legend box under the mouse, or null if no box was hit.</param>
        /// <param name="group">The target group.</param>
        /// <param name="index">The insertion index before removing the dragged layer.</param>
        /// <param name="line">The insertion line in client coordinates.</param>
        /// <returns>True if a valid drop target was found; otherwise, false.</returns>
        private bool TryGetDropTarget(Point loc, LegendBox box, out IGroup group, out int index, out Rectangle line)
        {
            group = null;
            index = -1;
            line = Rectangle.Empty;

            // There can be empty space below the last legend item, or below a tall symbol.
            bool after = false;
            if (box == null)
            {
                box = _legendBoxes.LastOrDefault(b => b.Bounds.Top <= loc.Y);
                if (box == null)
                {
                    return false;
                }

                after = true;
            }

            // The target must be a group, and the item must be a layer.
            // Categories are not layers. Treat them as part of their owning layer.
            ILegendItem item = box.Item;
            int top = box.Bounds.Top;
            int indent = box.Indent;
            while (!(item is ILayer) && item.GetParentItem() != null)
            {
                ILegendItem parent = item.GetParentItem();
                top = GetParentTop(parent, item, top);
                item = parent;
                indent--;
            }

            if (!(item is ILayer anchor))
            {
                return false;
            }

            int rowHeight = GetLegendRowHeight(anchor);

            if (anchor is IGroup)
            {
                after = after || loc.Y >= top + (rowHeight / 2);
            }
            else
            {
                // Treat the expanded layer and its categories as one block.
                // Choose the closest boundary, preferring a boundary within the visible area.
                int bottom = top + GetVisibleHeight(anchor);
                after = loc.Y - top >= bottom - loc.Y;
                bool topVisible = top >= ControlRectangle.Top && top <= ControlRectangle.Bottom;
                bool bottomVisible = bottom >= ControlRectangle.Top && bottom <= ControlRectangle.Bottom;
                if (topVisible != bottomVisible)
                {
                    after = bottomVisible;
                }
            }

            int lineY;
            int lineIndent;
            IGroup targetGroup;
            int targetIndex;

            // The root is not movable. Its header represents the top of its layer collection.
            // On group headers the lower half, indented to the right, means "into the group".
            if (anchor is IGroup container && (RootNodes.Contains(anchor) || (ReferenceEquals(box.Item, anchor) && after && loc.X >= (indent + 1) * Indentation && loc.Y < top + rowHeight)))
            {
                targetGroup = container;
                targetIndex = container.Count;
                lineY = top + rowHeight;
                lineIndent = indent + 1;
            }
            else
            {
                // Moving left at the bottom of an item allows a drop below an enclosing group,
                // rather than unintentionally inserting the layer into that group.
                while (after && loc.X < indent * Indentation && anchor.GetParentItem() is IGroup parentGroup && !RootNodes.Contains(parentGroup))
                {
                    top = GetParentTop(parentGroup, anchor, top);
                    anchor = parentGroup;
                    indent--;
                }

                targetGroup = anchor.GetParentItem() as IGroup;
                if (targetGroup == null)
                {
                    return false;
                }

                int anchorIndex = targetGroup.IndexOf(anchor);
                if (anchorIndex < 0)
                {
                    return false;
                }

                // The legend displays the collection in reverse drawing order.
                targetIndex = after ? anchorIndex : anchorIndex + 1;
                lineY = after ? top + GetVisibleHeight(anchor) : top;
                lineIndent = indent;
            }

            if (!IsValidDropTarget(_dragItem, targetGroup, targetIndex))
            {
                return false;
            }

            line = GetDropLine(lineY, lineIndent);
            if (line.IsEmpty)
            {
                return false;
            }

            group = targetGroup;
            index = targetIndex;
            return true;
        }

        /// <summary>
        /// Calculates the visible insertion line for a position in the legend.
        /// </summary>
        /// <param name="lineY">The vertical position in document coordinates.</param>
        /// <param name="lineIndent">The indentation level of the target layer.</param>
        /// <returns>The insertion line in client coordinates.</returns>
        private Rectangle GetDropLine(int lineY, int lineIndent)
        {
            // The legend boxes use document coordinates; the insertion line is drawn in client coordinates.
            if (ClientRectangle.Width == 0 || ClientRectangle.Height == 0)
            {
                return Rectangle.Empty;
            }

            // Keep the insertion line visible at the edge if the target boundary is outside the viewport.
            int y = Math.Max(0, Math.Min(lineY - ControlRectangle.Y, ClientRectangle.Height - 1));
            int left = Math.Max(0, (lineIndent * Indentation) - ControlRectangle.X);
            left = Math.Min(left, Math.Max(0, ClientRectangle.Width - Indentation));
            return new Rectangle(left, y - 2, ClientRectangle.Width - left, 4);
        }

        /// <summary>
        /// Checks whether the layer can be inserted into the specified group at the given index.
        /// </summary>
        /// <param name="layer">The layer being dragged.</param>
        /// <param name="group">The target group.</param>
        /// <param name="index">The insertion index before removing the dragged layer.</param>
        /// <returns>True if the drop target is valid; otherwise, false.</returns>
        private bool IsValidDropTarget(ILayer layer, IGroup group, int index)
        {
            if (layer == null || group == null || group.IsReadOnly || ReferenceEquals(layer, group) || group.IsChildOf(layer) || !group.CanReceiveItem(layer) || index < 0 || index > group.Count)
            {
                return false;
            }

            if (!(layer.GetParentItem() is IGroup source) || source.IsReadOnly || source.ParentMapFrame() == null || group.ParentMapFrame() == null)
            {
                return false;
            }

            // Map groups only accept map layers.
            if (group is IMapGroup && !(layer is IMapLayer))
            {
                return false;
            }

            int oldIndex = source.IndexOf(layer);
            if (oldIndex < 0)
            {
                return false;
            }

            // The original position is also a valid drop target.
            return ReferenceEquals(source, group) || group.IndexOf(layer) < 0;
        }

        /// <summary>
        /// Calculates the height of a single legend row, including additional space for tall symbols.
        /// </summary>
        /// <param name="item">The legend item.</param>
        /// <returns>The row height in pixels.</returns>
        private int GetLegendRowHeight(ILegendItem item)
        {
            int height = ItemHeight;
            if (item.LegendSymbolMode == SymbolMode.Symbol)
            {
                int symbolHeight = item.GetLegendSymbolSize().Height;
                if (symbolHeight > height)
                {
                    height = symbolHeight + 6;
                }
            }

            return height;
        }

        /// <summary>
        /// Calculates the total height of a legend item and its visible descendants when expanded.
        /// </summary>
        /// <param name="item">The legend item.</param>
        /// <returns>The visible height in pixels.</returns>
        private int GetVisibleHeight(ILegendItem item)
        {
            if (!item.LegendItemVisible)
            {
                return 0;
            }

            int height = GetLegendRowHeight(item);
            if (item.IsExpanded)
            {
                foreach (ILegendItem child in GetLegendChildren(item))
                {
                    height += GetVisibleHeight(child);
                }
            }

            return height;
        }

        /// <summary>
        /// Calculates the top position of a parent item from the position of one of its children.
        /// </summary>
        /// <param name="parent">The parent legend item.</param>
        /// <param name="child">The child legend item.</param>
        /// <param name="childTop">The top position of the child in document coordinates.</param>
        /// <returns>The top position of the parent in document coordinates.</returns>
        private int GetParentTop(ILegendItem parent, ILegendItem child, int childTop)
        {
            // The parent may be above the visible part of the legend and have no LegendBox.
            // Calculate its position from the actual visible rows instead.
            int top = childTop - GetLegendRowHeight(parent);
            foreach (ILegendItem sibling in GetLegendChildren(parent))
            {
                if (ReferenceEquals(sibling, child))
                {
                    break;
                }

                top -= GetVisibleHeight(sibling);
            }

            return top;
        }

        /// <summary>
        /// Moves a layer to a valid insertion position while suspending the affected map frame events.
        /// </summary>
        /// <param name="layer">The layer to move.</param>
        /// <param name="target">The target group.</param>
        /// <param name="index">The insertion index before removing the layer.</param>
        /// <returns>True if the layer was moved; otherwise, false.</returns>
        private bool MoveLayer(ILayer layer, IGroup target, int index)
        {
            // Revalidate the stored target in case the layer collection changed during the drag.
            if (!IsValidDropTarget(layer, target, index))
            {
                return false;
            }

            IGroup source = (IGroup)layer.GetParentItem();
            int oldIndex = source.IndexOf(layer);
            bool sameGroup = ReferenceEquals(source, target);
            if (sameGroup && index > oldIndex)
            {
                index--;
            }

            // only move the layer if the user doesn't move it to the same position as before
            if (sameGroup && oldIndex == index)
            {
                return false;
            }

            IFrame sourceFrame = source.ParentMapFrame();
            IFrame targetFrame = target.ParentMapFrame();
            bool sameFrame = ReferenceEquals(sourceFrame, targetFrame);

            sourceFrame.SuspendEvents();
            try
            {
                if (!sameFrame)
                {
                    targetFrame.SuspendEvents();
                }

                try
                {
                    // Moving inside a map group does not require removing and re-adding the layer.
                    if (sameGroup && source is IMapGroup mapGroup && layer is IMapLayer mapLayer)
                    {
                        mapGroup.Layers.Move(mapLayer, index);
                    }
                    else
                    {
                        layer.LockDispose();
                        try
                        {
                            // when changing groups, remove the layer from the original group
                            if (!source.Remove(layer))
                            {
                                return false;
                            }

                            target.Insert(index, layer);

                            // when the target is a group, assign the parent item.
                            layer.SetParentItem(target);
                        }
                        catch
                        {
                            if (target.IndexOf(layer) < 0 && source.IndexOf(layer) < 0)
                            {
                                source.Insert(oldIndex, layer);
                                layer.SetParentItem(source);
                            }

                            throw;
                        }
                        finally
                        {
                            layer.UnlockDispose();
                        }
                    }
                }
                finally
                {
                    if (!sameFrame)
                    {
                        targetFrame.ResumeEvents();
                    }
                }
            }
            finally
            {
                sourceFrame.ResumeEvents();
            }

            return true;
        }

        private void DoItemMouseMove(ItemMouseEventArgs e)
        {
            OnItemMouseMove(e);
        }

        private void DoItemMouseUp(ItemMouseEventArgs e)
        {
            Point loc = new(e.X + ControlRectangle.X, e.Location.Y + ControlRectangle.Top);
            if (e.Button == MouseButtons.Left)
            {
                if (e.ItemBox.Item.LegendSymbolMode == SymbolMode.Checkbox && e.ItemBox.CheckBox.Contains(loc))
                {
                    if (e.ItemBox.Item is IRenderableLegendItem rendItem)
                    {
                        // force a re-draw in the case where we are talking about layers.
                        rendItem.IsVisible = !rendItem.IsVisible;
                    }
                    else
                    {
                        e.ItemBox.Item.Checked = !e.ItemBox.Item.Checked;
                    }

                    CheckBoxMouseUp?.Invoke(this, e);
                    RefreshNodes();
                }

                // left click on a text box makes the textbox editable, if it was clicked before
                if (e.ItemBox.Textbox.Contains(loc))
                {
                    if (e.ItemBox.Item == _previousMouseDown?.Item)
                    {
                        if (!e.ItemBox.Item.LegendTextReadOnly && !RootNodes.Contains(e.ItemBox.Item))
                        {
                            // Edit via text box
                            _editBox.Left = e.ItemBox.Textbox.Left;
                            _editBox.Width = e.ItemBox.Textbox.Width + 10;
                            _editBox.Top = e.ItemBox.Bounds.Top;
                            _editBox.Height = e.ItemBox.Bounds.Height;
                            _editBox.SelectedText = e.ItemBox.Item.LegendText;
                            _editBox.Font = Font;
                            _editBox.Visible = true;
                        }
                    }
                    else if (ModifierKeys == Keys.Control)
                    {
                        RefreshNodes();
                    }
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                // right click shows the context menu
                if (e.ItemBox.Item.ContextMenuItems == null) return;

                _contextMenu.Items.Clear();
                foreach (SymbologyMenuItem mi in e.ItemBox.Item.ContextMenuItems)
                {
                    AddMenuItem(_contextMenu.Items, mi);
                }

                _contextMenu.Show(this, e.Location);
            }
        }

        /// <summary>
        /// If the LegendBox contains a checkbox item draw the checkbox for an item.
        /// </summary>
        /// <param name="g">Graphics object used for drawing.</param>
        /// <param name="topLeft">TopLeft position where the symbol should be drawn.</param>
        /// <param name="itemBox">LegendBox of the item, the checkbox should be added to.</param>
        private void DrawCheckBoxes(Graphics g, ref PointF topLeft, LegendBox itemBox)
        {
            ILegendItem item = itemBox.Item;
            if (item?.LegendSymbolMode != SymbolMode.Checkbox) return;

            if (item.Checked)
            {
                int top = (int)topLeft.Y + ((ItemHeight - _icoChecked.Height) / 2);
                int left = (int)topLeft.X + 6;
                g.DrawIcon(_icoChecked, left, top);
                Rectangle box = new(left, top, _icoChecked.Width, _icoChecked.Height);
                itemBox.CheckBox = box;
            }
            else
            {
                int top = (int)topLeft.Y + ((ItemHeight - _icoUnchecked.Height) / 2);
                int left = (int)topLeft.X + 6;
                g.DrawIcon(_icoUnchecked, left, top);
                Rectangle box = new(left, top, _icoChecked.Width, _icoChecked.Height);
                itemBox.CheckBox = box;
            }

            topLeft.X += 22;
        }

        /// <summary>
        /// If the LegendBox doesn't contain a symbol draw the plus or minus visible for controlling expansion.
        /// </summary>
        /// <param name="g">Graphics object used for drawing.</param>
        /// <param name="topLeft">TopLeft position where the symbol should be drawn.</param>
        /// <param name="itemBox">LegendBox of the item, the +/- should be added to.</param>
        private void DrawPlusMinus(Graphics g, ref PointF topLeft, LegendBox itemBox)
        {
            ILegendItem item = itemBox.Item;
            if (item == null) return;
            if (item.LegendSymbolMode == SymbolMode.Symbol) return; // don't allow symbols to expand
            Point tl = new((int)topLeft.X, (int)topLeft.Y);
            tl.Y += (ItemHeight - 8) / 2;
            tl.X += 3;
            Rectangle box = new(tl.X, tl.Y, 8, 8);
            itemBox.ExpandBox = box;
            Point center = new(tl.X + 4, (int)topLeft.Y + (ItemHeight / 2));
            g.FillRectangle(Brushes.White, box);
            g.DrawRectangle(Pens.Gray, box);
            if (item.IsExpanded)
            {
                g.DrawRectangle(Pens.Gray, box);
            }
            else if (item.LegendItems != null && item.LegendItems.Any())
            {
                g.DrawLine(Pens.Black, center.X, center.Y - 2, center.X, center.Y + 2);
            }

            g.DrawLine(Pens.Black, center.X - 2, center.Y, center.X + 2, center.Y);
            topLeft.X += 13;
        }

        /// <summary>
        /// Draw the symbol for a particular item.
        /// </summary>
        /// <param name="g">Graphics object used for drawing.</param>
        /// <param name="topLeft">TopLeft position where the symbol should be drawn.</param>
        /// <param name="itemBox">LegendBox of the item, the symbol should be added to.</param>
        private void DrawSymbol(Graphics g, ref PointF topLeft, LegendBox itemBox)
        {
            ILegendItem item = itemBox.Item;

            // Align symbols so that their right side is about 20 pixels left
            // of the top-left X, but allow up to 128x128 sized symbols
            Size s = item.GetLegendSymbolSize();
            int h = s.Height;
            if (h < 1) h = 1;
            if (h > 128) h = 128;
            int w = s.Width;
            if (w < 1) w = 1;
            if (w > 128) w = 128;

            int tH = ItemHeight;
            int x = (int)topLeft.X + tH - w;
            int y = (int)topLeft.Y;
            if (tH > h) y += (tH - h) / 2;
            Rectangle box = new(x, y, w, h);
            itemBox.SymbolBox = box;
            item.LegendSymbolPainted(g, box);
            topLeft.X += tH + 6;
        }

        private void EditBoxLostFocus(object sender, EventArgs e)
        {
            HideEditBox(true);
        }

        /// <summary>
        /// Hides the edit box if it is visible.
        /// </summary>
        /// <param name="refreshNodes">Indicates whether RefreshNodes should be cold. This should be false, if the method is used inside RefreshNodes.</param>
        private void HideEditBox(bool refreshNodes)
        {
            if (_editBox.Visible && !_ignoreHide)
            {
                _ignoreHide = true;
                _previousMouseDown.Item.LegendText = _editBox.Text;
                _previousMouseDown = null;
                _editBox.Visible = false;
                _editBox.Text = string.Empty;
                _ignoreHide = false;
                if (refreshNodes) RefreshNodes();
            }
        }

        // a good selectionHighlight color: 215, 238, 252
        private Brush HighlightBrush(Rectangle box)
        {
            float med = _selectionHighlight.GetBrightness();
            float bright = med + 0.05f;
            if (bright > 1f) bright = 1f;
            float dark = med - 0.05f;
            if (dark < 0f) dark = 0f;
            Color brtCol = SymbologyGlobal.ColorFromHsl(_selectionHighlight.GetHue(), _selectionHighlight.GetSaturation(), bright);
            Color drkCol = SymbologyGlobal.ColorFromHsl(_selectionHighlight.GetHue(), _selectionHighlight.GetSaturation(), dark);
            return new LinearGradientBrush(box, brtCol, drkCol, LinearGradientMode.Vertical);
        }

        private void LayersLayerSelected(object sender, LayerSelectedEventArgs e)
        {
            if (e.IsSelected)
            {
                _selection.Add(e.Layer);
            }
            else
            {
                _selection.Remove(e.Layer);
            }
        }

        /// <summary>
        ///  This isn't the best way to catch this. Only items in view should trigger a refresh.
        /// </summary>
        /// <param name="sender">Sender that raised the event.</param>
        /// <param name="e">The event args.</param>
        private void MapFrameItemChanged(object sender, EventArgs e)
        {
            ResetLegend();
        }

        private void MapFrameOnLayerRemoved(object sender, LayerEventArgs e)
        {
            _selection.Remove(e.Layer);
        }

        private void ResetLegend()
        {
            SizePage();
            ResetScroll();
            RefreshNodes();
        }

        private Size SizeItem(int offset, ILegendItem item, Graphics g)
        {
            if (item == null) return new Size(0, 0);
            int width = offset + 30 + (int)g.MeasureString(item.LegendText, Font).Width;
            int height = ItemHeight;
            if (item.LegendSymbolMode == SymbolMode.Symbol)
            {
                Size s = item.GetLegendSymbolSize();
                if (s.Height > ItemHeight) height = s.Height;
            }

            if (item.IsExpanded)
            {
                if (item.LegendItems != null)
                {
                    foreach (ILegendItem child in item.LegendItems)
                    {
                        Size cs = SizeItem(offset + Indentation, child, g);
                        height += cs.Height;
                        if (cs.Width > width) width = cs.Width;
                    }
                }
            }

            return new Size(width, height);
        }

        /// <summary>
        /// Checks all the legend items and calculates a "page" large enough to contain everything currently visible.
        /// </summary>
        private void SizePage()
        {
            int w = Width;
            int totalHeight = 0;
            using (var g = CreateGraphics())
            {
                foreach (var li in RootNodes)
                {
                    var itemSize = SizeItem(0, li, g);
                    totalHeight += itemSize.Height;
                    if (itemSize.Width > w) w = itemSize.Width;
                }
            }

            int h = totalHeight;
            DocumentRectangle = new Rectangle(0, 0, w, h);
        }

        private void TabColorDialogChangesApplied(object sender, EventArgs e)
        {
            _editCategory.LowColor = _tabColorDialog.StartColor;
            _editCategory.HighColor = _tabColorDialog.EndColor;
            ILegendItem test = _editCategory.GetParentItem();
            IRasterLayer rl = test as IRasterLayer;
            rl?.WriteBitmap();
        }

        private void UpdateActions(ILegendItem mapLayer)
        {
            var manager = SharedEventHandlers;

            if (mapLayer is Layer layer)
            {
                layer.LayerActions = manager?.LayerActions;
            }

            if (mapLayer is ColorCategory cc)
            {
                cc.ColorCategoryActions = manager?.ColorCategoryActions;
            }

            if (mapLayer is FeatureLayer fl)
            {
                fl.FeatureLayerActions = manager?.FeatureLayerActions;
            }

            if (mapLayer is ImageLayer il)
            {
                il.ImageLayerActions = manager?.ImageLayerActions;
            }

            if (mapLayer is RasterLayer rl)
            {
                rl.RasterLayerActions = manager?.RasterLayerActions;
            }
        }

        #endregion
    }
}