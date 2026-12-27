$ErrorActionPreference = "Stop"
$dir = Join-Path $env:LOCALAPPDATA "Nexora"

dotnet publish "$PSScriptRoot\Nexora.csproj" -c Release -r win-x64 --self-contained false `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $dir
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

$exe = Join-Path $dir "nexora.exe"
$imageExt = "jpg","jpeg","png","webp","heic"
$videoExt = "mp4","mkv","mov","avi","webm"
$audioExt = "mp3","wav","flac","m4a","ogg","aac"
$officeExt = "doc","docx","xls","xlsx","ppt","pptx"

& "$PSScriptRoot\clean.ps1"

function Add-Menu($extensions, $key, $title, $items) {
    foreach ($e in $extensions) {
        $root = "HKCU:\Software\Classes\SystemFileAssociations\.$e\shell\$key"
        New-Item $root -Force | Out-Null
        Set-ItemProperty $root -Name "MUIVerb" -Value $title
        Set-ItemProperty $root -Name "SubCommands" -Value ""
        $order = 0
        foreach ($command in $items.Keys) {
            $order++
            $item = "$root\shell\{0:D2}{1}" -f $order, $command
            New-Item "$item\command" -Force | Out-Null
            Set-ItemProperty $item -Name "MUIVerb" -Value $items[$command]
            Set-ItemProperty $item -Name "MultiSelectModel" -Value "Player"
            Set-ItemProperty "$item\command" -Name "(default)" -Value "`"$exe`" $command `"%1`""
        }
    }
}

Add-Menu $imageExt "Nexora1" "NEXORA Convert" ([ordered]@{ jpg="JPG"; png="PNG"; webp="WebP"; avif="AVIF"; tiff="TIFF"; bmp="BMP"; ico="ICO"; topdf="One PDF" })
Add-Menu $imageExt "Nexora2" "NEXORA Edit" ([ordered]@{ half="Resize to 50%"; p75="Resize to 75%"; p25="Resize to 25%"; rotl="Rotate left"; rotr="Rotate right"; mirror="Mirror"; gray="Black and white"; noexif="Remove EXIF"; nogps="Remove location data"; custom="Custom settings..." })

$ffmpeg = (Get-Command ffmpeg -ErrorAction SilentlyContinue) -or
    (Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Links\ffmpeg.exe", "$env:LOCALAPPDATA\Microsoft\WinGet\Packages\Gyan.FFmpeg*\*\bin\ffmpeg.exe" -ErrorAction SilentlyContinue)
if ($ffmpeg) {
    Add-Menu $videoExt "Nexora1" "NEXORA Convert" ([ordered]@{ mp4="MP4"; mkv="MKV"; webm="WebM"; avi="AVI"; gif="GIF"; mp3="MP3 (audio only)" })
    Add-Menu $videoExt "Nexora2" "NEXORA Edit" ([ordered]@{ compress="Compress video"; mute="Remove audio"; vrot="Rotate 90°"; frame="Save first frame"; fast="2x speed" })
    Add-Menu $audioExt "Nexora1" "NEXORA Convert" ([ordered]@{ mp3="MP3"; wav="WAV"; flac="FLAC"; m4a="M4A"; aac="AAC"; ogg="OGG" })
    Add-Menu $audioExt "Nexora2" "NEXORA Edit" ([ordered]@{ mp3128="MP3 128 kbps"; mp3320="MP3 320 kbps"; normalize="Normalize volume" })
} else { Write-Host "Video/audio menu skipped: FFmpeg not found." }

$office = (Test-Path "$env:ProgramFiles\LibreOffice\program\soffice.exe") -or (Test-Path "${env:ProgramFiles(x86)}\LibreOffice\program\soffice.exe")
if ($office) { Add-Menu $officeExt "Nexora1" "NEXORA Convert" ([ordered]@{ pdf="PDF" }) }
else { Write-Host "Office menu skipped: LibreOffice not found." }

Write-Host "Installed. Right-click a file > Show more options"
