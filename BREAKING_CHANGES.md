# Breaking changes

Backwards-incompatible changes between versions of `Buildi.Primitives`. Newest version on top.
Non-breaking additions belong in [CHANGELOG.md](CHANGELOG.md) and the release notes, not here.

## Conventions

- One `## Breaking changes <previous-version> - <new-version>` heading per release that contains breaking changes (e.g. `## Breaking changes 0.13.0 - 0.14.0`). The range makes it explicit which upgrade hop the entries apply to.
- One `### <short title>` heading per breaking change inside that version. Use as many sub-sections per change as you need: **What changed**, **Why**, **Migration**, **Examples**, etc.
- Order versions from newest to oldest.

## Breaking changes 0.25.0 - 0.26.0

What is new in this version is listed in [CHANGELOG.md](CHANGELOG.md#0260---2026-11-30).

### `FuelType` reads `Gas` as natural gas

**Area:** `Buildi.Primitives.Vehicle`

**What changed**

`FuelType.Parse("Gas")` returns `FuelType.NaturalGas` (`CNG`). Before, it returned
`FuelType.Petrol`, which followed the US meaning of "gas" but not how Swedish sources use the
word.

**Migration**

Write `Bensin`, `Petrol` or `BE` for petrol. Data stored as `BE` after parsing `Gas` should be
checked and corrected to `CNG`.

### `Color` rejects colour combinations

**Area:** `Buildi.Primitives.Product`

**What changed**

`Color.TryParse` returns `false` for combinations such as `Svart/Vit`, `Röd och vit` or
`#000000/#FFFFFF`. In 0.25.0 it returned the first colour. The new `ColorCombination` type
keeps every colour.

**Migration**

Use `ColorCombination` where values may hold more than one colour, and `Primary` when only
the first colour is needed:

```csharp
if (ColorCombination.TryParse(input, out var combination))
{
    Color primary = combination!.Primary;
}
else if (Color.TryParse(input, out var color))
{
    // single colour
}
```

### `Color.Format` and `ToString` follow the UI culture, and more colours are named

**Area:** `Buildi.Primitives.Product`

**What changed**

- `Color.ToString()` and `Color.Format()` return the Swedish name (`röd`, `mörkgrå`) when
  `PrimitivesDefaults.UICulture` is Swedish, and the English name otherwise. Before, they
  always returned the English name. `Normalize()` still returns the hex code.
- The new named colours `pearl white` (`#EAE6CA`), `anthracite` (`#293133`), `graphite`
  (`#474A51`), `champagne` (`#F7E7CE`) and `bronze` (`#CD7F32`) mean that these hex codes now
  format as names instead of as hex, and `NameEnglish` / `NameSwedish` are set for them.

**Migration**

Set `PrimitivesDefaults.UICulture` to an English culture, or read `NameEnglish`, when an
English name is needed regardless of culture. Use `Normalize()` or `Hex` for a stable,
culture-independent value.

### `WheelRimDimension.WidthInches` is nullable

**Area:** `Buildi.Primitives.Vehicle`

**What changed**

A rim diameter written on its own (`R17`, `17"`, `17 tum`) parses, with `WidthInches` set to
`null`. `WidthInches` is now `decimal?`. Such a value normalizes to `R17`, displays as `17"`,
masks as `R**` and sorts before sizes with a width.

**Migration**

Code that reads `WidthInches` must handle `null`:

```csharp
decimal width = rim.WidthInches ?? 0m;
```

### `MOPED` and `EU-moped` map to different vehicle types

**Area:** `Buildi.Primitives.Vehicle`

**What changed**

- The register code `MOPED` (and `Moped`) maps to the new `SwedishVehicleType.Moped`, which
  does not claim a class. Before, it mapped to `MopedClassI`.
- `EU-moped` and `EU moped` map to `MopedClassI`, because an EU moped is a class I moped.
  Before, they mapped to `MopedClassII`.
- `MopedClassII.LocalizedName` is `Moped klass II` instead of `EU-moped`.
- `SwedishVehicleType.All` has two more members (`TerrainTrailer` and `Moped`).

**Migration**

Treat `SwedishVehicleType.Moped` as "moped, class unknown". Stored `MR` codes that came from
`MOPED` input are better re-parsed from the source value. `EU-M` is still `MopedClassII`.

### `Twincharger` is no longer a drivetrain

**Area:** `Buildi.Primitives.Vehicle`

**What changed**

`DrivetrainType.TryParse("Twincharger")` returns `false`. In 0.25.0 it returned `AllWheelDrive`.
Twincharger is a Volkswagen engine type, not a drivetrain.

**Migration**

None, unless input relied on this alias. Read the drivetrain from another field.

### `TireDimension` text scanning matches more of the text

**Area:** `Buildi.Primitives.Vehicle`, `Buildi.Primitives.TextScanning`

**What changed**

`TireDimension` parses `ZR` sizes (`245/40ZR18`), the `P` and `LT` prefixes and trailing
markings (`XL`, `RF`, `M+S`, `3PMSF`). The normalized and formatted forms of sizes that parsed
in 0.25.0 are unchanged, but `FindCandidatesInText` and `TextScanner` now return:

- longer candidates that include the markings (`205/55R16 91V XL` instead of
  `205/55R16 91V`) and the prefix (`LT265/70R17` instead of `265/70R17`);
- new candidates for `ZR` sizes, which were not found before.

`MaskAll`, `RedactAll` and `ReplaceAll` therefore cover the markings and prefixes too.

**Migration**

Code that relies on candidate `StartIndex`, `Length` or `NormalizedForm` should expect the
longer spans. Use `TireDimension.Equals`, which ignores the markings, the `Z` in `ZR` and the
`P`/`LT` prefixes, to compare sizes.

## Breaking changes 0.24.0 - 0.25.0

What is new in this version is listed in [CHANGELOG.md](CHANGELOG.md#0250---2026-11-30).

### `TireDimension.WidthMm` and `AspectRatio` are nullable

**Area:** `Buildi.Primitives.Vehicle`

**What changed**

`TireDimension` also parses the non-metric notations used in the Swedish vehicle register,
reported by the new `Notation` property (`TireSizeNotation`):

- `WidthMm` is now `int?`. It is `null` for inch (`11.00-28`, `12R22.5`) and flotation
  (`25x8-12`) sizes, which expose `WidthInches` instead.
- `AspectRatio` is now `int?`. It is `null` for sizes without an aspect ratio (`155R13`)
  and for inch sizes.
- `Equals` and `GetHashCode` compare the normalized size without the load suffix and the
  commercial `C`, so two tires are equal exactly when their size is written the same way
  (`11.0-28` and `11.00-28` differ, as do `8.5-14` and `8.5D14`). Metric sizes compare as before.
- `CompareTo` orders by `Notation` first, then `WidthMm`, `WidthInches` and
  `OverallDiameterInches`.
- `ToMaskedString()` masks every digit of the size, so the masked length follows the input
  (`11.00-28` → `*****-**`).

**Migration**

Code that reads `WidthMm` or `AspectRatio` must handle `null`. Check `Notation` when only
metric sizes are expected.

```csharp
if (tire.Notation == TireSizeNotation.Metric)
{
    int width = tire.WidthMm!.Value;
    int aspect = tire.AspectRatio!.Value;
}
```

### `EuTypeApprovalNumber.Directive` and `Extension` are nullable

**Area:** `Buildi.Primitives.Vehicle`

**What changed**

`EuTypeApprovalNumber` also parses legacy EEC approvals (`e1-74/150-1234`) and Swedish
national approvals (`VV-LB-1234-56`), reported by the new `Scheme` property
(`TypeApprovalScheme`):

- `Directive` is now `string?`. It is `null` for Swedish national approvals.
- `Extension` is now `string?`. It is `null` for legacy EEC approvals.
- `ToMaskedString()` returns `VV-LB-*******` for Swedish national approvals.

**Migration**

Code that reads `Directive` or `Extension` must handle `null`. Check `Scheme` when only EU
whole-vehicle approvals (`TypeApprovalScheme.EuWholeVehicle`) are expected.

### `EuTypeApprovalNumber` only accepts ASCII digits

**Area:** `Buildi.Primitives.Vehicle`

**What changed**

Digits in an approval number must be `0`–`9`. Before, other Unicode digits were accepted and
kept in the normalized value (`e9*2007/46*٦*09`), and some, such as `e٥*2007/46*1*00`, made
`TryParse` throw instead of returning `false`.

**Migration**

None for real approval numbers. Convert other digit scripts to ASCII before parsing if you
receive them.

### `EuEnergyEfficiencyClass` keeps the label scale in equality, ordering and normalized form

**Area:** `Buildi.Primitives.Product`

**What changed**

- `Equals`, `==` and `GetHashCode` compare `Scale` as well as `NumericRank`. Before, the
  rescaled `NewA` was equal to the pre-2021 `APlusPlusPlus` because both have rank 0.
- `CompareTo` and the comparison operators order the pre-2021 scale before the rescaled scale,
  then by rank.
- `ToNormalizedString()` and `Normalize` return `NEW:B` for rescaled values, so
  `Parse(Normalize(x))` gives the same scale back. `ToString()`, `Format` and `Label` still
  return the bare label (`B`). Pre-2021 values are unchanged.

**Migration**

Compare `NumericRank` directly if you relied on rank-only equality between the two scales.
Store `ToNormalizedString()` rather than `Label` when the scale matters.

```csharp
EuEnergyEfficiencyClass.NewA == EuEnergyEfficiencyClass.APlusPlusPlus; // was true, now false
EuEnergyEfficiencyClass.NewB.ToNormalizedString();                      // was "B", now "NEW:B"
```

### `ClothingSize.Format` with fallback formats valid child sizes

**Area:** `Buildi.Primitives.Product`

**What changed**

`ClothingSize.Format(input, fallbackToTrimmedInputWhenInvalid: true)` returned the trimmed input
for every valid child size, e.g. `128` instead of `EU 128`, because the adult formatter's
fallback answered first. It now returns the same value as without the fallback, and only falls
back for invalid input.

**Migration**

None, unless you depended on getting the raw child size back; use the input directly in that case.

### `TextScanner` finds more in the same text

**Area:** `Buildi.Primitives.TextScanning`

**What changed**

`TextScanner.Scan` reports candidates it did not find in 0.24.0, so `TextScanResult.All`,
`MaskAll`, `RedactAll` and `ReplaceAll` cover more of the same text:

- Environmental classes written with the `Miljöklass` label, e.g. `Miljöklass 2005PM`, reported
  as `SwedishEnvironmentalClass`. The whole span, label included, is replaced by the masked code.
- Tire sizes without an aspect ratio and flotation sizes, e.g. `155R13` and `31x10.50R15`.
- Rim offsets, so `15x6J ET44` is one candidate instead of `15x6J` followed by plain text.

**Migration**

None if you scan to find or hide data. If you compare scan output against stored results,
regenerate them. Exclude `TextCandidateCategory.Vehicle` in `TextScannerOptions` to skip vehicle
types entirely.

```csharp
var result = new TextScanner().Scan("Miljöklass 2005PM, däck 155R13");
// 0.24.0: no candidates
// 0.25.0: SwedishEnvironmentalClass "Miljöklass 2005PM", TireDimension "155R13"
```

## Breaking changes 0.23.0 - 0.24.0

### `WatercraftIdentificationNumber` rejects the user-assigned country code `XK`

**Area:** `Buildi.Primitives.Vehicle`

**What changed**

The country code of an ISO 10087 number is checked against the 249 officially assigned
ISO 3166-1 alpha-2 codes rather than the `Country` catalog.

- `XK-HXAB7A33G506` is now invalid (`UnknownCountryCode`). `XK` is user-assigned, not an
  ISO code, even though the `Country` catalog lists it for Kosovo.
- Assigned codes missing from the catalog, such as `KY-HXAB7A33G506`, are now valid. For
  these, `Country` is `null` even though `CountryCode` is set.

**Why**

ISO 10087 requires an ISO 3166-1 alpha-2 code, and the `Country` catalog is neither
complete nor limited to assigned codes.

**Migration**

Code that reads `win.Country` for an ISO number should handle `null` and fall back to
`win.CountryCode`. Stored `XK` numbers no longer parse.

```csharp
var name = win.Country?.EnglishName ?? win.CountryCode;
```

## Breaking changes 0.22.0 - 0.23.0

### `Color` resolves shade names from RGB and spells grey as `grey`

**Area:** `Buildi.Primitives.Product`

**What changed**

- `Color.TryParse` of a hex, `rgb()` or `hsl()` value that exactly matches a shade the parser
  itself produces (`ljus`/`mörk`/`blek` × a named color) now sets `NameEnglish` / `NameSwedish`
  to the shade name. Previously these were `null`. `Format` and `ToString` therefore return the
  name instead of the hex, e.g. `Color.Format("#4D4D4D")` is now `"dark grey"` (was `"#4D4D4D"`).
- `#808080` (and its `rgb()` / `hsl()` equivalents) now resolves to `NameEnglish = "grey"`
  (was `"gray"`), matching what `grå` already produced. Input `gray` still gives `"gray"`.
- `Normalize` / `ToNormalizedString` (the hex) are unchanged.

**Why**

Consumers that store the canonical hex and format it later lost the name for every shade
(`mörkgrå` → `#4D4D4D` → no name), and the English name of grey depended on the input form.
See [issue #8](https://github.com/budiauktioner/Buildi.Primitives/issues/8).

**Migration**

- Code that relied on `Format` / `ToString` returning the hex for shade colors should use
  `Normalize` / `ToNormalizedString` / `Hex` instead.
- Code comparing `NameEnglish` with `"gray"` for hex input should compare with `"grey"`, or compare
  RGB / `Hex` instead.

**Examples**

```csharp
Color.Format("#4D4D4D");          // was "#4D4D4D", now "dark grey"
Color.Parse("#4D4D4D").NameSwedish; // was null, now "mörkgrå"
Color.Format("#808080");          // was "gray", now "grey"
Color.Normalize("#4D4D4D");       // unchanged: "#4D4D4D"
```

## Breaking changes 0.18.0 - 0.19.0

### `PhoneNumber.TryParse` strips trunk-prefix `0` consistently across all input branches

**Area:** `Buildi.Primitives.Contact`

**What changed**

`PhoneNumber.TryParse` now strips a single leading trunk-prefix `0` from the subscriber
portion of the number in **all** input branches, not just the local-format and
default-calling-code branches. Concretely:

- Inputs with an explicit `+` country-code prefix (e.g. `"+46 0701740633"`,
  `"+370 0701740698"`, `"0044 020 7946 0958"`) now have the stray trunk `0` after the
  country code stripped. Previously these passed through verbatim, producing canonical
  forms with an extra `0` such as `"00460701740633"` and `"003700701740698"`.
- Inputs with the `00` international prefix get the same fix.
- All branches now strip **at most one** leading `0`, replacing the previous
  `TrimStart('0')` (which would silently flatten any number of leading zeros and could
  mask malformed input).
- A new allow-list `CallingCodesWhereLeadingZeroIsSignificant` carves out countries where
  the leading `0` is part of the subscriber number rather than a national trunk prefix.
  Currently only Italy (`+39`) is on the list — Italian landline area codes (`02` Milan,
  `06` Rome, `011` Turin, `081` Naples, …) start with `0` and that `0` must be preserved.
  For these countries `TryParse` no longer strips the `0` from any branch.

**Why**

The four input branches (`+`-prefix, `00`-prefix, default-calling-code-match, and
local-`0`) had inconsistent trunk-prefix handling. Same logical input expressed three
different ways could yield three different normalized forms — including ones that were
not valid E.164. The fix makes branch behavior consistent and adds the Italy carve-out
that the previous greedy `TrimStart('0')` got wrong.

**Migration**

Most callers will not need to change anything — the new behavior is what you'd intuitively
expect. The two cases worth knowing about:

```csharp
// Before (0.18.0)                                              // After (0.19.0)
PhoneNumber.Parse("+46 0701740633").Digits;                     PhoneNumber.Parse("+46 0701740633").Digits;
// "00460701740633"   (extra 0 preserved — bug)                 // "0046701740633"  (single trunk 0 stripped)

PhoneNumber.Parse("+370 0701740698").Digits;                    PhoneNumber.Parse("+370 0701740698").Digits;
// "003700701740698"  (extra 0 preserved — bug)                 // "00370701740698" (single trunk 0 stripped)

PhoneNumber.Parse("+39 06 12345678").Digits;                    PhoneNumber.Parse("+39 06 12345678").Digits;
// "00390612345678"   (correct — pre-existing behavior)         // "00390612345678" (unchanged — Italy carve-out)

PhoneNumber.Parse("0612345678", "39").Digits;                   PhoneNumber.Parse("0612345678", "39").Digits;
// "0039612345678"    (0 stripped — wrong for Italy)            // "00390612345678" (Italy carve-out keeps the 0)
```

If you have **stored canonical digits from 0.18.0 or earlier**, two categories of stored
values are now wrong and would benefit from re-normalising the original raw input through
0.19.0's `TryParse`:

1. Inputs prefixed with `+CC` or `00CC` that contained a stray trunk `0` (e.g. user-pasted
   `+46 0701740667`, `+370 0701740698`). Stored as `"00460701740667"` / `"003700701740698"`;
   should be `"0046701740667"` / `"00370701740698"`.
2. Italian inputs in local format parsed with default calling code `"39"` (e.g.
   `"0612345678"` for Rome). Stored as `"0039612345678"` (the leading `0` was stripped);
   should be `"00390612345678"` (the `0` is part of the area code).

All other previously-stored canonical digits are unaffected.

## Breaking changes 0.17.1 - 0.18.0

### `BodyType` split overlapping aliases into dedicated canonicals

**Area:** `Buildi.Primitives.Vehicle`

**What changed**

`BodyType` previously collapsed several distinct Swedish vehicle categories into broader
canonicals, which lost regulatory and market meaning. Two new canonicals have been added
and a number of aliases have been re-routed or removed.

- New canonicals on `BodyType`: `LightTruck` (English `Light truck`, Swedish `Lätt lastbil`)
  and `OffRoad` (English `Off-road vehicle`, Swedish `Terrängbil`).
- `BodyType.Normalize("Lätt lastbil")` now returns `"Light truck"` (was `"Van"`).
- `BodyType.Normalize("Terrängbil")` now returns `"Off-road"` (was `"SUV"`).
- `BodyType.Normalize("Off-roader")` now returns `"Off-road"` (was `"SUV"`).
- `BodyType.Normalize("Minibuss")` now returns `"Bus"` (was `"Minivan"`).
- `BodyType.Minivan.LocalizedName` changed from `"Minibuss"` to `"Minivan"` (loanword).
  This also changes `BodyType.Minivan.ToString()` under a Swedish UI culture from
  `"Minibuss"` to `"Minivan"`. The change was needed to avoid `Minibuss` being
  auto-claimed by `Minivan` via the canonical's localized name, which prevented
  routing it to `Bus` (the more accurate Swedish meaning of *minibuss*).
- `BodyType.Normalize("Articulated dump truck")` now resolves to `"Dumper"` (previously
  the `"Dumptruck"` alias was silently absorbed by `Tipper` due to a whitespace-stripping
  alias-key collision with `"Dump truck"`).
- The following aliases were removed entirely because they were too generic to reliably
  carry a single canonical meaning. Inputs that previously parsed as the listed canonical
  now return `null` from `TryParse`:
  - `4-door` (was `Sedan`)
  - `Familjebil` (was `MPV`)
  - `Öppen` (was `Convertible`)

**Why**

The Swedish vehicle register and Swedish auction listings draw distinctions between
*Lätt lastbil* (≤ 3.5 t, EU category N1, B-licence) and *Tung lastbil* (> 3.5 t,
EU category N2/N3), and between *Terrängbil* (a separate Transportstyrelsen vehicle
type) and SUV. Collapsing `Lätt lastbil` into `Van` and `Terrängbil` into `SUV` lost
this distinction. The `Dump truck` / `Dumptruck` alias collision additionally caused
`Bergsdumper`-style inputs to silently lose to `Tipper` based on alias insertion order.

**Migration**

For systems that depend on the old canonical strings, remap as follows:

```csharp
// Before (0.17.x)
BodyType.Normalize("Lätt lastbil");   // "Van"
BodyType.Normalize("Terrängbil");     // "SUV"
BodyType.Normalize("Off-roader");     // "SUV"
BodyType.Normalize("Minibuss");       // "Minivan"
BodyType.Normalize("Familjebil");     // "MPV"
BodyType.Normalize("Öppen");          // "Convertible"
BodyType.Normalize("4-door");         // "Sedan"

// After (0.18.0)
BodyType.Normalize("Lätt lastbil");   // "Light truck"
BodyType.Normalize("Terrängbil");     // "Off-road"
BodyType.Normalize("Off-roader");     // "Off-road"
BodyType.Normalize("Minibuss");       // "Bus"
BodyType.Normalize("Familjebil");     // null
BodyType.Normalize("Öppen");          // null
BodyType.Normalize("4-door");         // null
```

If you relied on the dropped generic aliases, normalise them upstream before parsing
(e.g. mark `"Familjebil"` inputs as `MPV` or `Stationwagon` based on additional context).

## Breaking changes 0.13.0 - 0.14.0

### `SwedishOrganizationName` narrowed back to strict Bolagsverket charset

**Area:** `Buildi.Primitives.Organization`

**What changed**

The `SwedishOrganizationName` type's allowed character set was reverted to the strict
Bolagsverket-style set: Unicode letters (`\p{L}`), digits, whitespace, and the punctuation
`- ' & . , / : ( ) +`. The following are no longer part of the type:

- The pipe character `|` is no longer accepted by the regex (`SwedishOrganizationName.IsValid("Volvo AB||Cars")` now returns `false`).
- The ASCII double-quote character `"` is no longer accepted by the regex (`SwedishOrganizationName.IsValid("SIA \"Example LV\"")` now returns `false`).
- The `LegalName`, `TradeName`, and `HasTradeName` instance properties were removed.
- The `TrySplitLegalAndTrade(string?, out string, out string?)` static method was removed.
- `NormalizeCasing` no longer treats `|` or `"` as word boundaries.

**Why**

Those features only existed to handle data from cross-border sources (Greek GEMI exports
joining legal and trade names with `||`, Baltic/Slavic registries that legally enclose the
distinctive name in double quotes). Mixing that into the Swedish type bloated its scope
and caused inputs that Bolagsverket would never accept to validate as Swedish names.

**Migration**

Use the new `EuOrganizationName` type (also in `Buildi.Primitives.Organization`) for any
input that may originate from a cross-border feed (VIES, EORI, GEMI, Dun & Bradstreet,
etc.). It preserves the broader character set and exposes the same split API:

```csharp
// Before (0.13.x)
SwedishOrganizationName.TryParse("Volvo AB||Volvo Cars", out var name);
var legal = name!.LegalName;     // "Volvo AB"
var trade = name.TradeName;      // "Volvo Cars"

// After (0.14.0)
EuOrganizationName.TryParse("Volvo AB||Volvo Cars", out var name);
var legal = name!.LegalName;     // "Volvo AB"
var trade = name.TradeName;      // "Volvo Cars"
```

`EuOrganizationName` does **not** infer a Swedish organization type — for that, parse the
extracted `LegalName` with `SwedishOrganizationName` (or call
`SwedishOrganizationName.InferSwedishOrganizationType(name.LegalName)`).
