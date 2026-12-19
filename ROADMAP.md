# AJ GRIDS | Development roadmap

Historical planning notes for v2.0.0. See the [user guide](docs/Guide-EN.md) for released features and limitations.

## Current baseline

The Revit command reads model-space DWG geometry through AutoCAD Core Console, groups labelled grids, previews placement and names, and creates selected native grids after confirmation. The installer targets 2021–2027. Full in-host validation remains pending.

## 1 · Detection and selection

- Keep Auto Detect. Add Select Layers for grid lines, bubbles and labels independently, plus Select Area with a rectangle in the preview.
- Support one-ended labels, separate layers by direction, and unlabelled axes with proposed names. Flag inferred connections and uncertain matches before creation.
- Detect coincident and near-duplicate geometry. Allow configurable renaming and show the original-to-new mapping.

## 2 · Clean Grid DWG Export

- Offer Export DWG Only, Create Revit Grids Only, and Both in the Revit command. Share the reader and preview with a standalone Windows exporter that runs without Revit. AutoCAD Core Console remains a dependency until a different engine is validated.
- Write a new DWG without modifying the source. Preserve source units, coordinates, angles, bends and supported arcs. Keep Revit placement independent of DWG coordinates.
- Export only approved grids on GRID-LINE. Provide optional normalized bubbles and labels on GRID-BUBBLE and GRID-TEXT, and optional chain and overall dimensions on GRID-DIM. Allow a lines-only output.
- Reopen the export and compare counts, names, coordinates, spans and units. Test mixed foundation drawings, nested blocks, multiple plans, gaps and skewed grids. Check that no unrelated geometry or external references remain.

## 3 · Revit documentation and updates

- Add view-specific end alignment and bubble controls, automatic chain and overall dimensions, and grid sheet creation.
- Compare CAD with existing Revit grids. Preview additions, moves, renames and conflicts. Require explicit approval before updating existing grids. Check dependent dimensions and constraints.

## 4 · Distribution readiness

- Revit: add a ribbon panel and command, test supported releases, document prerequisites, prepare Autodesk submission assets.
- AutoCAD: proposed separate integration for in-product export, including a command and partial CUIX. A standalone exporter alone does not provide an AutoCAD command.
- Windows: evaluate Microsoft Store distribution of the standalone exporter. For direct EXE/MSI submission, plan trusted signing, silent setup, versioned HTTPS downloads, uninstall and upgrade tests.
- Store publication, paid services and publisher agreements require separate decisions.

## Product scope

- AJ GRIDS owns DWG grid extraction, grid creation, comparison and export.
- Abduljalil Levels DWG owns elevation extraction and level creation.
- Abduljalil Datum Manager owns formatting existing grids and levels across views, including manually created elements. Reuse formatting logic where appropriate without requiring another installation.

## Iteration 01 | Auto Detect

Implemented on the local development branch. Single-layer plans are grouped first. Remaining paired axes may form a group across layers when their paths intersect. The preview lists contributing layers and exposes the source layer per row. Curves use sampled chords for grouping only. Single-ended and unlabelled axes remain future work.

Run Tests/Detection.ps1 in PowerShell 7.6. The installer self-test covers packaging, not in-host operation. The next iteration is manual selection of line, bubble and label layers.
