using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace PDFComp
{
    [System.ComponentModel.DesignerCategory("Code")]
    internal class DesignerBlockerRecentComparisons { }

    public partial class FormMain
    {
        private readonly RecentComparisonHistory recentComparisons = new RecentComparisonHistory(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PDFComp", "RecentComparisons.xml"));
        private readonly RecentComparisonMenuItem[] recentComparisonItems = new RecentComparisonMenuItem[RecentComparisonHistory.Capacity];
        private readonly ToolStripMenuItem recentFilesPlaceholder = new ToolStripMenuItem
        {
            Name = "recentFilesPlaceholder",
            Text = "Recent Files",
            Enabled = false,
            AutoToolTip = false
        };

        private void InitializeRecentComparisons()
        {
            var items = fileToolStripMenuItem.DropDownItems;
            int index = items.IndexOf(exitToolStripMenuItem);
            items.Insert(index++, new ToolStripSeparator());
            items.Insert(index++, recentFilesPlaceholder);
            for (int i = 0; i < recentComparisonItems.Length; i++)
            {
                var item = new RecentComparisonMenuItem(DeleteRecentComparison_Click) { Available = false, AutoToolTip = false };
                item.Click += OpenRecentComparison_Click;
                item.MouseUp += RecentComparison_MouseUp;
                recentComparisonItems[i] = item;
                items.Insert(index++, item);
            }
            items.Insert(index, new ToolStripSeparator());

            fileToolStripMenuItem.DropDown.ShowItemToolTips = true;
            fileToolStripMenuItem.DropDownOpening += (sender, args) => PopulateRecentComparisons();
            fileToolStripMenuItem.DropDownClosed += (sender, args) =>
            {
                foreach (var item in recentComparisonItems)
                {
                    item.DismissHoverToolTip();
                }
            };
        }

        private void RecordRecentComparison()
        {
            recentComparisons.Record(pdfPanel1.OpenedPdfAddress, pdfPanel2.OpenedPdfAddress);
        }

        // Refresh on each opening so changes made in another window are visible here.
        private void PopulateRecentComparisons()
        {
            var pairs = recentComparisons.Read();
            recentFilesPlaceholder.Available = pairs.Count == 0;
            for (int i = 0; i < recentComparisonItems.Length; i++)
            {
                var item = recentComparisonItems[i];
                var pair = i < pairs.Count ? pairs[i] : null;
                item.Tag = pair;
                item.Available = pair != null;
                if (pair == null)
                {
                    continue;
                }

                string label = GetRecentComparisonFileName(pair.Left) + " / " + GetRecentComparisonFileName(pair.Right);
                item.Text = label.Replace("&", "&&");
                item.AccessibleName = label;
                item.ToolTipText = pair.Left + Environment.NewLine + pair.Right;
                item.AccessibleDescription = item.ToolTipText;
            }
        }

        private static string GetRecentComparisonFileName(string address)
        {
            var uri = new Uri(address);
            if (uri.IsFile)
            {
                return Path.GetFileName(address);
            }

            // URL query strings and fragments can contain parameters unrelated to the displayed name.
            string path = uri.AbsolutePath.TrimEnd('/');
            if (path.Length == 0)
            {
                return uri.Host;
            }

            string name = Uri.UnescapeDataString(path.Substring(path.LastIndexOf('/') + 1));
            return new string(name.Select(character => char.IsControl(character) ? ' ' : character).ToArray());
        }

        private async void OpenRecentComparison_Click(object sender, EventArgs e)
        {
            if (((ToolStripMenuItem)sender).Tag is RecentComparison pair)
            {
                // The row can be clicked while its Delete submenu is still open.
                fileToolStripMenuItem.HideDropDown();
                await OpenFilesAsync(new[] { pair.Left, pair.Right });
            }
        }

        private void RecentComparison_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right || !fileToolStripMenuItem.DropDown.Visible ||
                !(sender is RecentComparisonMenuItem item) || !(item.Tag is RecentComparison))
            {
                return;
            }

            recentComparisonItems.FirstOrDefault(row => row.DropDown.Visible)?.HideDropDown();
            item.ShowDeleteMenu();
        }

        private void DeleteRecentComparison_Click(object sender, EventArgs e)
        {
            if (!(sender is ToolStripMenuItem deleteItem) || !(deleteItem.OwnerItem?.Tag is RecentComparison pair))
            {
                return;
            }

            if (recentComparisons.TryRemove(pair))
            {
                PopulateRecentComparisons();
                return;
            }

            MessageBox.Show(this, UiLanguages.Text("Main.DeleteRecentComparisonFailed", "Could not remove this entry from history."),
                UiLanguages.Text("Common.Error", "Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private sealed class RecentComparisonMenuItem : ToolStripMenuItem
        {
            private readonly ToolStripMenuItem deleteItem;

            internal RecentComparisonMenuItem(EventHandler deleteClick)
            {
                // A hidden child leaves the history row as a command until the submenu is requested.
                deleteItem = new ToolStripMenuItem("Remove from history") { Name = "deleteRecentComparisonMenuItem", Available = false };
                deleteItem.Click += deleteClick;
                DropDownItems.Add(deleteItem);
                ((ToolStripDropDownMenu)DropDown).ShowImageMargin = false;
                DropDownClosed += (sender, args) => deleteItem.Available = false;
            }

            internal void ShowDeleteMenu()
            {
                DismissHoverToolTip();
                deleteItem.Available = true;
                ShowDropDown();
            }

            // Closing the menu can leave a hover tooltip visible until its display timeout.
            internal void DismissHoverToolTip()
            {
                OnMouseLeave(EventArgs.Empty);
            }
        }
    }
}
