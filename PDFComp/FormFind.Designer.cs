namespace PDFComp
{
    partial class FormFind
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormFind));
            this.buttonNext1 = new System.Windows.Forms.Button();
            this.buttonNext2 = new System.Windows.Forms.Button();
            this.checkBoxMatchCase = new System.Windows.Forms.CheckBox();
            this.checkBoxMatchWholeWord = new System.Windows.Forms.CheckBox();
            this.checkBoxHighlightAll = new System.Windows.Forms.CheckBox();
            this.comboBoxFind = new System.Windows.Forms.ComboBox();
            this.layoutSearch = new System.Windows.Forms.TableLayoutPanel();
            this.layoutSearchButtons = new System.Windows.Forms.TableLayoutPanel();
            this.layoutSearch.SuspendLayout();
            this.layoutSearchButtons.SuspendLayout();
            this.SuspendLayout();
            // 
            // buttonNext1
            // 
            this.buttonNext1.AutoSize = true;
            this.buttonNext1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.buttonNext1.Image = ((System.Drawing.Image)(resources.GetObject("buttonNext1.Image")));
            this.buttonNext1.Location = new System.Drawing.Point(0, 3);
            this.buttonNext1.Margin = new System.Windows.Forms.Padding(0, 3, 0, 2);
            this.buttonNext1.MinimumSize = new System.Drawing.Size(130, 27);
            this.buttonNext1.Name = "buttonNext1";
            this.buttonNext1.Size = new System.Drawing.Size(130, 27);
            this.buttonNext1.TabIndex = 1;
            this.buttonNext1.Text = "Find Next (F3)";
            this.buttonNext1.TextImageRelation = System.Windows.Forms.TextImageRelation.TextBeforeImage;
            this.buttonNext1.UseCompatibleTextRendering = true;
            this.buttonNext1.UseVisualStyleBackColor = true;
            this.buttonNext1.Click += new System.EventHandler(this.ButtonNext1_Click);
            // 
            // buttonNext2
            // 
            this.buttonNext2.AutoSize = true;
            this.buttonNext2.Dock = System.Windows.Forms.DockStyle.Fill;
            this.buttonNext2.Image = ((System.Drawing.Image)(resources.GetObject("buttonNext2.Image")));
            this.buttonNext2.Location = new System.Drawing.Point(136, 3);
            this.buttonNext2.Margin = new System.Windows.Forms.Padding(0, 3, 0, 2);
            this.buttonNext2.MinimumSize = new System.Drawing.Size(130, 27);
            this.buttonNext2.Name = "buttonNext2";
            this.buttonNext2.Size = new System.Drawing.Size(130, 27);
            this.buttonNext2.TabIndex = 2;
            this.buttonNext2.Text = "Find Next (F4)";
            this.buttonNext2.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
            this.buttonNext2.UseVisualStyleBackColor = true;
            this.buttonNext2.Click += new System.EventHandler(this.ButtonNext2_Click);
            // 
            // checkBoxMatchCase
            // 
            this.checkBoxMatchCase.AutoSize = true;
            this.checkBoxMatchCase.Location = new System.Drawing.Point(0, 27);
            this.checkBoxMatchCase.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this.checkBoxMatchCase.Name = "checkBoxMatchCase";
            this.checkBoxMatchCase.Size = new System.Drawing.Size(83, 16);
            this.checkBoxMatchCase.TabIndex = 3;
            this.checkBoxMatchCase.Text = "Match case";
            this.checkBoxMatchCase.UseVisualStyleBackColor = true;
            this.checkBoxMatchCase.CheckedChanged += new System.EventHandler(this.CheckBoxMatchCase_CheckedChanged);
            // 
            // checkBoxMatchWholeWord
            // 
            this.checkBoxMatchWholeWord.AutoSize = true;
            this.checkBoxMatchWholeWord.Location = new System.Drawing.Point(0, 47);
            this.checkBoxMatchWholeWord.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this.checkBoxMatchWholeWord.Name = "checkBoxMatchWholeWord";
            this.checkBoxMatchWholeWord.Size = new System.Drawing.Size(116, 16);
            this.checkBoxMatchWholeWord.TabIndex = 4;
            this.checkBoxMatchWholeWord.Text = "Match whole word";
            this.checkBoxMatchWholeWord.UseVisualStyleBackColor = true;
            this.checkBoxMatchWholeWord.CheckedChanged += new System.EventHandler(this.CheckBoxMatchWholeWord_CheckedChanged);
            // 
            // checkBoxHighlightAll
            // 
            this.checkBoxHighlightAll.AutoSize = true;
            this.checkBoxHighlightAll.Checked = true;
            this.checkBoxHighlightAll.CheckState = System.Windows.Forms.CheckState.Checked;
            this.checkBoxHighlightAll.Location = new System.Drawing.Point(0, 67);
            this.checkBoxHighlightAll.Margin = new System.Windows.Forms.Padding(0, 0, 0, 7);
            this.checkBoxHighlightAll.Name = "checkBoxHighlightAll";
            this.checkBoxHighlightAll.Size = new System.Drawing.Size(132, 16);
            this.checkBoxHighlightAll.TabIndex = 5;
            this.checkBoxHighlightAll.Text = "Highlight all matches";
            this.checkBoxHighlightAll.UseVisualStyleBackColor = true;
            this.checkBoxHighlightAll.CheckedChanged += new System.EventHandler(this.CheckBoxHighlightAll_CheckedChanged);
            // 
            // comboBoxFind
            // 
            this.comboBoxFind.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.comboBoxFind.FormattingEnabled = true;
            this.comboBoxFind.Location = new System.Drawing.Point(0, 0);
            this.comboBoxFind.Margin = new System.Windows.Forms.Padding(0, 0, 9, 7);
            this.comboBoxFind.MaxDropDownItems = 20;
            this.comboBoxFind.MinimumSize = new System.Drawing.Size(351, 0);
            this.comboBoxFind.Name = "comboBoxFind";
            this.comboBoxFind.Size = new System.Drawing.Size(351, 20);
            this.comboBoxFind.TabIndex = 6;
            this.comboBoxFind.TextChanged += new System.EventHandler(this.ComboBoxFind_TextChanged);
            // 
            // layoutSearch
            // 
            this.layoutSearch.AutoSize = true;
            this.layoutSearch.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.layoutSearch.ColumnCount = 1;
            this.layoutSearch.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.layoutSearch.Controls.Add(this.comboBoxFind, 0, 0);
            this.layoutSearch.Controls.Add(this.checkBoxMatchCase, 0, 1);
            this.layoutSearch.Controls.Add(this.checkBoxMatchWholeWord, 0, 2);
            this.layoutSearch.Controls.Add(this.checkBoxHighlightAll, 0, 3);
            this.layoutSearch.Controls.Add(this.layoutSearchButtons, 0, 4);
            this.layoutSearch.Dock = System.Windows.Forms.DockStyle.Top;
            this.layoutSearch.Location = new System.Drawing.Point(29, 13);
            this.layoutSearch.Name = "layoutSearch";
            this.layoutSearch.RowCount = 5;
            this.layoutSearch.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layoutSearch.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layoutSearch.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layoutSearch.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layoutSearch.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layoutSearch.Size = new System.Drawing.Size(360, 122);
            this.layoutSearch.TabIndex = 0;
            // 
            // layoutSearchButtons
            // 
            this.layoutSearchButtons.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.layoutSearchButtons.AutoSize = true;
            this.layoutSearchButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.layoutSearchButtons.ColumnCount = 3;
            this.layoutSearchButtons.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.layoutSearchButtons.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 6F));
            this.layoutSearchButtons.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.layoutSearchButtons.Controls.Add(this.buttonNext1, 0, 0);
            this.layoutSearchButtons.Controls.Add(this.buttonNext2, 2, 0);
            this.layoutSearchButtons.Location = new System.Drawing.Point(94, 90);
            this.layoutSearchButtons.Margin = new System.Windows.Forms.Padding(0);
            this.layoutSearchButtons.Name = "layoutSearchButtons";
            this.layoutSearchButtons.RowCount = 1;
            this.layoutSearchButtons.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layoutSearchButtons.Size = new System.Drawing.Size(266, 32);
            this.layoutSearchButtons.TabIndex = 1;
            // 
            // FormFind
            // 
            this.AcceptButton = this.buttonNext1;
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(399, 145);
            this.Controls.Add(this.layoutSearch);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.KeyPreview = true;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormFind";
            this.Padding = new System.Windows.Forms.Padding(29, 13, 10, 10);
            this.ShowIcon = false;
            this.Text = "Find";
            this.Activated += new System.EventHandler(this.FormFind_Activated);
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.FormFind_FormClosing);
            this.KeyDown += new System.Windows.Forms.KeyEventHandler(this.FormFind_KeyDown);
            this.layoutSearch.ResumeLayout(false);
            this.layoutSearch.PerformLayout();
            this.layoutSearchButtons.ResumeLayout(false);
            this.layoutSearchButtons.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.Button buttonNext1;
        private System.Windows.Forms.Button buttonNext2;
        private System.Windows.Forms.CheckBox checkBoxMatchCase;
        private System.Windows.Forms.CheckBox checkBoxMatchWholeWord;
        private System.Windows.Forms.CheckBox checkBoxHighlightAll;
        private System.Windows.Forms.ComboBox comboBoxFind;
        private System.Windows.Forms.TableLayoutPanel layoutSearch;
        private System.Windows.Forms.TableLayoutPanel layoutSearchButtons;
    }
}