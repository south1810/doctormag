using System.Runtime.InteropServices;
using DoctorMag.Data;
using DoctorMag.Forms;
using DoctorMag.Models;
using DoctorMag.Services;

namespace DoctorMag.Tools;

/// <summary>Служебный режим формирования иллюстраций. Запуск: DoctorMag.exe --screenshots &lt;папка&gt;.</summary>
internal static class ScreenshotRunner
{
    private const string StaffLogin = "Boge";
    private const string StaffPassword = "GlaS6F";

    private const uint PwRenderFullContent = 0x00000002;
    private const uint SwShow = 5;

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, uint command);

    public static void Run(string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);

        var login = new LoginForm();
        login.SetCredentials(StaffLogin, StaffPassword);
        Capture(login, Path.Combine(outputDirectory, "01-login.png"));

        var patientLogin = new LoginForm();
        patientLogin.SetPatientMode(true);
        patientLogin.SetCredentials("Николаев", "1573549554195480");
        Capture(patientLogin, Path.Combine(outputDirectory, "02-login-patient.png"));

        var employee = AuthService.AuthenticateEmployee(StaffLogin, StaffPassword)
                       ?? throw new InvalidOperationException("Не найден демонстрационный сотрудник.");

        Session.SignInAsGuest();
        Capture(new DoctorListForm(), Path.Combine(outputDirectory, "03-main-guest.png"));

        Session.SignInEmployee(employee);
        Capture(new DoctorListForm(), Path.Combine(outputDirectory, "04-main-staff.png"));

        var filtered = new DoctorListForm();
        filtered.DemoApply("хирург", "Присутствует", null, "Хирург", null, 1);
        Capture(filtered, Path.Combine(outputDirectory, "05-main-search.png"));

        var doctors = DoctorService.GetAll();
        var visits = VisitService.GetAll();
        var firstVisit = visits.First(v => v.DoctorName.Length > 0);
        var doctor = doctors.First(d => d.FullName == firstVisit.DoctorName);
        var patient = PatientService.FindByPolicy(firstVisit.PolicyNumber);

        var form = VisitForm.CreateForDemo(doctor, null, false);
        form.DemoFill(patient?.PolicyNumber ?? "1320073209604370",
            "Пациент просил предупредить о возможной задержке");
        Capture(form, Path.Combine(outputDirectory, "06-visit-form.png"));

        Session.SignInEmployee(employee);
        var visitList = new VisitListForm();
        visitList.DemoApply("", null, 2);
        Capture(visitList, Path.Combine(outputDirectory, "07-visits.png"));

        var repeat = VisitForm.CreateForDemo(doctor, patient, true);
        Capture(repeat, Path.Combine(outputDirectory, "08-visit-repeat.png"));

        var patientSession = AuthService.AuthenticatePatient("Николаев", "1573549554195480");
        if (patientSession is not null)
        {
            Session.SignInPatient(patientSession);
            var own = new VisitListForm();
            Capture(own, Path.Combine(outputDirectory, "09-visits-patient.png"));
        }

        Console.WriteLine("Скриншоты сформированы: " + outputDirectory);
        Application.Exit();
    }

    private static void Capture(Form form, string path)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(60, 60);
        form.Show();
        form.BringToFront();
        form.Activate();
        Application.DoEvents();
        ShowWindow(form.Handle, SwShow);
        Thread.Sleep(350);
        Application.DoEvents();

        using var full = new Bitmap(form.Width, form.Height);
        using (var graphics = Graphics.FromImage(full))
        {
            var hdc = graphics.GetHdc();
            try
            {
                PrintWindow(form.Handle, hdc, PwRenderFullContent);
            }
            finally
            {
                graphics.ReleaseHdc(hdc);
            }
        }

        var client = form.RectangleToScreen(form.ClientRectangle);
        var crop = new Rectangle(client.X - form.Left, client.Y - form.Top, client.Width, client.Height);
        crop.Intersect(new Rectangle(Point.Empty, form.Size));

        using var bitmap = crop.Width > 0 && crop.Height > 0
            ? full.Clone(crop, full.PixelFormat)
            : (Bitmap)full.Clone();
        bitmap.Save(path);

        form.Hide();
        form.Dispose();
    }
}
