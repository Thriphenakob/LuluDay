import AppKit
import WebKit
import CoreGraphics

private func clamp(_ x: CGFloat, _ a: CGFloat, _ b: CGFloat) -> CGFloat {
    min(max(x,a),max(a,b))
}

struct Drag {
    let cursor: NSPoint
    let origin: NSPoint
    let start: Double
    var moved = false
    var samples: [(Double,NSPoint)] = []

    mutating func location(_ point: NSPoint, at time: Double) -> NSPoint? {
        let delta=NSPoint(x:point.x-cursor.x,y:point.y-cursor.y)
        samples.removeAll { time-$0.0 > 0.115 }
        samples.append((time,point))
        if !moved && hypot(delta.x,delta.y)<9 { return nil }
        moved=true
        return NSPoint(x:origin.x+delta.x,y:origin.y+delta.y)
    }

    func fling(_ point: NSPoint, at time: Double) -> NSPoint {
        guard moved, hypot(point.x-cursor.x,point.y-cursor.y)>95,
              let (t,p)=samples.first,time-t>0.048,time-t<0.125,
              let last=samples.first(where:{time-$0.0<0.045}),
              hypot(point.x-last.1.x,point.y-last.1.y)>19 else { return .zero }
        let x=point.x-p.x, y=point.y-p.y, distance=hypot(x,y)
        guard distance>84,distance/CGFloat(time-t)>1190,
              (point.x-last.1.x)*x+(point.y-last.1.y)*y > 0.82*distance*hypot(point.x-last.1.x,point.y-last.1.y)
        else { return .zero }
        let rate=min(1420/distance,1/CGFloat(time-t))
        return NSPoint(x:x*rate,y:y*rate)
    }
}

final class PetPanel: NSPanel {
    init(size:NSSize) {
        super.init(contentRect:NSRect(origin:.zero,size:size),styleMask:[.borderless,.nonactivatingPanel],backing:.buffered,defer:false)
        backgroundColor = .clear
        isOpaque=false
        hasShadow=false
        isReleasedWhenClosed=false
        hidesOnDeactivate=false
        isMovable=false
        animationBehavior = .none
        collectionBehavior=[.canJoinAllSpaces,.fullScreenAuxiliary,.ignoresCycle]
    }
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
}

final class Body: NSImageView {
    weak var controller: Companion?
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    override func mouseDown(with e:NSEvent) {
        if e.modifierFlags.contains(.control) {controller?.showHome();return}
        controller?.press()
    }
    override func mouseDragged(with e:NSEvent) { controller?.move() }
    override func mouseUp(with e:NSEvent) { controller?.release(head:convert(e.locationInWindow,from:nil).y > bounds.height*0.36) }
    override func rightMouseDown(with e:NSEvent) { controller?.showHome() }
}

final class Bubble: NSView {
    weak var controller: Companion?
    let text=NSTextField(wrappingLabelWithString:"")
    override init(frame:NSRect) {
        super.init(frame:frame)
        wantsLayer=true
        layer?.cornerRadius=14
        layer?.backgroundColor=NSColor(srgbRed:1,green:0.988,blue:0.94,alpha:0.99).cgColor
        layer?.borderColor=NSColor(srgbRed:0.84,green:0.74,blue:0.59,alpha:1).cgColor
        layer?.borderWidth=1
        text.font = .systemFont(ofSize:13,weight:.medium)
        text.maximumNumberOfLines=3
        text.alignment = .center
        text.textColor=NSColor(srgbRed:0.30,green:0.20,blue:0.12,alpha:1)
        addSubview(text)
    }
    required init?(coder:NSCoder){fatalError()}
    override func hitTest(_ point:NSPoint)->NSView? { self }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    override func mouseDown(with e:NSEvent){controller?.act("tap","body")}
    override func rightMouseDown(with e:NSEvent){controller?.showHome()}
    func set(_ value:String) -> NSSize {
        text.stringValue=value
        let size=text.cell?.cellSize(forBounds:NSRect(x:0,y:0,width:210,height:85)) ?? NSSize(width:200,height:36)
        let width=clamp(ceil(size.width)+6,72,216),height=clamp(ceil(size.height)+2,18,66)
        text.frame=NSRect(x:12,y:8,width:width,height:height)
        return NSSize(width:width+24,height:height+16)
    }
}

final class Companion: NSObject, NSApplicationDelegate, WKScriptMessageHandler, WKNavigationDelegate, NSWindowDelegate {
    let engine: Engine
    let resources, storage: URL
    let smoke: Bool
    let pet=PetPanel(size:NSSize(width:154,height:167))
    let hint=PetPanel(size:NSSize(width:140,height:38))
    let bubble=Bubble(frame:.zero)
    let body=Body(frame:.zero)
    var status:NSStatusItem!
    var home:NSWindow?
    var web:WKWebView?
    var ready=false, hidden=false
    var currentPage=0
    var checking=false,manualAfter=0.0
    var nextUpdatePoll=Date().timeIntervalSince1970+12
    var timer:Timer?
    var drag:Drag?
    var velocity=NSPoint.zero
    var lastTick=0.0, lastSave=0.0, lastUI=0.0, lastIdle=0.0, idle=0.0
    var seenInput=Date().timeIntervalSince1970
    var previous="",lastSay="",lastModel=""
    var lastOrigin=NSPoint(x:-99999,y:-99999)
    var allowThrow=false,walkSign:CGFloat=1
    var lastZoom = -1
    var saveError=false
    var now:Double { Date().timeIntervalSince1970 }
    var mainBounds:NSRect { NSScreen.screens.first?.visibleFrame ?? NSRect(x:0,y:0,width:1024,height:768) }
    var testStep=0
    var changed=0
    var locationFile:URL {storage.appendingPathComponent("position.json")}

    init(engine:Engine,resources:URL,storage:URL,smoke:Bool) {
        self.engine=engine;self.resources=resources;self.storage=storage;self.smoke=smoke
        super.init()
    }
    func applicationDidFinishLaunching(_ notification:Notification) {
        body.controller=self
        body.imageScaling = .scaleProportionallyUpOrDown
        body.autoresizingMask=[.width,.height]
        pet.contentView=body
        bubble.controller=self;hint.contentView=bubble
        pet.title="噜噜陪你"
        setupMenus()
        lastTick=now
        render()
        if let data=try? Data(contentsOf:locationFile),let p=try? JSONDecoder().decode([Double].self,from:data),
           p.count==2,p[0].isFinite,p[1].isFinite {
            let point=NSPoint(x:p[0],y:p[1])
            pet.setFrameOrigin(fit(point))
        }else{resetPosition()}
        placeBubble()
        pet.orderFrontRegardless()
        let t=Timer(timeInterval:1/60.0,target:self,selector:#selector(render),userInfo:nil,repeats:true)
        t.tolerance=0.002;timer=t;RunLoop.main.add(t,forMode:.common)
        if smoke {
            showHome()
            DispatchQueue.main.asyncAfter(deadline:.now()+35){[weak self] in self?.failSmoke("UI timeout")}
        }
    }
    func applicationShouldHandleReopen(_ sender:NSApplication,hasVisibleWindows flag:Bool)->Bool {
        restore();return true
    }
    func applicationDidChangeScreenParameters(_ note:Notification) {
        if drag == nil {pet.setFrameOrigin(fit(pet.frame.origin));placeBubble()}
    }
    func applicationWillTerminate(_ note:Notification) {timer?.invalidate();save()}
    func setupMenus(){
        let menu=NSMenu(),main=NSMenu()
        func item(_ text:String,_ selector:Selector,_ key:String="")->NSMenuItem{
            let i=NSMenuItem(title:text,action:selector,keyEquivalent:key)
            i.target=self;return i
        }
        menu.addItem(item("打开小屋",#selector(openFromMenu)))
        menu.addItem(item("相处手册",#selector(openGuide)))
        menu.addItem(item("检查更新…",#selector(checkFromMenu)))
        menu.addItem(item("找回噜噜",#selector(restore)))
        menu.addItem(item("回到主屏右下角",#selector(resetPosition)))
        menu.addItem(item("暂时藏起",#selector(tuck)))
        menu.addItem(.separator())
        menu.addItem(item("保存并退出",#selector(quit),"q"))
        let top=NSMenuItem();main.addItem(top)
        top.submenu=menu.copy() as? NSMenu
        let edit=NSMenuItem();main.addItem(edit)
        let e=NSMenu(title:"编辑")
        for (title,selector,key) in [("撤销","undo:","z"),("剪切","cut:","x"),("拷贝","copy:","c"),("粘贴","paste:","v"),("全选","selectAll:","a")]{
            e.addItem(withTitle:title,action:NSSelectorFromString(selector),keyEquivalent:key)
        }
        edit.submenu=e
        NSApp.mainMenu=main
        status=NSStatusBar.system.statusItem(withLength:NSStatusItem.variableLength)
        if let icon=try? engine.frames.image("grin",engine.frames.library["grin"]!.thumb){
            icon.size=NSSize(width:20,height:22);status.button?.image=icon
        }else{status.button?.title="噜噜"}
        status.button?.toolTip="噜噜陪你 · 打开小屋"
        status.menu=menu
    }
    func fit(_ point:NSPoint, in bounds:NSRect?=nil)->NSPoint {
        let center=NSPoint(x:point.x+pet.frame.width/2,y:point.y+pet.frame.height/2)
        let screen=bounds ?? NSScreen.screens.first(where:{$0.frame.contains(center)})?.visibleFrame ?? mainBounds
        return NSPoint(x:clamp(point.x,screen.minX,screen.maxX-pet.frame.width),
                       y:clamp(point.y,screen.minY,screen.maxY-pet.frame.height))
    }
    @objc func resetPosition() {
        velocity = .zero
        let r=mainBounds
        pet.setFrameOrigin(fit(NSPoint(x:r.maxX-pet.frame.width-32,y:r.minY+22),in:r))
        placeBubble();saveLocation()
    }
    func saveLocation() {
        let p=pet.frame.origin
        if p != lastOrigin,let data=try? JSONEncoder().encode([Double(p.x),Double(p.y)]){
            do{try data.write(to:locationFile,options:.atomic);lastOrigin=p}catch{saveError=true}
        }
    }
    func save(){
        do{try engine.save();saveError=false}catch{saveError=true}
        saveLocation();lastSave=now
    }
    @objc func quit(){NSApp.terminate(nil)}
    @objc func tuck(){
        hidden=true;drag=nil;velocity = .zero
        pet.orderOut(nil);hint.orderOut(nil);home?.orderOut(nil)
        save()
    }
    @objc func restore(){
        seenInput=now;idle=0
        hidden=false;pet.setFrameOrigin(fit(pet.frame.origin))
        render();pet.orderFrontRegardless();placeBubble()
    }
    @objc func openFromMenu(){restore();showHome()}
    func press(){
        seenInput=now;idle=0
        home?.orderOut(nil)
        velocity = .zero
        drag=Drag(cursor:NSEvent.mouseLocation,origin:pet.frame.origin,start:now)
    }
    func move(){
        guard var d=drag else{return}
        let newPoint=d.location(NSEvent.mouseLocation,at:now)
        drag=d
        if let p=newPoint {pet.setFrameOrigin(p);hint.orderOut(nil)}
    }
    func release(head:Bool) {
        move()
        guard let d=drag else{return}
        drag=nil
        if d.moved {
            let p=NSEvent.mouseLocation
            let screen=NSScreen.screens.first(where:{$0.frame.contains(p)})?.visibleFrame
            pet.setFrameOrigin(fit(pet.frame.origin,in:screen))
            if allowThrow {velocity=d.fling(p,at:now)}
            saveLocation();placeBubble()
        }else {act("tap",now-d.start>0.65 ? "long":head ? "head":"body")}
    }
    func act(_ cmd:String,_ value:String=""){
        seenInput=now;idle=0
        engine.act(cmd,value,at:now)
        save();render()
        updateHome()
    }
    private func advance(_ dt: CGFloat,_ direction:Int){
        guard drag == nil, home?.isVisible != true, !hidden else{return}
        let bounds=pet.screen?.visibleFrame ?? mainBounds
        var p=pet.frame.origin
        if velocity != .zero {
            velocity.y -= 1800*dt
            p.x += velocity.x*dt;p.y += velocity.y*dt
            if p.x<=bounds.minX || p.x+pet.frame.width>=bounds.maxX {velocity.x *= -0.42}
            if p.y+pet.frame.height>=bounds.maxY {velocity.y = -abs(velocity.y)*0.42}
            if p.y<=bounds.minY {
                velocity.y=abs(velocity.y)*0.32;velocity.x *= 0.74
                if velocity.y<80 {velocity = .zero}
            }
        }else if direction != 0 {
            let dx=CGFloat(direction)*walkSign*42*dt
            p.x += dx
            if p.x<bounds.minX || p.x+pet.frame.width>bounds.maxX {walkSign *= -1}
        }else{return}
        pet.setFrameOrigin(fit(p,in:bounds))
        placeBubble()
    }
    func placeBubble(){
        if lastSay.isEmpty || hidden || drag?.moved==true {hint.orderOut(nil);return}
        let area=pet.screen?.visibleFrame ?? mainBounds
        var y=pet.frame.maxY+3
        if y+hint.frame.height>area.maxY {y=pet.frame.minY-hint.frame.height-4}
        hint.setFrameOrigin(NSPoint(x:clamp(pet.frame.midX-hint.frame.width/2,area.minX,area.maxX-hint.frame.width),
                                    y:clamp(y,area.minY,area.maxY-hint.frame.height)))
        if !hint.isVisible {hint.orderFrontRegardless()}
    }
    @objc func render(){
        let time=now,dt=CGFloat(min(0.05,max(0,time-lastTick)))
        lastTick=time
        if time-lastIdle>1 || time<lastIdle {
            lastIdle=time
            let events: [CGEventType] = [.mouseMoved,.leftMouseDown,.rightMouseDown,.keyDown,.scrollWheel,.leftMouseDragged]
            let elapsed=events.map { CGEventSource.secondsSinceLastEventType(.combinedSessionState,eventType:$0) }.min() ?? 0
            idle=elapsed.isFinite ? min(elapsed,max(0,time-seenInput)) : -1
        }
        let frame=engine.frame(at:time,inactive:hidden ? -1:idle,blocked:drag != nil || home?.isVisible==true,
            lift:drag?.moved==true ? max(0,time-(drag?.start ?? time)) : -1)
        if !smoke && time>=nextUpdatePoll {
            nextUpdatePoll=time+20
            if frame["checkDue"] as? Bool == true {checkForUpdates(manual:false)}
        }
        if engine.shouldSave && (time-lastSave>2 || time<lastSave){save()}
        if !hidden && drag==nil && time-lastSave>30{saveLocation();lastSave=time}
        guard let id=frame["id"] as? String,let index=frame["index"] as? Int else{return}
        allowThrow=frame["fling"] as? Bool ?? false
        let level:NSWindow.Level=(frame["pin"] as? Bool ?? true) ? .floating:.normal
        if pet.level != level{pet.level=level;hint.level=level}
        let zoom=frame["zoom"] as? Int ?? 1
        if zoom != lastZoom && (0...2).contains(zoom){
            let w:CGFloat=[112,154,204][zoom],p=pet.frame
            pet.setContentSize(NSSize(width:w,height:w*208/192))
            pet.setFrameOrigin(fit(NSPoint(x:p.midX-w/2,y:p.minY)))
            lastZoom=zoom;placeBubble()
        }
        let page=frame["page"] as? Int ?? -1
        if page>=0 {showHome(page)}
        if home?.isVisible==true && (time-lastUI>0.35 || time<lastUI){lastUI=time;updateHome()}
        if hidden{return}
        advance(dt,frame["direction"] as? Int ?? 0)
        let k=id+"-"+String(index)
        if k != previous {
            do {body.image=try engine.frames.image(id,index);previous=k;changed+=1}
            catch {if smoke {failSmoke(error.localizedDescription)}}
        }
        let message=saveError ? "这次没能保存，请检查本机存储空间。" : frame["message"] as? String ?? ""
        if message != lastSay {
            lastSay=message
            if !message.isEmpty {hint.setContentSize(bubble.set(message))}
            placeBubble()
        }
    }

    func showHome(_ page:Int=0) {
        if drag != nil{return}
        seenInput=now;idle=0
        _=engine.frame(at:now,inactive:0,blocked:false,lift:-1)
        velocity = .zero
        currentPage=page
        if home==nil {
            let configuration=WKWebViewConfiguration()
            configuration.websiteDataStore = .nonPersistent()
            configuration.userContentController.add(self,name:"lulu")
            let webView=WKWebView(frame:.zero,configuration:configuration)
            webView.navigationDelegate=self
            webView.allowsBackForwardNavigationGestures=false
            webView.autoresizingMask=[.width,.height]
            let window=NSWindow(contentRect:NSRect(x:0,y:0,width:402,height:632),
                                styleMask:[.titled,.closable],backing:.buffered,defer:false)
            window.isReleasedWhenClosed=false
            window.title="噜噜陪你"
            window.titlebarAppearsTransparent=true
            window.titleVisibility = .hidden
            window.backgroundColor=NSColor(srgbRed:1,green:0.988,blue:0.957,alpha:1)
            window.level = .floating;window.delegate=self
            window.collectionBehavior=[.moveToActiveSpace,.fullScreenAuxiliary]
            window.contentView=webView
            home=window;web=webView
            webView.loadFileURL(resources.appendingPathComponent("home.html"),allowingReadAccessTo:resources)
        }
        guard let window=home else{return}
        let screen=pet.screen?.visibleFrame ?? mainBounds
        // Account for the title bar explicitly. WebKit gets the requested content height.
        let chrome=window.frame.height-window.contentLayoutRect.height
        let w=min(402,screen.width-14), h=min(680+chrome,screen.height-20)
        let x=pet.frame.maxX+w+10<screen.maxX ? pet.frame.maxX+6 : pet.frame.minX-w-6
        window.setFrame(NSRect(x:clamp(x,screen.minX+6,screen.maxX-w-6),
            y:clamp(pet.frame.minY,screen.minY+6,screen.maxY-h-6),width:w,height:h),display:true)
        NSApp.activate(ignoringOtherApps:true)
        window.makeKeyAndOrderFront(nil)
        updateHome(page,initial:true)
    }
    func windowWillClose(_ notification: Notification) {save()}
    func webView(_ webView:WKWebView,decidePolicyFor action:WKNavigationAction,decisionHandler:@escaping (WKNavigationActionPolicy)->Void){
        let url=action.request.url
        decisionHandler(url?.isFileURL==true && url?.standardizedFileURL==resources.appendingPathComponent("home.html").standardizedFileURL ? .allow:.cancel)
    }
    func webViewWebContentProcessDidTerminate(_ webView:WKWebView){
        ready=false;lastModel=""
        webView.loadFileURL(resources.appendingPathComponent("home.html"),allowingReadAccessTo:resources)
    }
    func userContentController(_ userContentController:WKUserContentController,didReceive message:WKScriptMessage){
        guard message.name=="lulu",message.frameInfo.isMainFrame,
              let data=message.body as? [String:String],let cmd=data["cmd"] else{return}
        let val=data["value"] ?? ""
        switch cmd{
        case "ready":
            ready=true;updateHome(currentPage,initial:true)
            if smoke{DispatchQueue.main.asyncAfter(deadline:.now()+0.4){self.smokeNext()}}
        case "quit":quit()
        case "hide":tuck()
        case "close":home?.orderOut(nil)
        case "reset":resetPosition()
        case "checkNow": checkForUpdates(manual:true)
        case "checking","checked": break // Internal events are never accepted from web content.
        case "openVersion":
            guard !smoke else{return}
            let data=Data(engine.panelData().utf8)
            let model=try? JSONSerialization.jsonObject(with:data) as? [String:Any]
            let version=(model?["s"] as? [String:Any])?["macVersion"] as? String ?? ""
            NSWorkspace.shared.open(MacReleases.page(MacReleases.newer(version) ? version:MacReleases.current))
        default:
            let dismiss=["play","plant","feed","random","sleep","wake","find","tired","stuck"].contains(cmd)
            if dismiss{home?.orderOut(nil)}
            act(cmd,val)
        }
    }
    func updateHome(_ page:Int = -1,initial:Bool=false){
        guard ready,home?.isVisible==true else{return}
        let data=engine.panelData()
        if page<0 && data==lastModel{return}
        lastModel=data
        let payload=[data,String(page),initial ? engine.frames.catalog:"null",initial ? engine.notice:""]
        web?.callAsyncJavaScript("window.receive(JSON.parse(model), Number(page), JSON.parse(library), notice)",
           arguments:["model":payload[0],"page":payload[1],"library":payload[2],"notice":payload[3]],
           in:nil,in:.page,completionHandler:{[weak self] result in
             if case .failure(let error)=result,self?.smoke==true{self?.failSmoke(error.localizedDescription)}
           })
    }
    func failSmoke(_ reason:String){
        fputs("UI smoke failed: \(reason)\n",stderr)
        exit(1)
    }
    func smokeNext(){
        guard let view=web,let window=home,window.isVisible,pet.isVisible,body.image != nil else {failSmoke("missing window");return}
        let pages=[0,1,2,3,4,2,5,6]
        if testStep==pages.count {
            guard !pet.isOpaque, !pet.hasShadow, pet.frame.width==154, body.bounds.width>100,
                  status.button?.image != nil, status.menu != nil, body.window===pet else {
                failSmoke("transparent pet and menu");return
            }
            let original=pet.frame.origin
            act("zoom","2")
            guard pet.frame.width==204 && body.bounds.width==204 else{failSmoke("resize");return}
            act("zoom","1")
            pet.setFrameOrigin(fit(original))
            act("tap","long")
            guard previous.hasPrefix("arms-") else{failSmoke("long press");return}
            act("focus","一起写字")
            act("pause")
            guard engine.panelData().contains("已暂停") else{failSmoke("pause from window");return}
            act("stop")
            tuck()
            guard !pet.isVisible else {failSmoke("hide");return}
            restore()
            guard pet.isVisible,changed>8,!saveError else {failSmoke("restore or render");return}
            print("PASS: macOS native window, menu, five tabs, handbook, updates, WebKit thumbnails, hide/restore, \(changed) updates")
            NSApp.terminate(nil);return
        }
        let p=pages[testStep];updateHome(p)
        DispatchQueue.main.asyncAfter(deadline:.now()+0.26){
            if self.testStep==5 {view.evaluateJavaScript("document.querySelector('[data-value=\"3\"][data-act=\"group\"]').click()")}
            DispatchQueue.main.asyncAfter(deadline:.now()+0.24){
                let js="""
                (\(p) === 5 ? (document.querySelector('#demo')?.width>0 && window.guideReady===true) :
                 \(p) === 6 ? !!document.querySelector('[data-act=checkNow]') :
                 document.querySelector('nav .selected')?.dataset.value === '\(p)') &&
                document.querySelector('main').textContent.length>8 &&
                [...document.images].every(x=>x.complete && x.naturalWidth>0) &&
                (!document.querySelector('[data-act=random]') ||
                  document.querySelector('[data-act=random]').getBoundingClientRect().bottom<=document.querySelector('main').getBoundingClientRect().bottom+1) &&
                (!document.querySelector('.actions') || document.querySelectorAll('.actions img').length>=9)
                """
                view.evaluateJavaScript(js){ok,error in
                    guard (ok as? Bool)==true else {self.failSmoke(error?.localizedDescription ?? "page \(p)");return}
                    view.takeSnapshot(with:nil){image,error in
                        guard let image=image,let raw=image.tiffRepresentation,let rep=NSBitmapImageRep(data:raw),
                              let png=rep.representation(using:.png,properties:[:]) else{self.failSmoke("snapshot");return}
                        do {try png.write(to:self.storage.appendingPathComponent("page\(self.testStep).png"))}
                        catch {self.failSmoke("write snapshot");return}
                        self.testStep+=1;self.smokeNext()
                    }
                }
            }
        }
    }
}

@main
struct LuluApp {
    static func main(){
        let args=CommandLine.arguments
        let test=args.count==3 && args[1]=="--test"
        let smoke=args.count==3 && args[1]=="--ui-test"
        do{
            if args.count==2 && args[1]=="--check-mac-feed" {try MacReleases.verifyFeed();return}
            guard let resources=Bundle.main.resourceURL else {throw LuluError.message("找不到动画资源。")}
            let store:URL
            if test||smoke{
                store=URL(fileURLWithPath:args[2],isDirectory:true)
                guard !FileManager.default.fileExists(atPath:store.path) else{throw LuluError.message("测试需要全新的目录。")}
            }else{
                guard !args.contains("--test") && !args.contains("--ui-test") else{exit(2)}
                let folder=try FileManager.default.url(for:.applicationSupportDirectory,in:.userDomainMask,appropriateFor:nil,create:true)
                store=folder.appendingPathComponent("LuluDay",isDirectory:true)
            }
            if test{
                try MacReleases.verify()
                try Engine.verify(resources:resources,storage:store)
                var d=Drag(cursor:NSPoint(x:100,y:100),origin:NSPoint(x:21,y:42),start:0)
                guard d.location(NSPoint(x:102,y:102),at:0.02)==nil else {exit(1)}
                for i in 1...180 {
                    let x=CGFloat(i)*12
                    guard d.location(NSPoint(x:100+x,y:100),at:Double(i)*0.016)==NSPoint(x:21+x,y:42) else {exit(1)}
                }
                print("PASS: 180 drag positions, sub-threshold jitter ignored")
                return
            }
            let app=NSApplication.shared
            app.setActivationPolicy(.accessory)
            let engine=try Engine(resources:resources,storage:store,now:Date().timeIntervalSince1970)
            let companion=Companion(engine:engine,resources:resources,storage:store,smoke:smoke)
            app.delegate=companion
            withExtendedLifetime(companion){app.run()}
        }catch{
            if test||smoke||args.contains("--check-mac-feed") {fputs("FAIL: \(error.localizedDescription)\n",stderr);exit(1)}
            _=NSApplication.shared
            NSAlert(error:error).runModal()
            exit(1)
        }
    }
}
