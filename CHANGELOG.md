# Changelog — `Buildi.Primitives`

What is new in each version of `Buildi.Primitives`. Breaking changes are described in detail,
with migration steps, in [BREAKING_CHANGES.md](BREAKING_CHANGES.md). Versions before 0.25.0 are
listed in the [GitHub releases](https://github.com/budiauktioner/Buildi.Primitives/releases).

## [0.27.0] - 2026-12-15

Accepts the Swedish name abbreviations `S:t` and `S:a` reported in
[issue #20](https://github.com/budiauktioner/Buildi.Primitives/issues/20). The TypeScript port
tracks this release as `@budiauktioner/buildi-primitives` 0.8.0.

### Fixed

- `PersonFamilyName` and `PersonGivenName` accept a colon directly between two letters, as in
  the Swedish abbreviations `S:t` (*Sankt*) and `S:a` (*Sankta*), e.g. `S:t Exempel` or
  `Anna S:t Maria`. All-caps input normalizes to `S:t Exempel`; mixed case such as
  `S:T Exempel` is kept. A colon at the start or end of a name part, next to whitespace, an
  apostrophe or a hyphen, or doubled is still rejected
  ([issue #20](https://github.com/budiauktioner/Buildi.Primitives/issues/20)).

## [0.26.0] - 2026-11-30

Accepts the vehicle and colour wording reported in
[issue #15](https://github.com/budiauktioner/Buildi.Primitives/issues/15). The TypeScript port
tracks this release as `@budiauktioner/buildi-primitives` 0.7.0.

### Added

- `ColorCombination` (`färgkombination`), e.g. `Svart/Vit`, `Röd och vit` or `blue & white`,
  with `Colors` and `Primary`. Normalized `#000000/#FFFFFF`, displayed `black/white` or
  `svart/vit` depending on the UI culture.
- `FuelCombination` (`bränslekombination`), e.g. `Bensin/Etanol`, `El + Bensin` or `BE/CNG`,
  with `Fuels`. Normalized as register codes (`BE/ET`), displayed per culture.
- `AxleConfiguration` (`axelkonfiguration`), e.g. `6x4`, `8x4`, `6x2*4` or `6x2/4`, with
  `WheelPositions`, `DrivenPositions` and `SteeredPositions`.
- `CalendarDate` (`datum`), e.g. `2024-05-12`, `2024/05/12` or `20240512`, wrapping `DateOnly`,
  with `Validate()`.
- `ChassisNumber` (`chassinummer`), a lenient chassis or serial number for older vehicles,
  trailers and machines, with `IsVin` and `Validate()`.
- `SwedishInspectionOutcome` (`besiktningsresultat`): `GODK`, `PÅPEK`, `UAG`, `UGK`, `KBES`
  and `AVBR`, with `IsApproved`, `IsDrivingBan` and `RequiresReinspection`.
- `VehicleMake` (`fordonsmärke`), which title-cases register makes (`VOLVO` → `Volvo`), keeps
  acronyms (`BMW`, `MAN`, `DAF`) and canonicalizes known spellings (`MERCEDES-BENZ` →
  `Mercedes-Benz`, `SKODA` → `Škoda`), with `IsKnown` and sample data.
- `ColorFinish` and `Color.Finish`: `metallic`/`metallik`, `pärlemor`/`pearl` and `matt`/`matte`
  after a colour, e.g. `Mörkgrå metallic`. The colour stays the base colour.
- Colours `pärlvit`, `antracit`, `grafit`, `champagne` and `brons`, and the `lj` abbreviation
  (`Ljgrå`, `Ljblå`).
- `TireDimension`: `ZR` sizes (`HasZSpeedRating`), the US prefixes `P` and `LT` (`ServiceType`,
  `TireServiceType`), trailing `XL`/`RF`/`Reinforced`, `M+S`/`M&S`/`M/S` and `3PMSF`
  (`IsReinforced`, `IsMudAndSnow`, `IsSevereSnowRated`), and small-wheel sizes such as
  `4.80/4.00-8` (`TireSizeNotation.SmallWheel`, `AlternateWidthInches`).
- `WheelRimDimension`: inch marks and `tum` (`17"x7"`, `17 tum x 7,5`) and a diameter on its own
  (`R17`, `17"`).
- `SwedishVehicleType.TerrainTrailer` (`TGSL`) and `SwedishVehicleType.Moped` (`MOPED`).
- `BodyType.Crane` (`Kran`, `Kranbil`, `Kranlastbil`) and `DrivetrainType.TwoWheelDrive`
  (`2WD`, `4x2`, `Tvåhjulsdrift`).
- `EuroEmissionClass.TryParse(input, strict, out result)` and `IsValid(input, strict)`. Strict
  mode rejects miljöklass wording such as `2005`, `2008`, `EEV` and `El`.

### Changed

- New aliases: `BodyType` (`Tipp`), `SuspensionType` (`Bladfjädring`), `TransmissionType`
  (`Halvautomat`).
- `Count` accepts `plats`, `platser`, `sittplatser` and `seats`, so `5 platser` is 5.
- `YearMonth` accepts the compact forms `202405` and `20240512` (years 1900–2099); the day is
  validated, then dropped.
- `Color` rejects combinations (use `ColorCombination`), and `Format`/`ToString` follow the UI
  culture.
- `FuelType` reads `Gas` as natural gas.
- `MOPED` maps to `SwedishVehicleType.Moped` and `EU-moped` to `MopedClassI`.
- `WheelRimDimension.WidthInches` is nullable.
- `TextScanner` finds `ZR` tire sizes and includes tire prefixes and markings in the match.

### Fixed

- `DrivetrainType` read `Twincharger`, a Volkswagen engine type, as all-wheel drive.
- `MopedClassII.LocalizedName` was `EU-moped`; it is `Moped klass II`.

## [0.25.0] - 2026-11-30

Accepts the Swedish vehicle register and catalogue wording reported in
[issue #13](https://github.com/budiauktioner/Buildi.Primitives/issues/13). The TypeScript port
tracks this release as `@budiauktioner/buildi-primitives` 0.6.0.

### Added

- `SwedishEnvironmentalClass` (`miljöklass`), e.g. `2005`, `2005PM`, `MK1`, `EEV`, `El` or
  `Miljöklass 2005`, with `ToMaskedString()`. It orders by register order and is found in text
  when written with the `Miljöklass` label (`FindCandidatesInText`, `TextScanner` and
  `TextScanResult.SwedishEnvironmentalClasses`).
- `TireSizeNotation` and `TireDimension.Notation`, `WidthInches` and `OverallDiameterInches`.
  `TireDimension` parses `155R13`, `185R14C`, `12R22.5`, `11.00-28`, `8.5-14`, `25x8-12`,
  `31x10.50R15`, `130/60-13`, `155/80Rx13`, `195/65 R15 (95)T` and agricultural radial sizes
  such as `480/70R38` and `650/65R42`.
- `WheelRimDimension.HumpCode` and `OffsetMm`. Parses `6Jx15H2`, `6.5Jx16 ET51`, the register
  form `6.00J15 - 44`, `6.50J15` and swapped truck sizes such as `11.75x22.5`.
- `TypeApprovalScheme` and `EuTypeApprovalNumber.Scheme` and `NationalVehicleCategory`. Parses
  small series (`e5*NKS*1234*00`), legacy EEC (`E1-74/150-1234`) and Swedish national approvals
  (`VV-LB-1234-56`).
- `BodyType`: twelve new members (`Caravan`, `Motorcycle`, `RecoveryVehicle`, `Forwarder`,
  `WorkPlatform`, `TractorUnit`, `Flatbed`, `HookLift`, `ContainerChassis`, `Tank`, `Closed`,
  `Other`) and register wording such as `Stationsvagn kombivagn`, `Skåp - Kylaggregat` and
  `Täckt, Taklucka`.
- `SwedishVehicleType`: `Tractor` (`TR`) and `PowerVehicle` (`MRED`), plus the register codes
  `MOPED`, `TGHJUL`, `TGSK`, `TGSNÖ` and `TGV`.
- `OperatingSystemVersion.Codename` and `Edition`, so `Tahoe 26.3.1`, `BigSur 11.7`, `11 Pro`
  and `10 Enterprise LTSC` parse. The release name must match the version, so `Sonoma 15` is
  rejected. The normalized form stays the bare version.

### Changed

- New aliases: `TransmissionType` (`/tillsats` forms), `DrivetrainType` (`Flerhjulsdrift`),
  `SuspensionType` (`Blad/Luft`), `FuelType` (`LNG`), `SwedishVehicleStatus` (`AVSTÄLD`),
  `EuroEmissionClass` (bare `1` to `7`), `SwedishEcoVehicleClassification` (`2007`, `2013`),
  `Refrigerant` (`R404`), `DisplayPanelType` (`LED`) and `ElectricalPhase` (`1N`, `1+N`, `3N`,
  `3+N`, `3N~`).
- `EmissionRate` accepts zero, e.g. `0 g/km` for electric vehicles, but not `-0`.
- `Count` accepts a trailing `+ förare`, so `1 st + förare` is 1.
- `Color` and `ClothingSize` read a combination such as `Svart/Vit`, `Röd och vit` or `XS/34`
  as its first part. For `ClothingSize` the first part must be a letter size, so jeans sizes
  such as `32/34` stay invalid.
- `EuEnergyEfficiencyClass` accepts an `OLD:` or `NEW:` scale prefix and keeps the scale in
  equality, ordering and the normalized form (`NEW:B`).
- `Refrigerant` ignores a trailing charge in parentheses, e.g. `R134a (20g)`.
- `ScreenResolution` recognizes `WQXGA+` (3200×1800) by name.
- `TextScanner` finds environmental classes, the new tire notations and rim offsets, so
  `MaskAll`, `RedactAll` and `ReplaceAll` cover more of the same text. Hyphenated tire sizes
  such as `11.00-28` are parsed but not scanned, because they look like times, prices and
  ranges in prose.
- `TireDimension` equality compares the normalized size without the load suffix and `C`, and
  ordering starts with `Notation`.
- `TireDimension.WidthMm` / `AspectRatio` and `EuTypeApprovalNumber.Directive` / `Extension` are
  nullable, and the masks follow the new notations.

### Fixed

- `ClothingSize.Format` with `fallbackToTrimmedInputWhenInvalid` returned the raw input for
  valid child sizes (`128` instead of `EU 128`).
- `EuTypeApprovalNumber` accepted non-ASCII digits, and some of them made `TryParse` throw.
- `TireDimension` took seconds to reject input with long whitespace runs (13 s for 3,000
  spaces); it now takes milliseconds.

See [BREAKING_CHANGES.md](BREAKING_CHANGES.md#breaking-changes-0240---0250) for the
breaking changes in this version and how to migrate.
