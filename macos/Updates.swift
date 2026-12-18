import Foundation
import AppKit

// Mac and Windows publish independently. An older Mac file on a Windows release
// must never be mistaken for an upgrade. No download URL comes from the web view.
enum MacReleases {
    static let base = "https://github.com/Thriphenakob/LuluDay"
    static let endpoint = URL(string: "https://api.github.com/repos/Thriphenakob/LuluDay/releases?per_page=100")!
    static let file = "LuluDay-macOS-arm64.zip"
    static let current = Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "1.2.1"
    static func parts(_ value:String) -> [Int]? {
        let fields=value.split(separator:".",omittingEmptySubsequences:false)
        guard fields.count==3, fields.allSatisfy({ s in
            guard (1...5).contains(s.count), let i=Int(s), i>=0 else{return false}
            return String(i)==String(s)
        }) else{return nil}
        return fields.compactMap { Int($0) }
    }
    static func newer(_ v:String, than installed:String = current)->Bool {
        guard let a=parts(v),let b=parts(installed) else{return false}
        return b.lexicographicallyPrecedes(a)
    }
    static func page(_ version:String) -> URL {
        let target=parts(version) == nil ? current:version
        return URL(string:base+"/releases/tag/mac-v"+target)!
    }
    private struct Release:Decodable {
        let draft, prerelease:Bool
        let tag_name:String
        let assets:[Asset]
        struct Asset:Decodable {
            let name,state,browser_download_url:String
            let size:Int
        }
    }
    static func latest(_ data:Data) throws -> String {
        guard data.count<=4*1024*1024 else{throw URLError(.dataLengthExceedsMaximum)}
        var best=""
        for r in try JSONDecoder().decode([Release].self, from:data) {
            guard !r.draft && !r.prerelease && r.tag_name.hasPrefix("mac-v") else{continue}
            let v=String(r.tag_name.dropFirst(5))
            let expected=base+"/releases/download/"+r.tag_name+"/"+file
            guard parts(v) != nil, r.assets.contains(where:{
                $0.name==file && $0.state=="uploaded" && $0.size>0 && $0.browser_download_url==expected
            }) else{continue}
            if best.isEmpty || newer(v,than:best){best=v}
        }
        if best.isEmpty {throw URLError(.resourceUnavailable)}
        return best
    }
    static let mirror = URL(string:"https://raw.githubusercontent.com/Thriphenakob/LuluDay/main/docs/mac-latest.json")!

    // Both paths go through the same strict tag and attachment checks. Only retry once.
    static func fetch(_ finish:@escaping (String?)->Void){
        query(endpoint){ version in
            if let v=version {finish(v)} else {query(mirror,finish)}
        }
    }
    private static func query(_ url:URL, _ finish:@escaping (String?)->Void){
        let config=URLSessionConfiguration.ephemeral
        config.httpShouldSetCookies=false
        config.urlCredentialStorage=nil
        config.timeoutIntervalForRequest=12
        config.timeoutIntervalForResource=20
        let session=URLSession(configuration:config)
        var request=URLRequest(url:url,cachePolicy:.reloadIgnoringLocalCacheData)
        request.setValue("LuluDay-Mac/"+current,forHTTPHeaderField:"User-Agent")
        request.setValue(url==endpoint ? "application/vnd.github+json":"*/*",forHTTPHeaderField:"Accept")
        session.dataTask(with:request){data,response,error in
            defer{session.finishTasksAndInvalidate()}
            var result:String?
            if error==nil,let r=response as? HTTPURLResponse,r.statusCode==200,r.url==url,let data=data {
                result=try? latest(data)
            }
            let version=result
            DispatchQueue.main.async{finish(version)}
        }.resume()
    }
    // Explicit command-line check for release builds. Never loads a user's save.
    static func verifyFeed() throws {
        var feed:String?,backup:String?
        var completed=0
        fetch{feed=$0;completed+=1}
        query(mirror){backup=$0;completed+=1}
        let timeout=Date().addingTimeInterval(45)
        while completed<2 && timeout.timeIntervalSinceNow>0 {
            RunLoop.current.run(until:Date().addingTimeInterval(0.08))
        }
        guard let version=feed,let mirrored=backup,parts(version) != nil,parts(mirrored) != nil else{
            throw LuluError.message("Public Mac update endpoints are unavailable.")
        }
        print("PASS: public Mac release v"+version+", fallback v"+mirrored)
    }
    static func verify() throws {
        func release(_ tag:String, _ prerelease:Bool=false, _ draft:Bool=false, _ name:String=file, _ host:String=base)->[String:Any]{
            return ["tag_name":tag,"prerelease":prerelease,"draft":draft,"assets":[
                ["name":name,"state":"uploaded","size":21,"browser_download_url":host+"/releases/download/"+tag+"/"+name] as [String:Any]
            ]]
        }
        let wrong=[release("v8.8.8"),release("mac-v8.0.0",true),release("mac-v7.0.0",false,true),
                   release("mac-v6.0.0",false,false,"LuluDay.exe"),release("mac-v5.0.0",false,false,file,"https://invalid.invalid"),
                   release("mac-v9.0.0/other"),release("mac-v2.3.0-beta")]
        let invalid=try JSONSerialization.data(withJSONObject:wrong)
        let valid=try JSONSerialization.data(withJSONObject:wrong+[release("mac-v1.10.0"),release("mac-v1.3.0")])
        guard current=="1.2.1",try latest(valid)=="1.10.0",(try? latest(invalid))==nil,
              !newer(current),newer("1.2.2"),!newer("1.1.0"),!newer("v1.4.0"),
              page("1.3.0").absoluteString==base+"/releases/tag/mac-v1.3.0",page("../outside")==page(current)
        else{throw LuluError.message("Mac update selection failed")}
        print("PASS: Mac-only release selection, version order, exact asset and browser destination")
    }
}

extension Companion {
    @objc func openGuide(){restore();showHome(5)}
    @objc func checkFromMenu(){restore();showHome(6);checkForUpdates(manual:true)}
    func checkForUpdates(manual:Bool){
        guard !smoke,!checking,now>=manualAfter else{return}
        let t=now
        manualAfter=t+15
        checking=true
        engine.act("checking",manual ? "manual":"auto",at:t)
        save();updateHome()
        MacReleases.fetch{[weak self] result in
            guard let owner=self else{return}
            owner.checking=false
            owner.engine.act("checked",result ?? "",at:owner.now)
            owner.save();owner.updateHome()
        }
    }
}
