using System.Globalization;
using DoctorMag.Data;
using DoctorMag.Models;
using DoctorMag.Services;
using DoctorMag.UI;

namespace DoctorMag.Forms;

/// <summary>Оформление записи на посещение (первичной или повторной).</summary>
internal sealed class VisitForm : Form
{
    private static VisitForm? _opened;

    private readonly Doctor _doctor;
    private readonly Patient? _initialPatient;
    private readonly bool _isRepeat;

    private readonly TextBox _policy = Theme.Input(220);
    private readonly Label _patientInfo = new();
    private readonly ComboBox _visitType = new();
    private readonly DateTimePicker _visitDate = new();
    private readonly DateTimePicker _visitTime = new();
    private readonly Label _slotHint = new();
    private readonly RadioButton _primary = new();
    private readonly RadioButton _repeat = new();
    private readonly TextBox _comment = new();

    private Patient? _patient;

    private VisitForm(Doctor doctor, Patient? patient, bool isRepeat)
    {
        _doctor = doctor;
        _initialPatient = patient;
        _isRepeat = isRepeat;

        Theme.ApplyChrome(this, "ДокторМаг — запись на посещение");
        ClientSize = new Size(860, 720);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Background
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        root.Controls.Add(Theme.Header(isRepeat ? "Повторный приём" : "Запись на посещение"), 0, 0);
        root.Controls.Add(BuildBody(), 0, 1);
        Controls.Add(root);

        LoadVisitTypes();
        if (patient is not null)
        {
            SetPatient(patient);
        }

        UpdateSlotHint();
    }

    /// <summary>Открывает окно записи; второе окно одновременно открыть нельзя.</summary>
    public static bool Open(Doctor doctor, Patient? patient, IWin32Window owner, bool isRepeat = false)
    {
        if (_opened is { IsDisposed: false })
        {
            _opened.Activate();
            MessageBox.Show(owner, "Окно оформления записи уже открыто.",
                "Запись уже оформляется", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        using var form = new VisitForm(doctor, patient, isRepeat);
        _opened = form;
        try
        {
            return form.ShowDialog(owner) == DialogResult.OK;
        }
        finally
        {
            _opened = null;
        }
    }

    /// <summary>Создание окна для служебных иллюстраций.</summary>
    internal static VisitForm CreateForDemo(Doctor doctor, Patient? patient, bool isRepeat) =>
        new(doctor, patient, isRepeat);

    private Control BuildBody()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(26, 6, 26, 12) };

        var employee = Session.Employee;

        panel.Controls.Add(new Label
        {
            Text = $"Оформляет запись: {employee?.FullName} ({employee?.RoleName})",
            Font = Theme.BodyBold,
            ForeColor = Theme.Ink,
            AutoSize = true,
            Location = new Point(26, 8)
        });

        panel.Controls.Add(new Label
        {
            Text = $"Дата и время оформления: {DateTime.Now:dd.MM.yyyy HH:mm}   ·   " +
                   "идентификатор записи присваивается автоматически",
            Font = Theme.Body,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(26, 34)
        });

        // --- сотрудник центра
        var doctorBox = new Panel
        {
            Left = 26,
            Top = 66,
            Width = 800,
            Height = 86,
            BackColor = Theme.Secondary
        };
        doctorBox.Controls.Add(new Label
        {
            Text = "Сотрудник центра",
            Font = Theme.BodyBold,
            ForeColor = Theme.Ink,
            AutoSize = true,
            Location = new Point(12, 8)
        });
        doctorBox.Controls.Add(new Label
        {
            Text = $"{_doctor.FullName}",
            Font = Theme.Subtitle,
            ForeColor = Theme.Ink,
            AutoSize = true,
            Location = new Point(12, 30)
        });
        doctorBox.Controls.Add(new Label
        {
            Text = $"Направление: {_doctor.Position}   ·   Режим работы: {_doctor.ShiftName}, {_doctor.WorkHours}",
            Font = Theme.Body,
            ForeColor = Theme.Ink,
            AutoSize = true,
            Location = new Point(12, 56)
        });
        panel.Controls.Add(doctorBox);

        // --- пациент
        var patientCaption = Theme.Caption("Пациент (номер полиса ОМС)");
        patientCaption.Location = new Point(26, 164);
        panel.Controls.Add(patientCaption);

        _policy.Location = new Point(26, 186);
        _policy.Width = 260;
        panel.Controls.Add(_policy);

        var find = Theme.SecondaryButton("Найти пациента");
        find.Location = new Point(298, 184);
        find.Size = new Size(180, 32);
        find.Click += (_, _) => FindPatient();
        panel.Controls.Add(find);

        _patientInfo.AutoSize = false;
        _patientInfo.Size = new Size(340, 60);
        _patientInfo.Location = new Point(494, 176);
        _patientInfo.Font = Theme.Body;
        _patientInfo.ForeColor = Theme.Ink;
        panel.Controls.Add(_patientInfo);

        if (_initialPatient is not null)
        {
            _policy.ReadOnly = true;
            find.Enabled = false;
        }

        // --- направление (только чтение)
        var positionCaption = Theme.Caption("Наименование направления");
        positionCaption.Location = new Point(26, 240);
        panel.Controls.Add(positionCaption);

        panel.Controls.Add(new TextBox
        {
            Text = _doctor.Position,
            Font = Theme.Body,
            ReadOnly = true,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(240, 243, 250),
            Location = new Point(26, 262),
            Width = 260
        });

        // --- тип посещения
        var typeCaption = Theme.Caption("Тип посещения");
        typeCaption.Location = new Point(310, 240);
        panel.Controls.Add(typeCaption);

        _visitType.DropDownStyle = ComboBoxStyle.DropDownList;
        _visitType.Font = Theme.Body;
        _visitType.Location = new Point(310, 262);
        _visitType.Size = new Size(240, 28);
        panel.Controls.Add(_visitType);

        // --- дата и время
        var dateCaption = Theme.Caption("Дата посещения");
        dateCaption.Location = new Point(26, 306);
        panel.Controls.Add(dateCaption);

        _visitDate.Format = DateTimePickerFormat.Custom;
        _visitDate.CustomFormat = "dd.MM.yyyy";
        _visitDate.Font = Theme.Body;
        _visitDate.Location = new Point(26, 328);
        _visitDate.Size = new Size(180, 28);
        _visitDate.Value = DateTime.Today;
        panel.Controls.Add(_visitDate);

        var timeCaption = Theme.Caption("Время посещения");
        timeCaption.Location = new Point(226, 306);
        panel.Controls.Add(timeCaption);

        _visitTime.Format = DateTimePickerFormat.Custom;
        _visitTime.CustomFormat = "HH:mm";
        _visitTime.ShowUpDown = true;
        _visitTime.Font = Theme.Body;
        _visitTime.Location = new Point(226, 328);
        _visitTime.Size = new Size(120, 28);
        _visitTime.Value = DateTime.Today.Add(_doctor.StartTime);
        _visitTime.ValueChanged += (_, _) => UpdateSlotHint();
        panel.Controls.Add(_visitTime);

        _slotHint.AutoSize = false;
        _slotHint.Size = new Size(420, 46);
        _slotHint.Font = Theme.Small;
        _slotHint.ForeColor = Theme.Muted;
        _slotHint.Location = new Point(362, 312);
        panel.Controls.Add(_slotHint);

        // --- первичность
        var primaryCaption = Theme.Caption("Приём");
        primaryCaption.Location = new Point(26, 372);
        panel.Controls.Add(primaryCaption);

        _primary.Text = "Первичное";
        _primary.Font = Theme.Body;
        _primary.AutoSize = true;
        _primary.Location = new Point(26, 394);
        _primary.Checked = !_isRepeat;
        _primary.BackColor = Color.Transparent;
        panel.Controls.Add(_primary);

        _repeat.Text = "Повторное";
        _repeat.Font = Theme.Body;
        _repeat.AutoSize = true;
        _repeat.Location = new Point(160, 394);
        _repeat.Checked = _isRepeat;
        _repeat.BackColor = Color.Transparent;
        panel.Controls.Add(_repeat);

        // --- комментарий
        var commentCaption = Theme.Caption("Дополнительная информация");
        commentCaption.Location = new Point(26, 430);
        panel.Controls.Add(commentCaption);

        _comment.Font = Theme.Body;
        _comment.Multiline = true;
        _comment.BorderStyle = BorderStyle.FixedSingle;
        _comment.ScrollBars = ScrollBars.Vertical;
        _comment.Location = new Point(26, 452);
        _comment.Size = new Size(520, 76);
        panel.Controls.Add(_comment);

        // --- кнопки
        var cancel = Theme.SecondaryButton("Отмена");
        cancel.Location = new Point(470, 548);
        cancel.Size = new Size(160, 46);
        cancel.DialogResult = DialogResult.Cancel;

        var save = Theme.PrimaryButton("Оформить запись");
        save.Location = new Point(646, 548);
        save.Size = new Size(180, 46);
        save.Click += (_, _) => Save();

        AcceptButton = save;
        CancelButton = cancel;

        panel.Controls.Add(cancel);
        panel.Controls.Add(save);
        return panel;
    }

    private void LoadVisitTypes()
    {
        try
        {
            foreach (var type in DoctorService.GetVisitTypes())
            {
                _visitType.Items.Add(type.Name);
            }

            var index = _visitType.Items.IndexOf(_doctor.VisitType);
            _visitType.SelectedIndex = index >= 0 ? index : 0;
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "Не удалось загрузить типы посещения.\n\n" + exception.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void FindPatient()
    {
        var policy = _policy.Text.Trim();
        if (policy.Length == 0)
        {
            _patientInfo.Text = "Введите номер полиса ОМС.";
            return;
        }

        try
        {
            var patient = PatientService.FindByPolicy(policy);
            if (patient is null)
            {
                _patient = null;
                _patientInfo.ForeColor = Color.FromArgb(170, 40, 40);
                _patientInfo.Text = "Пациент с таким полисом не найден.";
                return;
            }

            SetPatient(patient);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "Не удалось выполнить поиск пациента.\n\n" + exception.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SetPatient(Patient patient)
    {
        _patient = patient;
        _policy.Text = patient.PolicyNumber;
        _patientInfo.ForeColor = Theme.Ink;
        _patientInfo.Text = $"{patient.FullName}\n{patient.BirthDate:dd.MM.yyyy} · {patient.Phone}";
    }

    private void UpdateSlotHint()
    {
        var time = _visitTime.Value.TimeOfDay;
        var within = time >= _doctor.StartTime && time <= _doctor.EndTime;
        _slotHint.ForeColor = within ? Theme.Muted : Color.FromArgb(170, 40, 40);
        _slotHint.Text = within
            ? $"Время приёма в пределах работы сотрудника ({_doctor.WorkHours})."
            : $"Время вне графика сотрудника: приём возможен с {_doctor.StartText} до {_doctor.EndText}.";
    }

    /// <summary>Служебный метод: заполнение формы для иллюстраций руководства.</summary>
    internal void DemoFill(string policy, string? comment)
    {
        if (_initialPatient is null)
        {
            _policy.Text = policy;
            FindPatient();
        }

        _comment.Text = comment ?? string.Empty;
    }

    private void Save()
    {
        var employee = Session.Employee;
        if (employee is null)
        {
            MessageBox.Show(this, "Сессия не найдена, войдите в систему заново.",
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_patient is null)
        {
            MessageBox.Show(this, "Найдите пациента по номеру полиса ОМС.",
                "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _policy.Focus();
            return;
        }

        if (_visitType.SelectedItem is not string typeName)
        {
            MessageBox.Show(this, "Выберите тип посещения.",
                "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var types = DoctorService.GetVisitTypes();
        var type = types.FirstOrDefault(t => t.Name == typeName);
        if (type is null)
        {
            MessageBox.Show(this, "Не удалось определить тип посещения.",
                "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var date = _visitDate.Value.Date;
        var time = _visitTime.Value.TimeOfDay;

        if (time < _doctor.StartTime || time > _doctor.EndTime)
        {
            MessageBox.Show(this,
                $"Время приёма выходит за рамки работы сотрудника: " +
                $"{_doctor.ShiftName}, {_doctor.WorkHours}.",
                "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _visitTime.Focus();
            return;
        }

        try
        {
            if (VisitService.IsSlotTaken(_doctor.Id, date, time))
            {
                MessageBox.Show(this,
                    "На это время у сотрудника уже есть запись. Выберите другое время.",
                    "Время занято", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            VisitService.Create(_patient.Id, _doctor.Id, employee.Id, date, time,
                type.Id, _primary.Checked, _comment.Text.Trim());

            MessageBox.Show(this, "Запись оформлена и сохранена в базе данных.",
                "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "Не удалось сохранить запись.\n\n" + exception.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
