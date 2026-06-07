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

using DarkUI.Controls;
using ItemEditor.Helpers;
using OTLib.Server.Items;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ItemEditor.Controls
{
    /// <summary>
    /// Slim controller widget that sits above the item list.
    /// Owns:
    ///   • a search box (top row, fills the width)
    ///   • a category dropdown (second row)
    ///   • a List / Grid view toggle (right side of the top row)
    ///
    /// Does <b>not</b> host the actual item views – it simply exposes filter state
    /// (<see cref="SearchQuery"/>, <see cref="CurrentCategoryId"/>, <see cref="ViewMode"/>)
    /// and raises <see cref="FilterChanged"/> / <see cref="ViewModeChanged"/> so the
    /// form can drive its own list / grid controls. This keeps existing event wiring on
    /// <c>ServerItemListBox</c> untouched (no re-parenting, no surprise selection events).
    ///
    /// Categories are rebuilt by calling <see cref="PopulateCategories(IEnumerable{ServerItem})"/>
    /// whenever the underlying dataset changes (open, reload, etc.).
    /// </summary>
    public class ItemBrowserPanel : UserControl
    {
        public enum ItemViewMode
        {
            List,
            Grid
        }

        public event EventHandler FilterChanged;
        public event EventHandler ViewModeChanged;

        private readonly ItemCategorizer categorizer = new ItemCategorizer();

        private readonly DarkTextBox searchBox;
        private readonly DarkComboBox categoryCombo;
        private readonly DarkButton listViewButton;
        private readonly DarkButton gridViewButton;
        private readonly Timer searchDebounceTimer;

        // Win32 cue-banner support: native placeholder text that lives INSIDE the textbox
        // instead of as an overlay control. Using the OS placeholder means clicks always
        // land on the textbox and the caret is positioned at the click location -- no
        // dead zone in the middle of the field.
        private const int EM_SETCUEBANNER = 0x1501;
        private const string SearchPlaceholder = "Search…  (try: weapontype:sword, sid:123)";

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private ItemViewMode viewMode = ItemViewMode.List;
        private string currentCategoryId = ItemCategorizer.AllItemsId;
        private bool suppressEvents;

        public ItemBrowserPanel()
        {
            const int rowHeight = 22;
            const int rowSpacing = 4;
            const int rowsTotal = 2;

            BackColor = DarkUI.Config.Colors.GreyBackground;
            ForeColor = DarkUI.Config.Colors.LightText;
            Padding = new Padding(0);

            Height = rowsTotal * rowHeight + (rowsTotal + 1) * rowSpacing;

            searchBox = new DarkTextBox { Height = rowHeight };
            searchBox.TextChanged += SearchBox_TextChanged;
            searchBox.KeyDown += SearchBox_KeyDown;
            searchBox.HandleCreated += (s, e) => ApplyPlaceholder();

            listViewButton = new DarkButton
            {
                Text = "List",
                Width = 46,
                Height = rowHeight,
                Padding = new Padding(0)
            };
            listViewButton.Click += (s, e) => ViewMode = ItemViewMode.List;

            gridViewButton = new DarkButton
            {
                Text = "Grid",
                Width = 46,
                Height = rowHeight,
                Padding = new Padding(0)
            };
            gridViewButton.Click += (s, e) => ViewMode = ItemViewMode.Grid;

            categoryCombo = new DarkComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Height = rowHeight,
                DrawMode = DrawMode.OwnerDrawFixed
            };
            categoryCombo.SelectedIndexChanged += CategoryCombo_SelectedIndexChanged;
            categoryCombo.DrawItem += CategoryCombo_DrawItem;

            Controls.Add(searchBox);
            Controls.Add(listViewButton);
            Controls.Add(gridViewButton);
            Controls.Add(categoryCombo);

            Resize += (s, e) => LayoutRows();
            LayoutRows();

            searchDebounceTimer = new Timer { Interval = 180 };
            searchDebounceTimer.Tick += (s, e) =>
            {
                searchDebounceTimer.Stop();
                RaiseFilterChanged();
            };

            UpdateViewModeButtons();

            // Seed the dropdown with a sane "ALL (0)" entry so the control is usable
            // even before the first dataset is provided. Real categories arrive later
            // via PopulateCategories().
            PopulateCategories(null);
        }

        private void ApplyPlaceholder()
        {
            // wParam=1 keeps the cue visible even while the textbox has focus.
            // Pure cosmetic; falls back silently if SendMessage fails (non-Windows host).
            if (!searchBox.IsHandleCreated) return;
            try
            {
                SendMessage(searchBox.Handle, EM_SETCUEBANNER, (IntPtr)1, SearchPlaceholder);
            }
            catch { /* placeholder is decorative; never let it break the panel */ }
        }

        #region Public surface

        [Browsable(false)]
        public ItemCategorizer Categorizer => categorizer;

        [Browsable(false)]
        public string SearchQuery => searchBox.Text ?? string.Empty;

        [Browsable(false)]
        public string CurrentCategoryId => currentCategoryId;

        [Browsable(false)]
        public ItemViewMode ViewMode
        {
            get => viewMode;
            set
            {
                if (viewMode == value) return;
                viewMode = value;
                UpdateViewModeButtons();
                if (!suppressEvents) ViewModeChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Rebuild the category dropdown from the supplied dataset. Preserves the
        /// currently-selected category id when possible (falls back to ALL).
        /// Does NOT raise <see cref="FilterChanged"/> on its own – the caller decides
        /// whether a rebuild is also a filter change.
        /// </summary>
        public void PopulateCategories(IEnumerable<ServerItem> items)
        {
            var categories = categorizer.Build(items);

            suppressEvents = true;
            try
            {
                categoryCombo.Items.Clear();
                foreach (var cat in categories)
                {
                    categoryCombo.Items.Add(cat);
                }

                if (!SelectCategoryById(currentCategoryId) && categoryCombo.Items.Count > 0)
                {
                    categoryCombo.SelectedIndex = 0;
                    if (categoryCombo.SelectedItem is ItemCategorizer.Category cat)
                    {
                        currentCategoryId = cat.Id;
                    }
                }
            }
            finally
            {
                suppressEvents = false;
            }
        }

        /// <summary>
        /// Reset search + category back to ALL. Fires <see cref="FilterChanged"/> once.
        /// </summary>
        public void ResetFilters()
        {
            suppressEvents = true;
            try
            {
                searchBox.Text = string.Empty;
                currentCategoryId = ItemCategorizer.AllItemsId;
                SelectCategoryById(currentCategoryId);
            }
            finally
            {
                suppressEvents = false;
            }

            RaiseFilterChanged();
        }

        /// <summary>
        /// Convenience predicate: does this item pass both the category filter AND
        /// the search query? Equivalent to chaining the two categorizer calls.
        /// </summary>
        public bool Matches(ServerItem item)
        {
            return categorizer.Matches(item, currentCategoryId)
                && categorizer.MatchesSearch(item, SearchQuery);
        }

        #endregion

        #region Internal layout

        private void LayoutRows()
        {
            const int rowHeight = 22;
            const int rowSpacing = 4;

            int width = ClientSize.Width;
            int row1Y = rowSpacing;
            int row2Y = row1Y + rowHeight + rowSpacing;

            // Row 1: search box (fills) + grid/list buttons (right).
            int gridLeft = width - gridViewButton.Width - rowSpacing;
            int listLeft = gridLeft - listViewButton.Width - rowSpacing;

            listViewButton.SetBounds(listLeft, row1Y, listViewButton.Width, rowHeight);
            gridViewButton.SetBounds(gridLeft, row1Y, gridViewButton.Width, rowHeight);

            int searchLeft = rowSpacing;
            int searchWidth = Math.Max(40, listLeft - rowSpacing - searchLeft);

            searchBox.SetBounds(searchLeft, row1Y, searchWidth, rowHeight);

            // Row 2: category combo fills width.
            categoryCombo.SetBounds(rowSpacing, row2Y, Math.Max(40, width - 2 * rowSpacing), rowHeight);

            // The overall control wants to be just tall enough to host both rows.
            int desiredHeight = row2Y + rowHeight + rowSpacing;
            if (Height != desiredHeight)
            {
                Height = desiredHeight;
            }
        }

        private void UpdateViewModeButtons()
        {
            // DarkButton has no native "checked" state – bracket the active label instead
            // to make the current mode obvious without taking a dependency on theming internals.
            listViewButton.Text = viewMode == ItemViewMode.List ? "[List]" : "List";
            gridViewButton.Text = viewMode == ItemViewMode.Grid ? "[Grid]" : "Grid";
        }

        private bool SelectCategoryById(string id)
        {
            for (int i = 0; i < categoryCombo.Items.Count; i++)
            {
                if (categoryCombo.Items[i] is ItemCategorizer.Category cat
                    && !cat.IsHeader
                    && string.Equals(cat.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    categoryCombo.SelectedIndex = i;
                    currentCategoryId = cat.Id;
                    return true;
                }
            }
            return false;
        }

        private void RaiseFilterChanged()
        {
            if (suppressEvents) return;
            FilterChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region Event handlers

        private void SearchBox_TextChanged(object sender, EventArgs e)
        {
            if (suppressEvents) return;

            // Debounce so typing fast on 25k items doesn't re-filter on every keystroke.
            searchDebounceTimer.Stop();
            searchDebounceTimer.Start();
        }

        private void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                searchBox.Text = string.Empty;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                searchDebounceTimer.Stop();
                RaiseFilterChanged();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void CategoryCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (suppressEvents) return;

            if (!(categoryCombo.SelectedItem is ItemCategorizer.Category cat)) return;

            if (cat.IsHeader)
            {
                // Headers are visual separators only – snap back to the previous selection.
                suppressEvents = true;
                try { SelectCategoryById(currentCategoryId); }
                finally { suppressEvents = false; }
                return;
            }

            currentCategoryId = cat.Id;
            RaiseFilterChanged();
        }

        private void CategoryCombo_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= categoryCombo.Items.Count)
            {
                e.DrawBackground();
                return;
            }

            e.DrawBackground();
            var cat = categoryCombo.Items[e.Index] as ItemCategorizer.Category;
            if (cat == null) return;

            Color color = cat.IsHeader
                ? DarkUI.Config.Colors.DisabledText
                : DarkUI.Config.Colors.LightText;

            using (var brush = new SolidBrush(color))
            {
                e.Graphics.DrawString(cat.Label, e.Font, brush, e.Bounds);
            }
        }

        #endregion
    }
}
