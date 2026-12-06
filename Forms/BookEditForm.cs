using LibraryManagementSystem.Data;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Forms;

public sealed class BookEditForm : Form
{
    private readonly BookService _bookService;
    private readonly BookListItem? _book;

    private readonly TextBox _isbnBox = new();
    private readonly TextBox _titleBox = new();
    private readonly ComboBox _authorBox = new();
    private readonly ComboBox _genreBox = new();
    private readonly NumericUpDown _yearBox = new();
    private readonly NumericUpDown _copiesBox = new();

    public BookEditForm(
        DbContextOptions<LibraryDbContext> options,
        BookListItem? book = null)
    {
        _bookService = new BookService(options);
        _book = book;

        Text = book is null ? "Добавление книги" : "Редактирование книги";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(560, 430);
        Font = new Font("Segoe UI", 10F);

        BuildLayout();

        Load += async (_, _) => await LoadLookupsAsync();
    }

    private void BuildLayout()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 2,
            RowCount = 7
        };

        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (var index = 0; index < 6; index++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 16.66F));
        }

        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

        ConfigureTextBox(_isbnBox, 20);
        ConfigureTextBox(_titleBox, 300);

        ConfigureComboBox(_authorBox);
        ConfigureComboBox(_genreBox);

        _yearBox.Minimum = 1000;
        _yearBox.Maximum = DateTime.Today.Year + 1;
        _yearBox.Value = DateTime.Today.Year;

        _copiesBox.Minimum = 1;
        _copiesBox.Maximum = 100000;
        _copiesBox.Value = 1;

        AddField(layout, 0, "ISBN", _isbnBox);
        AddField(layout, 1, "Название", _titleBox);
        AddField(layout, 2, "Автор", _authorBox);
        AddField(layout, 3, "Жанр", _genreBox);
        AddField(layout, 4, "Год издания", _yearBox);
        AddField(layout, 5, "Всего экземпляров", _copiesBox);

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
            Height = 34,
            DialogResult = DialogResult.None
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

        layout.Controls.Add(buttons, 0, 6);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);

        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    private async Task LoadLookupsAsync()
    {
        try
        {
            BindComboBox(
                _authorBox,
                "Выберите автора",
                await _bookService.GetAuthorsAsync());

            BindComboBox(
                _genreBox,
                "Выберите жанр",
                await _bookService.GetGenresAsync());

            if (_book is null)
            {
                return;
            }

            _isbnBox.Text = _book.ISBN;
            _titleBox.Text = _book.Title;
            _yearBox.Value = _book.PublicationYear;
            _copiesBox.Value = _book.TotalCopies;

            SelectLookup(_authorBox, _book.AuthorId);
            SelectLookup(_genreBox, _book.GenreId);
        }
        catch (Exception exception)
        {
            ShowError(exception.Message);
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    private async Task SaveAsync()
    {
        try
        {
            var authorId = GetSelectedId(_authorBox);
            var genreId = GetSelectedId(_genreBox);

            await _bookService.SaveAsync(new BookEditModel(
                _book?.Id,
                _isbnBox.Text,
                _titleBox.Text,
                authorId,
                genreId,
                decimal.ToInt32(_yearBox.Value),
                decimal.ToInt32(_copiesBox.Value)));

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception exception)
        {
            ShowError(exception.Message);
        }
    }

    private static void AddField(
        TableLayoutPanel layout,
        int row,
        string labelText,
        Control input)
    {
        var label = new Label
        {
            Text = labelText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        input.Dock = DockStyle.Fill;
        input.Margin = new Padding(4, 7, 4, 7);

        layout.Controls.Add(label, 0, row);
        layout.Controls.Add(input, 1, row);
    }

    private static void ConfigureTextBox(TextBox textBox, int maxLength)
    {
        textBox.MaxLength = maxLength;
    }

    private static void ConfigureComboBox(ComboBox comboBox)
    {
        comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
    }

    private static void BindComboBox(
        ComboBox comboBox,
        string prompt,
        List<BookLookupItem> items)
    {
        var values = new List<BookLookupItem>
        {
            new(0, prompt)
        };

        values.AddRange(items);

        comboBox.DisplayMember = nameof(BookLookupItem.Name);
        comboBox.ValueMember = nameof(BookLookupItem.Id);
        comboBox.DataSource = values;
        comboBox.SelectedIndex = 0;
    }

    private static void SelectLookup(ComboBox comboBox, int id)
    {
        for (var index = 0; index < comboBox.Items.Count; index++)
        {
            if (comboBox.Items[index] is BookLookupItem item &&
                item.Id == id)
            {
                comboBox.SelectedIndex = index;
                return;
            }
        }
    }

    private static int GetSelectedId(ComboBox comboBox)
    {
        return comboBox.SelectedItem is BookLookupItem item
            ? item.Id
            : 0;
    }

    private void ShowError(string message)
    {
        MessageBox.Show(
            this,
            message,
            "Проверьте данные книги",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}