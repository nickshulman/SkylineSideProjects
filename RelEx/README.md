# RelEx

A look-alike, in the browser, of RelEx: the Visual Basic 6 program from MacCoss et al.,
"A Correlation Algorithm for the Automated Quantitative Analysis of Shotgun Proteomics Data",
*Anal. Chem.* 2003, 75, 6912-6921. It is a demonstration of the
`ProteoWizard.SkylineAlgorithms` NuGet package running in Blazor WebAssembly.

RelEx found a peptide's ratio to its isotope-labeled standard by plotting one chromatogram
against the other over the peak and fitting a line: the slope is the background-subtracted
ratio and the correlation coefficient says how alike the peaks are. That calculation is
`IonCurrentRatioCalculator` and `ChromatogramCorrelation` in the package; reading Skyline
results (.skyd) is its `SkydFile`. This project is only the user interface.

## What it does

* **Peptides**: the chromatograms (sample blue, reference red) with the peak in yellow, the
  correlation plot, and the ratio and r. Drag across the chromatograms to choose the peak by
  hand. The parameters are smoothing, the peak threshold, how far to shift the chromatograms
  against each other (for deuterium labels, which elute early) and the lowest r that gives a
  ratio.
* **Proteins**: each protein's mean ratio after removing outliers with Dixon's Q-test,
  optionally normalized to the median peptide ratio, colored on the paper's Figure 8 scale.
* **File > Open Chromatograms**: a tab-delimited file. A line `P <tab> peptide <tab> protein
  <tab> MS/MS scan` starts each pair; each line after it is `scan <tab> sample <tab> reference`.
* **File > Open Skyline Results**: a .skyd file from a document with light and heavy
  precursors. A .skyd file does not record labels, and older ones not even peptides, so
  precursors (of the same peptide, when known) are paired in order of m/z when they are 0.9
  to 20 apart, the lighter as the sample and the heavier as the reference. `?skyd=<url>` opens
  one from the web, if its server allows it.
* The example data is simulated.

## Building

`ProteoWizard.SkylineAlgorithms` comes from `NuGet.config`: nuget.org once it is published, and
until then the local feed that a Skyline build fills (`pwiz_tools\Skyline\bin\nuget` in a pwiz
checkout; fix the path in `NuGet.config` to point at yours).

    pwsh -File Publish-RelEx.ps1

writes the site to `publish\wwwroot`. Copy its contents to the web server. The server needs to
serve `.wasm` files as `application/wasm`; the `.br` and `.gz` copies are optional.

To run it locally, `dotnet run` and open the address it prints.
