using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Forms;

public sealed class LoansForm : UserControl
{
    private readonly DbContextOptions<LibraryDbContext> _options;
    private readonly int _defaultLoanDays;
    private readonly int _maxActiveLoans;
    private readonly int _blockingOverdueDays;
    private readonly LoanService _loanService;

    private readonly TextBox _searchBox = new();
    private readonly ComboBox _statusFilter = new();
    private readonly DataGridView _grid = new();

    public LoansForm(
        DbContextOptions<LibraryDbContext> options,
        int defaultLoanDays,
        int maxActiveLoans,
        int blockingOverdueDays)
    {
        _options = options;
        _defaultLoanDays = defaultLoanDays;
        _maxActiveLoans = maxActiveLoans;
        _blockingOverdueDays = blockingOverdueDays;

        _loanService = new LoanService(
            options,
            defaultLoanDays,
            maxActiveLoans,
            blockingOverdueDays);

        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 247, 250);

        BuildLayout();

        Load += async (_, _) => await LoadLoansAsync();
    }

    private void BuildLayout()
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 102,
            WrapContents = true,
            AutoScroll = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 0, 0, 8)
        };

        _searchBox.Width = 240;
        _searchBox.PlaceholderText = "Книга, ISBN, читатель, билет";

        _statusFilter.Width = 150;
        _statusFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        _statusFilter.Items.AddRange(new object[]
        {
            "Все",
            "Активные",
            "Просроченные",
            "Возвращённые"
        });
        _statusFilter.SelectedIndex = 0;

        toolbar.Controls.Add(new Label
        {
            Text = "Поиск",
            AutoSize = true,
            Margin = new Padding(8, 10, 4, 4)
        });
        toolbar.Controls.Add(_searchBox);
        toolbar.Controls.Add(_statusFilter);
        toolbar.Controls.Add(CreateButton(
            "Найти",
            async () => await LoadLoansAsync()));
        toolbar.Controls.Add(CreateButton(
            "Сбросить",
            async () =>
            {
                _searchBox.Clear();
                _statusFilter.SelectedIndex = 0;
                await LoadLoansAsync();
            }));
        toolbar.Controls.Add(CreateButton("Выдать книгу", IssueBookAsync));
        toolbar.Controls.Add(CreateButton("Отметить возврат", ReturnBookAsync));

        ConfigureGrid();

        Controls.Add(_grid);
        Controls.Add(toolbar);
    }

    private async Task LoadLoansAsync()
    {
        try
        {
            var filter = _statusFilter.SelectedItem?.ToString() ?? "Все";
            var loans = await _loanService.GetLoansAsync(
                _searchBox.Text,
                filter);

            _grid.DataSource = loans;
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async Task IssueBookAsync()
    {
        using var dialog = new IssueBookForm(
            _options,
            _defaultLoanDays,
            _maxActiveLoans,
            _blockingOverdueDays);

        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            MessageBox.Show(
                this,
                "Выдача оформлена.",
                "Выдача книги",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            await LoadLoansAsync();
        }
    }

    private async Task ReturnBookAsync()
    {
        var selected = _grid.CurrentRow?.DataBoundItem as LoanListItem;

        if (selected is null)
        {
            MessageBox.Show(
                this,
                "Выберите выдачу в таблице.",
                "Возврат книги",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        if (selected.Status == LoanStatuses.Returned)
        {
            MessageBox.Show(
                this,
                "Эта книга уже возвращена.",
                "Возврат книги",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        var confirmation = MessageBox.Show(
            this,
            $"Отметить возврат книги «{selected.BookTitle}» " +
            $"от читателя {selected.ReaderName}?",
            "Подтверждение возврата",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirmation != DialogResult.Yes)
        {
            return;
        }

        try
        {
            await _loanService.ReturnAsync(selected.Id);

            MessageBox.Show(
                this,
                "Возврат зарегистрирован.",
                "Возврат книги",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            await LoadLoansAsync();
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private void ConfigureGrid()
    {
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

        AddColumn("BookTitle", "Книга", 150);
        AddColumn("ISBN", "ISBN", 100);
        AddColumn("ReaderName", "Читатель", 130);
        AddColumn("LibraryCardNumber", "Билет", 75);
        AddColumn("IssueDate", "Выдана", 75, "dd.MM.yyyy");
        AddColumn("DueDate", "Срок возврата", 85, "dd.MM.yyyy");
        AddColumn("ReturnDate", "Возвращена", 85, "dd.MM.yyyy");
        AddColumn("Status", "Статус", 75);
        AddColumn("OverdueDays", "Дней просрочки", 70);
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

    private static Button CreateButton(string text, Func<Task> onClick, UiButtonRole role = UiButtonRole.Primary)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 32,
            Margin = new Padding(4, 3, 4, 3),
            Cursor = Cursors.Hand
        };

        button.Click += async (_, _) => await onClick();
        UiButtonTheme.Apply(button, role);
        return button;
    }

    private void ShowError(Exception exception)
    {
        MessageBox.Show(
            this,
            exception.Message,
            "Операция с выдачей",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}