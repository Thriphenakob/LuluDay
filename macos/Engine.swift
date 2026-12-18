import Foundation
import JavaScriptCore

final class Engine {
    private let js: JSContext
    let frames: Frames
    let notice: String
    private let url: URL
    private let backup: URL
    private var lastGood: Data?
    private(set) var fault: String?
    var shouldSave = false

    init(resources: URL, storage: URL, now: Double) throws {
        guard let context = JSContext() else { throw LuluError.message("无法启动互动脚本。") }
        js = context
        frames = try Frames(resources: resources)
        notice = try String(contentsOf: resources.appendingPathComponent("LICENSE"), encoding:.utf8)
        url = storage.appendingPathComponent("companion.json")
        backup = storage.appendingPathComponent("companion.json.bak")
        try FileManager.default.createDirectory(at: storage, withIntermediateDirectories:true)
        js.exceptionHandler = { [weak self] _, error in
            self?.fault = error?.toString() ?? "JavaScriptCore error"
        }
        let source = try String(contentsOf: resources.appendingPathComponent("engine.js"), encoding:.utf8)
        js.evaluateScript(source)
        js.evaluateScript("""
            var pet;
            function boot(lib, state, t) { pet = new LuluLife(JSON.parse(lib), state, t); }
            function step(t, away, busy, lift) {
              pet.step(t, away, busy);
              const f = pet.frame(t,lift);
              pet.page=-1;
              return f;
            }
            function dispatch(k,v,t) { pet.act(k,v,t); }
            function panelData() { return JSON.stringify(pet.snapshot()); }
            function persist() { return pet.save(); }
            """)
        for file in [url,backup] {
            guard let saved = try? Data(contentsOf:file),
                  let dict = try? JSONSerialization.jsonObject(with:saved) as? [String:Any],
                  dict["notes"] is [Any], dict["diary"] is [Any], (dict["pocket"] as? [Int])?.count == 8 else {continue}
            lastGood = saved
            break
        }
        _ = call("boot",[frames.catalog,String(decoding:lastGood ?? Data(),as:UTF8.self),now])
        if let error = fault { throw LuluError.message(error) }
    }

    private func call(_ name: String, _ arguments: [Any] = []) -> JSValue? {
        js.objectForKeyedSubscript(name)?.call(withArguments: arguments)
    }
    func act(_ command: String, _ value: String = "", at t: Double) {
        _ = call("dispatch",[command,value,t])
        shouldSave=true
    }
    func frame(at t: Double, inactive: Double, blocked: Bool, lift: Double) -> [String:Any] {
        let out = call("step",[t,inactive,blocked,lift])?.toDictionary() as? [String:Any] ?? [:]
        if out["dirty"] as? Bool == true { shouldSave=true }
        return out
    }
    func panelData() -> String { call("panelData")?.toString() ?? "{}" }

    func save() throws {
        if let error = fault { throw LuluError.message(error) }
        guard let value = call("persist")?.toString(), let data=value.data(using:.utf8),
              (try? JSONSerialization.jsonObject(with:data)) is [String:Any] else {
            throw LuluError.message("无法保存手帐。")
        }
        if let previous = lastGood { try previous.write(to: backup, options:.atomic) }
        try data.write(to:url,options:.atomic)
        lastGood=data
        shouldSave=false
    }

    static func verify(resources: URL, storage: URL) throws {
        let t=Date().timeIntervalSince1970
        let e=try Engine(resources:resources,storage:storage,now:t)
        try e.frames.verify()
        try expect(e.frames.order.count==111,"Mac animation catalog")
        try expect(e.panelData().contains(MacReleases.current),"Bundle and update versions differ")
        func expect(_ x:Bool,_ text:String) throws { if !x {throw LuluError.message(text)} }
        for (i,id) in e.frames.order.enumerated() {
            let start=t+Double(i)*12
            e.act("play",id,at:start)
            let f=e.frame(at:start,inactive:0,blocked:false,lift:-1)
            try expect(f["id"] as? String == id,"Cannot play "+id)
            let c=e.frames.library[id]!
            if c.cue>0 {
                let held=e.frame(at:start+Double(c.cue)/24+0.1,inactive:0,blocked:false,lift:-1)
                try expect(held["index"] as? Int == c.cue,"Cue "+id)
            }
            _=e.frame(at:start+11,inactive:0,blocked:false,lift:-1)
        }
        e.act("duration","5",at:t+600)
        e.act("focus","一杯茶",at:t+600)
        e.act("pause",at:t+607)
        try e.save()
        try e.save()
        try Data("{".utf8).write(to:storage.appendingPathComponent("companion.json"),options:.atomic)
        let restored=try Engine(resources:resources,storage:storage,now:t+700)
        let snapshot=restored.panelData()
        try expect(snapshot.contains("一杯茶") && snapshot.contains("04:53") && snapshot.contains("已暂停"),"Restore pause and backup")
        restored.act("pause",at:t+710)
        let done=restored.frame(at:t+1004,inactive:0,blocked:false,lift:-1)
        try expect((done["message"] as? String)?.contains("歇") == true,"Time up")
        try expect(e.fault==nil && restored.fault==nil,"Unexpected engine error")
        print("PASS: JavaScriptCore, action cues, timer, damaged save and backup recovery")
    }
}
