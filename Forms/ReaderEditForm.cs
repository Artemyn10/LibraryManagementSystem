using LibraryManagementSystem.Data;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Forms;

public sealed class ReaderEditForm : Form
{
    private readonly ReaderService _readerService;
    private readonly ReaderListItem? _reader;

    private readonly TextBox _fullNameBox = new();
    private readonly TextBox _cardNumberBox = new();
    private readonly TextBox _phoneBox = new();
    private readonly TextBox _emailBox = new();

    public ReaderEditForm(
        DbContextOptions<LibraryDbContext> options,
        ReaderListItem? reader = null)
    {
        _readerService = new ReaderService(options);
        _reader = reader;

        Text = reader is null
            ? "Добавление читателя"
            : "Редактирование читателя";

        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(540, 340);
        Font = new Font("Segoe UI", 10F);

        BuildLayout();

        if (_reader is not null)
        {
            _fullNameBox.Text = _reader.FullName;
            _cardNumberBox.Text = _reader.LibraryCardNumber;
            _phoneBox.Text = _reader.Phone;
            _emailBox.Text = _reader.Email;
        }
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

        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (var index = 0; index < 4; index++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
        }

        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

        _fullNameBox.MaxLength = 200;
        _cardNumberBox.MaxLength = 30;
        _phoneBox.MaxLength = 30;
        _emailBox.MaxLength = 254;

        AddField(layout, 0, "ФИО", _fullNameBox);
        AddField(layout, 1, "Номер билета", _cardNumberBox);
        AddField(layout, 2, "Телефон", _phoneBox);
        AddField(layout, 3, "Электронная почта", _emailBox);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };

        var saveButton = new Button
        {
            Text = "Сохранить",
            Width = 110,
            Height = 34
        };

        var cancelButton = new Button
        {
            Text = "Отмена",
            Width = 100,
            Height = 34,
            DialogResult = DialogResult.Cancel
        };

        UiButtonTheme.Apply(saveButton);
        UiButtonTheme.Apply(cancelButton, UiButtonRole.Secondary);

        saveButton.Click += async (_, _) => await SaveAsync();

        buttons.Controls.Add(saveButton);
        buttons.Controls.Add(cancelButton);

        layout.Controls.Add(buttons, 0, 4);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);

        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    private async Task SaveAsync()
    {
        try
        {
            await _readerService.SaveAsync(new ReaderEditModel(
                _reader?.Id,
                _fullNameBox.Text,
                _cardNumberBox.Text,
                _phoneBox.Text,
                _emailBox.Text));

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                this,
                exception.Message,
                "Проверьте данные читателя",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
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

        input.Dock = DockStyle.Fill;
        input.Margin = new Padding(4, 7, 4, 7);
        layout.Controls.Add(input, 1, row);
    }
}