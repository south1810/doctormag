using DoctorMag.Data;
using DoctorMag.Services;
using DoctorMag.UI;

namespace DoctorMag.Forms;

/// <summary>Окно входа: сотрудник центра, пациент или гостевой просмотр.</summary>
internal sealed class LoginForm : Form
{
    private readonly RadioButton _staffMode = new();
    private readonly RadioButton _patientMode = new();
    private readonly Label _firstCaption = new();
    private readonly Label _secondCaption = new();
    private readonly TextBox _first = Theme.Input(470);
    private readonly TextBox _second = Theme.Input(470);
    private readonly Label _error = new();
    private readonly Button _submit = Theme.PrimaryButton("Войти");

    public LoginForm()
    {
        Theme.ApplyChrome(this, "ДокторМаг — вход в систему");
        ClientSize = new Size(900, 720);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            BackColor = Theme.Background,
            Padding = new Padding(0, 14, 0, 10)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var i = 0; i < 6; i++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        var logo = new PictureBox
        {
            Size = new Size(280, 110),
            SizeMode = PictureBoxSizeMode.Zoom,
            Anchor = AnchorStyles.None,
            BackColor = Color.Transparent
        };
        var image = Theme.LoadLogo();
        if (image is not null)
        {
            logo.Image = image;
        }

        var title = new Label
        {
            Text = "ДокторМаг",
            Font = Theme.Display,
            ForeColor = Theme.AccentDark,
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, 2, 0, 0)
        };

        var subtitle = new Label
        {
            Text = "Медицинский центр · информационная система",
            Font = Theme.Body,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, 2, 0, 12)
        };

        _error.AutoSize = false;
        _error.Size = new Size(580, 28);
        _error.Font = Theme.BodyBold;
        _error.ForeColor = Color.FromArgb(180, 40, 40);
        _error.TextAlign = ContentAlignment.MiddleCenter;
        _error.Anchor = AnchorStyles.None;
        _error.Margin = new Padding(0, 8, 0, 0);

        layout.Controls.Add(logo, 0, 0);
        layout.Controls.Add(title, 0, 1);
        layout.Controls.Add(subtitle, 0, 2);
        layout.Controls.Add(BuildCard(), 0, 3);
        layout.Controls.Add(_error, 0, 4);
        Controls.Add(layout);

        AcceptButton = _submit;
        _submit.Click += (_, _) => Submit();
        Shown += (_, _) => _first.Focus();
        ApplyMode();
    }

    private Panel BuildCard()
    {
        var card = new Panel
        {
            Size = new Size(560, 404),
            BackColor = Theme.Secondary,
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, 2, 0, 0)
        };

        _staffMode.Text = "Сотрудник центра";
        _staffMode.Font = Theme.Body;
        _staffMode.AutoSize = true;
        _staffMode.Checked = true;
        _staffMode.Location = new Point(28, 20);
        _staffMode.BackColor = Color.Transparent;
        _staffMode.CheckedChanged += (_, _) => ApplyMode();

        _patientMode.Text = "Пациент";
        _patientMode.Font = Theme.Body;
        _patientMode.AutoSize = true;
        _patientMode.Location = new Point(220, 20);
        _patientMode.BackColor = Color.Transparent;

        _firstCaption.Font = Theme.Body;
        _firstCaption.ForeColor = Theme.Ink;
        _firstCaption.AutoSize = true;
        _firstCaption.Location = new Point(28, 58);

        _first.Location = new Point(28, 80);
        _first.Width = 500;

        _secondCaption.Font = Theme.Body;
        _secondCaption.ForeColor = Theme.Ink;
        _secondCaption.AutoSize = true;
        _secondCaption.Location = new Point(28, 122);

        _second.Location = new Point(28, 144);
        _second.Width = 500;

        _submit.Location = new Point(28, 196);
        _submit.Size = new Size(500, 44);

        var guest = Theme.HeaderButton("Продолжить как гость");
        guest.Location = new Point(28, 252);
        guest.Size = new Size(500, 44);
        guest.Click += (_, _) => OpenGuest();

        var hint = new Label
        {
            Text = "Пациент входит по фамилии и номеру полиса ОМС.\n" +
                   "Гостю доступен только просмотр сотрудников центра.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            Size = new Size(500, 42),
            Location = new Point(28, 306)
        };

        card.Controls.Add(_staffMode);
        card.Controls.Add(_patientMode);
        card.Controls.Add(_firstCaption);
        card.Controls.Add(_first);
        card.Controls.Add(_secondCaption);
        card.Controls.Add(_second);
        card.Controls.Add(_submit);
        card.Controls.Add(guest);
        card.Controls.Add(hint);
        return card;
    }

    /// <summary>Служебный метод для иллюстраций документации.</summary>
    internal void SetCredentials(string first, string second)
    {
        _first.Text = first;
        _second.Text = second;
    }

    /// <summary>Служебный метод: переключение режима входа.</summary>
    internal void SetPatientMode(bool patient)
    {
        _patientMode.Checked = patient;
        _staffMode.Checked = !patient;
        ApplyMode();
    }

    private void ApplyMode()
    {
        var patient = _patientMode.Checked;
        _firstCaption.Text = patient ? "Фамилия" : "Логин";
        _secondCaption.Text = patient ? "Номер полиса ОМС" : "Пароль";
        _second.UseSystemPasswordChar = !patient;
        _error.Text = string.Empty;
    }

    private void Submit()
    {
        var first = _first.Text.Trim();
        var second = _second.Text.Trim();

        if (first.Length == 0 || second.Length == 0)
        {
            _error.Text = _patientMode.Checked
                ? "Введите фамилию и номер полиса ОМС."
                : "Введите логин и пароль.";
            return;
        }

        _error.Text = string.Empty;
        _submit.Enabled = false;
        UseWaitCursor = true;
        try
        {
            if (_patientMode.Checked)
            {
                var patient = AuthService.AuthenticatePatient(first, second);
                if (patient is null)
                {
                    _error.Text = "Пациент с такой фамилией и полисом не найден.";
                    return;
                }

                Session.SignInPatient(patient);
            }
            else
            {
                var employee = AuthService.AuthenticateEmployee(first, second);
                if (employee is null)
                {
                    _error.Text = "Неверный логин или пароль.";
                    return;
                }

                Session.SignInEmployee(employee);
            }

            OpenMain();
        }
        catch (Exception exception)
        {
            _error.Text = "Не удалось подключиться к базе данных.";
            MessageBox.Show(this,
                "Не удалось подключиться к базе данных.\n\n" + exception.Message,
                "Ошибка подключения", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            UseWaitCursor = false;
            _submit.Enabled = true;
        }
    }

    private void OpenGuest()
    {
        Session.SignInAsGuest();
        OpenMain();
    }

    private void OpenMain()
    {
        Hide();
        var logout = false;

        if (Session.Patient is not null)
        {
            using var visits = new VisitListForm();
            visits.ShowDialog();
            logout = visits.LogoutRequested;
        }
        else
        {
            using var main = new DoctorListForm();
            main.ShowDialog();
            logout = main.LogoutRequested;
        }

        Session.SignOut();
        _second.Clear();

        if (logout)
        {
            Show();
            Activate();
            _first.Focus();
            _first.SelectAll();
        }
        else
        {
            Close();
        }
    }
}
