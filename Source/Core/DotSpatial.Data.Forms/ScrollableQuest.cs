// Copyright (c) DotSpatial Team. All rights reserved.
// Licensed under the MIT license. See License.txt file in the project root for full license information.

using System;
using System.Drawing;
using System.Windows.Forms;

namespace DotSpatial.Data.Forms
{
    /// <summary>
    /// Displays a question or message in a dialog with a scrollable text area.
    /// The response buttons remain visible regardless of the message length.
    /// </summary>
    public partial class ScrollableQuest : Form
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ScrollableQuest"/> class.
        /// </summary>
        /// <param name="message">The question or message to display.</param>
        /// <param name="title">The title of the dialog.</param>
        /// <param name="withCancel">Whether to display the Cancel button.</param>
        /// <param name="yesText">The affirmative button caption; null uses the default caption.</param>
        /// <param name="noText">The negative button caption; null uses the default caption.</param>
        /// <param name="withNoButton">Whether to display the negative button.</param>
        public ScrollableQuest(string message, string title, bool withCancel = false, string yesText = null, string noText = null, bool withNoButton = true)
        {
            InitializeComponent();

            Text = title;
            messageLabel.Text = message;
            messageLabel.UseMnemonic = false;
            yesButton.Text = yesText ?? DataFormsMessageStrings.ScrollableQuest_Yes;
            noButton.Text = noText ?? DataFormsMessageStrings.ScrollableQuest_No;
            cancelButton.Text = DataFormsMessageStrings.ScrollableQuest_Cancel;
            AcceptButton = yesButton;

            if (!withNoButton)
            {
                buttonPanel.Controls.Remove(noButton);
            }

            if (!withCancel)
            {
                buttonPanel.Controls.Remove(cancelButton);
            }

            if (withCancel)
            {
                CancelButton = cancelButton;
            }
        }

        /// <summary>
        /// Displays a modal message with an OK button and a scrollable text area.
        /// </summary>
        /// <param name="message">The message to display.</param>
        /// <param name="title">The title of the dialog.</param>
        /// <param name="owner">The optional owner of the dialog.</param>
        public static void Show(string message, string title, IWin32Window owner = null)
        {
            using (ScrollableQuest dialog = new ScrollableQuest(message, title, yesText: DataFormsMessageStrings.ScrollableQuest_OK, withNoButton: false))
            {
                dialog.yesButton.DialogResult = DialogResult.OK;
                dialog.CancelButton = dialog.yesButton;
                if (owner == null)
                {
                    _ = dialog.ShowDialog();
                }
                else
                {
                    _ = dialog.ShowDialog(owner);
                }
            }
        }

        /// <summary>
        /// Displays the accumulated file-loading errors in a single dialog.
        /// </summary>
        /// <param name="errors">The error messages, including file names where available.</param>
        /// <param name="owner">The optional owner of the dialog.</param>
        public static void ShowLoadErrors(System.Collections.Generic.IList<string> errors, IWin32Window owner = null)
        {
            if (errors == null || errors.Count == 0)
            {
                return;
            }

            string title = DataFormsMessageStrings.ScrollableQuest_LoadErrors;
            string message = DataFormsMessageStrings.ScrollableQuest_LoadErrorsHeading + Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine + Environment.NewLine, errors);
            Show(message, title, owner);
        }

        /// <summary>
        /// Limits the initial dialog size to the working area of the monitor on which it is displayed.
        /// </summary>
        /// <param name="e">The event data.</param>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Rectangle workingArea = Screen.FromControl(Owner ?? this).WorkingArea;

            // Measure the label and the visible buttons before limiting the dialog size.
            Size messageSize = messageLabel.GetPreferredSize(Size.Empty);
            Size buttonSize = buttonPanel.GetPreferredSize(Size.Empty);
            int maxWidth = Math.Max(1, workingArea.Width - 40);
            int maxHeight = Math.Max(1, workingArea.Height - 40);
            int frameWidth = Width - ClientSize.Width;
            int frameHeight = Height - ClientSize.Height;

            int contentWidth = Math.Max(messageSize.Width, buttonSize.Width);
            int contentHeight = messageSize.Height + buttonSize.Height;

            // Reserve room for scrollbars when the preferred content exceeds the screen.
            if (contentHeight + Padding.Vertical + frameHeight > maxHeight)
            {
                contentWidth += SystemInformation.VerticalScrollBarWidth;
            }

            if (contentWidth + Padding.Horizontal + frameWidth > maxWidth)
            {
                contentHeight += SystemInformation.HorizontalScrollBarHeight;
            }

            MaximumSize = new Size(maxWidth, maxHeight);
            ClientSize = new Size(Math.Min(contentWidth + Padding.Horizontal, Math.Max(1, maxWidth - frameWidth)), Math.Min(contentHeight + Padding.Vertical, Math.Max(1, maxHeight - frameHeight)));

            // Keep the buttons accessible when the user resizes the dialog.
            MinimumSize = new Size(Math.Min(maxWidth, buttonSize.Width + Padding.Horizontal + frameWidth), Math.Min(maxHeight, buttonSize.Height + Padding.Vertical + frameHeight + SystemInformation.HorizontalScrollBarHeight + messageLabel.Font.Height));

            // Center the dialog only after its final size has been calculated.
            Location = new Point(workingArea.Left + ((workingArea.Width - Width) / 2), workingArea.Top + ((workingArea.Height - Height) / 2));
        }
    }
}
