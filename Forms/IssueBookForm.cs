using LibraryManagementSystem.Data;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Forms;

public sealed class IssueBookForm : Form
{
    private readonly LoanService _loanService;

    private readonly ComboBox _bookBox = new();
    private readonly ComboBox _readerBox = new();
    private readonly DateTimePicker _dueDatePicker = new();
    private readonly Label _availabilityLabel = new();

    public IssueBookForm(
        DbContextOptions<LibraryDbContext> options,
        int defaultLoanDays,
        int maxActiveLoans,
        int blockingOverdueDays)
    {
        _loanService = new LoanService(
            options,
            defaultLoanDays,
            maxActiveLoans,
            blockingOverdueDays);

        Text = "Выдача книги";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(640, 300);
        Font = new Font("Segoe UI", 10F);

        BuildLayout();

        Load += async (_, _) => await LoadChoicesAsync();
    }

    private void BuildLayout()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 2,
            RowCount = 5
        };

        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (var index = 0; index < 3; index++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
        }

        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

        ConfigureComboBox(_bookBox);
        ConfigureComboBox(_readerBox);

        _dueDatePicker.Dock = DockStyle.Fill;
        _dueDatePicker.Format = DateTimePickerFormat.Custom;
        _dueDatePicker.CustomFormat = "dd.MM.yyyy";
        _dueDatePicker.MinDate = DateTime.Today.AddDays(1);

        var defaultDueDate = _loanService.GetDefaultDueDate();
        _dueDatePicker.Value = defaultDueDate < _dueDatePicker.MinDate
            ? _dueDatePicker.MinDate
            : defaultDueDate;

        AddField(layout, 0, "Книга", _bookBox);
        AddField(layout, 1, "Читатель", _readerBox);
        AddField(layout, 2, "Срок возврата", _dueDatePicker);

        _availabilityLabel.Text =
            "Дата выдачи устанавливается автоматически — сегодня.";
        _availabilityLabel.Dock = DockStyle.Fill;
        _availabilityLabel.ForeColor = Color.FromArgb(75, 85, 99);
        layout.Controls.Add(_availabilityLabel, 0, 3);
        layout.SetColumnSpan(_availabilityLabel, 2);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };

        var issueButton = new Button
        {
            Text = "Оформить выдачу",
            Width = 150,
            Height = 34
        };

        var cancelButton = new Button
        {
            Text = "Отмена",
            Width = 100,
            Height = 34,
            DialogResult = DialogResult.Cancel
        };

        UiButtonTheme.Apply(issueButton);
        UiButtonTheme.Apply(cancelButton, UiButtonRole.Secondary);

        issueButton.Click += async (_, _) => await IssueAsync();

        buttons.Controls.Add(issueButton);
        buttons.Controls.Add(cancelButton);

        layout.Controls.Add(buttons, 0, 4);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);

        AcceptButton = issueButton;
        CancelButton = cancelButton;
    }

    private async Task LoadChoicesAsync()
    {
        try
        {
            var books = await _loanService.GetAvailableBooksAsync();
            var readers = await _loanService.GetEligibleReadersAsync();

            BindBooks(_bookBox, books);
            BindReaders(_readerBox, readers);

            if (books.Count == 0)
            {
                _availabilityLabel.Text =
                    "Сейчас нет доступных экземпляров книг.";
            }

            if (readers.Count == 0)
            {
                _availabilityLabel.Text +=
                    " Нет читателей, которым разрешена выдача.";
            }
        }
        catch (Exception exception)
        {
            ShowError(exception.Message);
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    private async Task IssueAsync()
    {
        var bookId = (_bookBox.SelectedItem as LoanBookChoice)?.Id ?? 0;
        var readerId = (_readerBox.SelectedItem as LoanReaderChoice)?.Id ?? 0;

        if (bookId <= 0 || readerId <= 0)
        {
            ShowError("Выберите книгу и читателя.");
            return;
        }

        try
        {
            await _loanService.IssueAsync(
                bookId,
                readerId,
                _dueDatePicker.Value.Date);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception exception)
        {
            ShowError(exception.Message);
        }
    }

    private static void BindBooks(
    ComboBox comboBox,
    List<LoanBookChoice> choices)
    {
        var items = new List<LoanBookChoice>
    {
        new(0, "Выберите книгу")
    };
        items.AddRange(choices);

        comboBox.DisplayMember = nameof(LoanBookChoice.Caption);
        comboBox.ValueMember = nameof(LoanBookChoice.Id);
        comboBox.DataSource = items;
        comboBox.SelectedIndex = 0;
    }

    private static void BindReaders(
        ComboBox comboBox,
        List<LoanReaderChoice> choices)
    {
        var items = new List<LoanReaderChoice>
    {
        new(0, "Выберите читателя")
    };
        items.AddRange(choices);

        comboBox.DisplayMember = nameof(LoanReaderChoice.Caption);
        comboBox.ValueMember = nameof(LoanReaderChoice.Id);
        comboBox.DataSource = items;
        comboBox.SelectedIndex = 0;
    }

    private static void ConfigureComboBox(ComboBox comboBox)
    {
        comboBox.Dock = DockStyle.Fill;
        comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
    }

    private static void AddField(
        TableLayoutPanel layout,
        int row,
        string labelText,
        Control input)
    {
        layout.Controls.Add(new Label
        {
            Text = labelText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, row);

        input.Margin = new Padding(4, 7, 4, 7);
        layout.Controls.Add(input, 1, row);
    }

    private void ShowError(string message)
    {
        MessageBox.Show(
            this,
            message,
            "Выдача книги",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }
}