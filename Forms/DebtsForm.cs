using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Forms;

public sealed class DebtsForm : UserControl
{
    private readonly DbContextOptions<LibraryDbContext> _options;
    private readonly int _defaultLoanDays;
    private readonly int _maxActiveLoans;
    private readonly int _blockingOverdueDays;
    private readonly DebtService _debtService;
    private readonly LoanService _loanService;

    private readonly TextBox _searchBox = new();
    private readonly ComboBox _statusFilter = new();
    private readonly ComboBox _sortBox = new();
    private readonly DataGridView _grid = new();

    public DebtsForm(
        DbContextOptions<LibraryDbContext> options,
        LibraryPolicy policy)
    {
        _options = options;
        _defaultLoanDays = policy.DefaultLoanDays;
        _maxActiveLoans = policy.MaxActiveLoans;
        _blockingOverdueDays = policy.BlockingOverdueDays;

        _debtService = new DebtService(
            options,
            policy.FinePerOverdueDay);

        _loanService = new LoanService(
            options,
            policy.DefaultLoanDays,
            policy.MaxActiveLoans,
            policy.BlockingOverdueDays);

        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 247, 250);

        BuildLayout();

        Load += async (_, _) => await LoadDebtsAsync();
    }

    private void BuildLayout()
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 106,
            WrapContents = true,
            AutoScroll = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 0, 0, 8)
        };

        _searchBox.Width = 220;
        _searchBox.PlaceholderText = "ФИО читателя";

        _statusFilter.Width = 150;
        _statusFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        _statusFilter.Items.AddRange(new object[]
        {
            "Все",
            "Активные",
            "Заблокированные"
        });
        _statusFilter.SelectedIndex = 0;

        _sortBox.Width = 190;
        _sortBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _sortBox.Items.AddRange(new object[]
        {
            "Сначала больший штраф",
            "Сначала больше дней"
        });
        _sortBox.SelectedIndex = 0;

        toolbar.Controls.Add(CreateLabel("Поиск"));
        toolbar.Controls.Add(_searchBox);
        toolbar.Controls.Add(_statusFilter);
        toolbar.Controls.Add(_sortBox);
        toolbar.Controls.Add(CreateButton(
            "Найти",
            async () => await LoadDebtsAsync()));
        toolbar.Controls.Add(CreateButton(
            "Сбросить",
            async () =>
            {
                _searchBox.Clear();
                _statusFilter.SelectedIndex = 0;
                _sortBox.SelectedIndex = 0;
                await LoadDebtsAsync();
            }));
        toolbar.Controls.Add(CreateButton(
            "Отметить возврат",
            ReturnLoanAsync));

        ConfigureGrid();

        Controls.Add(_grid);
        Controls.Add(toolbar);
    }

    private async Task LoadDebtsAsync()
    {
        try
        {
            var debts = await _debtService.GetDebtsAsync(
                _searchBox.Text,
                _statusFilter.SelectedItem?.ToString() ?? "Все",
                _sortBox.SelectedIndex == 0);

            _grid.DataSource = debts;
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async Task ReturnLoanAsync()
    {
        var selected = _grid.CurrentRow?.DataBoundItem as DebtListItem;

        if (selected is null)
        {
            MessageBox.Show(
                this,
                "Сначала выберите задолженность в таблице.",
                "Возврат книги",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        var confirmation = MessageBox.Show(
            this,
            $"Отметить возврат книги «{selected.BookTitle}» " +
            $"от читателя {selected.ReaderName}?\n\n" +
            $"Текущий расчётный штраф: {selected.Fine:F0} ₽",
            "Подтверждение возврата",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirmation != DialogResult.Yes)
        {
            return;
        }

        try
        {
            await _loanService.ReturnAsync(selected.LoanId);

            MessageBox.Show(
                this,
                "Возврат зарегистрирован.",
                "Возврат книги",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            await LoadDebtsAsync();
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

        AddColumn("ReaderName", "ФИО читателя", 150);
        AddColumn("LibraryCardNumber", "Номер билета", 85);
        AddColumn("BookTitle", "Название книги", 170);
        AddColumn("IssueDate", "Дата выдачи", 80, "dd.MM.yyyy");
        AddColumn("DueDate", "Срок возврата", 85, "dd.MM.yyyy");
        AddColumn("OverdueDays", "Дней просрочки", 75);
        AddColumn("Fine", "Штраф, руб.", 75);
        AddColumn("ReaderStatus", "Статус читателя", 95);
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
                Format = format ?? string.Empty,
                Alignment = DataGridViewContentAlignment.MiddleLeft
            }
        });
    }

    private static Label CreateLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Margin = new Padding(8, 10, 4, 4)
        };
    }

    private static Button CreateButton(
        string text,
        Func<Task> onClick,
        UiButtonRole role = UiButtonRole.Primary)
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
            "Задолженности",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}