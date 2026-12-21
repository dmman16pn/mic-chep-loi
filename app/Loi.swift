// Lõi Mic Chép Lời: chép lời, sổ bài học, nhật ký từng lượt, đếm lỗi + báo, đăng nhập/làm mới phiên ChatGPT qua Codex.
// Không phụ thuộc giao diện để test riêng được (tests/test_loi.swift).
import Foundation

enum Loi {
    // ---------- đường dẫn ----------
    static var thuMuc: URL = {
        if let p = ProcessInfo.processInfo.environment["MIC_DU_LIEU"] { return URL(fileURLWithPath: p) }
        return FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent("MicChepLoi")
    }()
    static var fSo: URL { thuMuc.appendingPathComponent("so-bai-hoc.json") }
    static var fLuot: URL { thuMuc.appendingPathComponent("luot.jsonl") }
    static var fTT: URL { thuMuc.appendingPathComponent("trang-thai.json") }
    static var fCauHinh: URL { thuMuc.appendingPathComponent("cau-hinh.json") }
    static var codexHome: String {
        ProcessInfo.processInfo.environment["CODEX_HOME"] ?? (NSHomeDirectory() + "/.codex")
    }
    static var fAuth: String { ProcessInfo.processInfo.environment["MIC_CODEX_AUTH"] ?? codexHome + "/auth.json" }
    static var urlNhanh: URL { URL(string: ProcessInfo.processInfo.environment["MIC_TRANSCRIBE_URL"] ?? "https://chatgpt.com/backend-api/transcribe")! }
    static let tranBai = 300

    static func chuanBi() { try? FileManager.default.createDirectory(at: thuMuc, withIntermediateDirectories: true) }
    static func docJson(_ u: URL) -> [String: Any]? {
        guard let d = try? Data(contentsOf: u) else { return nil }
        return (try? JSONSerialization.jsonObject(with: d)) as? [String: Any]
    }
    static func ghiJson(_ u: URL, _ o: Any) {
        chuanBi()
        if let d = try? JSONSerialization.data(withJSONObject: o, options: [.prettyPrinted, .sortedKeys]) { try? d.write(to: u, options: .atomic) }
    }
    static func cauHinh() -> [String: Any] { docJson(fCauHinh) ?? [:] }

    // ---------- sổ bài học ----------
    struct Bai { var id: Int; var sai: String; var dung: String; var nguon: String; var ngay: String; var bat: Bool; var dem: Int }
    static func docSo() -> [Bai] {
        ((docJson(fSo)?["bai"] as? [[String: Any]]) ?? []).map {
            Bai(id: $0["id"] as? Int ?? 0, sai: $0["sai"] as? String ?? "", dung: $0["dung"] as? String ?? "", nguon: $0["nguon"] as? String ?? "",
                ngay: $0["ngay"] as? String ?? "", bat: $0["bat"] as? Bool ?? true, dem: $0["dem"] as? Int ?? 0)
        }
    }
    static func ghiSo(_ ds: [Bai], saoLuu: Bool = true) {
        chuanBi()
        if saoLuu, FileManager.default.fileExists(atPath: fSo.path) {   // giữ bản sao trước khi ghi
            let bak = fSo.appendingPathExtension("bak"); try? FileManager.default.removeItem(at: bak); try? FileManager.default.copyItem(at: fSo, to: bak)
        }
        ghiJson(fSo, ["bai": ds.map { ["id": $0.id, "sai": $0.sai, "dung": $0.dung, "nguon": $0.nguon, "ngay": $0.ngay, "bat": $0.bat, "dem": $0.dem] }])
    }
    static func tachBai(_ cau: String) -> (String, String)? {
        let re = try! NSRegularExpression(pattern: "^[\"“']?(.+?)[\"”']?\\s*(?:→|->|=>|\\bthành\\b)\\s*[\"“']?(.+?)[\"”']?\\s*\\.?$", options: [.caseInsensitive])
        let s = cau.trimmingCharacters(in: .whitespacesAndNewlines), ns = s as NSString
        guard let m = re.firstMatch(in: s, range: NSRange(location: 0, length: ns.length)) else { return nil }
        let sai = ns.substring(with: m.range(at: 1)).trimmingCharacters(in: .whitespaces), dung = ns.substring(with: m.range(at: 2)).trimmingCharacters(in: .whitespaces)
        if sai.isEmpty || dung.isEmpty || sai.count > 60 || dung.count > 60 || sai == dung { return nil }
        return (sai, dung)
    }
    static func iso() -> String { ISO8601DateFormatter().string(from: Date()) }
    @discardableResult
    static func day(_ cau: String, nguon: String = "Người dùng dạy") throws -> (Bai, Bool) {
        guard let (sai, dung) = tachBai(cau) else { throw NSError(domain: "mic", code: 1, userInfo: [NSLocalizedDescriptionKey: "Viết theo mẫu: chữ sai → chữ đúng (vd: Kiều My → Tiểu Mỹ)"]) }
        var ds = docSo()
        if let i = ds.firstIndex(where: { $0.sai.lowercased() == sai.lowercased() }) {   // gộp trùng theo chữ sai
            ds[i].dung = dung; ds[i].bat = true; ds[i].ngay = iso(); ds[i].nguon = nguon; ghiSo(ds); return (ds[i], true)
        }
        if ds.filter({ $0.bat }).count >= tranBai { throw NSError(domain: "mic", code: 2, userInfo: [NSLocalizedDescriptionKey: "Sổ đã có \(tranBai) bài đang bật, tắt bớt bài cũ trước"]) }
        let b = Bai(id: (ds.map { $0.id }.max() ?? 0) + 1, sai: sai, dung: dung, nguon: nguon, ngay: iso(), bat: true, dem: 0)
        ds.append(b); ghiSo(ds); return (b, false)
    }
    static func doiBai(_ lenh: String, _ id: Int) throws {
        var ds = docSo()
        guard let i = ds.firstIndex(where: { $0.id == id }) else { throw NSError(domain: "mic", code: 3, userInfo: [NSLocalizedDescriptionKey: "Không có bài #\(id)"]) }
        switch lenh { case "xoa": ds.remove(at: i); case "bat": ds[i].bat = true; default: ds[i].bat = false }
        ghiSo(ds)
    }
    // Áp MỌI bài đang bật (không cắt), bài có chữ sai dài trước để không đè nhau.
    static func apBai(_ text: String, _ ds: [Bai]) -> (String, [Int]) {
        var t = text, thay: [Int] = []
        for b in ds.filter({ $0.bat }).sorted(by: { $0.sai.count > $1.sai.count }) {
            let re = try! NSRegularExpression(pattern: "(?<![\\p{L}\\p{N}])" + NSRegularExpression.escapedPattern(for: b.sai) + "(?![\\p{L}\\p{N}])", options: [.caseInsensitive])
            let moi = re.stringByReplacingMatches(in: t, range: NSRange(location: 0, length: (t as NSString).length), withTemplate: NSRegularExpression.escapedTemplate(for: b.dung))
            if moi != t { thay.append(b.id); t = moi }
        }
        return (t, thay)
    }

    // ---------- phiên ChatGPT ----------
    static func token() -> (String, String?)? {
        guard let d = try? Data(contentsOf: URL(fileURLWithPath: fAuth)),
              let j = (try? JSONSerialization.jsonObject(with: d)) as? [String: Any],
              let tk = j["tokens"] as? [String: Any], let a = tk["access_token"] as? String, !a.isEmpty else { return nil }
        return (a, tk["account_id"] as? String)
    }
    static var daDangNhap: Bool { token() != nil }

    static func timCodex() -> String? {
        let fm = FileManager.default
        var ds = [ProcessInfo.processInfo.environment["MIC_CODEX_BIN"] ?? "",
                  "/Applications/ChatGPT.app/Contents/Resources/codex-cli/CodexCLI.app/Contents/MacOS/codex",
                  "/Applications/Codex.app/Contents/Resources/codex",
                  "/opt/homebrew/bin/codex", "/usr/local/bin/codex", NSHomeDirectory() + "/.local/bin/codex"]
        let p = Process(), o = Pipe()
        p.executableURL = URL(fileURLWithPath: "/bin/zsh"); p.arguments = ["-lc", "command -v codex"]; p.standardOutput = o; p.standardError = FileHandle.nullDevice
        if (try? p.run()) != nil { p.waitUntilExit(); ds.append(String(data: o.fileHandleForReading.readDataToEndOfFile(), encoding: .utf8)?.trimmingCharacters(in: .whitespacesAndNewlines) ?? "") }
        return ds.first { !$0.isEmpty && fm.isExecutableFile(atPath: $0) }
    }

    /// Nói chuyện với `codex app-server` (client chính thức của OpenAI) — dùng để đăng nhập và làm mới phiên.
    final class CodexPhien {
        let p = Process(), vao = Pipe(), ra = Pipe()
        var nhan: (([String: Any]) -> Void)?
        private var dem = 10, cho: [Int: ([String: Any]) -> Void] = [:], dư = Data()
        init?(_ bin: String) {
            p.executableURL = URL(fileURLWithPath: bin); p.arguments = ["app-server", "--listen", "stdio://"]
            p.standardInput = vao; p.standardOutput = ra; p.standardError = FileHandle.nullDevice
            ra.fileHandleForReading.readabilityHandler = { [weak self] h in
                guard let s = self else { return }
                s.dư.append(h.availableData)
                while let i = s.dư.firstIndex(of: 10) {
                    let dong = s.dư.subdata(in: s.dư.startIndex..<i); s.dư.removeSubrange(s.dư.startIndex...i)
                    guard let e = (try? JSONSerialization.jsonObject(with: dong)) as? [String: Any] else { continue }
                    if let id = e["id"] as? Int, let f = s.cho.removeValue(forKey: id) { f(e) } else { s.nhan?(e) }
                }
            }
            do { try p.run() } catch { return nil }
        }
        func goi(_ m: String, _ pa: [String: Any], _ xong: (([String: Any]) -> Void)? = nil) {
            dem += 1; if let x = xong { cho[dem] = x }
            gui(["id": dem, "method": m, "params": pa])
        }
        func gui(_ o: [String: Any]) {
            if var d = try? JSONSerialization.data(withJSONObject: o) { d.append(10); try? vao.fileHandleForWriting.write(contentsOf: d) }
        }
        func khoiDong(_ xong: @escaping () -> Void) {
            goi("initialize", ["clientInfo": ["name": "mic_chep_loi", "version": "2.0"], "capabilities": ["experimentalApi": true]]) { [weak self] _ in
                self?.gui(["method": "initialized"]); xong() }
        }
        func dong() { ra.fileHandleForReading.readabilityHandler = nil; if p.isRunning { p.terminate() } }
    }

    /// Làm mới phiên (khi cổng trả 401). Chặn tối đa `han` giây.
    static func lamMoiPhien(han: Double = 20) -> Bool {
        guard let bin = timCodex(), let c = CodexPhien(bin) else { return false }
        let sem = DispatchSemaphore(value: 0); var ok = false
        c.khoiDong { c.goi("account/read", ["refreshToken": true]) { e in ok = e["error"] == nil; sem.signal() } }
        _ = sem.wait(timeout: .now() + han); c.dong()
        return ok
    }

    // ---------- chép lời ----------
    static func chepNhanh(_ wav: URL, thuLai: Bool = true) throws -> String {
        guard let (tk, acc) = token() else { throw NSError(domain: "mic", code: 401, userInfo: [NSLocalizedDescriptionKey: "Chưa đăng nhập ChatGPT"]) }
        let ranh = "MicChepLoi-" + UUID().uuidString
        var body = Data("--\(ranh)\r\nContent-Disposition: form-data; name=\"file\"; filename=\"audio.wav\"\r\nContent-Type: audio/wav\r\n\r\n".utf8)
        body.append(try Data(contentsOf: wav)); body.append(Data("\r\n--\(ranh)--\r\n".utf8))
        var rq = URLRequest(url: urlNhanh, timeoutInterval: 20); rq.httpMethod = "POST"; rq.httpBody = body
        rq.setValue("multipart/form-data; boundary=\(ranh)", forHTTPHeaderField: "Content-Type")
        rq.setValue("Bearer " + tk, forHTTPHeaderField: "Authorization")
        if let a = acc { rq.setValue(a, forHTTPHeaderField: "ChatGPT-Account-Id") }
        rq.setValue("codex_cli_rs", forHTTPHeaderField: "originator")
        let sem = DispatchSemaphore(value: 0); var kq: (Data?, URLResponse?, Error?)
        URLSession.shared.dataTask(with: rq) { kq = ($0, $1, $2); sem.signal() }.resume(); sem.wait()
        if let e = kq.2 { throw e }
        let ma = (kq.1 as? HTTPURLResponse)?.statusCode ?? 0
        if ma == 401 && thuLai && lamMoiPhien() { return try chepNhanh(wav, thuLai: false) }   // phiên hết hạn -> làm mới 1 lần
        guard ma == 200, let d = kq.0, let j = (try? JSONSerialization.jsonObject(with: d)) as? [String: Any], let t = j["text"] as? String else {
            throw NSError(domain: "mic", code: ma, userInfo: [NSLocalizedDescriptionKey: "Cổng chép lời ChatGPT trả HTTP \(ma)"])
        }
        return t.trimmingCharacters(in: .whitespacesAndNewlines)
    }
    static func timWhisper() -> (String, String)? {
        let env = ProcessInfo.processInfo.environment
        let bin = (env["MIC_WHISPER_BIN"].map { [$0] } ?? ["/opt/homebrew/bin/whisper-cli", "/usr/local/bin/whisper-cli"]).first { FileManager.default.isExecutableFile(atPath: $0) }
        let mo = env["MIC_WHISPER_MODEL"] ?? (NSHomeDirectory() + "/.cache/whisper/ggml-large-v3-turbo-q5_0.bin")
        guard let b = bin, env["MIC_WHISPER_BIN"] != nil || FileManager.default.fileExists(atPath: mo) else { return nil }
        return (b, mo)
    }
    static func chepWhisper(_ wav: URL) throws -> String {
        guard let (bin, mo) = timWhisper() else { throw NSError(domain: "mic", code: 5, userInfo: [NSLocalizedDescriptionKey: "Máy không có whisper dự phòng"]) }
        let p = Process(), o = Pipe()
        p.executableURL = URL(fileURLWithPath: bin); p.arguments = ["-m", mo, "-l", "vi", "-nt", "-np", "-f", wav.path]
        p.standardOutput = o; p.standardError = FileHandle.nullDevice
        try p.run(); let d = o.fileHandleForReading.readDataToEndOfFile(); p.waitUntilExit()
        guard p.terminationStatus == 0 else { throw NSError(domain: "mic", code: 6, userInfo: [NSLocalizedDescriptionKey: "whisper lỗi \(p.terminationStatus)"]) }
        return (String(data: d, encoding: .utf8) ?? "").replacingOccurrences(of: "\\s+", with: " ", options: .regularExpression).trimmingCharacters(in: .whitespaces)
    }

    // ---------- đếm lỗi liền + báo ----------
    static var baoFn: (String) -> Void = { s in
        if let lenh = cauHinh()["lenh_bao"] as? String, !lenh.isEmpty {   // lệnh shell tuỳ chọn, nhận nội dung báo ở $1
            let p = Process(); p.executableURL = URL(fileURLWithPath: "/bin/zsh"); p.arguments = ["-lc", lenh + " \"$1\"", "mic", s]; try? p.run()
        }
        let p = Process(); p.executableURL = URL(fileURLWithPath: "/usr/bin/osascript")
        p.arguments = ["-e", "on run a\ndisplay notification (item 1 of a) with title \"Mic Chép Lời\"\nend run", s]; try? p.run()
    }
    @discardableResult
    static func demLoi(_ khoa: String, _ loi: String?) -> Bool {
        var tt = docJson(fTT) ?? [:]
        var d = tt[khoa] as? [String: Any] ?? ["lien": 0, "bao_luc": 0.0]
        guard let loi = loi else { if (d["lien"] as? Int ?? 0) != 0 { d["lien"] = 0; tt[khoa] = d; ghiJson(fTT, tt) }; return false }
        let lien = (d["lien"] as? Int ?? 0) + 1; d["lien"] = lien; d["loi_cuoi"] = String(loi.prefix(200))
        var bao = false
        if lien >= 2 && Date().timeIntervalSince1970 - (d["bao_luc"] as? Double ?? 0) > 6 * 3600 { d["bao_luc"] = Date().timeIntervalSince1970; bao = true }
        tt[khoa] = d; ghiJson(fTT, tt)
        if bao {
            baoFn("🎤 Mic Chép Lời: " + (khoa == "nhanh"
                ? "cổng chép lời ChatGPT hỏng 2 lượt liền (\(loi)). Đang dùng dự phòng. Nếu do đăng nhập: chuột phải icon › Đăng nhập ChatGPT."
                : "chép lời hỏng 2 lượt liền (\(loi)). Nhật ký: \(fLuot.path)"))
        }
        return bao
    }

    // ---------- 1 lượt ----------
    static func chep(_ wav: URL, app: String = "") -> [String: Any] {
        chuanBi()
        let t0 = Date(), kich = (try? FileManager.default.attributesOfItem(atPath: wav.path)[.size] as? Int) ?? 0
        var l: [String: Any] = ["id": UUID().uuidString.lowercased(), "t": iso(), "app": app, "kb": kich / 1024, "giay": max(0, kich - 44) / 32000]
        var goc = "", duong = "nhanh"
        do { goc = try chepNhanh(wav); demLoi("nhanh", nil) } catch {
            l["loi_nhanh"] = String(error.localizedDescription.prefix(200)); demLoi("nhanh", error.localizedDescription)
            do { goc = try chepWhisper(wav); duong = "whisper" } catch let e2 {
                l["ok"] = false; l["ms"] = Int(Date().timeIntervalSince(t0) * 1000); l["loi"] = (l["loi_nhanh"] as? String ?? "") + " · " + e2.localizedDescription
                ghiLuot(l); demLoi("chep", l["loi"] as? String); return l
            }
        }
        var ds = docSo()
        let (text, thay) = apBai(goc, ds)
        if !thay.isEmpty { for i in ds.indices where thay.contains(ds[i].id) { ds[i].dem += 1 }; ghiSo(ds, saoLuu: false) }
        l.merge(["ok": !text.isEmpty, "duong": duong, "ms": Int(Date().timeIntervalSince(t0) * 1000), "goc": goc, "text": text, "thay": thay,
                 "bai_bat": ds.filter { $0.bat }.count]) { $1 }
        if text.isEmpty { l["loi"] = "Không nghe rõ" }
        ghiLuot(l); demLoi("chep", nil)
        return l
    }
    static func ghiLuot(_ l: [String: Any]) {
        guard var d = try? JSONSerialization.data(withJSONObject: l) else { return }
        d.append(10)
        if let h = try? FileHandle(forWritingTo: fLuot) { h.seekToEndOfFile(); h.write(d); try? h.close() } else { try? d.write(to: fLuot) }
    }
    static func luotGanDay(_ n: Int) -> [[String: Any]] {
        guard let s = try? String(contentsOf: fLuot, encoding: .utf8) else { return [] }
        return s.split(separator: "\n").suffix(n).compactMap { (try? JSONSerialization.jsonObject(with: Data($0.utf8))) as? [String: Any] }
    }
    static func trangThai() -> [String: Any] {
        let ls = luotGanDay(200), tot = ls.filter { $0["ok"] as? Bool == true }, nhanh = tot.filter { $0["duong"] as? String == "nhanh" }
        let ds = docSo(), tong = ((try? String(contentsOf: fLuot, encoding: .utf8))?.split(separator: "\n").count) ?? 0
        var r: [String: Any] = ["tong_luot": tong, "bai_bat": ds.filter { $0.bat }.count, "bai_tong": ds.count]
        if let h = ds.map({ $0.ngay }).max() { r["hoc_cuoi"] = h }
        if !tot.isEmpty { r["ms_tb"] = tot.reduce(0) { $0 + ($1["ms"] as? Int ?? 0) } / tot.count; r["ti_le_nhanh"] = 100 * nhanh.count / tot.count }
        return r
    }
}

// ---------- Nhận "Shift bấm 2 lần" / "Shift 1 lần" (thuần logic để test) ----------
// 1 lần chạm = nhấn rồi nhả Shift trong ≤0,35s, không kèm phím/phím bổ trợ nào khác.
// 2 lần chạm cách nhau ≤0,4s (không gõ gì ở giữa) = cham2. Gõ chữ có Shift (chữ hoa) không bao giờ tính.
struct BoShift {
    enum Kq { case khong, cham1, cham2 }
    var nhanLuc: Double? = nil, lanLan = false, chamCuoi: Double = -100
    mutating func shift(xuong: Bool, t: Double, phimBoTroKhac: Bool = false) -> Kq {
        if xuong { nhanLuc = t; lanLan = phimBoTroKhac; return .khong }
        guard let n = nhanLuc else { return .khong }
        nhanLuc = nil
        if lanLan || phimBoTroKhac || t - n > 0.35 { chamCuoi = -100; return .khong }
        if t - chamCuoi <= 0.4 { chamCuoi = -100; return .cham2 }
        chamCuoi = t; return .cham1
    }
    mutating func phimKhac() { if nhanLuc != nil { lanLan = true }; chamCuoi = -100 }
}
