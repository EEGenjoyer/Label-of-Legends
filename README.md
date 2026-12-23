# NeuroTrain Standalone

**Label of Legends** turns labelled diagrams into interactive exercises for offline study.

Students can import a single-page PDF, PNG or JPEG, review detected labels and organise diagrams by subject. The Windows application opens each practice session in a browser. Each label has its own answer field, even when the same term appears twice.

## Example

A student revising neuron anatomy can hide the labels on a familiar diagram, type the names of the structures from memory and check each answer.

## Privacy

The library stays on the computer. Exported HTML contains the diagram and its answers. Check the contents and sharing permissions before distributing an exercise.

## Build on Windows

Use 64-bit Windows 10 or 11 with .NET Framework 4.8 and Windows PowerShell.
From the repository root, run:

~~~powershell
.\tools\build.ps1
& ".\build\Label of Legends\Label of Legends.exe"
~~~

The first build downloads Windows SDK contracts and PDFium from NuGet and verifies their SHA-256 checksums. Subsequent builds can use the local cache. Keep the output folder together. The executable needs its neighbouring files.

## Try the samples

The Samples folder opens with two animal-cell diagrams. Choose Options in the title bar (Alt+O) to switch between English and French or choose a default diagram zoom. These settings apply to new sessions. Diagram text remains in its original language.

Use Review to correct labels, then start a single exercise or drag both cards into the sidebar to combine them. Each session opens locally in your browser. OCR depends on installed Windows recognition languages and currently prefers French. Check accents and multi-line labels. Transparent images may need a white background.

## Credits and storage

See [sample credits](Samples/CREDITS.txt) and [dependency notices](Licences/NOTICES.txt).
The public build stores its own library and generated HTML under %LOCALAPPDATA%\LabelOfLegendsPublic\SampleWorkspace. It does not import your prototype library automatically.

## Licence

The original NeuroTrain Standalone software is offered under the [PolyForm Strict License 1.0.0](LICENSE).
It permits noncommercial use, including personal study. It does not grant permission to redistribute the software or create modified versions. Third-party components and diagrams retain their own terms. See [dependency notices](Licences/NOTICES.txt) and [sample credits](Samples/CREDITS.txt).

My goal is to keep training free of charge and free of advertising. I plan to seek legal review of more explicit terms for future releases. This statement of intent adds no restrictions to the current licence.

## PDFium distribution

This software is based in part on the work of the Independent JPEG Group.
This software is based in part on the work of the FreeType Team.

Distribute the complete output folder, including [notices](Licences/NOTICES.txt) and the [upstream files](Licences/PDFium/). When updating PDFium, compare the NuGet DLL against the corresponding Windows x64 release, refresh all notices and acknowledgements, then update the binary checksum and notice manifest together.
