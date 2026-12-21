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
print("XANH \(n) phép")
