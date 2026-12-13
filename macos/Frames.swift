import AppKit
import Compression
import CryptoKit

enum LuluError: LocalizedError {
    case message(String)
    var errorDescription: String? {
        switch self { case .message(let text): return text }
    }
}

struct Motion: Decodable {
    let id, label, kind: String
    let count, thumb, a, b, cue: Int
}

// Matches the independently seekable frames written by Pack.cs and assets.cjs.
final class Frames {
    private let w = 192, h = 208
    private let bytes: Data
    private var index: [String:[Range<Int>]] = [:]
    private var pixels = [UInt8](repeating: 0, count: 192 * 208 * 4)
    private let rgb = CGColorSpaceCreateDeviceRGB()
    let library: [String:Motion]
    let order: [String]
    let catalog: String

    init(resources: URL) throws {
        let manifest = try Data(contentsOf: resources.appendingPathComponent("library.json"))
        library = try JSONDecoder().decode([String:Motion].self, from: manifest)
        catalog = String(decoding: manifest, as: UTF8.self)
        let source = try Data(contentsOf: resources.appendingPathComponent("video.pack"), options: .mappedIfSafe)
        bytes = source
        var cursor = 0
        func read(_ count: Int) throws -> Range<Int> {
            guard count >= 0, cursor <= source.count - count else { throw LuluError.message("动作数据不完整。") }
            defer { cursor += count }
            return cursor..<(cursor+count)
        }
        func number() throws -> Int {
            let range = try read(4)
            var value = 0
            for i in range.reversed() { value = value << 8 | Int(source[i]) }
            return value
        }
        func string() throws -> String {
            var length = 0
            for shift in stride(from: 0, to: 35, by: 7) {
                let byte = source[try read(1).lowerBound]
                length |= Int(byte & 127) << shift
                if byte < 128 {
                    guard length <= 8192 else { break }
                    return String(decoding: source[try read(length)], as: UTF8.self)
                }
            }
            throw LuluError.message("动作索引无效。")
        }
        guard try string() == "LULU-VIDEO-4", try number() == library.count else {
            throw LuluError.message("动作清单与资源包不一致。")
        }
        var sequence: [String] = []
        var entries: [String:[Range<Int>]] = [:]
        for _ in 0..<library.count {
            let fields = try string().components(separatedBy: "|")
            let count = try number()
            guard fields.count >= 7, let motion = library[fields[0]], motion.count == count,
                  count > 0, count < 10000, entries[motion.id] == nil,
                  motion.label == fields[1], motion.kind == fields[2],
                  [motion.thumb,motion.a,motion.b,motion.cue] == fields[3...6].compactMap({Int($0)}),
                  motion.a <= motion.b, [motion.a,motion.b,motion.thumb,motion.cue].allSatisfy({(0..<count).contains($0)})
            else { throw LuluError.message("动作参数无效。") }
            var frames: [Range<Int>] = []
            for _ in 0..<count {
                let size = try number()
                guard size > 0 else { throw LuluError.message("空画面。") }
                frames.append(try read(size))
            }
            entries[motion.id] = frames
            sequence.append(motion.id)
        }
        guard cursor == source.count, entries["wave"] != nil else { throw LuluError.message("资源包校验失败。") }
        order = sequence
        index = entries
    }

    private func decode(_ id: String, _ frame: Int) throws {
        guard let list = index[id], list.indices.contains(frame) else {
            throw LuluError.message("找不到动作 \(id) 第 \(frame) 帧。")
        }
        let range = list[frame]
        let n = bytes.withUnsafeBytes { (raw: UnsafeRawBufferPointer) in
            pixels.withUnsafeMutableBufferPointer { dst in
                compression_decode_buffer(dst.baseAddress!, dst.count,
                    raw.baseAddress!.advanced(by: range.lowerBound).assumingMemoryBound(to: UInt8.self),
                    range.count, nil, COMPRESSION_ZLIB)
            }
        }
        guard n == w*h*4 else { throw LuluError.message("无法解码 \(id) 的画面。") }
        pixels.withUnsafeMutableBufferPointer { dst in
            for start in stride(from: 0, to: n, by: w * 4) {
                for k in (start+4)..<(start+w*4) { dst[k] = dst[k] &+ dst[k-4] }
            }
        }
    }

    func image(_ id: String, _ frame: Int) throws -> NSImage {
        try decode(id, frame)
        // The pack uses straight alpha. Give Core Graphics a premultiplied private copy.
        var data = Data(pixels)
        data.withUnsafeMutableBytes { (buf: UnsafeMutableRawBufferPointer) in
            let p = buf.bindMemory(to: UInt8.self)
            for k in stride(from: 0, to: p.count, by: 4) {
                let alpha = Int(p[k+3])
                if alpha != 255 && alpha != 0 {
                    for j in k..<(k+3) { p[j] = UInt8((Int(p[j])*alpha+127)/255) }
                }
            }
        }
        let info = CGBitmapInfo.byteOrder32Little.union(CGBitmapInfo(rawValue: CGImageAlphaInfo.premultipliedFirst.rawValue))
        guard let provider = CGDataProvider(data: data as CFData),
              let frame = CGImage(width: w, height: h, bitsPerComponent: 8, bitsPerPixel: 32, bytesPerRow: w*4,
                                  space: rgb, bitmapInfo: info, provider: provider, decode: nil,
                                  shouldInterpolate: true, intent: .defaultIntent) else {
            throw LuluError.message("无法显示画面。")
        }
        return NSImage(cgImage: frame, size: NSSize(width: w, height: h))
    }

    func verify() throws {
        var count = 0
        var hash = SHA256()
        for id in order {
            for i in 0..<library[id]!.count {
                try decode(id, i)
                hash.update(data: Data(pixels))
                count += 1
            }
            _ = try image(id, library[id]!.thumb)
        }
        let digest = hash.finalize().map { String(format:"%02x", $0) }.joined()
        let expected = try String(contentsOf: Bundle.main.url(forResource:"frames",withExtension:"sha256")!, encoding:.utf8)
        guard digest == expected else { throw LuluError.message("Mac 解码结果与源帧不匹配。") }
        print("PASS: \(order.count) clips, \(count) decoded BGRA frames, SHA256 \(digest)")
    }
}
