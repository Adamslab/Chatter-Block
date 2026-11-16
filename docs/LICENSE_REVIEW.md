# License review

Reviewed on 2026-11-15.

The local LICENSE.txt matches the MIT terms displayed on the
[original project's license page](https://github.com/FreneticLLC/KeyboardChatterBlocker/blob/eea03c41d5375bb75dec8e9e89c4982ac2936c6a/LICENSE.txt).
It keeps the notices for Alex "mcmonkey" Goodwin (2019-2024) and Frenetic LLC
(2024-2026), along with the full permission and warranty text. The original
license has not been replaced or changed.

The license's SHA-256, using UTF-8 text with LF line endings, is:

`6887a140d21b338675a43915ef9980c3bb7f1a7d27b5b09c65bcae9e3338aa81`

The complete upstream history was fetched when this edition was imported into
the Adamslab fork. LICENSE.txt was compared directly with the file at upstream
commit `eea03c41d5375bb75dec8e9e89c4982ac2936c6a` and matched after normalizing line
endings. That commit is also the common base of the fork and development branch.
The recorded repository, commit and license hash are in `UPSTREAM.json`.

## What is included

Both the portable and source ZIPs contain LICENSE.txt. The About tab also includes
the full license and credit to the original authors. README and ABOUT identify
this as a modified Adamslab.ca edition without suggesting upstream endorsement.

The owner confirmed that they own both cat animations and licensed them under
MIT. ASSET-NOTICES.md records that grant and their copyright notice. The notice
is included in both packages and in About. Ownership is based on the owner's
declaration; no independent ownership investigation was carried out.

The app bundles no NuGet packages or third-party runtime libraries. Its Windows
and Framework references are listed in BUILD-MANIFEST.json. PowerShell and .NET
build tools come from the developer's installation and are not redistributed.
GitHub actions are pinned references in the workflow, not files bundled with the app.

MIT allows modification and redistribution when its notice is retained. These
checks cover that notice requirement. They do not settle separate patent,
trademark, or other third-party rights. See [Asset notices](../ASSET-NOTICES.md)
for the artwork details.
