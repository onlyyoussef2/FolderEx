# Third-party: ExplorerBlurMica.dll

The transparency engine bundled next to FolderEx.exe is **ExplorerBlurMica**
by Maplespe, built from the `1.0.7` tag of https://github.com/Maplespe/ExplorerBlurMica
(the last release published with complete source; later tags ship headers only).

- License: GNU LGPL v3 — full text in `COPYING.LESSER` / `LICENSE` at the project root.
- Source: https://github.com/Maplespe/ExplorerBlurMica/tree/1.0.7
- Modified: no. The DLL is built unmodified from `1.0.7`.
- How this app uses it: registers it per-user under `HKCU\Software\Classes`
  (shellex `Drive\shellex\FolderExtensions` + COM `CLSID\{B44BD3C8-E597-4E08-AE43-246CE24698E7}`)
  and writes `config.ini` beside it. No HKLM writes, no elevation.

Under LGPL v3 the binary's recipients are entitled to the corresponding source
and to relink a modified version — the upstream link above satisfies both.
