# AJ GRIDS | User guide

[Arabic guide](Guide-AR.md) · [Download installer v2.0.1](https://github.com/Abduljalil2020/Abduljalil-Grids-DWG/releases/download/v2.0.1/AJ-GRIDS-v2.0.1-Setup.exe)

## Changes in v2.0.1

- A DWG with INSUNITS 4 starts in millimetres. Verify a known distance before accepting a unit override.
- Choose **Clean DWG only** or **Revit + clean DWG**. Grid lines inherit red (ACI 1) from **Axes**. Enable bubbles, names and dimensions as needed. These use GRID-BUBBLE, GRID-TEXT and GRID-DIM. Use a colour plot style to preserve red in PDF.
- For a 1,000× oversize import, open a plan in a copy and verify units and placement. Compare first. Then disable comparison, enable **Update matched straight grids** and review the confirmation. Select at least two matching straight grids with the same scaling error about the internal origin. Pinned and grouped grids remain protected. Check dependent elements after correction.
- New sheets use 3.25 mm dimension text. Where supported, the viewport title line is sized after scaling and capped at 145 mm.

## Review a drawing in v2.0.1

You can use a foundation plan with other geometry. Keep the grid labels in matching circles at both ends. Auto Detect groups intersecting axes and can combine axes from separate layers. If several plans appear, compare their coordinates and overall dimensions with the DWG. Hover over **Source / parts** to check the original layer.

Set the group, unit and placement before editing names. Changing any of these resets your edits. Switching language keeps them. In Arabic, the table reads right to left and the drawing keeps its original orientation.

**Example** — If the preview finds 20 grids and grid 2 is orange, only 19 are selected. Check the missing segment in CAD. If a straight connection is correct, tick grid 2 and confirm the gap warning. Otherwise leave it unchecked and correct the DWG before importing it.

## Install or update

1. Close Revit. If you have an earlier standalone version, follow the removal steps below first. The installer preserves existing installations.
2. Run `AJ-GRIDS-v2.0.1-Setup.exe`. The installer is unsigned. Verify the download against [SHA256SUMS.txt](../SHA256SUMS.txt).
3. Select your Revit versions and click **Install selected**. Select a year manually if Revit is installed in a custom folder.

## Create grids

1. Open an editable project in Revit. Choose **Add-Ins → External Tools → AJ GRIDS v2.0.1** and select the DWG file.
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

## Output and review

1. Open **Layers**. Pick separate line, bubble and label layers. An empty list selection means all layers. Enable unnamed candidates only on dedicated grid layers. Verify inferred rows individually.
2. Choose units and drag a **Select area** rectangle across the desired axes in the displayed group. Gaps and inferred rows stay unchecked. **Rename** applies a prefix, start index and direction rule to selected rows. **Duplicates** checks full paths at the specified tolerance in millimetres.
3. In **Output & sheets**, use comparison first. Use the same placement as the existing model. A change in the drawing extents can move a centred group. Updates support translations of matching straight grids and unambiguous name changes. Resolve changes to curved or segmented paths manually. Check constraints and dependent elements on a copy.
4. For documentation, choose aligned ends, bubbles, dimensions and a new sheet. Automatic dimensions apply to parallel straight grids. Review scale, title block and closely spaced labels before printing.
5. Export a new DWG with optional labels and dimensions. Coordinates stay in the original drawing system. The DWG is saved independently of the Revit transaction. Cancelling Revit changes keeps the file.
6. **Check for Updates** contacts GitHub only on request. Compare the release with the version in the window title. The installer and standalone exporter use distinct versioned filenames.

### Grid bubbles and elevations

Open **Add-Ins → AJ GRIDS v2.0.1**, select a DWG and open **Output & sheets**. Choose **Revit only** or **Revit + clean DWG** for model changes.

| Control | Choices | Default |
|---|---|---|
| Plan bubbles | Keep bubbles, Both ends, Start, End, Hide both | Keep bubbles |
| Elevation bubbles | Keep bubbles, Both ends, Top, Bottom, Hide both | Both ends |
| DWG bubbles and names | Include or omit in the clean DWG | Include |

For a circle at each end of every grid, set both dropdowns to **Both ends**. Start and End follow the grid direction in plan. For a new sheet, select **Create grid plan and sheet** and enable dimensions and plan alignment as needed.

**Align grid ends in cardinal elevations** is on by default. Turn it off to leave elevations alone. When enabled, it aligns visible vertical segments in independent cardinal elevations. For a bent grid, one projected segment carries the labels. The other segments remain visible. Selecting **Keep bubbles** preserves head visibility and skips automatic scale and level-line adjustments.

The tool can change elevation scales to allow 15 mm between bubble centres on paper and extend level lines to leave at least 36 mm beyond the outer grids. It does not change level heights. Check the summary for restrictions and inspect sheets after scale changes, especially with custom heads or templates.

In plan, close bubbles are staggered outward. A segmented grid can contribute its parallel straight terminal segment on the dimensioned side. Check the opposite end separately.

Use **Uninstall AJ GRIDS** on the ribbon to remove the current Revit year's add-in. Confirm, save your work and close Revit. Setup remains in the local application cache.
