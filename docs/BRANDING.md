# Name and logo

**KernHop for RustDesk** is the full name of this app, **KernHop** the short one. It is an independent companion: not made by, affiliated with or endorsed by RustDesk. "For RustDesk" only says which program it works with. Keep that sentence wherever the app is introduced.

## The logo

The maintainer chose the name and logo on 25 December 2026. The mark is the split K that all Kernwerken apps share, drawn for Kernwerken. It contains no RustDesk artwork.

In a Kernwerken logo every color has a meaning. When an app works with someone else's software, the whole K takes the colors of that software, on the background it uses. That is why this K is blue on white. The shape stays that of Kernwerken: never copy the other logo's shape, and never put its name in ours. Write "for RustDesk" beside it.

| File | Use |
| --- | --- |
| `Assets/KernHop.svg` | The only editable icon: the whole K in a gradient from `#0071FF` (bottom left) to `#00BFE1` (top right), on a white rounded tile. Every Windows size is generated from it. |
| `Assets/KernHop-name-light.svg` | The drawn name for light backgrounds. |
| `Assets/KernHop-name-dark.svg` | The drawn name for dark backgrounds. |

The gradient belongs in the K, never in the field behind it. White text on `#00BFE1` is hard to read, so do not place text on the gradient.

## The same colors inside the app

The app takes the colors of its icon, so that the two look like one thing. `BrandGradient` draws them in the direction of the logo, from the values in `Palette`:

- Buttons with white text run from `#0062F5` to `#007BC0`, a darker version of the logo: at least 4.5:1 on every point.
- Icons, the active tab and the marker of the chosen network carry no text and may be brighter: `#0071FF` to `#0091CD` on light, `#4DA3FF` to `#3FE0F5` on dark, at least 3:1.
- Text links use one solid color per theme.

`PaletteTests` checks these ratios along the whole gradient.

## The former name and logo

Up to 0.1.1-beta.11 the app was called RustDeskHop. Its icon, a rabbit inside a blue ring with two slanted openings, was deliberately made to resemble RustDesk's logo. **Permission for that logo was never asked and never given.** A letter was drafted in September 2026, but the maintainer cancelled it and it was not sent.

That is why the name and logo were replaced. Do not use the ring, the rabbit or the former name in anything new. The former name remains only where it is a fact: in the history of this project, in published releases and their build provenance, and in the code that replaces an existing RustDeskHop installation.

The repository was renamed from `Kernwerken/RustDeskHop` to `Kernwerken/KernHop` on 25 December 2026. GitHub forwards the old address, and the update check of RustDeskHop relies on that. **Never create a new repository with the former name:** that ends the forwarding.

The maintainer does not want RustDesk to be contacted about this.

## Release gate

`brandingCleared` in `release-readiness.json` still blocks a stable release. It was added for the former logo. The maintainer decides whether the new name and logo settle it; do not change it without that decision. The source license does not grant rights to RustDesk's name or logo.
