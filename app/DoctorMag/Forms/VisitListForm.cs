using DoctorMag.Data;
using DoctorMag.Models;
using DoctorMag.Services;
using DoctorMag.UI;

namespace DoctorMag.Forms;

/// <summary>Список записей на посещение: для сотрудника — все, для пациента — только свои.</summary>
internal sealed class VisitListForm : Form
{
    private readonly bool _staff;
    private readonly Patient? _patient;

    private readonly DataGridView _grid = new();
    private readonly TextBox _search = Theme.Input(320);
    private readonly ComboBox _sortBox = new();
    private readonly ComboBox _statusFilter = new();
    private readonly Label _counter = new();

    private List<VisitSummary> _visits = new();
    private List<VisitSummary> _filtered = new();

    public bool LogoutRequested { get; private set; }

    public VisitListForm()
    {
        _staff = Session.IsStaff;
        _patient = Session.Patient;

        Theme.ApplyChrome(this, "ДокторМаг — записи на посещение");

        ClientSize = new Size(1340, 880);
        MinimumSize = new Size(1160, 760);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Theme.Background
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildFilters(), 0, 1);
        root.Controls.Add(BuildActions(), 0, 2);
        root.Controls.Add(BuildGrid(), 0, 3);
        root.Controls.Add(BuildCounter(), 0, 4);
        Controls.Add(root);

        LoadStatuses();
        LoadVisits();
    }

    private Control BuildHeader()
    {
        var right = new Panel { Dock = DockStyle.Right, Width = 540, BackColor = Color.Transparent };

        var who = new Label
        {
            Text = Session.Caption,
            Font = Theme.BodyBold,
            ForeColor = Theme.Ink,
            TextAlign = ContentAlignment.MiddleRight,
            AutoSize = false,
            Size = new Size(380, 46),
            Location = new Point(0, 16)
        };

        var logout = Theme.HeaderButton("Выйти");
        logout.Size = new Size(150, 40);
        logout.Location = new Point(388, 19);
        logout.Click += (_, _) =>
        {
            LogoutRequested = true;
            Close();
        };

        right.Controls.Add(who);
        right.Controls.Add(logout);

        var title = _staff ? "ДокторМаг — записи на посещение" : "ДокторМаг — история посещений";
        return Theme.Header(title, right);
    }

    private Control BuildFilters()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };

        var searchCaption = Theme.Caption("Поиск:");
        _search.PlaceholderText = "поиск по всем полям";
        _search.TextChanged += (_, _) => ApplyFilter();

        var sortCaption = Theme.Caption("Сортировка:");
        _sortBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _sortBox.Font = Theme.Body;
        _sortBox.Items.AddRange(new object[]
        {
            "Без сортировки",
            "По дате посещения (по возрастанию)",
            "По дате посещения (по убыванию)"
        });
        _sortBox.SelectedIndex = 0;
        _sortBox.SelectedIndexChanged += (_, _) => ApplyFilter();

        var statusCaption = Theme.Caption("Статус посещения:");
        _statusFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        _statusFilter.Font = Theme.Body;
        _statusFilter.Size = new Size(200, 28);
        _statusFilter.Items.Add("Сбросить фильтрацию");
        _statusFilter.SelectedIndex = 0;
        _statusFilter.SelectedIndexChanged += (_, _) =>
        {
            if (_statusFilter.SelectedIndex == 0 && _statusFilter.Items.Count > 1)
            {
                _statusFilter.SelectedIndex = 0;
            }

            ApplyFilter();
        };

        panel.Controls.Add(searchCaption);
        panel.Controls.Add(_search);
        panel.Controls.Add(sortCaption);
        panel.Controls.Add(_sortBox);
        panel.Controls.Add(statusCaption);
        panel.Controls.Add(_statusFilter);

        const int row = 18;
        var x = 18;
        searchCaption.Location = new Point(x, row + 2);
        x = searchCaption.Right + 8;
        _search.Location = new Point(x, row);
        _search.Size = new Size(320, 28);
        x = _search.Right + 30;

        sortCaption.Location = new Point(x, row + 2);
        x = sortCaption.Right + 8;
        _sortBox.Location = new Point(x, row - 1);
        _sortBox.Size = new Size(320, 28);
        x = _sortBox.Right + 30;

        statusCaption.Location = new Point(x, row + 2);
        x = statusCaption.Right + 8;
        _statusFilter.Location = new Point(x, row - 1);

        return panel;
    }

    private Control BuildActions()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        panel.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Theme.Line });

        if (_staff)
        {
            var repeat = Theme.PrimaryButton("Повторный приём");
            repeat.Size = new Size(200, 40);
            repeat.Location = new Point(18, 9);
            repeat.Click += (_, _) => RepeatVisit();
            panel.Controls.Add(repeat);


            panel.Controls.Add(new Label
            {
                Text = "Выберите запись в таблице и нажмите «Повторный приём», чтобы записать пациента ещё раз. Новую запись удобнее оформлять из списка сотрудников центра.",
                Font = Theme.Body,
                ForeColor = Theme.Muted,
                AutoSize = true,
                Location = new Point(232, 18)
            });
        }
        else
        {
            panel.Controls.Add(new Label
            {
                Text = "Это история ваших посещений центра.",
                Font = Theme.Body,
                ForeColor = Theme.Muted,
                AutoSize = true,
                Location = new Point(18, 18)
            });
        }

        return panel;
    }

    private Control BuildGrid()
    {
        var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 8, 16, 8) };

        _grid.Dock = DockStyle.Fill;
        _grid.BackgroundColor = Color.White;
        _grid.BorderStyle = BorderStyle.FixedSingle;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.ReadOnly = true;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.RowHeadersVisible = false;
        _grid.Font = Theme.Body;
        _grid.ColumnHeadersDefaultCellStyle.Font = Theme.BodyBold;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Secondary;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Ink;
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Secondary;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersHeight = 44;
        _grid.RowTemplate.Height = 30;
        _grid.CellDoubleClick += (_, _) => RepeatVisit();

        AddColumn("№", 45);
        AddColumn("Пациент", 270);
        AddColumn("Полис ОМС", 180);
        AddColumn("Сотрудник центра", 200);
        AddColumn("Направление", 120);
        AddColumn("Дата и время посещения", 160);
        AddColumn("Тип посещения", 120);
        AddColumn("Первичность", 100);
        AddColumn("Статус", 120);
        AddColumn("Оформил", 120);

        host.Controls.Add(_grid);
        return host;
    }

    private void AddColumn(string header, int weight)
    {
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = header,
            Name = header,
            FillWeight = weight,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });
    }

    private Control BuildCounter()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        panel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.Line });

        _counter.AutoSize = false;
        _counter.Dock = DockStyle.Fill;
        _counter.Font = Theme.BodyBold;
        _counter.ForeColor = Theme.Ink;
        _counter.TextAlign = ContentAlignment.MiddleRight;
        _counter.Padding = new Padding(0, 0, 22, 0);
        panel.Controls.Add(_counter);
        return panel;
    }

    private void LoadStatuses()
    {
        try
        {
            foreach (var status in VisitService.GetStatuses())
            {
                _statusFilter.Items.Add(status.Name);
            }

            _statusFilter.SelectedIndex = 0;
        }
        catch (Exception exception)
        {
            ShowDatabaseError(exception);
        }
    }

    private void LoadVisits()
    {
        try
        {
            _visits = VisitService.GetAll(_patient?.Id);
            ApplyFilter();
        }
        catch (Exception exception)
        {
            ShowDatabaseError(exception);
        }
    }

    private void ApplyFilter()
    {
        var query = _search.Text.Trim().ToLowerInvariant();
        IEnumerable<VisitSummary> items = _visits;

        if (_statusFilter.SelectedIndex > 0 && _statusFilter.SelectedItem is string status)
        {
            items = items.Where(v => v.StatusName == status);
        }

        if (query.Length > 0)
        {
            items = items.Where(v => v.SearchText.Contains(query, StringComparison.Ordinal));
        }

        var result = items.ToList();
        result = _sortBox.SelectedIndex switch
        {
            1 => result.OrderBy(v => v.VisitDate).ThenBy(v => v.VisitTime).ToList(),
            2 => result.OrderByDescending(v => v.VisitDate).ThenByDescending(v => v.VisitTime).ToList(),
            _ => result.OrderBy(v => v.Id).ToList()
        };

        _filtered = result;
        Render();
    }

    private void Render()
    {
        _grid.Rows.Clear();
        foreach (var visit in _filtered)
        {
            _grid.Rows.Add(
                visit.Id,
                visit.PatientName,
                visit.PolicyNumber,
                visit.DoctorName,
                visit.DoctorPosition,
                visit.VisitMoment,
                visit.VisitType,
                visit.IsPrimary ? "Первичное" : "Повторное",
                visit.StatusName,
                visit.EmployeeName);
        }

        _counter.Text = $"Показано {_filtered.Count} из {_visits.Count}";
    }

    private VisitSummary? Selected =>
        _grid.CurrentRow is null || _grid.CurrentRow.Index < 0 ||
        _grid.CurrentRow.Index >= _filtered.Count
            ? null
            : _filtered[_grid.CurrentRow.Index];

    private void RepeatVisit()
    {
        if (!_staff)
        {
            return;
        }

        var visit = Selected;
        if (visit is null)
        {
            MessageBox.Show(this, "Выберите запись в таблице.", "Запись не выбрана",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var doctors = DoctorService.GetAll();
        var doctor = doctors.FirstOrDefault(d => d.Id == visit.DoctorId);
        if (doctor is null)
        {
            MessageBox.Show(this, "Не удалось определить сотрудника центра.", "Ошибка",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!doctor.IsAvailable)
        {
            MessageBox.Show(this,
                $"Сотрудник «{doctor.FullName}» временно отсутствует ({doctor.StatusName}). " +
                "Записать к нему пациента нельзя.",
                "Запись недоступна", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var patient = PatientService.FindByPolicy(visit.PolicyNumber);
        if (VisitForm.Open(doctor, patient, this, isRepeat: true))
        {
            LoadVisits();
        }
    }


    /// <summary>Служебный метод для иллюстраций документации.</summary>
    internal void DemoApply(string search, string? status, int sort)
    {
        if (!string.IsNullOrEmpty(status) && _statusFilter.Items.Contains(status))
        {
            _statusFilter.SelectedItem = status;
        }

        if (sort >= 0 && sort < _sortBox.Items.Count)
        {
            _sortBox.SelectedIndex = sort;
        }

        _search.Text = search;
        ApplyFilter();
    }

    private void ShowDatabaseError(Exception exception)
    {
        MessageBox.Show(this, "Ошибка работы с базой данных.\n\n" + exception.Message,
            "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
