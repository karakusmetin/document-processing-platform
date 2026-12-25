# Image conversion implementation plan

> **For agentic workers:** Use superpowers:executing-plans for inline execution. Steps below track implementation and verification.

**Goal:** Convert JPEG/JPG, PNG, BMP and multi-page TIFF/TIF into PDF through the existing converter pipeline without installing software on the server.

**Architecture:** Replace the image placeholder with `ImageConverter : ConverterProviderBase`. Keep decoding internal to the Image project, use PDFsharp for PDF pages, SkiaSharp for raster codecs/orientation and LibTiff.NET for TIFF directories. Use constructor injection and validated options. Keep Office, Text, storage and orchestration responsibilities intact.

**Tech stack:** netstandard2.0/net10.0, existing PDFsharp 6.2.4, SkiaSharp 4.159.0 with packaged Windows and Linux NoDependencies native assets, BitMiracle.LibTiff.NET 2.4.660.

**Spec:** User request in this chat: implement the image conversion engine now, follow project conventions, free dependencies and no additional server installation; defer GIF.

## Global constraints
- Stay on the user-requested `codex/converter-format-coverage` branch; no commits, remote publishing or EdiTT deployment.
- Supported sources: JPEG/JPG, PNG, BMP, TIFF/TIF; PDF target only. GIF and P7S remain disabled.
- Preserve frame order, image aspect ratio, EXIF orientation and physical dimensions from valid DPI; use configurable 72 DPI when the decoder supplies no valid resolution.
- Reject corrupt, mismatched, excessive-size and excessive-page input. Check cancellation before decoding and between pages.
- No resampling or lossy JPEG recompression. No Office, OCR, DB or external process dependency.
- Carry dependencies with NuGet/publish. Keep nullable, warning-as-error and library cancellation conventions.

## Review focus
- EXIF orientations including mirrored and 90-degree variants.
- TIFF frame count/order, resolutions and orientation.
- Malformed signatures and dimensions that exceed pixel limits before raster allocation.
- Native dependencies present in package consumers and publish output.
- Preserve existing format detection, PDF pass-through and Office/Text routing.

## Tasks
- [x] Add a regression test demonstrating that the current placeholder falsely labels source bytes as PDF; observe failure.
- [x] Implement bounded image reading, PDF page writing, options and DI; test formats, geometry, orientation, corruption, limits and cancellation.
- [x] Extend canonical format mappings/detection and wire Worker/project-reference samples; test real orchestrator routing.
- [x] Build both library targets; run unit tests; package a new local preview version and exercise a package-only net48/net10 consumer.
- [x] Inspect rendered PDF pages, verify JPEG preservation and published native files; document support and limitations.

## Execution ledger
Ruling: The user's instruction to implement now authorizes inline execution of the discussed design; no additional approval pause is needed.
Ruling: Do not expand into GIF, CMS, OCR or Office fidelity work. Reuse the existing pipeline rather than introducing another dispatcher or per-extension converter classes.
Ruling: Match PDFsharp's default physical resolution of 72 DPI for absent metadata instead of inventing different defaults between JPEG/PNG and TIFF. Valid source DPI takes precedence.
Verification: The placeholder regression failed on PNG bytes returned as PDF. Initial complete unit suite passed 120/120 after routing integration.
Review: Independent review found malformed TIFF continuation accepted as EOF, associated-alpha mismatch and centimeter conversion of absent resolution. Corrupt-next-directory test failed before its fix; missing-resolution test failed at 47.244 pt versus 120 pt; rendered half-transparent red was (191,127,127) versus expected (255,127,127). Fix all three before package verification.
Verification: Full unit suite 126/126 passed. Ten managed preview.6 packages were generated locally; both Image target assemblies built with zero warnings/errors. Package-only net48 and net10 consumers each converted 26 synthetic fixtures without registering Office. Render checks verified all eight JPEG and TIFF orientations, raw/LZW/Deflate TIFF page order, half-alpha (255,127,127), and byte-identical embedded JPEG compression.
Verification: Windows x64 publish includes libSkiaSharp.dll and BitMiracle.LibTiff.NET.dll; net48 output includes x64/libSkiaSharp.dll. Native import inspection showed Windows system libraries and optional delay-loaded Direct3D libraries, without a separate VC runtime import. Linux native assets are packaged but Linux execution was not tested.
Review closure: The independent reviewer inspected all three fixes and found no remaining blocker introduced by them. Contact-sheet inspection confirmed the orientation render results. No commits, pushes, external deployment or customer-file modifications occurred.
Final checks: Existing Console and Polling samples and the updated package-based NuGet sample built in Release with zero warnings/errors; the latter built both net48 and net10. The win-x64 publish directory independently converted the full 26-file corpus. Git diff whitespace checks passed.
Follow-up review: User requested review, fixes and commit. Found that adapter buffering preceded image byte limits. Added optional IConverterInputLimit capability and bounded input copy; seekable sources reject before reading and nonseekable sources read at most cap+1. Regression stream uses composition rather than MemoryStream inheritance so optimized CopyTo cannot bypass byte counting. Both tests failed on the unbounded path (1000 bytes read versus 0/11 allowed).
