// Mic Chép Lời cho Windows — LÕI (không giao diện). Viết theo C# 5 để biên dịch bằng csc.exe có sẵn trong Windows 10/11.
// Chép lời bằng micro Claude hoặc ChatGPT (phiên Codex %USERPROFILE%\.codex\auth.json), dự phòng whisper; sổ bài học "sai → đúng", nhật ký, đếm lỗi liền.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace MicChepLoi
{
    // ---------- JSON tối giản (Dictionary<string,object> / List<object> / string / double / bool / null) ----------
    public static class Json
    {
        public static object Parse(string s) { int i = 0; object v = Doc(s, ref i); return v; }
        static void Trang(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Doc(string s, ref int i)
        {
            Trang(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON hết giữa chừng");
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++; Trang(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Trang(s, ref i); string k = (string)Doc(s, ref i); Trang(s, ref i); i++; // ':'
                    d[k] = Doc(s, ref i); Trang(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return d;
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++; Trang(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true) { l.Add(Doc(s, ref i)); Trang(s, ref i); if (s[i] == ',') { i++; continue; } i++; return l; }
            }
            if (c == '"')
            {
                var sb = new StringBuilder(); i++;
                while (s[i] != '"')
                {
                    if (s[i] == '\\')
                    {
                        i++; char e = s[i];
                        if (e == 'n') sb.Append('\n'); else if (e == 't') sb.Append('\t'); else if (e == 'r') sb.Append('\r');
                        else if (e == 'b') sb.Append('\b'); else if (e == 'f') sb.Append('\f');
                        else if (e == 'u') { sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                        else sb.Append(e);
                        i++;
                    }
                    else sb.Append(s[i++]);
                }
                i++; return sb.ToString();
            }
            if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
            if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
            if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
            int j = i; while (j < s.Length && "+-0123456789.eE".IndexOf(s[j]) >= 0) j++;
            double so = double.Parse(s.Substring(i, j - i), CultureInfo.InvariantCulture); i = j; return so;
        }
        public static string Ghi(object o, bool dep)
        {
            var sb = new StringBuilder(); Viet(sb, o, dep ? 0 : -1); return sb.ToString();
        }
        static void Viet(StringBuilder sb, object o, int muc)
        {
            string xuong = muc >= 0 ? "\n" + new string(' ', muc + 1) : "", dong = muc >= 0 ? "\n" + new string(' ', muc) : "";
            int con = muc >= 0 ? muc + 1 : -1;
            if (o == null) sb.Append("null");
            else if (o is bool) sb.Append((bool)o ? "true" : "false");
            else if (o is string) VietChuoi(sb, (string)o);
            else if (o is int || o is long || o is double || o is float)
                sb.Append(Convert.ToDouble(o).ToString("R", CultureInfo.InvariantCulture));
            else if (o is Dictionary<string, object>)
            {
                var d = (Dictionary<string, object>)o; sb.Append('{'); bool dau = true;
                foreach (var kv in d.OrderBy(k => k.Key, StringComparer.Ordinal))
                { if (!dau) sb.Append(','); dau = false; sb.Append(xuong); VietChuoi(sb, kv.Key); sb.Append(muc >= 0 ? ": " : ":"); Viet(sb, kv.Value, con); }
                if (d.Count > 0) sb.Append(dong); sb.Append('}');
            }
            else if (o is System.Collections.IEnumerable)
            {
                sb.Append('['); bool dau = true;
                foreach (var x in (System.Collections.IEnumerable)o) { if (!dau) sb.Append(','); dau = false; sb.Append(xuong); Viet(sb, x, con); }
                if (!dau) sb.Append(dong); sb.Append(']');
            }
            else VietChuoi(sb, o.ToString());
        }
        static void VietChuoi(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                if (c == '"') sb.Append("\\\""); else if (c == '\\') sb.Append("\\\\"); else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r"); else if (c == '\t') sb.Append("\\t");
                else if (c < 0x20) sb.Append("\\u" + ((int)c).ToString("x4")); else sb.Append(c);
            }
            sb.Append('"');
        }
        public static Dictionary<string, object> Dict(object o) { return o as Dictionary<string, object> ?? new Dictionary<string, object>(); }
        public static string Chuoi(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v is string ? (string)v : null; }
        public static double So(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v is double ? (double)v : 0; }
    }

    // ---------- Shift ×2 / ×1 (giống bản macOS) ----------
    public enum KqShift { Khong, Cham1, Cham2 }
    public class BoShift
    {
        double? nhanLuc; bool lanLan; double chamCuoi = -100;
        public KqShift Shift(bool xuong, double t, bool phimBoTroKhac)
        {
            if (xuong) { nhanLuc = t; lanLan = phimBoTroKhac; return KqShift.Khong; }
            if (!nhanLuc.HasValue) return KqShift.Khong;
            double n = nhanLuc.Value; nhanLuc = null;
            if (lanLan || phimBoTroKhac || t - n > 0.35) { chamCuoi = -100; return KqShift.Khong; }
            if (t - chamCuoi <= 0.4) { chamCuoi = -100; return KqShift.Cham2; }
            chamCuoi = t; return KqShift.Cham1;
        }
        public bool DangGiu { get { return nhanLuc.HasValue; } }
        public void PhimKhac() { if (nhanLuc.HasValue) lanLan = true; chamCuoi = -100; }
    }

    public enum May { Claude, ChatGPT }
    public class Bai { public int Id; public string Sai, Dung, Nguon, Ngay; public bool Bat; public int Dem; }

    public static class Loi
    {
        public static Action<string> BaoFn = BaoMacDinh;
        static string Env(string k) { return Environment.GetEnvironmentVariable(k); }
        public static string ThuMuc { get { return Env("MIC_DU_LIEU") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MicChepLoi"); } }
        public static string FSo { get { return Path.Combine(ThuMuc, "so-bai-hoc.json"); } }
        public static string FLuot { get { return Path.Combine(ThuMuc, "luot.jsonl"); } }
        public static string FTT { get { return Path.Combine(ThuMuc, "trang-thai.json"); } }
        public static string FCauHinh { get { return Path.Combine(ThuMuc, "cau-hinh.json"); } }
        public static string CodexHome { get { return Env("CODEX_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex"); } }
        public static string FAuth { get { return Env("MIC_CODEX_AUTH") ?? Path.Combine(CodexHome, "auth.json"); } }
        public static string UrlNhanh { get { return Env("MIC_TRANSCRIBE_URL") ?? "https://chatgpt.com/backend-api/transcribe"; } }
        public static string UrlClaude { get { return Env("MIC_CLAUDE_URL") ?? "wss://api.anthropic.com/api/ws/speech_to_text/voice_stream"; } }
        public const int TranBai = 300;
        public const string PhienBan = "2.8";
        public static void BatTls()   // app biên dịch bằng csc cũ mặc định dùng TLS 1.0, các cổng đều từ chối
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            ServicePointManager.DefaultConnectionLimit = Math.Max(10, ServicePointManager.DefaultConnectionLimit); ServicePointManager.Expect100Continue = false;
        }

        public static string Iso() { return DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture); }
        public static Dictionary<string, object> DocJson(string f) { try { return Json.Dict(Json.Parse(File.ReadAllText(f, Encoding.UTF8))); } catch { return null; } }
        public static void GhiJson(string f, object o)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(f));
            string tam = f + ".tmp"; File.WriteAllText(tam, Json.Ghi(o, true), new UTF8Encoding(false));
            if (File.Exists(f)) File.Delete(f); File.Move(tam, f);
        }
        public static Dictionary<string, object> CauHinh() { return DocJson(FCauHinh) ?? new Dictionary<string, object>(); }

        // ---------- sổ bài học ----------
        public static List<Bai> DocSo()
        {
            var ds = new List<Bai>(); var j = DocJson(FSo); object l;
            if (j != null && j.TryGetValue("bai", out l) && l is List<object>)
                foreach (var o in (List<object>)l)
                {
                    var d = Json.Dict(o); object bat;
                    ds.Add(new Bai { Id = (int)Json.So(d, "id"), Sai = Json.Chuoi(d, "sai") ?? "", Dung = Json.Chuoi(d, "dung") ?? "", Nguon = Json.Chuoi(d, "nguon") ?? "",
                        Ngay = Json.Chuoi(d, "ngay") ?? "", Bat = !d.TryGetValue("bat", out bat) || !(bat is bool) || (bool)bat, Dem = (int)Json.So(d, "dem") });
                }
            return ds;
        }
        public static void GhiSo(List<Bai> ds, bool saoLuu)
        {
            if (saoLuu && File.Exists(FSo)) File.Copy(FSo, FSo + ".bak", true);   // giữ bản sao trước khi ghi
            var l = ds.Select(b => (object)new Dictionary<string, object> { { "id", b.Id }, { "sai", b.Sai }, { "dung", b.Dung }, { "nguon", b.Nguon }, { "ngay", b.Ngay }, { "bat", b.Bat }, { "dem", b.Dem } }).ToList();
            GhiJson(FSo, new Dictionary<string, object> { { "bai", l } });
        }
        static readonly Regex ReBai = new Regex("^[\"“']?(.+?)[\"”']?\\s*(?:→|->|=>|\\bthành\\b)\\s*[\"“']?(.+?)[\"”']?\\s*\\.?$", RegexOptions.IgnoreCase);
        public static string[] TachBai(string cau)
        {
            var m = ReBai.Match((cau ?? "").Trim());
            if (!m.Success) return null;
            string sai = m.Groups[1].Value.Trim(), dung = m.Groups[2].Value.Trim();
            if (sai.Length == 0 || dung.Length == 0 || sai.Length > 60 || dung.Length > 60 || sai == dung) return null;
            return new[] { sai, dung };
        }
        public static Bai Day(string cau, string nguon, out bool gop)
        {
            var t = TachBai(cau);
            if (t == null) throw new Exception("Viết theo mẫu: chữ sai → chữ đúng (vd: Kiều My → Tiểu Mỹ)");
            var ds = DocSo();
            var cu = ds.FirstOrDefault(b => string.Equals(b.Sai, t[0], StringComparison.CurrentCultureIgnoreCase));   // gộp trùng theo chữ sai
            if (cu != null) { cu.Dung = t[1]; cu.Bat = true; cu.Ngay = Iso(); cu.Nguon = nguon; GhiSo(ds, true); gop = true; return cu; }
            if (ds.Count(b => b.Bat) >= TranBai) throw new Exception("Sổ đã có " + TranBai + " bài đang bật, tắt bớt bài cũ trước");
            var moi = new Bai { Id = (ds.Count == 0 ? 0 : ds.Max(b => b.Id)) + 1, Sai = t[0], Dung = t[1], Nguon = nguon, Ngay = Iso(), Bat = true, Dem = 0 };
            ds.Add(moi); GhiSo(ds, true); gop = false; return moi;
        }
        public static void DoiBai(string lenh, int id)
        {
            var ds = DocSo(); var b = ds.FirstOrDefault(x => x.Id == id);
            if (b == null) throw new Exception("Không có bài #" + id);
            if (lenh == "xoa") ds.Remove(b); else b.Bat = lenh == "bat";
            GhiSo(ds, true);
        }
        // Áp MỌI bài đang bật (không cắt), bài có chữ sai dài trước.
        public static string ApBai(string text, List<Bai> ds, List<int> thay)
        {
            foreach (var b in ds.Where(x => x.Bat).OrderByDescending(x => x.Sai.Length))
            {
                var re = new Regex("(?<![\\p{L}\\p{N}])" + Regex.Escape(b.Sai) + "(?![\\p{L}\\p{N}])", RegexOptions.IgnoreCase);
                string moi = re.Replace(text, b.Dung.Replace("$", "$$"));
                if (moi != text) { thay.Add(b.Id); text = moi; }
            }
            return text;
        }

        // ---------- dấu chấm cuối câu ----------
        static bool Co(string k, bool macDinh) { object v; return CauHinh().TryGetValue(k, out v) && v is bool ? (bool)v : macDinh; }
        public static void DatCauHinh(string k, object v) { var c = CauHinh(); c[k] = v; GhiJson(FCauHinh, c); }
        public static bool BoChamCuoi { get { return Co("bo_cham_cuoi", true); } }
        public static bool HienIcon { get { return Co("hien_icon", true); } }
        public static bool PhimBat { get { return Co("phim_bat", true); } }
        public static bool NhacPhim { get { return Co("nhac_phim", true); } }
        /// Bỏ dấu chấm ở CUỐI (cả "..." và "。"); giữ "?", "!" và dấu chấm giữa các câu.
        public static string BoCham(string t) { return t.Trim().TrimEnd('.', '。', '…', ' '); }

        // ---------- bộ máy chép lời ----------
        public static string Ten(May m) { return m == May.Claude ? "Claude" : "ChatGPT"; }
        public static string Duong(May m) { return m == May.Claude ? "claude" : "nhanh"; }   // "nhanh" = ChatGPT (giữ tên cũ trong nhật ký)
        public static May Khac(May m) { return m == May.Claude ? May.ChatGPT : May.Claude; }
        static May? MayTu(string s) { return s == "claude" ? May.Claude : s == "chatgpt" ? May.ChatGPT : (May?)null; }
        /// Chưa chọn thì lấy bộ máy đã đăng nhập (Claude trước).
        public static May MayChon { get { return MayTu(Env("MIC_BO_MAY")) ?? MayTu(Json.Chuoi(CauHinh(), "bo_may")) ?? (CoMay(May.Claude) || !DaDangNhap ? May.Claude : May.ChatGPT); } }
        public static void DatMay(May m) { DatCauHinh("bo_may", m == May.Claude ? "claude" : "chatgpt"); }
        public static bool CoMay(May m) { return m == May.Claude ? ClaudeToken() != null : DaDangNhap; }

        // ---------- phiên Claude ----------
        public static string FClaudeToken { get { return Path.Combine(ThuMuc, "claude-token"); } }
        /// Bỏ MỌI khoảng trắng, xuống dòng, ký tự ẩn (kể cả ở giữa): copy từ cửa sổ lệnh hay bị ngắt dòng.
        public static string SachToken(string t) { return new string((t ?? "").Where(c => c >= 0x21 && c <= 0x7E).ToArray()); }
        /// Thứ tự: MIC_CLAUDE_TOKEN (test) › CLAUDE_CODE_OAUTH_TOKEN › tệp claude-token › dòng CLAUDE_CODE_OAUTH_TOKEN= trong cau-hinh.claude_env_file.
        public static string ClaudeToken()
        {
            Func<string, string> sach = x => { var y = SachToken(x); return y.Length == 0 ? null : y; };
            string t = Env("MIC_CLAUDE_TOKEN"); if (t != null) return sach(t);
            t = sach(Env("CLAUDE_CODE_OAUTH_TOKEN")); if (t != null) return t;
            try { t = sach(File.ReadAllText(FClaudeToken, Encoding.UTF8)); if (t != null) return t; } catch { }
            try
            {
                string f = Json.Chuoi(CauHinh(), "claude_env_file");
                if (f != null) { var m = Regex.Match(File.ReadAllText(Environment.ExpandEnvironmentVariables(f), Encoding.UTF8), "^CLAUDE_CODE_OAUTH_TOKEN=[\"']?([^\"'\\r\\n]+)", RegexOptions.Multiline); if (m.Success) return sach(m.Groups[1].Value); }
            }
            catch { }
            return null;
        }
        /// Nối thử tới cổng thật bằng 1 giây im lặng. null = dùng được, còn lại là lý do.
        public static string ThuClaudeToken(string t)
        {
            var kn = ClaudeKetNoi.Mo(t);
            try { kn.Chep(new byte[32000], 12); } catch (Exception e) { return e.Message; }
            return kn.HoanTat ? null : kn.LoiMsg ?? "Claude đóng kết nối giữa chừng";
        }
        /// Dọn, thử kết nối, được mới lưu. null = đã lưu; còn lại là lý do (token cũ giữ nguyên).
        public static string ThuVaLuuClaudeToken(string t)
        {
            string s = SachToken(t), l = s.Length == 0 ? "Chưa có token nào được dán" : ThuClaudeToken(s);
            if (l == null) try { Directory.CreateDirectory(ThuMuc); File.WriteAllText(FClaudeToken, s, new UTF8Encoding(false)); } catch (Exception e) { l = "Không ghi được tệp: " + e.Message; }
            GhiDangNhap(May.Claude, l); return l;
        }
        public static string ChepClaude(string wav, ClaudeKetNoi kn)
        {
            byte[] am = Pcm(File.ReadAllBytes(wav));
            if (kn == null || !kn.ConDung) { if (kn != null) kn.Dong(); kn = ClaudeKetNoi.Mo(null); }
            if (kn == null) throw new Exception("Chưa có token Claude");
            return kn.Chep(am, 12 + am.Length / 320000.0);   // đoạn dài thì cho thêm thời gian gửi
        }
        /// PCM trong tệp WAV (đọc đúng khối "data", không phải luôn ở byte 44).
        public static byte[] Pcm(byte[] d)
        {
            if (d.Length <= 12 || Encoding.ASCII.GetString(d, 0, 4) != "RIFF") return d;
            long i = 12;
            while (i + 8 <= d.Length)
            {
                long n = BitConverter.ToUInt32(d, (int)i + 4);
                if (Encoding.ASCII.GetString(d, (int)i, 4) == "data") return d.Skip((int)i + 8).Take((int)Math.Min(n, d.Length - i - 8)).ToArray();
                i += 8 + n + (n & 1);
            }
            return new byte[0];
        }
        /// Nhật ký đăng nhập: để biết đăng nhập hỏng vì sao (không ghi token).
        public static string FDangNhap { get { return Path.Combine(ThuMuc, "dang-nhap.jsonl"); } }
        public static void GhiDangNhap(May m, string loi)
        {
            try
            {
                Directory.CreateDirectory(ThuMuc);
                File.AppendAllText(FDangNhap, Json.Ghi(new Dictionary<string, object> { { "t", Iso() }, { "may", Ten(m) }, { "ok", loi == null }, { "loi", loi }, { "ban", PhienBan } }, false) + "\n", new UTF8Encoding(false));
            }
            catch { }
        }
        public static string DangNhapCuoi()
        {
            try { var d = Json.Dict(Json.Parse(File.ReadAllLines(FDangNhap, Encoding.UTF8).Last(x => x.Trim().Length > 0))); return Json.Chuoi(d, "may") + ": " + (Json.Chuoi(d, "loi") ?? "được"); } catch { return null; }
        }

        // ---------- phiên ChatGPT (Codex) ----------
        public static string[] Token()
        {
            var j = DocJson(FAuth); if (j == null) return null;
            object tk; if (!j.TryGetValue("tokens", out tk)) return null;
            var d = Json.Dict(tk); string a = Json.Chuoi(d, "access_token");
            return string.IsNullOrEmpty(a) ? null : new[] { a, Json.Chuoi(d, "account_id") };
        }
        public static bool DaDangNhap { get { return Token() != null; } }
        /// Lấy lại PATH từ Windows: vừa cài Codex/Node xong thì app đang chạy vẫn giữ PATH cũ.
        public static void LamMoiPath()
        {
            try
            {
                var ds = (Env("PATH") ?? "").Split(';').ToList();
                foreach (var noi in new[] { EnvironmentVariableTarget.Machine, EnvironmentVariableTarget.User })
                    foreach (var p in (Environment.GetEnvironmentVariable("PATH", noi) ?? "").Split(';'))
                    { string q = Environment.ExpandEnvironmentVariables(p.Trim()); if (q.Length > 0 && !ds.Contains(q, StringComparer.OrdinalIgnoreCase)) ds.Add(q); }
                Environment.SetEnvironmentVariable("PATH", string.Join(";", ds.ToArray()));
            }
            catch { }
        }
        static string TimTep(string ten, params string[] truoc)
        {
            LamMoiPath();
            var ds = truoc.ToList();
            foreach (var p in (Env("PATH") ?? "").Split(';'))
            {
                if (p.IndexOf("\\WindowsApps", StringComparison.OrdinalIgnoreCase) >= 0) continue;   // chỗ này là lối tắt mở app cửa sổ, không phải bản dòng lệnh
                foreach (var duoi in new[] { ".exe", ".cmd" }) try { ds.Add(Path.Combine(p.Trim(), ten + duoi)); } catch { }
            }
            return ds.FirstOrDefault(p => { try { return !string.IsNullOrEmpty(p) && File.Exists(p); } catch { return false; } });
        }
        static string Thu(Environment.SpecialFolder f, string duoi) { return Path.Combine(Environment.GetFolderPath(f), duoi); }
        /// Codex từ: bộ cài chính thức của OpenAI · app Codex/ChatGPT cho Windows (thư mục con đổi tên theo bản) · npm · WinGet · PATH.
        public static string TimCodex()
        {
            if (Env("MIC_CODEX_BIN") != null) return File.Exists(Env("MIC_CODEX_BIN")) ? Env("MIC_CODEX_BIN") : null;
            string app = null, goc = Thu(Environment.SpecialFolder.LocalApplicationData, "OpenAI\\Codex\\bin");
            try { if (Directory.Exists(goc)) app = Directory.GetFiles(goc, "codex.exe", SearchOption.AllDirectories).OrderByDescending(f => File.GetLastWriteTimeUtc(f)).FirstOrDefault(); } catch { }
            return TimTep("codex", Thu(Environment.SpecialFolder.LocalApplicationData, "Programs\\OpenAI\\Codex\\bin\\codex.exe"), app,
                Thu(Environment.SpecialFolder.ApplicationData, "npm\\codex.cmd"), Thu(Environment.SpecialFolder.LocalApplicationData, "Microsoft\\WinGet\\Links\\codex.exe"));
        }
        public static string TimClaudeCode() { return TimTep("claude", Thu(Environment.SpecialFolder.UserProfile, ".local\\bin\\claude.exe"), Thu(Environment.SpecialFolder.ApplicationData, "npm\\claude.cmd")); }
        /// Lệnh PowerShell cài bản dòng lệnh chính thức. Chỉ chạy sau khi người dùng đồng ý.
        public const string LenhCaiCodex = "[Net.ServicePointManager]::SecurityProtocol = 'Tls12'; $env:CODEX_NON_INTERACTIVE = '1'; irm https://chatgpt.com/codex/install.ps1 | iex";
        public const string LenhCaiClaude = "[Net.ServicePointManager]::SecurityProtocol = 'Tls12'; irm https://claude.ai/install.ps1 | iex";
        public static ProcessStartInfo PowerShell(string lenh, bool giuCuaSo)
        {
            var si = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass " + (giuCuaSo ? "-NoExit " : "") + "-Command \"" + lenh.Replace("\"", "\\\"") + "\"");   // để lệnh ở dạng đọc được: lệnh mã hoá dễ bị phần mềm diệt virus chặn
            si.UseShellExecute = false; return si;
        }
        public static ProcessStartInfo LenhCodex(string bin, string thamSo, bool an)
        {
            bool cmd = bin.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) || bin.EndsWith(".bat", StringComparison.OrdinalIgnoreCase);
            var p = new ProcessStartInfo(cmd ? "cmd.exe" : bin, cmd ? "/c \"\"" + bin + "\" " + thamSo + "\"" : thamSo);
            p.UseShellExecute = false; p.CreateNoWindow = an;
            return p;
        }
        /// Làm mới phiên qua `codex app-server` (account/read refreshToken) — client chính thức của OpenAI.
        public static bool LamMoiPhien(int hanMs)
        {
            string bin = TimCodex(); if (bin == null) return false;
            CodexPhien c = null;
            try
            {
                var ev = new ManualResetEvent(false); bool ok = false;
                c = new CodexPhien(bin); c.Tat = l => ev.Set();
                c.KhoiDong(() => c.Goi("account/read", new Dictionary<string, object> { { "refreshToken", true } }, e => { ok = !e.ContainsKey("error"); ev.Set(); }));
                ev.WaitOne(hanMs); return ok;
            }
            catch { return false; }
            finally { if (c != null) c.Dong(); }
        }
        /// Đăng nhập ChatGPT. moUrl: mở trang đăng nhập; xong(null) = được, xong(lý do) = hỏng, chỉ gọi 1 lần. Trả phiên để huỷ được.
        public static CodexPhien DangNhapChatGPT(string bin, Action<string> moUrl, Action<string> xong)
        {
            int daBao = 0; CodexPhien c = new CodexPhien(bin);
            Action<string> bao = l =>
            {
                if (Interlocked.Exchange(ref daBao, 1) != 0) return;
                if (l == null) for (int i = 0; i < 20 && !DaDangNhap; i++) Thread.Sleep(100);
                if (l == null && !DaDangNhap) l = "Đăng nhập xong nhưng không thấy tệp phiên " + FAuth;
                GhiDangNhap(May.ChatGPT, l); c.Dong(); xong(l);
            };
            c.Tat = l => bao("Codex tự thoát" + (l.Length > 0 ? ": " + l : ""));
            c.Nhan = e =>
            {
                if (Json.Chuoi(e, "method") != "account/login/completed") return;
                object pa; e.TryGetValue("params", out pa); var d = Json.Dict(pa); object ok;
                bao(d.TryGetValue("success", out ok) && ok is bool && (bool)ok ? null : Json.Chuoi(d, "error") ?? "OpenAI báo đăng nhập chưa xong");
            };
            c.KhoiDong(() => c.Goi("account/login/start", new Dictionary<string, object> { { "type", "chatgpt" } }, e =>
            {
                object r; e.TryGetValue("result", out r); string u = Json.Chuoi(Json.Dict(r), "authUrl");
                if (u != null) { moUrl(u); return; }
                object l; e.TryGetValue("error", out l); bao(Json.Chuoi(Json.Dict(l), "message") ?? "Codex không trả trang đăng nhập (bản Codex quá cũ?)");
            }));
            return c;
        }

        // ---------- chép lời ----------
        public static string ChepNhanh(string wav, bool thuLai)
        {
            var tk = Token(); if (tk == null) throw new WebException("Chưa đăng nhập ChatGPT");
            BatTls();
            string ranh = "MicChepLoi-" + Guid.NewGuid().ToString("N");
            var rq = (HttpWebRequest)WebRequest.Create(UrlNhanh);
            rq.Method = "POST"; rq.Timeout = 20000; rq.ContentType = "multipart/form-data; boundary=" + ranh;
            rq.Headers["Authorization"] = "Bearer " + tk[0]; rq.Headers["originator"] = "codex_cli_rs";
            if (tk[1] != null) rq.Headers["ChatGPT-Account-Id"] = tk[1];
            byte[] dau = Encoding.UTF8.GetBytes("--" + ranh + "\r\nContent-Disposition: form-data; name=\"file\"; filename=\"audio.wav\"\r\nContent-Type: audio/wav\r\n\r\n");
            byte[] cuoi = Encoding.UTF8.GetBytes("\r\n--" + ranh + "--\r\n"), am = File.ReadAllBytes(wav);
            rq.ContentLength = dau.Length + am.Length + cuoi.Length;
            using (var s = rq.GetRequestStream()) { s.Write(dau, 0, dau.Length); s.Write(am, 0, am.Length); s.Write(cuoi, 0, cuoi.Length); }
            try
            {
                using (var r = (HttpWebResponse)rq.GetResponse())
                using (var doc = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    string t = Json.Chuoi(Json.Dict(Json.Parse(doc.ReadToEnd())), "text");
                    if (t == null) throw new WebException("Cổng chép lời ChatGPT trả sai dạng");
                    return t.Trim();
                }
            }
            catch (WebException e)
            {
                var r = e.Response as HttpWebResponse; int ma = r == null ? 0 : (int)r.StatusCode;
                if (ma == 401 && thuLai && LamMoiPhien(20000)) return ChepNhanh(wav, false);   // phiên hết hạn -> làm mới 1 lần
                throw new WebException(ma > 0 ? "Cổng chép lời ChatGPT trả HTTP " + ma : e.Message);
            }
        }
        /// { tệp chạy, tệp model } hoặc null khi máy chưa cài đủ.
        public static string[] TimWhisper()
        {
            string bin = Env("MIC_WHISPER_BIN"), mo = Env("MIC_WHISPER_MODEL") ?? Thu(Environment.SpecialFolder.UserProfile, ".cache\\whisper\\ggml-large-v3-turbo-q5_0.bin");
            if (bin != null) return File.Exists(bin) ? new[] { bin, mo } : null;
            if (!File.Exists(mo)) return null;
            bin = TimTep("whisper-cli"); return bin == null ? null : new[] { bin, mo };
        }
        public static string ChepWhisper(string wav)
        {
            var w = TimWhisper(); if (w == null) throw new Exception("Máy không có whisper dự phòng");
            string bin = w[0], mo = w[1];
            var si = new ProcessStartInfo(bin, "-m \"" + mo + "\" -l vi -nt -np -f \"" + wav + "\"");
            si.UseShellExecute = false; si.CreateNoWindow = true; si.RedirectStandardOutput = true; si.StandardOutputEncoding = Encoding.UTF8;
            using (var p = Process.Start(si))
            {
                string o = p.StandardOutput.ReadToEnd(); p.WaitForExit(120000);
                if (p.ExitCode != 0) throw new Exception("whisper lỗi " + p.ExitCode);
                return Regex.Replace(o, "\\s+", " ").Trim();
            }
        }

        // ---------- đếm lỗi liền + báo ----------
        static void BaoMacDinh(string s)
        {
            string lenh = Json.Chuoi(CauHinh(), "lenh_bao");   // lệnh tuỳ chọn, nhận nội dung báo ở %1
            if (!string.IsNullOrEmpty(lenh)) { try { var si = new ProcessStartInfo("cmd.exe", "/c " + lenh + " \"" + s.Replace("\"", "'") + "\""); si.CreateNoWindow = true; si.UseShellExecute = false; Process.Start(si); } catch { } }
            if (ThongBaoFn != null) ThongBaoFn(s);
        }
        public static Action<string> ThongBaoFn;
        public static bool DemLoi(string khoa, string loi)
        {
            var tt = DocJson(FTT) ?? new Dictionary<string, object>();
            object o; var d = tt.TryGetValue(khoa, out o) ? Json.Dict(o) : new Dictionary<string, object>();
            if (loi == null) { if (Json.So(d, "lien") != 0) { d["lien"] = 0; tt[khoa] = d; GhiJson(FTT, tt); } return false; }
            double lien = Json.So(d, "lien") + 1, bayGio = (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
            d["lien"] = lien; d["loi_cuoi"] = loi.Length > 200 ? loi.Substring(0, 200) : loi;
            bool bao = false;
            if (lien >= 2 && bayGio - Json.So(d, "bao_luc") > 6 * 3600) { d["bao_luc"] = bayGio; bao = true; }
            tt[khoa] = d; GhiJson(FTT, tt);
            if (bao) BaoFn("🎤 Mic Chép Lời: " + (khoa == "nhanh"
                ? "cổng chép lời ChatGPT hỏng 2 lượt liền (" + loi + "). Đang dùng dự phòng. Nếu do đăng nhập: bấm icon › Đăng nhập ChatGPT."
                : khoa == "claude" ? "micro Claude hỏng 2 lượt liền (" + loi + "). Đang dùng dự phòng. Nếu do token: bấm icon › Token Claude."
                : "chép lời hỏng 2 lượt liền (" + loi + "). Nhật ký: " + FLuot));
            return bao;
        }

        // ---------- 1 lượt ----------
        /// Bộ máy đã chọn trước, hỏng thì bộ máy kia, hỏng nữa thì whisper tại máy.
        public static Dictionary<string, object> Chep(string wav, string app, string phim, ClaudeKetNoi kn)
        {
            Directory.CreateDirectory(ThuMuc);
            var t0 = DateTime.UtcNow; long kich = new FileInfo(wav).Length; May chon = MayChon;
            var l = new Dictionary<string, object> { { "id", Guid.NewGuid().ToString() }, { "t", Iso() }, { "app", app ?? "" }, { "kb", kich / 1024 }, { "giay", Math.Max(0, kich - 44) / 32000 }, { "may", "windows" }, { "may_chon", chon == May.Claude ? "claude" : "chatgpt" } };
            if (!string.IsNullOrEmpty(phim)) l["phim"] = phim;
            string goc = null, duong = "whisper"; var loiDs = new List<string>();
            foreach (var m in new[] { chon, Khac(chon) })
            {
                try { goc = m == May.Claude ? ChepClaude(wav, kn) : ChepNhanh(wav, true); duong = Duong(m); DemLoi(duong, null); break; }
                catch (Exception e)
                {
                    l["loi_" + Duong(m)] = e.Message; loiDs.Add(e.Message);
                    if (m == chon || CoMay(m)) DemLoi(Duong(m), e.Message);   // bộ máy dự phòng chưa đăng nhập thì không tính hỏng
                }
            }
            if (kn != null) kn.Dong();
            if (goc == null)
            {
                try { goc = ChepWhisper(wav); }
                catch (Exception e2)
                {
                    loiDs.Add(e2.Message);
                    l["ok"] = false; l["ms"] = (int)(DateTime.UtcNow - t0).TotalMilliseconds; l["loi"] = string.Join(" · ", loiDs.ToArray());
                    GhiLuot(l); DemLoi("chep", (string)l["loi"]); return l;
                }
            }
            var ds = DocSo(); var thay = new List<int>();
            string text = ApBai(goc, ds, thay);
            if (BoChamCuoi) { string b = BoCham(text); if (b != text) { l["bo_cham"] = true; text = b; } }
            if (thay.Count > 0) { foreach (var b in ds) if (thay.Contains(b.Id)) b.Dem++; GhiSo(ds, false); }
            l["ok"] = text.Length > 0; l["duong"] = duong; l["ms"] = (int)(DateTime.UtcNow - t0).TotalMilliseconds;
            l["goc"] = goc; l["text"] = text; l["thay"] = thay.Cast<object>().ToList(); l["bai_bat"] = ds.Count(b => b.Bat);
            if (text.Length == 0) l["loi"] = "Không nghe rõ";
            GhiLuot(l); DemLoi("chep", null); return l;
        }
        /// Lý do ngắn đủ chỗ trong ô cạnh con trỏ; câu đầy đủ nằm ở nhật ký.
        public static string LyDoNgan(string l, May m)
        {
            if (l.Contains("HTTP 401") || l.Contains("HTTP 403")) return m == May.Claude ? "token sai/hết hạn" : "phiên hết hạn";
            if (l.Contains("HTTP 429")) return "hết lượt";
            var r = Regex.Match(l, "HTTP \\d+"); if (r.Success) return r.Value;
            if (l.StartsWith("Chưa có token")) return "chưa có token";
            if (l.StartsWith("Chưa đăng nhập")) return "chưa đăng nhập";
            if (l.Contains("không trả chữ")) return "quá lâu";
            if (l.Contains("báo lỗi")) return "máy chủ báo lỗi";
            return l.Contains("mất kết nối") || (m == May.ChatGPT && l.Length > 0) ? "mất kết nối" : "lỗi lạ";
        }
        /// Nhãn sau 1 lượt chép được. thay = bộ máy đã chọn hỏng, bộ máy khác chép thay.
        public static string NhanLuot(Dictionary<string, object> l, out bool thay)
        {
            string duong = Json.Chuoi(l, "duong") ?? "", ten = duong == "claude" ? "Claude" : duong == "nhanh" ? "ChatGPT" : duong; May? m = MayTu(Json.Chuoi(l, "may_chon"));
            thay = m.HasValue && Duong(m.Value) != duong;
            if (thay) return Ten(m.Value) + " lỗi: " + LyDoNgan(Json.Chuoi(l, "loi_" + Duong(m.Value)) ?? "", m.Value) + " → " + ten;
            object ms; double g = l.TryGetValue("ms", out ms) ? Convert.ToDouble(ms) / 1000 : 0;
            return g.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + "s · " + ten;
        }
        public static void GhiLuot(Dictionary<string, object> l) { Directory.CreateDirectory(ThuMuc); File.AppendAllText(FLuot, Json.Ghi(l, false) + "\n", new UTF8Encoding(false)); }
        public static List<Dictionary<string, object>> LuotGanDay(int n)
        {
            if (!File.Exists(FLuot)) return new List<Dictionary<string, object>>();
            return File.ReadAllLines(FLuot, Encoding.UTF8).Where(x => x.Trim().Length > 0).Reverse().Take(n).Reverse()
                .Select(x => { try { return Json.Dict(Json.Parse(x)); } catch { return null; } }).Where(x => x != null).ToList();
        }
        public static Dictionary<string, object> TrangThai()
        {
            var ls = LuotGanDay(200); var tot = ls.Where(x => x.ContainsKey("ok") && x["ok"] is bool && (bool)x["ok"]).ToList();
            var ds = DocSo();
            var r = new Dictionary<string, object> { { "tong_luot", File.Exists(FLuot) ? File.ReadAllLines(FLuot).Count(x => x.Trim().Length > 0) : 0 }, { "bai_bat", ds.Count(b => b.Bat) }, { "bai_tong", ds.Count } };
            if (ds.Count > 0) r["hoc_cuoi"] = ds.Max(b => b.Ngay);
            if (tot.Count > 0) { r["ms_tb"] = (int)tot.Average(x => Json.So(x, "ms")); r["ti_le_nhanh"] = 100 * tot.Count(x => Json.Chuoi(x, "duong") == "nhanh") / tot.Count; }
            // So từng bộ máy bằng số thật (200 lượt gần nhất): số lượt trả chữ, thời gian TB, số lần hỏng.
            var may = new List<string>();
            foreach (var d in new[] { "claude", "nhanh", "whisper" })
            {
                var ok = tot.Where(x => Json.Chuoi(x, "duong") == d).ToList(); int hong = ls.Count(x => x.ContainsKey("loi_" + d));
                if (ok.Count > 0 || hong > 0) may.Add((d == "claude" ? "Claude" : d == "nhanh" ? "ChatGPT" : d) + ": " + ok.Count + " lượt, TB " + (ok.Count == 0 ? 0 : ok.Average(x => Json.So(x, "ms")) / 1000).ToString("0.0", CultureInfo.InvariantCulture) + "s, hỏng " + hong);
            }
            r["may"] = may; r["may_chon"] = Ten(MayChon);
            return r;
        }
    }
}
