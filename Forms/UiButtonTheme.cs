namespace LibraryManagementSystem.Forms;

public enum UiButtonRole
{
    Primary,
    Secondary,
    Danger
}

public static class UiButtonTheme
{
    public static void Apply(
        Button button,
        UiButtonRole role = UiButtonRole.Primary)
    {
        var (backColor, hoverColor, pressedColor, foreColor) = role switch
        {
            UiButtonRole.Secondary => (
                Color.FromArgb(229, 231, 235),
                Color.FromArgb(209, 213, 219),
                Color.FromArgb(156, 163, 175),
                Color.FromArgb(31, 41, 55)),
            UiButtonRole.Danger => (
                Color.FromArgb(185, 28, 28),
                Color.FromArgb(153, 27, 27),
                Color.FromArgb(127, 29, 29),
                Color.White),
            _ => (
                Color.FromArgb(22, 101, 52),
                Color.FromArgb(21, 128, 61),
                Color.FromArgb(20, 83, 45),
                Color.White)
        };

        button.UseVisualStyleBackColor = false;
        button.BackColor = backColor;
        button.ForeColor = foreColor;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = hoverColor;
        button.FlatAppearance.MouseDownBackColor = pressedColor;
        button.Cursor = Cursors.Hand;
        button.Font = new Font(
            button.Font.FontFamily,
            button.Font.Size,
            FontStyle.Bold);
        button.Padding = new Padding(10, 0, 10, 0);
    }
}