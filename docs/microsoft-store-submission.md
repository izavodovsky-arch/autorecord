# Microsoft Store submission notes

## Verified Microsoft guidance

- MSIX is the preferred Store path for this branch: Microsoft signs Store-submitted MSIX packages during submission, while MSI/EXE submissions remain publisher-signed.
- MSI/EXE fallback requires a versioned HTTPS package URL, a standalone/offline installer, silent install, and Authenticode signatures on the installer plus all PE files.
- Store MSIX packages should be tested with Windows App Certification Kit before submission.
- Privacy policy is required for Store submission: Microsoft Store policy requires it for Desktop Bridge and Win32 products, and Partner Center requires it when the product accesses, collects, or transmits personal information.

Sources:
- https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/code-signing-options
- https://learn.microsoft.com/en-gb/windows/apps/publish/publish-your-app/msi/app-package-requirements
- https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msi/upload-app-packages
- https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/support-info?pivots=store-installer-msix
- https://learn.microsoft.com/en-us/windows/apps/publish/faq/get-your-app-certified
- https://learn.microsoft.com/en-us/windows/apps/publish/store-policy-archive/store-policy-7-18
- https://learn.microsoft.com/en-us/windows/msix/desktop/desktop-to-uwp-manual-conversion
- https://learn.microsoft.com/en-us/windows/msix/package/create-app-package-with-makeappx-tool

## Store package decision

- Primary package format: MSIX.
- Partner Center identity:
  - `Package/Identity/Name`: `Zitramonio.28872D036D604`
  - `Package/Identity/Publisher`: `CN=FBE13DD2-2A26-4B36-B9A1-8B674B7465E5`
  - `Package/Properties/PublisherDisplayName`: `Zitramonio`
- Store package display name: `Стенограф`.
- Store build uses `models/catalog.store.json`; `models/catalog.json` remains the public-release catalog.
- Store build bundles worker executables into the package:
  - `workers/gigaam/worker.exe`
  - `workers/pyannote-community/worker.exe`
- Store build downloads only model weights after installation:
  - GigaAM v3 checkpoint/tokenizer.
  - Pyannote Community-1 snapshot after user provides Hugging Face token.

## Partner Center disclosure draft

- Autorecord records microphone and system audio selected by the user.
- Autorecord can read an iCal calendar URL configured by the user to detect meetings.
- Audio recordings, transcripts, settings, model files, and transcription job metadata are stored locally on the user's device.
- Transcription and diarization run locally after model files are installed.
- GigaAM v3 and Pyannote Community-1 model weights are downloaded separately after installation.
- Pyannote Community-1 requires the user to accept the Hugging Face model terms and provide a Hugging Face read token during download. The token is used for the download request and is not stored by Autorecord.
- GigaAM v3 license: MIT, https://github.com/salute-developers/GigaAM
- Pyannote Community-1 license: CC BY 4.0, https://huggingface.co/pyannote/speaker-diarization-community-1

## Remaining submission inputs

- Public Privacy Policy URL after publishing `docs/privacy-policy.md`.
  - Candidate GitHub URL after merge to `public-release`: `https://github.com/zitramonio/autorecord/blob/public-release/docs/privacy-policy.md`
- Final Store screenshots and listing text.
- Windows App Certification Kit result for the final MSIX.
