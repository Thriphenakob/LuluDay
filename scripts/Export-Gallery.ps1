[CmdletBinding()]
param([switch]$SkipBuild)

$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    if (!$SkipBuild) { & '.\Build.ps1' -Demo }
    $shots = [ordered]@{
        grin      = 'FFF1D7'
        desk      = 'E4F4EC'
        focusbird = 'E4F1FC'
        peek      = 'F3EBFB'
        melon     = 'FFE8E0'
        sleep     = 'FBF1D9'
        'own-cone-tap' = 'FFEDD9'
        'own-sulk-tap' = 'E3EEE8'
        'own-toys' = 'E4EBF9'
        pillow    = 'E5EAF8'
        droop     = 'E5F0E6'
        boat      = 'DFEFEA'
        card      = 'FFE9E5'
        bubble    = 'E4EDFC'
    }
    $names = @($shots.Keys)
    $poster = @{'own-cone-tap'=156; 'own-sulk-tap'=260; 'own-toys'=149}
    foreach ($line in Get-Content -LiteralPath 'assets/library.txt' -Encoding UTF8) {
        $parts = $line.Split('|')
        if ($parts.Count -ge 7) { $poster[$parts[0]] = [int]$parts[3] }
    }
    & '.\build\Show.exe' @names
    if ($LASTEXITCODE -ne 0) { throw 'Could not read embedded clips.' }
    $null = New-Item -ItemType Directory -Force -Path 'docs/motion'
    foreach ($name in $names) {
        $color = $shots[$name]
        # Use the in-app thumbnail as the first GIF frame for readers with autoplay off.
        # Move the lead-in to the end so each source frame still appears once per loop.
        $start = $poster[$name]
        $filter = "[0:v]split[a][b];[a]trim=start_frame=$start,setpts=PTS-STARTPTS[tail];" +
            "[b]trim=end_frame=$start,setpts=PTS-STARTPTS[head];" +
            "[tail][head]concat=n=2:v=1:a=0,settb=1/24,setpts=N,scale=176:-2:flags=lanczos,format=rgba[fg];" +
            "color=c=0x$($color):s=258x196:r=24,format=rgb24[bg];" +
            "[bg][fg]overlay=x=(W-w)/2:y=3:format=rgb:shortest=1,split[p][q];" +
            "[p]palettegen=max_colors=192:reserve_transparent=0[pal];" +
            "[q][pal]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle[out]"
        & ffmpeg.exe -nostdin -v error -y -f rawvideo -pixel_format bgra -video_size 192x208 -framerate 24 -i "build/preview/$name.raw" -filter_complex $filter -map '[out]' -loop 0 -map_metadata -1 "docs/motion/$name.gif"
        if ($LASTEXITCODE -ne 0) { throw "Could not export $name.gif" }
        Get-Item -LiteralPath "docs/motion/$name.gif" | Select-Object Name,Length
    }
}
finally {
    Pop-Location
}
