using LibraryManagementSystem.Data;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;
using System.Windows.Forms;

namespace LibraryManagementSystem.Forms;

public sealed class MainForm : Form
{
    private static readonly Color SidebarColor = Color.FromArgb(31, 41, 55);
    private static readonly Color WindowColor = Color.FromArgb(245, 247, 250);
    private static readonly Color TextColor = Color.FromArgb(31, 41, 55);

    private readonly DashboardService _dashboardService;
    private readonly DbContextOptions<LibraryDbContext> _options;
    private readonly LibraryPolicy _policy;
    private readonly EmailNotificationService _emailService;

    private Panel _bodyPanel = null!;
    private Label _pageTitleLabel = null!;
    private Label _statusLabel = null!;

    public MainForm(
    DbContextOptions<LibraryDbContext> options,
    LibraryPolicy policy,
    EmailNotificationService emailService)
    {
        _options = options;
        _policy = policy;
        _emailService = emailService;

        _dashboardService = new DashboardService(options);

        Text = "Библиотечная система";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 650);
        Size = new Size(1280, 800);
        BackColor = WindowColor;
        Font = new Font("Segoe UI", 10F);

        BuildLayout();

        Shown += async (_, _) => await ShowDashboardAsync();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 245));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var sidebar = BuildSidebar();
        var content = BuildContent();

        root.Controls.Add(sidebar, 0, 0);
        root.Controls.Add(content, 1, 0);

        Controls.Add(root);
    }

    private Control BuildSidebar()
    {
        var sidebar = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = SidebarColor,
            Padding = new Padding(14, 20, 14, 14)
        };

        var appName = new Label
        {
            Text = "БИБЛИОТЕКА",
            Dock = DockStyle.Top,
            Height = 48,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 15F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var navigation = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0, 12, 0, 0),
            BackColor = SidebarColor
        };

        AddNavigationButton(navigation, "Главная", ShowDashboardAsync);
        AddNavigationButton(navigation, "Книги", ShowBooksAsync);
        AddNavigationButton(navigation, "Авторы и жанры", ShowAuthorsGenresAsync);
        AddNavigationButton(navigation, "Читатели", ShowReadersAsync);
        AddNavigationButton(navigation, "Выдача и возврат", ShowLoansAsync);
        AddNavigationButton(navigation, "Задолженности", ShowDebtsAsync);
        AddNavigationButton(navigation, "Бронирования", ShowReservationsAsync);
        AddNavigationButton(navigation, "История операций", ShowHistoryAsync);
        AddNavigationButton(navigation, "Импорт CSV", ShowImportAsync);

        sidebar.Controls.Add(navigation);
        sidebar.Controls.Add(appName);

        return sidebar;
    }
    private Task ShowHistoryAsync()
    {
        _pageTitleLabel.Text = "История операций";
        _statusLabel.Text =
            "Выдачи, возвраты, бронирования и уведомления";

        _bodyPanel.Controls.Clear();

        var historyForm = new HistoryForm(_options)
        {
            Dock = DockStyle.Fill
        };

        _bodyPanel.Controls.Add(historyForm);
        return Task.CompletedTask;
    }
    private Task ShowImportAsync()
    {
        _pageTitleLabel.Text = "Импорт CSV";
        _statusLabel.Text =
            "Загрузка книг, читателей и выдач";

        _bodyPanel.Controls.Clear();

        var importForm = new ImportForm(
            _options,
            _policy.BlockingOverdueDays)
        {
            Dock = DockStyle.Fill
        };

        _bodyPanel.Controls.Add(importForm);
        return Task.CompletedTask;
    }
    private Task ShowAuthorsGenresAsync()
    {
        _pageTitleLabel.Text = "Авторы и жанры";
        _statusLabel.Text = "Справочники каталога";
        _bodyPanel.Controls.Clear();

        var form = new AuthorsGenresForm(_options)
        {
            Dock = DockStyle.Fill
        };

        _bodyPanel.Controls.Add(form);
        return Task.CompletedTask;
    }
    private Task ShowReservationsAsync()
    {
        _pageTitleLabel.Text = "Бронирования";
        _statusLabel.Text =
            "Активные бронирования и история";

        _bodyPanel.Controls.Clear();

        var reservationsForm = new ReservationsForm(
            _options,
            _policy.ReservationDays,
            _policy.DefaultLoanDays,
            _emailService)
        {
            Dock = DockStyle.Fill
        };

        _bodyPanel.Controls.Add(reservationsForm);

        return Task.CompletedTask;
    }
    private Task ShowDebtsAsync()
    {
        _pageTitleLabel.Text = "Задолженности";
        _statusLabel.Text = "Просрочки и расчёт штрафов";
        _bodyPanel.Controls.Clear();

        var debtsForm = new DebtsForm(_options, _policy)
        {
            Dock = DockStyle.Fill
        };

        _bodyPanel.Controls.Add(debtsForm);

        return Task.CompletedTask;
    }
    private Task ShowReadersAsync()
    {
        _pageTitleLabel.Text = "Читатели";
        _statusLabel.Text = "Управление читательскими билетами";
        _bodyPanel.Controls.Clear();

        var readersForm = new ReadersForm(_options)
        {
            Dock = DockStyle.Fill
        };

        _bodyPanel.Controls.Add(readersForm);

        return Task.CompletedTask;
    }
    private Task ShowLoansAsync()
    {
        _pageTitleLabel.Text = "Выдача и возврат";
        _statusLabel.Text = "Активные выдачи и история возвратов";
        _bodyPanel.Controls.Clear();

        var loansForm = new LoansForm(
            _options,
            _policy.DefaultLoanDays,
            _policy.MaxActiveLoans,
            _policy.BlockingOverdueDays)
        {
            Dock = DockStyle.Fill
        };

        _bodyPanel.Controls.Add(loansForm);

        return Task.CompletedTask;
    }
    private Task ShowBooksAsync()
    {
        _pageTitleLabel.Text = "Книги";
        _statusLabel.Text = "Каталог книг";
        _bodyPanel.Controls.Clear();

        var booksForm = new BooksForm(_options)
        {
            Dock = DockStyle.Fill
        };

        _bodyPanel.Controls.Add(booksForm);

        return Task.CompletedTask;
    }
    private Control BuildContent()
    {
        var content = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = WindowColor,
            Padding = new Padding(28, 20, 28, 24)
        };

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 74,
            BackColor = WindowColor
        };

        _pageTitleLabel = new Label
        {
            Text = "Главная",
            AutoSize = true,
            Location = new Point(0, 4),
            ForeColor = TextColor,
            Font = new Font("Segoe UI", 20F, FontStyle.Bold)
        };

        _statusLabel = new Label
        {
            //Text = "Загрузка...",
            AutoSize = true,
            Location = new Point(2, 45),
            ForeColor = Color.FromArgb(107, 114, 128),
            Font = new Font("Segoe UI", 9F)
        };

        var refreshButton = new Button
        {
            Text = "Обновить",
            Width = 112,
            Height = 36,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(
                Math.Max(0, content.ClientSize.Width - 120),
                8),
            Cursor = Cursors.Hand
        };

        UiButtonTheme.Apply(refreshButton);
        refreshButton.Click += async (_, _) => await ShowDashboardAsync();

        content.Resize += (_, _) =>
        {
            refreshButton.Left = Math.Max(0, content.ClientSize.Width - 120);
        };

        header.Controls.Add(_pageTitleLabel);
        header.Controls.Add(_statusLabel);
        header.Controls.Add(refreshButton);

        _bodyPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = WindowColor,
            AutoScroll = true,
            Padding = new Padding(0, 12, 0, 0)
        };

        content.Controls.Add(_bodyPanel);
        content.Controls.Add(header);

        return content;
    }

    private void AddNavigationButton(
        FlowLayoutPanel navigation,
        string text,
        Func<Task> onClick)
    {
        var button = new Button
        {
            Text = text,
            Width = 210,
            Height = 44,
            Margin = new Padding(0, 3, 0, 3),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0),
            ForeColor = Color.FromArgb(229, 231, 235),
            BackColor = SidebarColor,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };

        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor =
            Color.FromArgb(55, 65, 81);

        button.Click += async (_, _) => await onClick();

        navigation.Controls.Add(button);
    }

    private async Task ShowDashboardAsync()
    {
        _pageTitleLabel.Text = "Главная";
        //_statusLabel.Text = "Обновление показателей...";
        _bodyPanel.Controls.Clear();

        try
        {
            var statistics =
                await _dashboardService.GetStatisticsAsync();

            //_statusLabel.Text =
            //    $"Последнее обновление: {DateTime.Now:dd.MM.yyyy HH:mm}";

            var cards = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = WindowColor,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            cards.Controls.Add(CreateMetricCard(
                "Книг в каталоге",
                statistics.TotalBooks.ToString()));

            cards.Controls.Add(CreateMetricCard(
                "Доступно экземпляров",
                statistics.AvailableCopies.ToString()));

            cards.Controls.Add(CreateMetricCard(
                "Выдано экземпляров",
                statistics.IssuedCopies.ToString()));

            cards.Controls.Add(CreateMetricCard(
                "Читателей",
                statistics.TotalReaders.ToString()));

            cards.Controls.Add(CreateMetricCard(
                "Просроченных выдач",
                statistics.OverdueLoans.ToString()));

            cards.Controls.Add(CreateMetricCard(
                "Заблокированных читателей",
                statistics.BlockedReaders.ToString()));

            cards.Controls.Add(CreateMetricCard(
                "Активных бронирований",
                statistics.ActiveReservations.ToString()));

            _bodyPanel.Controls.Add(cards);
        }
        catch (Exception exception)
        {
            _statusLabel.Text = "Не удалось загрузить показатели.";

            var errorLabel = new Label
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                MaximumSize = new Size(850, 0),
                ForeColor = Color.FromArgb(185, 28, 28),
                Font = new Font("Segoe UI", 10F),
                Text =
                    "Не удалось получить данные из PostgreSQL. " +
                    "Проверьте, запущен ли сервер, создана ли база " +
                    "и корректна ли строка подключения в appsettings.json." +
                    Environment.NewLine +
                    Environment.NewLine +
                    $"Подробности: {exception.Message}"
            };

            _bodyPanel.Controls.Add(errorLabel);
        }
    }

    private static Control CreateMetricCard(string title, string value)
    {
        var card = new Panel
        {
            Width = 245,
            Height = 132,
            Margin = new Padding(0, 0, 16, 16),
            Padding = new Padding(16),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        var titleLabel = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 48,
            ForeColor = Color.FromArgb(107, 114, 128),
            Font = new Font("Segoe UI", 10F),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var valueLabel = new Label
        {
            Text = value,
            Dock = DockStyle.Fill,
            ForeColor = TextColor,
            Font = new Font("Segoe UI", 25F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };

        card.Controls.Add(valueLabel);
        card.Controls.Add(titleLabel);

        return card;
    }

    private Task ShowPlaceholder(string title)
    {
        _pageTitleLabel.Text = title;
        _statusLabel.Text = "Раздел будет разработан на следующем этапе.";
        _bodyPanel.Controls.Clear();

        var label = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ForeColor = Color.FromArgb(75, 85, 99),
            Font = new Font("Segoe UI", 12F),
            Text = $"Раздел «{title}» будет реализован далее."
        };

        _bodyPanel.Controls.Add(label);

        return Task.CompletedTask;
    }
}