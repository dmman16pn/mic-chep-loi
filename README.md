# 🎤 Mic Chép Lời

Nói thành chữ ở **bất kỳ ô nhập nào** trên **macOS và Windows** (Zalo, Chrome, Word, Messenger, ô chat AI…).
Bấm **Shift 2 lần** → ô micro hiện ngay cạnh con trỏ → nói → bấm **Shift 1 lần** → khoảng 1 giây sau chữ tự điền vào đúng chỗ con trỏ.
(Shift không gõ ra ký tự nào nên không làm bẩn ô chat.)

Chép lời bằng chính tài khoản **ChatGPT** của bạn (cùng cách nút micro của ChatGPT/Codex làm), nên tiếng Việt có dấu câu và chính tả tốt.

## Cài trên macOS (1 lần)

Cần: macOS 13 trở lên · **app ChatGPT cho Mac** (bản mới, có Codex) *hoặc* Codex CLI (`npm i -g @openai/codex`) · tài khoản ChatGPT.

```bash
git clone <địa-chỉ-repo> mic-chep-loi
cd mic-chep-loi
bash cai-dat.sh
```

Script tự build app, cài vào `~/Applications/Mic Chep Loi.app` và mở lên. Nếu máy chưa có công cụ build của Apple, nó mở hộp cài **Command Line Tools** — cài xong chạy lại `bash cai-dat.sh`.

Lần mở đầu tiên app hiện cửa sổ 3 bước:

1. **Đăng nhập ChatGPT** — bấm *Đăng nhập*, trình duyệt mở trang đăng nhập OpenAI, đăng nhập xong là liên kết xong.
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
| Bắt đầu nói | Bấm **Shift 2 lần** nhanh (trong 0,4 giây) · hoặc bấm icon micro xanh · (Mac: thêm `⌃⌥Space`) |
| Dừng & điền chữ | Bấm **Shift 1 lần** · hoặc bấm icon |
| Huỷ | `Esc` |
| Menu | Chuột phải icon micro · Mac: biểu tượng 🎤 trên thanh menu · Windows: icon ở khay hệ thống |

- Icon micro nổi kéo đi đâu cũng được; tắt được ở menu *Hiện icon nổi*.
- Chữ được dán bằng ⌘V rồi trả lại clipboard cũ của bạn.
- Bật *Mở khi khởi động máy* trong menu để app luôn sẵn sàng.

Gõ chữ hoa bằng Shift (Shift + chữ), giữ Shift lâu, hay tổ hợp ⌘/Ctrl + Shift đều **không** bật micro.

## Tự học từ của bạn (vòng phản hồi)

- Mỗi lượt được ghi vào nhật ký: thời gian, app đích, chữ gốc, chữ đã sửa, mất bao lâu.
- Máy nghe sai tên riêng? Menu › **Dạy từ** › gõ `chữ sai → chữ đúng` (vd `Kiều My → Tiểu Mỹ`). Từ lượt sau máy tự sửa. Bài trùng được gộp, tối đa 300 bài đang bật, luôn giữ bản sao `.bak` trước khi ghi.
- Menu › **Sổ bài học** để xem / tắt / bật / xoá; **Trạng thái vòng học** để xem tốc độ trung bình, tỉ lệ đi đường nhanh, lần học cuối.
- Cổng chép lời hỏng 2 lượt liền → hiện thông báo macOS (≤1 lần / 6 giờ).

Dữ liệu nằm ở `~/Library/Application Support/MicChepLoi/` (Mac) hoặc `%APPDATA%\MicChepLoi\` (Windows):
`luot.jsonl` (nhật ký) · `so-bai-hoc.json` (sổ) · `chan-doan-app.json` (app đã có quyền gì, đã nghe được phím chưa) · `cau-hinh.json` (tuỳ chọn, vd `{"lenh_bao": "<lệnh shell nhận nội dung báo ở $1>"}` để gửi cảnh báo đi nơi khác).

## Cách hoạt động & lưu ý

- Ghi âm WAV 16 kHz → gửi lên cổng chép lời của ChatGPT bằng phiên đăng nhập Codex trên máy (`~/.codex/auth.json`, Windows: `%USERPROFILE%\.codex\auth.json`). Phiên hết hạn thì app nhờ Codex làm mới tự động.
- Đăng nhập/làm mới phiên đều đi qua **Codex — client chính thức của OpenAI**; app không thấy mật khẩu của bạn.
- Cổng chép lời này là cổng nội bộ ChatGPT dùng cho nút micro, **không phải API công khai** — OpenAI có thể đổi bất cứ lúc nào. Khi đó app tự chuyển sang **whisper chạy tại máy** nếu có (`brew install whisper-cpp` + model `~/.cache/whisper/ggml-large-v3-turbo-q5_0.bin`).
- Âm thanh được gửi lên ChatGPT giống như khi bạn bấm micro trong ChatGPT.

## Dòng lệnh (macOS)

```bash
B="$HOME/Applications/Mic Chep Loi.app/Contents/MacOS/MicChepLoi"
"$B" --trang-thai            # đăng nhập, tốc độ, số bài
"$B" --chep file.wav         # chép 1 file
"$B" --day "Kiều My → Tiểu Mỹ"
"$B" --so                    # liệt kê sổ · --so tat 3 · --so bat 3 · --so xoa 3
bash tests/chay-test.sh      # test lõi (không gọi mạng thật)
```

## Cấu trúc mã

- `app/` — bản macOS (Swift): `Loi.swift` lõi (chép lời, sổ, nhật ký, Shift), `main.swift` giao diện, `icon.swift` vẽ icon.
- `win/` — bản Windows (C# 5, .NET Framework 4): `Loi.cs` lõi tương ứng, `App.cs` giao diện, `cai-dat.bat`.
- `tests/` — test lõi macOS.
