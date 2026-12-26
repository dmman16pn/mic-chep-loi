// Mic Chép Lời cho Windows — micro Claude (WebSocket) và phiên Codex (đăng nhập ChatGPT). Tương ứng ClaudeKetNoi + CodexPhien trong app/Loi.swift.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MicChepLoi
{
    /// Cổng chép lời của Claude Code (PCM 16 kHz). Mở sẵn lúc bắt đầu nói để khi dừng chỉ còn chờ chữ.
    public class ClaudeKetNoi
    {
        readonly ClientWebSocket ws = new ClientWebSocket();
        readonly CancellationTokenSource huy = new CancellationTokenSource();
        readonly ManualResetEvent xongEv = new ManualResetEvent(false);
        readonly SemaphoreSlim khoaGui = new SemaphoreSlim(1, 1);   // ClientWebSocket chỉ cho 1 lệnh gửi cùng lúc
        readonly object khoa = new object();
        readonly List<string> chot = new List<string>();
        readonly Task ketNoi;
        string tam = ""; bool xong, hoanTat; string loi; Timer giu;
        public string LoiMsg { get { lock (khoa) return loi; } }
        public bool HoanTat { get { lock (khoa) return hoanTat; } }   // máy chủ đã nhận đủ và báo hết lượt
        public bool ConDung { get { lock (khoa) return !xong; } }

        /// null = chưa có token.
        public static ClaudeKetNoi Mo(string token)
        {
            string tk = token ?? Loi.ClaudeToken();
            return tk == null ? null : new ClaudeKetNoi(tk);
        }
        ClaudeKetNoi(string tk)
        {
            Loi.BatTls();
            ws.Options.SetRequestHeader("Authorization", "Bearer " + tk);
            ws.Options.SetRequestHeader("x-app", "cli");   // .NET Framework cấm đặt User-Agent ở đây; cổng không đòi (đã thử 26/12/2026)
            var u = new Uri(Loi.UrlClaude + "?encoding=linear16&sample_rate=16000&channels=1&endpointing_ms=300&utterance_end_ms=1000&language=vi&use_conversation_engine=true");
            ketNoi = Task.Run(() => NoiVaNhan(u));
            giu = new Timer(_ => { if (ConDung && ws.State == WebSocketState.Open) Gui(Encoding.UTF8.GetBytes("{\"type\":\"KeepAlive\"}"), WebSocketMessageType.Text); }, null, 4000, 4000);
        }
        readonly TaskCompletionSource<bool> daMo = new TaskCompletionSource<bool>();

        async Task NoiVaNhan(Uri u)
        {
            string l = null;
            try
            {
                using (var han = CancellationTokenSource.CreateLinkedTokenSource(huy.Token))
                {
                    han.CancelAfter(15000);
                    await ws.ConnectAsync(u, han.Token).ConfigureAwait(false);
                }
                daMo.TrySetResult(true);
                var dem = new byte[16384];
                while (ConDung)
                {
                    var ms = new MemoryStream(); WebSocketReceiveResult r;
                    do
                    {
                        r = await ws.ReceiveAsync(new ArraySegment<byte>(dem), huy.Token).ConfigureAwait(false);
                        ms.Write(dem, 0, r.Count);
                    } while (!r.EndOfMessage);
                    if (r.MessageType == WebSocketMessageType.Close) break;
                    Xu(Encoding.UTF8.GetString(ms.ToArray()));
                }
            }
            catch (Exception e) { l = LyDo(e); }
            Ket(l); daMo.TrySetResult(false);
        }
        void Xu(string s)
        {
            Dictionary<string, object> o; try { o = Json.Dict(Json.Parse(s)); } catch { return; }
            switch (Json.Chuoi(o, "type"))
            {
                case "TranscriptText": lock (khoa) tam = Json.Chuoi(o, "data") ?? tam; break;               // chữ tạm của câu đang nói (cộng dồn)
                case "TranscriptEndpoint": lock (khoa) if (tam.Length > 0) { chot.Add(tam); tam = ""; } break;   // hết 1 câu
                case "TranscriptStreamEnd": lock (khoa) hoanTat = true; Ket(null); break;
                case "TranscriptError":
                case "Error":
                    string m = Json.Chuoi(o, "description") ?? Json.Chuoi(o, "message") ?? s;
                    Ket("Micro Claude báo lỗi: " + (m.Length > 150 ? m.Substring(0, 150) : m)); break;
            }
        }
        static string LyDo(Exception e)
        {
            for (var x = e; x != null; x = x.InnerException)
            {
                var w = x as WebException; var r = w == null ? null : w.Response as HttpWebResponse;
                if (r != null && (int)r.StatusCode >= 300) return "Cổng chép lời Claude trả HTTP " + (int)r.StatusCode;
            }
            if (e is OperationCanceledException) return "Micro Claude mất kết nối: quá 15 giây không nối được";
            while (e.InnerException != null) e = e.InnerException;
            return "Micro Claude mất kết nối: " + e.Message;
        }
        void Ket(string l)
        {
            lock (khoa) { if (xong) return; if (l != null && loi == null) loi = l; xong = true; }
            if (giu != null) giu.Dispose();
            xongEv.Set();
        }
        async void Gui(byte[] b, WebSocketMessageType kieu) { try { await GuiCho(b, 0, b.Length, kieu).ConfigureAwait(false); } catch { } }
        async Task GuiCho(byte[] b, int tu, int dai, WebSocketMessageType kieu)
        {
            await khoaGui.WaitAsync().ConfigureAwait(false);
            try { await ws.SendAsync(new ArraySegment<byte>(b, tu, dai), kieu, true, huy.Token).ConfigureAwait(false); } finally { khoaGui.Release(); }
        }
        async Task GuiHet(byte[] am)
        {
            if (!await daMo.Task.ConfigureAwait(false)) return;
            try
            {
                for (int i = 0; i < am.Length; i += 6400) await GuiCho(am, i, Math.Min(6400, am.Length - i), WebSocketMessageType.Binary).ConfigureAwait(false);
                var het = Encoding.UTF8.GetBytes("{\"type\":\"CloseStream\"}");
                await GuiCho(het, 0, het.Length, WebSocketMessageType.Text).ConfigureAwait(false);
            }
            catch (Exception e) { Ket(LyDo(e)); }
        }
        /// Gửi cả đoạn âm thanh rồi chờ chữ (tối đa hanGiay). Ném lỗi khi không có chữ nào vì hỏng.
        public string Chep(byte[] am, double hanGiay)
        {
            var g = Task.Run(() => GuiHet(am));
            if (!xongEv.WaitOne((int)(hanGiay * 1000))) Ket("Micro Claude không trả chữ sau " + (int)hanGiay + "s");
            string text, l;
            lock (khoa) { text = string.Join(" ", chot.Concat(new[] { tam }).Where(x => x.Length > 0).ToArray()).Trim(); l = loi; }
            Dong();
            if (text.Length == 0 && l != null) throw new Exception(l);
            return text;
        }
        public void Dong() { Ket(null); try { huy.Cancel(); } catch { } try { ws.Abort(); } catch { } }
    }

    /// Nói chuyện với `codex app-server` (client chính thức của OpenAI): đăng nhập và làm mới phiên.
    public class CodexPhien
    {
        readonly Process p; readonly Dictionary<int, Action<Dictionary<string, object>>> cho = new Dictionary<int, Action<Dictionary<string, object>>>();
        int dem = 10; volatile bool daDong; volatile string loiCuoi = "";
        public Action<Dictionary<string, object>> Nhan;   // tin không phải trả lời
        public Action<string> Tat;                        // Codex tự thoát giữa chừng (kèm dòng lỗi cuối)

        public CodexPhien(string bin)
        {
            // Ép lưu phiên ra tệp auth.json: Codex có thể được cấu hình cất phiên vào kho khoá của Windows, app không đọc được ở đó.
            var si = Loi.LenhCodex(bin, "-c cli_auth_credentials_store=file app-server --listen stdio://", true);
            si.RedirectStandardInput = si.RedirectStandardOutput = si.RedirectStandardError = true;
            si.StandardOutputEncoding = si.StandardErrorEncoding = Encoding.UTF8;
            p = Process.Start(si);
            p.ErrorDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) loiCuoi = e.Data.Trim(); };
            p.BeginErrorReadLine();
            Ghi("");   // .NET có thể tự chèn BOM vào đầu ống: cho nó nằm riêng 1 dòng để không làm hỏng lệnh đầu tiên
        }
        void Ghi(string s)
        {
            try { lock (cho) { var b = new UTF8Encoding(false).GetBytes(s + "\n"); var o = p.StandardInput.BaseStream; o.Write(b, 0, b.Length); o.Flush(); } } catch { }
        }
        void Doc()
        {
            try
            {
                string dong;
                while ((dong = p.StandardOutput.ReadLine()) != null)
                {
                    Dictionary<string, object> e; try { e = Json.Dict(Json.Parse(dong)); } catch { continue; }
                    Action<Dictionary<string, object>> f = null; int id = (int)Json.So(e, "id");
                    if (!e.ContainsKey("method")) lock (cho) { if (cho.TryGetValue(id, out f)) cho.Remove(id); }
                    try { if (f != null) f(e); else if (Nhan != null) Nhan(e); } catch { }
                }
            }
            catch { }
            if (!daDong && Tat != null) { Thread.Sleep(200); Tat(loiCuoi); }
        }
        public void Goi(string m, Dictionary<string, object> pa, Action<Dictionary<string, object>> f)
        {
            int id; lock (cho) { id = ++dem; if (f != null) cho[id] = f; }
            Ghi(Json.Ghi(new Dictionary<string, object> { { "id", id }, { "method", m }, { "params", pa } }, false));
        }
        public void KhoiDong(Action f)
        {
            var t = new Thread(Doc); t.IsBackground = true; t.Start();
            Goi("initialize", new Dictionary<string, object> { { "clientInfo", new Dictionary<string, object> { { "name", "mic_chep_loi" }, { "version", Loi.PhienBan } } },
                { "capabilities", new Dictionary<string, object> { { "experimentalApi", true } } } }, e => { Ghi("{\"method\":\"initialized\"}"); f(); });
        }
        public void Dong()
        {
            if (daDong) return; daDong = true;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { p.StandardInput.Close(); } catch { }   // Codex tự thoát khi ống vào đóng
                try
                {
                    if (p.WaitForExit(2000)) return;
                    var si = new ProcessStartInfo("taskkill.exe", "/PID " + p.Id + " /T /F"); si.UseShellExecute = false; si.CreateNoWindow = true; Process.Start(si);   // codex.cmd có tiến trình con
                }
                catch { }
            });
        }
    }
}
