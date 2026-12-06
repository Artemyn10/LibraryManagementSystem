using LibraryManagementSystem.Data;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Forms;

public sealed class BooksForm : UserControl
{
    private readonly DbContextOptions<LibraryDbContext> _options;
    private readonly BookService _bookService;

    private readonly TextBox _searchBox = new();
    private readonly ComboBox _authorFilter = new();
    private readonly ComboBox _genreFilter = new();
    private readonly CheckBox _availableOnly = new();
    private readonly DataGridView _grid = new();

    public BooksForm(DbContextOptions<LibraryDbContext> options)
    {
        _options = options;
        _bookService = new BookService(options);

        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 247, 250);
        Padding = new Padding(0, 0, 0, 8);

        BuildLayout();

        Load += async (_, _) => await InitializeAsync();
    }

    private void BuildLayout()
    {
        var filters = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 112,
            WrapContents = true,
            AutoScroll = true,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = BackColor,
            Padding = new Padding(0, 0, 0, 8)
        };

        _searchBox.Width = 210;
        _searchBox.PlaceholderText = "Название, автор, ISBN, жанр";

        ConfigureComboBox(_authorFilter, 150);
        ConfigureComboBox(_genreFilter, 150);

        _availableOnly.Text = "Только доступные";
        _availableOnly.AutoSize = true;
        _availableOnly.Margin = new Padding(8, 10, 8, 4);

        filters.Controls.Add(CreateLabel("Поиск"));
        filters.Controls.Add(_searchBox);
        filters.Controls.Add(CreateLabel("Автор"));
        filters.Controls.Add(_authorFilter);
        filters.Controls.Add(CreateLabel("Жанр"));
        filters.Controls.Add(_genreFilter);
        filters.Controls.Add(_availableOnly);
        filters.Controls.Add(CreateButton("Найти", async () => await LoadBooksAsync()));
        filters.Controls.Add(CreateButton("Сбросить", async () =>
        {
            _searchBox.Clear();
            _authorFilter.SelectedIndex = 0;
            _genreFilter.SelectedIndex = 0;
            _availableOnly.Checked = false;
            await LoadBooksAsync();
        }));
        filters.Controls.Add(CreateButton("Добавить", AddBookAsync));
        filters.Controls.Add(CreateButton("Изменить", EditBookAsync));
        filters.Controls.Add(CreateButton("Подробнее", ShowDetails));
        filters.Controls.Add(CreateButton("Удалить / архивировать", RemoveBookAsync, UiButtonRole.Danger));

        ConfigureGrid();

        Controls.Add(_grid);
        Controls.Add(filters);
    }

    private async Task InitializeAsync()
    {
        try
        {
            var authors = await _bookService.GetAuthorsAsync();
            var genres = await _bookService.GetGenresAsync();

            BindFilter(
                _authorFilter,
                "Все авторы",
                authors);

            BindFilter(
                _genreFilter,
                "Все жанры",
                genres);

            await LoadBooksAsync();
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async Task LoadBooksAsync()
    {
        try
        {
            var books = await _bookService.SearchAsync(
                _searchBox.Text,
                GetSelectedLookupId(_authorFilter),
                GetSelectedLookupId(_genreFilter),
                _availableOnly.Checked);

            _grid.DataSource = books;
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async Task AddBookAsync()
    {
        using var dialog = new BookEditForm(_options);

        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await LoadBooksAsync();
        }
    }

    private async Task EditBookAsync()
    {
        var selectedBook = GetSelectedBook();

        if (selectedBook is null)
        {
            MessageBox.Show(
                this,
                "Сначала выберите книгу в таблице.",
                "Редактирование",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        using var dialog = new BookEditForm(_options, selectedBook);

        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await LoadBooksAsync();
        }
    }

    private async Task RemoveBookAsync()
    {
        var selectedBook = GetSelectedBook();

        if (selectedBook is null)
        {
            MessageBox.Show(
                this,
                "Сначала выберите книгу в таблице.",
                "Удаление книги",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        var confirmation = MessageBox.Show(
            this,
            $"Удалить или архивировать книгу «{selectedBook.Title}»?",
            "Подтверждение",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirmation != DialogResult.Yes)
        {
            return;
        }

        try
        {
            var result = await _bookService.DeleteOrArchiveAsync(
                selectedBook.Id);

            MessageBox.Show(
                this,
                result,
                "Каталог книг",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            await LoadBooksAsync();
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private void ShowDetails()
    {
        var book = GetSelectedBook();

        if (book is null)
        {
            MessageBox.Show(
                this,
                "Сначала выберите книгу в таблице.",
                "Информация о книге",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        MessageBox.Show(
            this,
            $"Название: {book.Title}\n" +
            $"ISBN: {book.ISBN}\n" +
            $"Автор: {book.AuthorName}\n" +
            $"Жанр: {book.GenreName}\n" +
            $"Год издания: {book.PublicationYear}\n" +
            $"Всего экземпляров: {book.TotalCopies}\n" +
            $"Доступно: {book.AvailableCopies}\n" +
            $"Статус: {book.AvailabilityStatus}",
            "Информация о книге",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.AutoGenerateColumns = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.RowHeadersVisible = false;
        _grid.BackgroundColor = Color.White;
        _grid.BorderStyle = BorderStyle.FixedSingle;

        AddGridColumn("ISBN", "ISBN", 125);
        AddGridColumn("Title", "Название", 200);
        AddGridColumn("AuthorName", "Автор", 160);
        AddGridColumn("GenreName", "Жанр", 130);
        AddGridColumn("PublicationYear", "Год", 55);
        AddGridColumn("TotalCopies", "Всего", 55);
        AddGridColumn("AvailableCopies", "Доступно", 70);
        AddGridColumn("AvailabilityStatus", "Статус", 120);
    }

    private void AddGridColumn(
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

    private static void ConfigureComboBox(ComboBox comboBox, int width)
    {
        comboBox.Width = width;
        comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        comboBox.Margin = new Padding(3, 5, 8, 3);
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

    private static void BindFilter(
        ComboBox comboBox,
        string allLabel,
        List<BookLookupItem> items)
    {
        var values = new List<BookLookupItem>
        {
            new(0, allLabel)
        };

        values.AddRange(items);

        comboBox.DisplayMember = nameof(BookLookupItem.Name);
        comboBox.ValueMember = nameof(BookLookupItem.Id);
        comboBox.DataSource = values;
        comboBox.SelectedIndex = 0;
    }

    private static int? GetSelectedLookupId(ComboBox comboBox)
    {
        return comboBox.SelectedItem is BookLookupItem item && item.Id > 0
            ? item.Id
            : null;
    }

    private BookListItem? GetSelectedBook()
    {
        return _grid.CurrentRow?.DataBoundItem as BookListItem;
    }

    private void ShowError(Exception exception)
    {
        MessageBox.Show(
            this,
            exception.Message,
            "Ошибка каталога книг",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}