# SVG Viewer — Quick reference

SVG Viewer lets you browse, preview and open the SVG files on your drive fast. The
app is deliberately simple; this overview is all you need.

- **Drive & folders** — pick a drive at the top left, or use the folder button to
  scan just a chosen folder. A previously completed location is immediately ready,
  even after restarting the app. Returning during a scan in the same session
  resumes where it stopped. Then click through the tree.
- **Where are the SVGs?** — folders that contain SVGs are **blue with a count**;
  folders that only lead to them are blue without a count. Set the filter to
  **SVG only** to show just the relevant folders.
- **Progress** — the bottom bar shows scanned folders, SVG folders, average scan
  speed and elapsed scan time.
- **Preview** — select a folder to see the previews. Choose the view size at the top
  right (large / medium / small icons, or details).
- **Zoom** — **double-click** an SVG to view it large in a separate window; scroll to
  zoom, drag to pan. Close with the button or **Esc**.
- **Open & edit** — **right-click** an SVG for: open in your editor, "Open with…", or
  show in Explorer.
- **Copy, cut & paste** — right-click an SVG and choose *Copy* or *Cut*. Then
  **right-click → Paste** on a folder in the tree, or in the empty area of the open
  folder. *Copy* makes a copy; *Cut* moves it (the file stays until you paste). Works
  to and from Explorer too.
- **Drag & drop** — drag an SVG onto a folder in the tree to **move** it; hold
  **Ctrl** to **copy**.
- **Rename & delete** — also via **right-click** on an SVG. Delete goes to the
  Recycle Bin, with confirmation.
- **New folder** — **right-click** a folder in the tree and choose *New folder*.
- **Convert to XAML** — **right-click** an SVG (or a multi-selection) → *Export to XAML*
  to turn it into a `ResourceDictionary` for a C#/WPF resource library. Pick one of three
  variants:
    - **DrawingImage (color)** — keeps the colors; use as the `Source` of an `<Image>`.
    - **Geometry (monochrome)** — one solid, colorless shape; use as the `Data` of a
      `<Path>` with your own `Fill`/`Foreground`, ideal for recoloring with your theme.
    - **DrawingBrush (fill/background)** — the same colored drawing as a *brush*; use as a
      `Background`, `Fill` or `OpacityMask` on any element.
  Multi-color icons (e.g. flags) become one solid silhouette in monochrome — use
  DrawingImage or DrawingBrush for those.
- **Preview & XAML** — **right-click → Preview & XAML…** shows the icon in color and
  monochrome and displays the matching code (SVG, DrawingImage, Geometry or DrawingBrush),
  with a copy button — so you can check a conversion without exporting.
- **Language** — switch between Dutch, English and German via **Settings** (⚙).
- **About** — version and info are under the **ℹ** button.
