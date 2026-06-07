#region Licence
/**
* Copyright © 2014-2019 OTTools <https://github.com/ottools/ItemEditor/>
*
* This program is free software; you can redistribute it and/or modify
* it under the terms of the GNU General Public License as published by
* the Free Software Foundation; either version 2 of the License, or
* (at your option) any later version.
*/
#endregion

using DarkUI.Config;
using DarkUI.Controls;
using OTLib.Server.Items;
using PluginInterface;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ItemEditor.Controls
{
    /// <summary>
    /// Wrapping, virtualized grid view that renders <see cref="ServerItem"/>s as
    /// sprites only. Names are revealed via tooltip on hover and via the main form's
    /// right-hand panel on click. Designed to be a sibling of <see cref="ServerItemListBox"/>:
    /// public surface intentionally mirrors the parts used by <c>MainForm</c> /
    /// <c>ItemBrowserPanel</c> so the two views are interchangeable.
    /// </summary>
    public class ServerItemGridBox : DarkScrollView
    {
        public delegate void SelectedIndexChangedHandler(object sender);

        private const int DefaultCellSize = 36;
        private const int SpritePadding = 2;

        private readonly ToolTip toolTip;
        private int cellSize = DefaultCellSize;
        private int hoverIndex = -1;
        private int anchorIndex = -1;

        public ServerItemGridBox()
        {
            DoubleBuffered = true;
            HorizontalScrollBarHidden = true;
            BackColor = Colors.DarkBackground;

            Items = new ObservableCollection<ServerItem>();
            Items.CollectionChanged += ItemsCollectionChanged_Handler;
            SelectedIndices = new List<int>();

            toolTip = new ToolTip
            {
                AutoPopDelay = 10000,
                InitialDelay = 250,
                ReshowDelay = 100,
                ShowAlways = true
            };

            MultiSelect = true;
        }

        public event SelectedIndexChangedHandler SelectedIndexChanged;

        public IPlugin Plugin { get; set; }

        public ObservableCollection<ServerItem> Items { get; }

        public List<int> SelectedIndices { get; }

        public int Count => Items.Count;

        public bool MultiSelect { get; set; }

        public int CellSize
        {
            get => cellSize;
            set
            {
                int next = Math.Max(16, value);
                if (next == cellSize) return;
                cellSize = next;
                RebuildLayout();
            }
        }

        public int SelectedIndex
        {
            get => SelectedIndices.Count == 1 ? SelectedIndices[0] : -1;
            set
            {
                if (Items.Count == 0) return;
                if (value < 0 || value >= Items.Count) return;
                if (SelectedIndices.Count == 1 && SelectedIndices[0] == value) return;
                SelectItem(value);
                EnsureVisible();
            }
        }

        public ServerItem SelectedItem
        {
            get
            {
                int index = SelectedIndex;
                return index != -1 ? Items[index] : null;
            }
            set
            {
                if (value == null) return;
                int index = Items.IndexOf(value);
                if (index != -1) SelectedIndex = index;
            }
        }

        public List<ServerItem> SelectedItems
        {
            get
            {
                var list = new List<ServerItem>(SelectedIndices.Count);
                foreach (int idx in SelectedIndices)
                {
                    if (idx >= 0 && idx < Items.Count)
                        list.Add(Items[idx]);
                }
                return list;
            }
        }

        /// <summary>
        /// Bulk-add helper mirroring <see cref="ServerItemListBox.Add(List{ServerItem})"/>.
        /// </summary>
        public void Add(List<ServerItem> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            foreach (var i in items) Items.Add(i);
            RebuildLayout();
        }

        public void Clear()
        {
            Items.Clear();
            SelectedIndices.Clear();
            anchorIndex = -1;
            hoverIndex = -1;
            RebuildLayout();
        }

        public void SelectItem(int index)
        {
            if (index < 0 || index >= Items.Count) return;
            SelectedIndices.Clear();
            SelectedIndices.Add(index);
            anchorIndex = index;
            SelectedIndexChanged?.Invoke(this);
            Invalidate();
        }

        public void EnsureVisible()
        {
            if (SelectedIndices.Count != 1) return;
            int idx = SelectedIndices[0];
            int columns = ComputeColumnCount();
            if (columns <= 0) return;

            int row = idx / columns;
            int top = row * cellSize;
            int bottom = top + cellSize;

            if (top < Viewport.Top) VScrollTo(top);
            else if (bottom > Viewport.Bottom) VScrollTo(bottom - Viewport.Height);
        }

        private int ComputeColumnCount()
        {
            int width = Math.Max(Viewport.Width, cellSize);
            int cols = width / cellSize;
            return Math.Max(1, cols);
        }

        private void RebuildLayout()
        {
            int columns = ComputeColumnCount();
            int rows = (Items.Count + columns - 1) / columns;
            int width = Viewport.Width; // hide horizontal scrollbar; rely on vertical
            int height = Math.Max(rows * cellSize, 0);

            if (ContentSize.Width != width || ContentSize.Height != height)
            {
                ContentSize = new Size(width, height);
            }

            Invalidate();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            RebuildLayout();
        }

        protected override void PaintContent(Graphics graphics)
        {
            if (Items.Count == 0) return;

            int columns = ComputeColumnCount();
            int topRow = Math.Max(0, (Viewport.Top / cellSize) - 1);
            int bottomRow = ((Viewport.Top + Viewport.Height) / cellSize) + 1;
            int firstIndex = topRow * columns;
            int lastIndex = Math.Min(Items.Count - 1, (bottomRow + 1) * columns - 1);

            var cellRect = new Rectangle(0, 0, cellSize, cellSize);
            var spriteRect = new Rectangle(0, 0, cellSize - SpritePadding * 2, cellSize - SpritePadding * 2);
            var sourceRect = new Rectangle();

            for (int i = firstIndex; i <= lastIndex; i++)
            {
                int col = i % columns;
                int row = i / columns;
                cellRect.X = col * cellSize;
                cellRect.Y = row * cellSize;

                bool selected = SelectedIndices.Contains(i);
                bool hovered = i == hoverIndex;

                if (selected)
                {
                    graphics.FillRectangle(Colors.ListSelectionBrush, cellRect);
                }
                else if (hovered)
                {
                    using (var b = new SolidBrush(Colors.LighterBackground))
                    {
                        graphics.FillRectangle(b, cellRect);
                    }
                }
                else
                {
                    graphics.FillRectangle(Colors.ListBackgroudBrush, cellRect);
                }

                spriteRect.X = cellRect.X + SpritePadding;
                spriteRect.Y = cellRect.Y + SpritePadding;

                ServerItem item = Items[i];

                ClientItem clientItem = Plugin != null ? Plugin.GetClientItem(item.ClientId) : null;
                if (clientItem != null)
                {
                    Bitmap bmp = clientItem.GetBitmap();
                    if (bmp != null)
                    {
                        sourceRect.Width = bmp.Width;
                        sourceRect.Height = bmp.Height;
                        graphics.DrawImage(bmp, spriteRect, sourceRect, GraphicsUnit.Pixel);
                    }
                }

                graphics.DrawRectangle(Colors.BorderColorPen, cellRect);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int newIndex = IndexFromPoint(e.Location);
            if (newIndex != hoverIndex)
            {
                hoverIndex = newIndex;
                Invalidate();
                UpdateTooltip(e.Location);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverIndex != -1)
            {
                hoverIndex = -1;
                Invalidate();
                toolTip.Hide(this);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;

            int index = IndexFromPoint(e.Location);
            if (index == -1) return;

            if (MultiSelect && Control.ModifierKeys == Keys.Shift && anchorIndex >= 0)
            {
                SelectRange(anchorIndex, index);
            }
            else if (MultiSelect && Control.ModifierKeys == Keys.Control)
            {
                ToggleItem(index);
            }
            else
            {
                SelectItem(index);
            }
        }

        private void ToggleItem(int index)
        {
            if (index < 0 || index >= Items.Count) return;
            if (SelectedIndices.Contains(index))
            {
                SelectedIndices.Remove(index);
            }
            else
            {
                SelectedIndices.Add(index);
                anchorIndex = index;
            }
            SelectedIndexChanged?.Invoke(this);
            Invalidate();
        }

        private void SelectRange(int start, int end)
        {
            int lo = Math.Min(start, end);
            int hi = Math.Max(start, end);
            SelectedIndices.Clear();
            for (int i = lo; i <= hi; i++) SelectedIndices.Add(i);
            SelectedIndexChanged?.Invoke(this);
            Invalidate();
        }

        public int IndexFromPoint(Point point)
        {
            if (Items.Count == 0) return -1;

            int columns = ComputeColumnCount();
            int x = point.X + Viewport.Left;
            int y = point.Y + Viewport.Top;
            if (x < 0 || y < 0) return -1;

            int col = x / cellSize;
            int row = y / cellSize;
            if (col >= columns) return -1;

            int index = row * columns + col;
            return index >= Items.Count ? -1 : index;
        }

        private void UpdateTooltip(Point location)
        {
            if (hoverIndex < 0 || hoverIndex >= Items.Count)
            {
                toolTip.Hide(this);
                return;
            }

            ServerItem item = Items[hoverIndex];
            string name = !string.IsNullOrEmpty(item.NameXml)
                ? item.NameXml
                : !string.IsNullOrEmpty(item.Name) ? item.Name : "(unnamed)";

            string tip = $"SID {item.ID} / CID {item.ClientId}\n{name}";
            // Manually positioning the tooltip prevents flicker when moving across cells.
            toolTip.Show(tip, this, location.X + 16, location.Y + 16, 5000);
        }

        private void ItemsCollectionChanged_Handler(object sender, NotifyCollectionChangedEventArgs args)
        {
            if (Items.Count == 0 && SelectedIndices.Count > 0)
            {
                SelectedIndices.Clear();
                SelectedIndexChanged?.Invoke(this);
            }
            RebuildLayout();
        }
    }
}
