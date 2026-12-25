# CMS content delegation and GIF display copies

**Goal:** After the reviewed image commit, add P7S embedded-content conversion, then GIF rendering in the existing Image motor. Preserve free/local deployment and typed failures.

**Spec:** User explicitly requests implementation after the image review/commit, then GIF following EdiTT behavior. No external installations, no automatic package updates, no claim of universal bidirectional conversion.

## Design
- CMS is a container provider in Conversion, not another raster/Office renderer. It decodes SignedData with existing System.Security.Cryptography.Pkcs, detects its embedded content and delegates to the existing ConverterProviderAdapter or PdfPassThroughProvider. This avoids resolver recursion and avoids a dependency from Core to a concrete engine.
- Bound source size before buffering, nesting depth and embedded content. Detached/empty CMS reports SIGNED_CONTENT_MISSING. Corrupt CMS, unsupported embedded formats, and exceeded limits have distinct nonretryable error codes. No signature trust/chain validation or reconstructed content from detached signatures.
- Initial embedded families: PDF, JPEG/PNG/BMP/TIFF, DOCX/XLSX/PPTX/RTF and explicitly identifiable Unicode text. Legacy OLE is rejected rather than guessing DOC versus XLS versus PPT from a common signature. Full EYP parsing and archive extraction remain separate work.
- Preserve PDF bytes when unwrapping. Never fetch detached originals from DB/network in the converter.
- GIF uses the Image engine; match EdiTT's non-TIFF Bitmap-to-PDF display behavior (first frame), not OCR or a frame-per-page animation export. Verify static/animated/transparent samples and reject mismatched headers.
- Keep generic source/target motor contracts; document that the current display-copy orchestrator selects PDF. Do not pretend source/target symmetry implies reversible conversion. No broad target-API migration in this task.
- Final local package version advances to preview.7; never overwrite consumed preview.6 packages. Adding an engine requires its package/reference, registration and host redeployment; no live NuGet polling.

## Tasks
- [x] CMS failing tests: PDF byte pass-through, image delegation, OpenXML routing, Unicode text, detached input, malformed content, unsupported legacy OLE, nested containers, source bounds and cancellation.
- [x] Implement bounded CMS provider/detection/options and existing-provider registration, keeping existing clients compatible.
- [x] Inspect EdiTT GIF path, write failing tests and implement first-frame display in Image; render animated and transparent tests.
- [x] Run complete unit suite, both target builds and fresh-context review; fix proven findings.
- [x] Generate preview.7 packages and exercise package-only net48/net10 consumption including CMS and GIF. Document format feasibility, target limitations and deployment/error behavior.

## Ledger
Ruling: The user authorized implementation and the first commit. Do not pause for another approval. The first reviewed image commit is 1e7032f. Do not push or deploy to EdiTT.
Evidence: Initial CMS routing tests failed as unsupported before implementation. A fake `%PDF-` payload was incorrectly accepted; structural PDF parsing now rejects it before storage. A valid stream returning one signature byte at a time was incorrectly rejected; signature reading now handles short reads. Existing mock successful Office outputs were replaced with real one-page PDFs so tests do not rely on invalid headers.
Evidence: GIF tests failed before format/capability/decoder changes. EdiTT's non-TIFF Bitmap-to-PDF path reads the initially active frame; the new Image engine uses frame zero without OCR. Source references: Converter/Di.DocumentConverter/Threads/PdfCreator.cs:12-43 and legacy Common image/OCR branches.
Verification: Full unit suite 148/148 passes; both package library targets compile. Ten preview.7 managed packages produced without overwriting preview.6. Existing package-based NuGet sample and package-only smoke consumer build net48 and net10 with zero warnings/errors.
Verification: Both package-only consumers processed 42 inputs: 33 successful PDFs and nine expected typed rejections. These include the user's five private detached P7S files, six detached signatures in total, malformed CMS, corrupt PDF payload and unsupported OLE payload. Customer files remained in ignored artifacts and unchanged.
Verification: Both output sets passed pixel-based JPEG/TIFF orientation, TIFF order/alpha, GIF first-frame/transparency and unchanged embedded JPEG checks. Direct and nested CMS yielded byte-identical PDFs. OpenXML unit verification exercises family routing; actual LibreOffice CMS-to-Office layout was not rebenchmarked.
Review: Independent reviewer found no blocker in CMS/GIF decoding, bounded input, nesting/disposal, text BOM handling, DI, output parsing and tests. Remaining intentional limits: legacy embedded OLE rejected, no signature trust checking, Linux execution/production load not tested, generic target API migration deferred.
Final review: The reviewer also verified the short-read signature loop and its one-byte stream regression; no remaining blocker. Win-x64 publish independently processed the same 42-input set with 33 PDFs and nine expected errors. Packages remain local validation artifacts; nothing was pushed, published to a remote feed or deployed.
