using LibraryManagementSystem.Data;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Forms;

public sealed class HistoryForm : UserControl
{
    private readonly HistoryService _historyService;
    private readonly TextBox _searchBox = new();
    private readonly ComboBox _operationFilter = new();
    private readonly DataGridView _grid = new();

    public HistoryForm(DbContextOptions<LibraryDbContext> options)
    {
        _historyService = new HistoryService(options);

        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 247, 250);

        BuildLayout();
        Load += async (_, _) => await LoadHistoryAsync();
    }

    private void BuildLayout()
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 90,
            WrapContents = true,
            AutoScroll = true,
            Padding = new Padding(6)
        };

        _searchBox.Width = 260;
        _searchBox.PlaceholderText = "Книга, ISBN, читатель или билет";

        _operationFilter.Width = 170;
        _operationFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        _operationFilter.Items.AddRange(new object[]
        {
            "Все",
            "Выдачи",
            "Возвраты",
            "Бронирования",
            "Уведомления"
        });
        _operationFilter.SelectedIndex = 0;

        toolbar.Controls.Add(new Label
        {
            Text = "Поиск",
            AutoSize = true,
            Margin = new Padding(6, 10, 4, 4)
        });
        toolbar.Controls.Add(_searchBox);
        toolbar.Controls.Add(_operationFilter);
        toolbar.Controls.Add(CreateButton(
            "Найти",
            async () => await LoadHistoryAsync()));
        toolbar.Controls.Add(CreateButton(
            "Обновить",
            async () => await LoadHistoryAsync()));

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

        AddColumn(
            nameof(HistoryItem.OccurredAt),
            "Дата и время",
            90,
            "dd.MM.yyyy HH:mm");
        AddColumn(nameof(HistoryItem.Operation), "Операция", 100);
        AddColumn(nameof(HistoryItem.BookTitle), "Книга", 140);
        AddColumn(nameof(HistoryItem.ISBN), "ISBN", 90);
        AddColumn(nameof(HistoryItem.ReaderName), "Читатель", 130);
        AddColumn(nameof(HistoryItem.LibraryCardNumber), "Билет", 75);
        AddColumn(nameof(HistoryItem.Details), "Подробности", 180);

        Controls.Add(_grid);
        Controls.Add(toolbar);
    }

    private async Task LoadHistoryAsync()
    {
        try
        {
            var operation =
                _operationFilter.SelectedItem?.ToString() ?? "Все";

            _grid.DataSource = await _historyService.GetHistoryAsync(
                _searchBox.Text,
                operation);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                this,
                exception.Message,
                "История операций",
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
            Margin = new Padding(4),
            Cursor = Cursors.Hand
        };

        button.Click += async (_, _) => await onClick();
        UiButtonTheme.Apply(button, role);
        return button;
    }
}