using LibraryManagementSystem.Data;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Forms;

public sealed class ReaderDetailsForm : Form
{
    private readonly ReaderService _readerService;
    private readonly long _readerId;

    private readonly Label _summaryLabel = new();
    private readonly DataGridView _grid = new();

    public ReaderDetailsForm(
        DbContextOptions<LibraryDbContext> options,
        long readerId)
    {
        _readerService = new ReaderService(options);
        _readerId = readerId;

        Text = "Карточка читателя и история выдач";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(850, 500);
        Size = new Size(1000, 620);
        Font = new Font("Segoe UI", 10F);

        BuildLayout();

        Shown += async (_, _) => await LoadDetailsAsync();
    }

    private void BuildLayout()
    {
        _summaryLabel.Dock = DockStyle.Top;
        _summaryLabel.Height = 105;
        _summaryLabel.Padding = new Padding(12);
        _summaryLabel.TextAlign = ContentAlignment.MiddleLeft;
        _summaryLabel.BackColor = Color.FromArgb(245, 247, 250);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AutoGenerateColumns = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.RowHeadersVisible = false;
        _grid.BackgroundColor = Color.White;

        AddColumn("BookTitle", "Книга", 180);
        AddColumn("IssueDate", "Дата выдачи", 85, "dd.MM.yyyy");
        AddColumn("DueDate", "Срок возврата", 90, "dd.MM.yyyy");
        AddColumn("ReturnDate", "Фактический возврат", 110, "dd.MM.yyyy");
        AddColumn("Status", "Статус", 90);
        AddColumn("OverdueDays", "Дней просрочки", 85);

        Controls.Add(_grid);
        Controls.Add(_summaryLabel);
    }

    private async Task LoadDetailsAsync()
    {
        try
        {
            var details = await _readerService.GetDetailsAsync(_readerId);

            if (details is null)
            {
                _summaryLabel.Text = "Читатель не найден.";
                return;
            }

            var reader = details.Reader;
            var blockedText = reader.IsBlocked
                ? $"Заблокирован. Причина: {reader.BlockedReason ?? "не указана"}"
                : "Не заблокирован";

            _summaryLabel.Text =
                $"{reader.FullName} | Билет: {reader.LibraryCardNumber}\n" +
                $"Телефон: {reader.Phone} | Email: {reader.Email}\n" +
                $"Статус: {blockedText} | Активных выдач: {reader.ActiveLoansCount}";

            _grid.DataSource = details.Loans;
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                this,
                exception.Message,
                "Не удалось загрузить историю",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void AddColumn(
        string propertyName,
        string header,
        float fillWeight,
        string? format = null)
    {
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = propertyName,
            HeaderText = header,
            FillWeight = fillWeight,
            ReadOnly = true,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Format = format ?? string.Empty
            }
        });
    }
}