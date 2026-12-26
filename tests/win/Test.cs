// Test bản Windows, chạy bằng tests/win/chay-test.ps1.
//   loi   : lõi + phím + đăng nhập với máy chủ giả và Codex giả
//   that  : cổng thật với token sai -> phải nhận đúng HTTP 401 (chứng minh TLS + WebSocket chạy trên Windows), Codex thật trả trang đăng nhập
//   app   : app thật: bấm Shift ×2 -> ghi âm -> Shift -> chữ vào ô nhập
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using MicChepLoi;

static class Test
{
    static int n, hong;
    static void Ok(string ten, Action f) { try { f(); n++; Console.WriteLine("  ok  " + ten); } catch (Exception e) { hong++; Console.WriteLine("HONG  " + ten + " -- " + e.Message); } }
    static void Kiem(bool c, object m) { if (!c) throw new Exception(m == null ? "sai" : m.ToString()); }
    static string Env(string k) { return Environment.GetEnvironmentVariable(k); }
    static void Dat(string k, string v) { Environment.SetEnvironmentVariable(k, v); }
    static string S(Dictionary<string, object> d, string k) { return Json.Chuoi(d, k); }

    [STAThread]
    static int Main(string[] a)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (a[0] == "loi") LoiTest(); else if (a[0] == "that") That(); else AppThat(a[1], a[2]);
        Console.WriteLine(n + " dat, " + hong + " hong"); return hong == 0 ? 0 : 1;
    }

    static void LoiTest()
    {
        var bao = new List<string>(); Loi.BaoFn = s => bao.Add(s);
        string wav = Path.Combine(Loi.ThuMuc, "a.wav"), url = Env("MIC_TRANSCRIBE_URL"), ws = Env("MIC_CLAUDE_URL"), auth = Env("MIC_CODEX_AUTH");
        Directory.CreateDirectory(Loi.ThuMuc); File.WriteAllBytes(wav, GhiAm.Wav(new byte[48000])); Loi.DatCauHinh("bo_cham_cuoi", false);
        Func<Dictionary<string, object>> chep = () => Loi.Chep(wav, "Zalo", "Shift", null); bool g;

        Ok("dạy, gộp trùng, sao lưu, áp bài", () =>
        {
            Loi.Day("Kiều My → Tiểu Mỹ", "t", out g); Loi.Day("shin su -> Shin Su", "t", out g); Loi.Day("kiều my => Tiểu Mỹ", "t", out g); Kiem(g && Loi.DocSo().Count == 2 && File.Exists(Loi.FSo + ".bak"), null);
            Kiem(Loi.ApBai("kiều my à, Kiều Myx, shin su", Loi.DocSo(), new List<int>()) == "Tiểu Mỹ à, Kiều Myx, Shin Su", null);
        });
        Ok("chưa chọn bộ máy: chỉ có ChatGPT thì dùng ChatGPT, có Claude thì Claude", () =>
        {
            Dat("MIC_CLAUDE_TOKEN", null); Kiem(Loi.MayChon == May.ChatGPT, null); Dat("MIC_CLAUDE_TOKEN", "ctk"); Kiem(Loi.MayChon == May.Claude, null);
        });
        Ok("micro Claude: ghép 2 câu, áp bài, nhãn", () =>
        {
            var l = chep(); Kiem(S(l, "duong") == "claude" && S(l, "text") == "Tiểu Mỹ ơi, gọi Shin Su.", Json.Ghi(l, false)); bool t; Kiem(Loi.NhanLuot(l, out t).EndsWith("s · Claude") && !t, null);
        });
        Ok("micro Claude mở sẵn từ lúc bắt đầu nói (qua 1 nhịp KeepAlive)", () =>
        {
            var kn = ClaudeKetNoi.Mo(null); Thread.Sleep(4600); Kiem(kn.ConDung, kn.LoiMsg); Kiem(S(Loi.Chep(wav, "", "", kn), "duong") == "claude", null);
        });
        Ok("bỏ dấu chấm cuối", () =>
        {
            Loi.DatCauHinh("bo_cham_cuoi", true); Kiem(S(chep(), "text") == "Tiểu Mỹ ơi, gọi Shin Su", null); Loi.DatCauHinh("bo_cham_cuoi", false); Kiem(Loi.BoCham("Gì? Vâng...") == "Gì? Vâng" && Loi.BoCham("Sao?") == "Sao?", null);
        });
        Ok("Claude 401 -> ChatGPT chép thay, nhãn nói rõ; hỏng 2 lượt mới báo, báo 1 lần", () =>
        {
            Dat("MIC_CLAUDE_TOKEN", "sai"); bao.Clear(); var l = chep(); bool t; string nh = Loi.NhanLuot(l, out t);
            Kiem(S(l, "duong") == "nhanh" && S(l, "text") == "Tiểu Mỹ ơi, gọi Shin Su.", Json.Ghi(l, false)); Kiem(t && nh == "Claude lỗi: token sai/hết hạn → ChatGPT", nh + S(l, "loi_claude"));
            Kiem(bao.Count == 0, null); chep(); chep(); Kiem(bao.Count == 1 && bao[0].Contains("Token Claude"), bao.Count); Dat("MIC_CLAUDE_TOKEN", "ctk");
        });
        Ok("ChatGPT hỏng -> Claude chép thay", () =>
        {
            Loi.DatMay(May.ChatGPT); Dat("MIC_TRANSCRIBE_URL", Env("MIC_URL_LOI")); Dat("MIC_CODEX_BIN", "Z:\\khong"); var l = chep(); bool t; Kiem(Loi.NhanLuot(l, out t) == "ChatGPT lỗi: phiên hết hạn → Claude", Json.Ghi(l, false));
            Dat("MIC_TRANSCRIBE_URL", url); Dat("MIC_CODEX_BIN", Env("CODEX_GIA_BIN")); Kiem(S(chep(), "duong") == "nhanh", null); Loi.DatMay(May.Claude);
        });
        Ok("phiên ChatGPT hết hạn -> tự làm mới qua Codex rồi chép tiếp", () =>
        {
            Loi.DatMay(May.ChatGPT); File.WriteAllText(auth, "{\"tokens\":{\"access_token\":\"cu\",\"account_id\":\"acc\"}}"); var l = chep(); Kiem(S(l, "duong") == "nhanh", Json.Ghi(l, false)); Loi.DatMay(May.Claude);
        });
        Ok("token Claude: dọn ký tự lạ, thử trước khi lưu, sai hoặc mất mạng thì giữ token cũ", () =>
        {
            Dat("MIC_CLAUDE_TOKEN", null); Kiem(Loi.ThuVaLuuClaudeToken(" c\r\nt\u00A0k\u200B ") == null, "không lưu được"); Kiem(File.ReadAllText(Loi.FClaudeToken) == "ctk" && Loi.ClaudeToken() == "ctk", null);
            string sai = Loi.ThuVaLuuClaudeToken("token-sai"); Kiem(sai != null && sai.Contains("401"), sai); Dat("MIC_CLAUDE_URL", "ws://127.0.0.1:1/ws-ok"); string mat = Loi.ThuVaLuuClaudeToken("ctk2"); Dat("MIC_CLAUDE_URL", ws);
            Kiem(mat != null && !mat.Contains("401") && Loi.ClaudeToken() == "ctk", mat); Kiem(Loi.DangNhapCuoi().StartsWith("Claude: Micro Claude mất kết nối"), Loi.DangNhapCuoi());
        });
        foreach (var x in new[] { "ok", "hong", "tat" })
        {
            string cd = x;
            Ok("đăng nhập ChatGPT qua Codex: " + cd, () =>
            {
                Dat("CODEX_GIA", cd); File.Delete(auth); string u = null, kq = "chưa gọi"; int lan = 0; var ev = new ManualResetEvent(false);
                Loi.DangNhapChatGPT(Loi.TimCodex(), y => u = y, l => { kq = l; lan++; ev.Set(); }); Kiem(ev.WaitOne(20000), "không có kết quả"); Thread.Sleep(600); Kiem(lan == 1, lan);
                if (cd == "ok") Kiem(kq == null && u.StartsWith("https://auth.openai.com") && Loi.DaDangNhap, kq); else if (cd == "hong") Kiem(kq == "nguoi dung huy", kq); else Kiem(kq.Contains("1455"), kq);
            });
        }
        Ok("chưa đăng nhập gì -> lượt hỏng, có ghi lý do", () =>
        {
            Dat("MIC_CLAUDE_TOKEN", ""); File.Delete(Loi.FClaudeToken); File.Delete(auth); var l = chep(); Kiem(false.Equals(l["ok"]) && S(l, "loi").Contains("Chưa có token Claude") && S(l, "loi").Contains("Chưa đăng nhập ChatGPT"), S(l, "loi"));
        });
        Ok("tìm Codex: bộ cài OpenAI, app Codex (thư mục mã lạ), npm; bỏ qua lối tắt WindowsApps", () =>
        {
            string goc = Path.Combine(Loi.ThuMuc, "PathGia\\WindowsApps"), cu = Env("PATH"); Directory.CreateDirectory(goc); File.WriteAllText(Path.Combine(goc, "claude.exe"), "x"); Dat("PATH", goc); Kiem((Loi.TimClaudeCode() ?? "").IndexOf("WindowsApps") < 0, Loi.TimClaudeCode()); Dat("PATH", cu); Dat("MIC_CODEX_BIN", null);
            string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpenAI\\Codex\\bin\\ma-thu-1\\codex.exe"); bool coSan = Loi.TimCodex() != null; Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f, "x");
            try { Kiem(coSan || Loi.TimCodex() == f, Loi.TimCodex()); } finally { Directory.Delete(Path.GetDirectoryName(f), true); }
        });
        Ok("đọc PCM đúng khối data", () => { var p = GhiAm.Wav(new byte[] { 7, 7, 7, 7 }); var d = p.Take(36).Concat(Encoding.ASCII.GetBytes("LIST")).Concat(new byte[] { 2, 0, 0, 0, 1, 1 }).Concat(p.Skip(36)).ToArray(); Kiem(Loi.Pcm(d).SequenceEqual(new byte[] { 7, 7, 7, 7 }), Loi.Pcm(d).Length); });

        // ----- phím -----
        Ok("Shift ×2 / ×1; gõ chữ hoa, Ctrl+Shift, Shift+chuột không tính", () =>
        {
            bool nu; Func<BoPhim, double, bool, Viec> cham = (x, t, chuot) => { x.Nhan(0xA0, true, 0, t, chuot, false, out nu); return x.Nhan(0xA0, false, 0, t + 0.08, false, false, out nu); };
            var b = new BoPhim(); Kiem(cham(b, 0, false) == Viec.Cham1 && cham(b, 0.2, false) == Viec.Cham2, null); Kiem(cham(b, 1, false) == Viec.Cham1 && cham(b, 1.2, true) == Viec.Cham1, "chuột xen giữa");
            b = new BoPhim(); b.Nhan(0xA0, true, 0, 0, false, false, out nu); b.Nhan(0x41, true, Bo.Shift, 0.05, false, false, out nu); Kiem(!nu && b.Nhan(0xA0, false, 0, 0.1, false, false, out nu) == Viec.Khong, "Shift+A");
            b = new BoPhim(); b.Nhan(0xA0, true, Bo.Ctrl, 0, false, false, out nu); Kiem(b.Nhan(0xA0, false, Bo.Ctrl, 0.1, false, false, out nu) == Viec.Khong, "Ctrl+Shift");
        });
        Ok("phím thường và tổ hợp: bấm 1 lần, nuốt cả nhấn lẫn nhả, giữ phím chỉ tính 1; Esc chỉ nuốt khi đang nghe", () =>
        {
            bool nu; var b = new BoPhim { P = new Phim(0x4D, Bo.Ctrl | Bo.Alt) }; Kiem(b.Nhan(0x4D, true, Bo.Ctrl | Bo.Alt, 0, false, false, out nu) == Viec.Bam && nu, null); Kiem(b.Nhan(0x4D, true, Bo.Ctrl | Bo.Alt, 0.5, false, false, out nu) == Viec.Khong && nu, "lặp");
            b.Nhan(0x4D, false, 0, 0.6, false, false, out nu); Kiem(nu, "nhả"); Kiem(b.Nhan(0x4D, true, 0, 1, false, false, out nu) == Viec.Khong && !nu, "chữ m thường"); Kiem(b.Nhan(0x20, true, Bo.Ctrl | Bo.Alt, 2, false, false, out nu) == Viec.Bam, "Ctrl+Alt+Space");
            Kiem(b.Nhan(0x1B, true, 0, 3, false, false, out nu) == Viec.Khong && !nu, null); b.Nhan(0x1B, false, 0, 3.1, false, false, out nu); Kiem(b.Nhan(0x1B, true, 0, 4, false, true, out nu) == Viec.Huy && nu, null);
        });
        Ok("chọn phím: luật, lưu, đọc lại, tệp hỏng về Shift", () =>
        {
            string c; Kiem(new Phim(0x14).Xet(out c) == MucPhim.TuChoi && new Phim(0x1B).Xet(out c) == MucPhim.TuChoi && Phim.Phu.Xet(out c) == MucPhim.TuChoi, null); Kiem(new Phim(0x77).Xet(out c) == MucPhim.Duoc && new Phim(0x41).Xet(out c) == MucPhim.CanhBao && new Phim(0x41, Bo.Ctrl | Bo.Alt).Xet(out c) == MucPhim.Duoc, c);
            var p = new Phim(0x4D, Bo.Ctrl | Bo.Alt); p.Luu(); Kiem(Phim.DaChon().Equals(p) && Phim.DaChon().Ten == "Ctrl + Alt + M", Phim.DaChon().Ten); Loi.DatCauHinh("phim", new Dictionary<string, object> { { "ma", 0x1B } }); Kiem(Phim.DaChon().Equals(Phim.MacDinh), null);
            var b = new BoChonPhim(); Kiem(b.Nhan(0xA2, true, 0) == null && b.Nhan(0xA2, false, 0).Equals(new Phim(0x11)), null); b.Nhan(0xA2, true, 0); Kiem(b.Nhan(0x4D, true, Bo.Ctrl).Ten == "Ctrl + M" && b.Nhan(0xA2, false, 0) == null, null);
        });
        Ok("đo bật nhầm: 6/20 lần thì nhắc 1 lần trong 7 ngày", () => { var p = new Phim(0x78); var t = DateTime.UtcNow; int nhac = 0; for (int i = 0; i < 9; i++) if (p.Dem(true, t)) nhac++; Kiem(nhac == 1 && p.Dem(true, t.AddDays(8)), nhac); });
        Ok("trạng thái so từng bộ máy", () => { var m = (List<string>)Loi.TrangThai()["may"]; Kiem(m.Any(x => x.StartsWith("Claude:")) && m.Any(x => x.StartsWith("ChatGPT:")), string.Join("|", m.ToArray())); });
    }

    static void That()
    {
        Ok("cổng Claude thật + token sai -> HTTP 401", () => { string l = Loi.ThuClaudeToken("sk-ant-oat01-khong-co-that"); Kiem(l != null && l.Contains("HTTP 401"), l); });
        Ok("cổng ChatGPT thật + phiên sai -> có mã HTTP từ chối", () =>
        {
            Dat("MIC_CODEX_BIN", "Z:\\khong"); string f = Path.Combine(Loi.ThuMuc, "b.wav"); Directory.CreateDirectory(Loi.ThuMuc); File.WriteAllBytes(f, GhiAm.Wav(new byte[32000])); File.WriteAllText(Env("MIC_CODEX_AUTH"), "{\"tokens\":{\"access_token\":\"sai\"}}");
            string l = null; try { Loi.ChepNhanh(f, false); } catch (Exception e) { l = e.Message; } Console.WriteLine("      " + l); Kiem(l != null && l.Contains("HTTP 40"), l); Dat("MIC_CODEX_BIN", null); File.Delete(Env("MIC_CODEX_AUTH"));
        });
        Ok("Codex thật (cài bằng lệnh trong app) trả trang đăng nhập OpenAI", () =>
        {
            string bin = Loi.TimCodex(); Console.WriteLine("      " + bin); Kiem(bin != null, "không thấy Codex"); string u = null, kq = null; var ev = new ManualResetEvent(false);
            var c = Loi.DangNhapChatGPT(bin, y => { u = y; ev.Set(); }, l => { kq = l; ev.Set(); }); Kiem(ev.WaitOne(60000), "không trả lời"); Kiem(u != null && u.StartsWith("https://auth.openai.com/"), kq); c.Dong();
        });
        Ok("Claude Code thật (cài bằng lệnh trong app) tìm thấy", () => { string b = Loi.TimClaudeCode(); Console.WriteLine("      " + b); Kiem(b != null, null); });
    }

    // ----- app thật -----
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint co, UIntPtr them);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint co, uint x, uint y, uint d, UIntPtr t);
    static void Phim1(params byte[] vk) { foreach (var v in vk) keybd_event(v, 0, 0, UIntPtr.Zero); Cho(60); foreach (var v in vk.Reverse()) keybd_event(v, 0, 2, UIntPtr.Zero); Cho(60); }
    static void Cho(int ms) { var s = Stopwatch.StartNew(); while (s.ElapsedMilliseconds < ms) { Application.DoEvents(); Thread.Sleep(10); } }
    static bool ChoDen(Func<bool> f, int ms) { var s = Stopwatch.StartNew(); while (s.ElapsedMilliseconds < ms) { if (f()) return true; Cho(50); } return f(); }
    static void Bam(int x, int y) { SetCursorPos(x, y); Cho(150); mouse_event(2, 0, 0, 0, UIntPtr.Zero); mouse_event(4, 0, 0, 0, UIntPtr.Zero); Cho(700); }
    /// Bấm vào mục menu / nút của app theo tên (bắt đầu bằng).
    static void BamMuc(int pid, string ten)
    {
        for (int i = 0; i < 20; i++)
        {
            foreach (AutomationElement cs in AutomationElement.RootElement.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, pid)))
                foreach (AutomationElement x in cs.FindAll(TreeScope.Descendants, Condition.TrueCondition))
                    if (x.Current.Name.StartsWith(ten)) { var r = x.Current.BoundingRectangle; if (r.Width > 0 && !r.IsEmpty) { Bam((int)(r.X + Math.Min(40, r.Width / 2)), (int)(r.Y + r.Height / 2)); return; } }
            Cho(200);
        }
        throw new Exception("không thấy mục: " + ten);
    }
    static void MoMenu() { var m = Screen.PrimaryScreen.WorkingArea; Bam(m.Right - 100, m.Bottom - 164); }
    static string dirAnh; static void Chup(string ten) { try { var r = Screen.PrimaryScreen.Bounds; using (var b = new Bitmap(r.Width, r.Height)) { using (var g = Graphics.FromImage(b)) g.CopyFromScreen(0, 0, 0, 0, r.Size); b.Save(Path.Combine(dirAnh, ten + ".png"), ImageFormat.Png); } } catch (Exception e) { Console.WriteLine("      không chụp được: " + e.Message); } }

    static void AppThat(string exe, string anh)
    {
        dirAnh = anh; Dat("MIC_NHAN_PHIM_GIA", "1"); string cd = Path.Combine(Loi.ThuMuc, "chan-doan-app.json"); File.Delete(cd); File.Delete(Loi.FLuot);
        var f = new Form { Text = "O nhap thu", Size = new Size(620, 260), StartPosition = FormStartPosition.Manual, Location = new Point(40, 300) }; var o = new TextBox { Multiline = true, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 14) }; f.Controls.Add(o); f.Show();
        Action truoc = () => { SetForegroundWindow(f.Handle); f.Activate(); o.Focus(); Cho(300); };
        Dat("MIC_CLAUDE_TOKEN", ""); Dat("MIC_TI_LE", "1.5"); var p = Process.Start(exe); Dat("MIC_TI_LE", null);
        Ok("app mở, nghe được phím, chưa đăng nhập thì hiện cửa sổ cài đặt", () => { Kiem(ChoDen(() => File.Exists(cd), 15000), "app không lên"); Kiem(true.Equals(Loi.DocJson(cd)["nghe_phim"]), "không gắn được bộ nghe phím"); Cho(1500); Chup("1-cai-dat"); });
        p.Kill(); p.WaitForExit(); Dat("MIC_CLAUDE_TOKEN", "ctk"); File.Delete(cd); File.WriteAllText(Loi.FLuot, "{\"ok\":true}\n"); p = Process.Start(exe); ChoDen(() => File.Exists(cd), 15000); Cho(1000);
        var nhac = new System.Media.SoundPlayer(Env("MIC_WAV_PHAT")); nhac.PlayLooping();
        Ok("Shift ×2 -> nói -> Shift -> chữ vào ô nhập, clipboard cũ còn nguyên", () =>
        {
            Clipboard.SetText("đồ cũ"); truoc(); Kiem(GetForegroundWindow() == f.Handle, "ô thử không lên trước"); Phim1(0xA0); Phim1(0xA0); Cho(2500); Chup("2-dang-nghe"); Phim1(0xA0); bool co = ChoDen(() => o.Text.Length > 0, 12000); Chup("3-xong");
            Kiem(co, "không có chữ; nhật ký: " + File.ReadAllText(Loi.FLuot)); Kiem(o.Text == "kiều my ơi, gọi shin su", o.Text); Cho(1500); Kiem(Clipboard.GetText() == "đồ cũ", Clipboard.GetText());
        });
        Ok("Ctrl+Alt+Space -> nói -> bấm lại -> chữ vào ô nhập", () => { o.Clear(); truoc(); Phim1(0xA2, 0xA4, 0x20); Cho(2000); Phim1(0xA2, 0xA4, 0x20); Kiem(ChoDen(() => o.Text.Length > 0, 12000), File.ReadAllLines(Loi.FLuot).Last()); Kiem(o.Text == "kiều my ơi, gọi shin su", o.Text); });
        Ok("Esc huỷ lượt nói, không gõ gì", () => { Cho(2500); o.Clear(); truoc(); int cu = File.ReadAllLines(Loi.FLuot).Length; Phim1(0xA0); Phim1(0xA0); Cho(1500); Phim1(0x1B); Cho(2000); Kiem(o.Text == "" && File.ReadAllLines(Loi.FLuot).Length == cu, o.Text); });
        Ok("đổi phím sang F8 bằng cửa sổ chọn phím, rồi F8 -> nói -> F8 -> chữ vào ô nhập", () =>
        {
            truoc(); MoMenu(); BamMuc(p.Id, "Phím để nói"); BamMuc(p.Id, "Bấm phím bạn thích"); Phim1(0x77); Cho(500); Chup("6-chon-phim"); BamMuc(p.Id, "Dùng phím này"); Kiem(Phim.DaChon().Ten == "F8", Phim.DaChon().Ten);
            Cho(2500); o.Clear(); truoc(); Phim1(0x77); Cho(2000); Phim1(0x77); Kiem(ChoDen(() => o.Text.Length > 0, 12000), File.ReadAllLines(Loi.FLuot).Last()); Kiem(o.Text == "kiều my ơi, gọi shin su", o.Text);
        });
        Ok("dạy từ qua hộp thoại, lượt sau tự sửa", () =>
        {
            Cho(2000); truoc(); MoMenu(); BamMuc(p.Id, "Dạy từ"); Cho(500); Clipboard.SetText("shin su -> Shin Su"); Phim1(0xA2, 0x56); Cho(300); Chup("7-day-tu"); Phim1(0x0D); Cho(500); Kiem(Loi.DocSo().Count == 1, "sổ: " + Loi.DocSo().Count);
            Cho(2000); o.Clear(); truoc(); Phim1(0x77); Cho(2000); Phim1(0x77); ChoDen(() => o.Text.Length > 0, 12000); Kiem(o.Text == "kiều my ơi, gọi Shin Su", o.Text);
        });
        nhac.Stop(); Cho(2500);
        Ok("bấm icon mở menu, bấm ra ngoài thì menu đóng và con trỏ về ô nhập", () =>
        {
            truoc(); var m = Screen.PrimaryScreen.WorkingArea; string[] vt = File.Exists(Path.Combine(Loi.ThuMuc, "vi-tri.txt")) ? null : new string[0]; Kiem(vt != null, "vị trí icon đã đổi"); float s = 1; using (var g = Graphics.FromHwnd(IntPtr.Zero)) s = g.DpiX / 96f;
            SetCursorPos(m.Right - (int)(100 * s), m.Bottom - (int)(164 * s)); Cho(200); mouse_event(2, 0, 0, 0, UIntPtr.Zero); mouse_event(4, 0, 0, 0, UIntPtr.Zero); Cho(1200); Chup("4-menu"); bool mo = GetForegroundWindow() != f.Handle;
            SetCursorPos(80, 420); Cho(100); mouse_event(2, 0, 0, 0, UIntPtr.Zero); mouse_event(4, 0, 0, 0, UIntPtr.Zero); Cho(900); Chup("5-dong-menu"); Kiem(mo && GetForegroundWindow() == f.Handle, mo ? "con trỏ không về ô nhập" : "menu không mở");
        });
        Ok("app không ghi lỗi nào và còn chạy", () => { string l = Path.Combine(Loi.ThuMuc, "loi-app.txt"); Kiem(!p.HasExited, "đã tắt"); Kiem(!File.Exists(l), File.Exists(l) ? File.ReadAllText(l) : ""); });
        try { p.Kill(); } catch { }
    }
}
