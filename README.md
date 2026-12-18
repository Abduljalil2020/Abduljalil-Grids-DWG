# Abduljalil Grids DWG

Create editable Revit grids from a DWG drawing. Preview the layout, check names and placement, then choose which grids to create.

**[Download v1.1.0 for Windows](https://github.com/Abduljalil2020/Abduljalil-Grids-DWG/releases/download/v1.1.0/Abduljalil-Grids-DWG-Setup.exe)** · [Verify SHA-256](SHA256SUMS.txt)

## What's new in v1.1.0

Review grids across layers, inspect gaps before connecting them and switch between English and right-to-left Arabic. Setup can remove the add-in for individual Revit versions. Close Revit and uninstall the previous version for the selected years before reinstalling.

## User guides

[English guide](docs/Guide-EN.md) · [Arabic guide](docs/Guide-AR.md)

## About

The add-in reads a temporary copy of your drawing with AutoCAD Core Console. It recognizes labelled grid lines and open polylines, including supported geometry inside nested blocks. You can review straight, curved and multi-segment grids without exploding blocks or preparing a CSV file.

## Requirements

- Windows x64 and an editable Revit project.
- Revit 2021–2027. One unsigned installer includes a separate build for each year.
- AutoCAD with Core Console installed in the standard Autodesk folder.

The installer has passed temporary installation and duplicate-installation checks for all seven targets. The preview and language switch were tested in Revit 2025. Other Revit versions still need in-app testing. Try a copy of your project first.

## Build from source

On Windows, use PowerShell 7.6 with .NET Framework 4.8 and .NET Desktop Runtimes 8 and 10. Run these commands from the repository root.

```powershell
./References.ps1
./Build.ps1
./Package.ps1
```

The build uses Nice3point API references from NuGet. The installer includes the add-in and its About page, without the reference assemblies.
