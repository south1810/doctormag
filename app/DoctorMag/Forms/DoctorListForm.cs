using DoctorMag.Data;
using DoctorMag.Models;
using DoctorMag.Services;
using DoctorMag.UI;

namespace DoctorMag.Forms;

/// <summary>Главный экран: витрина сотрудников центра с поиском, сортировкой и фильтрацией.</summary>
internal sealed class DoctorListForm : Form
{
    private const string ResetFilter = "Сбросить фильтрацию";

    private readonly bool _guest;
    private readonly bool _staff;

    private readonly TextBox _search = Theme.Input(300);
    private readonly ComboBox _statusFilter = new();
    private readonly ComboBox _visitTypeFilter = new();
    private readonly ComboBox _positionFilter = new();
    private readonly ComboBox _shiftFilter = new();
    private readonly ComboBox _sortBox = new();
    private readonly Label _counter = new();
    private readonly FlowLayoutPanel _list = new();

    private readonly List<Doctor> _doctors = new();
    private List<Doctor> _filtered = new();
    private DoctorCard? _selected;

    private bool _suspended;

    public bool LogoutRequested { get; private set; }

    public DoctorListForm()
    {
        _guest = Session.IsGuest;
        _staff = Session.IsStaff;

        Theme.ApplyChrome(this, "ДокторМаг — сотрудники центра");
        ClientSize = new Size(1340, 880);
        MinimumSize = new Size(1160, 780);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Theme.Background
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 132F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildFilters(), 0, 1);
        root.Controls.Add(BuildActions(), 0, 2);
        root.Controls.Add(BuildList(), 0, 3);
        root.Controls.Add(BuildCounter(), 0, 4);
        Controls.Add(root);

        LoadFilters();
        Reload();

        Shown += (_, _) => _search.Focus();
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

        var logout = Theme.HeaderButton(_guest ? "На экран входа" : "Выйти");
        logout.Size = new Size(150, 40);
        logout.Location = new Point(388, 19);
        logout.Click += (_, _) =>
        {
            LogoutRequested = true;
            Close();
        };

        right.Controls.Add(who);
        right.Controls.Add(logout);

        return Theme.Header(_guest ? "ДокторМаг — сотрудники центра" : "ДокторМаг — сотрудники центра", right);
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
            "По ФИО (А–Я)",
            "По ФИО (Я–А)",
            "По направлению (А–Я)",
            "По направлению (Я–А)"
        });
        _sortBox.SelectedIndex = 0;
        _sortBox.SelectedIndexChanged += (_, _) => ApplyFilter();

        var statusCaption = Theme.Caption("Статус:");
        var visitCaption = Theme.Caption("Тип посещения:");
        var positionCaption = Theme.Caption("Направление:");
        var shiftCaption = Theme.Caption("Смена:");

        Prepare(_statusFilter, 190);
        Prepare(_visitTypeFilter, 210);
        Prepare(_positionFilter, 230);
        Prepare(_shiftFilter, 200);

        _statusFilter.SelectedIndexChanged += (_, _) => OnFilterChanged(_statusFilter);
        _visitTypeFilter.SelectedIndexChanged += (_, _) => OnFilterChanged(_visitTypeFilter);
        _positionFilter.SelectedIndexChanged += (_, _) => OnFilterChanged(_positionFilter);
        _shiftFilter.SelectedIndexChanged += (_, _) => OnFilterChanged(_shiftFilter);

        panel.Controls.Add(searchCaption);
        panel.Controls.Add(_search);
        panel.Controls.Add(sortCaption);
        panel.Controls.Add(_sortBox);
        panel.Controls.Add(statusCaption);
        panel.Controls.Add(_statusFilter);
        panel.Controls.Add(visitCaption);
        panel.Controls.Add(_visitTypeFilter);
        panel.Controls.Add(positionCaption);
        panel.Controls.Add(_positionFilter);
        panel.Controls.Add(shiftCaption);
        panel.Controls.Add(_shiftFilter);

        const int row1 = 10;
        const int row2 = 60;
        var x = 18;

        searchCaption.Location = new Point(x, row1 + 2);
        x = searchCaption.Right + 8;
        _search.Location = new Point(x, row1);
        _search.Size = new Size(320, 28);
        x = _search.Right + 34;

        sortCaption.Location = new Point(x, row1 + 2);
        x = sortCaption.Right + 8;
        _sortBox.Location = new Point(x, row1 - 1);
        _sortBox.Size = new Size(300, 28);

        x = 18;
        statusCaption.Location = new Point(x, row2 + 2);
        x = statusCaption.Right + 8;
        _statusFilter.Location = new Point(x, row2 - 1);
        x = _statusFilter.Right + 26;

        visitCaption.Location = new Point(x, row2 + 2);
        x = visitCaption.Right + 8;
        _visitTypeFilter.Location = new Point(x, row2 - 1);
        x = _visitTypeFilter.Right + 26;

        positionCaption.Location = new Point(x, row2 + 2);
        x = positionCaption.Right + 8;
        _positionFilter.Location = new Point(x, row2 - 1);
        x = _positionFilter.Right + 26;

        shiftCaption.Location = new Point(x, row2 + 2);
        x = shiftCaption.Right + 8;
        _shiftFilter.Location = new Point(x, row2 - 1);

        return panel;
    }

    private static void Prepare(ComboBox combo, int width)
    {
        combo.DropDownStyle = ComboBoxStyle.DropDownList;
        combo.Font = Theme.Body;
        combo.Size = new Size(width, 28);
        combo.Items.Add(ResetFilter);
        combo.SelectedIndex = 0;
    }

    private Control BuildActions()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        panel.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Theme.Line });

        if (_staff)
        {
            var add = Theme.PrimaryButton("Добавить запись");
            add.Size = new Size(190, 40);
            add.Location = new Point(18, 9);
            add.Click += (_, _) => AddVisit();
            panel.Controls.Add(add);

            var visits = Theme.SecondaryButton("Записи на посещение");
            visits.Size = new Size(220, 40);
            visits.Location = new Point(222, 9);
            visits.Click += (_, _) => OpenVisits();
            panel.Controls.Add(visits);

            panel.Controls.Add(new Label
            {
                Text = "Выберите сотрудника в списке, чтобы записать пациента на приём.",
                Font = Theme.Body,
                ForeColor = Theme.Muted,
                AutoSize = true,
                Location = new Point(458, 18)
            });
        }
        else
        {
            panel.Controls.Add(new Label
            {
                Text = _guest
                    ? "Гостевой режим: доступен только просмотр сотрудников центра."
                    : "Здесь можно записаться на приём: выберите сотрудника центра.",
                Font = Theme.Body,
                ForeColor = Theme.Muted,
                AutoSize = true,
                Location = new Point(18, 18)
            });
        }

        return panel;
    }

    private Control BuildList()
    {
        _list.Dock = DockStyle.Fill;
        _list.FlowDirection = FlowDirection.TopDown;
        _list.WrapContents = false;
        _list.AutoScroll = true;
        _list.BackColor = Theme.ListBack;
        _list.Padding = new Padding(8);
        _list.ClientSizeChanged += (_, _) => ResizeCards();
        return _list;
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

    private void LoadFilters()
    {
        try
        {
            _suspended = true;
            foreach (var status in DoctorService.GetStatuses())
            {
                _statusFilter.Items.Add(status.Name);
            }

            foreach (var type in DoctorService.GetVisitTypes())
            {
                _visitTypeFilter.Items.Add(type.Name);
            }

            foreach (var position in DoctorService.GetPositions())
            {
                _positionFilter.Items.Add(position);
            }

            foreach (var shift in DoctorService.GetShifts())
            {
                _shiftFilter.Items.Add(shift.Name);
            }

            _statusFilter.SelectedIndex = 0;
            _visitTypeFilter.SelectedIndex = 0;
            _positionFilter.SelectedIndex = 0;
            _shiftFilter.SelectedIndex = 0;
        }
        catch (Exception exception)
        {
            ShowDatabaseError(exception);
        }
        finally
        {
            _suspended = false;
        }
    }

    private void Reload()
    {
        try
        {
            _doctors.Clear();
            _doctors.AddRange(DoctorService.GetAll());
            ApplyFilter();
        }
        catch (Exception exception)
        {
            ShowDatabaseError(exception);
        }
    }

    private void OnFilterChanged(ComboBox source)
    {
        if (_suspended)
        {
            return;
        }

        if (source.SelectedIndex == 0)
        {
            _suspended = true;
            _statusFilter.SelectedIndex = 0;
            _visitTypeFilter.SelectedIndex = 0;
            _positionFilter.SelectedIndex = 0;
            _shiftFilter.SelectedIndex = 0;
            _suspended = false;
        }

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var query = _search.Text.Trim().ToLowerInvariant();
        IEnumerable<Doctor> items = _doctors;

        if (_statusFilter.SelectedIndex > 0 && _statusFilter.SelectedItem is string status)
        {
            items = items.Where(d => d.StatusName == status);
        }

        if (_visitTypeFilter.SelectedIndex > 0 && _visitTypeFilter.SelectedItem is string visitType)
        {
            items = items.Where(d => d.VisitType == visitType);
        }

        if (_positionFilter.SelectedIndex > 0 && _positionFilter.SelectedItem is string position)
        {
            items = items.Where(d => d.Position == position);
        }

        if (_shiftFilter.SelectedIndex > 0 && _shiftFilter.SelectedItem is string shift)
        {
            items = items.Where(d => d.ShiftName == shift);
        }

        if (query.Length > 0)
        {
            items = items.Where(d => d.SearchText.Contains(query, StringComparison.Ordinal));
        }

        var result = items.ToList();
        result = _sortBox.SelectedIndex switch
        {
            1 => result.OrderBy(d => d.FullName, StringComparer.CurrentCulture).ToList(),
            2 => result.OrderByDescending(d => d.FullName, StringComparer.CurrentCulture).ToList(),
            3 => result.OrderBy(d => d.Position, StringComparer.CurrentCulture).ThenBy(d => d.FullName).ToList(),
            4 => result.OrderByDescending(d => d.Position, StringComparer.CurrentCulture).ThenBy(d => d.FullName).ToList(),
            _ => result.OrderBy(d => d.Id).ToList()
        };

        _filtered = result;
        RenderCards();
        UpdateCounter();
    }

    private void RenderCards()
    {
        _list.SuspendLayout();
        foreach (Control control in _list.Controls.Cast<Control>().ToList())
        {
            control.Dispose();
        }

        _list.Controls.Clear();
        _selected = null;

        foreach (var doctor in _filtered)
        {
            var card = new DoctorCard(doctor);
            card.SelectMark.Visible = _staff;
            card.SelectMark.CheckedChanged += (sender, _) =>
            {
                if (sender is RadioButton { Checked: true } mark && mark.Parent is DoctorCard owner)
                {
                    SelectCard(owner);
                }
            };

            card.Click += (_, _) => SelectCard(card);
            foreach (var child in card.Controls.Cast<Control>())
            {
                if (child is not RadioButton)
                {
                    child.Click += (_, _) => SelectCard(card);
                }
            }

            _list.Controls.Add(card);
        }

        ResizeCards();
        _list.ResumeLayout();
    }

    private void SelectCard(DoctorCard card)
    {
        foreach (var other in _list.Controls.OfType<DoctorCard>())
        {
            if (!ReferenceEquals(other, card))
            {
                other.SelectMark.Checked = false;
            }
        }

        _selected = card;
        if (!card.Doctor.IsAvailable)
        {
            MessageBox.Show(this,
                $"Сотрудник «{card.Doctor.FullName}» временно отсутствует ({card.Doctor.StatusName}). " +
                "Записать к нему пациента нельзя.",
                "Запись недоступна", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ResizeCards()
    {
        var cards = _list.Controls.OfType<DoctorCard>().ToList();
        var needed = cards.Sum(c => c.Height + c.Margin.Vertical) + _list.Padding.Vertical;
        var hasScroll = needed > _list.ClientSize.Height;

        var width = _list.ClientSize.Width - 30;
        if (hasScroll)
        {
            width -= SystemInformation.VerticalScrollBarWidth;
        }

        foreach (var card in cards)
        {
            card.SetCardWidth(width);
        }
    }

    private void UpdateCounter()
    {
        _counter.Text = $"Показано {_filtered.Count} из {_doctors.Count}";
    }

    private void AddVisit()
    {
        if (_selected is null)
        {
            MessageBox.Show(this,
                "Выберите сотрудника в списке (переключатель «Выбрать»), затем нажмите «Добавить запись».",
                "Сотрудник не выбран", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!_selected.Doctor.IsAvailable)
        {
            MessageBox.Show(this,
                $"Сотрудник «{_selected.Doctor.FullName}» временно отсутствует " +
                $"({_selected.Doctor.StatusName}). Записать к нему пациента нельзя.",
                "Запись недоступна", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (VisitForm.Open(_selected.Doctor, null, this))
        {
            Reload();
        }
    }

    private void OpenVisits()
    {
        using var form = new VisitListForm();
        form.ShowDialog(this);
        Reload();
    }

    /// <summary>Служебный метод для иллюстраций документации.</summary>
    internal void DemoApply(string search, string? status, string? visitType, string? position,
        string? shift, int sort)
    {
        _suspended = true;
        SetItem(_statusFilter, status);
        SetItem(_visitTypeFilter, visitType);
        SetItem(_positionFilter, position);
        SetItem(_shiftFilter, shift);
        if (sort >= 0 && sort < _sortBox.Items.Count)
        {
            _sortBox.SelectedIndex = sort;
        }

        _suspended = false;
        _search.Text = search;
        ApplyFilter();
    }

    /// <summary>Служебный метод: выбрать сотрудника для иллюстраций.</summary>
    internal void DemoSelect(string fullName)
    {
        var card = _list.Controls.OfType<DoctorCard>()
            .FirstOrDefault(c => c.Doctor.FullName == fullName);
        if (card is not null)
        {
            card.SelectMark.Checked = true;
            SelectCard(card);
        }
    }

    private static void SetItem(ComboBox combo, string? value)
    {
        var index = value is null ? 0 : combo.Items.IndexOf(value);
        combo.SelectedIndex = index < 0 ? 0 : index;
    }

    private void ShowDatabaseError(Exception exception)
    {
        MessageBox.Show(this, "Ошибка работы с базой данных.\n\n" + exception.Message,
            "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
