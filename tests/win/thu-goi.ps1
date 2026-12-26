# Thử tệp MicChepLoi.exe như nhân viên: tải về Downloads, bấm đúp, nâng cấp, bấm nhầm bản cũ, gỡ.
#   thu-goi.ps1 -Goi <MicChepLoi.exe> -Anh <thư mục ảnh>
param([string]$Goi, [string]$Anh)
$ErrorActionPreference = 'Stop'
$cai = "$env:LOCALAPPDATA\MicChepLoi\MicChepLoi.exe"; $khoa = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\MicChepLoi'
$lnk = 'Programs', 'Desktop', 'Startup' | ForEach-Object { [Environment]::GetFolderPath($_) + '\Mic Chep Loi.lnk' }
$script:hong = 0
function Kiem($ten, [scriptblock]$f) { for ($i = 0; $i -lt 40; $i++) { if (& $f) { Write-Host "  ok  $ten"; return }; Start-Sleep -Milliseconds 300 }; Write-Host "HONG  $ten"; $script:hong++ }
function Chay { @(Get-Process MicChepLoi -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $cai }) }
function Bam($f) { Start-Process explorer.exe "`"$f`"" }   # mở qua Explorer, giống bấm đúp
New-Item -ItemType Directory $Anh -Force | Out-Null
Get-Process MicChepLoi -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Process $cai --go -Wait -ErrorAction SilentlyContinue; Kiem 'gỡ sạch bản cũ trước khi thử' { -not (Test-Path $cai) }

Add-Type @'
using System; using System.Runtime.InteropServices;
public static class CuaSo {
  [StructLayout(LayoutKind.Sequential)] public struct P { public int X, Y; } [StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, Ri, B; }
  [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(P p); [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R r); [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
  // Giữa cửa sổ và 2 góc trên đều không bị cửa sổ khác che
  public static bool LoRa(IntPtr h) { R r; if (h == IntPtr.Zero || !GetWindowRect(h, out r)) return false; foreach (var p in new[] { new P { X = (r.L + r.Ri) / 2, Y = (r.T + r.B) / 2 }, new P { X = r.L + 40, Y = r.T + 12 }, new P { X = r.L + 60, Y = r.B - 40 } }) if (GetAncestor(WindowFromPoint(p), 2) != h) return false; return true; }
}
'@
function LoCaiDat { $c = Chay; $c.Count -eq 1 -and $c[0].MainWindowTitle -like 'Mic*' -and [CuaSo]::LoRa($c[0].MainWindowHandle) }
$che = Start-Process notepad.exe -WindowStyle Maximized -PassThru; Start-Sleep 3   # cửa sổ khác đang phủ kín màn hình

$tai = "$env:USERPROFILE\Downloads\Mic Chép Lời (1).exe"; New-Item -ItemType Directory (Split-Path $tai) -Force | Out-Null
Copy-Item $Goi $tai
Bam $tai
Kiem 'bấm đúp 1 tệp ở Downloads -> tự cài và chạy từ chỗ cài' { (Test-Path $cai) -and (Chay).Count -eq 1 }
Kiem 'cửa sổ đăng nhập hiện lên trước, không bị cửa sổ đang mở che' { LoCaiDat }
Kiem 'có icon ở màn hình, Start Menu, tự mở khi bật máy, có mục gỡ' { @($lnk | Where-Object { Test-Path $_ }).Count -eq 3 -and (Test-Path $khoa) }
Kiem 'bản cài không còn dấu "tệp từ Internet"' { -not (Get-Item $cai -Stream Zone.Identifier -ErrorAction SilentlyContinue) }
Kiem 'icon trỏ đúng app' { (New-Object -ComObject WScript.Shell).CreateShortcut($lnk[1]).TargetPath -eq $cai }
Start-Sleep 2
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$r = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $b = New-Object Drawing.Bitmap $r.Width, $r.Height
[Drawing.Graphics]::FromImage($b).CopyFromScreen(0, 0, 0, 0, $r.Size); $b.Save("$Anh\9-bam-dup.png")

$pid1 = (Chay)[0].Id; Remove-Item $tai; Bam $lnk[1]; Start-Sleep 3
Kiem 'xoá tệp tải về vẫn chạy; bấm icon lần nữa không mở 2 bản' { (Chay).Count -eq 1 -and (Chay)[0].Id -eq $pid1 -and (LoCaiDat) }
$dl = "$env:APPDATA\MicChepLoi\so-bai-hoc.json"; Set-Content $dl '{"bai":[]}'; Remove-Item $lnk[2]
# Giả bản đã cài là bản khác: thêm 1 byte ở cuối tệp
Stop-Process -Id $pid1 -Force; Start-Sleep 1; $goc = (Get-FileHash $Goi).Hash; [IO.File]::WriteAllBytes($cai, ([IO.File]::ReadAllBytes($Goi) + [byte]0)); Start-Process $cai; Start-Sleep 2
Bam $Goi
Kiem 'nâng cấp khi app đang mở: thay được tệp, dữ liệu còn, không bật lại tự khởi động đã tắt' { (Get-FileHash $cai).Hash -eq $goc -and (Chay).Count -eq 1 -and (Test-Path $dl) -and -not (Test-Path $lnk[2]) }
Start-Process $cai --go -Wait
Kiem 'gỡ: hết app, icon, mục gỡ; dữ liệu còn' { -not (Test-Path $cai) -and (Chay).Count -eq 0 -and @($lnk | Where-Object { Test-Path $_ }).Count -eq 0 -and -not (Test-Path $khoa) -and (Test-Path $dl) }
Get-Process notepad -ErrorAction SilentlyContinue | Stop-Process -Force
if ($script:hong) { exit 1 }
