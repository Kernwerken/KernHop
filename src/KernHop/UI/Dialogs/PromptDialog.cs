using KernHop.UI.Controls;
using KernHop.UI.Theme;

namespace KernHop.UI
{
    internal sealed record PromptChoice(string Text, DialogResult Result, bool Primary = false);

    // One question or message in the app's own style: dark mode included, and buttons that say what they do.
    internal sealed class PromptDialog : BrandedForm
    {
        #region Constants and Fields
        private const int CONTENT_WIDTH = 460;
        private readonly TableLayoutPanel _layout;
        private readonly CheckBox? _option;
        #endregion

        #region Constructors and Destructors
        internal PromptDialog(string title,
                              string message,
                              IReadOnlyList<PromptChoice> choices,
                              string? option = null)
        {
            Text = title;
            AccessibleRole = AccessibleRole.Dialog;
            AccessibleDescription = message;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(CONTENT_WIDTH + 2 * UiMetrics.PAGE_INSET, 200);
            WindowContent.BackColor = AppTheme.Surface;
            _layout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1,
                Padding = new Padding(UiMetrics.PAGE_INSET)
            };
            _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _layout.Controls.Add(CreateText("PromptTitle", title, AppTheme.strong, UiMetrics.GAP));
            _layout.Controls.Add(CreateText("PromptMessage", message, AppTheme.body, UiMetrics.INSET));
            if (option is not null)
            {
                _option = new AnimatedCheckBox
                {
                    Name = "PromptOption",
                    Text = option,
                    AutoSize = true,
                    BackColor = AppTheme.Surface,
                    Margin = new Padding(0, 0, 0, UiMetrics.INSET)
                };
                _layout.Controls.Add(_option);
            }
            _layout.Controls.Add(CreateButtons(choices));
            WindowContent.Controls.Add(_layout);
        }
        #endregion

        #region Properties and Indexers
        internal bool OptionChosen => _option?.Checked == true;
        #endregion

        #region Methods
        internal static void Tell(IWin32Window? owner, string title, string message)
        {
            using PromptDialog dialog =
                new PromptDialog(title, message, [new PromptChoice("OK", DialogResult.Cancel, true)]);
            dialog.ShowOver(owner);
        }

        internal static DialogResult Ask(IWin32Window? owner,
                                         string title,
                                         string message,
                                         params PromptChoice[] choices)
        {
            using PromptDialog dialog = new PromptDialog(title, message, choices);
            return dialog.ShowOver(owner);
        }

        internal DialogResult ShowOver(IWin32Window? owner)
        {
            // A hidden owner has no useful place to center on.
            if (owner is not Control { Visible: true })
                StartPosition = FormStartPosition.CenterScreen;
            // Without an owner it is the only window, so it must be findable in the taskbar.
            ShowInTaskbar = owner is null;
            return ShowDialog(owner);
        }

        protected override int? MeasureContentHeight()
        {
            foreach (Label label in _layout.Controls.OfType<Label>())
            {
                label.MaximumSize = new Size(ClientSize.Width - _layout.Padding.Horizontal, 0);
            }
            return _layout.GetPreferredSize(new Size(ClientSize.Width, 0)).Height;
        }

        private static Label CreateText(string name, string text, Font font, int gap)
        {
            Label label = AppTheme.Label(text, font);
            label.Name = name;
            label.UseMnemonic = false;
            label.MaximumSize = new Size(CONTENT_WIDTH, 0);
            label.Margin = new Padding(0, 0, 0, gap);
            return label;
        }

        private FlowLayoutPanel CreateButtons(IReadOnlyList<PromptChoice> choices)
        {
            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                Margin = Padding.Empty
            };
            foreach (PromptChoice choice in choices)
            {
                ModernButton button = new ModernButton
                {
                    Text = choice.Text,
                    Primary = choice.Primary,
                    DialogResult = choice.Result,
                    AutoSize = true,
                    MinimumSize = new Size(88, UiMetrics.BUTTON_HEIGHT),
                    Margin = new Padding(UiMetrics.GAP, 0, 0, 0)
                };
                buttons.Controls.Add(button);
                if (choice.Primary)
                    AcceptButton = button;
                if (choice.Result is DialogResult.Cancel or DialogResult.No)
                    CancelButton = button;
            }
            return buttons;
        }
        #endregion
    }
}
