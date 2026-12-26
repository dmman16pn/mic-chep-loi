// Mic Chép Lời cho Windows — 1 tệp duy nhất: bấm đúp MicChepLoi.exe ở bất kỳ đâu (Downloads, Zalo, USB) là tự cài vào tài khoản đang dùng rồi mở lên.
// Không cần quyền quản trị. Gỡ ở Cài đặt Windows › Ứng dụng. Dữ liệu (%APPDATA%\MicChepLoi: đăng nhập, sổ bài học) luôn giữ nguyên.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("Mic Chép Lời")]
[assembly: AssemblyProduct("Mic Chép Lời")]
[assembly: AssemblyDescription("Nói thành chữ ở bất kỳ ô nhập nào")]
[assembly: AssemblyVersion(MicChepLoi.Loi.PhienBan + ".0.0")]
[assembly: AssemblyFileVersion(MicChepLoi.Loi.PhienBan + ".0.0")]

namespace MicChepLoi
{
    static class CaiMay
    {
        public static string Dich { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MicChepLoi"); } }
        public static string Exe { get { return Path.Combine(Dich, "MicChepLoi.exe"); } }
        static string Toi { get { return Assembly.GetExecutingAssembly().Location; } }
        const string KHOA_GO = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MicChepLoi", TEN_LNK = "Mic Chep Loi.lnk";
        public static bool DangOBanCai { get { return string.Equals(Path.GetFullPath(Toi), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase); } }
        static string Lnk(Environment.SpecialFolder f) { return Path.Combine(Environment.GetFolderPath(f), TEN_LNK); }

        /// Cài (hoặc nâng cấp) rồi mở bản đã cài. null = xong, còn lại là lý do hỏng.
        public static string CaiVaMo()
        {
            try
            {
                bool moi = !File.Exists(Exe);
                if (moi || CanThay())
                {
                    Directory.CreateDirectory(Dich); byte[] than = File.ReadAllBytes(Toi); Exception loi = null;
                    for (int i = 0; i < 20; i++)
                    {
                        TatBanDangChay();
                        try { File.WriteAllBytes(Exe, than); loi = null; break; } catch (IOException e) { loi = e; } catch (UnauthorizedAccessException e) { loi = e; }
                        Thread.Sleep(300);
                    }
                    if (loi != null) return "Không thay được bản cũ: " + loi.Message;
                }
                TaoLnk(Lnk(Environment.SpecialFolder.Programs));
                if (moi) { TaoLnk(Lnk(Environment.SpecialFolder.DesktopDirectory)); TaoLnk(Lnk(Environment.SpecialFolder.Startup)); }   // nâng cấp không dựng lại thứ người dùng đã xoá
                try
                {
                    using (var k = Registry.CurrentUser.CreateSubKey(KHOA_GO))
                    {
                        k.SetValue("DisplayName", "Mic Chép Lời"); k.SetValue("DisplayVersion", FileVersionInfo.GetVersionInfo(Exe).FileVersion ?? Loi.PhienBan); k.SetValue("DisplayIcon", Exe);
                        k.SetValue("InstallLocation", Dich); k.SetValue("UninstallString", "\"" + Exe + "\" --go"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
                    }
                }
                catch { }
                Process.Start(new ProcessStartInfo(Exe) { UseShellExecute = false, WorkingDirectory = Dich });   // đang chạy rồi thì bản đó tự hiện cửa sổ
                return null;
            }
            catch (Exception e) { return e.Message; }
        }
        /// Không thay khi bản đã cài mới hơn (nhân viên bấm nhầm tệp cũ) hoặc giống hệt.
        static bool CanThay()
        {
            try
            {
                Version cu = new Version(FileVersionInfo.GetVersionInfo(Exe).FileVersion ?? "0.0"), nay = Assembly.GetExecutingAssembly().GetName().Version;
                return cu < nay || (cu == nay && !File.ReadAllBytes(Exe).SequenceEqual(File.ReadAllBytes(Toi)));
            }
            catch { return true; }
        }
        static void TatBanDangChay()
        {
            int toi = Process.GetCurrentProcess().Id;
            foreach (var p in Process.GetProcessesByName("MicChepLoi"))
                try { if (p.Id != toi && string.Equals(p.MainModule.FileName, Exe, StringComparison.OrdinalIgnoreCase)) { p.Kill(); p.WaitForExit(3000); } } catch { }
        }
        public static void TaoLnk(string f)
        {
            try
            {
                var t = Type.GetTypeFromProgID("WScript.Shell"); object sh = Activator.CreateInstance(t), lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { f });
                lnk.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { Exe }); lnk.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
            }
            catch { }
        }
        public static void Go()
        {
            TatBanDangChay();
            foreach (var f in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Startup }) try { File.Delete(Lnk(f)); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(KHOA_GO, false); } catch { }
            if (!DangOBanCai) { try { File.Delete(Exe); } catch { } return; }
            // Tệp đang chạy không tự xoá được: nhờ cmd xoá đúng tệp này sau khi app thoát.
            var si = new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del /q \"" + Exe + "\" & rmdir \"" + Dich + "\""); si.UseShellExecute = false; si.CreateNoWindow = true; si.WorkingDirectory = Path.GetTempPath(); Process.Start(si);
        }
    }
}
