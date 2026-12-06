using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Forms;

public sealed class ReservationsForm : UserControl
{
    private readonly ReservationService _reservationService;

    private readonly TextBox _searchBox = new();
    private readonly ComboBox _statusFilter = new();
    private readonly DataGridView _grid = new();

    public ReservationsForm(
    DbContextOptions<LibraryDbContext> options,
    int reservationDays,
    int defaultLoanDays,
    EmailNotificationService emailService)
    {
        _reservationService = new ReservationService(
            options,
            reservationDays,
            defaultLoanDays,
            emailService);

        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 247, 250);

        BuildLayout();

        Load += async (_, _) => await LoadReservationsAsync();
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

        _searchBox.Width = 250;
        _searchBox.PlaceholderText = "Название книги";

        _statusFilter.Width = 150;
        _statusFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        _statusFilter.Items.AddRange(new object[]
        {
            "Все",
            ReservationStatuses.Active,
            ReservationStatuses.Completed,
            ReservationStatuses.Cancelled,
            ReservationStatuses.Expired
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
            async () => await LoadReservationsAsync()));
        toolbar.Controls.Add(CreateButton(
            "Новое бронирование",
            CreateReservationAsync));
        toolbar.Controls.Add(CreateButton(
            "Выдать по брони",
            CompleteReservationAsync));
        toolbar.Controls.Add(CreateButton(
            "Отменить",
            CancelReservationAsync,
            UiButtonRole.Danger));

        ConfigureGrid();

        Controls.Add(_grid);
        Controls.Add(toolbar);
    }

    private async Task LoadReservationsAsync()
    {
        try
        {
            var reservations =
                await _reservationService.GetReservationsAsync(
                    _searchBox.Text,
                    _statusFilter.SelectedItem?.ToString() ?? "Все");

            _grid.DataSource = reservations;
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async Task CreateReservationAsync()
    {
        var bookChoices =
            await _reservationService.GetAvailableBooksAsync();

        var readerChoices =
            await _reservationService.GetActiveReadersAsync();

        using var dialog = new CreateReservationForm(
            bookChoices,
            readerChoices,
            _reservationService);

        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await LoadReservationsAsync();
        }
    }

    private async Task CancelReservationAsync()
    {
        var selected =
            _grid.CurrentRow?.DataBoundItem as ReservationListItem;

        if (selected is null)
        {
            ShowInformation("Выберите бронирование.");
            return;
        }

        if (selected.Status != ReservationStatuses.Active)
        {
            ShowInformation(
                "Можно отменить только бронирование со статусом «Активно».");
            return;
        }

        var confirmed = MessageBox.Show(
            this,
            $"Отменить бронирование книги «{selected.BookTitle}»?",
            "Отмена бронирования",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirmed != DialogResult.Yes)
        {
            return;
        }

        try
        {
            await _reservationService.CancelAsync(selected.Id);
            await LoadReservationsAsync();
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async Task CompleteReservationAsync()
    {
        var selected =
            _grid.CurrentRow?.DataBoundItem as ReservationListItem;

        if (selected is null)
        {
            ShowInformation("Выберите бронирование.");
            return;
        }

        if (selected.Status != ReservationStatuses.Active)
        {
            ShowInformation(
                "Можно выполнить только бронирование со статусом «Активно».");
            return;
        }

        var confirmed = MessageBox.Show(
            this,
            $"Отметить бронирование книги «{selected.BookTitle}» " +
            "как выполненное?",
            "Выполнение бронирования",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirmed != DialogResult.Yes)
        {
            return;
        }

        try
        {
            await _reservationService.CompleteAsync(selected.Id);
            await LoadReservationsAsync();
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
        _grid.AutoSizeColumnsMode =
            DataGridViewAutoSizeColumnsMode.Fill;
        _grid.SelectionMode =
            DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.RowHeadersVisible = false;
        _grid.BackgroundColor = Color.White;

        AddColumn("BookTitle", "Книга", 170);
        AddColumn("ReaderName", "Читатель", 150);
        AddColumn("LibraryCardNumber", "Билет", 85);
        AddColumn("ReservationDate", "Дата бронирования", 110);
        AddColumn("ExpirationDate", "Действует до", 110);
        AddColumn("Status", "Статус", 85);
        AddColumn("CompletedAt", "Выполнено", 100);
        AddColumn("CancelledAt", "Отменено", 100);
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

    private void ShowInformation(string message)
    {
        MessageBox.Show(
            this,
            message,
            "Бронирование",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void ShowError(Exception exception)
    {
        MessageBox.Show(
            this,
            exception.Message,
            "Бронирование",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}