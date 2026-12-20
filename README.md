# Sundew.GetText

A .NET implementation of the GNU gettext library: translations are loaded at runtime from gettext `.mo` files,
with plural forms, message contexts, string interpolation and `FormattableString` support.

Sundew.GetText is a fork of [GetText.NET](https://github.com/perpetualKid/GetText.NET), which is itself based on
[NGettext](https://github.com/VitaliiTsilnyk/NGettext).

## Status
Sundew.GetText is being restructured and extended, and it has not been released yet. The work that is planned:
* Live language change: translations in code that follow a change of language while the application runs.
* Markup extensions for WPF, Avalonia and WinUI that also follow a change of language.
* An extractor that also finds the strings used in XAML.

Until a release, the API can change without notice.

## Packages
| Package | Description |
| ----------- | ----------- |
| Sundew.GetText | The library: catalogs loaded from `.mo` files. Targets .NET 11, .NET 10, .NET 8 and .NET Standard 2.1. |
| Sundew.GetText.Extractor | A .NET tool (command `sgx`) that extracts the translatable strings of C# source files into a `.pot` template. |

Projects that use Sundew.GetText build with the .NET 11 SDK (Roslyn 5.12) or newer. Its dependency Sundew.Base.Notifications brings
the Sundew.DiscriminatedUnions 7.0 analyzers into every project that references Sundew.GetText, and an older compiler, such as the one
of the .NET 10 SDK, rejects them with CS9057, an error under `TreatWarningsAsErrors`.

Projects that use Sundew.GetText need C# 10 or later (`LangVersion` 10 or later; set it for .NET Standard 2.1 libraries, whose default
is C# 8). With an older version the generator reports error SGT1003 and generates nothing.

## Usage
### Translations in code
A catalog holds the translations of one domain for one culture. The `.mo` file is looked up as
`<localeDir>/<culture>/<domain>.mo`, where the culture folder is tried as `ru_RU`, `ru-RU` and `ru` in that order.
```csharp
using System.Globalization;
using Sundew.GetText;

ICatalog catalog = new Catalog("Example", "./locales", new CultureInfo("ru-RU"));

string greeting = catalog.GetString("Hello, World!");
string message = catalog.GetString($"Hello, {name}!");
string files = catalog.GetPluralString("{0} file", "{0} files", count, count);
string menu = catalog.GetParticularString("Menu", "Open");
```
Interpolated strings are translated by their format: `$"Hello, {name}!"` is looked up as `Hello, {0}!`.

`CatalogManager.Catalog` caches one catalog per domain and culture. By default the domain is the name of the
calling assembly; `CatalogManager.SetCatalogDomainPattern` sets a fixed domain or a pattern and the locale folder.

### Catalogs in a code page charset
Catalogs in UTF-8 need nothing else. For a catalog in a code page charset, such as KOI8-R or windows-1252, register the code page
encodings once at startup, before the first translation:
```csharp
using System.Text;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
```
`CodePagesEncodingProvider` is part of .NET 8 and later; on .NET Standard 2.1 it comes from the `System.Text.Encoding.CodePages`
package. Otherwise the catalog is not loaded: its texts show untranslated, and `LocalizationManager.CatalogLoadFailed` reports the
failure. A catalog converted to UTF-8 (`msgconv --to-code=UTF-8` on the `.po` file before `msgfmt`) needs no registration.

### Extracting strings
`sgx` (Sundew.GetText.Extractor) reads the C# and XAML files of solutions, projects or folders (the current folder by default) and
keeps the catalogs in step with the code:
```
sgx extract Example.slnx            # one .pot per domain
sgx update Example.slnx             # msgmerge every .po with its .pot
sgx export Example.slnx --language da   # a delta of the untranslated and fuzzy entries, for a translator
sgx import Catalogs/da.delta.po     # the translated delta back into da.po
sgx stats Example.slnx --check      # translated, fuzzy and untranslated counts, and msgfmt -c
sgx compile Example.slnx            # .mo files, for catalogs that are not compiled by the build
```
`extract` reads the calls to `GetString`, `GetPluralString`, `GetParticularString` and `GetParticularPluralString`, to the shorthand
`L`, `LC`, `LN` and `LNC`, and the texts of the XAML markup extensions. A `.pot` goes to `--catalogs`, else to the folder of an existing
`<Domain>.pot`, else to the folder of the project's first catalog, else to `<project>/Catalogs`. `sgx <verb> --help` lists the options.
`update`, `stats` and `compile` use GNU gettext's `msgmerge` and `msgfmt`: from `--gettext` when it is given, else (on Windows) from
the newest Gettext.Tools package in the NuGet package folder, else from `PATH`.

Projects that do not reference Sundew.GetText, and test projects, are skipped. A project is also skipped when it sets
`<SundewGetTextExtract>false</SundewGetTextExtract>`, unless it is named as an input; if such a project has catalogs, every verb says
that it leaves them alone (the build still compiles its `.po` files), and `-v` names every skipped project.

A diagnostic is left out, as the compiler would leave it out, by `#pragma warning disable SGX0001` in the file or by
`<NoWarn>$(NoWarn);SGX0001</NoWarn>` in the project. Only the `.csproj` is read: a `NoWarn` in `Directory.Build.props` is not seen,
and a `NoWarn` under a condition is taken as if the condition were true. As with the compiler, ids in `NoWarn` match in any case and
ids in `#pragma warning` only as written. `sgx` defines no symbols, so a `#pragma` inside `#if DEBUG` is not seen. A file that two
projects compile is left out only when both leave the diagnostic out. Errors are always reported.

#### Your own wrapper methods
A method that wraps the shorthand, such as `static string Tr(string text) => L(text);`, is extracted when it is declared as an alias:
```xml
<ItemGroup>
  <SundewGetTextAlias Include="Tr" As="L" />
</ItemGroup>
```
or with `sgx extract --alias Tr=L`; the item wins for the same name. `As` is the shape of the shorthand the wrapper passes its texts to:
`L` (text), `LC` (context, text), `LN` (text, plural, count) or `LNC` (context, text, plural, count). `sgx` reads the wrapper's body to see
which of its parameters are the context, the text and the plural, so the parameters may be in any order or named, the wrapper may be an
extension method or have overloads, and a call `x.Tr("Open")` or `Strings.Tr("Open")` is read like `Tr("Open")`; a call with another
receiver is still read by its name, with an info (SGX0022). In the wrapper, where the text is a parameter, the analyzer reports
SGT0001; disable it there with `#pragma warning disable SGT0001`. A wrapper that fixes a part itself, such as `TrMenu(string text) => LC("Menu", text)`, cannot be an alias: call `LC` where
the text is. An alias call is extracted into the domain of the project it is in, so declare a wrapper in the project whose catalogs hold
its texts; a call to a wrapper declared in a referenced project is looked up in that project's domain at run time.

| Diagnostic | Meaning |
| ----------- | ----------- |
| SGX0008 (warning) | An alias call cannot say what it looks up: the wrapper fixes a part, has another shape than its `As`, its overloads pass their texts differently, or the call gives no text. Nothing is extracted. |
| SGX0013 (info) | A text is given by a name that is no constant, such as a wrapper's parameter: declare the wrapper as an alias (the message says how). |
| SGX0020 (warning) | A XAML `NullText` has braces, which it shows as written: a `NullText` is never formatted. |
| SGX0021 (warning) | A `SundewGetTextAlias` cannot be used (no or a wrong `As`, a name `sgx` already extracts) or is given again with another `As`. |
| SGX0022 (info) | An alias call read by its name alone: the alias has no declaration in the project, the call fits none, or its receiver is not the declaring type. |

### Catalogs in the build
A project that references Sundew.GetText (directly, or through Sundew.GetText.Wpf, Sundew.GetText.Avalonia or Sundew.GetText.WinUI)
compiles every `.po` file below its folder with GNU gettext's `msgfmt -c` into `obj` and embeds the `.mo`, so only the `.po` files are
kept in source control. The `.po` files may live in any folder: `Resources/Translations/da/LC_MESSAGES/App.po` is embedded as
`Sundew.GetText.Catalogs/Resources/Translations/da/LC_MESSAGES/App.mo`, and the run time finds a catalog by the end of its path
(`<culture>/<domain>.mo`, `<culture>/LC_MESSAGES/<domain>.mo` or `<culture>.mo`). A `.po` outside the project folder is added with
`<SundewGetTextPo Include="..\Shared\da\App.po" Link="Locales\da\App.po" />`; `sgx`'s `*.delta.po` and `*.rej.po` files are never
compiled. A `.po` in a hidden folder (such as `.l10n`) is not found, as the SDK's own globs skip such folders; list it as a
`SundewGetTextPo` item. `msgfmt` runs only for a `.po` that changed since its `.mo` was written (once per target framework), and
fuzzy entries are left out.

On Windows, `msgfmt` comes from the Gettext.Tools package:
```xml
<PackageReference Include="Gettext.Tools" Version="1.0.0" PrivateAssets="all" />
```
Elsewhere, install gettext (`apt install gettext`, `brew install gettext`), or set `GettextToolsDir` to the folder of `msgfmt`.

| Property | Default | Meaning |
| ----------- | ----------- | ----------- |
| `SundewGetTextPoCatalogs` | `Compile` | `Compile` compiles and embeds the `.po` files; `None` leaves them alone. |
| `EnableDefaultSundewGetTextPoItems` | `true` | `false` compiles only the `SundewGetTextPo` items the project lists. |
| `GettextToolsDir` | set by Gettext.Tools | The folder of `msgfmt`; a folder that does not exist is an error, one without `msgfmt` falls back to `PATH`. |

Committed `.mo` files are embedded with `<SundewGetTextCatalog Include="Locales\**\*.mo" />`.

| Diagnostic | Meaning |
| ----------- | ----------- |
| SGT2001 (warning) | A catalog outside the project folder has no `Link`, so it is embedded without its folders. |
| SGT2003 (error) | `msgfmt` was not found, or `GettextToolsDir` does not exist. |
| SGT2004 (error) | `msgfmt -c` rejected a `.po` file; reported at the file and line. The `.mo` is not written, so the next build checks the `.po` again. |
| SGT2005 (warning) | A committed `.mo` is also compiled from its `.po`; the `.po` wins and the `.mo` is not embedded. |
| SGT2006 (error) | `SundewGetTextPoCatalogs` is neither `Compile` nor `None`. |
| SGT2007 (error) | A `SundewGetTextPo` has a `Link` that is rooted or goes up with `..`. |
| SGT2008 (error) | Two `.po` files would be embedded under one name (such as `..\Shared\da\App.po` and `..\Shared\de\App.po` without a `Link`). |
| SGT2009 (error) | A `SundewGetTextPo` names a `.po` file that does not exist, is a folder or cannot be read; `msgfmt` is not started. |

## Credits
* [NGettext](https://github.com/VitaliiTsilnyk/NGettext), copyright (c) 2012 Vitaly Zilnik.
* [GetText.NET](https://github.com/perpetualKid/GetText.NET), copyright (c) 2020 perpetualKid.

Both are licensed under the MIT license, as is Sundew.GetText. See [LICENSE](LICENSE).
