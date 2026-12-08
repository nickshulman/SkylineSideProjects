# NuGet feed

ProteoWizard packages that are not on nuget.org yet, for the projects here and in other repositories
(SkylightSharp). It holds ProteoWizard.SkylineAlgorithms, built from a ProteoWizard checkout, and
ProteoWizard.Prism (the Skyline-PRISM library), built from a skyline-prism checkout with
`dotnet/build/Pack-PrismPackage.ps1`.

To use it, add this source to `NuGet.config`, mapped to `ProteoWizard.*`:

```xml
<add key="SkylineSideProjects" value="https://raw.githubusercontent.com/nickshulman/SkylineSideProjects/main/nuget/index.json" />
```

It is a static NuGet v3 feed: `index.json` points restore at `flatcontainer/`, which has a list of
versions for each package and the packages themselves.

To add a package, build it (`pwiz_tools\Skyline\build.bat` puts it in `pwiz_tools\Skyline\bin\nuget`),
then add it and push:

```
pwsh -File nuget/Add-Package.ps1 <path to the .nupkg>
```

A version that is already here is never replaced, because anyone who restored it keeps the old copy
in their NuGet cache. Build the package again with a new version instead.
