// Copyright (c) DotSpatial Team. All rights reserved.
// Licensed under the MIT license. See License.txt file in the project root for full license information.

namespace DotSpatial.Data.Forms
{
    partial class ScrollableQuest
    {
        private System.Windows.Forms.Panel messagePanel;
        private System.Windows.Forms.Label messageLabel;
        private System.Windows.Forms.FlowLayoutPanel buttonPanel;
        private System.Windows.Forms.Button yesButton;
        private System.Windows.Forms.Button noButton;
        private System.Windows.Forms.Button cancelButton;

        /// <summary>
        /// Initializes the controls and keeps the response buttons outside the scrollable text area.
        /// </summary>
        private void InitializeComponent()
        {
            this.messagePanel = new System.Windows.Forms.Panel();
            this.messageLabel = new System.Windows.Forms.Label();
            this.buttonPanel = new System.Windows.Forms.FlowLayoutPanel();
            this.yesButton = new System.Windows.Forms.Button();
            this.noButton = new System.Windows.Forms.Button();
            this.cancelButton = new System.Windows.Forms.Button();
            this.messagePanel.SuspendLayout();
            this.buttonPanel.SuspendLayout();
            this.SuspendLayout();

            this.messagePanel.AutoScroll = true;
            this.messagePanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.messagePanel.Controls.Add(this.messageLabel);
            this.messagePanel.TabIndex = 0;

            this.messageLabel.AutoSize = true;
            this.messageLabel.Location = new System.Drawing.Point(0, 0);
            this.messageLabel.UseMnemonic = false;
            this.messageLabel.TabIndex = 0;

            this.buttonPanel.AutoSize = true;
            this.buttonPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.buttonPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.buttonPanel.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.buttonPanel.Padding = new System.Windows.Forms.Padding(4);
            this.buttonPanel.WrapContents = false;
            this.buttonPanel.Controls.Add(this.cancelButton);
            this.buttonPanel.Controls.Add(this.noButton);
            this.buttonPanel.Controls.Add(this.yesButton);

            this.yesButton.AutoSize = true;
            this.yesButton.MinimumSize = new System.Drawing.Size(75, 23);
            this.yesButton.DialogResult = System.Windows.Forms.DialogResult.Yes;
            this.yesButton.UseVisualStyleBackColor = true;
            this.yesButton.TabIndex = 1;

            this.noButton.AutoSize = true;
            this.noButton.MinimumSize = new System.Drawing.Size(75, 23);
            this.noButton.DialogResult = System.Windows.Forms.DialogResult.No;
            this.noButton.UseVisualStyleBackColor = true;
            this.noButton.TabIndex = 2;

            this.cancelButton.AutoSize = true;
            this.cancelButton.MinimumSize = new System.Drawing.Size(75, 23);
            this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.cancelButton.UseVisualStyleBackColor = true;
            this.cancelButton.TabIndex = 3;

            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(267, 55);
            this.Controls.Add(this.messagePanel);
            this.Controls.Add(this.buttonPanel);
            this.Padding = new System.Windows.Forms.Padding(8);
            this.ControlBox = false;

            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Name = "ScrollableQuest";
            this.messagePanel.ResumeLayout(false);
            this.messagePanel.PerformLayout();
            this.buttonPanel.ResumeLayout(false);
            this.buttonPanel.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
