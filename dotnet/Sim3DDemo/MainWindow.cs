using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ASoft.Sim3D;
using Microsoft.Win32;

namespace Sim3DDemo
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            Application app = new Application();
            string file = args.FirstOrDefault(a => !a.StartsWith("--"));
            app.Run(new MainWindow(file));
        }
    }

    /// <summary>Cửa sổ thử: bên trái khung 3D (Sim3DView), bên phải các nút gọi API và nhật ký.</summary>
    public class MainWindow : Window
    {
        readonly Sim3DView sim = new Sim3DView();
        readonly ComboBox cbLane = new ComboBox();
        readonly ComboBox cbStep = new ComboBox();
        readonly TextBox tbAxes = new TextBox { Text = "X Gantry=200; Robot J1=45" };
        readonly ListBox log = new ListBox();
        readonly string startFile;
        Dictionary<string, object> info;

        public MainWindow(string file)
        {
            startFile = file;
            Title = "Demo app chính - ASoft.Sim3D";
            Width = 1400;
            Height = 850;

            StackPanel p = new StackPanel { Margin = new Thickness(8) };
            p.Children.Add(Btn("Mở gói .sim3d…", async () => await Load(null)));
            p.Children.Add(new Label { Content = "Luồng" });
            p.Children.Add(cbLane);
            p.Children.Add(new Label { Content = "Bước" });
            p.Children.Add(cbStep);
            p.Children.Add(Btn("Chạy bước", () => sim.RunStepAsync(Lane(), (string)cbStep.SelectedItem)));
            p.Children.Add(Btn("Chạy cả luồng", () => sim.RunLaneAsync(Lane())));
            p.Children.Add(Btn("Chạy cả chu trình", () => sim.RunAllAsync()));
            p.Children.Add(Btn("Chạy lần lượt mọi bước của luồng", RunEachStep));
            p.Children.Add(Btn("Dừng", () => sim.StopAsync()));
            p.Children.Add(Btn("Về home", () => sim.HomeAsync()));
            p.Children.Add(new Label { Content = "Chế độ gương: Tên trục=giá trị; ..." });
            p.Children.Add(tbAxes);
            p.Children.Add(Btn("Đặt vị trí trục", () => sim.SetAxesAsync(ParseAxes(tbAxes.Text))));
            p.Children.Add(Btn("Góc máy quay 1", () => sim.CameraAsync(1)));

            DockPanel right = new DockPanel { Width = 340 };
            DockPanel.SetDock(p, Dock.Top);
            right.Children.Add(p);
            right.Children.Add(log);

            DockPanel root = new DockPanel();
            DockPanel.SetDock(right, Dock.Right);
            root.Children.Add(right);
            root.Children.Add(sim);
            Content = root;

            cbLane.SelectionChanged += (s, e) => FillSteps();
            sim.Log += (s, m) => Add(m);
            sim.StepStarted += (s, e) => Add("▶ bắt đầu: " + e.Lane + " / " + e.Step);
            sim.StepCompleted += (s, e) => Add("✔ xong: " + e.Lane + " / " + e.Step);
            sim.StepStopped += (s, e) => Add("■ bị dừng: " + e.Lane + " / " + e.Step);
            Loaded += async (s, e) =>
            {
                try
                {
                    await sim.InitAsync();
                    Add("Viewer sẵn sàng");
                    if (startFile != null) await Load(startFile);
                    if (Environment.GetCommandLineArgs().Contains("--selftest")) await SelfTest();
                }
                catch (Exception ex)
                {
                    Add("LỖI: " + ex.Message);
                }
            };
        }

        Button Btn(string text, Func<Task> act)
        {
            Button b = new Button { Content = text, Margin = new Thickness(0, 3, 0, 0), Padding = new Thickness(4) };
            b.Click += async (s, e) =>
            {
                try
                {
                    await act();
                }
                catch (Exception ex)
                {
                    Add("LỖI: " + ex.Message);
                }
            };
            return b;
        }

        string Lane() { return cbLane.SelectedItem as string; }

        void Add(string m)
        {
            log.Items.Add(DateTime.Now.ToString("HH:mm:ss.fff") + "  " + m);
            log.ScrollIntoView(log.Items[log.Items.Count - 1]);
        }

        async Task Load(string file)
        {
            if (file == null)
            {
                OpenFileDialog d = new OpenFileDialog { Filter = "Gói mô phỏng|*.sim3d;*.json" };
                if (d.ShowDialog() != true) return;
                file = d.FileName;
            }
            Add("Nạp " + file);
            info = (Dictionary<string, object>)await sim.LoadAsync(file);
            cbLane.Items.Clear();
            foreach (Dictionary<string, object> l in (IEnumerable)info["lanes"]) cbLane.Items.Add((string)l["name"]);
            cbLane.SelectedIndex = 0;
            Add("Nạp xong: " + cbLane.Items.Count + " luồng, chu trình " + info["total"] + " s");
        }

        void FillSteps()
        {
            cbStep.Items.Clear();
            if (info == null) return;
            foreach (Dictionary<string, object> l in (IEnumerable)info["lanes"])
                if ((string)l["name"] == Lane())
                    foreach (object s in (IEnumerable)l["steps"]) cbStep.Items.Add((string)s);
            cbStep.SelectedIndex = cbStep.Items.Count > 0 ? 0 : -1;
        }

        // Giống app chính gọi tuần tự: chờ bước trước xong mới gọi bước sau
        async Task RunEachStep()
        {
            for (int i = 0; i < cbStep.Items.Count; i++)
            {
                cbStep.SelectedIndex = i;
                await sim.RunStepAsync(Lane(), "#" + (i + 1));
            }
            Add("Đã chạy hết " + cbStep.Items.Count + " bước");
        }

        // Sim3DDemo.exe <gói> --selftest: tự chạy các lệnh, ghi nhật ký selftest.log và ảnh selftest-*.png cạnh exe rồi thoát
        async Task SelfTest()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                await sim.CapturePngAsync(System.IO.Path.Combine(dir, "selftest-1-nap.png"));
                DateTime t = DateTime.Now;
                await RunEachStep();
                Add("Chạy hết luồng mất " + (DateTime.Now - t).TotalSeconds.ToString("0.00") + " s");
                await sim.CapturePngAsync(System.IO.Path.Combine(dir, "selftest-2-cuoi-luong.png"));
                await sim.SetAxesAsync(ParseAxes(tbAxes.Text));
                await Task.Delay(300);
                await sim.CapturePngAsync(System.IO.Path.Combine(dir, "selftest-3-guong.png"));
                try
                {
                    await sim.RunStepAsync(Lane(), "bước không có");
                }
                catch (Exception ex)
                {
                    Add("Lỗi đúng như mong đợi: " + ex.Message);
                }
                Add("SELFTEST OK");
            }
            catch (Exception ex)
            {
                Add("SELFTEST LỖI: " + ex);
            }
            System.IO.File.WriteAllLines(System.IO.Path.Combine(dir, "selftest.log"), log.Items.Cast<object>().Select(x => x.ToString()));
            Close();
        }

        static Dictionary<string, double> ParseAxes(string s)
        {
            return s.Split(';').Select(x => x.Split('=')).Where(x => x.Length == 2)
                .ToDictionary(x => x[0].Trim(), x => double.Parse(x[1].Trim(), CultureInfo.InvariantCulture));
        }
    }
}
