# NEXORA

Right-click file converter for Windows. No main window, no background app. Originals are never overwritten.

## Features

| Files | Convert | Edit |
|---|---|---|
| Images (JPG, PNG, WebP, HEIC) | JPG, PNG, WebP, AVIF, TIFF, BMP, ICO, one PDF | resize, rotate, mirror, black and white, remove EXIF or location, custom size |
| Video (MP4, MKV, MOV, AVI, WebM) | MP4, MKV, WebM, AVI, GIF, MP3 | compress, remove audio, rotate, save first frame, 2x speed |
| Audio (MP3, WAV, FLAC, M4A, OGG, AAC) | MP3, WAV, FLAC, M4A, AAC, OGG | MP3 128/320 kbps, normalize volume |
| Word, Excel, PowerPoint | PDF | |

## Requirements

- Windows 10 or 11 (x64)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Video and audio: `winget install Gyan.FFmpeg`
- Office to PDF: `winget install TheDocumentFoundation.LibreOffice`

## Install

Double-click `setup.bat`. Then right-click a file (on Windows 11: **Show more options**) and pick **NEXORA Convert** or **NEXORA Edit**.

To remove it:

    powershell -ExecutionPolicy Bypass -File .\uninstall.ps1

## Built with

C#, .NET 10, WPF, [Magick.NET](https://github.com/dlemstra/Magick.NET), FFmpeg, LibreOffice.

## License

[MIT](LICENSE). Third-party tools keep their own licenses.
