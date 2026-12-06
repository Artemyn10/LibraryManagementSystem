using LibraryManagementSystem.Data;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Forms;

public sealed class AuthorsGenresForm : UserControl
{
    public AuthorsGenresForm(
        DbContextOptions<LibraryDbContext> options)
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 247, 250);

        var service = new AuthorGenreService(options);
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill
        };

        var authorsPage = new TabPage("Авторы");
        authorsPage.Controls.Add(new NameListTab(
            "ФИО автора",
            200,
            service.GetAuthorsAsync,
            service.SaveAuthorAsync,
            service.DeleteAuthorAsync)
        {
            Dock = DockStyle.Fill
        });

        var genresPage = new TabPage("Жанры");
        genresPage.Controls.Add(new NameListTab(
            "Название жанра",
            100,
            service.GetGenresAsync,
            service.SaveGenreAsync,
            service.DeleteGenreAsync)
        {
            Dock = DockStyle.Fill
        });

        tabs.TabPages.Add(authorsPage);
        tabs.TabPages.Add(genresPage);
        Controls.Add(tabs);
    }
}

internal sealed class NameListTab : UserControl
{
    private readonly string _nameLabel;
    private readonly int _maximumLength;
    private readonly Func<CancellationToken, Task<List<CatalogNameItem>>> _load;
    private readonly Func<int?, string, CancellationToken, Task> _save;
    private readonly Func<int, CancellationToken, Task> _delete;

    private readonly TextBox _nameBox = new();
    private readonly DataGridView _grid = new();

    public NameListTab(
        string nameLabel,
        int maximumLength,
        Func<CancellationToken, Task<List<CatalogNameItem>>> load,
        Func<int?, string, CancellationToken, Task> save,
        Func<int, CancellationToken, Task> delete)
    {
        _nameLabel = nameLabel;
        _maximumLength = maximumLength;
        _load = load;
        _save = save;
        _delete = delete;

        Dock = DockStyle.Fill;
        BuildLayout();

        Load += async (_, _) => await ReloadAsync();
    }

    private void BuildLayout()
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 84,
            WrapContents = true,
            Padding = new Padding(8)
        };

        toolbar.Controls.Add(new Label
        {
            Text = _nameLabel,
            AutoSize = true,
            Margin = new Padding(4, 10, 4, 4)
        });

        _nameBox.Width = 280;
        _nameBox.MaxLength = _maximumLength;
        toolbar.Controls.Add(_nameBox);

        toolbar.Controls.Add(CreateButton(
            "Новая запись",
            ClearEditor));

        toolbar.Controls.Add(CreateButton(
            "Сохранить",
            async () => await SaveAsync()));

        toolbar.Controls.Add(CreateButton(
            "Обновить",
            async () => await ReloadAsync()));

        toolbar.Controls.Add(CreateButton(
            "Удалить",
            async () => await DeleteAsync(),
            UiButtonRole.Danger));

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

        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(CatalogNameItem.Name),
            HeaderText = _nameLabel,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        });

        _grid.SelectionChanged += (_, _) =>
        {
            if (_grid.CurrentRow?.DataBoundItem
                is CatalogNameItem selected)
            {
                _nameBox.Text = selected.Name;
            }
        };

        Controls.Add(_grid);
        Controls.Add(toolbar);
    }

    private async Task ReloadAsync()
    {
        try
        {
            _grid.DataSource = await _load(CancellationToken.None);
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async Task SaveAsync()
    {
        try
        {
            var selected =
                _grid.CurrentRow?.DataBoundItem as CatalogNameItem;

            await _save(
                selected?.Id,
                _nameBox.Text,
                CancellationToken.None);

            ClearEditor();
            await ReloadAsync();
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private async Task DeleteAsync()
    {
        var selected =
            _grid.CurrentRow?.DataBoundItem as CatalogNameItem;

        if (selected is null)
        {
            ShowInformation("Выберите запись в таблице.");
            return;
        }

        var confirmation = MessageBox.Show(
            this,
            $"Удалить запись «{selected.Name}»?",
            "Подтверждение удаления",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirmation != DialogResult.Yes)
        {
            return;
        }

        try
        {
            await _delete(selected.Id, CancellationToken.None);
            ClearEditor();
            await ReloadAsync();
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private void ClearEditor()
    {
        _grid.ClearSelection();
        _grid.CurrentCell = null;
        _nameBox.Clear();
    }

    private static Button CreateButton(string text, Action action, UiButtonRole role = UiButtonRole.Primary)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 32,
            Margin = new Padding(4),
            Cursor = Cursors.Hand
        };

        button.Click += (_, _) => action();
        UiButtonTheme.Apply(button, role);
        return button;
    }

    private static Button CreateButton(
        string text,
        Func<Task> action,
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

        button.Click += async (_, _) => await action();
        UiButtonTheme.Apply(button, role);
        return button;
    }

    private void ShowInformation(string message)
    {
        MessageBox.Show(
            this,
            message,
            "Авторы и жанры",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void ShowError(Exception exception)
    {
        MessageBox.Show(
            this,
            exception.Message,
            "Авторы и жанры",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}