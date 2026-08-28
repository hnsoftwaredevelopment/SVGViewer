# SVG Viewer — Kurzübersicht

Mit SVG Viewer durchsuchst, betrachtest und öffnest du die SVG-Dateien auf deinem
Laufwerk schnell. Die App ist bewusst einfach gehalten; diese Übersicht genügt.

- **Laufwerk & Ordner** — wähle oben links ein Laufwerk oder nutze die
  Ordnerschaltfläche, um nur einen gewählten Ordner zu scannen. Ein zuvor
  vollständig gescannter Standort ist auch nach einem Neustart sofort verfügbar.
  Bei einem Wechsel während eines Scans in derselben Sitzung wird dieser dort
  fortgesetzt. Klicke dich dann durch den Baum.
- **Wo sind die SVGs?** — Ordner mit SVGs sind **blau mit Anzahl**; Ordner, die nur
  dorthin führen, sind blau ohne Anzahl. Stelle den Filter auf **Nur SVG**, um nur
  die relevanten Ordner anzuzeigen.
- **Fortschritt** — die untere Leiste zeigt gescannte Ordner, SVG-Ordner,
  durchschnittliche Scangeschwindigkeit und vergangene Scanzeit.
- **Vorschau** — wähle einen Ordner, um die Vorschauen zu sehen. Wähle oben rechts
  die Ansichtsgröße (große / mittlere / kleine Symbole oder Details).
- **Vergrößern** — **Doppelklick** auf eine SVG, um sie groß in einem eigenen Fenster
  zu betrachten; Scrollen zoomt, Ziehen verschiebt. Schließen mit der Schaltfläche
  oder **Esc**.
- **Öffnen & bearbeiten** — **Rechtsklick** auf eine SVG für: im Editor öffnen,
  „Öffnen mit …“ oder im Explorer anzeigen.
- **Kopieren, Ausschneiden & Einfügen** — wähle per **Rechtsklick** auf eine SVG
  *Kopieren* oder *Ausschneiden*. Füge dann per **Rechtsklick → Einfügen** auf einen
  Ordner im Baum ein, oder in den leeren Bereich des geöffneten Ordners. *Kopieren*
  erstellt eine Kopie; *Ausschneiden* verschiebt (die Datei bleibt, bis du einfügst).
  Funktioniert auch von und zum Explorer.
- **Ziehen** — ziehe eine SVG auf einen Ordner im Baum, um sie zu **verschieben**;
  halte **Strg**, um zu **kopieren**.
- **Umbenennen & löschen** — ebenfalls per **Rechtsklick** auf eine SVG. Löschen
  wandert in den Papierkorb, mit Bestätigung.
- **Neuer Ordner** — **Rechtsklick** auf einen Ordner im Baum und *Neuer Ordner*
  wählen.
- **Nach XAML konvertieren** — **Rechtsklick** auf eine SVG (oder eine Mehrfachauswahl)
  → *Nach XAML exportieren*, um daraus ein `ResourceDictionary` für eine C#/WPF-
  Ressourcenbibliothek zu erstellen. Wähle eine von drei Varianten:
    - **DrawingImage (Farbe)** — behält die Farben; als `Source` eines `<Image>` verwenden.
    - **Geometry (monochrom)** — eine einzelne, farblose Vollform; als `Data` eines
      `<Path>` mit eigenem `Fill`/`Foreground` verwenden, ideal zum Umfärben mit dem Thema.
    - **DrawingBrush (Füllung/Hintergrund)** — dieselbe farbige Zeichnung als *Brush*;
      als `Background`, `Fill` oder `OpacityMask` auf jedem Element verwenden.
  Mehrfarbige Icons (z. B. Flaggen) werden in Monochrom zu einer massiven Silhouette —
  nimm dafür DrawingImage oder DrawingBrush.
- **Vorschau & XAML** — **Rechtsklick → Vorschau & XAML…** zeigt das Icon in Farbe und
  monochrom und den passenden Code (SVG, DrawingImage, Geometry oder DrawingBrush), mit
  Kopierschaltfläche — so prüfst du eine Konvertierung ohne Export.
- **Sprache** — wechsle zwischen Niederländisch, Englisch und Deutsch über die
  **Einstellungen** (⚙).
- **Über** — Version und Infos findest du unter der **ℹ**-Schaltfläche.
