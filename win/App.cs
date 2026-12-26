// Mic Chép Lời cho Windows — GIAO DIỆN. C# 5 / .NET Framework 4.x (csc.exe có sẵn trong Windows 10/11).
// Shift ×2 = bắt đầu nói (ô micro hiện cạnh con trỏ) · Shift ×1 = dừng & điền chữ vào chỗ con trỏ · Esc = huỷ. Bấm icon = menu.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MicChepLoi
{
    static class W
    {
        [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint thread);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string n);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern bool GetGUIThreadInfo(uint tid, ref GUITHREADINFO gi);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
        [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
        [DllImport("oleacc.dll")] public static extern int AccessibleObjectFromWindow(IntPtr h, uint id, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object o);
        [DllImport("kernel32.dll")] public static extern bool AttachConsole(int pid);
        public delegate IntPtr HookProc(int n, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] public struct GUITHREADINFO { public int cbSize, flags; public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret; public RECT rcCaret; }
        [StructLayout(LayoutKind.Sequential)] public struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public UIntPtr extra; }
        public const int WH_KEYBOARD_LL = 13, WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, WM_SYSKEYDOWN = 0x104, WM_SYSKEYUP = 0x105;
        public const uint LLKHF_INJECTED = 0x10, KEYUP = 2;
        public static readonly UIntPtr DAU_APP = new UIntPtr(0x4D494343);
    }

    // Cửa sổ không lấy con trỏ của ô đang gõ.
    class KhongLayConTro : Form
    {
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; }   // NOACTIVATE | TOOLWINDOW | TOPMOST
        }
        public KhongLayConTro()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true; BackColor = Color.FromArgb(1, 2, 3); TransparencyKey = Color.FromArgb(1, 2, 3);   // viền khử răng cưa hoà vào màu tối, không ánh hồng
        }
    }

    static class Ve
    {
        public static float S = 1;   // tỉ lệ phóng của màn hình; mọi số đo dưới đây tính ở 100%
        public static int Px(float v) { return (int)Math.Round(v * S); }
        public static Font Chu(float px, FontStyle k) { return new Font("Segoe UI", px, k, GraphicsUnit.Pixel); }
        public static readonly Color Xanh = Color.FromArgb(26, 115, 250), XanhDam = Color.FromArgb(13, 71, 191);
        public static void Mic(Graphics g, RectangleF o, Color mau)
        {
            float w = o.Width; var but = new Pen(mau, w * 0.07f); but.StartCap = but.EndCap = LineCap.Round;
            using (var b = new SolidBrush(mau))
            using (var dau = BoTron(new RectangleF(o.X + w * 0.36f, o.Y + w * 0.14f, w * 0.28f, w * 0.44f), w * 0.14f)) g.FillPath(b, dau);
            g.DrawArc(but, o.X + w * 0.26f, o.Y + w * 0.22f, w * 0.48f, w * 0.48f, 0, 180);
            g.DrawLine(but, o.X + w * 0.5f, o.Y + w * 0.70f, o.X + w * 0.5f, o.Y + w * 0.82f);
            g.DrawLine(but, o.X + w * 0.38f, o.Y + w * 0.84f, o.X + w * 0.62f, o.Y + w * 0.84f);
            but.Dispose();
        }
        public static GraphicsPath BoTron(RectangleF r, float rad)
        {
            var p = new GraphicsPath(); float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
        }
        public static Icon TaoIcon(int co)
        {
            var bm = new Bitmap(co, co);
            using (var g = Graphics.FromImage(bm))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; var r = new RectangleF(1, 1, co - 2, co - 2);
                using (var b = new LinearGradientBrush(r, Xanh, XanhDam, 90f)) g.FillEllipse(b, r);
                Mic(g, r, Color.White);
            }
            return Icon.FromHandle(bm.GetHicon());
        }
    }

    enum TT { Nghi, Ghi, Chep, Xong, Thay, Loi }   // Thay = bộ máy đã chọn hỏng, bộ máy kia chép thay

    class IconNoi : KhongLayConTro
    {
        public TT TrangThai = TT.Nghi; public string Nhan = ""; public float Nhip;
        public Action<bool> Bam;   // true = chuột phải
        const int RONG = 200;
        Point dau; bool keo, nhan;
        public IconNoi() { Size = new Size(Ve.Px(RONG), Ve.Px(92)); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.ScaleTransform(Ve.S, Ve.S); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            var o = new RectangleF((RONG - 56) / 2f, 8, 56, 56);
            Color mau = TrangThai == TT.Ghi ? Color.FromArgb(235, 64, 52) : TrangThai == TT.Chep || TrangThai == TT.Thay ? Color.FromArgb(245, 150, 30) : TrangThai == TT.Xong ? Color.FromArgb(46, 170, 90) : TrangThai == TT.Loi ? Color.FromArgb(220, 170, 20) : Ve.Xanh;
            if (TrangThai == TT.Ghi) { float d = 3 + 4 * Nhip; using (var b = new SolidBrush(Color.FromArgb(90, mau))) g.FillEllipse(b, o.X - d, o.Y - d, o.Width + 2 * d, o.Height + 2 * d); }
            if (TrangThai == TT.Nghi) using (var b = new LinearGradientBrush(o, Ve.Xanh, Ve.XanhDam, 90f)) g.FillEllipse(b, o);
            else using (var b = new SolidBrush(mau)) g.FillEllipse(b, o);
            Ve.Mic(g, o, Color.White);
            if (Nhan.Length > 0)
                using (var f = Ve.Chu(11, FontStyle.Bold))
                {
                    var sz = g.MeasureString(Nhan, f); var k = new RectangleF((RONG - sz.Width) / 2 - 5, 72, sz.Width + 10, sz.Height + 2);
                    using (var p = Ve.BoTron(k, 7)) using (var b = new SolidBrush(Color.FromArgb(40, 40, 40))) g.FillPath(b, p);
                    g.DrawString(Nhan, f, Brushes.White, k.X + 5, k.Y + 1);
                }
        }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { dau = Cursor.Position; keo = false; nhan = true; } }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!nhan) return; var p = Cursor.Position;
            if (!keo && Math.Abs(p.X - dau.X) + Math.Abs(p.Y - dau.Y) < 4) return;
            keo = true; Location = new Point(Location.X + p.X - dau.X, Location.Y + p.Y - dau.Y); dau = p;
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { if (Bam != null) Bam(true); return; }
            if (!nhan) return; nhan = false;
            if (keo) { App.LuuViTri(Location); return; }
            if (Bam != null) Bam(false);
        }
    }

    class Pill : KhongLayConTro
    {
        public TT TrangThai = TT.Ghi; public string Chu = ""; public float Nhip = 0.5f;
        public Pill() { Size = new Size(Ve.Px(220), Ve.Px(34)); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.ScaleTransform(Ve.S, Ve.S); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Color mau = TrangThai == TT.Chep || TrangThai == TT.Thay ? Color.FromArgb(245, 150, 30) : TrangThai == TT.Xong ? Color.FromArgb(46, 170, 90) : TrangThai == TT.Loi ? Color.FromArgb(220, 60, 50) : Ve.Xanh;
            var k = new RectangleF(1, 1, Width / Ve.S - 2, 32);
            using (var p = Ve.BoTron(k, k.Height / 2)) using (var b = new SolidBrush(mau)) g.FillPath(b, p);
            var tron = new RectangleF(6, 5, 24, 24);
            using (var b = new SolidBrush(Color.FromArgb(TrangThai == TT.Ghi ? (int)(60 + 90 * Nhip) : 60, 255, 255, 255))) g.FillEllipse(b, tron);
            Ve.Mic(g, tron, Color.White);
            using (var f = Ve.Chu(12, FontStyle.Bold)) g.DrawString(Chu, f, Brushes.White, 36, 9);
        }
    }

    /// Cửa sổ của app: mọi số đo tính ở 100% rồi phóng theo màn hình, luôn nổi trên để không bị che.
    class CuaSo : Form
    {
        public CuaSo(string ten, int rong, int cao)
        {
            Text = ten; Font = Ve.Chu(Ve.Px(14), FontStyle.Regular); ClientSize = new Size(Ve.Px(rong), Ve.Px(cao)); BackColor = Color.White; TopMost = true;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen; Icon = Ve.TaoIcon(32); AutoScaleMode = AutoScaleMode.None;
        }
        protected T Dat<T>(T c, int x, int y, int w, int h) where T : Control { c.SetBounds(Ve.Px(x), Ve.Px(y), Ve.Px(w), Ve.Px(h)); Controls.Add(c); return c; }
        protected Label Chu(string t, int x, int y, int w, int h) { return Dat(new Label { Text = t, UseMnemonic = false }, x, y, w, h); }
        protected Button Nut(string t, int x, int y, int w, Action a) { var b = Dat(new Button { Text = t, UseVisualStyleBackColor = true }, x, y, w, 32); if (a != null) b.Click += (s, e) => a(); return b; }
    }

    /// Hỏi 1 dòng chữ, kèm phần giải thích dài cuộn được.
    class Hoi : CuaSo
    {
        readonly TextBox o;
        Hoi(string ten, string nd, string goiY, bool token) : base(ten, 560, 300)
        {
            Dat(new TextBox { Text = nd.Replace("\r", "").Replace("\n", "\r\n"), Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Color.White, ScrollBars = ScrollBars.Vertical, TabStop = false }, 18, 16, 524, 172);
            Chu("Ví dụ: " + goiY, 18, 194, 524, 22).ForeColor = Color.Gray;
            o = Dat(new TextBox(), 18, 218, 524, 26);
            var luu = Nut("Lưu", 318, 256, 106, null); luu.DialogResult = DialogResult.OK; var h = Nut("Huỷ", 436, 256, 106, null); h.DialogResult = DialogResult.Cancel;
            AcceptButton = luu; CancelButton = h; ActiveControl = o;
            if (!token) return;
            var t = new System.Windows.Forms.Timer { Interval = 700 };   // vừa copy token ở cửa sổ lệnh thì tự điền giúp
            t.Tick += (s, e) => { try { if (o.Text.Length == 0 && Clipboard.ContainsText()) { var c = Loi.SachToken(Clipboard.GetText()); if (c.StartsWith("sk-ant-oat")) o.Text = c; } } catch { } };
            t.Start(); FormClosed += (s, e) => t.Dispose();
        }
        public static string Mo(string ten, string nd, string goiY, bool token)
        {
            using (var f = new Hoi(ten, nd, goiY, token)) { f.Shown += (s, e) => f.Activate(); return f.ShowDialog() == DialogResult.OK && f.o.Text.Trim().Length > 0 ? f.o.Text.Trim() : null; }
        }
        public static bool Bao(string ten, string nd, bool hoi)
        {
            using (var n = new Form { TopMost = true }) return MessageBox.Show(n, nd, ten, hoi ? MessageBoxButtons.YesNo : MessageBoxButtons.OK, hoi ? MessageBoxIcon.Question : MessageBoxIcon.Information) == DialogResult.Yes;
        }
        public static void Bao(string ten, string nd) { Bao(ten, nd, false); }
    }

    class CaiDat : CuaSo
    {
        readonly Label may, cl, gpt, mic; readonly System.Windows.Forms.Timer hen; readonly App app;
        public string TinGpt = "", TinClaude = "", TinMic = "";
        public CaiDat(App a) : base("Mic Chép Lời " + Loi.PhienBan + " — cài đặt", 620, 392)
        {
            app = a; TopMost = false;   // không che trang đăng nhập ở trình duyệt và cửa sổ lấy token
            Chu("Nói thành chữ ở bất kỳ ô nhập nào: " + app.CachNoi + " để bắt đầu nói, bấm 1 lần để dừng, chữ tự điền vào chỗ con trỏ.", 20, 14, 580, 42);
            may = Chu("", 20, 60, 580, 22); may.Font = Ve.Chu(Ve.Px(14), FontStyle.Bold);
            cl = Chu("", 20, 92, 400, 62); Nut("1. Lấy token…", 430, 90, 170, app.LayTokenClaude); Nut("2. Dán token…", 430, 126, 170, app.NhapTokenClaude);
            gpt = Chu("", 20, 172, 400, 62); Nut("Đăng nhập ChatGPT", 430, 172, 170, app.DangNhap);
            mic = Chu("", 20, 252, 400, 62); Nut("Thử micro (nói 2 giây)", 430, 250, 170, app.ThuMicro); Nut("Mở cài đặt Micro", 430, 286, 170, () => { try { Process.Start("ms-settings:privacy-microphone"); } catch { } });
            Nut("Xong", 430, 344, 170, Close);
            hen = new System.Windows.Forms.Timer { Interval = 1000 }; hen.Tick += (s, e) => CapNhat(); hen.Start(); FormClosed += (s, e) => hen.Dispose(); CapNhat();
        }
        public void CapNhat()
        {
            bool c = Loi.CoMay(May.Claude), g = Loi.DaDangNhap;
            Dat(may, c || g ? "✔ Đã có bộ máy chép lời, đang dùng " + Loi.Ten(Loi.MayChon) : "Bước 1: đăng nhập 1 trong 2 tài khoản (có cả 2 càng tốt)");
            Dat(cl, (c ? "✔ " : "○ ") + "Claude (gói Pro/Max)\n" + (TinClaude.Length > 0 ? TinClaude : c ? "Đã có token." : "Bấm Lấy token, đăng nhập, copy token rồi bấm Dán token."));
            Dat(gpt, (g ? "✔ " : "○ ") + "ChatGPT\n" + (TinGpt.Length > 0 ? TinGpt : g ? "Đã đăng nhập." : "Bấm Đăng nhập, trình duyệt sẽ mở trang của OpenAI."));
            Dat(mic, (App.MicDaThu ? "✔ " : "○ ") + "Bước 2: micro\n" + (TinMic.Length > 0 ? TinMic : App.MicDaThu ? "Micro đã dùng được." : "Bấm Thử micro và nói một câu."));
        }
        static void Dat(Label l, string t) { if (l.Text != t) l.Text = t; }
    }

    class ChonPhimForm : CuaSo
    {
        readonly Label ten, ghiChu; readonly Button luu; Phim chon; readonly BoChonPhim bo = new BoChonPhim();
        public ChonPhimForm(App app, Phim nay) : base("Phím để nói", 460, 220)
        {
            Chu("Bấm thẳng phím hoặc tổ hợp bạn muốn dùng:", 20, 16, 420, 22);
            ten = Chu(nay.Ten, 20, 48, 420, 44); ten.Font = Ve.Chu(Ve.Px(26), FontStyle.Bold); ten.ForeColor = Ve.Xanh; ten.TextAlign = ContentAlignment.MiddleCenter;
            ghiChu = Chu("Đang dùng: " + nay.CachBam, 20, 100, 420, 44); ghiChu.TextAlign = ContentAlignment.TopCenter;
            luu = Nut("Dùng phím này", 170, 166, 130, () => { app.DatPhim(chon); Close(); }); Nut("Huỷ", 312, 166, 128, Close); luu.Enabled = false; luu.TabStop = false;
        }
        /// Gọi từ bộ nghe phím khi cửa sổ này đang ở trước.
        public void NhanPhim(int ma, bool xuong, Bo kem)
        {
            var p = bo.Nhan(ma, xuong, kem); if (p == null) return;
            string cau; var m = p.Xet(out cau); chon = p; ten.Text = p.Ten; luu.Enabled = m != MucPhim.TuChoi;
            ghiChu.Text = (m == MucPhim.TuChoi ? "" : char.ToUpper(p.CachBam[0]) + p.CachBam.Substring(1) + ".\n") + cau; ghiChu.ForeColor = m == MucPhim.Duoc ? Color.Black : m == MucPhim.CanhBao ? Color.FromArgb(170, 110, 0) : Color.Firebrick;
        }
    }

    class App : ApplicationContext
    {
        readonly Form nen;   // cửa sổ ẩn: nhận việc từ luồng khác và giữ tiêu điểm khi mở menu
        readonly IconNoi icon; readonly Pill pill; readonly NotifyIcon khay; readonly ContextMenuStrip menu;
        volatile TT tt = TT.Nghi; IntPtr hook; W.HookProc hookFn; readonly BoPhim bo = new BoPhim(); readonly Stopwatch dongHo = Stopwatch.StartNew();
        GhiAm ghi; ClaudeKetNoi claudeKN; Phim phimBat; DateTime batDau; System.Windows.Forms.Timer nhipT, hen; Dictionary<string, object> luotCuoi;
        IntPtr cuaSoDich, cuaSoTruoc; string tenAppDich = "", lanPhimCuoi = ""; CaiDat caiDat; volatile ChonPhimForm chonPhim; CodexPhien phienLogin; bool dangCai;
        static readonly bool NhanPhimGia = Environment.GetEnvironmentVariable("MIC_NHAN_PHIM_GIA") == "1";   // chỉ để test tự động gửi phím
        public static bool MicDaThu;
        static string FViTri { get { return Path.Combine(Loi.ThuMuc, "vi-tri.txt"); } }
        public static void LuuViTri(Point p) { try { Directory.CreateDirectory(Loi.ThuMuc); File.WriteAllText(FViTri, p.X + "," + p.Y); } catch { } }
        void UI(Action a) { try { nen.BeginInvoke(a); } catch { } }

        public App()
        {
            nen = new Form { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, Size = new Size(1, 1), Text = "Mic Chép Lời" }; var ep = nen.Handle;
            MicDaThu = Loi.LuotGanDay(20).Any(x => x.ContainsKey("ok") && true.Equals(x["ok"]));
            bo.P = Phim.DaChon(); bo.Bat = Loi.PhimBat;
            menu = new ContextMenuStrip();
            menu.Closed += (s, e) => UI(() => { if (W.GetForegroundWindow() == nen.Handle && cuaSoTruoc != IntPtr.Zero) W.SetForegroundWindow(cuaSoTruoc); });   // trả con trỏ về ô đang gõ
            icon = new IconNoi { Bam = phai => { if (tt == TT.Ghi && !phai) DungGhi(); else HienMenu(); } };
            var man = Screen.PrimaryScreen.WorkingArea; var vt = new Point(man.Right - icon.Width, man.Bottom - Ve.Px(200));
            try { var p = File.ReadAllText(FViTri).Split(','); var q = new Point(int.Parse(p[0]), int.Parse(p[1])); if (Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(new Rectangle(q.X + icon.Width / 2 - 20, q.Y, 40, 40)))) vt = q; } catch { }
            icon.Location = vt; if (Loi.HienIcon) icon.Show();
            pill = new Pill();
            khay = new NotifyIcon { Icon = Ve.TaoIcon(32), Text = "Mic Chép Lời", Visible = true };
            khay.MouseUp += (s, e) => { if (tt == TT.Ghi && e.Button == MouseButtons.Left) DungGhi(); else HienMenu(); };
            Loi.ThongBaoFn = s => UI(() => khay.ShowBalloonTip(6000, "Mic Chép Lời", s, ToolTipIcon.Warning));
            // Nghe phím ở luồng riêng: Windows âm thầm gỡ bộ nghe nếu nó trả lời chậm (vd. giao diện đang bận).
            var san = new ManualResetEvent(false);
            var lp = new Thread(() => { hookFn = XuLyPhim; hook = W.SetWindowsHookEx(W.WH_KEYBOARD_LL, hookFn, W.GetModuleHandle(null), 0); san.Set(); Application.Run(); });
            lp.IsBackground = true; lp.Priority = ThreadPriority.Highest; lp.Start(); san.WaitOne(3000);
            GhiChanDoan();
            if (!(Loi.CoMay(May.Claude) || Loi.DaDangNhap) || !MicDaThu) HienCaiDat();
        }
        public void MoLai() { UI(HienCaiDat); }   // mở app lần nữa khi đang chạy
        void GhiChanDoan()
        {
            try { Loi.GhiJson(Path.Combine(Loi.ThuMuc, "chan-doan-app.json"), new Dictionary<string, object> { { "t", Loi.Iso() }, { "ban", Loi.PhienBan }, { "nghe_phim", hook != IntPtr.Zero }, { "phim", bo.P.Ten }, { "phim_cuoi", lanPhimCuoi }, { "token_claude", Loi.CoMay(May.Claude) }, { "dang_nhap", Loi.DaDangNhap }, { "codex", Loi.TimCodex() ?? "" }, { "may", "windows" } }); } catch { }
        }
        void HienCaiDat() { if (caiDat == null || caiDat.IsDisposed) caiDat = new CaiDat(this); caiDat.Show(); if (caiDat.WindowState == FormWindowState.Minimized) caiDat.WindowState = FormWindowState.Normal; caiDat.TopMost = true; caiDat.TopMost = false; caiDat.Activate(); }   // bật rồi tắt TopMost: Windows không cho Activate thì cửa sổ vẫn nổi lên trên
        void CapNhatCaiDat(Action<CaiDat> f) { if (caiDat != null && !caiDat.IsDisposed) { f(caiDat); caiDat.CapNhat(); } }

        // ----- phím -----
        public string CachNoi { get { return bo.Bat ? bo.P.CachNoi : "bấm icon micro › Bắt đầu nói"; } }
        string CachDung { get { return bo.Bat ? "bấm " + bo.P.Ten + " để dừng" : "bấm icon để dừng"; } }
        static bool DangGiu(int vk) { return (W.GetAsyncKeyState(vk) & 0x8000) != 0; }
        static bool VuaBamChuot() { bool c = false; foreach (int vk in new[] { 1, 2, 4 }) if (W.GetAsyncKeyState(vk) != 0) c = true; return c; }
        IntPtr XuLyPhim(int n, IntPtr w, IntPtr l)
        {
            if (n < 0) return W.CallNextHookEx(hook, n, w, l);
            var k = (W.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(l, typeof(W.KBDLLHOOKSTRUCT));
            if (k.extra == W.DAU_APP || ((k.flags & W.LLKHF_INJECTED) != 0 && !NhanPhimGia)) return W.CallNextHookEx(hook, n, w, l);   // phím do app tự gửi, hoặc do bộ gõ tiếng Việt gửi
            int m = w.ToInt32(), vk = (int)k.vkCode; bool xuong = m == W.WM_KEYDOWN || m == W.WM_SYSKEYDOWN; var kem = Bo.Khong; var nay = Phim.Tim(vk);
            foreach (var b in Phim.BO_TRO) if (b != nay && (DangGiu(b.Trai) || DangGiu(b.Phai))) kem |= b.Co;
            var cp = chonPhim;
            if (cp != null) { UI(() => { if (!cp.IsDisposed) cp.NhanPhim(vk, xuong, kem); }); return (IntPtr)1; }
            bool nuot; Viec v;
            lock (bo) v = bo.Nhan(vk, xuong, kem, dongHo.Elapsed.TotalSeconds, nay != null && VuaBamChuot(), tt == TT.Ghi, out nuot);
            if (v != Viec.Khong) UI(() => Lam(v));
            if (nuot && xuong && (kem & (Bo.Alt | Bo.Win)) != 0) { W.keybd_event(0xE8, 0, 0, W.DAU_APP); W.keybd_event(0xE8, 0, W.KEYUP, W.DAU_APP); }   // đã nuốt phím chính: chèn phím rỗng để nhả Win/Alt không mở Start hay thanh menu
            return nuot ? (IntPtr)1 : W.CallNextHookEx(hook, n, w, l);
        }
        void Lam(Viec v)
        {
            if (v == Viec.Huy) { HuyGhi(); return; }
            lanPhimCuoi = Loi.Iso();
            if (v == Viec.Bam) BatTat(bo.P); else if (tt == TT.Ghi) DungGhi(); else if (v == Viec.Cham2 && tt != TT.Chep) BatGhi(bo.P);
        }
        public void DatPhim(Phim p) { if (p == null) return; p.Luu(); Loi.DatCauHinh("phim_bat", true); lock (bo) { bo.P = p; bo.Bat = true; } GhiChanDoan(); BaoXong("Phím để nói: " + p.Ten, false, false); }
        void MoChonPhim()
        {
            if (chonPhim != null) return;
            var f = new ChonPhimForm(this, bo.P); f.Activated += (s, e) => chonPhim = f; f.Deactivate += (s, e) => chonPhim = null; f.FormClosed += (s, e) => chonPhim = null; f.Show(); f.Activate();
        }
        /// Ghi 1 lần bấm phím là nói thật hay bật nhầm; nhầm nhiều thì nhắc đổi phím.
        void DoPhim(bool nham)
        {
            var p = phimBat; phimBat = null; if (p == null) return;
            try { if (p.Dem(nham, DateTime.UtcNow)) khay.ShowBalloonTip(8000, "Mic Chép Lời", "Phím " + p.Ten + " hay bật nhầm. Đổi phím khác: bấm icon › Phím để nói.", ToolTipIcon.Info); } catch { }
        }

        // ----- vị trí con trỏ chữ -----
        IntPtr CuaSoNgoai()   // cửa sổ người dùng đang gõ (bỏ qua cửa sổ của chính app)
        {
            var h = W.GetForegroundWindow(); uint pid; W.GetWindowThreadProcessId(h, out pid);
            return pid == Process.GetCurrentProcess().Id ? cuaSoTruoc : h;
        }
        Rectangle? ConTroChu()
        {
            uint pid; var gi = new W.GUITHREADINFO(); gi.cbSize = Marshal.SizeOf(gi); var cs = W.GetForegroundWindow();
            if (!W.GetGUIThreadInfo(W.GetWindowThreadProcessId(cs, out pid), ref gi)) return null;
            if (gi.hwndCaret != IntPtr.Zero && gi.rcCaret.B > gi.rcCaret.T)
            {
                var p = new W.POINT { X = gi.rcCaret.L, Y = gi.rcCaret.T }; W.ClientToScreen(gi.hwndCaret, ref p);
                return new Rectangle(p.X, p.Y, 2, gi.rcCaret.B - gi.rcCaret.T);
            }
            // Chrome, Zalo, Word không dùng con trỏ chuẩn của Windows: hỏi qua lớp trợ năng. Chạy riêng, tối đa 0,25s, vì app kia có thể đang treo.
            Rectangle? kq = null; IntPtr h = gi.hwndFocus != IntPtr.Zero ? gi.hwndFocus : cs;
            var t = new Thread(() =>
            {
                try
                {
                    var iid = new Guid("618736E0-3C3D-11CF-810C-00AA00389B71"); object o;
                    if (W.AccessibleObjectFromWindow(h, 0xFFFFFFF8, ref iid, out o) != 0 || !(o is Accessibility.IAccessible)) return;
                    int x, y, r, c; ((Accessibility.IAccessible)o).accLocation(out x, out y, out r, out c, 0);
                    if (c > 0 && c < 400 && (x != 0 || y != 0)) kq = new Rectangle(x, y, r, c);
                }
                catch { }
            });
            t.IsBackground = true; t.Start(); return t.Join(250) ? kq : null;
        }
        void HienPill(string chu)
        {
            pill.Chu = chu;
            using (var g = pill.CreateGraphics()) using (var f = Ve.Chu(12, FontStyle.Bold)) pill.Width = Ve.Px(Math.Min(480, g.MeasureString(chu, f).Width + 52));
            if (!pill.Visible)
            {
                Rectangle? r = null; try { r = ConTroChu(); } catch { }
                var c = r ?? new Rectangle(Cursor.Position.X + 12, Cursor.Position.Y + 18, 2, 18); var man = Screen.FromPoint(c.Location).WorkingArea;
                int y = c.Y - pill.Height - 6; if (y < man.Top) y = c.Bottom + 6;
                pill.Location = new Point(Math.Min(Math.Max(c.X - 4, man.Left + 4), man.Right - pill.Width - 4), Math.Min(y, man.Bottom - pill.Height)); pill.Show();
            }
            else { var man = Screen.FromControl(pill).WorkingArea; if (pill.Right > man.Right - 4) pill.Left = Math.Max(man.Left + 4, man.Right - pill.Width - 4); }
            pill.Invalidate();
        }

        // ----- ghi âm -----
        void BatTat(Phim bang) { if (tt == TT.Ghi) DungGhi(); else if (tt == TT.Chep) System.Media.SystemSounds.Beep.Play(); else BatGhi(bang); }
        void BatGhi(Phim bang)   // bang: phím đã bấm; null = bật từ menu
        {
            if (!(Loi.CoMay(May.Claude) || Loi.DaDangNhap || Loi.TimWhisper() != null)) { HienCaiDat(); return; }
            cuaSoDich = CuaSoNgoai(); if (cuaSoDich != IntPtr.Zero && W.GetForegroundWindow() != cuaSoDich) W.SetForegroundWindow(cuaSoDich);
            uint pid; W.GetWindowThreadProcessId(cuaSoDich, out pid);
            try { tenAppDich = Process.GetProcessById((int)pid).ProcessName; } catch { tenAppDich = ""; }
            string loi; ghi = GhiAm.Mo(out loi);
            if (ghi == null) { BaoXong(loi, true, false); HienCaiDat(); CapNhatCaiDat(c => c.TinMic = loi); return; }
            phimBat = bang; batDau = DateTime.Now; DatTT(TT.Ghi);
            if (claudeKN != null) claudeKN.Dong(); claudeKN = Loi.MayChon == May.Claude ? ClaudeKetNoi.Mo(null) : null;   // mở sẵn kết nối trong lúc nói -> dừng là có chữ ngay
            icon.Nhan = "0s"; HienPill("Đang nghe… " + CachDung);
            if (hen != null) hen.Stop(); if (nhipT != null) nhipT.Dispose();
            nhipT = new System.Windows.Forms.Timer { Interval = 90 };
            nhipT.Tick += (s, e) =>
            {
                if (ghi == null) return;
                int g = (int)(DateTime.Now - batDau).TotalSeconds; icon.Nhip = pill.Nhip = ghi.Muc;
                icon.Nhan = g + "s · bấm để dừng"; pill.Chu = string.Format("{0}:{1:00} · ", g / 60, g % 60) + CachDung;
                icon.Invalidate(); pill.Invalidate(); if (g >= 300) DungGhi();   // tối đa 5 phút
            };
            nhipT.Start();
        }
        void HuyGhi()
        {
            if (tt != TT.Ghi) return;
            nhipT.Stop(); if (ghi != null) { ghi.Dung(); ghi = null; } if (claudeKN != null) { claudeKN.Dong(); claudeKN = null; }
            DoPhim((DateTime.Now - batDau).TotalSeconds <= 2);   // nói lâu hơn rồi mới huỷ là đổi ý, không phải bật nhầm
            DatTT(TT.Nghi); icon.Nhan = ""; pill.Hide(); icon.Invalidate();
        }
        void DungGhi()
        {
            if (tt != TT.Ghi) return;
            if ((DateTime.Now - batDau).TotalSeconds < 0.6) { HuyGhi(); return; }
            nhipT.Stop(); var am = ghi.Dung(); bool im = ghi.ImLang; ghi = null; var kn = claudeKN; claudeKN = null;
            if (im)
            {
                if (kn != null) kn.Dong(); phimBat = null; string l = "Micro không có tiếng nào: bật quyền Micro trong Cài đặt Windows, hoặc kiểm nút tắt tiếng.";
                BaoXong("Micro không có tiếng", true, false); HienCaiDat(); CapNhatCaiDat(c => c.TinMic = l); return;
            }
            DatTT(TT.Chep); icon.Nhan = "đang chép…"; HienPill("Đang chép lời…"); icon.Invalidate();
            string f = Path.Combine(Path.GetTempPath(), "mic-" + Guid.NewGuid().ToString("N") + ".wav"), appTen = tenAppDich, phim = phimBat == null ? "menu" : phimBat.Ten; IntPtr dich = cuaSoDich;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                Dictionary<string, object> j;
                try { File.WriteAllBytes(f, GhiAm.Wav(am)); j = Loi.Chep(f, appTen, phim, kn); } catch (Exception e) { j = new Dictionary<string, object> { { "ok", false }, { "loi", e.Message } }; }
                try { File.Delete(f); } catch { }
                UI(() => XongLuot(j, dich));
            });
        }
        void XongLuot(Dictionary<string, object> j, IntPtr dich)
        {
            string text = Json.Chuoi(j, "text"); object ok; j.TryGetValue("ok", out ok);
            if (!true.Equals(ok) || string.IsNullOrEmpty(text))
            {
                string loi = Json.Chuoi(j, "loi") ?? "Không nghe rõ"; DoPhim(loi == "Không nghe rõ");
                BaoXong(loi.Length > 34 ? "Lỗi chép lời — xem Trạng thái" : loi, true, false); return;
            }
            MicDaThu = true; luotCuoi = j; DoPhim(false);
            object t; int thay = j.TryGetValue("thay", out t) && t is System.Collections.IList ? ((System.Collections.IList)t).Count : 0;
            bool doiMay; string nhan = Loi.NhanLuot(j, out doiMay); bool daDan = Dan(text, dich);
            BaoXong(nhan + (thay > 0 ? " · áp " + thay + " từ" : "") + (daDan ? "" : " · Ctrl+V để dán"), false, doiMay);
        }
        static bool DatClipboard(object o) { for (int i = 0; i < 5; i++) try { Clipboard.SetDataObject(o, true, 5, 40); return true; } catch { Thread.Sleep(40); } return false; }
        bool Dan(string text, IntPtr dich)
        {
            object cu = null;
            try { cu = Clipboard.ContainsText() ? (object)Clipboard.GetText() : Clipboard.ContainsImage() ? Clipboard.GetImage() : null; if (cu == null && Clipboard.ContainsFileDropList()) { var d = new DataObject(); d.SetFileDropList(Clipboard.GetFileDropList()); cu = d; } } catch { }
            if (!DatClipboard(text)) return false;
            if (dich != IntPtr.Zero && W.GetForegroundWindow() != dich) { W.SetForegroundWindow(dich); Thread.Sleep(60); }
            if (dich == IntPtr.Zero || W.GetForegroundWindow() != dich) return false;   // không đưa được cửa sổ cũ lên: chữ nằm sẵn trong clipboard
            foreach (int vk in new[] { 0xA0, 0xA1, 0xA4, 0xA5, 0x5B, 0x5C }) if (DangGiu(vk)) W.keybd_event((byte)vk, 0, W.KEYUP, W.DAU_APP);   // còn giữ Shift/Alt/Win thì Ctrl+V thành phím tắt khác
            W.keybd_event(0x11, 0, 0, W.DAU_APP); W.keybd_event(0x56, 0, 0, W.DAU_APP);
            W.keybd_event(0x56, 0, W.KEYUP, W.DAU_APP); W.keybd_event(0x11, 0, W.KEYUP, W.DAU_APP);
            if (cu != null) { var t = new System.Windows.Forms.Timer { Interval = 800 }; t.Tick += (s, e) => { t.Dispose(); DatClipboard(cu); }; t.Start(); }   // trả lại clipboard cũ
            return true;
        }
        void DatTT(TT t) { tt = t; icon.TrangThai = t; pill.TrangThai = t; icon.Invalidate(); pill.Invalidate(); }
        void BaoXong(string s, bool loi, bool thay)
        {
            DatTT(loi ? TT.Loi : thay ? TT.Thay : TT.Xong); icon.Nhan = thay ? Loi.Ten(Loi.MayChon) + " lỗi" : s.Length > 28 ? s.Substring(0, 27) + "…" : s;
            if (pill.Visible || loi || thay) HienPill(loi || thay ? s : "✓ " + s);
            if (hen != null) hen.Dispose();
            hen = new System.Windows.Forms.Timer { Interval = loi || thay ? 4000 : 1600 };
            hen.Tick += (a, b) => { hen.Stop(); if (tt == TT.Ghi || tt == TT.Chep) return; DatTT(TT.Nghi); icon.Nhan = ""; pill.Hide(); icon.Invalidate(); };
            hen.Start();
        }
        public void ThuMicro()
        {
            if (tt == TT.Ghi || tt == TT.Chep) return;
            string loi; var g = GhiAm.Mo(out loi);
            if (g == null) { CapNhatCaiDat(c => c.TinMic = loi + ". Bấm Mở cài đặt Micro để kiểm."); return; }
            CapNhatCaiDat(c => c.TinMic = "Đang nghe… nói một câu."); float cao = 0; int nhip = 0;
            var t = new System.Windows.Forms.Timer { Interval = 100 };
            t.Tick += (s, e) =>
            {
                cao = Math.Max(cao, g.Muc); if (++nhip < 20) return;
                t.Dispose(); g.Dung(); if (!g.ImLang) MicDaThu = true;
                CapNhatCaiDat(c => c.TinMic = g.ImLang ? "Windows đang chặn micro hoặc micro tắt tiếng. Bấm Mở cài đặt Micro, bật cho ứng dụng máy tính." : cao < 0.25 ? "Micro chạy nhưng tiếng rất nhỏ. Nói gần micro hơn." : "Micro nghe tốt.");
            };
            t.Start();
        }

        // ----- đăng nhập ChatGPT qua Codex -----
        public void DangNhap()
        {
            if (dangCai) return;
            string bin = Loi.TimCodex(); if (bin != null) { DangNhapBang(bin); return; }
            if (!Hoi.Bao("Cần cài Codex của OpenAI", "Mic Chép Lời đăng nhập ChatGPT qua Codex, phần mềm chính thức của OpenAI. Máy này chưa có.\n\nCài ngay bây giờ? App tải từ chatgpt.com, mất vài phút, không cần quyền quản trị.", true)) return;
            CaiRoi(Loi.LenhCaiCodex, May.ChatGPT, () => { var b = Loi.TimCodex(); if (b != null) DangNhapBang(b); return b != null; });
        }
        /// Chạy lệnh cài trong cửa sổ PowerShell nhìn thấy được, xong thì chạy tiếp "sau" (trả false = vẫn không thấy phần mềm).
        void CaiRoi(string lenh, May m, Func<bool> sau)
        {
            dangCai = true; Tin(m, "Đang cài, chờ cửa sổ PowerShell chạy xong…");
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string loi = null;
                try { using (var p = Process.Start(Loi.PowerShell("$ErrorActionPreference = 'Stop'; try { " + lenh + " } catch { Write-Host $_ -ForegroundColor Red; Read-Host 'Cai chua duoc. Bam Enter de dong'; exit 1 }", false))) { p.WaitForExit(); if (p.ExitCode != 0) loi = "Bộ cài báo lỗi (mã " + p.ExitCode + ")"; } }
                catch (Exception e) { loi = e.Message; }
                UI(() =>
                {
                    dangCai = false; Tin(m, "");
                    if (!sau()) { loi = loi ?? "Cài xong nhưng không tìm thấy phần mềm"; Loi.GhiDangNhap(m, loi); Tin(m, "Chưa cài được: " + loi); }
                });
            });
        }
        void Tin(May m, string s) { CapNhatCaiDat(c => { if (m == May.Claude) c.TinClaude = s; else c.TinGpt = s; }); }
        void DangNhapBang(string bin)
        {
            if (phienLogin != null) phienLogin.Dong(); HienCaiDat(); Tin(May.ChatGPT, "Đang mở trang đăng nhập…");
            try
            {
                CodexPhien c = null;
                c = Loi.DangNhapChatGPT(bin, u => UI(() =>
                {
                    try { Process.Start(u); Tin(May.ChatGPT, "Trình duyệt đã mở. Đăng nhập xong thì quay lại đây."); }
                    catch { DatClipboard(u); Tin(May.ChatGPT, "Không mở được trình duyệt. Đã copy địa chỉ, dán vào trình duyệt để đăng nhập."); }
                }), l => UI(() =>
                {
                    if (l == null && Json.Chuoi(Loi.CauHinh(), "bo_may") == null && !Loi.CoMay(May.Claude)) Loi.DatMay(May.ChatGPT);
                    Tin(May.ChatGPT, l == null ? "" : "Chưa đăng nhập được: " + l); if (l == null) BaoXong("Đã đăng nhập ChatGPT", false, false); GhiChanDoan();
                }));
                phienLogin = c;
            }
            catch (Exception e) { Loi.GhiDangNhap(May.ChatGPT, e.Message); Tin(May.ChatGPT, "Không mở được Codex: " + e.Message); }
        }

        // ----- token Claude -----
        public void LayTokenClaude()
        {
            if (dangCai) return;
            if (Loi.TimClaudeCode() != null) { ChaySetupToken(); return; }
            if (!Hoi.Bao("Cần cài Claude Code", "Token Claude được tạo bằng Claude Code, phần mềm chính thức của Anthropic. Máy này chưa có.\n\nCài ngay bây giờ? App tải từ claude.ai, mất vài phút, không cần quyền quản trị.", true)) return;
            CaiRoi(Loi.LenhCaiClaude, May.Claude, ChaySetupToken);
        }
        bool ChaySetupToken()
        {
            string bin = Loi.TimClaudeCode(); if (bin == null) return false;
            HienCaiDat();
            try { Process.Start(Loi.PowerShell("mode con cols=150 lines=45; & '" + bin.Replace("'", "''") + "' setup-token; Write-Host ''; Write-Host 'Boi den dong sk-ant-oat01-... roi bam Ctrl+C de copy, quay lai Mic Chep Loi bam Dan token.' -ForegroundColor Green", true)); Tin(May.Claude, "Đăng nhập ở trình duyệt, copy dòng sk-ant-oat01-… rồi bấm Dán token."); }
            catch (Exception e) { Tin(May.Claude, "Không mở được: " + e.Message); }
            return true;
        }
        public void NhapTokenClaude()
        {
            string t = Hoi.Mo("Token micro Claude", "Dán token của tài khoản Claude (gói Pro/Max).\n\nChưa có token: đóng ô này, bấm “Lấy token” ở cửa sổ cài đặt. Hoặc dùng lại token đã tạo trên máy khác.\n\nToken lưu ở " + Loi.FClaudeToken + " (trong tài khoản Windows của bạn).", "sk-ant-oat01-…", true);
            if (t == null) return;
            Tin(May.Claude, "Đang thử token…"); if (tt == TT.Nghi) { icon.Nhan = "thử token…"; icon.Invalidate(); }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string l = Loi.ThuVaLuuClaudeToken(t);
                UI(() =>
                {
                    if (tt == TT.Nghi) { icon.Nhan = ""; icon.Invalidate(); }
                    bool sai = l != null && (l.Contains("401") || l.Contains("403"));
                    Tin(May.Claude, l == null ? "" : "Chưa lưu: " + l); GhiChanDoan();
                    if (l != null) Hoi.Bao("Chưa lưu token Claude", "Thử kết nối không được: " + l + "\n\n" + (sai ? "Token sai hoặc hết hạn. Lấy token mới rồi dán lại." : "Kiểm tra mạng rồi dán lại.") + "\nToken cũ (nếu có) vẫn giữ nguyên.");
                    else if (tt != TT.Ghi && tt != TT.Chep) BaoXong("Token Claude chạy tốt", false, false);
                });
            });
        }

        // ----- menu -----
        void HienMenu()
        {
            var h = CuaSoNgoai(); if (h != IntPtr.Zero) cuaSoTruoc = h;
            TaoMenu(); W.SetForegroundWindow(nen.Handle);   // không làm bước này thì bấm ra ngoài menu không tự đóng
            menu.Show(Cursor.Position);
        }
        void TaoMenu()
        {
            menu.Items.Clear(); ToolStripItemCollection noi = menu.Items;
            Func<string, Action, bool, ToolStripMenuItem> muc = (ten, viec, chon) =>
            {
                var i = new ToolStripMenuItem(ten.Replace("&", "&&")); i.Checked = chon; i.Enabled = viec != null;
                if (viec != null) i.Click += (s, e) => viec(); noi.Add(i); return i;
            };
            Action vach = () => noi.Add(new ToolStripSeparator());
            if (tt == TT.Ghi) { muc("Huỷ ghi âm (Esc)", HuyGhi, false); vach(); }
            var nay = Loi.MayChon; muc("Bộ máy chép lời:", null, false);
            foreach (var x in new[] { May.Claude, May.ChatGPT })
            {
                var m = x; bool co = Loi.CoMay(m);
                muc("   " + Loi.Ten(m) + "  (" + (co ? (m == May.Claude ? "Anthropic" : "OpenAI") : m == May.Claude ? "chưa có token" : "chưa đăng nhập") + ")", () => { Loi.DatMay(m); if (Loi.CoMay(m)) BaoXong("Dùng " + Loi.Ten(m), false, false); else HienCaiDat(); }, m == nay);
            }
            muc("   Hỏng thì tự dùng " + Loi.Ten(Loi.Khac(nay)) + (Loi.TimWhisper() != null ? ", rồi whisper tại máy" : ""), null, false);
            vach();
            if (hook == IntPtr.Zero) muc("⚠ Không nghe được phím, mở lại app", null, false);
            else if (tt != TT.Ghi)
            {
                var con = muc("Phím để nói: " + (bo.Bat ? bo.P.Ten : "đang tắt"), () => { }, false); noi = con.DropDownItems;
                muc("Bấm phím bạn thích…", MoChonPhim, false); vach();
                foreach (var x in Phim.GoiY.Concat(Phim.GoiY.Contains(bo.P) ? new Phim[0] : new[] { bo.P })) { var p = x; muc(p.Ten + ":  " + p.CachBam, () => DatPhim(p), bo.Bat && p.Equals(bo.P)); }
                vach(); muc("Tắt phím, chỉ bấm icon", () => { Loi.DatCauHinh("phim_bat", false); lock (bo) bo.Bat = false; BaoXong("Đã tắt phím", false, false); }, !bo.Bat);
                noi = menu.Items;
            }
            if (tt != TT.Ghi) muc("Bắt đầu nói" + (bo.Bat ? " (" + bo.P.CachNoi + ")" : ""), () => UI(() => BatTat(null)), false);
            string tc = luotCuoi == null ? null : Json.Chuoi(luotCuoi, "text");
            if (tc != null)
            {
                muc("Lượt vừa rồi: " + (tc.Length > 40 ? tc.Substring(0, 40) + "…" : tc), null, false);
                muc("Chép lại lượt vừa rồi", () => { DatClipboard(tc); BaoXong("Đã chép", false, false); }, false);
            }
            muc("Dạy từ (sai → đúng)…", DayTu, false); muc("Sổ bài học…", SoBaiHoc, false); muc("Trạng thái vòng học…", TrangThai, false);
            vach();
            muc("Phím tắt khác: Ctrl + Alt + Space", null, false);
            muc("Bỏ dấu chấm cuối câu", () => { Loi.DatCauHinh("bo_cham_cuoi", !Loi.BoChamCuoi); BaoXong(Loi.BoChamCuoi ? "Bỏ chấm cuối: bật" : "Giữ chấm cuối", false, false); }, Loi.BoChamCuoi);
            muc("Hiện icon nổi", () => { bool h = !Loi.HienIcon; Loi.DatCauHinh("hien_icon", h); if (h) icon.Show(); else icon.Hide(); }, Loi.HienIcon);
            muc("Mở khi khởi động máy", DoiKhoiDong, File.Exists(LnkKhoiDong));
            muc(Loi.CoMay(May.Claude) ? "Đổi token Claude…" : "⚠ Thêm token Claude…", () => { if (Loi.CoMay(May.Claude)) NhapTokenClaude(); else HienCaiDat(); }, false);
            muc(Loi.DaDangNhap ? "Đăng nhập ChatGPT lại…" : "⚠ Đăng nhập ChatGPT…", () => { HienCaiDat(); DangNhap(); }, false);
            muc("Hướng dẫn && cài đặt…".Replace("&&", "&"), HienCaiDat, false);
            vach();
            muc("Thoát Mic Chép Lời", () => { khay.Visible = false; if (phienLogin != null) phienLogin.Dong(); ExitThread(); }, false);
        }
        static string LnkKhoiDong { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Mic Chep Loi.lnk"); } }
        void DoiKhoiDong()
        {
            try
            {
                if (File.Exists(LnkKhoiDong)) { File.Delete(LnkKhoiDong); return; }
                CaiMay.TaoLnk(LnkKhoiDong);
            }
            catch (Exception e) { Hoi.Bao("Không đặt được", e.Message); }
        }
        void DayTu()
        {
            string tc = luotCuoi == null ? null : Json.Chuoi(luotCuoi, "text");
            string s = Hoi.Mo("Dạy Mic Chép Lời", (tc != null ? "Lượt vừa rồi: “" + tc + "”\n\n" : "") + "Viết: chữ máy nghe sai → chữ đúng (gõ -> thay cho → cũng được). Từ lượt sau máy tự sửa.", "Kiều My -> Tiểu Mỹ", false);
            if (s == null) return;
            try { bool gop; var b = Loi.Day(s, luotCuoi != null ? "Dạy sau lượt " + Json.Chuoi(luotCuoi, "id") : "Người dùng dạy", out gop); BaoXong((gop ? "Đã cập nhật #" : "Đã học #") + b.Id, false, false); }
            catch (Exception e) { Hoi.Bao("Chưa lưu được", e.Message); }
        }
        void SoBaiHoc()
        {
            var ds = Loi.DocSo();
            string txt = ds.Count == 0 ? "(chưa có bài nào, chọn Dạy từ để thêm)" : string.Join("\n", ds.Select(b => "#" + b.Id + " " + (b.Bat ? "BẬT" : "tắt") + "  " + b.Sai + " → " + b.Dung + "  (áp " + b.Dem + " lần)").ToArray());
            string s = Hoi.Mo("Sổ bài học", "Gõ “tat 3”, “bat 3” hoặc “xoa 3” để đổi bài số 3.\n\n" + txt, "tat 3", false);
            if (s == null) return;
            var p = s.Split(' '); int id;
            if (p.Length != 2 || !new[] { "tat", "bat", "xoa" }.Contains(p[0]) || !int.TryParse(p[1], out id)) { Hoi.Bao("Sai cú pháp", "Ví dụ: tat 3"); return; }
            try { Loi.DoiBai(p[0], id); BaoXong("Đã " + p[0] + " #" + id, false, false); } catch (Exception e) { Hoi.Bao("Lỗi", e.Message); }
        }
        void TrangThai()
        {
            var j = Loi.TrangThai(); object v; var may = (List<string>)j["may"]; var cuoi = Loi.LuotGanDay(1).FirstOrDefault(); string loi = cuoi == null ? null : Json.Chuoi(cuoi, "loi") ?? Json.Chuoi(cuoi, "loi_claude") ?? Json.Chuoi(cuoi, "loi_nhanh");
            Hoi.Bao("Mic Chép Lời — vòng phản hồi", "Phiên bản: " + Loi.PhienBan + "\nBộ máy đang chọn: " + j["may_chon"] + "\nTổng lượt: " + j["tong_luot"]
                + "\nTừng bộ máy (200 lượt gần nhất):\n" + (may.Count == 0 ? "  —" : string.Join("\n", may.Select(x => "  • " + x).ToArray()))
                + "\nLỗi ở lượt cuối: " + (loi ?? "không") + "\nPhím để nói: " + bo.P.Ten + ", " + bo.P.SoDem + "\nBài học đang bật: " + j["bai_bat"] + "/" + j["bai_tong"]
                + "\nHọc lần cuối: " + (j.TryGetValue("hoc_cuoi", out v) ? v : "chưa") + "\nToken Claude: " + (Loi.CoMay(May.Claude) ? "có" : "CHƯA") + " · Đăng nhập ChatGPT: " + (Loi.DaDangNhap ? "có" : "CHƯA")
                + "\nLần đăng nhập cuối: " + (Loi.DangNhapCuoi() ?? "chưa có") + "\nDữ liệu: " + Loi.ThuMuc);
        }

        // ----- khởi động -----
        static void GhiLoiApp(object e) { try { Directory.CreateDirectory(Loi.ThuMuc); File.AppendAllText(Path.Combine(Loi.ThuMuc, "loi-app.txt"), Loi.Iso() + " " + Loi.PhienBan + " " + e + "\r\n"); } catch { } }
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--cai") { string l = CaiMay.CaiVaMo(); if (l != null) GhiLoiApp("cài: " + l); Environment.ExitCode = l == null ? 0 : 1; return; }
            if (args.Length > 0 && args[0] == "--go") { CaiMay.Go(); return; }
            if (args.Length == 0 && !CaiMay.DangOBanCai)   // bấm đúp tệp vừa nhận: tự cài rồi mở bản đã cài
            {
                string l = CaiMay.CaiVaMo(); if (l == null) return;
                GhiLoiApp("cài: " + l);   // không cài được (máy bị khoá quyền ghi…): chạy luôn tại chỗ
            }
            if (args.Length > 0 && args[0].StartsWith("--")) { Environment.ExitCode = DongLenh(args); return; }
            bool moi; var khoa = new Mutex(true, "MicChepLoi-1-ban", out moi); var goi = new EventWaitHandle(false, EventResetMode.AutoReset, "MicChepLoi-mo-lai");
            if (!moi) { goi.Set(); return; }   // đang chạy rồi: gọi bản đó hiện cửa sổ cài đặt
            try { W.SetProcessDPIAware(); } catch { }
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) Ve.S = g.DpiX / 96f;
            float tl; if (NhanTiLe(out tl)) Ve.S = tl;
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); Application.ThreadException += (s, e) => GhiLoiApp(e.Exception);   // lỗi lẻ ở giao diện: ghi lại, app chạy tiếp
            var luc = Stopwatch.StartNew();
            AppDomain.CurrentDomain.UnhandledException += (s, e) => { GhiLoiApp(e.ExceptionObject); if (luc.Elapsed.TotalSeconds > 30) { try { khoa.Close(); Process.Start(Application.ExecutablePath); } catch { } } Environment.Exit(1); };   // văng thì tự mở lại
            var app = new App();
            var nghe = new Thread(() => { while (goi.WaitOne()) app.MoLai(); }); nghe.IsBackground = true; nghe.Start();
            Application.Run(app); GC.KeepAlive(khoa);
        }
        static bool NhanTiLe(out float v) { return float.TryParse(Environment.GetEnvironmentVariable("MIC_TI_LE") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) && v >= 1 && v <= 4; }   // chỉ để test màn hình 150%
        static int DongLenh(string[] a)
        {
            W.AttachConsole(-1); try { Console.OutputEncoding = new UTF8Encoding(false); } catch { }
            if (a[0] == "--chep" && a.Length > 1) { if (a.Length > 2) Environment.SetEnvironmentVariable("MIC_BO_MAY", a[2]); Console.WriteLine(Json.Ghi(Loi.Chep(a[1], "dòng lệnh", "", null), false)); }
            else if (a[0] == "--trang-thai") { var j = Loi.TrangThai(); j["ban"] = Loi.PhienBan; j["token_claude"] = Loi.CoMay(May.Claude); j["dang_nhap"] = Loi.DaDangNhap; j["codex"] = Loi.TimCodex() ?? ""; j["claude_code"] = Loi.TimClaudeCode() ?? ""; j["dang_nhap_cuoi"] = Loi.DangNhapCuoi() ?? ""; Console.WriteLine(Json.Ghi(j, false)); }
            else if (a[0] == "--may" && a.Length > 1 && (a[1] == "claude" || a[1] == "chatgpt")) { Loi.DatMay(a[1] == "claude" ? May.Claude : May.ChatGPT); Console.WriteLine("Dùng " + a[1]); }
            else if (a[0] == "--thu-micro") { string l; var g = GhiAm.Mo(out l); if (g == null) { Console.WriteLine(l); return 1; } Thread.Sleep(2000); var am = g.Dung(); Console.WriteLine(am.Length + " byte, " + (g.ImLang ? "IM LẶNG" : "có tiếng")); if (a.Length > 1) File.WriteAllBytes(a[1], GhiAm.Wav(am)); }
            else if (a[0] == "--day" && a.Length > 1) { bool g; var b = Loi.Day(a[1], "Người dùng dạy", out g); Console.WriteLine("#" + b.Id + (g ? " (gộp)" : "")); }
            else if (a[0] == "--so") { if (a.Length > 2) Loi.DoiBai(a[1], int.Parse(a[2])); foreach (var b in Loi.DocSo()) Console.WriteLine("#" + b.Id + " " + (b.Bat ? "BẬT" : "tắt") + "  " + b.Sai + " → " + b.Dung); }
            else { Console.WriteLine("Dùng: --chep <wav> [claude|chatgpt] | --may claude|chatgpt | --thu-micro [wav] | --day \"sai → đúng\" | --so [bat|tat|xoa <id>] | --trang-thai"); return 2; }
            return 0;
        }
    }
}
