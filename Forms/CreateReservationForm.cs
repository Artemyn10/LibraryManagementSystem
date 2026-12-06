using LibraryManagementSystem.Services;

namespace LibraryManagementSystem.Forms;

public sealed class CreateReservationForm : Form
{
    private readonly ComboBox _bookBox = new();
    private readonly ComboBox _readerBox = new();
    private readonly ReservationService _reservationService;

    public CreateReservationForm(
        List<ReservationChoice> books,
        List<ReservationChoice> readers,
        ReservationService reservationService)
    {
        _reservationService = reservationService;

        Text = "Новое бронирование";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(600, 250);
        Font = new Font("Segoe UI", 10F);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 2,
            RowCount = 3
        };

        layout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 150));
        layout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        layout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 35));
        layout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 35));
        layout.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 52));

       

        layout.Controls.Add(new Label
        {
            Text = "Книга",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        layout.Controls.Add(_bookBox, 1, 0);

        layout.Controls.Add(new Label
        {
            Text = "Читатель",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 1);
        layout.Controls.Add(_readerBox, 1, 1);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };

        var createButton = new Button
        {
            Text = "Забронировать",
            Width = 140,
            Height = 34
        };

        var cancelButton = new Button
        {
            Text = "Отмена",
            Width = 100,
            Height = 34,
            DialogResult = DialogResult.Cancel
        };

        UiButtonTheme.Apply(createButton);
        UiButtonTheme.Apply(cancelButton, UiButtonRole.Secondary);

        createButton.Click += async (_, _) =>
            await CreateAsync();

        buttons.Controls.Add(createButton);
        buttons.Controls.Add(cancelButton);

        layout.Controls.Add(buttons, 0, 2);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        ConfigureComboBox(_bookBox, books);
        ConfigureComboBox(_readerBox, readers);

        AcceptButton = createButton;
        CancelButton = cancelButton;
    }

    private static void ConfigureComboBox(
        ComboBox comboBox,
        List<ReservationChoice> choices)
    {
        var items = new List<ReservationChoice>
        {
            new(0, "Выберите значение")
        };

        items.AddRange(choices);

        comboBox.Dock = DockStyle.Fill;
        comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        comboBox.DisplayMember =
            nameof(ReservationChoice.Caption);
        comboBox.ValueMember =
            nameof(ReservationChoice.Id);
        comboBox.DataSource = items;
        if (comboBox.Items.Count > 0)
        {
            comboBox.SelectedIndex = 0;
        }
    }

    private async Task CreateAsync()
    {
        var bookId =
            (_bookBox.SelectedItem as ReservationChoice)?.Id ?? 0;
        var readerId =
            (_readerBox.SelectedItem as ReservationChoice)?.Id ?? 0;

        if (bookId <= 0 || readerId <= 0)
        {
            MessageBox.Show(
                this,
                "Выберите книгу и читателя.",
                "Бронирование",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        try
        {
            await _reservationService.CreateAsync(
                bookId,
                readerId);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                this,
                exception.Message,
                "Бронирование",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}