# Changelog

## 0.2.0 (2026-12-05)

- "Sequence…" on each target: choose one of your advanced sequence templates (a whole sequence or a target template,
  saved as JSON); every target of the template gets the target's center and rotation. For a mosaic, choose the panel
  of each target of the template (guessed from its name: "Panel 2", "Panneau 3"…); panels left out are shown.
- "Open in sequencer" replaces the advanced sequence (after confirmation when it is not empty) and shows it; the
  template file is never modified, the new sequence is saved with "Save as". The last template is offered first.

## 0.1.0 (2026-12-02, beta)

- Options > Plugins > dimiastro: server address, personal API key (stored DPAPI-encrypted for the Windows user,
  outside N.I.N.A. profiles), test connection, forget key.
- "dimiastro" panel: the account's targets (tonight first), usable hours, mosaic, rotation and setup; note when the
  N.I.N.A. profile (focal length, pixel size) differs from the dimiastro setup or has no focal length.
- The framing uses the dimiastro setup's focal length, pixel size and sensor size (framing assistant only: the
  N.I.N.A. profile is never changed).
- "Frame": opens the target in the framing assistant with its center, rotation (checked against dimiastro) and mosaic.
- Robustness: errors never escape into N.I.N.A., loads always run on the UI thread, the profile warnings follow profile
  changes, plain http only to this computer (the key never travels in clear text), settings write failures reported.
