# Maven repository

Java libraries that are not on Maven Central yet, for projects in other repositories (the LabKey
skylineprism module). It holds org.proteowizard:SkylinePrism, the Java binding for Skyline-PRISM
with its Windows and Linux x64 native libraries, built from a skyline-prism checkout.

To use it from Gradle, add the repository, limited to `org.proteowizard`:

```groovy
repositories {
    exclusiveContent {
        forRepository {
            maven { url = "https://raw.githubusercontent.com/nickshulman/SkylineSideProjects/main/maven" }
        }
        filter { includeGroup "org.proteowizard" }
    }
}
```

It is a static Maven repository: each version has its jar and POM with checksums, and
`maven-metadata.xml` lists the versions.

To add a version, publish the native library on Windows and on Linux from the same
ProteoWizard.Prism package (`Publish-SkylinePrismNative.ps1 -PackageVersion <version>`, see
`docs/native-library.md` in skyline-prism), then build the jar into this folder and push:

```
pwsh -File dotnet/src/SkylinePrism.Native/Publish-SkylinePrismJar.ps1 -WindowsLibrary <dll> -LinuxLibrary <so> -RepositoryDirectory <this folder> -Version <version>
```

Give the jar the version of the package it was built from, and add that package to `nuget/`.
A version that is already here is never replaced, because Maven and Gradle cache a version forever.
Publish a new version instead.
