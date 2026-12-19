<img src="assets/AJ-GRIDS.png" width="110" alt="AJ GRIDS logo">

# AJ GRIDS

Create editable Revit grids from a DWG drawing. Preview the layout, check names and placement, then choose which grids to create.

**[Download for Windows · v2.0.1](https://github.com/Abduljalil2020/Abduljalil-Grids-DWG/releases/download/v2.0.1/AJ-GRIDS-v2.0.1-Setup.exe)** · [Verify SHA-256](SHA256SUMS.txt)

[Standalone DWG exporter · v2.0.1](https://github.com/Abduljalil2020/Abduljalil-Grids-DWG/releases/download/v2.0.1/AJ-GRIDS-v2.0.1-Exporter.exe)

## What's new in v2.0.1

Clean DWG exports now use red centre lines on the **Axes** layer. A millimetre DWG header preselects millimetres. The update workflow can repair matching straight grids imported at 1,000 times the intended size. New grid sheets use 3.25 mm dimension text and a shorter viewport title on supported versions.

Choose source layers, drag across a group to select grids, check duplicates and rename selected axes. Use **Output & sheets** to compare with Revit, update matching straight grids, generate a dimensioned sheet or export a clean DWG. The standalone exporter requires AutoCAD Core Console and the standard acadiso.dwt template.

In **Output & sheets**, choose **Both ends** for plan and elevation bubbles separately. Elevation alignment can adjust the view scale and extend level lines to leave space around the outer grids. Review the sheet and view scales before printing.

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
