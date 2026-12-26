// Mic Chép Lời cho Windows — ghi âm PCM 16 kHz mono 16-bit bằng waveIn (có sẵn trong Windows; Windows tự đổi tần số của micro).
// Thay MCI: MCI có thể âm thầm ghi 8-bit 11 kHz khi micro không nhận định dạng, và không cho biết mức âm hay lý do hỏng.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace MicChepLoi
{
    public class GhiAm
    {
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct DINHDANG { public ushort kieu, kenh; public uint tanSo, byteGiay; public ushort khung, bit, them; }
        [StructLayout(LayoutKind.Sequential)] struct WAVEHDR { public IntPtr duLieu; public uint dai, daGhi; public IntPtr user; public uint co, lap; public IntPtr ke, danh; }
        [DllImport("winmm.dll")] static extern uint waveInGetNumDevs();
        [DllImport("winmm.dll")] static extern int waveInOpen(out IntPtr h, uint id, ref DINHDANG f, IntPtr cb, IntPtr inst, uint co);
        [DllImport("winmm.dll")] static extern int waveInPrepareHeader(IntPtr h, IntPtr hdr, int n);
        [DllImport("winmm.dll")] static extern int waveInUnprepareHeader(IntPtr h, IntPtr hdr, int n);
        [DllImport("winmm.dll")] static extern int waveInAddBuffer(IntPtr h, IntPtr hdr, int n);
        [DllImport("winmm.dll")] static extern int waveInStart(IntPtr h);
        [DllImport("winmm.dll")] static extern int waveInReset(IntPtr h);
        [DllImport("winmm.dll")] static extern int waveInClose(IntPtr h);
        const uint WAVE_MAPPER = 0xFFFFFFFF, CALLBACK_EVENT = 0x50000, WHDR_DONE = 1;
        const int SO_DEM = 10, CO_DEM = 3200;   // 10 khối x 0,1 giây

        IntPtr h; readonly IntPtr[] hdr = new IntPtr[SO_DEM], mem = new IntPtr[SO_DEM]; static readonly int CO = Marshal.SizeOf(typeof(WAVEHDR));
        readonly AutoResetEvent ev = new AutoResetEvent(false); readonly MemoryStream am = new MemoryStream();
        Thread luong; volatile bool dung; volatile float muc; int ke, dinh;
        public float Muc { get { return muc; } }       // 0..1, để vẽ nhịp theo giọng
        public bool ImLang { get { return dinh == 0; } }   // toàn số 0 = Windows đang chặn micro hoặc micro bị tắt tiếng

        GhiAm() { }
        /// Trả null khi mở không được, lý do nằm ở loi.
        public static GhiAm Mo(out string loi)
        {
            loi = null;
            if (waveInGetNumDevs() == 0) { loi = "Máy không có micro nào"; return null; }
            var g = new GhiAm();
            var f = new DINHDANG { kieu = 1, kenh = 1, tanSo = 16000, byteGiay = 32000, khung = 2, bit = 16, them = 0 };
            int m = waveInOpen(out g.h, WAVE_MAPPER, ref f, g.ev.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, CALLBACK_EVENT);
            if (m != 0) { loi = m == 2 || m == 6 ? "Máy không có micro nào" : m == 4 ? "Micro đang bị app khác chiếm" : "Windows không cho mở micro (mã " + m + ")"; return null; }
            for (int i = 0; i < SO_DEM; i++)
            {
                g.mem[i] = Marshal.AllocHGlobal(CO_DEM); g.hdr[i] = Marshal.AllocHGlobal(CO);
                Marshal.StructureToPtr(new WAVEHDR { duLieu = g.mem[i], dai = CO_DEM }, g.hdr[i], false);
                waveInPrepareHeader(g.h, g.hdr[i], CO); waveInAddBuffer(g.h, g.hdr[i], CO);
            }
            m = waveInStart(g.h);
            if (m != 0) { loi = "Không ghi được micro (mã " + m + ")"; g.Don(); return null; }
            g.luong = new Thread(g.Chay) { IsBackground = true, Priority = ThreadPriority.AboveNormal }; g.luong.Start();
            return g;
        }
        void Chay()
        {
            while (!dung) { ev.WaitOne(200); Gom(true); }
            waveInReset(h);   // trả hết khối đang dở
            Gom(false);
            Don();
        }
        void Gom(bool napLai)
        {
            for (int n = 0; n < SO_DEM; n++)
            {
                var w = (WAVEHDR)Marshal.PtrToStructure(hdr[ke], typeof(WAVEHDR));
                if ((w.co & WHDR_DONE) == 0) return;
                var b = new byte[w.daGhi]; Marshal.Copy(w.duLieu, b, 0, b.Length); am.Write(b, 0, b.Length);
                double tong = 0; int so = b.Length / 2;
                for (int i = 0; i + 1 < b.Length; i += 2) { int v = (short)(b[i] | b[i + 1] << 8); tong += (double)v * v; if (v != 0) dinh = Math.Max(dinh, Math.Abs(v)); }
                if (so > 0) { double db = 20 * Math.Log10(Math.Sqrt(tong / so) / 32768 + 1e-9); muc = (float)Math.Max(0, Math.Min(1, (db + 50) / 50)); }
                if (napLai) { waveInUnprepareHeader(h, hdr[ke], CO); Marshal.StructureToPtr(new WAVEHDR { duLieu = mem[ke], dai = CO_DEM }, hdr[ke], false); waveInPrepareHeader(h, hdr[ke], CO); waveInAddBuffer(h, hdr[ke], CO); }
                ke = (ke + 1) % SO_DEM;
            }
        }
        void Don()
        {
            waveInReset(h);
            for (int i = 0; i < SO_DEM; i++) { if (hdr[i] == IntPtr.Zero) continue; waveInUnprepareHeader(h, hdr[i], CO); Marshal.FreeHGlobal(hdr[i]); Marshal.FreeHGlobal(mem[i]); hdr[i] = IntPtr.Zero; }
            waveInClose(h);
        }
        /// Dừng và trả toàn bộ âm thanh đã ghi (PCM).
        public byte[] Dung() { dung = true; ev.Set(); if (!luong.Join(3000)) return new byte[0]; return am.ToArray(); }

        public static byte[] Wav(byte[] pcm)
        {
            var ms = new MemoryStream(); var w = new BinaryWriter(ms, Encoding.ASCII);
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + pcm.Length); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
            w.Write((short)1); w.Write((short)1); w.Write(16000); w.Write(32000); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(pcm.Length); w.Write(pcm); w.Flush(); return ms.ToArray();
        }
    }
}
