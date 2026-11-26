using DoctorMag.Models;

namespace DoctorMag.UI;

/// <summary>Карточка сотрудника центра в витрине (по макету задания).</summary>
internal sealed class DoctorCard : Panel
{
    private readonly PictureBox _photo;
    private readonly Label _name;
    private readonly Label _position;
    private readonly Label _schedule;
    private readonly Label _visitType;
    private readonly Label _status;

    public Doctor Doctor { get; }

    public RadioButton SelectMark { get; }

    public DoctorCard(Doctor doctor)
    {
        Doctor = doctor;
        Height = 152;
        Width = 1000;
        BackColor = doctor.IsAbsent ? Theme.Absent : Theme.Card;
        BorderStyle = BorderStyle.FixedSingle;
        Margin = new Padding(4);
        Cursor = Cursors.Hand;

        _photo = new PictureBox
        {
            Left = 10,
            Top = 12,
            Size = new Size(112, 122),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = doctor.IsAbsent ? Theme.Absent : Color.White
        };
        var image = Theme.LoadDoctorImage(doctor.ImagePath);
        if (image is not null)
        {
            _photo.Image = image;
        }

        _name = Label(doctor.FullName, Theme.Subtitle, Theme.Ink, 136, 10, 420);
        _position = Label($"Направление: {doctor.Position}", Theme.Body, Theme.Ink, 136, 40, 420);
        _schedule = Label($"Режим работы: {doctor.ShiftName}, {doctor.WorkHours}",
            Theme.Body, Theme.Muted, 136, 64, 430);
        _visitType = Label($"Тип посещения: {doctor.VisitType}", Theme.Body, Theme.Muted, 136, 88, 430);

        _status = Label($"Статус на рабочем месте: {doctor.StatusName}", Theme.BodyBold,
            doctor.IsAbsent ? Color.FromArgb(150, 60, 60) : Color.FromArgb(30, 120, 60),
            136, 112, 430);

        SelectMark = new RadioButton
        {
            Text = "Выбрать",
            Font = Theme.Body,
            AutoSize = false,
            Size = new Size(110, 26),
            Top = 12,
            Left = Width - 130,
            Cursor = Cursors.Hand,
            BackColor = Color.Transparent,
            Enabled = doctor.IsAvailable
        };

        Controls.Add(_photo);
        Controls.Add(_name);
        Controls.Add(_position);
        Controls.Add(_schedule);
        Controls.Add(_visitType);
        Controls.Add(_status);
        Controls.Add(SelectMark);

        SetCardWidth(Width);
    }

    private static Label Label(string text, Font font, Color color, int left, int top, int width) => new()
    {
        Text = text,
        Font = font,
        ForeColor = color,
        AutoSize = false,
        Size = new Size(width, 22),
        Left = left,
        Top = top,
        AutoEllipsis = true,
        BackColor = Color.Transparent
    };

    public void SetCardWidth(int width)
    {
        Width = Math.Max(700, width);
        var textWidth = Width - 136 - 150;
        _name.Width = textWidth;
        _position.Width = textWidth;
        _schedule.Width = textWidth;
        _visitType.Width = textWidth;
        _status.Width = textWidth;
        SelectMark.Left = Width - 130;
    }
}
