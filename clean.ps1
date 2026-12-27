$all = "jpg","jpeg","png","webp","avif","tif","tiff","bmp","heic","mp4","mkv","mov","avi","webm","mp3","wav","flac","m4a","ogg","aac","doc","docx","odt","xls","xlsx","ods","ppt","pptx","odp","pdf"
foreach ($e in $all) {
    foreach ($key in "Nexora","Nexora1","Nexora2") {
        $path = "HKCU:\Software\Classes\SystemFileAssociations\.$e\shell\$key"
        if (Test-Path $path) { Remove-Item $path -Recurse -Force }
    }
}
