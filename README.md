# 🎤 Mic Chép Lời

Nói thành chữ ở **bất kỳ ô nhập nào** trên **macOS và Windows** (Zalo, Chrome, Word, Messenger, ô chat AI…).
Bấm **Shift 2 lần** → ô micro hiện ngay cạnh con trỏ → nói → bấm **Shift 1 lần** → khoảng 1 giây sau chữ tự điền vào đúng chỗ con trỏ.
(Shift không gõ ra ký tự nào nên không làm bẩn ô chat.)

Chép lời bằng **micro Claude** (cùng cổng nút micro `/voice` của Claude Code dùng) hoặc **micro ChatGPT** (cùng cổng nút micro của ChatGPT/Codex) — **bấm icon micro để chọn**. Bộ máy đã chọn hỏng thì app tự dùng bộ máy kia, rồi whisper tại máy, nên không mất lượt nói.

| | Micro Claude | Micro ChatGPT |
|---|---|---|
| Cách gửi | Mở kết nối ngay lúc bắt đầu nói, dừng là gửi | Nói xong mới gửi cả đoạn |
| Chữ ra sau khi dừng (đo 22/12/2026) | ~0,55 giây | ~0,9 giây |
| Sai từ (16 câu tiếng Việt, `tests/thu-that.sh`) | 2,0% | 5,4% |
| Cần | Token OAuth Claude (gói Pro/Max) | Đăng nhập ChatGPT qua Codex |

## Cài trên macOS (1 lần)

Cần: macOS 13 trở lên · ít nhất 1 trong 2:
- **Claude**: tài khoản Claude Pro/Max + [Claude Code](https://claude.com/claude-code) để tạo token (`claude setup-token`), hoặc
- **ChatGPT**: **app ChatGPT cho Mac** (bản mới, có Codex) *hoặc* Codex CLI (`npm i -g @openai/codex`) + tài khoản ChatGPT.

```bash
git clone <địa-chỉ-repo> mic-chep-loi
cd mic-chep-loi
bash cai-dat.sh
```

Script tự build app, cài vào `~/Applications/Mic Chep Loi.app` và bật **luôn chạy**: một LaunchAgent (`~/Library/LaunchAgents/com.shinsu.mic-chep-loi.plist`, KeepAlive) mở app khi đăng nhập và tự mở lại sau vài giây nếu app bị tắt/văng. Muốn tắt hẳn: `launchctl bootout gui/$(id -u)/com.shinsu.mic-chep-loi`. Nếu máy chưa có công cụ build của Apple, nó mở hộp cài **Command Line Tools** — cài xong chạy lại `bash cai-dat.sh`.

Lần mở đầu tiên app hiện cửa sổ 3 bước:

1. **Tài khoản AI** — dùng Claude: chạy `claude setup-token` trong Terminal, rồi bấm icon › *Thêm token Claude…* và dán token. Dùng ChatGPT: bấm *Đăng nhập ChatGPT*, trình duyệt mở trang đăng nhập OpenAI, đăng nhập xong là liên kết xong.
2. **Cho phép Micro.**
3. **Cho phép Trợ năng** (Cài đặt hệ thống › Quyền riêng tư & Bảo mật › Trợ năng › bật *Mic Chép Lời*) — để app nghe phím Shift và tự dán chữ.
   Nếu đã có *Mic Chép Lời* trong danh sách mà Shift vẫn không chạy: chọn nó, bấm **−** để xoá, rồi bật lại từ cửa sổ cài đặt của app.

## Cài trên Windows 10/11 (1 lần)

Cần: tài khoản ChatGPT · **Codex CLI** (cài [Node.js](https://nodejs.org) rồi mở Command Prompt gõ `npm i -g @openai/codex`). Không cần Visual Studio — app được biên dịch bằng `csc.exe` có sẵn trong Windows.

1. Tải repo về (nút **Code › Download ZIP** rồi giải nén, hoặc `git clone`).
2. Mở thư mục `win`, bấm đúp **`cai-dat.bat`**. App được cài vào `%LOCALAPPDATA%\MicChepLoi`, có lối tắt trong Start Menu, và tự mở lên.
3. Lần đầu: bấm **Đăng nhập** → cửa sổ Codex mở trình duyệt trang đăng nhập OpenAI → đăng nhập xong là dùng được.
4. Nếu Windows chặn micro: Cài đặt › Quyền riêng tư › Micro › bật *Cho phép ứng dụng máy tính truy cập micro*.

Icon micro xanh nằm góc phải màn hình và ở khay hệ thống (cạnh đồng hồ). Chuột phải để mở menu.

## Cách dùng

| Việc | Cách |
|---|---|
| Bắt đầu nói | Bấm **Shift 2 lần** nhanh (trong 0,4 giây) · (Mac: thêm `⌃⌥Space`, hoặc menu › *Bắt đầu nói*) |
| Dừng & điền chữ | Bấm **Shift 1 lần** · hoặc bấm icon |
| Chọn micro Claude / ChatGPT | **Bấm icon micro** (Mac) › *Bộ máy chép lời* · biểu tượng 🎤 trên thanh menu cũng mở menu này |
| Huỷ | `Esc` |
| Tạm tắt | Menu › *Tạm tắt 1 giờ* (mở app lại để bật ngay) |
| Menu (Windows) | Chuột phải icon micro · icon ở khay hệ thống |

- Icon micro nổi kéo đi đâu cũng được; tắt được ở menu *Hiện icon nổi*.
- Chữ được dán bằng ⌘V rồi trả lại clipboard cũ của bạn.
- Nhãn dưới icon sau mỗi lượt cho biết bộ máy nào đã chép (vd `0,6s · Claude`).
- Mặc định **bỏ dấu chấm ở cuối** chữ dán vào (giữ `?`, `!` và dấu chấm giữa các câu). Tắt/bật ở menu › *Bỏ dấu chấm cuối câu* (`cau-hinh.json` `bo_cham_cuoi`).

Gõ chữ hoa bằng Shift (Shift + chữ), giữ Shift lâu, hay tổ hợp ⌘/Ctrl + Shift đều **không** bật micro.

## Tự học từ của bạn (vòng phản hồi)

- Mỗi lượt được ghi vào nhật ký: thời gian, app đích, chữ gốc, chữ đã sửa, mất bao lâu.
- Máy nghe sai tên riêng? Menu › **Dạy từ** › gõ `chữ sai → chữ đúng` (vd `Kiều My → Tiểu Mỹ`). Từ lượt sau máy tự sửa. Bài trùng được gộp, tối đa 300 bài đang bật, luôn giữ bản sao `.bak` trước khi ghi.
- Menu › **Sổ bài học** để xem / tắt / bật / xoá; **Trạng thái vòng học** để so từng bộ máy bằng số thật (số lượt, thời gian trung bình, số lần hỏng), lần học cuối.
- Micro Claude hoặc ChatGPT hỏng 2 lượt liền → hiện thông báo macOS (≤1 lần / 6 giờ), nói rõ micro nào và cách sửa.

Dữ liệu nằm ở `~/Library/Application Support/MicChepLoi/` (Mac) hoặc `%APPDATA%\MicChepLoi\` (Windows):
`luot.jsonl` (nhật ký: `may_chon`, `duong` = claude / nhanh (ChatGPT) / whisper, `loi_claude`, `loi_nhanh`) · `so-bai-hoc.json` (sổ) · `chan-doan-app.json` (app đã có quyền gì, đã nghe được phím chưa) · `claude-token` (token Claude, quyền 600) · `cau-hinh.json` (`bo_may`: claude|chatgpt; tuỳ chọn `claude_env_file`: tệp .env có dòng `CLAUDE_CODE_OAUTH_TOKEN=`; `lenh_bao`: lệnh shell nhận nội dung báo ở $1 để gửi cảnh báo đi nơi khác).

## Cách hoạt động & lưu ý

- **Micro Claude**: ghi âm WAV 16 kHz; kết nối WebSocket tới cổng chép lời của Claude Code (`wss://api.anthropic.com/api/ws/speech_to_text/voice_stream`, ngôn ngữ `vi`) được mở ngay lúc bắt đầu nói và giữ bằng KeepAlive; dừng nói thì gửi âm thanh + `CloseStream`, nhận chữ (ghép các câu). Token Claude lấy theo thứ tự: biến `CLAUDE_CODE_OAUTH_TOKEN` › tệp `claude-token` › `claude_env_file`.
- **Micro ChatGPT**: ghi âm WAV 16 kHz → gửi lên cổng chép lời của ChatGPT bằng phiên đăng nhập Codex trên máy (`~/.codex/auth.json`, Windows: `%USERPROFILE%\.codex\auth.json`). Phiên hết hạn thì app nhờ Codex làm mới tự động.
- Đăng nhập/làm mới phiên đều đi qua **Codex — client chính thức của OpenAI**; app không thấy mật khẩu của bạn.
- Cả 2 cổng chép lời đều là cổng nội bộ (nút micro của Claude Code / ChatGPT), **không phải API công khai** — Anthropic/OpenAI có thể đổi bất cứ lúc nào. Khi một cổng hỏng app dùng cổng kia, rồi **whisper chạy tại máy** nếu có (`brew install whisper-cpp` + model `~/.cache/whisper/ggml-large-v3-turbo-q5_0.bin`).
- Âm thanh được gửi lên Claude / ChatGPT giống như khi bạn bấm micro trong Claude Code / ChatGPT.

## Dòng lệnh (macOS)

```bash
B="$HOME/Applications/Mic Chep Loi.app/Contents/MacOS/MicChepLoi"
"$B" --trang-thai            # đăng nhập, tốc độ, số bài
"$B" --chep file.wav         # chép 1 file bằng bộ máy đang chọn
"$B" --chep file.wav claude  # chép bằng bộ máy chỉ định (claude | chatgpt)
"$B" --may chatgpt           # đổi bộ máy mặc định
"$B" --day "Kiều My → Tiểu Mỹ"
"$B" --so                    # liệt kê sổ · --so tat 3 · --so bat 3 · --so xoa 3
bash tests/chay-test.sh      # test lõi 19 phép (máy chủ giả Claude WebSocket + ChatGPT, không gọi mạng thật)
bash tests/thu-that.sh       # thử THẬT 16 lượt tiếng Việt cho cả 2 micro: tỉ lệ sai từ + thời gian
```

## Cấu trúc mã

- `app/` — bản macOS (Swift): `Loi.swift` lõi (chép lời, sổ, nhật ký, Shift), `main.swift` giao diện, `icon.swift` vẽ icon.
- `win/` — bản Windows (C# 5, .NET Framework 4): `Loi.cs` lõi tương ứng, `App.cs` giao diện, `cai-dat.bat`.
- `tests/` — test lõi macOS.
