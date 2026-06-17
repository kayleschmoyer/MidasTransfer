# MidasTransfer

MidasTransfer is a Windows desktop application for transferring XML files to an SFTP server on demand or automatically at a scheduled nightly time.

## Features

- Professional Windows Forms interface using the Group Brand Color Palette:
  - `#ED017F`
  - `#F2F3EF`
  - `#FFFFFF`
  - `#333333`
  - `#C40170`
- Defaults the XML source folder to `C:\HighwayData`.
- Persists the selected XML folder, SFTP host, port, username, password, remote folder, scheduled transfer time, and Save-folder retention period.
- Protects the stored password with Windows DPAPI for the current Windows user.
- Sends top-level `*.xml` files from the configured folder to the configured SFTP destination.
- Moves successfully transferred files into `C:\HighwayData\Save` (or the selected folder's `Save` subfolder) so they are not resent.
- Removes saved XML files after the configured retention period.
- Writes detailed logs to `MidasTransfer.log` inside the selected XML folder.
- Supports manual transfers with the **Send XML Files Now** button.

## Build

This application targets Windows and requires the .NET 8 SDK.

```powershell
dotnet restore
dotnet build -c Release
```

## Run

```powershell
dotnet run -c Release
```

## Publish a Windows executable

```powershell
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```
