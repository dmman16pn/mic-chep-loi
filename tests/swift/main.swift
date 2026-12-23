// Test lõi Mic Chép Lời — chạy: bash tests/chay-test.sh (không gọi mạng thật, không báo thật)
import Foundation
var n = 0
func ok(_ ten: String, _ f: () throws -> Void) { do { try f(); n += 1; print("✓", ten) } catch { print("✗", ten, error); exit(1) } }
func kiem(_ c: Bool, _ m: String = "") throws { if !c { throw NSError(domain: "test", code: 1, userInfo: [NSLocalizedDescriptionKey: m]) } }
var baoDaGui: [String] = []
Loi.baoFn = { baoDaGui.append($0) }
let env = ProcessInfo.processInfo.environment
let wav = URL(fileURLWithPath: env["MIC_DU_LIEU"]! + "/a.wav")
try! Data(count: 44 + 32000).write(to: wav)
Loi.datBoChamCuoi(false)   // các phép cũ kiểm chữ nguyên bản; phép "bỏ dấu chấm cuối" ở dưới kiểm khi bật

ok("tách bài sai → đúng / thành / sai dạng / chỉ đổi hoa thường") {
    try kiem(Loi.tachBai("Kiều My → Tiểu Mỹ")! == ("Kiều My", "Tiểu Mỹ"))
    try kiem(Loi.tachBai("shin su thành Shin Su")! == ("shin su", "Shin Su"))
    try kiem(Loi.tachBai("nói chậm thôi") == nil); try kiem(Loi.tachBai("a → a") == nil)
}
ok("dạy + gộp trùng + sao lưu") {
    try Loi.day("Kiều My → Tiểu Mỹ"); try Loi.day("shin su -> Shin Su"); let (_, gop) = try Loi.day("kiều my => Tiểu Mỹ")
    try kiem(gop); try kiem(Loi.docSo().count == 2); try kiem(FileManager.default.fileExists(atPath: Loi.fSo.path + ".bak"))
}
ok("áp bài: không phân biệt hoa thường, không đổi giữa chữ") {
    let (t, thay) = Loi.apBai("kiều my à, Kiều Myx, shin su", Loi.docSo())
    try kiem(t == "Tiểu Mỹ à, Kiều Myx, Shin Su", t); try kiem(Set(thay) == [1, 2])
}
ok("đường nhanh: đúng chữ + áp bài + đếm + nhật ký") {
    let l = Loi.chep(wav, app: "Zalo")
    try kiem(l["duong"] as? String == "nhanh", "\(l)"); try kiem(l["text"] as? String == "Tiểu Mỹ ơi, gọi Shin Su.", "\(l)")
    try kiem(Loi.docSo().first!.dem == 1); try kiem(Loi.trangThai()["tong_luot"] as? Int == 1)
}
ok("tắt bài thì không áp") {
    try Loi.doiBai("tat", 2); try kiem(Loi.chep(wav)["text"] as? String == "Tiểu Mỹ ơi, gọi shin su.")
}
ok("cổng 401 -> dự phòng whisper; 2 lượt hỏng liền -> báo 1 lần") {
    setenv("MIC_TRANSCRIBE_URL", env["MIC_URL_LOI"]!, 1)
    let l = Loi.chep(wav); try kiem(l["duong"] as? String == "whisper", "\(l)"); try kiem((l["loi_nhanh"] as? String ?? "").contains("401"))
    try kiem(baoDaGui.isEmpty); _ = Loi.chep(wav); try kiem(baoDaGui.count == 1, "\(baoDaGui)"); _ = Loi.chep(wav); try kiem(baoDaGui.count == 1)
}
ok("chưa đăng nhập + không whisper -> lượt hỏng, có ghi lỗi") {
    setenv("MIC_CODEX_AUTH", "/khong/co", 1); setenv("MIC_WHISPER_BIN", "/khong/co", 1)
    let l = Loi.chep(wav); try kiem(l["ok"] as? Bool == false); try kiem((l["loi"] as? String ?? "").contains("Chưa đăng nhập"))
}
ok("Shift: 2 lần nhanh = cham2, 1 lần = cham1") {
    var b = BoShift()
    try kiem(b.shift(xuong: true, t: 0) == .khong); try kiem(b.shift(xuong: false, t: 0.1) == .cham1)
    _ = b.shift(xuong: true, t: 0.25); try kiem(b.shift(xuong: false, t: 0.33) == .cham2)
    _ = b.shift(xuong: true, t: 0.5); try kiem(b.shift(xuong: false, t: 0.55) == .cham1)   // lần thứ 3 bắt đầu cặp mới
}
ok("Shift: gõ chữ hoa / giữ lâu / cách xa / kèm ⌘ không tính") {
    var b = BoShift()
    _ = b.shift(xuong: true, t: 0); b.phimKhac(); try kiem(b.shift(xuong: false, t: 0.1) == .khong)       // Shift+A
    _ = b.shift(xuong: true, t: 1); try kiem(b.shift(xuong: false, t: 1.6) == .khong)                    // giữ 0,6s
    _ = b.shift(xuong: true, t: 2); _ = b.shift(xuong: false, t: 2.1); _ = b.shift(xuong: true, t: 2.8)
    try kiem(b.shift(xuong: false, t: 2.9) == .cham1)                                                    // cách 0,8s
    _ = b.shift(xuong: true, t: 3.0); b.phimKhac(); _ = b.shift(xuong: false, t: 3.05)
    _ = b.shift(xuong: true, t: 3.1); try kiem(b.shift(xuong: false, t: 3.15) == .cham1)                 // có gõ ở giữa
    _ = b.shift(xuong: true, t: 4, phimBoTroKhac: true); try kiem(b.shift(xuong: false, t: 4.1) == .khong) // ⌘⇧
}

// ---------- micro Claude (máy chủ WebSocket giả trong chay-test.sh) ----------
func wavMacOS(_ giay: Double) -> Data {   // WAV kiểu AVAudioRecorder: có khối đệm FLLR trước "data"
    var d = Data("RIFF".utf8); d.append(contentsOf: [0, 0, 0, 0]); d.append(Data("WAVE".utf8))
    func khoi(_ ten: String, _ n: Int, _ noi: Data) { d.append(Data(ten.utf8)); var x = UInt32(n).littleEndian; d.append(Data(bytes: &x, count: 4)); d.append(noi) }
    khoi("fmt ", 16, Data(count: 16)); khoi("FLLR", 4000, Data(count: 4000)); let am = Int(giay * 32000); khoi("data", am, Data(repeating: 7, count: am))
    return d
}
let wavMac = URL(fileURLWithPath: env["MIC_DU_LIEU"]! + "/mac.wav"); try! wavMacOS(1.5).write(to: wavMac)
ok("đọc PCM đúng khối data (WAV macOS có khối FLLR)") {
    let p = Loi.pcm(try Data(contentsOf: wavMac)); try kiem(p.count == 48000 && p.allSatisfy { $0 == 7 }, "\(p.count)")
    try kiem(Loi.pcm(Data([1, 2, 3])) == Data([1, 2, 3]))
}
ok("token Claude: biến môi trường › tệp claude-token › tệp env cấu hình") {
    unsetenv("MIC_CLAUDE_TOKEN"); unsetenv("CLAUDE_CODE_OAUTH_TOKEN")
    try kiem(Loi.claudeToken() == nil)
    let f = env["MIC_DU_LIEU"]! + "/x.env"; try "A=1\nCLAUDE_CODE_OAUTH_TOKEN=\"tk-env\"\n".write(toFile: f, atomically: true, encoding: .utf8)
    Loi.ghiJson(Loi.fCauHinh, ["claude_env_file": f, "bo_cham_cuoi": false]); try kiem(Loi.claudeToken() == "tk-env")
    Loi.luuClaudeToken(" tk-tep \n"); try kiem(Loi.claudeToken() == "tk-tep")
    try kiem(((try FileManager.default.attributesOfItem(atPath: Loi.fClaudeToken.path))[.posixPermissions] as? Int) == 0o600)
    setenv("MIC_CLAUDE_TOKEN", "ctk", 1); try kiem(Loi.claudeToken() == "ctk")
    try? FileManager.default.removeItem(at: Loi.fClaudeToken)
}
ok("chọn bộ máy: lưu ở cau-hinh.json, mặc định Claude") {
    unsetenv("MIC_BO_MAY"); Loi.ghiJson(Loi.fCauHinh, [:]); try kiem(Loi.mayChon == .claude && Loi.boChamCuoi)   // mặc định: Claude, bỏ chấm cuối
    Loi.datBoChamCuoi(false)
    Loi.datMay(.chatgpt); try kiem(Loi.mayChon == .chatgpt); Loi.datMay(.claude); try kiem(Loi.mayChon == .claude)
}
ok("micro Claude: ghép 2 câu, áp bài, ghi nhật ký đường claude") {
    let l = Loi.chep(wavMac, app: "Zalo")
    try kiem(l["duong"] as? String == "claude", "\(l)"); try kiem(l["text"] as? String == "Tiểu Mỹ ơi, gọi shin su.", "\(l)")
    try kiem(l["may_chon"] as? String == "claude"); try kiem(l["loi_claude"] == nil)
}
ok("micro Claude: kết nối mở sẵn lúc bắt đầu nói vẫn chép đúng") {
    guard let kn = Loi.ClaudeKetNoi() else { throw NSError(domain: "test", code: 1) }
    Thread.sleep(forTimeInterval: 0.3)
    let l = Loi.chep(wavMac, ketNoi: kn); try kiem(l["duong"] as? String == "claude" && l["ok"] as? Bool == true, "\(l)")
}
ok("micro Claude: im lặng/quá ngắn -> 'Không nghe rõ', không bịa chữ") {
    let f = URL(fileURLWithPath: env["MIC_DU_LIEU"]! + "/ngan.wav"); try wavMacOS(0.5).write(to: f)
    let l = Loi.chep(f); try kiem(l["ok"] as? Bool == false && l["loi"] as? String == "Không nghe rõ", "\(l)")
}
ok("Claude HTTP 401 -> tự dùng ChatGPT; 2 lượt liền -> báo đúng micro Claude 1 lần") {
    setenv("MIC_CLAUDE_URL", env["MIC_URL_WS_LOI"]!, 1); setenv("MIC_TRANSCRIBE_URL", env["MIC_TRANSCRIBE_URL"]!, 1)
    let auth = env["MIC_DU_LIEU"]! + "/auth.json"; setenv("MIC_CODEX_AUTH", auth, 1)
    let truoc = baoDaGui.count
    let l = Loi.chep(wavMac); try kiem(l["duong"] as? String == "nhanh", "\(l)"); try kiem((l["loi_claude"] as? String ?? "").contains("401"), "\(l)")
    try kiem(baoDaGui.count == truoc); _ = Loi.chep(wavMac)
    try kiem(baoDaGui.count == truoc + 1 && baoDaGui.last!.contains("micro Claude"), "\(baoDaGui)")
    setenv("MIC_CLAUDE_URL", env["MIC_CLAUDE_URL"]!, 1)
}
ok("chọn ChatGPT: ChatGPT hỏng -> tự dùng Claude") {
    Loi.datMay(.chatgpt); setenv("MIC_TRANSCRIBE_URL", env["MIC_URL_LOI"]!, 1)
    let l = Loi.chep(wavMac); try kiem(l["duong"] as? String == "claude" && l["may_chon"] as? String == "chatgpt", "\(l)")
    try kiem((l["loi_nhanh"] as? String ?? "").contains("401")); Loi.datMay(.claude)
}
ok("trạng thái vòng: số lượt / TB / hỏng của từng bộ máy") {
    let t = Loi.trangThai(), m = t["may"] as? [String: [String: Int]] ?? [:]
    try kiem((m["claude"]?["luot"] ?? 0) >= 3 && (m["claude"]?["hong"] ?? 0) >= 2, "\(m)")
    try kiem((m["chatgpt"]?["luot"] ?? 0) >= 2 && t["may_chon"] as? String == "claude", "\(t)")
}
ok("bỏ dấu chấm cuối: mặc định bật, giữ ?/! và chấm giữa câu, tắt được") {
    try kiem(Loi.boCham("Cảm ơn em. ") == "Cảm ơn em"); try kiem(Loi.boCham("A. B...") == "A. B")
    try kiem(Loi.boCham("Được chưa?") == "Được chưa?"); try kiem(Loi.boCham("Ồ!") == "Ồ!"); try kiem(Loi.boCham("3.5") == "3.5")
    setenv("MIC_TRANSCRIBE_URL", env["MIC_TRANSCRIBE_URL"]!, 1); Loi.datMay(.chatgpt); Loi.datBoChamCuoi(true)
    let l = Loi.chep(wavMac); try kiem(l["text"] as? String == "Tiểu Mỹ ơi, gọi shin su" && l["bo_cham"] as? Bool == true, "\(l)")
    try kiem((l["goc"] as? String ?? "").hasSuffix("."))   // nhật ký vẫn giữ chữ gốc để đo
    Loi.datBoChamCuoi(false); try kiem(Loi.chep(wavMac)["text"] as? String == "Tiểu Mỹ ơi, gọi shin su."); Loi.datBoChamCuoi(true); Loi.datMay(.claude)
}
print("XANH \(n) phép (cả Shift + micro Claude + bỏ chấm cuối)")
