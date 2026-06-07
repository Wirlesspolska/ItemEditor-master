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
using DarkUI.Config;
using DarkUI.Forms;
using ImageSimilarity;
using ItemEditor.Controls;
using ItemEditor.Diagnostics;
using ItemEditor.Dialogs;
using ItemEditor.Helpers;
using ItemEditor.Host;
using OTLib.Collections;
using OTLib.OTB;
using OTLib.Server.Items;
using PluginInterface;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
#endregion

namespace ItemEditor
{
    public partial class MainForm : DarkForm
    {
        #region Private Properties

        public static string ApplicationName { get; private set; }
        public static string ApplicationVersion { get; private set; }

        private bool showOnlyMismatchedItems = false;
        private bool showOnlyDeprecatedItems = false;
        private TextBoxTraceListener textBoxListener;
        private FindItemForm findItemForm;

        /// <summary>
        /// True while <see cref="RefreshBrowserView"/> is mutating the inner list/grid.
        /// Selection-change handlers consult this flag to avoid spuriously resetting
        /// the right-hand editor while the underlying views are being repopulated.
        /// </summary>
        private bool refreshingBrowserView;

        // ---------------------------------------------------------------------
        // Browser splitter state
        //
        // The vertical splitter between the browser column (list/grid/panel) and
        // the right-hand editor panes is driven manually rather than via a docked
        // System.Windows.Forms.Splitter, because the existing layout uses absolute
        // positions + anchoring rather than docking. We capture the initial widths
        // at load time (so we honor whatever the designer authored) and then keep
        // every dependent control coherent inside ApplyBrowserColumnWidth.
        //
        // Invariants enforced by ApplyBrowserColumnWidth:
        //   * itemBrowserPanel.Width == serverItemListBox.Width == serverItemGridBox.Width
        //   * browserSplitter.Left == browserColumnLeft + browserColumnWidth + 1
        //   * Right-hand controls shift Left by +delta; controls anchored Right also
        //     shrink Width by delta so their right edge stays put.
        //   * Browser column width is clamped to [MinBrowserColumnWidth, max where
        //     the right-hand panes still fit].
        // ---------------------------------------------------------------------

        /// <summary>
        /// Current width (px) of the browser column controls (list/grid/panel).
        /// Initialized from the designer at <see cref="MainForm_Load"/> time.
        /// </summary>
        private int browserColumnWidth;

        /// <summary>
        /// X coordinate of the browser column controls. Captured at load time so
        /// future layout tweaks in the designer don't require touching this code.
        /// </summary>
        private int browserColumnLeft;

        /// <summary>
        /// Width restored when the user double-clicks the splitter handle.
        /// </summary>
        private int browserDefaultColumnWidth;

        /// <summary>
        /// True while a left-button drag on the splitter handle is in progress.
        /// </summary>
        private bool browserSplitterDragging;

        /// <summary>
        /// Mouse-down X (in splitter-local coordinates) so dragging tracks the
        /// exact pixel the user grabbed rather than snapping to the handle's edge.
        /// </summary>
        private int browserSplitterDragOffset;

        /// <summary>
        /// Lower bound for the browser column width. Below this items become
        /// unreadable / unclickable in either list or grid view.
        /// </summary>
        private const int MinBrowserColumnWidth = 140;

        /// <summary>
        /// Minimum horizontal space we always reserve for the right-hand editor
        /// pane (appearance + options + output text) so the user cannot drag the
        /// splitter so far right that those controls collapse.
        /// </summary>
        private const int MinRightPaneWidth = 280;

        #endregion

        #region Construtor

        public MainForm()
        {
            this.InitializeComponent();
            this.InitializeTooltips();
            this.CurrentOtbFullPath = string.Empty;
        }

        #endregion

        #region Events

        public event EventHandler OnCleaned;

        #endregion

        #region Public Properties

        /// <summary>
        /// The original plugin that was used to open the currently loaded OTB
        /// </summary>
        public Plugin PreviousPlugin { get; private set; }

        /// <summary>
        /// The plugin that is used to compare, sync and display sprite/dat data
        /// </summary>
        public Plugin CurrentPlugin { get; private set; }

        public uint CurrentOtbVersion { get; private set; }

        public string CurrentOtbFullPath { get; private set; }

        public ServerItem CurrentServerItem { get; private set; }

        public bool Loaded { get; private set; }

        public bool IsTemporary { get; private set; }

        public bool Saved { get; private set; }

        public ServerItemList ServerItems { get; private set; }

        public ushort MinServerItemId
        {
            get { return this.ServerItems.MinId; }
        }

        public ushort MaxServerItemId
        {
            get { return this.ServerItems.MaxId; }
        }

        public ushort MinClientItemId
        {
            get { return this.CurrentPlugin != null ? this.CurrentPlugin.Instance.MinItemId : (ushort)100; }
        }

        public ushort MaxClientItemId
        {
            get { return this.CurrentPlugin != null ? this.CurrentPlugin.Instance.MaxItemId : (ushort)100; }
        }

        #endregion

        #region Public Methods

        public void Open(string path = null)
        {
            if (string.IsNullOrEmpty(path))
            {
                FileDialog dialog = new OpenFileDialog();
                dialog.Filter = "OTB files (*.otb)|*.otb";
                dialog.Title = "Open OTB File";

                if (dialog.ShowDialog() != DialogResult.OK || dialog.FileName.Length == 0)
                {
                    return;
                }

                path = dialog.FileName;
                this.IsTemporary = false;
                this.Saved = true;
            }

            if (this.Loaded)
            {
                this.Clear();
            }

            OtbReader reader = new OtbReader();
            if (reader.Read(path))
            {
                this.ServerItems = reader.Items;
                this.CurrentOtbFullPath = path;
                this.CurrentOtbVersion = this.ServerItems.MinorVersion;

                // try find a plugin that can handle this version of otb
                this.CurrentPlugin = Program.plugins.AvailablePlugins.Find(this.CurrentOtbVersion);
                if (this.CurrentPlugin == null)
                {
                    this.ServerItems.Clear();
                    MessageBox.Show(string.Format("Could not find a plugin that could handle client version {0}", this.CurrentOtbVersion));
                    return;
                }

                if (!this.LoadClient(this.CurrentPlugin, this.CurrentOtbVersion))
                {
                    this.Clear(false);
                    return;
                }

                this.fileSaveAsMenuItem.Enabled = true;
                this.fileSaveMenuItem.Enabled = true;
                this.editCreateItemMenuItem.Enabled = true;
                this.editFindItemMenuItem.Enabled = true;
                this.editCreateMissingItemsMenuItem.Enabled = true;
                this.editCreateMissingItemsAllMenuItem.Enabled = true;
                this.editGenerateXmlMenuItem.Enabled = true;
                this.viewShowOnlyMismatchedMenuItem.Enabled = true;
                this.viewShowDecaptedItemsMenuItem.Enabled = true;
                this.viewUpdateItemsListMenuItem.Enabled = true;
                this.viewSortItemsByIdMenuItem.Enabled = true;
                this.toolsUpdateVersionMenuItem.Enabled = true;
                this.toolsReloadItemAttributesMenuItem.Enabled = true;
                this.toolStripSaveButton.Enabled = true;
                this.toolStripSaveAsButton.Enabled = true;
                this.toolStripFindItemButton.Enabled = true;
                this.serverItemListBox.Plugin = this.CurrentPlugin.Instance;
                this.serverItemListBox.Enabled = true;
                this.serverItemGridBox.Plugin = this.CurrentPlugin.Instance;
                this.serverItemGridBox.Enabled = true;
                this.itemBrowserPanel.Enabled = true;
                this.newItemButton.Enabled = true;
                this.duplicateItemButton.Enabled = true;
                this.reloadItemButton.Enabled = true;
                this.findItemButton.Enabled = true;
                this.Loaded = true;
                this.BuildItemsListBox();
            }

            try
            {
                string directory = Path.GetDirectoryName(path);
                if (Directory.Exists(directory))
                {
                    ItemsXmlReader xmlReader = new ItemsXmlReader();
                    if (xmlReader.Read(directory, ServerItems))
                    {
                        // items.xml is read AFTER BuildItemsListBox() above, so at this
                        // point the categorizer has only seen raw OTB items (no XML
                        // metadata). Re-run the category build + filter pass now that
                        // weaponType/slotType/type are populated, otherwise the dropdown
                        // would only ever show "ALL" + the OTB type fallback.
                        Trace.WriteLine("items.xml loaded; rebuilding browser categories.");
                        this.RefreshBrowserAfterXmlLoad();
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine(ex.StackTrace);
            }
        }

        /// <summary>
        /// Re-runs category build + filter pass after items.xml is read side-by-side with
        /// the OTB. Separated from <see cref="BuildItemsListBox"/> so it can be called
        /// cheaply without re-walking the deprecated/mismatched view filters.
        /// </summary>
        private void RefreshBrowserAfterXmlLoad()
        {
            if (this.itemBrowserPanel == null || this.ServerItems == null) return;

            // Rebuild dropdown from the same candidate pool BuildItemsListBox used
            // (respect "show mismatched / show deprecated" toggles).
            List<ServerItem> baseItems = new List<ServerItem>(this.ServerItems.Count);
            foreach (ServerItem item in this.ServerItems)
            {
                if (this.showOnlyMismatchedItems && this.CompareItem(item, true)) continue;
                if ((this.showOnlyDeprecatedItems && item.Type != ServerItemType.Deprecated)
                    || (!this.showOnlyDeprecatedItems && item.Type == ServerItemType.Deprecated)) continue;
                baseItems.Add(item);
            }

            this.itemBrowserPanel.PopulateCategories(baseItems);
            this.RefreshBrowserView();
        }

        public void Save()
        {
            if (this.IsTemporary)
            {
                this.SaveAs();
                return;
            }

            if (!this.Loaded)
            {
                return;
            }

            try
            {
                OtbWriter writer = new OtbWriter(this.ServerItems);
                if (writer.Write(this.CurrentOtbFullPath))
                {
                    this.Saved = true;
                    Trace.WriteLine("Saved.");
                }
            }
            catch (UnauthorizedAccessException exception)
            {
                MessageBox.Show(exception.Message);
            }
        }

        public void SaveAs()
        {
            if (!this.Loaded)
            {
                return;
            }

            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "OTB files (*.otb)|*.otb";
            dialog.Title = "Save OTB File";

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                if (dialog.FileName.Length == 0)
                {
                    return;
                }

                try
                {
                    OtbWriter writer = new OtbWriter(this.ServerItems);
                    if (writer.Write(dialog.FileName))
                    {
                        this.CurrentOtbFullPath = dialog.FileName;
                        this.IsTemporary = false;
                        this.Saved = true;
                        Trace.WriteLine("Saved.");
                    }
                }
                catch (UnauthorizedAccessException exception)
                {
                    MessageBox.Show(exception.Message);
                }
            }
        }

        public bool SelectItem(ushort sid)
        {
            if (!this.Loaded)
            {
                return false;
            }

            if (sid >= this.ServerItems.MinId && sid <= this.ServerItems.MaxId)
            {
                ServerItem item = this.ServerItems.Items.Find(i => i.ID == sid);
                if (item != null)
                {
                    return this.SelectItem(item);
                }
            }

            return false;
        }

        public bool SelectItem(ServerItem item)
        {
            if (!this.Loaded)
            {
                return false;
            }

            if (this.CurrentServerItem == item)
            {
                return true;
            }

            int index;
            if (item == null || (index = this.serverItemListBox.Items.IndexOf(item)) == -1)
            {
                this.ResetControls();
                return false;
            }

            this.EditItem(item);
            this.editDuplicateItemMenuItem.Enabled = true;
            this.editReloadItemMenuItem.Enabled = true;
            this.optionsGroupBox.Enabled = true;
            this.appearanceGroupBox.Enabled = true;
            this.serverItemListBox.SelectedIndex = index;

            // Keep the grid view's selection in lockstep so toggling views never loses
            // the currently-active item. SelectedIndex setter is idempotent when the
            // index already matches, so this also prevents reentrancy when the grid
            // itself was the click source.
            if (index >= 0 && index < this.serverItemGridBox.Items.Count)
            {
                this.serverItemGridBox.SelectedIndex = index;
            }
            return true;
        }

        public ServerItem AddNewItem()
        {
            if (!this.Loaded)
            {
                return null;
            }

            ServerItem item = this.CreateItem();
            item.ID = (ushort)(this.ServerItems.MaxId + 1);
            this.ServerItems.Add(item);

            // Newly created items have no XML metadata yet, so they belong in "Others".
            // Reset the active filter back to ALL so the user can see what they just
            // created instead of it silently disappearing because the current category
            // would have hidden it.
            this.itemBrowserPanel.ResetFilters();

            this.serverItemListBox.Add(item);
            this.serverItemGridBox.Items.Add(item);

            // Categories may need new buckets when the item gains XML metadata later;
            // rebuilding now keeps counts accurate.
            this.itemBrowserPanel.PopulateCategories(this.serverItemListBox.Items);

            this.SelectItem(item);
            this.itemsCountLabel.Text = this.serverItemListBox.Count + " Items";
            Trace.WriteLine(string.Format("Create item id {0}", item.ID));
            return item;
        }

        public bool DuplicateItem(Item item)
        {
            return this.DuplicateItem(item as ServerItem);
        }

        public bool DuplicateItem(ServerItem item)
        {
            if (!this.Loaded || item == null)
            {
                return false;
            }

            ServerItem copyItem = this.CopyItem(item);
            copyItem.ID = (ushort)(this.ServerItems.MaxId + 1);
            this.ServerItems.Add(copyItem);

            // Reset filters so the duplicate is guaranteed to be visible regardless of
            // the active category (same reasoning as in AddNewItem).
            this.itemBrowserPanel.ResetFilters();

            this.serverItemListBox.Add(copyItem);
            this.serverItemGridBox.Items.Add(copyItem);
            this.itemBrowserPanel.PopulateCategories(this.serverItemListBox.Items);

            this.SelectItem(copyItem);
            this.itemsCountLabel.Text = this.serverItemListBox.Count + " Items";

            Trace.WriteLine(string.Format("Duplicated item id {0} to new item id {1}", item.ID, copyItem.ID));
            return true;
        }

        public void DeleteSelectedItems()
        {
            if (!this.Loaded)
            {
                return;
            }

            List<ServerItem> selectedItems = this.GetActiveSelectedItems();
            if (selectedItems.Count == 0)
            {
                return;
            }

            // Show confirmation dialog
            string message;
            if (selectedItems.Count == 1)
            {
                string itemName = string.IsNullOrEmpty(selectedItems[0].NameXml) ? "unnamed" : selectedItems[0].NameXml;
                message = string.Format("Are you sure you want to delete item ID {0} ({1})?", 
                    selectedItems[0].ID, itemName);
            }
            else
            {
                message = string.Format("Are you sure you want to delete {0} selected items?", 
                    selectedItems.Count);
            }

            DialogResult result = MessageBox.Show(
                message,
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (result != DialogResult.Yes)
            {
                return;
            }

            // Log the deletion
            foreach (ServerItem item in selectedItems)
            {
                Trace.WriteLine(string.Format("Deleting item id {0}", item.ID));
            }

            // Remove from ServerItems collection
            this.ServerItems.RemoveRange(selectedItems);

            // Remove from BOTH UI list views so the grid stays in sync. The grid
            // is just another window onto the same filtered set, so any delete
            // affecting the list must also affect the grid.
            foreach (ServerItem item in selectedItems)
            {
                this.serverItemListBox.Items.Remove(item);
                this.serverItemGridBox.Items.Remove(item);
            }

            // Refresh the categorizer so deleted items no longer inflate counts.
            this.itemBrowserPanel.PopulateCategories(this.serverItemListBox.Items);

            // Clear current selection and reset controls
            this.CurrentServerItem = null;
            this.ResetControls();

            // Update item count
            this.itemsCountLabel.Text = this.serverItemListBox.Count + " Items";

            // Mark as modified
            this.Saved = false;

            Trace.WriteLine(string.Format("Deleted {0} items", selectedItems.Count));
        }

        public void CreateEmptyOTB(string filePath, SupportedClient client, bool isTemporary = true)
        {
            ServerItem item = new ServerItem();
            item.SpriteHash = new byte[16];
            item.ClientId = 100;
            item.ID = 100;

            ServerItemList items = new ServerItemList();
            items.MajorVersion = 3;
            items.MinorVersion = client.OtbVersion;
            items.BuildNumber = 1;
            items.ClientVersion = client.Version;
            items.Add(item);

            if (!File.Exists(filePath))
            {
                using (File.Create(filePath))
                {
                    ////
                }
            }

            OtbWriter writer = new OtbWriter(items);
            if (writer.Write(filePath))
            {
                this.Open(filePath);
                this.IsTemporary = isTemporary;
                this.Saved = !isTemporary;
            }
        }

        public void Clear()
        {
            this.Clear(true);
        }

        public void Clear(bool clearLog)
        {
            this.SelectItem(null);
            this.CurrentServerItem = null;
            this.CurrentPlugin = null;
            this.PreviousPlugin = null;
            this.CurrentOtbVersion = 0;
            this.CurrentOtbFullPath = string.Empty;
            this.ServerItems.Clear();
            this.serverItemListBox.Plugin = null;
            this.serverItemListBox.Enabled = false;
            this.serverItemGridBox.Plugin = null;
            this.serverItemGridBox.Enabled = false;
            this.serverItemGridBox.Clear();
            this.itemBrowserPanel.PopulateCategories(null);
            this.itemBrowserPanel.Enabled = false;
            this.fileSaveMenuItem.Enabled = false;
            this.fileSaveAsMenuItem.Enabled = false;
            this.editCreateItemMenuItem.Enabled = false;
            this.editDuplicateItemMenuItem.Enabled = false;
            this.editReloadItemMenuItem.Enabled = false;
            this.editFindItemMenuItem.Enabled = false;
            this.editCreateMissingItemsMenuItem.Enabled = false;
            this.editCreateMissingItemsAllMenuItem.Enabled = false;
            this.editGenerateXmlMenuItem.Enabled = false;
            this.viewShowOnlyMismatchedMenuItem.Enabled = false;
            this.viewShowDecaptedItemsMenuItem.Enabled = false;
            this.viewUpdateItemsListMenuItem.Enabled = false;
            this.viewSortItemsByIdMenuItem.Enabled = false;
            this.toolsUpdateVersionMenuItem.Enabled = false;
            this.toolsReloadItemAttributesMenuItem.Enabled = false;
            this.toolStripSaveButton.Enabled = false;
            this.toolStripSaveAsButton.Enabled = false;
            this.toolStripFindItemButton.Enabled = false;
            this.newItemButton.Enabled = false;
            this.duplicateItemButton.Enabled = false;
            this.reloadItemButton.Enabled = false;
            this.findItemButton.Enabled = false;
            this.Loaded = false;

            if (clearLog)
            {
                this.textBoxListener.Clear();
            }

            if (this.OnCleaned != null)
            {
                this.OnCleaned.Invoke(this, new EventArgs());
            }
        }

        #endregion

        #region Private Methods

        private void InitializeTooltips()
        {
            this.toolTip.SetToolTip(this.newItemButton, "Create Item");
            this.toolTip.SetToolTip(this.duplicateItemButton, "Duplicate Item");
            this.toolTip.SetToolTip(this.reloadItemButton, "Reaload Item");
            this.toolTip.SetToolTip(this.findItemButton, "Find Item");
        }

        private void BuildItemsListBox()
        {
            this.ClearItemsListBox();
            this.ResetControls();

            this.loadingItemsProgressBar.Visible = true;
            this.loadingItemsProgressBar.Minimum = 0;
            this.loadingItemsProgressBar.Maximum = this.ServerItems.Count + 1;

            // Stage 1: apply the long-standing "show mismatched / show deprecated" view
            // filters first. This is the candidate pool the browser panel further refines.
            List<ServerItem> baseItems = new List<ServerItem>();
            ushort index = 0;

            foreach (ServerItem item in this.ServerItems)
            {
                if (this.showOnlyMismatchedItems && this.CompareItem(item, true))
                {
                    continue;
                }

                if ((this.showOnlyDeprecatedItems && item.Type != ServerItemType.Deprecated) || (!this.showOnlyDeprecatedItems && item.Type == ServerItemType.Deprecated))
                {
                    continue;
                }

                baseItems.Add(item);
                index++;
                this.loadingItemsProgressBar.Value = index;
            }

            // Stage 2: feed the browser categorizer so it can build its dropdown from the
            // candidate pool (this includes deprecated/mismatched filtering above).
            this.itemBrowserPanel.PopulateCategories(baseItems);

            // Stage 3: apply the live search + category filter and push the result into
            // BOTH inner views so toggling list/grid is instant.
            List<ServerItem> visible = this.ApplyBrowserFilters(baseItems);

            this.serverItemListBox.Add(visible);
            this.serverItemGridBox.Add(visible);

            this.loadingItemsProgressBar.Visible = false;
            this.itemsCountLabel.Text = this.serverItemListBox.Count + " Items";
        }

        /// <summary>
        /// Re-applies just the live browser filters (search + category) without rebuilding
        /// the deprecated/mismatched candidate pool. Used when the user types in the
        /// search box or picks a new category – no need to walk the entire <see cref="ServerItems"/>
        /// list again.
        /// </summary>
        private void RefreshBrowserView()
        {
            if (!this.Loaded || this.ServerItems == null)
            {
                return;
            }

            // Re-derive the candidate pool (cheap – just enumerate, no allocations beyond
            // the result list). We do this so that toggling the "show deprecated" / "show
            // mismatched" menus stays compatible with the live search/category filter.
            List<ServerItem> baseItems = new List<ServerItem>(this.ServerItems.Count);
            foreach (ServerItem item in this.ServerItems)
            {
                if (this.showOnlyMismatchedItems && this.CompareItem(item, true))
                {
                    continue;
                }

                if ((this.showOnlyDeprecatedItems && item.Type != ServerItemType.Deprecated)
                    || (!this.showOnlyDeprecatedItems && item.Type == ServerItemType.Deprecated))
                {
                    continue;
                }

                baseItems.Add(item);
            }

            List<ServerItem> visible = this.ApplyBrowserFilters(baseItems);

            // Remember the current selection so the right-hand editor doesn't flicker
            // through a blank state whenever the user types another character.
            ServerItem previouslySelected = this.CurrentServerItem;

            // Suppress selection-change side effects while we churn the inner views.
            // ListBase fires SelectedIndexChanged from inside Clear() when it had a
            // selection; without this guard the right-hand editor would reset to its
            // empty state on every keystroke.
            this.refreshingBrowserView = true;
            try
            {
                this.serverItemListBox.Clear();
                this.serverItemGridBox.Clear();
                this.serverItemListBox.Add(visible);
                this.serverItemGridBox.Add(visible);
            }
            finally
            {
                this.refreshingBrowserView = false;
            }

            if (previouslySelected != null && visible.Contains(previouslySelected))
            {
                int idx = this.serverItemListBox.Items.IndexOf(previouslySelected);
                if (idx >= 0)
                {
                    this.serverItemListBox.SelectedIndex = idx;
                    if (idx < this.serverItemGridBox.Items.Count)
                    {
                        this.serverItemGridBox.SelectedIndex = idx;
                    }
                }
            }
            else
            {
                this.CurrentServerItem = null;
                this.ResetControls();
            }

            this.itemsCountLabel.Text = this.serverItemListBox.Count + " Items";
        }

        /// <summary>
        /// Returns the selected <see cref="ServerItem"/>s of whichever browser view is
        /// currently visible. Callers like bulk-edit / export / delete should always go
        /// through this so they pick up multi-selection regardless of view mode.
        /// </summary>
        private List<ServerItem> GetActiveSelectedItems()
        {
            if (this.itemBrowserPanel != null
                && this.itemBrowserPanel.ViewMode == ItemBrowserPanel.ItemViewMode.Grid
                && this.serverItemGridBox != null
                && this.serverItemGridBox.Visible)
            {
                return this.serverItemGridBox.SelectedItems;
            }
            return this.serverItemListBox.SelectedItems;
        }

        private List<ServerItem> ApplyBrowserFilters(IEnumerable<ServerItem> baseItems)
        {
            if (baseItems == null) return new List<ServerItem>();

            string query = this.itemBrowserPanel != null ? this.itemBrowserPanel.SearchQuery : null;
            string categoryId = this.itemBrowserPanel != null ? this.itemBrowserPanel.CurrentCategoryId : ItemCategorizer.AllItemsId;
            ItemCategorizer cat = this.itemBrowserPanel != null ? this.itemBrowserPanel.Categorizer : new ItemCategorizer();

            var result = new List<ServerItem>();
            foreach (ServerItem item in baseItems)
            {
                if (!cat.Matches(item, categoryId)) continue;
                if (!cat.MatchesSearch(item, query)) continue;
                result.Add(item);
            }
            return result;
        }

        private void ClearItemsListBox()
        {
            this.serverItemListBox.Clear();
            this.serverItemGridBox.Clear();
        }

        /// <summary>
        /// Toggle visibility between the legacy list view and the new sprite grid view.
        /// The non-active view still receives data updates so switching back is instant.
        /// </summary>
        private void ApplyBrowserViewMode()
        {
            bool useGrid = this.itemBrowserPanel.ViewMode == ItemBrowserPanel.ItemViewMode.Grid;
            this.serverItemListBox.Visible = !useGrid;
            this.serverItemGridBox.Visible = useGrid;
        }

        private void ItemBrowserPanel_FilterChanged(object sender, EventArgs e)
        {
            this.RefreshBrowserView();
        }

        private void ItemBrowserPanel_ViewModeChanged(object sender, EventArgs e)
        {
            this.ApplyBrowserViewMode();
        }

        private void ServerItemGridBox_SelectedIndexChanged(object sender)
        {
            if (this.refreshingBrowserView) return;

            // The grid is just an alternative view onto the same filtered set; route its
            // selection through the same code path as the list view so the right-hand
            // editor doesn't care which view the user clicked in.
            ServerItem item = this.serverItemGridBox.SelectedItem;
            if (item != null)
            {
                this.SelectItem(item);
            }
        }

        #region Browser splitter

        private void BrowserSplitter_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            this.browserSplitterDragging = true;
            this.browserSplitterDragOffset = e.X;
            this.browserSplitter.Capture = true;
        }

        private void BrowserSplitter_MouseMove(object sender, MouseEventArgs e)
        {
            if (!this.browserSplitterDragging)
            {
                return;
            }

            // Translate the splitter-local hit point into form client coordinates so
            // the new column width is computed against a stable origin (the form),
            // regardless of how often the splitter itself has moved during the drag.
            Point screenPt = this.browserSplitter.PointToScreen(new Point(e.X - this.browserSplitterDragOffset, 0));
            Point formPt = this.PointToClient(screenPt);

            int newWidth = formPt.X - this.browserColumnLeft;
            this.ApplyBrowserColumnWidth(newWidth);
        }

        private void BrowserSplitter_MouseUp(object sender, MouseEventArgs e)
        {
            if (!this.browserSplitterDragging)
            {
                return;
            }

            this.browserSplitterDragging = false;
            this.browserSplitter.Capture = false;
        }

        private void BrowserSplitter_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            // Double-click is a familiar "reset" gesture for splitters; restore the
            // designer-authored column width without disturbing anything else.
            this.ApplyBrowserColumnWidth(this.browserDefaultColumnWidth);
        }

        /// <summary>
        /// When the form itself is narrowed, anchoring shrinks the right-hand
        /// pane on its own — but if the user previously dragged the splitter
        /// far to the right, the right pane could now be below its minimum.
        /// Re-clamp the splitter so that invariant is restored.
        /// </summary>
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            // Skip until MainForm_Load has captured the initial reference width;
            // before that, both fields are zero and clamping would shrink things
            // to MinBrowserColumnWidth unconditionally.
            if (this.browserColumnWidth <= 0)
            {
                return;
            }

            int maxWidth = this.ClientSize.Width - MinRightPaneWidth - this.browserColumnLeft;
            if (maxWidth < MinBrowserColumnWidth)
            {
                maxWidth = MinBrowserColumnWidth;
            }

            if (this.browserColumnWidth > maxWidth)
            {
                this.ApplyBrowserColumnWidth(maxWidth);
            }
        }

        /// <summary>
        /// Single source of truth for the browser column width. Updates the list,
        /// grid, and browser panel widths together and shifts every right-hand
        /// control by the same delta so the overall layout stays consistent.
        /// Controls anchored to the right edge also have their <c>Width</c>
        /// shrunk by the delta so their right edge does not drift.
        /// </summary>
        private void ApplyBrowserColumnWidth(int newWidth)
        {
            // Clamp against a sensible minimum and the room left on the right.
            int maxWidth = this.ClientSize.Width - MinRightPaneWidth - this.browserColumnLeft;
            if (maxWidth < MinBrowserColumnWidth)
            {
                // Window is too narrow to honor both minimums; prefer keeping the
                // right-hand pane usable over shrinking the browser further.
                maxWidth = MinBrowserColumnWidth;
            }

            if (newWidth < MinBrowserColumnWidth) newWidth = MinBrowserColumnWidth;
            if (newWidth > maxWidth) newWidth = maxWidth;

            int delta = newWidth - this.browserColumnWidth;
            if (delta == 0)
            {
                return;
            }

            this.browserColumnWidth = newWidth;

            // Suspend layout so we don't repaint half-shifted intermediate states.
            this.SuspendLayout();
            try
            {
                this.itemBrowserPanel.Width = newWidth;
                this.serverItemListBox.Width = newWidth;
                this.serverItemGridBox.Width = newWidth;

                // Keep a 1 px visual gap between the column and the splitter so the
                // splitter reads as a separator rather than as part of the column.
                this.browserSplitter.Left = this.browserColumnLeft + newWidth + 1;

                // Right-hand controls move by +delta. Those anchored to the right
                // edge (options, output) also shrink by delta so the right edge is
                // preserved; the appearance group is fixed width (Top|Left only).
                this.appearanceGroupBox.Left += delta;
                this.optionsGroupBox.Left += delta;
                this.optionsGroupBox.Width -= delta;
                this.outputTextBox.Left += delta;
                this.outputTextBox.Width -= delta;
            }
            finally
            {
                this.ResumeLayout();
            }
        }

        #endregion

        private bool CompareItem(ServerItem item, bool compareHash)
        {
            if (item.Type == ServerItemType.Deprecated)
            {
                return true;
            }

            ClientItem clientItem;
            if (this.CurrentPlugin.Instance.Items.TryGetValue(item.ClientId, out clientItem))
            {
                if (compareHash && !Utils.ByteArrayCompare(item.SpriteHash, clientItem.SpriteHash))
                {
                    return false;
                }

                return item.Equals(clientItem);
            }

            return false;
        }

        private void ReloadItems()
        {
            foreach (ServerItem item in this.ServerItems)
            {
                if (!this.CompareItem(item, true))
                {
                    this.ReloadItem(item);
                }
            }
        }

        private void ReloadItem(ServerItem item)
        {
            if (!this.Loaded || item == null)
            {
                return;
            }

            // to avoid problems with events
            ServerItem tmpItem = this.CurrentServerItem;
            this.CurrentServerItem = null;

            ClientItem clientItem;
            if (this.CurrentPlugin.Instance.Items.TryGetValue(item.ClientId, out clientItem))
            {
                Trace.WriteLine(string.Format("Reloading item id: {0}.", item.ID));

                ushort tmpId = item.ID;
                item.CopyPropertiesFrom(clientItem);
                item.ID = tmpId;
                Buffer.BlockCopy(clientItem.SpriteHash, 0, item.SpriteHash, 0, clientItem.SpriteHash.Length);

                this.CurrentServerItem = tmpItem;
            }
        }

        private void ReloadSelectedItem()
        {
            ServerItem item = this.CurrentServerItem;
            this.ReloadItem(item);
            this.SelectItem(null);
            this.SelectItem(item);
        }

        private bool EditItem(ServerItem item)
        {
            this.CurrentServerItem = null;
            this.ResetDataBindings(this);
            this.ResetToolTips();

            if (item == null)
            {
                return false;
            }

            ClientItem clientItem;
            if (!this.CurrentPlugin.Instance.Items.TryGetValue(item.ClientId, out clientItem))
            {
                return false;
            }

            this.pictureBox.ClientItem = clientItem;
            if (!item.IsCustomCreated && item.SpriteHash != null && clientItem.SpriteHash != null)
            {
                this.pictureBox.BackColor = Utils.ByteArrayCompare(item.SpriteHash, clientItem.SpriteHash) ? Colors.DarkBackground : Color.Red;
            }

            this.typeCombo.Text = item.Type.ToString();
            this.typeCombo.ForeColor = item.Type == clientItem.Type ? Colors.LightText : Color.Red;

            this.stackOrderComboBox.Text = item.StackOrder.ToString();
            this.stackOrderComboBox.ForeColor = item.StackOrder == clientItem.StackOrder ? Colors.LightText : Color.Red;

            this.serverIdLbl.DataBindings.Add("Text", item, "ID");
            this.clientIdUpDown.Minimum = this.ServerItems.MinId;
            this.clientIdUpDown.Maximum = (this.CurrentPlugin.Instance.Items.Count + this.ServerItems.MinId) - 1;
            this.clientIdUpDown.DataBindings.Add("Value", clientItem, "ID");

            // Attributes
            this.AddBinding(this.unpassableCheck, "Checked", item, "Unpassable", item.Unpassable, clientItem.Unpassable);
            this.AddBinding(this.movableCheck, "Checked", item, "Movable", item.Movable, clientItem.Movable);
            this.AddBinding(this.blockMissilesCheck, "Checked", item, "BlockMissiles", item.BlockMissiles, clientItem.BlockMissiles);
            this.AddBinding(this.blockPathfinderCheck, "Checked", item, "BlockPathfinder", item.BlockPathfinder, clientItem.BlockPathfinder);
            this.AddBinding(this.forceUseCheckBox, "Checked", item, "ForceUse", item.ForceUse, clientItem.ForceUse);
            this.AddBinding(this.useableCheck, "Checked", item, "MultiUse", item.MultiUse, clientItem.MultiUse);
            this.AddBinding(this.pickupableCheck, "Checked", item, "Pickupable", item.Pickupable, clientItem.Pickupable);
            this.AddBinding(this.stackableCheck, "Checked", item, "Stackable", item.Stackable, clientItem.Stackable);
            this.AddBinding(this.readableCheck, "Checked", item, "Readable", item.Readable, clientItem.Readable);
            this.AddBinding(this.rotatableCheck, "Checked", item, "Rotatable", item.Rotatable, clientItem.Rotatable);
            this.AddBinding(this.hangableCheck, "Checked", item, "Hangable", item.Hangable, clientItem.Hangable);
            this.AddBinding(this.hookSouthCheck, "Checked", item, "HookSouth", item.HookSouth, clientItem.HookSouth);
            this.AddBinding(this.hookEastCheck, "Checked", item, "HookEast", item.HookEast, clientItem.HookEast);
            this.AddBinding(this.hasElevationCheck, "Checked", item, "HasElevation", item.HasElevation, clientItem.HasElevation);
            this.AddBinding(this.ignoreLookCheck, "Checked", item, "IgnoreLook", item.IgnoreLook, clientItem.IgnoreLook);
            this.AddBinding(this.fullGroundCheck, "Checked", item, "FullGround", item.FullGround, clientItem.FullGround);
            this.AddBinding(this.groundSpeedText, "Text", item, "GroundSpeed", item.GroundSpeed, clientItem.GroundSpeed, true);
            this.AddBinding(this.lightLevelText, "Text", item, "LightLevel", item.LightLevel, clientItem.LightLevel, true);
            this.AddBinding(this.lightColorText, "Text", item, "LightColor", item.LightColor, clientItem.LightColor, true);
            this.AddBinding(this.maxReadCharsText, "Text", item, "MaxReadChars", item.MaxReadChars, clientItem.MaxReadChars, true);
            this.AddBinding(this.maxReadWriteCharsText, "Text", item, "MaxReadWriteChars", item.MaxReadWriteChars, clientItem.MaxReadWriteChars, true);
            this.AddBinding(this.minimapColorText, "Text", item, "MinimapColor", item.MinimapColor, clientItem.MinimapColor, true);
            this.AddBinding(this.wareIdText, "Text", item, "TradeAs", item.TradeAs, clientItem.TradeAs, true);
            this.AddBinding(this.nameText, "Text", item, "Name", item.Name, clientItem.Name, true);

            this.candidatesButton.Enabled = false;
            for (int i = 0; i < this.candidatesTableLayoutPanel.ColumnCount; ++i)
            {
                ClientItemView box = (ClientItemView)this.candidatesTableLayoutPanel.GetControlFromPosition(i, 0);
                box.ClientItem = null;
            }

            if (this.PreviousPlugin != null)
            {
                ClientItem prevClientItem;
                if (this.PreviousPlugin.Instance.Items.TryGetValue(item.PreviousClientId, out prevClientItem))
                {
                    this.previousPictureBox.ClientItem = prevClientItem;
                    if (prevClientItem.SpriteSignature != null)
                    {
                        // Sprite does not match, use the sprite signature to find possible candidates
                        this.ShowSpriteCandidates(prevClientItem);
                    }
                }
                else
                {
                    this.previousPictureBox.ClientItem = null;
                }
            }

            this.CurrentServerItem = item;
            return true;
        }

        private void AddBinding(Control control, string propertyName, object dataSource, string dataMember, object value, object clientValue, bool setToolTip = false)
        {
            bool equals = value.Equals(clientValue);
            control.DataBindings.Add(propertyName, dataSource, dataMember);
            control.ForeColor = equals ? Colors.LightText : Color.Red;

            if (!equals && setToolTip)
            {
                this.toolTip.SetToolTip(control, clientValue.ToString());
            }
        }

        private void ResetDataBindings(Control control)
        {
            control.DataBindings.Clear();
            if (control.HasChildren)
            {
                foreach (Control childControl in control.Controls)
                {
                    this.ResetDataBindings(childControl);
                }
            }
        }

        private void ResetToolTips()
        {
            this.toolTip.RemoveAll();
        }

        private void ResetControls()
        {
            this.CurrentServerItem = null;
            this.editDuplicateItemMenuItem.Enabled = false;
            this.optionsGroupBox.Enabled = false;
            this.appearanceGroupBox.Enabled = false;
            this.pictureBox.ClientItem = null;
            this.pictureBox.BackColor = Colors.DarkBackground;
            this.previousPictureBox.ClientItem = null;
            this.previousPictureBox.BackColor = Colors.DarkBackground;
            this.clientIdUpDown.Value = clientIdUpDown.Minimum;
            this.serverIdLbl.Text = "0";
            this.typeCombo.Text = string.Empty;
            this.typeCombo.ForeColor = Colors.LightText;
            this.stackOrderComboBox.Text = string.Empty;
            this.stackOrderComboBox.ForeColor = Colors.LightText;
            this.editDuplicateItemMenuItem.Enabled = false;
            this.candidatesButton.Enabled = false;

            foreach (Control control in this.optionsGroupBox.Controls)
            {
                if (control is CheckBox)
                {
                    ((CheckBox)control).Checked = false;
                    control.ForeColor = Colors.LightText;
                }
                else if (control is TextBox)
                {
                    ((TextBox)control).Text = string.Empty;
                    control.ForeColor = Colors.LightText;
                }
            }
        }

        private void ShowSpriteCandidates(ClientItem clientItem)
        {
            this.candidatesButton.Enabled = true;

            // list with the top 5 results
            List<KeyValuePair<double, ServerItem>> signatureList = new List<KeyValuePair<double, ServerItem>>();

            foreach (ServerItem cmpItem in this.ServerItems)
            {
                if (cmpItem.Type == ServerItemType.Deprecated)
                {
                    continue;
                }

                ClientItem cmpClientItem;
                if (!this.CurrentPlugin.Instance.Items.TryGetValue(cmpItem.ClientId, out cmpClientItem))
                {
                    continue;
                }

                double similarity = ImageUtils.CompareSignature(clientItem.SpriteSignature, cmpClientItem.SpriteSignature);

                foreach (KeyValuePair<double, ServerItem> kvp in signatureList)
                {
                    if (similarity < kvp.Key)
                    {
                        // TODO: Use isEqual aswell to match against attributes.
                        signatureList.Remove(kvp);
                        break;
                    }
                }

                if (signatureList.Count < 5)
                {
                    KeyValuePair<double, ServerItem> kvp = new KeyValuePair<double, ServerItem>(similarity, cmpItem);
                    signatureList.Add(kvp);
                }
            }

            signatureList.Sort(
                delegate(KeyValuePair<double, ServerItem> item1, KeyValuePair<double, ServerItem> item2)
                {
                    return item1.Key.CompareTo(item2.Key);
                });

            // those with lowest value are the closest match
            int index = 0;
            foreach (KeyValuePair<double, ServerItem> kvp in signatureList)
            {
                ClientItemView box = (ClientItemView)candidatesTableLayoutPanel.GetControlFromPosition(index, 0);
                toolTip.SetToolTip(box, kvp.Value.ClientId.ToString());
                box.Tag = kvp.Value;

                ClientItem candidateItem;
                if (this.CurrentPlugin.Instance.Items.TryGetValue(kvp.Value.ClientId, out candidateItem))
                {
                    box.ClientItem = candidateItem;
                }

                ++index;
            }
        }

        private ServerItem CreateItem(Item item = null)
        {
            ushort newId = (ushort)(this.ServerItems.MaxId + 1);

            // create a new otb item
            ServerItem newItem = new ServerItem();

            if (item != null)
            {
                newItem.CopyPropertiesFrom(item);
                newItem.ID = newId;
                newItem.ClientId = item.ID;
                newItem.SpriteHash = new byte[16];
                Buffer.BlockCopy(item.SpriteHash, 0, newItem.SpriteHash, 0, newItem.SpriteHash.Length);
            }
            else
            {
                newItem.ID = newId;
                newItem.ClientId = this.ServerItems.MinId;
                newItem.SpriteHash = new byte[16];
                newItem.IsCustomCreated = true;
            }

            return newItem;
        }

        private ServerItem CopyItem(ServerItem item)
        {
            if (item == null)
            {
                return null;
            }

            ServerItem copy = new ServerItem(item);
            copy.SpriteHash = new byte[16];
            copy.ClientId = item.ClientId;
            Buffer.BlockCopy(item.SpriteHash, 0, copy.SpriteHash, 0, copy.SpriteHash.Length);
            return copy;
        }

        private bool LoadClient(Plugin plugin, uint otbVersion)
        {
            string clientFolder = (string)Properties.Settings.Default["ClientDirectory"];

            if (string.IsNullOrEmpty(clientFolder))
            {
                return this.PromptClientSetup(plugin, otbVersion);
            }

            string datPath = Utils.FindClientFile(clientFolder, ".dat");
            string sprPath = Utils.FindClientFile(clientFolder, ".spr");

            if (!File.Exists(datPath) || !File.Exists(sprPath))
            {
                MessageBox.Show("Client files not found.");
                return this.PromptClientSetup(plugin, otbVersion);
            }

            uint datSignature = Utils.ReadFileSignature(datPath);
            uint sprSignature = Utils.ReadFileSignature(sprPath);

            if (datSignature == 0 || sprSignature == 0)
            {
                MessageBox.Show("Could not read client file signatures.");
                return false;
            }

            SupportedClient client = plugin.Instance.GetClientBySignatures(datSignature, sprSignature);

            if (client == null)
            {
                client = plugin.Instance.SupportedClients.Find(
                    delegate(SupportedClient sc)
                    {
                        return sc.OtbVersion == otbVersion;
                    });

                if (client != null &&
                    (client.DatSignature != datSignature || client.SprSignature != sprSignature))
                {
                    client = null;
                }
            }

            if (client == null)
            {
                Plugin autoPlugin;
                SupportedClient autoClient;
                if (ClientRegistrationHelper.TryAutoRegister(clientFolder, datSignature, sprSignature, otbVersion, out autoPlugin, out autoClient))
                {
                    plugin = autoPlugin;
                    client = autoClient;
                }
                else
                {
                    Plugin targetPlugin = plugin;
                    uint clientVersion = Utils.TryGetClientVersionFromPath(clientFolder);
                    if (clientVersion > 0)
                    {
                        Plugin versionPlugin = Program.plugins.AvailablePlugins.FindPluginForClientVersion(clientVersion);
                        if (versionPlugin != null)
                        {
                            targetPlugin = versionPlugin;
                        }
                    }

                    DefineClientForm defineForm = new DefineClientForm(
                        targetPlugin,
                        otbVersion,
                        datSignature,
                        sprSignature,
                        clientVersion);
                    if (defineForm.ShowDialog() != DialogResult.OK || defineForm.Client == null)
                    {
                        return this.PromptClientSetup(plugin, otbVersion);
                    }

                    plugin = defineForm.Plugin;
                    client = defineForm.Client;
                }
            }
            else if (client.OtbVersion != otbVersion)
            {
                DialogResult mismatchResult = MessageBox.Show(
                    string.Format(
                        "The client files match {0}, but this OTB expects version {1}. Continue with the detected client?",
                        client.Description,
                        otbVersion),
                    "Client Version Mismatch",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (mismatchResult != DialogResult.Yes)
                {
                    return false;
                }
            }

            Properties.Settings.Default["DatSignature"] = datSignature;
            Properties.Settings.Default["SprSignature"] = sprSignature;
            Properties.Settings.Default.Save();

            Trace.WriteLine(string.Format("OTB version {0}.", otbVersion));

            return this.TryLoadClientWithFlags(plugin, client, datPath, sprPath);
        }

        private bool PromptClientSetup(Plugin plugin, uint otbVersion)
        {
            MessageBox.Show("No compatible client is configured. Please select the client folder and load options.");

            PreferencesForm form = new PreferencesForm();
            form.PendingOtbVersion = otbVersion;
            if (form.ShowDialog() == DialogResult.OK && form.Plugin != null)
            {
                return this.LoadClient(form.Plugin, otbVersion);
            }

            return false;
        }

        private bool TryLoadClientWithFlags(Plugin plugin, SupportedClient client, string datPath, string sprPath)
        {
            bool extended = (bool)Properties.Settings.Default["Extended"];
            bool frameDurations = (bool)Properties.Settings.Default["FrameDurations"];
            bool transparency = (bool)Properties.Settings.Default["Transparency"];

            extended = extended || client.Version >= 960;
            frameDurations = frameDurations || client.Version >= 1050;

            while (true)
            {
                bool result;

                try
                {
                    result = plugin.Instance.LoadClient(client, extended, frameDurations, transparency, datPath, sprPath);
                }
                catch (UnauthorizedAccessException error)
                {
                    MessageBox.Show(error.Message + " Please run this program as administrator.");
                    return false;
                }

                Trace.WriteLine("Loading client files.");

                if (result)
                {
                    Properties.Settings.Default["Extended"] = extended;
                    Properties.Settings.Default["FrameDurations"] = frameDurations;
                    Properties.Settings.Default["Transparency"] = transparency;
                    Properties.Settings.Default.Save();

                    this.ServerItems.ClientVersion = client.Version;
                    Trace.WriteLine(string.Format("Client version {0}.", client.Version));
                    return true;
                }

                ClientLoadFlagsForm flagsForm = new ClientLoadFlagsForm(client, extended, frameDurations, transparency);
                if (flagsForm.ShowDialog() != DialogResult.OK)
                {
                    MessageBox.Show("The plugin could not load dat or spr.");
                    return false;
                }

                extended = flagsForm.Extended || client.Version >= 960;
                frameDurations = flagsForm.FrameDurations || client.Version >= 1050;
                transparency = flagsForm.Transparency;
            }
        }

        private bool GenerateSpriteSignatures(ref ClientItems items)
        {
            if (items.SignatureCalculated)
            {
                return true;
            }

            ProgressForm progress = new ProgressForm();
            progress.StartPosition = FormStartPosition.Manual;
            progress.Location = new Point(Location.X + ((Width - progress.Width) / 2), Location.Y + ((Height - progress.Height) / 2));
            progress.bar.Minimum = 0;
            progress.bar.Maximum = items.Count;
            progress.Show(this);
            progress.progressLbl.Text = "Calculating image signatures...";

            foreach (ClientItem clientItem in items.Values)
            {
                clientItem.GenerateSignature();

                if (progress.bar.Value % 20 == 0)
                {
                    Application.DoEvents();
                }

                progress.bar.Value++;
            }

            items.SignatureCalculated = true;
            progress.Close();
            return true;
        }

        private bool CheckSave()
        {
            if (this.Loaded && !this.Saved)
            {
                DialogResult result = MessageBox.Show("Do you want to save the changes?", "Save", MessageBoxButtons.YesNoCancel);

                if (result == DialogResult.Yes)
                {
                    this.Save();
                }
                else if (result == DialogResult.Cancel)
                {
                    return false;
                }
            }

            return true;
        }

        #endregion

        #region Event Handlers

        private void MainForm_Load(object sender, EventArgs e)
        {
            AssemblyName assemblyName = Assembly.GetExecutingAssembly().GetName();
            ApplicationName = assemblyName.Name;
            ApplicationVersion = assemblyName.Version.Major + "." + assemblyName.Version.Minor;

            this.Text = ApplicationName + " " + ApplicationVersion;
            this.typeCombo.DataSource = Enum.GetNames(typeof(ServerItemType));
            this.stackOrderComboBox.DataSource = Enum.GetNames(typeof(TileStackOrder));

            this.candidatesDropDown.Items.Add(new ToolStripControlHost(this.candidatesTableLayoutPanel));

            Trace.Listeners.Clear();
            this.textBoxListener = new TextBoxTraceListener(this.outputTextBox);
            Trace.Listeners.Add(this.textBoxListener);

            // Wire the new browser panel events. This is done at load time (not in the
            // designer) so we can keep the existing designer file additive and tolerant
            // of regeneration in Visual Studio.
            this.itemBrowserPanel.FilterChanged += this.ItemBrowserPanel_FilterChanged;
            this.itemBrowserPanel.ViewModeChanged += this.ItemBrowserPanel_ViewModeChanged;
            this.serverItemGridBox.SelectedIndexChanged += this.ServerItemGridBox_SelectedIndexChanged;
            this.serverItemGridBox.MouseDown += new System.Windows.Forms.MouseEventHandler(this.ItemsListBox_MouseDown);

            // Hook the draggable splitter between the browser column and the right-side
            // editor panes. Mouse handlers are added in code (not the designer) so that
            // a designer regeneration cannot drop them. ApplyBrowserColumnWidth keeps all
            // dependent controls (list/grid/panel widths, right-side Left+Width) coherent.
            this.browserSplitter.MouseDown += this.BrowserSplitter_MouseDown;
            this.browserSplitter.MouseMove += this.BrowserSplitter_MouseMove;
            this.browserSplitter.MouseUp += this.BrowserSplitter_MouseUp;
            this.browserSplitter.MouseDoubleClick += this.BrowserSplitter_MouseDoubleClick;

            // Capture initial layout reference points used when redistributing the splitter
            // delta. These mirror the designer's authored values; recomputing them at load
            // time guarantees we honor whatever the designer ultimately produced even after
            // future tweaks, instead of hard-coding magic numbers in two places.
            this.browserColumnLeft = this.itemBrowserPanel.Left;
            this.browserColumnWidth = this.itemBrowserPanel.Width;
            this.browserDefaultColumnWidth = this.browserColumnWidth;

            this.SelectItem(null);

            Program.plugins.FindPlugins();
            Sprite.CreateBlankSprite();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!this.CheckSave())
            {
                e.Cancel = true;
            }
        }

        private void FileNewMenuItem_Click(object sender, EventArgs e)
        {
            NewOtbFileForm newOtbForm = new NewOtbFileForm();

            if (newOtbForm.ShowDialog() == DialogResult.OK)
            {
                this.CreateEmptyOTB(newOtbForm.FilePath, newOtbForm.SelectedClient);
            }
        }

        private void FileOpenMenuItem_Click(object sender, EventArgs e)
        {
            this.Open();
        }

        private void FileSaveMenuItem_Click(object sender, EventArgs e)
        {
            this.Save();
        }

        private void FileSaveAsMenuItem_Click(object sender, EventArgs e)
        {
            this.SaveAs();
        }

        private void FileExitMenuItem_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void FilePreferencesMenuItem_Click(object sender, EventArgs e)
        {
            PreferencesForm form = new PreferencesForm();
            form.ShowDialog();
        }

        private void ItemsListBoxContextMenu_Opening(object sender, CancelEventArgs e)
        {
            itemsListBoxContextMenu.Items.Clear();
            if (Loaded)
            {
                List<ServerItem> selectedItems = this.GetActiveSelectedItems();
                
                itemsListBoxContextMenu.Items.Add("Duplicate");
                itemsListBoxContextMenu.Items.Add("Reload");
                itemsListBoxContextMenu.Items.Add("Delete");
                itemsListBoxContextMenu.Items.Add("-");
                
                // Add bulk property editor if multiple items are selected
                if (selectedItems.Count > 1)
                {
                    itemsListBoxContextMenu.Items.Add($"Bulk Edit Properties ({selectedItems.Count} items)");
                    itemsListBoxContextMenu.Items.Add("-");
                }
                
                itemsListBoxContextMenu.Items.Add("Copy Server ID");
                itemsListBoxContextMenu.Items.Add("Copy Client ID");
                itemsListBoxContextMenu.Items.Add("Copy Name");
                itemsListBoxContextMenu.Items.Add("-");
                itemsListBoxContextMenu.Items.Add($"Export Selected Items ({selectedItems.Count})");
                itemsListBoxContextMenu.Items.Add("Import Items from SIOTB...");
            }
        }

        private void ItemsListBoxContextMenu_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {
            ToolStripItem menuItem = e.ClickedItem;
            switch (menuItem.Text)
            {
                case "Duplicate":
                    DuplicateItem(CurrentServerItem);
                    break;

                case "Reload":
                    ReloadSelectedItem();
                    break;

                case "Delete":
                    DeleteSelectedItems();
                    break;

                default:
                    if (menuItem.Text.StartsWith("Bulk Edit Properties"))
                    {
                        OpenBulkPropertyEditor();
                    }
                    else if (menuItem.Text.StartsWith("Export Selected Items"))
                    {
                        ExportSelectedItems();
                    }
                    else if (menuItem.Text == "Import Items from SIOTB...")
                    {
                        ImportItemsFromSIOTB();
                    }
                    break;

                case "Copy Server ID":
                    Clipboard.SetText(CurrentServerItem.ID.ToString());
                    break;

                case "Copy Client ID":
                    Clipboard.SetText(CurrentServerItem.ClientId.ToString());
                    break;

                case "Copy Name":
                    string nameText = string.IsNullOrEmpty(CurrentServerItem.NameXml) ? "unnamed" : CurrentServerItem.NameXml;
                    Clipboard.SetText(nameText);
                    break;
            }
        }

        private void ItemsListBox_SelectedIndexChanged(object sender)
        {
            // Ignore the spurious Clear()-then-Add() events that come from RefreshBrowserView.
            // The refresh code is in charge of restoring the selection itself.
            if (this.refreshingBrowserView) return;

            this.SelectItem(this.serverItemListBox.SelectedItem as ServerItem);
        }

        private void ItemsListBox_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right)
            {
                return;
            }

            // Same handler services both views. Pick out which one fired so the existing
            // selection / context-menu logic works regardless of the active view mode.
            Control sourceView = sender as Control ?? this.serverItemListBox;

            int clickedIndex;
            if (sourceView == this.serverItemGridBox)
            {
                clickedIndex = this.serverItemGridBox.IndexFromPoint(e.Location);
                if (clickedIndex != -1 && !this.serverItemGridBox.SelectedIndices.Contains(clickedIndex))
                {
                    this.serverItemGridBox.SelectedIndex = clickedIndex;
                }
            }
            else
            {
                clickedIndex = this.serverItemListBox.IndexFromPoint(e.Location);
                if (clickedIndex != -1 && !this.serverItemListBox.SelectedIndices.Contains(clickedIndex))
                {
                    this.serverItemListBox.SelectedIndex = clickedIndex;
                }
            }

            this.itemsListBoxContextMenu.Show(sourceView, e.Location);
        }

        private void TextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsDigit(e.KeyChar) && e.KeyChar != '\b')
            {
                e.Handled = true;
            }
        }

        private void ToolsCompareOtbFilesMenuItem_Click(object sender, EventArgs e)
        {
            CompareOtbForm form = new CompareOtbForm();
            form.ShowDialog();
        }

        private void ShowOnlyUnmatchedToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.showOnlyMismatchedItems = !this.showOnlyMismatchedItems;
            this.BuildItemsListBox();
        }

        private void ViewShowDecaptedItemsMenuItem_Click(object sender, EventArgs e)
        {
            this.showOnlyDeprecatedItems = !this.showOnlyDeprecatedItems;
            this.BuildItemsListBox();
        }

        private void ToolsReloadItemAttributesMenuItem_Click(object sender, EventArgs e)
        {
            this.ReloadItems();
            this.EditItem(this.CurrentServerItem);
            this.BuildItemsListBox();
        }

        private void ToolsUpdateVersionMenuItem_Click(object sender, EventArgs e)
        {
            UpdateForm form = new UpdateForm();
            form.MainForm = this;

            DialogResult result = form.ShowDialog();
            if (result == DialogResult.OK)
            {
                // Update OTB
                Plugin updatePlugin = form.SelectedPlugin;
                SupportedClient updateClient = form.UpdateClient;

                if (updatePlugin == null)
                {
                    return;
                }

                if (!this.LoadClient(updatePlugin, updateClient.OtbVersion))
                {
                    return;
                }

                UpdateSettingsForm updateSettingsForm = new UpdateSettingsForm();
                result = updateSettingsForm.ShowDialog();
                if (result != DialogResult.OK)
                {
                    return;
                }

                if (updateSettingsForm.generateSignatureCheck.Checked)
                {
                    // Calculate an image signature using fourier transformation and calculate a signature we can
                    // use to compare it to other images (kinda similar to md5 hash) except this
                    // can also be used to find images with some variation.
                    ClientItems currentClientItems = this.CurrentPlugin.Instance.Items;
                    this.GenerateSpriteSignatures(ref currentClientItems);

                    ClientItems updateClientItems = updatePlugin.Instance.Items;
                    this.GenerateSpriteSignatures(ref updateClientItems);
                }

                ClientItems currentItems = this.CurrentPlugin.Instance.Items;
                ClientItems updateItems = updatePlugin.Instance.Items;
                List<ushort> assignedSpriteIdList = new List<ushort>();

                // store the previous plugin (so we can display previous sprite, and do other comparisions)
                this.PreviousPlugin = this.CurrentPlugin;

                // update the current plugin the one we are updating to
                this.CurrentPlugin = updatePlugin;

                // update version information
                this.ServerItems.ClientVersion = updateClient.Version;
                this.ServerItems.MinorVersion = updateClient.OtbVersion;
                this.ServerItems.BuildNumber = this.ServerItems.BuildNumber + 1;
                this.CurrentOtbVersion = this.ServerItems.MinorVersion;

                // Most items does have the same sprite after an update, so lets try that first
                uint foundItemCounter = 0;
                foreach (ServerItem item in this.ServerItems)
                {
                    item.SpriteAssigned = false;

                    if (item.Type == ServerItemType.Deprecated)
                    {
                        continue;
                    }

                    ClientItem updateClientItem;
                    if (updateItems.TryGetValue(item.ClientId, out updateClientItem))
                    {
                        bool compareResult = updateClientItem.Equals(item);

                        if (Utils.ByteArrayCompare(updateClientItem.SpriteHash, item.SpriteHash))
                        {
                            if (compareResult)
                            {
                                item.PreviousClientId = item.ClientId;
                                item.ClientId = updateClientItem.ID;
                                item.SpriteAssigned = true;

                                assignedSpriteIdList.Add(updateClientItem.ID);
                                ++foundItemCounter;

                                // Trace.WriteLine(String.Format("Match found id: {0}, clientid: {1}", item.otb.id, item.dat.id));
                            }
                            else
                            {
                                // Sprite matches, but not the other attributes.
                                // Trace.WriteLine(String.Format("Attribute changes found id: {0}.", item.id));
                            }
                        }
                    }
                }

                if (updateSettingsForm.reassignUnmatchedSpritesCheck.Checked)
                {
                    foreach (Item updateItem in updateItems.Values)
                    {
                        foreach (ServerItem item in this.ServerItems)
                        {
                            if (item.Type == ServerItemType.Deprecated)
                            {
                                continue;
                            }

                            if (item.SpriteAssigned)
                            {
                                continue;
                            }

                            if (Utils.ByteArrayCompare(updateItem.SpriteHash, item.SpriteHash))
                            {
                                if (updateItem.Equals(item))
                                {
                                    if (updateItem.ID != item.ClientId)
                                    {
                                        Trace.WriteLine(string.Format("New sprite found id: {0}, old: {1}, new: {2}.", item.ID, item.ClientId, updateItem.ID));
                                    }

                                    item.PreviousClientId = item.ClientId;
                                    item.ClientId = updateItem.ID;
                                    item.SpriteAssigned = true;

                                    assignedSpriteIdList.Add(updateItem.ID);
                                    ++foundItemCounter;
                                    break;
                                }
                            }
                        }
                    }
                }

                Trace.WriteLine(string.Format("Found {0} of {1}.", foundItemCounter, this.ServerItems.MaxId));

                if (updateSettingsForm.reloadItemAttributesCheck.Checked)
                {
                    uint reloadedItemCounter = 0;
                    foreach (ServerItem item in this.ServerItems)
                    {
                        if (item.Type == ServerItemType.Deprecated)
                        {
                            continue;
                        }

                        // implicit assigned
                        item.PreviousClientId = item.ClientId;
                        item.SpriteAssigned = true;

                        if (!assignedSpriteIdList.Contains(item.ClientId))
                        {
                            assignedSpriteIdList.Add(item.ClientId);
                        }

                        if (!this.CompareItem(item, true))
                        {
                            // sync with dat info
                            this.ReloadItem(item);
                            ++reloadedItemCounter;
                        }
                    }

                    Trace.WriteLine(string.Format("Reloaded {0} of {1} items.", reloadedItemCounter, this.ServerItems.MaxId));
                }

                if (updateSettingsForm.createNewItemsCheck.Checked)
                {
                    uint newItemCounter = 0;
                    foreach (Item updateItem in updateItems.Values)
                    {
                        if (!assignedSpriteIdList.Contains(updateItem.ID))
                        {
                            ++newItemCounter;
                            ServerItem newItem = this.CreateItem(updateItem);
                            this.ServerItems.Add(newItem);
                            Trace.WriteLine(string.Format("Creating item id {0}", newItem.ID));
                        }
                    }

                    Trace.WriteLine(string.Format("Created {0} new items.", newItemCounter));
                }

                // done
                this.BuildItemsListBox();
            }
        }

        private void CandidatePictureBox_Click(object sender, EventArgs e)
        {
            if (this.CurrentServerItem != null)
            {
                ClientItemView box = (ClientItemView)sender;
                if (box.Tag is ServerItem)
                {
                    ServerItem newItem = (ServerItem)box.Tag;

                    ClientItem clientItem;
                    if (!this.CurrentPlugin.Instance.Items.TryGetValue(newItem.ClientId, out clientItem))
                    {
                        return;
                    }

                    if (!clientItem.Equals(this.CurrentServerItem))
                    {
                        DialogResult result = MessageBox.Show(
                            "The item attributes does not match the current information, would you like to continue anyway?",
                            "Item attributes does not match",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question,
                            MessageBoxDefaultButton.Button1);

                        if (result != DialogResult.Yes)
                        {
                            return;
                        }
                    }

                    this.CurrentServerItem.PreviousClientId = this.CurrentServerItem.ClientId;
                    this.CurrentServerItem.ClientId = clientItem.ID;
                    this.EditItem(this.CurrentServerItem);
                }
            }
        }

        private void ClientIdUpDown_ValueChanged(object sender, EventArgs e)
        {
            if (this.CurrentServerItem != null)
            {
                ClientItem newClientItem;
                if (this.CurrentPlugin.Instance.Items.TryGetValue((ushort)clientIdUpDown.Value, out newClientItem))
                {
                    this.CurrentServerItem.PreviousClientId = this.CurrentServerItem.ClientId;
                    this.CurrentServerItem.ClientId = newClientItem.ID;
                    this.EditItem(this.CurrentServerItem);
                }
            }
        }

        private void HelpAboutMenuItem_Click(object sender, EventArgs e)
        {
            AboutForm form = new AboutForm();
            form.ShowDialog();
        }

        private void EditCreateItemMenuItem_Click(object sender, EventArgs e)
        {
            this.AddNewItem();
        }

        private void EditDuplicateItemMenuItem_Click(object sender, EventArgs e)
        {
            this.DuplicateItem(this.CurrentServerItem);
        }

        private void EditReloadItemMenuItem_Click(object sender, EventArgs e)
        {
            this.ReloadSelectedItem();
        }

        private void EditCreateMissingItemsMenu_Click(object sender, EventArgs e)
        {
            ushort lastCid = 0;
            ushort maxCid = this.CurrentPlugin.Instance.MaxItemId;

            foreach (ServerItem item in this.ServerItems.Items)
            {
                if (item.ClientId > lastCid)
                {
                    lastCid = item.ClientId;
                }
            }

            ushort newItemCounter = 0;

            if (lastCid < maxCid)
            {
                for (ushort i = (ushort)(lastCid + 1); i <= maxCid; i++)
                {
                    ServerItem item = this.CreateItem();
                    item.ClientId = i;
                    this.ServerItems.Add(item);

                    // sync with dat info
                    this.ReloadItem(item);
                    newItemCounter++;
                }

                // Sort the items by Server ID to maintain proper order
                this.SortItemsByServerId();
                
                // done
                this.BuildItemsListBox();
            }

            Trace.WriteLine(string.Format("Created {0} new items.", newItemCounter));
        }

        private void EditCreateMissingItemsAllMenu_Click(object sender, EventArgs e)
        {
            ushort minCid = 100; // Starting client ID
            ushort maxCid = this.CurrentPlugin.Instance.MaxItemId;
            ushort newItemCounter = 0;

            // Create HashSets of existing client IDs and server IDs for fast lookup
            HashSet<ushort> existingClientIds = new HashSet<ushort>();
            HashSet<ushort> existingServerIds = new HashSet<ushort>();
            foreach (ServerItem item in this.ServerItems.Items)
            {
                existingClientIds.Add(item.ClientId);
                existingServerIds.Add(item.ID);
            }

            // Check if there are any valid client items to create
            bool hasValidClientItems = false;
            for (ushort i = minCid; i <= maxCid; i++)
            {
                if (!existingClientIds.Contains(i) && this.CurrentPlugin.Instance.Items.ContainsKey(i))
                {
                    hasValidClientItems = true;
                    break;
                }
            }

            if (!hasValidClientItems)
            {
                Trace.WriteLine("No missing client items found to create.");
                return;
            }

            // Show options dialog for server ID assignment
            string message = "This will scan ALL client IDs (100 to " + maxCid + ") and create missing items.\n\n" +
                           "Choose server ID assignment method:\n\n" +
                           "YES = Try to match Server ID to Client ID (SID=CID when possible)\n" +
                           "NO = Use next available Server IDs (append to end)\n" +
                           "CANCEL = Abort operation";

            DialogResult result = MessageBox.Show(
                message,
                "Create Missing Items (All) - ID Assignment",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button1);

            if (result == DialogResult.Cancel)
            {
                return;
            }

            bool tryMatchIds = (result == DialogResult.Yes);

            // Scan all client IDs and create missing ones
            for (ushort i = minCid; i <= maxCid; i++)
            {
                // Skip if we already have this client ID
                if (existingClientIds.Contains(i))
                {
                    continue;
                }

                // Check if this client ID exists in the .dat file
                if (this.CurrentPlugin.Instance.Items.ContainsKey(i))
                {
                    // Create a new server item
                    ServerItem item = new ServerItem();
                    
                    // Determine the server ID to use based on user choice
                    ushort serverId;
                    
                    if (tryMatchIds)
                    {
                        // Try to match Server ID to Client ID
                        serverId = i;
                        
                        // If server ID is already taken, find the next available ID
                        if (existingServerIds.Contains(serverId))
                        {
                            serverId = (ushort)(this.ServerItems.MaxId + 1);
                            while (existingServerIds.Contains(serverId))
                            {
                                serverId++;
                            }
                        }
                    }
                    else
                    {
                        // Always use next available Server ID (append to end)
                        serverId = (ushort)(this.ServerItems.MaxId + 1);
                        while (existingServerIds.Contains(serverId))
                        {
                            serverId++;
                        }
                    }
                    
                    // Set up the item
                    item.ID = serverId;
                    item.ClientId = i;
                    item.SpriteHash = new byte[16];
                    item.IsCustomCreated = true;
                    
                    // Add to collections and track the ID
                    this.ServerItems.Add(item);
                    existingServerIds.Add(serverId);

                    // sync with dat info
                    this.ReloadItem(item);
                    newItemCounter++;

                    if (tryMatchIds && serverId == i)
                    {
                        Trace.WriteLine(string.Format("Created missing item for client ID {0} with matching server ID {1}", i, serverId));
                    }
                    else
                    {
                        Trace.WriteLine(string.Format("Created missing item for client ID {0} with server ID {1} (non-matching)", i, serverId));
                    }
                }
            }

            if (newItemCounter > 0)
            {
                // Sort the items by Server ID to maintain proper order
                this.SortItemsByServerId();
                
                // done
                this.BuildItemsListBox();
            }

            Trace.WriteLine(string.Format("Created {0} new items from comprehensive scan.", newItemCounter));
        }

        private void SortItemsByServerId()
        {
            if (this.ServerItems == null || this.ServerItems.Items == null)
            {
                return;
            }

            // Sort the items list by Server ID
            this.ServerItems.Items.Sort((item1, item2) => item1.ID.CompareTo(item2.ID));
            
            Trace.WriteLine("Sorted items by Server ID.");
        }

        private void OpenBulkPropertyEditor()
        {
            if (!this.Loaded)
            {
                return;
            }

            List<ServerItem> selectedItems = this.GetActiveSelectedItems();
            if (selectedItems.Count <= 1)
            {
                MessageBox.Show("Please select multiple items to use bulk property editor.", "Bulk Property Editor", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            BulkPropertyEditorForm bulkForm = new BulkPropertyEditorForm(selectedItems);
            if (bulkForm.ShowDialog() == DialogResult.OK)
            {
                // Mark as modified
                this.Saved = false;
                
                // Refresh the current item display if it's one of the modified items
                if (selectedItems.Contains(this.CurrentServerItem))
                {
                    this.EditItem(this.CurrentServerItem);
                }
                
                Trace.WriteLine(string.Format("Bulk edited {0} items.", selectedItems.Count));
            }
        }

        private void ExportSelectedItems()
        {
            if (!this.Loaded)
            {
                return;
            }

            List<ServerItem> selectedItems = this.GetActiveSelectedItems();
            if (selectedItems.Count == 0)
            {
                MessageBox.Show("Please select items to export.", "Export Items", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ExportItemsForm exportForm = new ExportItemsForm(selectedItems);
            exportForm.ShowDialog();
        }

        private void ImportItemsFromSIOTB()
        {
            if (!this.Loaded)
            {
                return;
            }

            ImportItemsForm importForm = new ImportItemsForm();
            if (importForm.ShowDialog() == DialogResult.OK)
            {
                ApplyImportedItems(importForm.ImportedItems, importForm.PreserveServerIds, importForm.ReplaceExisting);
            }
        }

        private void EditGenerateXmlMenuItem_Click(object sender, EventArgs e)
        {
            if (!this.Loaded)
            {
                return;
            }

            try
            {
                string xmlContent = GenerateItemsXml();
                
                if (string.IsNullOrEmpty(xmlContent))
                {
                    MessageBox.Show("No items found to generate XML for.", "XML Generation", 
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                XmlGenerationForm xmlForm = new XmlGenerationForm(xmlContent);
                xmlForm.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating XML: {ex.Message}", "XML Generation Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string GenerateItemsXml()
        {
            if (this.ServerItems == null || this.ServerItems.Items == null)
            {
                return string.Empty;
            }

            StringBuilder xmlBuilder = new StringBuilder();
            xmlBuilder.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            xmlBuilder.AppendLine("<items>");
            xmlBuilder.AppendLine();

            var groundItems = new List<ServerItem>();
            var wallRanges = new List<(ushort startId, ushort endId, string name)>();
            var otherItems = new List<ServerItem>();

            // Process all items and categorize them
            foreach (ServerItem item in this.ServerItems.Items)
            {
                if (item.FullGround)
                {
                    groundItems.Add(item);
                }
                else if (item.Unpassable && item.BlockMissiles && item.MinimapColor == 186)
                {
                    // Wall items - we'll group these into ranges later
                    otherItems.Add(item);
                }
                else
                {
                    otherItems.Add(item);
                }
            }

            // Generate ground items
            foreach (var item in groundItems)
            {
                string itemName = GetGroundItemName(item);
                xmlBuilder.AppendLine($"\t<item id=\"{item.ID}\" name=\"{itemName}\" />");
            }

            if (groundItems.Count > 0 && otherItems.Count > 0)
            {
                xmlBuilder.AppendLine();
            }

            // Generate wall ranges
            var wallItems = otherItems.Where(item => item.Unpassable && item.BlockMissiles && item.MinimapColor == 186).ToList();
            if (wallItems.Count > 0)
            {
                var wallRangesList = GenerateWallRanges(wallItems);
                foreach (var range in wallRangesList)
                {
                    if (range.startId == range.endId)
                    {
                        xmlBuilder.AppendLine($"\t<item id=\"{range.startId}\" article=\"a\" name=\"{range.name}\" />");
                    }
                    else
                    {
                        xmlBuilder.AppendLine($"\t<item fromid=\"{range.startId}\" toid=\"{range.endId}\" article=\"a\" name=\"{range.name}\" />");
                    }
                }
            }

            xmlBuilder.AppendLine();
            xmlBuilder.AppendLine("</items>");

            return xmlBuilder.ToString();
        }

        private string GetGroundItemName(ServerItem item)
        {
            // Try to use the existing name first
            if (!string.IsNullOrEmpty(item.Name))
            {
                return item.Name.ToLower().Replace(" ", "_");
            }
            
            // Generate name based on item properties
            if (item.GroundSpeed > 0)
            {
                return $"ground_speed_{item.GroundSpeed}";
            }
            
            if (item.MinimapColor > 0)
            {
                return $"ground_color_{item.MinimapColor}";
            }
            
            return "ground";
        }

        private List<(ushort startId, ushort endId, string name)> GenerateWallRanges(List<ServerItem> wallItems)
        {
            var ranges = new List<(ushort startId, ushort endId, string name)>();
            
            if (wallItems.Count == 0) return ranges;

            // Sort by ID
            wallItems.Sort((a, b) => a.ID.CompareTo(b.ID));

            ushort rangeStart = wallItems[0].ID;
            ushort rangeEnd = wallItems[0].ID;
            string baseName = GetWallItemName(wallItems[0]);

            for (int i = 1; i < wallItems.Count; i++)
            {
                if (wallItems[i].ID == rangeEnd + 1)
                {
                    // Consecutive ID, extend range
                    rangeEnd = wallItems[i].ID;
                }
                else
                {
                    // Gap found, finalize current range and start new one
                    ranges.Add((rangeStart, rangeEnd, baseName));
                    rangeStart = wallItems[i].ID;
                    rangeEnd = wallItems[i].ID;
                    baseName = GetWallItemName(wallItems[i]);
                }
            }

            // Add the final range
            ranges.Add((rangeStart, rangeEnd, baseName));

            return ranges;
        }

        private string GetWallItemName(ServerItem item)
        {
            // Try to use the existing name first
            if (!string.IsNullOrEmpty(item.Name))
            {
                string name = item.Name.ToLower();
                if (!name.Contains("wall"))
                {
                    name += " wall";
                }
                return name.Replace(" ", "_");
            }
            
            // Default wall name
            return "wall";
        }

        private void ApplyImportedItems(List<ServerItem> importedItems, bool preserveServerIds, bool replaceExisting)
        {
            if (importedItems == null || importedItems.Count == 0)
            {
                return;
            }

            int replacedCount = 0;
            int addedCount = 0;
            List<ServerItem> itemsToRefresh = new List<ServerItem>();

            foreach (var importedItem in importedItems)
            {
                if (preserveServerIds)
                {
                    // Find existing item with the same Server ID
                    ServerItem existingItem = this.ServerItems.Items.FirstOrDefault(item => item.ID == importedItem.ID);
                    
                    if (existingItem != null)
                    {
                        if (replaceExisting)
                        {
                            // Replace all properties except Server ID
                            ReplaceItemProperties(existingItem, importedItem);
                            itemsToRefresh.Add(existingItem);
                            replacedCount++;
                            Trace.WriteLine($"Replaced properties for item SID {existingItem.ID}");
                        }
                    }
                    else
                    {
                        // Add new item with its original Server ID
                        this.ServerItems.Add(importedItem);
                        itemsToRefresh.Add(importedItem);
                        addedCount++;
                        Trace.WriteLine($"Added new item with SID {importedItem.ID}");
                    }
                }
                else
                {
                    // Find next available Server ID
                    ushort newServerId = FindNextAvailableServerId();
                    importedItem.ID = newServerId;
                    this.ServerItems.Add(importedItem);
                    itemsToRefresh.Add(importedItem);
                    addedCount++;
                    Trace.WriteLine($"Added new item with auto-assigned SID {newServerId}");
                }
            }

            // Mark as modified and refresh
            if (replacedCount > 0 || addedCount > 0)
            {
                this.Saved = false;
                
                // Sort items and rebuild list
                this.SortItemsByServerId();
                this.BuildItemsListBox();
                
                // Refresh current item display if it was modified
                if (itemsToRefresh.Contains(this.CurrentServerItem))
                {
                    this.EditItem(this.CurrentServerItem);
                }

                string message = $"Import completed:\n- {replacedCount} items replaced\n- {addedCount} new items added";
                MessageBox.Show(message, "Import Results", MessageBoxButtons.OK, MessageBoxIcon.Information);
                
                Trace.WriteLine($"Import completed: {replacedCount} replaced, {addedCount} added");
            }
        }

        private void ReplaceItemProperties(ServerItem target, ServerItem source)
        {
            // Preserve the original Server ID
            ushort originalServerId = target.ID;
            
            // Copy all properties from source
            target.ClientId = source.ClientId;
            target.Type = source.Type;
            target.StackOrder = source.StackOrder;
            target.HasStackOrder = source.HasStackOrder;
            target.Unpassable = source.Unpassable;
            target.Movable = source.Movable;
            target.BlockMissiles = source.BlockMissiles;
            target.BlockPathfinder = source.BlockPathfinder;
            target.Pickupable = source.Pickupable;
            target.Stackable = source.Stackable;
            target.Readable = source.Readable;
            target.Rotatable = source.Rotatable;
            target.Hangable = source.Hangable;
            target.HookSouth = source.HookSouth;
            target.HookEast = source.HookEast;
            target.HasElevation = source.HasElevation;
            target.IgnoreLook = source.IgnoreLook;
            target.FullGround = source.FullGround;
            target.ForceUse = source.ForceUse;
            target.MultiUse = source.MultiUse;
            target.GroundSpeed = source.GroundSpeed;
            target.LightLevel = source.LightLevel;
            target.LightColor = source.LightColor;
            target.MinimapColor = source.MinimapColor;
            target.MaxReadChars = source.MaxReadChars;
            target.MaxReadWriteChars = source.MaxReadWriteChars;
            target.TradeAs = source.TradeAs;
            target.Name = source.Name;
            target.NameXml = source.NameXml;
            target.SpriteHash = source.SpriteHash;
            
            // Restore the original Server ID
            target.ID = originalServerId;
        }

        private ushort FindNextAvailableServerId()
        {
            if (this.ServerItems == null || this.ServerItems.Items == null || this.ServerItems.Items.Count == 0)
            {
                return 100; // Start from 100 if no items exist
            }

            // Find the highest existing Server ID and add 1
            ushort maxId = this.ServerItems.Items.Max(item => item.ID);
            return (ushort)(maxId + 1);
        }

        private void TypeCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (this.CurrentServerItem != null)
            {
                this.CurrentServerItem.Type = (ServerItemType)Enum.Parse(typeof(ServerItemType), this.typeCombo.SelectedValue.ToString());
            }
        }

        private void StackOrderComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (this.CurrentServerItem != null)
            {
                this.CurrentServerItem.StackOrder = (TileStackOrder)Enum.Parse(typeof(TileStackOrder), this.stackOrderComboBox.SelectedValue.ToString());
                this.CurrentServerItem.HasStackOrder = this.CurrentServerItem.StackOrder != TileStackOrder.None;
            }
        }

        private void ViewUpdateItemsListMenuItem_Click(object sender, EventArgs e)
        {
            this.ResetControls();
            this.BuildItemsListBox();
        }

        private void ViewSortItemsByIdMenuItem_Click(object sender, EventArgs e)
        {
            this.SortItemsByServerId();
            this.BuildItemsListBox();
            Trace.WriteLine("Items sorted by Server ID from View menu.");
        }

        private void FindItemButton_Click(object sender, EventArgs e)
        {
            if (this.findItemForm != null)
            {
                return;
            }

            this.findItemForm = new FindItemForm();
            this.findItemForm.MainForm = this;
            this.findItemForm.FormClosed += FindItemForm_CloseHandler;
            this.findItemForm.Show(this);
        }

        private void CandidatesButton_Click(object sender, EventArgs e)
        {
            this.candidatesDropDown.Show(this, new Point(192, 355));
        }

        private void NewItemButton_Click(object sender, EventArgs e)
        {
            this.AddNewItem();
        }

        private void DuplicateItemButton_Click(object sender, EventArgs e)
        {
            this.DuplicateItem(this.CurrentServerItem);
        }

        private void ReloadItemButton_Click(object sender, EventArgs e)
        {
            this.ReloadSelectedItem();
        }

        private void FindItemForm_CloseHandler(object sender, FormClosedEventArgs e)
        {
            this.findItemForm = null;
        }

        #endregion
    }
}
