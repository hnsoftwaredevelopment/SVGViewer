# SVG Viewer — Snel overzicht

SVG Viewer laat je snel door de SVG-bestanden op je schijf bladeren, ze bekijken en
openen. De app is bewust eenvoudig; dit overzicht volstaat.

- **Schijf & mappen** — kies linksboven een schijf, of klik op de mapknop om
  alleen een gekozen map te scannen. Een eerder volledig gescande locatie staat
  ook na het opnieuw starten direct klaar. Wissel je binnen dezelfde sessie terug
  tijdens een scan, dan gaat die verder waar hij was gebleven. Klik daarna door de
  boomstructuur.
- **Waar staan SVG's?** — mappen mét SVG's zijn **blauw met een aantal**; mappen die
  er alleen naartoe leiden zijn blauw zónder aantal. Zet de filter op **Alleen SVG**
  om enkel de relevante mappen te tonen.
- **Voortgang** — onderaan zie je het aantal gescande mappen, SVG-mappen,
  gemiddelde scansnelheid en verstreken scantijd.
- **Bekijken** — selecteer een map om de previews te zien. Kies rechtsboven de
  weergavegrootte (grote / middelgrote / kleine iconen of details).
- **Vergroten** — **dubbelklik** op een SVG om 'm groot te bekijken in een apart
  venster; scrollen zoomt, slepen verschuift. Sluiten met de knop of **Esc**.
- **Openen & bewerken** — **rechtsklik** op een SVG voor: openen in je editor,
  "Openen met…", of tonen in de Verkenner.
- **Kopiëren, knippen & plakken** — kies via **rechtsklik** op een SVG *Kopiëren* of
  *Knippen*. Plak daarna met **rechtsklik → Plakken** op een map in de boom, óf in de
  lege ruimte van de geopende map. *Kopiëren* maakt een kopie; *knippen* verplaatst
  (het bestand blijft staan tot je het plakt). Werkt ook van en naar de Verkenner.
- **Slepen** — sleep een SVG naar een map in de boom om te **verplaatsen**; houd
  **Ctrl** ingedrukt om te **kopiëren**.
- **Hernoemen & verwijderen** — ook via **rechtsklik** op een SVG. Verwijderen gaat
  naar de prullenbak, met bevestiging.
- **Nieuwe map** — **rechtsklik** op een map in de boom en kies *Nieuwe map*.
- **Naar XAML converteren** — **rechtsklik** op een SVG (of een meervoudige selectie)
  → *Exporteren naar XAML* om er een `ResourceDictionary` van te maken voor een
  C#/WPF-resourcebibliotheek. Kies een van drie varianten:
    - **DrawingImage (met kleur)** — behoudt de kleuren; gebruik als `Source` van een `<Image>`.
    - **Geometry (monochroom)** — één effen vorm zonder kleur; gebruik als `Data` van een
      `<Path>` met je eigen `Fill`/`Foreground`, ideaal om met je thema mee te kleuren.
    - **DrawingBrush (vulling/achtergrond)** — dezelfde gekleurde tekening als een *brush*;
      gebruik als `Background`, `Fill` of `OpacityMask` op elk element.
  Meerkleurige iconen (bijv. vlaggen) worden in monochroom één massief silhouet — kies
  daarvoor DrawingImage of DrawingBrush.
- **Voorbeeld & XAML** — **rechtsklik → Voorbeeld & XAML…** toont het icoon in kleur én
  monochroom en laat de bijbehorende code zien (SVG, DrawingImage, Geometry of
  DrawingBrush), met een kopieerknop — zo controleer je een conversie zonder te exporteren.
- **Taal** — wissel tussen Nederlands, Engels en Duits via **Instellingen** (⚙).
- **Over** — versie en informatie vind je onder de **ℹ**-knop.
