namespace DoctorMag.UI;

/// <summary>Оформление приложения по «Руководству по стилю» заказчика.</summary>
internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(183, 211, 242);
    public static readonly Color Secondary = Color.FromArgb(175, 175, 220);
    public static readonly Color Accent = Color.FromArgb(138, 132, 226);
    public static readonly Color AccentDark = Color.FromArgb(118, 112, 206);
    public static readonly Color Card = Color.FromArgb(255, 255, 255);
    public static readonly Color Ink = Color.FromArgb(32, 34, 62);
    public static readonly Color Muted = Color.FromArgb(96, 100, 130);
    public static readonly Color Line = Color.FromArgb(206, 214, 236);
    public static readonly Color Absent = Color.FromArgb(214, 214, 214);
    public static readonly Color ListBack = Color.FromArgb(196, 219, 244);

    private const string Family = "Comic Sans MS";

    public static readonly Font Body = new(Family, 10F);
    public static readonly Font BodyBold = new(Family, 10F, FontStyle.Bold);
    public static readonly Font Small = new(Family, 8.5F);
    public static readonly Font Subtitle = new(Family, 11.5F, FontStyle.Bold);
    public static readonly Font Title = new(Family, 16F, FontStyle.Bold);
    public static readonly Font Display = new(Family, 24F, FontStyle.Bold);

    public static string LogoPath => Path.Combine(AppContext.BaseDirectory, "Resources", "logo.png");

    public static string ImagesFolder => Path.Combine(AppContext.BaseDirectory, "Images");

    public static string PlaceholderImage => Path.Combine(ImagesFolder, "picture.png");

    public static Image? LoadLogo() => LoadImage(LogoPath);

    public static Image? LoadDoctorImage(string? fileName)
    {
        if (!string.IsNullOrWhiteSpace(fileName))
        {
            var image = LoadImage(Path.Combine(ImagesFolder, fileName));
            if (image is not null)
            {
                return image;
            }
        }

        return LoadImage(PlaceholderImage);
    }

    private static Image? LoadImage(string path)
    {
        try
        {
            return File.Exists(path) ? Image.FromFile(path) : null;
        }
        catch
        {
            return null;
        }
    }

    public static Icon? LoadIcon()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Resources", "icon.ico");
            return File.Exists(path) ? new Icon(path) : null;
        }
        catch
        {
            return null;
        }
    }

    public static Button PrimaryButton(string text)
    {
        var button = new Button
        {
            Text = text,
            BackColor = Accent,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = BodyBold,
            Cursor = Cursors.Hand,
            AutoSize = false,
            Height = 38,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = AccentDark;
        return button;
    }

    public static Button SecondaryButton(string text)
    {
        var button = new Button
        {
            Text = text,
            BackColor = Color.White,
            ForeColor = AccentDark,
            FlatStyle = FlatStyle.Flat,
            Font = Body,
            Cursor = Cursors.Hand,
            AutoSize = false,
            Height = 38,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 240, 252);
        return button;
    }

    public static Button HeaderButton(string text)
    {
        var button = new Button
        {
            Text = text,
            BackColor = Color.White,
            ForeColor = AccentDark,
            FlatStyle = FlatStyle.Flat,
            Font = BodyBold,
            Cursor = Cursors.Hand,
            AutoSize = false,
            Height = 38,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 240, 252);
        return button;
    }

    public static Label Caption(string text) => new()
    {
        Text = text,
        Font = Body,
        ForeColor = Muted,
        AutoSize = true
    };

    public static TextBox Input(int width = 240) => new()
    {
        Font = Body,
        Width = width,
        BorderStyle = BorderStyle.FixedSingle,
        BackColor = Color.White,
        ForeColor = Ink
    };

    public static Panel Header(string title, Control? right = null)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 78,
            BackColor = Secondary
        };

        var logo = new PictureBox
        {
            Left = 16,
            Top = 9,
            Size = new Size(60, 60),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent
        };
        var image = LoadLogo();
        if (image is not null)
        {
            logo.Image = image;
        }

        var label = new Label
        {
            Text = title,
            Font = Title,
            ForeColor = Ink,
            AutoSize = true,
            Left = 88,
            Top = 24,
            BackColor = Color.Transparent
        };

        panel.Controls.Add(logo);
        panel.Controls.Add(label);

        if (right is not null)
        {
            right.Dock = DockStyle.Right;
            right.BackColor = Color.Transparent;
            panel.Controls.Add(right);
        }

        return panel;
    }

    public static void ApplyChrome(Form form, string title)
    {
        form.Text = title;
        form.BackColor = Background;
        form.Font = Body;
        form.StartPosition = FormStartPosition.CenterScreen;
        form.AutoScaleMode = AutoScaleMode.Font;
        var icon = LoadIcon();
        if (icon is not null)
        {
            form.Icon = icon;
        }
    }
}
