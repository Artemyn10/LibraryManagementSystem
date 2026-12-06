using LibraryManagementSystem.Data;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Forms;

public sealed class ImportForm : UserControl
{
    private readonly CsvImportService _importService;

    private readonly TextBox _booksPath = CreatePathBox();
    private readonly TextBox _readersPath = CreatePathBox();
    private readonly TextBox _loansPath = CreatePathBox();
    private readonly TextBox _output = new();
    private readonly Button _importButton = new();

    public ImportForm(
        DbContextOptions<LibraryDbContext> options,
        int blockingOverdueDays)
    {
        _importService = new CsvImportService(
            options,
            blockingOverdueDays);

        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 247, 250);

        BuildLayout();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            ColumnCount = 1,
            RowCount = 3
        };

        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var filesPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 3,
            RowCount = 3,
            Padding = new Padding(0, 0, 0, 12)
        };

        filesPanel.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 145));
        filesPanel.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));
        filesPanel.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 110));

        AddFileRow(filesPanel, 0, "Книги.csv", _booksPath,
            () => SelectFile(_booksPath));
        AddFileRow(filesPanel, 1, "Читатели.csv", _readersPath,
            () => SelectFile(_readersPath));
        AddFileRow(filesPanel, 2, "Выдачи.csv", _loansPath,
            () => SelectFile(_loansPath));

        _importButton.Text = "Импортировать";
        _importButton.AutoSize = true;
        _importButton.Height = 36;
        _importButton.Anchor = AnchorStyles.Left;
        UiButtonTheme.Apply(_importButton);
        _importButton.Click += async (_, _) => await ImportAsync();

        var statusLabel = new Label
        {
            Text = "Результат импорта",
            AutoSize = true,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _output.Dock = DockStyle.Fill;
        _output.Multiline = true;
        _output.ReadOnly = true;
        _output.ScrollBars = ScrollBars.Vertical;
        _output.WordWrap = true;
        _output.BackColor = Color.White;

        root.Controls.Add(filesPanel, 0, 0);
        root.Controls.Add(_importButton, 0, 1);
        root.Controls.Add(_output, 0, 2);

        Controls.Add(root);
        Controls.Add(statusLabel);
    }

    private static void AddFileRow(
        TableLayoutPanel panel,
        int row,
        string label,
        TextBox pathBox,
        Action selectFile)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        panel.Controls.Add(new Label
        {
            Text = label,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, row);

        pathBox.Dock = DockStyle.Fill;
        pathBox.Margin = new Padding(4, 6, 8, 6);
        panel.Controls.Add(pathBox, 1, row);

        var browseButton = new Button
        {
            Text = "Обзор...",
            Dock = DockStyle.Fill,
            Margin = new Padding(2, 4, 2, 4)
        };

        UiButtonTheme.Apply(browseButton, UiButtonRole.Secondary);
        browseButton.Click += (_, _) => selectFile();
        panel.Controls.Add(browseButton, 2, row);
    }

    private static TextBox CreatePathBox()
    {
        return new TextBox
        {
            ReadOnly = true
        };
    }

    private void SelectFile(TextBox target)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Выберите CSV-файл",
            Filter = "CSV-файлы (*.csv)|*.csv|Все файлы (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            target.Text = dialog.FileName;
        }
    }

    private async Task ImportAsync()
    {
        if (string.IsNullOrWhiteSpace(_booksPath.Text) ||
            string.IsNullOrWhiteSpace(_readersPath.Text) ||
            string.IsNullOrWhiteSpace(_loansPath.Text))
        {
            ShowError("Выберите все три файла: книги, читатели и выдачи.");
            return;
        }

        _importButton.Enabled = false;
        _output.Clear();
        _output.ForeColor = Color.Black;
        _output.Text = "Импорт выполняется...";

        try
        {
            var result = await _importService.ImportAllAsync(
                _booksPath.Text,
                _readersPath.Text,
                _loansPath.Text);

            var report =
                $"Импорт завершён.\r\n" +
                $"Книг добавлено: {result.BooksImported}\r\n" +
                $"Читателей добавлено: {result.ReadersImported}\r\n" +
                $"Выдач добавлено: {result.LoansImported}";

            if (result.Errors.Count > 0)
            {
                report += "\r\n\r\nОшибки и пропущенные строки:\r\n" +
                          string.Join("\r\n", result.Errors);

                _output.ForeColor = Color.DarkOrange;
            }

            _output.Text = report;
        }
        catch (Exception exception)
        {
            _output.ForeColor = Color.DarkRed;
            _output.Text = exception.ToString();
        }
        finally
        {
            _importButton.Enabled = true;
        }
    }

    private void ShowError(string message)
    {
        MessageBox.Show(
            this,
            message,
            "Импорт CSV",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }
}