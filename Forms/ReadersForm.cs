using LibraryManagementSystem.Data;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Forms;

public sealed class ReadersForm : UserControl
{
    private readonly DbContextOptions<LibraryDbContext> _options;
    private readonly ReaderService _readerService;

    private readonly TextBox _searchBox = new();
    private readonly ComboBox _statusFilter = new();
    private readonly DataGridView _grid = new();

    public ReadersForm(DbContextOptions<LibraryDbContext> options)
    {
        _options = options;
        _readerService = new ReaderService(options);

        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 247, 250);
        Padding = new Padding(0, 0, 0, 8);

        BuildLayout();

        Load += async (_, _) => await LoadReadersAsync();
    }

    private void BuildLayout()
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 104,
            WrapContents = true,
            AutoScroll = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 0, 0, 8)
        };

        _searchBox.Width = 250;
        _searchBox.PlaceholderText = "ФИО или номер билета";

        _statusFilter.Width = 160;
        _statusFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        _statusFilter.Items.AddRange(new object[]
        {
            "Все читатели",
            "Активные",
            "Заблокированные"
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
            async () => await LoadReadersAsync()));
        toolbar.Controls.Add(CreateButton(
            "Сбросить",
            async () =>
            {
                _searchBox.Clear();
                _statusFilter.SelectedIndex = 0;
                await LoadReadersAsync();
            }));
        toolbar.Controls.Add(CreateButton("Добавить", AddReaderAsync));
        toolbar.Controls.Add(CreateButton("Изменить", EditReaderAsync));
        toolbar.Controls.Add(CreateButton("Карточка и история", ShowDetails));

        ConfigureGrid();

        Controls.Add(_grid);
        Controls.Add(toolbar);
    }

    private async Task LoadReadersAsync()
    {
        try
        {
            bool? isBlocked = _statusFilter.SelectedIndex switch
            {
                1 => false,
                2 => true,
                _ => null
            };

            var readers = await _readerService.SearchAsync(
                _searchBox.Text,
                isBlocked);

            _grid.DataSource = readers;
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async Task AddReaderAsync()
    {
        using var dialog = new ReaderEditForm(_options);

        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await LoadReadersAsync();
        }
    }

    private async Task EditReaderAsync()
    {
        var reader = GetSelectedReader();

        if (reader is null)
        {
            MessageBox.Show(
                this,
                "Сначала выберите читателя в таблице.",
                "Редактирование",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        using var dialog = new ReaderEditForm(_options, reader);

        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await LoadReadersAsync();
        }
    }

    private void ShowDetails()
    {
        var reader = GetSelectedReader();

        if (reader is null)
        {
            MessageBox.Show(
                this,
                "Сначала выберите читателя в таблице.",
                "Карточка читателя",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        using var dialog = new ReaderDetailsForm(_options, reader.Id);
        dialog.ShowDialog(FindForm());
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

        AddColumn("FullName", "ФИО", 160);
        AddColumn("LibraryCardNumber", "Номер билета", 90);
        AddColumn("Phone", "Телефон", 100);
        AddColumn("Email", "Email", 145);
        AddColumn("ActiveLoansCount", "Активных выдач", 75);
        AddColumn("BlockedStatus", "Статус", 90);
    }

    private void AddColumn(
        string propertyName,
        string header,
        float fillWeight)
    {
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = propertyName,
            HeaderText = header,
            FillWeight = fillWeight,
            ReadOnly = true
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

    private static Button CreateButton(string text, Action onClick, UiButtonRole role = UiButtonRole.Primary)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 32,
            Margin = new Padding(4, 3, 4, 3),
            Cursor = Cursors.Hand
        };

        button.Click += (_, _) => onClick();

        UiButtonTheme.Apply(button, role);
        return button;
    }

    private ReaderListItem? GetSelectedReader()
    {
        return _grid.CurrentRow?.DataBoundItem as ReaderListItem;
    }

    private void ShowError(Exception exception)
    {
        MessageBox.Show(
            this,
            exception.Message,
            "Ошибка читателей",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}