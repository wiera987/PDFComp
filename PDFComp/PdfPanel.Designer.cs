namespace PDFComp
{
    partial class PdfPanel
    {
        /// <summary> 
        /// 必要なデザイナー変数です。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// 使用中のリソースをすべてクリーンアップします。
        /// </summary>
        /// <param name="disposing">マネージド リソースを破棄する場合は true を指定し、その他の場合は false を指定します。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region コンポーネント デザイナーで生成されたコード

        /// <summary> 
        /// デザイナー サポートに必要なメソッドです。このメソッドの内容を 
        /// コード エディターで変更しないでください。
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(PdfPanel));
            this.toolStrip1 = new System.Windows.Forms.ToolStrip();
            this.toolStripButtonBrowse = new System.Windows.Forms.ToolStripButton();
            this.toolStripTextBoxFile = new System.Windows.Forms.ToolStripTextBox();
            this.toolStripLabelSourceStatus = new System.Windows.Forms.ToolStripLabel();
            this.toolStripButtonNextPage = new System.Windows.Forms.ToolStripButton();
            this.toolStripButtonPrevPage = new System.Windows.Forms.ToolStripButton();
            this.toolStripLabelPages = new System.Windows.Forms.ToolStripLabel();
            this.toolStripLabelPer = new System.Windows.Forms.ToolStripLabel();
            this.toolStripLabelPage = new System.Windows.Forms.ToolStripLabel();
            this.toolStripTextBoxPageInput = new System.Windows.Forms.ToolStripTextBox();
            this.toolStripSeparator1 = new System.Windows.Forms.ToolStripSeparator();
            this.toolStripButtonHistoryForward = new System.Windows.Forms.ToolStripButton();
            this.toolStripButtonHistoryBack = new System.Windows.Forms.ToolStripButton();
            this.sourceErrorBar = new System.Windows.Forms.TableLayoutPanel();
            this.labelSourceError = new System.Windows.Forms.Label();
            this.linkLabelSourceErrorDetails = new System.Windows.Forms.LinkLabel();
            this.buttonSourceErrorClose = new System.Windows.Forms.Button();
            this.pdfViewer = new PdfiumViewer.PdfViewer();
            this.contextMenuStripPdf = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.clearMarkersToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.clearAllMarkersToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.clearDocumentMarkerToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.copyTextToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.selectAllToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.timerPageData = new System.Windows.Forms.Timer(this.components);
            this.toolStrip1.SuspendLayout();
            this.sourceErrorBar.SuspendLayout();
            this.contextMenuStripPdf.SuspendLayout();
            this.SuspendLayout();
            // 
            // toolStrip1
            // 
            this.toolStrip1.ImageScalingSize = new System.Drawing.Size(20, 20);
            this.toolStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripButtonBrowse,
            this.toolStripTextBoxFile,
            this.toolStripLabelSourceStatus,
            this.toolStripButtonNextPage,
            this.toolStripButtonPrevPage,
            this.toolStripLabelPages,
            this.toolStripLabelPer,
            this.toolStripLabelPage,
            this.toolStripTextBoxPageInput,
            this.toolStripSeparator1,
            this.toolStripButtonHistoryForward,
            this.toolStripButtonHistoryBack});
            this.toolStrip1.Location = new System.Drawing.Point(0, 0);
            this.toolStrip1.Name = "toolStrip1";
            this.toolStrip1.Size = new System.Drawing.Size(600, 27);
            this.toolStrip1.TabIndex = 0;
            this.toolStrip1.Text = "toolStrip1";
            // 
            // toolStripButtonBrowse
            // 
            this.toolStripButtonBrowse.BackColor = System.Drawing.SystemColors.ControlLight;
            this.toolStripButtonBrowse.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.toolStripButtonBrowse.Image = ((System.Drawing.Image)(resources.GetObject("toolStripButtonBrowse.Image")));
            this.toolStripButtonBrowse.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.toolStripButtonBrowse.Name = "toolStripButtonBrowse";
            this.toolStripButtonBrowse.Size = new System.Drawing.Size(58, 24);
            this.toolStripButtonBrowse.Text = "Browse...";
            this.toolStripButtonBrowse.ToolTipText = "Select a PDF file.";
            this.toolStripButtonBrowse.Click += new System.EventHandler(this.ToolStripButtonBrowse_Click);
            // 
            // toolStripTextBoxFile
            // 
            this.toolStripTextBoxFile.AccessibleName = "PDF path or URL";
            this.toolStripTextBoxFile.Font = new System.Drawing.Font("Yu Gothic UI", 9F);
            this.toolStripTextBoxFile.Margin = new System.Windows.Forms.Padding(1, 0, 4, 0);
            this.toolStripTextBoxFile.Name = "toolStripTextBoxFile";
            this.toolStripTextBoxFile.Size = new System.Drawing.Size(280, 27);
            this.toolStripTextBoxFile.KeyDown += new System.Windows.Forms.KeyEventHandler(this.ToolStripTextBoxFile_KeyDown);
            this.toolStripTextBoxFile.TextChanged += new System.EventHandler(this.ToolStripTextBoxFile_TextChanged);
            // 
            // toolStripLabelSourceStatus
            // 
            this.toolStripLabelSourceStatus.Name = "toolStripLabelSourceStatus";
            this.toolStripLabelSourceStatus.Size = new System.Drawing.Size(0, 24);
            this.toolStripLabelSourceStatus.Visible = false;
            // 
            // toolStripButtonNextPage
            // 
            this.toolStripButtonNextPage.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.toolStripButtonNextPage.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.toolStripButtonNextPage.Image = ((System.Drawing.Image)(resources.GetObject("toolStripButtonNextPage.Image")));
            this.toolStripButtonNextPage.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.toolStripButtonNextPage.Name = "toolStripButtonNextPage";
            this.toolStripButtonNextPage.Size = new System.Drawing.Size(23, 24);
            this.toolStripButtonNextPage.Text = ">";
            this.toolStripButtonNextPage.ToolTipText = "Next Page";
            this.toolStripButtonNextPage.Click += new System.EventHandler(this.ToolStripButtonNextPage_Click);
            // 
            // toolStripButtonPrevPage
            // 
            this.toolStripButtonPrevPage.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.toolStripButtonPrevPage.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.toolStripButtonPrevPage.Image = ((System.Drawing.Image)(resources.GetObject("toolStripButtonPrevPage.Image")));
            this.toolStripButtonPrevPage.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.toolStripButtonPrevPage.Name = "toolStripButtonPrevPage";
            this.toolStripButtonPrevPage.Size = new System.Drawing.Size(23, 24);
            this.toolStripButtonPrevPage.Text = "<";
            this.toolStripButtonPrevPage.ToolTipText = "Prev Page";
            this.toolStripButtonPrevPage.Click += new System.EventHandler(this.ToolStripButtonPrevPage_Click);
            // 
            // toolStripLabelPages
            // 
            this.toolStripLabelPages.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.toolStripLabelPages.Name = "toolStripLabelPages";
            this.toolStripLabelPages.Size = new System.Drawing.Size(38, 24);
            this.toolStripLabelPages.Text = "Pages";
            // 
            // toolStripLabelPer
            // 
            this.toolStripLabelPer.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.toolStripLabelPer.Name = "toolStripLabelPer";
            this.toolStripLabelPer.Size = new System.Drawing.Size(12, 24);
            this.toolStripLabelPer.Text = "/";
            this.toolStripLabelPer.Click += new System.EventHandler(this.toolStripLabelPage_Click);
            // 
            // toolStripLabelPage
            // 
            this.toolStripLabelPage.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.toolStripLabelPage.Name = "toolStripLabelPage";
            this.toolStripLabelPage.Size = new System.Drawing.Size(33, 24);
            this.toolStripLabelPage.Text = "page";
            this.toolStripLabelPage.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.toolStripLabelPage.Click += new System.EventHandler(this.toolStripLabelPage_Click);
            // 
            // toolStripTextBoxPageInput
            // 
            this.toolStripTextBoxPageInput.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.toolStripTextBoxPageInput.Font = new System.Drawing.Font("Yu Gothic UI", 9F);
            this.toolStripTextBoxPageInput.Name = "toolStripTextBoxPageInput";
            this.toolStripTextBoxPageInput.Size = new System.Drawing.Size(50, 27);
            this.toolStripTextBoxPageInput.TextBoxTextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.toolStripTextBoxPageInput.Visible = false;
            this.toolStripTextBoxPageInput.Leave += new System.EventHandler(this.toolStripTextBoxPageInput_Leave);
            this.toolStripTextBoxPageInput.KeyDown += new System.Windows.Forms.KeyEventHandler(this.toolStripTextBoxPageInput_KeyDown);
            // 
            // toolStripSeparator1
            // 
            this.toolStripSeparator1.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.toolStripSeparator1.Name = "toolStripSeparator1";
            this.toolStripSeparator1.Size = new System.Drawing.Size(6, 27);
            // 
            // toolStripButtonHistoryForward
            // 
            this.toolStripButtonHistoryForward.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.toolStripButtonHistoryForward.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.toolStripButtonHistoryForward.Image = ((System.Drawing.Image)(resources.GetObject("toolStripButtonHistoryForward.Image")));
            this.toolStripButtonHistoryForward.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.toolStripButtonHistoryForward.Name = "toolStripButtonHistoryForward";
            this.toolStripButtonHistoryForward.Overflow = System.Windows.Forms.ToolStripItemOverflow.Never;
            this.toolStripButtonHistoryForward.Size = new System.Drawing.Size(24, 24);
            this.toolStripButtonHistoryForward.Text = "HistoryForward";
            this.toolStripButtonHistoryForward.ToolTipText = "Forward in View History";
            // 
            // toolStripButtonHistoryBack
            // 
            this.toolStripButtonHistoryBack.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.toolStripButtonHistoryBack.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            this.toolStripButtonHistoryBack.Image = ((System.Drawing.Image)(resources.GetObject("toolStripButtonHistoryBack.Image")));
            this.toolStripButtonHistoryBack.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.toolStripButtonHistoryBack.Name = "toolStripButtonHistoryBack";
            this.toolStripButtonHistoryBack.Overflow = System.Windows.Forms.ToolStripItemOverflow.Never;
            this.toolStripButtonHistoryBack.Size = new System.Drawing.Size(24, 24);
            this.toolStripButtonHistoryBack.Text = "HistoryBack";
            this.toolStripButtonHistoryBack.ToolTipText = "Back in View History";
            // 
            // sourceErrorBar
            // 
            this.sourceErrorBar.AutoSize = true;
            this.sourceErrorBar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.sourceErrorBar.BackColor = System.Drawing.SystemColors.Info;
            this.sourceErrorBar.ColumnCount = 3;
            this.sourceErrorBar.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.sourceErrorBar.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.sourceErrorBar.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.sourceErrorBar.Controls.Add(this.labelSourceError, 0, 0);
            this.sourceErrorBar.Controls.Add(this.linkLabelSourceErrorDetails, 1, 0);
            this.sourceErrorBar.Controls.Add(this.buttonSourceErrorClose, 2, 0);
            this.sourceErrorBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.sourceErrorBar.Location = new System.Drawing.Point(0, 27);
            this.sourceErrorBar.Name = "sourceErrorBar";
            this.sourceErrorBar.Padding = new System.Windows.Forms.Padding(6, 3, 3, 3);
            this.sourceErrorBar.RowCount = 1;
            this.sourceErrorBar.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.sourceErrorBar.Size = new System.Drawing.Size(600, 29);
            this.sourceErrorBar.TabIndex = 1;
            this.sourceErrorBar.Visible = false;
            // 
            // labelSourceError
            // 
            this.labelSourceError.AccessibleRole = System.Windows.Forms.AccessibleRole.Alert;
            this.labelSourceError.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.labelSourceError.AutoSize = true;
            this.labelSourceError.ForeColor = System.Drawing.SystemColors.InfoText;
            this.labelSourceError.Location = new System.Drawing.Point(9, 8);
            this.labelSourceError.Name = "labelSourceError";
            this.labelSourceError.Size = new System.Drawing.Size(512, 12);
            this.labelSourceError.TabIndex = 0;
            this.labelSourceError.Text = "Unable to load the PDF.";
            this.labelSourceError.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // linkLabelSourceErrorDetails
            // 
            this.linkLabelSourceErrorDetails.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.linkLabelSourceErrorDetails.AutoSize = true;
            this.linkLabelSourceErrorDetails.Location = new System.Drawing.Point(527, 8);
            this.linkLabelSourceErrorDetails.Name = "linkLabelSourceErrorDetails";
            this.linkLabelSourceErrorDetails.Size = new System.Drawing.Size(41, 12);
            this.linkLabelSourceErrorDetails.TabIndex = 1;
            this.linkLabelSourceErrorDetails.TabStop = true;
            this.linkLabelSourceErrorDetails.Text = "Details";
            this.linkLabelSourceErrorDetails.Click += new System.EventHandler(this.SourceErrorDetails_Click);
            // 
            // buttonSourceErrorClose
            // 
            this.buttonSourceErrorClose.AccessibleName = "Close error notification";
            this.buttonSourceErrorClose.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.buttonSourceErrorClose.FlatAppearance.BorderSize = 0;
            this.buttonSourceErrorClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonSourceErrorClose.Location = new System.Drawing.Point(574, 3);
            this.buttonSourceErrorClose.Margin = new System.Windows.Forms.Padding(3, 0, 0, 0);
            this.buttonSourceErrorClose.Name = "buttonSourceErrorClose";
            this.buttonSourceErrorClose.Size = new System.Drawing.Size(23, 23);
            this.buttonSourceErrorClose.TabIndex = 2;
            this.buttonSourceErrorClose.Text = "×";
            this.buttonSourceErrorClose.UseVisualStyleBackColor = true;
            this.buttonSourceErrorClose.Click += new System.EventHandler(this.SourceErrorClose_Click);
            // 
            // pdfViewer
            // 
            this.pdfViewer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pdfViewer.Location = new System.Drawing.Point(0, 56);
            this.pdfViewer.Name = "pdfViewer";
            this.pdfViewer.ShowBookmarks = false;
            this.pdfViewer.ShowToolbar = false;
            this.pdfViewer.Size = new System.Drawing.Size(600, 559);
            this.pdfViewer.TabIndex = 2;
            // 
            // contextMenuStripPdf
            // 
            this.contextMenuStripPdf.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.clearMarkersToolStripMenuItem,
            this.clearAllMarkersToolStripMenuItem,
            this.copyTextToolStripMenuItem,
            this.selectAllToolStripMenuItem});
            this.contextMenuStripPdf.Name = "contextMenuStripPdf";
            this.contextMenuStripPdf.ShowImageMargin = false;
            this.contextMenuStripPdf.Size = new System.Drawing.Size(150, 92);
            this.contextMenuStripPdf.Opening += new System.ComponentModel.CancelEventHandler(this.ContextMenuStripPdf_Opening);
            // 
            // clearMarkersToolStripMenuItem
            // 
            this.clearMarkersToolStripMenuItem.Name = "clearMarkersToolStripMenuItem";
            this.clearMarkersToolStripMenuItem.Size = new System.Drawing.Size(149, 22);
            this.clearMarkersToolStripMenuItem.Text = "Clear Page Markers";
            this.clearMarkersToolStripMenuItem.Click += new System.EventHandler(this.ClearMarkersToolStripMenuItem_Click);
            // 
            // clearAllMarkersToolStripMenuItem
            // 
            this.clearAllMarkersToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.clearDocumentMarkerToolStripMenuItem});
            this.clearAllMarkersToolStripMenuItem.Name = "clearAllMarkersToolStripMenuItem";
            this.clearAllMarkersToolStripMenuItem.Size = new System.Drawing.Size(149, 22);
            this.clearAllMarkersToolStripMenuItem.Text = "Clear All Markers";
            // 
            // clearDocumentMarkerToolStripMenuItem
            // 
            this.clearDocumentMarkerToolStripMenuItem.Name = "clearDocumentMarkerToolStripMenuItem";
            this.clearDocumentMarkerToolStripMenuItem.Size = new System.Drawing.Size(153, 22);
            this.clearDocumentMarkerToolStripMenuItem.Text = "This Document";
            this.clearDocumentMarkerToolStripMenuItem.ToolTipText = "This action cannot be undone.";
            this.clearDocumentMarkerToolStripMenuItem.Click += new System.EventHandler(this.clearBookMarkerToolStripMenuItem_Click);
            // 
            // copyTextToolStripMenuItem
            // 
            this.copyTextToolStripMenuItem.Name = "copyTextToolStripMenuItem";
            this.copyTextToolStripMenuItem.Size = new System.Drawing.Size(149, 22);
            this.copyTextToolStripMenuItem.Text = "Copy Text";
            this.copyTextToolStripMenuItem.Click += new System.EventHandler(this.CopyTextToolStripMenuItem_Click);
            // 
            // selectAllToolStripMenuItem
            // 
            this.selectAllToolStripMenuItem.Name = "selectAllToolStripMenuItem";
            this.selectAllToolStripMenuItem.Size = new System.Drawing.Size(149, 22);
            this.selectAllToolStripMenuItem.Text = "Select All";
            this.selectAllToolStripMenuItem.Click += new System.EventHandler(this.SelectAllToolStripMenuItem_Click);
            // 
            // timerPageData
            // 
            this.timerPageData.Interval = 10;
            this.timerPageData.Tick += new System.EventHandler(this.timerPageData_Tick);
            // 
            // PdfPanel
            // 
            this.AllowDrop = true;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.pdfViewer);
            this.Controls.Add(this.sourceErrorBar);
            this.Controls.Add(this.toolStrip1);
            this.Name = "PdfPanel";
            this.Size = new System.Drawing.Size(600, 615);
            this.DragDrop += new System.Windows.Forms.DragEventHandler(this.PdfPanel_DragDrop);
            this.DragEnter += new System.Windows.Forms.DragEventHandler(this.PdfPanel_DragEnter);
            this.Enter += new System.EventHandler(this.PdfPanel_Enter);
            this.toolStrip1.ResumeLayout(false);
            this.toolStrip1.PerformLayout();
            this.sourceErrorBar.ResumeLayout(false);
            this.sourceErrorBar.PerformLayout();
            this.contextMenuStripPdf.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.ToolStrip toolStrip1;
        private System.Windows.Forms.ToolStripLabel toolStripLabelPage;
        private System.Windows.Forms.ToolStripLabel toolStripLabelPer;
        private System.Windows.Forms.ToolStripLabel toolStripLabelPages;
        private System.Windows.Forms.ToolStripLabel toolStripLabelSourceStatus;
        private System.Windows.Forms.TableLayoutPanel sourceErrorBar;
        private System.Windows.Forms.Label labelSourceError;
        private System.Windows.Forms.LinkLabel linkLabelSourceErrorDetails;
        private System.Windows.Forms.Button buttonSourceErrorClose;
        public PdfiumViewer.PdfViewer pdfViewer;
        public System.Windows.Forms.ToolStripButton toolStripButtonBrowse;
        private System.Windows.Forms.ContextMenuStrip contextMenuStripPdf;
        private System.Windows.Forms.ToolStripMenuItem clearMarkersToolStripMenuItem;
        public System.Windows.Forms.ToolStripButton toolStripButtonNextPage;
        public System.Windows.Forms.ToolStripButton toolStripButtonPrevPage;
        private System.Windows.Forms.ToolStripMenuItem copyTextToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem selectAllToolStripMenuItem;
        private System.Windows.Forms.Timer timerPageData;
        public System.Windows.Forms.ToolStripTextBox toolStripTextBoxFile;
        public System.Windows.Forms.ToolStripTextBox toolStripTextBoxPageInput;
        private System.Windows.Forms.ToolStripMenuItem clearAllMarkersToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem clearDocumentMarkerToolStripMenuItem;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator1;
        private System.Windows.Forms.ToolStripButton toolStripButtonHistoryBack;
        private System.Windows.Forms.ToolStripButton toolStripButtonHistoryForward;
    }
}
