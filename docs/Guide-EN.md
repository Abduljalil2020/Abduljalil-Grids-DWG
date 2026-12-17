# Abduljalil Grids DWG | User guide

[Arabic guide](Guide-AR.md) · [Download installer](https://github.com/Abduljalil2020/Abduljalil-Grids-DWG/raw/refs/heads/main/Abduljalil-Grids-DWG-Setup.exe)

## Install or update

1. Close Revit. If you have an earlier standalone version, follow the removal steps below first. The installer preserves existing installations.
2. Run `Abduljalil-Grids-DWG-Setup.exe`. The installer is unsigned. Verify the download against [SHA256SUMS.txt](../SHA256SUMS.txt).
3. Select your Revit versions and click **Install selected**. Select a year manually if Revit is installed in a custom folder.

## Create grids

1. Open an editable project in Revit. Choose **Add-Ins → External Tools → Abduljalil-Grids-DWG** and select the DWG file.
2. In **Grid group**, check the layer, grid count and extents to identify the right plan.
3. Set **DWG unit** to the actual drawing unit. For example, a known 6 m bay drawn as 6000 units needs **Millimetres**.
4. Under **Placement**, choose **Centre on internal origin** to center the group, or **Keep DWG coordinates** to preserve the source coordinates. Check alignment with any existing model elements.
5. Review **Revit name** and select the rows you want under **Use**. Rename or skip grids that conflict with existing names. Orange gaps indicate proposed straight connections. Check them against the drawing.
6. Click **Review in Revit**. Choose **Yes** to create the grids or **Cancel** to roll back. Check a known spacing in plan before saving.

## If no grids appear

Check that AutoCAD Core Console is in the standard Autodesk installation folder. Look for readable labels in circles at both ends of the axes. Closed polylines, splines and geometry tilted out of the XY plane are unsupported. Check dynamic or clipped blocks individually.

## Remove

Close Revit. Move both `AbduljalilGridsDWG.addin` and the `AbduljalilGridsDWG` folder out of `%APPDATA%\Autodesk\Revit\Addins\YYYY`. Replace YYYY with the Revit year. Keep the files as a backup.
