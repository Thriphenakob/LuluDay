[CmdletBinding()]
param(
    [switch]$Pack,
    [switch]$Test,
    [switch]$Demo,
    [switch]$Bench,
    [switch]$Preview
)

$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $framework 'csc.exe'
    if (-not (Test-Path -LiteralPath $compiler)) {
        throw 'Use 64-bit Windows with .NET Framework 4.8 installed.'
    }
    $refs = @('PresentationCore', 'PresentationFramework', 'WindowsBase') |
        ForEach-Object { "/reference:$framework\WPF\$_.dll" }
    $options = @('/nologo', '/optimize+', '/utf8output', '/codepage:65001', '/platform:x64')
    $out = [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'build')).FullName

    # Reuse the packed frames when only C# behaviour or UI code has changed.
    $inputs = @('Pack.cs', 'library.txt') + @(
        foreach ($item in Get-Content -LiteralPath 'library.txt' -Encoding UTF8) {
            if ([string]::IsNullOrWhiteSpace($item) -or $item.StartsWith('#')) { continue }
            $id = ($item.Trim() -split '\|')[0]
            if ($id -cnotmatch '^[a-z][a-z0-9_-]*$') { throw "Invalid clip name: $id" }
            "clips/$id.webm"
        }
    )
    $fingerprint = (Get-FileHash -LiteralPath $inputs -Algorithm SHA256).Hash -join ','
    $stamp = 'build/pack.sha256'
    if ($Pack -or !(Test-Path 'build/video.pack') -or !(Test-Path 'build/lulu.ico') -or
        !(Test-Path $stamp) -or (Get-Content -LiteralPath $stamp -Raw).Trim() -ne $fingerprint) {
        $ffmpeg = (Get-Command ffmpeg.exe -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
        if (!(& $ffmpeg -hide_banner -decoders 2>&1 | Select-String 'libvpx-vp9')) {
            throw 'FFmpeg needs the libvpx-vp9 decoder for transparent video.'
        }
        & $compiler @options /out:build\Pack.exe Pack.cs
        if ($LASTEXITCODE -ne 0) { throw 'Could not compile Pack.cs' }
        & '.\build\Pack.exe'
        if ($LASTEXITCODE -ne 0) { throw 'Could not pack the video library' }
        & $ffmpeg -nostdin -loglevel error -y -vcodec libvpx-vp9 -i clips/wave.webm -vf "select='eq(n,44)',format=rgba,scale=128:128" -vframes 1 -vcodec png build/lulu.tmp.ico
        if ($LASTEXITCODE -ne 0 -or (Get-Item 'build/lulu.tmp.ico').Length -lt 100) {
            throw 'Could not extract the icon from wave.webm'
        }
        Move-Item -LiteralPath 'build/video.pack.tmp' -Destination 'build/video.pack' -Force
        Move-Item -LiteralPath 'build/lulu.tmp.ico' -Destination 'build/lulu.ico' -Force
        Set-Content -LiteralPath $stamp -Value $fingerprint -Encoding ASCII
    }

    $common = $options + @($refs) + @(
        '/reference:System.Xaml.dll', '/reference:System.Web.Extensions.dll',
        '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll',
        '/resource:build\video.pack,video.pack', '/resource:LICENSE,LICENSE', '/resource:dialogue.txt,dialogue.txt'
    )
    if ($Preview) { $common += '/define:PREVIEW' }
    $files = @('Life.cs','Together.cs','Art.cs','Desktop.cs','Panel.cs','Checks.cs','Rhythm.cs','Daily.cs','Updates.cs','DailyPanel.cs','DailyChecks.cs','Moments.cs','MomentIndex.cs','MomentChecks.cs','OwnLife.cs','OwnChecks.cs')
    $shared=Join-Path $PSScriptRoot 'kernel'
    $files+=@('Mind.cs','Court.cs','Games.cs','Feedback.cs','Paint.cs') | ForEach-Object { Join-Path $shared $_ }
    $files+=@('PlayDeck.cs','PlayBridge.cs','PlayTests.cs','House.cs','Dressing.cs','SuiteTests.cs','Pocket.cs','Pajamas.cs','PocketChecks.cs','PointerVisit.cs','VisitPanel.cs','VisitChecks.cs','Cuddle.cs','HandWalk.cs','Delivery.cs','HandTests.cs')
    $common+=@('/resource:Stage.xaml,Stage.xaml','/resource:cloth.bin,cloth.bin','/resource:cap.bin,cap.bin','/resource:cuff.png,cuff.png')
    if($Bench) {
        & $compiler @common /define:DRAGBENCH /target:exe /main:LuluLife.Bench /out:build\Bench.exe @files Bench.cs Reel.cs
        if($LASTEXITCODE -ne 0){throw 'Benchmark build failed'}
        & .\build\Bench.exe
        if($LASTEXITCODE -ne 0){throw 'Benchmark failed'}
        return
    }
    & $compiler @common /target:winexe /out:build\LuluDay.exe /win32icon:build\lulu.ico @files
    if ($LASTEXITCODE -ne 0) { throw 'App build failed. Close any running copy of build\LuluDay.exe.' }
    if ($Demo) {
        & $compiler @common /target:exe /main:LuluLife.Demo /out:build\Show.exe @files Demo.cs
        if ($LASTEXITCODE -ne 0) { throw 'Preview build failed' }
    }

    $exe = Join-Path $out 'LuluDay.exe'
    if ($Test) {
        $dir = Join-Path $out ('tests\' + [Guid]::NewGuid().ToString('N'))
        $process = Start-Process -FilePath $exe -ArgumentList @('--test', ('"' + $dir + '"')) -WindowStyle Hidden -Wait -PassThru
        if ($process.ExitCode -ne 0 -or !(Test-Path "$dir\passed.txt")) {
            if (Test-Path "$dir\failed.txt") { Get-Content "$dir\failed.txt" -Encoding UTF8 }
            throw "Test failed ($($process.ExitCode)). See $dir"
        }
        Get-Content "$dir\film.txt", "$dir\passed.txt" -Encoding UTF8
    }
    Get-Item -LiteralPath $exe | Select-Object FullName, Length
}
finally {
    Pop-Location
}
