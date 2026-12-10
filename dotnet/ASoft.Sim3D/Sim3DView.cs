using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace ASoft.Sim3D
{
    /// <summary>Thông tin một sự kiện bước từ mô phỏng.</summary>
    public class StepEventArgs : EventArgs
    {
        public string Lane { get; internal set; }
        public string Step { get; internal set; }
        public int Cycle { get; internal set; }
        public double T0 { get; internal set; }
        public double T1 { get; internal set; }
    }

    /// <summary>
    /// Control WPF hiện mô phỏng 3D của máy. Dùng:
    ///   await view.InitAsync();  await view.LoadAsync(@"D:\HEE2610-01.sim3d");
    ///   await view.RunStepAsync("Robot", "Pick tray");   // xong bước mới trả về
    ///   await view.SetAxesAsync(new Dictionary&lt;string,double&gt; { { "J1", 45 } });   // chế độ gương theo máy thật
    /// Lệnh gửi sang trang dạng JSON { id, cmd, args }, trang trả { id, ok, result | error } và sự kiện { event, ... }.
    /// </summary>
    public class Sim3DView : UserControl
    {
        const string Host = "https://sim3d.local/";
        readonly WebView2 web = new WebView2();
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        readonly Dictionary<int, TaskCompletionSource<object>> pending = new Dictionary<int, TaskCompletionSource<object>>();
        TaskCompletionSource<bool> ready;
        string packagePath;
        int seq;

        /// <summary>Thư mục chứa viewer.html. Mặc định: thư mục sim3d cạnh ASoft.Sim3D.dll.</summary>
        public string ViewerFolder { get; set; }

        public event EventHandler<StepEventArgs> StepStarted;
        public event EventHandler<StepEventArgs> StepCompleted;
        public event EventHandler<StepEventArgs> StepStopped;
        public event EventHandler<string> Log;

        public Sim3DView()
        {
            Content = web;
            ViewerFolder = Path.Combine(Path.GetDirectoryName(typeof(Sim3DView).Assembly.Location), "sim3d");
        }

        /// <summary>Khởi tạo WebView2 và nạp viewer. Gọi một lần, sau khi control đã nằm trên cửa sổ.</summary>
        public async Task InitAsync()
        {
            if (ready != null)
            {
                await ready.Task;
                return;
            }
            ready = new TaskCompletionSource<bool>();
            string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ASoft.Sim3D");
            CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, data);
            await web.EnsureCoreWebView2Async(env);
            CoreWebView2 core = web.CoreWebView2;
            core.Settings.AreDevToolsEnabled = true;
            core.Settings.IsStatusBarEnabled = false;
            core.AddWebResourceRequestedFilter(Host + "*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += OnResource;
            core.WebMessageReceived += OnMessage;
            core.Navigate(Host + "viewer.html?viewer=1");
            await ready.Task;
        }

        // Trang và gói đều được phục vụ từ đĩa qua tên miền giả https://sim3d.local/ (không cần server, không cần mạng)
        void OnResource(object sender, CoreWebView2WebResourceRequestedEventArgs e)
        {
            string path = new Uri(e.Request.Uri).AbsolutePath;
            string file = null;
            string type = "application/octet-stream";
            if (path == "/viewer.html")
            {
                file = Path.Combine(ViewerFolder, "viewer.html");
                type = "text/html; charset=utf-8";
            }
            else if (path == "/package")
            {
                file = packagePath;
                type = "application/json";
            }
            CoreWebView2Environment env = web.CoreWebView2.Environment;
            if (file == null || !File.Exists(file))
            {
                e.Response = env.CreateWebResourceResponse(null, 404, "Not Found", "");
                return;
            }
            Stream s = File.OpenRead(file);
            e.Response = env.CreateWebResourceResponse(s, 200, "OK", "Content-Type: " + type + "\r\nCache-Control: no-store");
        }

        void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            Dictionary<string, object> m = json.Deserialize<Dictionary<string, object>>(e.WebMessageAsJson);
            object ev;
            if (m.TryGetValue("event", out ev))
            {
                string name = (string)ev;
                if (name == "ready")
                {
                    ready.TrySetResult(true);
                    return;
                }
                StepEventArgs a = new StepEventArgs
                {
                    Lane = Str(m, "lane"),
                    Step = Str(m, "step"),
                    Cycle = (int)Num(m, "cycle"),
                    T0 = Num(m, "t0"),
                    T1 = Num(m, "t1")
                };
                if (name == "stepStarted" && StepStarted != null) StepStarted(this, a);
                if (name == "stepCompleted" && StepCompleted != null) StepCompleted(this, a);
                if (name == "stepStopped" && StepStopped != null) StepStopped(this, a);
                return;
            }
            object idObj;
            if (!m.TryGetValue("id", out idObj) || idObj == null) return;
            int id = Convert.ToInt32(idObj);
            TaskCompletionSource<object> tcs;
            if (!pending.TryGetValue(id, out tcs)) return;
            pending.Remove(id);
            object ok;
            if (m.TryGetValue("ok", out ok) && ok is bool && (bool)ok)
            {
                object result;
                m.TryGetValue("result", out result);
                tcs.TrySetResult(result);
            }
            else
            {
                tcs.TrySetException(new InvalidOperationException(Str(m, "error")));
            }
        }

        static string Str(Dictionary<string, object> m, string k)
        {
            object v;
            return m.TryGetValue(k, out v) && v != null ? Convert.ToString(v) : null;
        }

        static double Num(Dictionary<string, object> m, string k)
        {
            object v;
            return m.TryGetValue(k, out v) && v != null ? Convert.ToDouble(v) : 0;
        }

        /// <summary>Gửi một lệnh bất kỳ (xem window.simApi trong viewer). Kết quả là JSON đã giải (Dictionary / object[] / số / chuỗi).</summary>
        public async Task<object> SendAsync(string cmd, object args = null)
        {
            await InitAsync();
            int id = ++seq;
            TaskCompletionSource<object> tcs = new TaskCompletionSource<object>();
            pending[id] = tcs;
            string msg = json.Serialize(new Dictionary<string, object> { { "id", id }, { "cmd", cmd }, { "args", args ?? new Dictionary<string, object>() } });
            if (Log != null) Log(this, "→ " + (msg.Length > 200 ? msg.Substring(0, 200) + "…" : msg));
            web.CoreWebView2.PostWebMessageAsJson(msg);
            return await tcs.Task;
        }

        /// <summary>Nạp gói .sim3d (xuất bằng nút "Xuất gói app chính"). Trả danh sách luồng / bước / trục.</summary>
        public Task<object> LoadAsync(string sim3dPath)
        {
            packagePath = Path.GetFullPath(sim3dPath);
            return SendAsync("load", new { url = Host + "package?" + DateTime.Now.Ticks });
        }

        public Task<object> ListAsync() { return SendAsync("list"); }

        /// <summary>Chạy một bước theo tên hiển thị (hoặc "#n" = bước thứ n trong luồng). lane = null: tìm trong mọi luồng.</summary>
        public Task<object> RunStepAsync(string lane, string step) { return SendAsync("runStep", new { lane = lane, step = step }); }

        public Task<object> RunLaneAsync(string lane) { return SendAsync("runLane", new { lane = lane }); }

        public Task<object> RunAllAsync() { return SendAsync("runAll"); }

        public Task<object> HomeAsync() { return SendAsync("home"); }

        public Task<object> StopAsync() { return SendAsync("stop"); }

        public Task<object> SetTimeAsync(double t) { return SendAsync("setTime", new { t = t }); }

        /// <summary>Chế độ gương: đặt vị trí trục theo tên (mm hoặc độ).</summary>
        public Task<object> SetAxesAsync(IDictionary<string, double> values) { return SendAsync("setAxes", new { values = values }); }

        /// <summary>Nhảy tới góc máy quay thứ n (từ 1) đã ghi trong mô phỏng.</summary>
        public Task<object> CameraAsync(int n) { return SendAsync("camera", new { n = n }); }

        /// <summary>Chụp khung 3D đang hiện ra file PNG.</summary>
        public async Task CapturePngAsync(string file)
        {
            await InitAsync();
            using (FileStream f = File.Create(file))
            {
                await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, f);
            }
        }

        /// <summary>Tốc độ chạy so với thời gian thực (0.25, 0.5, 1, 2, 4...).</summary>
        public Task<object> SetSpeedAsync(double x) { return SendAsync("setSpeed", new { x = x }); }
    }
}
