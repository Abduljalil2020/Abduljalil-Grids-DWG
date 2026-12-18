# Abduljalil Grids DWG | User guide

[Arabic guide](Guide-AR.md) · [Download installer](https://github.com/Abduljalil2020/Abduljalil-Grids-DWG/releases/download/v1.1.0/Abduljalil-Grids-DWG-Setup.exe)

## Review a drawing in v1.1.0

You can use a foundation plan with other geometry. Keep the grid labels in matching circles at both ends. Auto Detect groups intersecting axes and can combine axes from separate layers. If several plans appear, compare their coordinates and overall dimensions with the DWG. Hover over **Source / parts** to check the original layer.

Set the group, unit and placement before editing names. Changing any of these resets your edits. Switching language keeps them. In Arabic, the table reads right to left and the drawing keeps its original orientation.

**Example** — If the preview finds 20 grids and grid 2 is orange, only 19 are selected. Check the missing segment in CAD. If a straight connection is correct, tick grid 2 and confirm the gap warning. Otherwise leave it unchecked and correct the DWG before importing it.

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

## Language and removal

Use the العربية / English switch in Setup or the grid preview. Switching languages preserves your grid choices and edited names. The About page remains in English. Orange gap rows start unchecked. Select a row only after verifying the proposed connection.

Close Revit, run the installer, select the years to remove, click **Uninstall selected** and confirm. Only the grid command, its registration and its About file are removed. The language preference is retained.
