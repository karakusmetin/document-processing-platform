# Office fidelity package implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan inline. Steps use checkbox syntax for tracking.

**Goal:** Ship the measured DOCX floating-table flow correction through NuGet and the EdiTT worker, with local document checks.

**Architecture:** Keep conversion in the existing persistent UNO bridge. Before DOCX PDF export, correct only non-negative, paragraph-relative, splittable table-only frames anchored in body text. Preserve fixed page/margin positions, text boxes, headers/footers and Excel print settings. No filename, document ID, scaling or fixed positional adjustment.

**Tech Stack:** Existing LibreOffice 26.2.5.2, embedded Python/UNO, netstandard2.0/net10 libraries, net48 EdiTT worker.

**Spec:** ../../FIDELITY.md and the user's request to integrate the tested candidate into NuGet and exercise local/test documents.

## Global constraints

- Work in original repositories on existing branches; preserve unrelated changes; no new worktree or commit.
- Keep TreatWarningsAsErrors and vulnerability checks enabled.
- Final managed release 0.1.0-preview.5; unchanged native runtime stays 0.1.0-preview.2.
- Do not connect the EdiTT worker to a real DB, file share or production collector during verification.
- Source documents remain unchanged. Private documents/results stay in ignored artifacts.
- Correction requires UsePersistentProcess=true; the legacy CLI path retains its current behavior and will be documented explicitly.

## Review focus

- Explicit page/margin positioning and negative offsets must retain their source intent.
- Headers, footers, nested tables and text boxes must not be indiscriminately moved.
- Non-DOCX exports, notably Excel print settings, must not receive Writer frame changes.
- Invalid inputs, native close recovery and failure reporting must remain intact.
- Package consumers must receive the changed embedded bridge on both target frameworks; rebuilding an old package reference is insufficient.

## Task 1: Integrate bounded body-table flow correction

Files: src/Converters/DocumentProcessing.Converters.Office/LibreOfficeBridge.py; tests/scripts/test_libreoffice_bridge.py.

- [x] Add failing bridge tests for correction before export and exclusions for positioning, body ownership, content, unavailable properties and non-DOCX formats.
- [x] Run Python tests and confirm the positive correction fails on the old bridge.
- [x] Add one bounded helper to the existing embedded bridge and invoke it only for DOCX Writer export.
- [x] Run all bridge tests plus .NET unit tests and both Office target builds.

## Task 2: Package and exercise real native conversion

Files: managed packable csproj versions, tools/pack-converters.ps1, samples/DocumentProcessing.Sample.NuGet/*.csproj, docs/FIDELITY.md.

- [x] Set managed release versions/references to preview.5, preserving native runtime preview.2.
- [x] Create local managed nupkg/snupkg files, inspect dual-target Office assembly and embedded bridge.
- [x] Run the package consumer with the private reference DOCX and existing supported smoke documents on net48 and net10 as appropriate.
- [x] Compare actual packaged outputs against reference geometry and old sample outputs; record residual defects and unsupported/invalid inputs separately.

## Task 3: Update EdiTT consumer and deployment guidance

Files: EdiTT STBEbys.DocumentProcessingWorker.csproj, README.md, docs/NUGET.md and fidelity report.

- [x] Update EdiTT managed PackageReferences to preview.5, keeping native preview.2.
- [x] Build the actual worker with Visual Studio MSBuild; run worker tests and DB-free /test conversion against a temporary local config with telemetry disabled.
- [x] Independently review the correction and package-consumer wiring; address material findings.
- [x] Document exact build output/deployment files and the verified test result, including fidelity limits. Do not claim general zero-error conversion.

## Execution ledger

Ruling: Existing user authorization explicitly requests implementation and packaging of the measured correction; no additional approval or worktree is required.

Ruling: Full page layout reconstruction and speculative font/style rewriting are outside this change. The existing measured rule is the implementation scope; residual defects are reported.

Ruling: First preview.3 smoke found a real OOXML document stored with .doc extension and an HTML input omitted from routing. Add validated same-family OOXML alias detection and bounded HTML signature routing through the existing Writer engine; cross-family and arbitrary ZIP mismatches remain rejected. Publish final managed preview.4 so the already-consumed local preview.3 is not overwritten. The new detection tests failed before implementation and the complete .NET unit suite passed 87/87 afterward.

Task 1 verification: Python protocol suite 8/8 passed; initial .NET suite 78/78 passed; both Office target assemblies in preview.3 contained the embedded correction. Real preview.3 net48/net10 package consumers and actual Release worker /test produced 13-page PDFs. Final preview.4 verification remains pending below.

Review: Fresh reviewer found no blocking bridge/package issues; noted old Debug output had not yet received the bridge. Both Debug and Release were subsequently rebuilt and their Office DLL resources checked. New detector changes sent for a second focused review.


Ruling: Native source review established that HTML imports can read external image/CSS resources despite NO_UPDATE. HTML routing was removed; 8-byte sniffing and explicit HTML rejection retained. Final preview.5 avoids overwriting locally consumed preview.4. Same-family OOXML aliasing remains; final .NET suite 85/85 passed.

Completion: 10 managed preview.5 nupkg files and dual-target Office bridge verified. Package consumer net48 batch: 5 conversions + 2 unchanged PDF passthrough, 7 expected rejects. Net10 ODD conversion and actual EdiTT Release /test succeeded. ODD title displacement 0.267 pt; remaining style/numbering defects documented. Worker Debug/Release ProductVersion checked as preview.5. Native runtime remains preview.2. Delta archive (8 binaries) hash-verified, 97,236 bytes. No commits or remote deployment performed.
