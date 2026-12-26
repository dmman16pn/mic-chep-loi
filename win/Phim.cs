// Phím để nói (Windows): mô tả phím, luật nhận/cảnh báo/từ chối, bộ nhận phím lúc đang dùng và lúc đang chọn, số đo bật nhầm.
// Thuần logic, không mở cửa sổ -> test riêng được (tests/win/Test.cs). Tương ứng app/Phim.swift.
//   Phím bổ trợ bấm riêng (Shift, Ctrl…): 2 lần để nói, 1 lần để dừng. Không nuốt, vì Shift + A, Ctrl + C phải chạy như thường.
//   Phím khác và tổ hợp (F8, Ctrl + Alt + M): 1 lần để nói, 1 lần để dừng. Nuốt phím, để app đang mở không làm gì với phím đó.
using System;
using System.Collections.Generic;
using System.Linq;

namespace MicChepLoi
{
    [Flags] public enum Bo { Khong = 0, Ctrl = 1, Alt = 2, Shift = 4, Win = 8 }
    public enum MucPhim { Duoc, CanhBao, TuChoi }

    public class Phim
    {
        public class BoTro { public int Ma, Trai, Phai; public Bo Co; public string Ten; }
        public static readonly BoTro[] BO_TRO = {
            new BoTro { Ma = 0x11, Trai = 0xA2, Phai = 0xA3, Co = Bo.Ctrl, Ten = "Ctrl" }, new BoTro { Ma = 0x12, Trai = 0xA4, Phai = 0xA5, Co = Bo.Alt, Ten = "Alt" },
            new BoTro { Ma = 0x10, Trai = 0xA0, Phai = 0xA1, Co = Bo.Shift, Ten = "Shift" }, new BoTro { Ma = 0x5B, Trai = 0x5B, Phai = 0x5C, Co = Bo.Win, Ten = "Windows" } };
        public const int ESC = 0x1B, CAPS = 0x14, SPACE = 0x20;
        static readonly Dictionary<int, string> TEN = new Dictionary<int, string> {
            { 0x08, "Xoá lùi" }, { 0x09, "Tab" }, { 0x0D, "Enter" }, { 0x13, "Pause" }, { 0x14, "Caps Lock" }, { 0x1B, "Esc" }, { 0x20, "Space" }, { 0x21, "Page Up" }, { 0x22, "Page Down" }, { 0x23, "End" }, { 0x24, "Home" },
            { 0x25, "←" }, { 0x26, "↑" }, { 0x27, "→" }, { 0x28, "↓" }, { 0x2C, "Print Screen" }, { 0x2D, "Insert" }, { 0x2E, "Delete" }, { 0x5D, "Menu" }, { 0x6A, "Số *" }, { 0x6B, "Số +" }, { 0x6D, "Số -" }, { 0x6E, "Số ." }, { 0x6F, "Số /" },
            { 0x90, "Num Lock" }, { 0x91, "Scroll Lock" }, { 0xAD, "Tắt tiếng" }, { 0xAE, "Giảm âm lượng" }, { 0xAF, "Tăng âm lượng" }, { 0xB0, "Bài kế" }, { 0xB1, "Bài trước" }, { 0xB2, "Dừng nhạc" }, { 0xB3, "Phát nhạc" },
            { 0xBA, ";" }, { 0xBB, "=" }, { 0xBC, "," }, { 0xBD, "-" }, { 0xBE, "." }, { 0xBF, "/" }, { 0xC0, "`" }, { 0xDB, "[" }, { 0xDC, "\\" }, { 0xDD, "]" }, { 0xDE, "'" } };

        public readonly int Ma; public readonly Bo Kem;
        public Phim(int ma, Bo kem) { var d = Tim(ma); Ma = d == null ? ma : d.Ma; Kem = d == null ? kem : Bo.Khong; }
        public Phim(int ma) : this(ma, Bo.Khong) { }
        /// Phím bổ trợ ứng với mã (trái, phải hay mã chung), null nếu là phím thường.
        public static BoTro Tim(int ma) { return BO_TRO.FirstOrDefault(b => b.Ma == ma || b.Trai == ma || b.Phai == ma); }
        public BoTro Don { get { return Tim(Ma); } }
        public static Phim MacDinh { get { return new Phim(0x10); } }
        public static Phim Phu { get { return new Phim(SPACE, Bo.Ctrl | Bo.Alt); } }   // Ctrl+Alt+Space: phím phụ cố định, giống ⌃⌥Space trên Mac
        public static Phim[] GoiY { get { return new[] { MacDinh, new Phim(0x11), new Phim(0x77), new Phim(0x78) }; } }
        public override bool Equals(object o) { var p = o as Phim; return p != null && p.Ma == Ma && p.Kem == Kem; }
        public override int GetHashCode() { return Ma * 16 + (int)Kem; }

        string TenPhim
        {
            get
            {
                string t; if (TEN.TryGetValue(Ma, out t)) return t;
                if (Ma >= 0x70 && Ma <= 0x87) return "F" + (Ma - 0x6F);
                if (Ma >= 0x60 && Ma <= 0x69) return "Số " + (Ma - 0x60);
                return (Ma >= 0x30 && Ma <= 0x39) || (Ma >= 0x41 && Ma <= 0x5A) ? ((char)Ma).ToString() : "Phím số " + Ma;
            }
        }
        public string Ten { get { return Don != null ? Don.Ten : string.Join(" + ", BO_TRO.Where(b => (Kem & b.Co) != 0).Select(b => b.Ten).Concat(new[] { TenPhim }).ToArray()); } }
        public string CachBam { get { return Don == null ? "bấm 1 lần để nói, bấm lần nữa để dừng" : "bấm 2 lần để nói, 1 lần để dừng"; } }
        public string CachNoi { get { return "bấm " + Ten + (Don == null ? "" : " 2 lần"); } }

        /// Phím nào cũng cho chọn; có hệ quả thì cảnh báo để tự quyết. Chỉ từ chối phím chắc chắn không chạy được.
        public MucPhim Xet(out string cau)
        {
            cau = null;
            if (Ma == CAPS) { cau = "Caps Lock không dùng được. Hãy chọn phím khác."; return MucPhim.TuChoi; }
            if (Ma == ESC) { cau = "Esc dùng để huỷ lượt nói. Hãy chọn phím khác."; return MucPhim.TuChoi; }
            if (Equals(Phu)) { cau = "App đã dùng sẵn phím này. Hãy chọn phím khác."; return MucPhim.TuChoi; }
            if (Ma <= 0 || Ma >= 0xE5 || (Ma == 0x4C && Kem == Bo.Win) || (Ma == 0x2E && Kem == (Bo.Ctrl | Bo.Alt))) { cau = "Windows giữ riêng phím này. Hãy chọn phím khác."; return MucPhim.TuChoi; }
            if (Don != null)
            {
                if (Don.Co == Bo.Win) cau = "Dùng được, nhưng Windows vẫn mở Start khi bấm."; else if (Don.Co == Bo.Alt) cau = "Dùng được, nhưng app đang mở có thể nhảy lên thanh menu.";
                return cau == null ? MucPhim.Duoc : MucPhim.CanhBao;
            }
            if (Ma >= 0xA6 && Ma <= 0xB7) cau = "Dùng được, nhưng phím này thôi việc cũ.";
            else if ((Kem & Bo.Win) != 0) cau = "Dùng được, nhưng Windows sẽ mất phím tắt này.";
            else if ((Ma >= 0x70 && Ma <= 0x87) || Ma == 0x13 || Ma == 0x2C || Ma == 0x2D || Ma == 0x5D || Ma == 0x91) return MucPhim.Duoc;   // phím không gõ ra chữ
            else if ((Kem & ~Bo.Shift) == 0) cau = "Dùng được, nhưng sẽ không gõ được phím này.";
            else if (Kem == Bo.Ctrl || Kem == Bo.Alt) cau = "Dùng được, nhưng các app mất phím tắt này.";
            return cau == null ? MucPhim.Duoc : MucPhim.CanhBao;
        }

        // ---------- lưu ở cau-hinh.json "phim" ----------
        public static Phim DaChon()
        {
            object o; if (!Loi.CauHinh().TryGetValue("phim", out o)) return MacDinh;
            var d = Json.Dict(o); object k; var kem = Bo.Khong;
            if (d.TryGetValue("bo_tro", out k) && k is List<object>) foreach (var b in BO_TRO) if (((List<object>)k).Contains(b.Ten.ToLowerInvariant())) kem |= b.Co;
            var p = new Phim((int)Json.So(d, "ma"), kem); string cau;
            return p.Xet(out cau) == MucPhim.TuChoi ? MacDinh : p;   // tệp hỏng -> Shift
        }
        public void Luu()
        {
            Loi.DatCauHinh("phim", new Dictionary<string, object> { { "ten", Ten }, { "ma", Ma }, { "bo_tro", BO_TRO.Where(b => (Kem & b.Co) != 0).Select(b => (object)b.Ten.ToLowerInvariant()).ToList() } });
        }

        // ---------- đo phím: bao nhiêu lần bấm là bật nhầm ----------
        static string FPhim { get { return System.IO.Path.Combine(Loi.ThuMuc, "phim.json"); } }
        string Khoa { get { return Ten.ToLowerInvariant().Replace(" + ", "+"); } }
        /// Trả true khi nên nhắc đổi phím: ≥6 trong 20 lần gần nhất là bật nhầm, mỗi phím nhắc tối đa 1 lần / 7 ngày.
        public bool Dem(bool nham, DateTime utc)
        {
            var so = Loi.DocJson(FPhim) ?? new Dictionary<string, object>(); object o; var d = so.TryGetValue(Khoa, out o) ? Json.Dict(o) : new Dictionary<string, object>();
            var gan = d.TryGetValue("gan_day", out o) && o is List<object> ? (List<object>)o : new List<object>(); gan.Add(nham ? 1.0 : 0.0); while (gan.Count > 20) gan.RemoveAt(0);
            double giay = (utc - new DateTime(1970, 1, 1)).TotalSeconds;
            d["ten"] = Ten; d["luot"] = Json.So(d, "luot") + 1; d["nham"] = Json.So(d, "nham") + (nham ? 1 : 0); d["gan_day"] = gan; d["t"] = Loi.Iso();
            bool nhac = nham && gan.Sum(x => x is double ? (double)x : 0) >= 6 && giay - Json.So(d, "nhac_luc") > 7 * 86400 && Loi.NhacPhim;
            if (nhac) d["nhac_luc"] = giay;
            so[Khoa] = d; Loi.GhiJson(FPhim, so); return nhac;
        }
        public string SoDem { get { var so = Loi.DocJson(FPhim); object o = null; if (so != null) so.TryGetValue(Khoa, out o); var d = Json.Dict(o); return "đã bấm " + Json.So(d, "luot") + " lần, bật nhầm " + Json.So(d, "nham"); } }
    }

    public enum Viec { Khong, Cham1, Cham2, Bam, Huy }   // chạm phím bổ trợ lần 1 / lần 2 · bấm phím thường hoặc tổ hợp · Esc

    /// Nhận phím khi app đang chạy: sự kiện phím -> việc cần làm + có nuốt phím hay không.
    public class BoPhim
    {
        public Phim P = Phim.MacDinh; public bool Bat = true;
        readonly BoShift bo = new BoShift(); readonly HashSet<int> dangNuot = new HashSet<int>(); readonly Dictionary<int, double> dangXuong = new Dictionary<int, double>();

        /// kem = phím bổ trợ đang giữ (không tính chính phím này); chuot = vừa có bấm chuột xen giữa (Shift + bấm chuột không phải chạm phím).
        public Viec Nhan(int ma, bool xuong, Bo kem, double t, bool chuot, bool dangGhi, out bool nuot)
        {
            nuot = false; var d = Phim.Tim(ma);
            if (chuot) bo.PhimKhac();
            if (d != null)
            {
                if (!Bat || P.Don == null || P.Don != d) { if (xuong) bo.PhimKhac(); return Viec.Khong; }
                if (xuong && bo.DangGiu) return Viec.Khong;   // giữ phím: Windows gửi lặp
                var k = bo.Shift(xuong, t, (kem & ~d.Co) != 0);
                return k == KqShift.Cham2 ? Viec.Cham2 : k == KqShift.Cham1 ? Viec.Cham1 : Viec.Khong;
            }
            if (!xuong) { dangXuong.Remove(ma); nuot = dangNuot.Remove(ma); return Viec.Khong; }
            bo.PhimKhac();
            double cu; bool lap = dangXuong.TryGetValue(ma, out cu) && t - cu < 1.2; dangXuong[ma] = t;   // quá 1,2s không lặp = đã nhả mà không nhận được (màn hình khoá, UAC)
            if (lap) { nuot = dangNuot.Contains(ma); return Viec.Khong; }
            dangNuot.Remove(ma);
            var p = new Phim(ma, kem);
            var v = dangGhi && ma == Phim.ESC ? Viec.Huy : p.Equals(Phim.Phu) || (Bat && P.Don == null && p.Equals(P)) ? Viec.Bam : Viec.Khong;
            if (v != Viec.Khong) { dangNuot.Add(ma); nuot = true; }
            return v;
        }
    }

    /// Nghe người dùng bấm phím muốn chọn (cửa sổ "Phím để nói"). Trả null khi chưa đủ.
    public class BoChonPhim
    {
        Bo giu; bool coPhim; readonly HashSet<int> dang = new HashSet<int>();
        public Phim Nhan(int ma, bool xuong, Bo kem)
        {
            var d = Phim.Tim(ma);
            if (d == null) { if (!xuong) return null; coPhim = true; return new Phim(ma, kem); }
            if (xuong) { if (dang.Count == 0) { giu = Bo.Khong; coPhim = false; } dang.Add(ma); giu |= d.Co; return null; }
            dang.Remove(ma); if (dang.Count > 0) return null;   // phím bổ trợ bấm riêng chỉ tính khi đã nhả hết
            return !coPhim && giu == d.Co ? new Phim(d.Ma) : null;
        }
    }
}
