# Sundew.GetText

A .NET implementation of the GNU gettext library: translations are loaded at run time from gettext catalogs, with plural forms,
message contexts and interpolated strings whose placeholders keep their names in the msgid. Translations in code and in XAML follow a
language change while the application runs.

The examples use [Avalonia](https://avaloniaui.net). WPF and WinUI are supported too: see [Differences on WPF](#differences-on-wpf) and
[Differences on WinUI](#differences-on-winui).

Sundew.GetText is a fork of [GetText.NET](https://github.com/perpetualKid/GetText.NET), which is itself based on
[NGettext](https://github.com/VitaliiTsilnyk/NGettext). See [Coming from GetText.NET](#coming-from-gettextnet) for the differences.

## Packages
| Package | Description |
| ----------- | ----------- |
| Sundew.GetText.Avalonia | The XAML markup extensions for Avalonia. It brings Sundew.GetText. Targets .NET 11, .NET 10 and .NET 8. |
| Sundew.GetText | The library: translations in code that follow a language change, and catalogs loaded from `.mo` or `.po` files. It brings the source generator, the analyzer and the build step that compiles `.po` files. Targets .NET 11, .NET 10, .NET 8 and .NET Standard 2.1. |
| Sundew.GetText.Wpf | The XAML markup extensions for WPF. It brings Sundew.GetText. Targets .NET 11, .NET 10 and .NET 8. |
| Sundew.GetText.WinUI | The XAML markup extensions for WinUI. It brings Sundew.GetText. Targets .NET 11 and .NET 10. |
| Sundew.GetText.Extractor | A .NET tool (command `sgx`) that extracts the translatable strings of C# and XAML files into `.pot` templates, starts new languages and keeps the `.po` files in step. It runs on .NET 10 or any newer runtime. |

```
dotnet add package Sundew.GetText.Avalonia              # or Sundew.GetText for a project without XAML
dotnet tool install --global Sundew.GetText.Extractor   # the sgx command
```

### Requirements
* The .NET 11 SDK (Roslyn 5.12) or newer. A dependency of Sundew.GetText brings the Sundew.DiscriminatedUnions 7.0 analyzers, and an
  older compiler, such as the one of the .NET 10 SDK, rejects them with CS9057, an error under `TreatWarningsAsErrors`.
* C# 10 or later. Set `LangVersion` for .NET Standard 2.1 libraries, whose default is C# 8. With an older version the generator reports
  error SGT1003 and generates nothing.
* Avalonia 12.2.1 or newer for Sundew.GetText.Avalonia. With an older version, such as in a project made from an older template, the
  restore fails with NU1605: raise all Avalonia packages of the project (Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent and so on)
  to 12.2.1.
* GNU gettext: `msgfmt` for the build (not for a developer who builds with the `.po` files, see [Edit translations while the app
  runs](#edit-translations-while-the-app-runs)), and `msgmerge` and `msgfmt` for `sgx`. On Windows they come from the Gettext.Tools package;
  see [Catalogs in the build](#catalogs-in-the-build) for this and the other systems.

### Updating
Update all Sundew.GetText packages to the same version together, also when `Directory.Packages.props` manages the versions. One property for
all of them keeps them in step:
```xml
<PropertyGroup>
  <SundewGetTextVersion>1.0.0</SundewGetTextVersion>
</PropertyGroup>
<ItemGroup>
  <PackageVersion Include="Sundew.GetText" Version="$(SundewGetTextVersion)" />
  <PackageVersion Include="Sundew.GetText.Avalonia" Version="$(SundewGetTextVersion)" />
</ItemGroup>
```
The property does not reach the `sgx` tool: its version is in the tool manifest of the repository, `dotnet-tools.json`, or, for a global
tool, on each computer. Update the tool to the same version too; `sgx --version` shows the one in use:
```
dotnet tool update Sundew.GetText.Extractor --version 1.0.0            # the tool of the repository
dotnet tool update --global Sundew.GetText.Extractor --version 1.0.0   # a global tool
```
With different package versions, the restore can fail with a package downgrade (NU1109 or NU1605). If Visual Studio still reports one
although the versions are right, reload the solution and restore again.

## How it works
You mark the texts in C# or XAML. `sgx extract` collects them into a template, a `.pot` file. Each language gets a `.po` file, made
from the template, which translators fill in. The build compiles each `.po` file to a `.mo` file and embeds it. At run time a text is
looked up in the catalog of the current language.

The gettext words used below:
* msgid: the source text, which is also the key of its translation, such as `Open file`.
* msgctxt, or context: a short text that tells two equal source texts apart, such as `Menu`.
* domain: the name of a project's catalogs. It is the assembly name by default.
* placeholder: a name or number in braces in a text, such as `{name}` or `{0}`. An argument fills it in.

`L`, `LC`, `LN` and `LNC`, the shorthand, return a live text: an object whose `Text` is the translation and changes when the language
changes.

## Quick start
1. Add the package and the tool to an application with Avalonia 12.2.1 or newer, see [Packages](#packages). On Windows, also add
   `<PackageReference Include="Gettext.Tools" Version="1.0.0" PrivateAssets="all" />` to the project.
2. Mark the texts. `L` returns a live text; a view binds to its `Text`:
   ```csharp
   namespace MyApp;

   using Sundew.GetText;

   public class MainViewModel
   {
       public LocalizedText Title { get; } = L("Open file");
   }
   ```
   A window shows it, or writes the text in XAML:
   ```xml
   <Window x:Class="MyApp.MainWindow"
           xmlns="https://github.com/avaloniaui"
           xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
           xmlns:sgt="http://sundew.dev/gettext"
           xmlns:local="using:MyApp"
           x:DataType="local:MainViewModel">
     <StackPanel>
       <TextBlock Text="{Binding Title.Text}" />
       <TextBlock Text="{sgt:Localize 'Open file'}" />
     </StackPanel>
   </Window>
   ```
   The window's constructor sets `DataContext = new MainViewModel();` after `InitializeComponent();`. `x:DataType` names the view model
   for Avalonia's compiled bindings.
3. Run `sgx extract` in the project's folder. It writes the template `Catalogs/MyApp.pot`.
4. Start a language: run `sgx add da`. It writes `Catalogs/da.po` from the template, with the language's plural rule and empty
   translations.
5. Translate `da.po`, in a PO editor or by hand. To see each saved change in the running application, see
   [Edit translations while the app runs](#edit-translations-while-the-app-runs).
6. Build. The build compiles every `.po` file of the project and embeds it, see [Catalogs in the build](#catalogs-in-the-build).
7. Switch the language, for example in the click handler of a button:
   `LocalizationManager.Default.Culture = CultureInfo.GetCultureInfo("da");`, with `using System.Globalization;` and
   `using Sundew.GetText;`. `Title.Text` and the XAML change. For a menu of the languages, see [Language menu](#language-menu).
8. When the code changes, run `sgx extract` and then `sgx update`, which merges the `.po` files with the new `.pot`.

## Usage
### Translations in code
A project that references Sundew.GetText or one of the XAML packages, such as Sundew.GetText.Avalonia, directly gets a generated
class `Texts` in its root namespace and a `global using static` for it, so `L("Open")` needs no `using`. The types need
`using Sundew.GetText;`, and outside the root namespace, such as in top-level statements, the name `Texts` itself needs a `using` of that
namespace. The texts are looked up in the project's domain, `Texts.Domain`: the assembly name, or the name given by
`[assembly: LocalizationDomain("MyDomain")]`.

The examples in the table use these declarations:
```csharp
using System.Globalization;
using MyApp;   // the project's root namespace, for Texts.Domain
using Sundew.GetText;

LocalizationManager.Default.Culture = CultureInfo.GetCultureInfo("da");   // changes the language

var manager = LocalizationManager.Current;
var user = "Ada";
var done = 2;
var total = 7;
var status = Status.InProgress;
var pattern = "Signed in as {0}";   // stands for a text known only at run time
var caption = Localizable("Open");

[LocalizedEnum]
public enum Status
{
    Idle,

    [Localized("In progress")]
    InProgress,
}
```

| Form | Example | Returns | Follows a language change | Notes |
| ----------- | ----------- | ----------- | ----------- | ----------- |
| Text | `L("Open")` | `LocalizedText` | Yes | The usual form. |
| Text with arguments | `L($"{done} of {total} files")` | `LocalizedText` | Yes | The msgid is `{done} of {total} files`; a translation may reorder the names. Use variables or properties as arguments: any other expression is numbered (SGT0008). |
| Text in a context | `LC("Menu", "Open")` | `LocalizedText` | Yes | The context (`msgctxt`) comes first. The text may be interpolated. |
| Plural | `LN($"{total} file", $"{total} files", total)` | `LocalizedPlural` | Yes | Setting `Count` picks the plural form again and updates the placeholder written like the count. With constant texts `{0}` is the count: `LN("{0} file", "{0} files", total)`. |
| Plural in a context | `LNC("Disk", $"{total} file", $"{total} files", total)` | `LocalizedPlural` | Yes | As `LN`, with the context first. |
| Text declared now, translated later | `Localizable("Open")` | `LocalizableText` | No | Only marks the text for extraction, for static fields and tables. `L(caption)` translates it where it is shown, in the domain it was declared in. `Localizable("Menu", "Open")` takes a context first. |
| Enum | `manager.EnumText(status)` | `LocalizedEnum<Status>` | Yes | Needs `[LocalizedEnum]` on the enum; `[Localized]` sets the text of a member, otherwise it is the member name. Setting `Member` changes the value. The context is the enum's name; `manager.EnumText(status, "Short")` uses another. |
| Enum in a text | `L($"Status: {status}")` | `LocalizedText` | Yes | The enum's text is translated too. |
| Text whose arguments change | `manager.Format(Texts.Domain, $"Signed in as {user}")` | `LocalizedFormat` | Yes | Set an argument by its index: `format[0] = "Bo"`. `ParticularFormat` takes a context. |
| Another manager | `For(manager).L("Open")` | as `L`, `LC`, `LN` and `LNC` | Yes | Follows the given manager instead of the current one, for example for a preview. |
| Another domain | `manager.Text("Other", "Open")` | `LocalizedText` | Yes | The domain of another project, see below. Also `Particular`, and `Plural` and `ParticularPlural`, which return a `LocalizedPlural`. |
| String, once | `manager.GetString(Texts.Domain, "Open")` | `string` | No | For logs and exceptions. Also `GetParticularString`, `GetPluralString` and `GetParticularPluralString`. For another domain, name the argument, `GetString(domain: "Other", "Open")`, or use a constant: with a string literal first, `sgx` reads the call as a catalog's `GetString(text, args)` and extracts the domain name as the text. |
| Enum string, once | `manager.GetEnumString(status)` | `string` | No | As `EnumText`. |
| Text known at run time | `manager.GetFormattedString(Texts.Domain, null, pattern, new[] { user })` | `string` | No | For a text that `sgx` cannot see, such as one from a file. The second argument is the context. Also `GetFormattedPluralString`. `manager.Format(Texts.Domain, pattern)` is the live form; set its arguments by index. |
| Your own method | `Tr("Open")` | as the method | as the method | Another name for `L`, `LC`, `LN` or `LNC` is generated with `<SundewGetTextAlias Include="Tr" As="L" Generate="true" />`; a wrapper you write yourself is declared in the same way: see [Your own wrapper methods](#your-own-wrapper-methods). A wrapper that returns `string` does not follow a language change. |
| GetText.NET API | `catalog.GetString("Open")` | `string` | No | See [The Catalog API](#the-catalog-api). |

The types that follow a language change have the current translation in `Text` and raise `PropertyChanged` for it. A view binds to
`Text`, as in `Text="{Binding Title.Text}"`; a binding to the `LocalizedText` itself (`Text="{Binding Title}"`) shows its text once and
does not follow a language change. In the same way, the implicit conversion to `string` gives a string that does not change afterwards:
`string open = L("Open");` stays as it is. `{sgt:Localize}` also shows a live text and follows it, see
[Translations in XAML](#translations-in-xaml).

A live text used as an argument of another live text is followed, in code as in XAML:
```csharp
var files = LN("{0} file", "{0} files", 1);
var status = L($"Found {files}");
files.Count = 3;
```
`status.Text` is now `Found 3 files`, and `status` raised `PropertyChanged` for it, on the thread that set `Count`. This works for every
kind of live text and through several levels. A language change is announced once by each text. A change of an argument that leaves the text
as it is raises nothing, except for the first change after a listener was added. After `format[0] = other` the text follows
`other` and no longer the argument it had before. A text keeps its arguments alive, but an argument does not keep the text alive. A
class of your own that implements `ILocalized` is followed as well: raise `PropertyChanged` for `Text` when its text changes. The methods
that return a `string` use the text the argument has at that moment.

A `LocalizedText`, `LocalizedFormat` and `LocalizedPlural` have the source text, the msgid, in `Id`, and the last also has the plural msgid in
`PluralId`.
`LocalizableText` and `[Localized]` have `Id` too.

`sgx` extracts only constant texts and interpolated strings written in the call. The analyzer warns about a text in a variable
given to `L`, `LC`, `LN`, `LNC` or `Localizable` (SGT0001), about one of these passed as a delegate (SGT0002) and about a static field that
holds a live translation (SGT0006; use `Localizable`). A plural with a placeholder that has no value, such as `{1}` in
`LN("{0} of {1} file", "{0} of {1} files", total)`, is an error (SGT0003), because users would see the raw `{1}`. It is not reported when the
same method fills in the other values, as in `string.Format(LN("{0} of {1} file", "{0} of {1} files", total), total, name)`, also through a
variable. The analyzer does not see it when the text is stored in a field or returned and formatted elsewhere, or given to a method of your own
without `params` values: write `#pragma warning disable SGT0003` before such a call. For the methods of the
manager and of a catalog, only `sgx extract -v` reports a text in a variable (SGX0013). Methods of your own that pass a text on are checked in the same way when they are declared, see
[Your own wrapper methods](#your-own-wrapper-methods).

Another domain is that of another project, such as a referenced library (its catalogs are registered at startup, see
[Catalogs of referenced assemblies](#catalogs-of-referenced-assemblies)), or one registered with `LocalizationManager.RegisterCatalogs`.
Without that registration, a catalog `Other.po` in your own project is not used for it. `sgx` extracts the text when the project of that
domain is among its inputs, or with `--foreign-domains`; otherwise it reports SGX0010.

### Languages, events and catalog sources
`LocalizationManager.Default` starts in `CultureInfo.CurrentUICulture`. A culture without a catalog falls back to its parent, such as
`fr-CA` to `fr`, and a text without a translation shows its msgid. When `SynchronizeUICulture` is `true`, a culture change also sets
`CultureInfo.CurrentUICulture` of the setting thread and `CultureInfo.DefaultThreadCurrentUICulture`. In an `async` method the first of the
two lasts only until the method returns to its caller, see [Wait for a language change](#wait-for-a-language-change). It is `false` by default,
and it never sets `CultureInfo.CurrentCulture`. Arguments with a format, such as `{0:N2}` or `{Price:C}`, are formatted with the culture of the
language, the manager's `Culture`, in code and in XAML; a translation may write another format, see
[Formats in translations](#formats-in-translations). The [Catalog API](#the-catalog-api) formats with the catalog's culture.

A manager raises `PropertyChanged` for `Culture`, `AvailableCultures` and `CatalogMode`, so a binding to
`LocalizationManager.Default.Culture` follows it, also when another thread changes it. `PropertyChanged` is an ordinary event, which keeps
its subscribers alive: code that subscribes with `+=` unsubscribes again.
The events `LanguageChanged` and `LocalizationInvalidated` of a manager do not keep their subscribers alive. They are `INotify<T>` events
of Sundew.Base.Notifications: a subscriber gives an owner, an `INotificationOwner`, and the event does not keep the owner alive. The
handler returns a `ValueTask`; `default` is a completed one. Setting `Culture` does not wait for a handler that continues after an `await`;
`SetCultureAsync` does, see [Wait for a language change](#wait-for-a-language-change).
`LocalizationInvalidated` is also raised when catalogs are registered late; `LanguageChanged` only when the culture changes.
While the application [follows its `.po` files](#edit-translations-while-the-app-runs), `LocalizationInvalidated`, `CatalogLoadFailed` and
`PropertyChanged` are also raised on a thread of the thread pool.
```csharp
using System;
using Sundew.Base.Notifications;
using Sundew.GetText;

public sealed class LanguageLog : INotificationOwner
{
    public LanguageLog()
    {
        LocalizationManager.Default.LanguageChanged.Subscribe(
            (changed, _, _) =>
            {
                Console.WriteLine("Language: " + changed.Culture.Name);
                return default;
            },
            this);
    }

    public Subscriptions TargetSubscriptions { get; } = new();
}
```

A catalog that cannot be loaded, such as a corrupt `.mo` file, does not stop the application: its texts show untranslated, and the static
event `LocalizationManager.CatalogLoadFailed` reports it. It is an ordinary .NET event, which keeps its subscribers alive:
```csharp
LocalizationManager.CatalogLoadFailed += (_, failed) => Console.Error.WriteLine($"{failed.Domain}, {failed.CultureName}: {failed.Exception.Message}");
```
A handler that throws does not stop the others; its exception is traced. An `async` handler must catch its own exceptions: one thrown
after its first `await` is not traced and can end the process.

The build embeds the catalogs of a project, and the generated code registers them for its domain. Other catalogs are registered with
`LocalizationManager.RegisterCatalogs`, which returns a token that removes them again:
```csharp
// locales/<culture>/Plugin.mo or locales/<culture>/LC_MESSAGES/Plugin.mo, or a .po file at the same place
using var registration = LocalizationManager.RegisterCatalogs("Plugin", new FolderCatalogSource("locales"));
```
`EmbeddedCatalogSource` reads the catalogs embedded in an assembly. Both read `.mo` and `.po` files; where one place has both, the `.po` is
used. The files of a `FolderCatalogSource` are read once and not followed. For catalogs from elsewhere, implement `ICatalogSource`:
`TryLoad` returns the catalog of a culture, and `GetCultureNames` names the cultures it has, or none when it cannot tell. A separate
manager, for a preview or a test, has a culture of its own: `For(new LocalizationManager(CultureInfo.GetCultureInfo("de"))).L("Open")`. `L`,
`LC`, `LN` and `LNC` follow the manager that is current when they are called: `LocalizationManager.Current` is
`LocalizationManager.Default`, except inside a `using` of `manager.Use()`. The forms with `manager.` and `For(manager)` follow that manager.

### Language menu
`LocalizationManager.AvailableCultures` lists the languages the application can be switched to: the cultures of every registered catalog
and the source language, sorted by name. `GetAvailableCultures(domain)` lists those of one domain, for an application whose libraries have
more languages than it has itself. The source language has no catalog. It is taken from the `NeutralLanguage` property of the project, such as
`<NeutralLanguage>en</NeutralLanguage>`; without it the source language is not listed. No catalog is loaded for the list, so a language
whose translations are still empty is listed too.

A language menu, with the `xmlns` declarations on the root element, the only place where Avalonia takes them:
```xml
<Window xmlns:core="using:Sundew.GetText"
        xmlns:globalization="using:System.Globalization" ...>
  <ComboBox ItemsSource="{Binding AvailableCultures, Source={x:Static core:LocalizationManager.Default}}"
            SelectedItem="{Binding Culture, Source={x:Static core:LocalizationManager.Default}}">
    <ComboBox.ItemTemplate>
      <DataTemplate x:DataType="globalization:CultureInfo">
        <TextBlock Text="{Binding NativeName}" />
      </DataTemplate>
    </ComboBox.ItemTemplate>
  </ComboBox>
</Window>
```
The menu selects the current `Culture` only when it is in the list. When the system runs in `da-DK` and there is only a `da` catalog, the texts
are Danish but the menu shows no selection. The list also changes when catalogs are registered or removed later. When the chosen language
disappears from it, the menu shows no selection and `Culture` stays as it is. When it comes back, the menu still shows none until `Culture`
changes, and it shows a validation error meanwhile. A view model avoids all three:
```csharp
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Sundew.GetText;

public sealed class LanguageMenu : INotifyPropertyChanged
{
    private readonly LocalizationManager manager = LocalizationManager.Default;

    public LanguageMenu()
    {
        // Keeps this object alive as long as the manager, so create one for the application.
        this.manager.PropertyChanged += (_, _) =>
        {
            this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.Languages)));
            this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.Selected)));
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<CultureInfo> Languages => this.manager.AvailableCultures;

    public CultureInfo? Selected
    {
        get
        {
            // da for da-DK when there is no da-DK.
            var culture = this.manager.Culture;
            while (culture.Name.Length != 0 && !this.Languages.Contains(culture))
            {
                culture = culture.Parent;
            }

            return culture.Name.Length != 0 ? culture : null;
        }

        set
        {
            // The menu sets null when the language disappears from the list.
            if (value != null && !value.Equals(this.Selected))
            {
                this.manager.Culture = value;
            }
        }
    }
}
```
The menu, where `Menu` is a property of the window's view model that returns the `LanguageMenu`:
```xml
<Window xmlns:globalization="using:System.Globalization" ...>
  <ComboBox ItemsSource="{Binding Menu.Languages}"
            SelectedItem="{Binding Menu.Selected, Mode=TwoWay}">
    <ComboBox.ItemTemplate>
      <DataTemplate x:DataType="globalization:CultureInfo">
        <TextBlock Text="{Binding NativeName}" />
      </DataTemplate>
    </ComboBox.ItemTemplate>
  </ComboBox>
</Window>
```
The view model leaves `Culture` at `da-DK`, because the region decides how `{0:C}` and `{0:d}` look. A language without a region, such as `da`
or `en`, has a general currency sign, and `en` writes dates as in the USA. So a user who chooses `en` in the menu loses the formats of
`en-GB`. A catalog with a region, such as `en-GB`, or `<NeutralLanguage>en-US</NeutralLanguage>` puts a language with its formats in the list.
But when a library with catalogs has `<NeutralLanguage>en</NeutralLanguage>`, the list has `en` instead of `en-US`;
`GetAvailableCultures(Texts.Domain)`, the list of the application's own domain, still has `en-US`.

### Wait for a language change
`SetCultureAsync` changes the language like setting `Culture`, and returns a task that completes when the `async` handlers of
`LocalizationInvalidated` and `LanguageChanged` are done, such as one that loads the help pages in the new language. A menu command can
await it and then save the setting. Add this method to the view model of [Language menu](#language-menu), with `using System;`,
`using System.IO;` and `using System.Threading.Tasks;`:
```csharp
public async Task SwitchLanguageAsync(string name)
{
    try
    {
        var culture = CultureInfo.GetCultureInfo(name);
        await this.manager.SetCultureAsync(culture);
        if (culture.Equals(this.manager.Culture))
        {
            File.WriteAllText("language.txt", name);
        }
    }
    catch (Exception exception)
    {
        // Avalonia ignores the task of a command, so an exception that is not caught here is lost.
        Console.Error.WriteLine(exception);
    }
}
```
The user may choose another language while the handlers still run, and the command of the first choice may then end last. So the command
saves its language only when it is still the current one.

Avalonia binds a command to a method:
```xml
<Menu>
  <MenuItem Header="Language">
    <MenuItem Header="Dansk" Command="{Binding Menu.SwitchLanguageAsync}" CommandParameter="da" />
    <MenuItem Header="English" Command="{Binding Menu.SwitchLanguageAsync}" CommandParameter="en" />
  </MenuItem>
</Menu>
```
* The texts change first. Then all handlers start, one after the other on the calling thread, and `PropertyChanged` is raised without waiting
  for them. So the user interface switches at once. A handler that was started on the UI thread continues there after its `await`.
* An exception of a handler, also one after an `await`, reaches the caller: a single one as it is, several as an `AggregateException`. The
  language stays changed, and the other handlers still run. An `async` handler of `PropertyChanged` is not waited for and must catch its own
  exceptions.
* A cancellation token, `SetCultureAsync(culture, token)`, is passed to the handlers. When it is cancelled before the call, nothing changes.
  Cancelled later, it does not set the language back.
* Never call `.Wait()` or `.Result` on the task on the UI thread: a handler that continues on that thread then waits forever.
* A two-way binding to `Culture`, such as that of the `ComboBox` above, uses the property and does not wait.
* On another thread, the handlers start on that thread, and the task does not wait for the XAML, which is updated on the UI thread.
* The task waits for the handlers of its own change only. When the language changes again meanwhile, a slow handler sees it by
  comparing `changed.Culture` with `changed.Manager.Culture`.
* With `SynchronizeUICulture`, an `async` method such as `SwitchLanguageAsync` changes `CultureInfo.CurrentUICulture` only for itself: .NET
  gives its caller, and so the UI thread, the old one back. When other code on the UI thread needs it, change the language in a method that
  is not `async` and let an `async` method await the task and save:
  ```csharp
  public Task SwitchLanguageAsync(string name)
  {
      var culture = CultureInfo.GetCultureInfo(name);
      return this.SaveAsync(culture, this.manager.SetCultureAsync(culture));
  }

  private async Task SaveAsync(CultureInfo culture, Task change)
  {
      try
      {
          await change;
          if (culture.Equals(this.manager.Culture))
          {
              File.WriteAllText("language.txt", culture.Name);
          }
      }
      catch (Exception exception)
      {
          Console.Error.WriteLine(exception);
      }
  }
  ```

### Translations in XAML
Reference Sundew.GetText.Avalonia and declare the namespace:
```xml
xmlns:sgt="http://sundew.dev/gettext"
```
The bindings in the examples are compiled bindings, so the view sets `x:DataType` to its view model. The view model of the examples raises
`PropertyChanged` and has these properties:
* `string UserName`, `int Done`, `int Total` and `string Caption`.
* `int? FileCount`. An `int` works too, but then `NullText` is never shown.
* `Status Status`: the enum of [Translations in code](#translations-in-code), in a file of its own with `using Sundew.GetText;`.
* `LocalizedFormat SignedIn`, set in the constructor:
  `var user = "Ada"; this.SignedIn = LocalizationManager.Current.Format(Texts.Domain, $"Signed in as {user}");`.

XAML uses the manager that is current when it is loaded, the same rule as `L` in C#: `LocalizationManager.Current`, which is
`LocalizationManager.Default` except for XAML loaded inside a `using` of `manager.Use()`. XAML loaded later, such as a dialog opened from
a click after the scope has closed, uses `Default`, and a style setter or resource keeps the manager of the element that first used it.
To switch the language of the whole app, set `LocalizationManager.Default.Culture`.
All forms in the table follow a change of their manager's `Culture`, and of the bound arguments. The arguments are bound inside the
extension. The `Text` of `{sgt:Localize}` and `{sgt:Plural}` is the source text, written in the XAML, while the `Text` of a live text, as in
`{Binding Files.Text}`, is its current translation. A quoted text that starts with a brace needs the escape `{}`, as in `'{}{0} files'`. A
binding cannot stand inside a text, as in `'Hello {Binding UserName}'` (SGT3008): write `'Hello {UserName}'` and give the binding as an
argument.

| Form | Example | Notes |
| ----------- | ----------- | ----------- |
| Text | `Text="{sgt:Localize 'Open file'}"` | Works on any bindable property, such as `Content`, `Header` or a tooltip. A single word needs no quotes. |
| Text in a context | `Text="{sgt:Localize Open, Context=Menu}"` | The context is the `msgctxt`. |
| Element syntax | `<sgt:Localize Text="Cancel" />` | Inside a property element, such as `<Button.Content>`. The arguments can be its children: `<sgt:Localize Text="Signed in as {0}"><Binding Path="UserName" /></sgt:Localize>`. |
| Numbered arguments | `Text="{sgt:Localize 'Signed in as {0}', {Binding UserName}}"` | .NET formats such as `{0:N2}` work, see [Formats in translations](#formats-in-translations). The first four arguments (three for a plural) may be positional; `Argument0=` to `Argument9=` set them by number. An argument may be a constant. |
| Named arguments | `Text="{sgt:Localize '{}{Done} of {Total} files', {Binding Done}, {Binding Total}}"` | An argument is named by the last part of its binding path, so a translation may reorder the names. An argument without a name, such as a constant, `{Binding}` or a path that ends in an indexer, fills only the placeholder with its number; a named placeholder without its argument stays visible. |
| Arguments with a given name | `Text="{sgt:Localize '{}{Who} signed in', {sgt:Arg Who, {Binding UserName}}}"` | For a constant, a binding without a path or a path that does not end in the name. The long form is `{sgt:Arg Placeholder=Who, Value={Binding UserName}}`. |
| Enum | `Text="{sgt:Localize Value={Binding Status}}"` | The enum is declared with `[LocalizedEnum]` in C#. `Context=` replaces the enum's name as the context. |
| Enum in a text | `Text="{sgt:Localize 'Status: {0}', Value={Binding Status}}"` | The Value is `{0}`. |
| Text from a bound string | `Text="{sgt:Localize Value={Binding Caption}}"` | The string is looked up as the text. `sgx` cannot see it here, so mark it in C#: `public string Caption { get; } = Localizable("Open").Id;`. A bound `LocalizableText`, as in `public LocalizableText Caption { get; } = Localizable("Open");`, is looked up in the domain and context it was marked in. |
| Live text | `Text="{sgt:Localize Value={Binding SignedIn}}"` | For a live text made in C#, `{Binding SignedIn.Text}` is simpler (see below). A text that is known only at run time gets its arguments this way too: arguments beside a `Value` without a text are not shown (SGT3026). |
| Text from a converter | `Text="{sgt:Localize Value={Binding Status}, Converter={StaticResource StatusToText}}"` | The converter maps the value to a text and translates nothing (see below). It runs again after a language change, with the new culture. `ConverterParameter=` is passed to it. With a text such as `'Status: {0}'` the result is `{0}`. Not on `sgt:Plural`. |
| Plural | `Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}}"` | `{0}` is the count. `Context=` works here too. `Count` is required (SGT3011): a binding, a number or the name of an argument. |
| Plural with a named count | `Text="{sgt:Plural '{}{FileCount} file', '{}{FileCount} files', Count={Binding FileCount}}"` | The count fills the placeholder with the name of its binding. |
| Plural counted by a named argument | `Text="{sgt:Plural '{}{Done} of {Total} file', '{}{Done} of {Total} files', {Binding Done}, {Binding Total}, Count=Total}"` | `Count` is the name of one of the arguments. |
| Plural without a count yet | `Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, NullText='No count yet'}"` | `NullText` is translated and shown while the count is null. Without it nothing is shown. |
| Style setter | `<Setter Property="Text" Value="{sgt:Localize Ready}" />` | In a `<Style Selector="...">`. With bound arguments, the style sets `x:DataType`. |
| Source of a binding | `Text="{Binding Source={sgt:Localize Open}}"` | For a binding with a converter. Leave out `Path`: the extension fills it, and a compiled binding with a path does not compile here (SGT3302). Bound arguments do not work here (SGT3016). |
| Another domain | `Text="{sgt:Localize Open, Domain=Other}"` | The domain of another project or a registered one, as [in code](#translations-in-code). |
| Text of a library | `Text="{l:Localize Open}"` | For XAML in a library, see below. `{l:Plural}` works in the same way. |

A converter for `{sgt:Localize}` is Avalonia's `IValueConverter`. It does not translate. It returns `Localizable(...)`, which is looked up
in its own domain and context, a string, which is looked up as the text, or an enum. It may also return a live text, which is already
translated: it is shown as its `Text` and followed. In a text such as `'Status: {0}'` a string is not looked up but shown unchanged, so
return `Localizable(...)` there. The converter gets the culture of the language. An example:
```csharp
namespace MyApp;

using System;
using System.Globalization;
using Avalonia.Data.Converters;

public sealed class StatusToText : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        Status.Idle => Localizable("Waiting"),
        Status.InProgress => Localizable("Status", "Working"),
        _ => Localizable("Unknown"),
    };

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
```
The window declares it as a resource:
```xml
<Window xmlns:local="using:MyApp" ...>
  <Window.Resources>
    <local:StatusToText x:Key="StatusToText" />
  </Window.Resources>
</Window>
```
A constant Value, such as `Value=Idle`, reaches the converter as a string.

The `targetType` a converter gets is `object`, not the type of the property, because the result may be a text to translate. A converter
that checks for `string` must accept `object` too. Return `null` for no text. `BindingOperations.DoNothing` and
`AvaloniaProperty.UnsetValue` clear the text as well; they do not keep the old one. When a converter throws or returns a
`BindingNotification` with an error, a trace warning names the converter and the text. It is written once for each type of error, not for
every new value.

A plural made in C#, such as `public LocalizedPlural Files { get; } = LN("{0} file", "{0} files", 1);`, already has its texts and its
count. Show it, like any live text, with `{Binding Files.Text}`; `{sgt:Plural}` is for texts written in XAML. The other way is
`{sgt:Localize Value={Binding Files}}`, which is useful when the property, such as one of type `object`, may also hold an enum or a string
to look up, or when a `Converter` returns the live text.

A live text that reaches `{sgt:Localize}` as the Value, as an argument or from the converter is shown as its current `Text` and never
looked up.
It is followed: when its text changes, the element changes too, also when it changes on another thread. The element keeps the live
text alive, but the live text does not keep the element alive. When the Value changes or the converter returns another live text,
the old one is no longer followed. The Source of a binding does not follow a live text.

A converter in the Value binding itself, `Value={Binding Status, Converter=...}`, also works, but it does not run again after a language
change. Neither does the converter of a plain binding, `Text="{Binding Status, Converter=...}"`: a string that it translated, such as
`L("Waiting").Text`, stays in the old language until the bound value changes. So return `Localizable("Waiting")`, or the live text
`L("Waiting")` itself, as an object and not as a string (`FuncValueConverter<Status, object>`), and give the converter to
`{sgt:Localize}`. The analyzer warns about an `IValueConverter` or a `FuncValueConverter` that returns such a string (SGT0013). It checks
the returned value itself, not a string put together from a translation, a variable or a helper method, and not a multi-value converter. A
converter that returns a translated string does follow the language in `{sgt:Localize Value=..., Converter=...}`; if it is used only
there, switch the warning off with `#pragma warning disable SGT0013`.

An argument may itself be a `{sgt:Localize}` or `{sgt:Plural}`, also one with arguments of its own, as in
`{sgt:Localize 'Found {0}', {sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}}}`. It follows its bindings and a language
change in every form: as a positional argument, as `Argument0=` to `Argument9=`, as the `Value`, as a child and inside `sgt:Arg`.

A text may mix named and numbered placeholders when each number is the placeholder's place in the text, counted from 0. The argument
with that number fills it, whatever name it has: `{sgt:Localize '{}{0} by {Author}', {Binding Title}, {Binding Author}}`. `{0}` can also
take the `Value`. A text such as `'{Title} by {0}'` is shown as written, because `{0}` is in place 1 (SGT3024). In a plural that has
arguments or named placeholders, `{0}` is not the count: write the count's name, such as `{Total}` for `Count={Binding Total}`.

A text follows a language change only on an Avalonia property, in a style setter, as the `Source` of a binding and as an argument of
another translation. Elsewhere it is translated once, when the XAML is loaded: on a plain .NET property and in the `FallbackValue`,
`TargetNullValue`, `StringFormat` or `ConverterParameter` of a binding. The build warns where it can tell (SGT3023).

A library with XAML files gets its own `Localize` and `Plural` extensions, generated in its root namespace, which look the texts up in
the library's domain. Use them in the library's XAML instead of `sgt:Localize` and `sgt:Plural` (SGT3010):
```xml
xmlns:l="using:MyLibrary"
```
The library is set up like the application: it references Sundew.GetText.Avalonia itself and, on Windows, Gettext.Tools, and it has a
`Catalogs` folder of its own. Run `sgx` for the solution, as in `sgx extract Example.slnx` and `sgx add da --input Example.slnx`, which
writes the catalogs of both projects.

`sgx` finds the library of such an extension as XAML does, see [How sgx reads projects](#how-sgx-reads-projects).

Avalonia XAML parsed at run time with `AvaloniaRuntimeXamlLoader` is not supported: the build does not check it and `sgx` does not
extract its texts. Its translations may work without NativeAOT. They then use the domain of the assembly that the loader's `avares://` URI
names, or else the application's, which the generated code of the application sets. An application without that code calls
`LocalizeExtension.SetApplicationDomain(Texts.Domain)` at startup.

The build checks the texts and arguments in XAML. The diagnostics about how a text is shown are:

| Diagnostic | Meaning |
| ----------- | ----------- |
| SGT3002 (error) | A named placeholder has no argument with its name, so it stays visible. |
| SGT3003 (error) | An argument has a name that is in no text of the element, so it is not shown. An argument named by its binding that fills the placeholder with its number is fine. |
| SGT3006 (warning) | An argument of a text with named placeholders has no name, so it fills only the placeholder with its number; name it with `sgt:Arg`. |
| SGT3011 (error) | A plural has no `Count`, or its `Count` is neither the name of an argument nor a whole number. On WinUI, `Count=` takes only a name, and `sgt:Localizations.Value` must not take the place of the count. If the check is off, a plural without a `Count` shows its text untranslated, and nothing or its `NullText` on WinUI. |
| SGT3023 (warning, not on WinUI) | The property cannot be bound, so the text is translated once and does not follow a language change. |
| SGT3024 (warning) | A numbered placeholder in a text with named ones is not at its own number, so the text is shown as written. |
| SGT3025 (warning) | A numbered placeholder has no argument with its number, so it shows nothing, or shares its argument with a named placeholder, so both show the same value. |
| SGT3026 (warning, not on WinUI) | A `{sgt:Localize}` has arguments but no text, so they are not shown. |

### Formats in translations
The source text gives a value its format, as in `L($"{price,12:N2} each")` in code or `'{}{Price,12:N2} each'` in XAML. A translation may
write another format or width in its placeholder, and what the translation writes wins. What it does not write comes from the source
text, the width and the format each by itself:

| In the `msgstr` | Shown |
| ----------- | ----------- |
| `{price}` | As in the source text: `N2` in 12 characters. |
| `{price:N0}` | `N0`, in 12 characters. |
| `{price,0}` | `N2`, without the width. |
| `{price:}` | The plain value without a format, in 12 characters. |

This holds for every placeholder, named or numbered, in code and in XAML, and for each form of a plural. The formats are .NET formats, such
as `N0`, `C` or `d. MMMM yyyy`, and the language's culture applies.

* When the value cannot be shown with the translation's format, such as `{price:D}` for a `double`, the translation is shown with the formats of
  the source text, and a trace message names it once. A misspelt name or a missing brace still shows the source text.
* The `msgid` of a named placeholder has no format, so `$"{price:N2} each"` and `$"{price:C} each"` are one entry, `{price} each`, and a format
  in its translation applies to both. A context separates them: `LC("Total", $"{price:C} each")`.
* A number with two formats or two widths in one source text, such as `'{}{0:d} at {0:t}'`, has no single one to take over: its translation
  writes them too, and when one of them cannot be used, the source text is shown.
* In a plural, a named placeholder takes the format it has in the plural text, for every form. A numbered one takes the format of the source text
  for the count: that of the singular text for 1, else that of the plural text.
* `sgx extract` writes a format that the `msgid` does not show into a comment for the translator, such as `#. Format: {price:N2}`, or
  `#. Format: {price:C} or {price:N2}` when the code uses several. A usage without a format counts as `{price}`; a width is left out. A
  changed format changes only this comment, and no translation becomes fuzzy.
* `msgfmt -c` still checks the names, in the build and in `sgx`, which leave the formats out of the check. A format written for Python, such as
  `{price:.2f}`, or a width that is not a number is reported with its file and line: as the warning SGT2010 when the build compiles the `.po`, as a
  warning by `sgx compile`, and as an error by `sgx stats --check`. `sgx import` imports such a translation as fuzzy.
* In a `.po` file saved in Shift_JIS, GBK, GB18030, Big5 or Johab, `msgfmt -c` still checks the formats too and rejects one such as `{price:N0}`
  (SGT2004); save the file as UTF-8.
* `.po` files that the app reads while it runs are [not checked](#edit-translations-while-the-app-runs).
* Other tools that run `msgfmt -c` themselves or compare placeholders, such as translation editors and translation platforms, may complain about a
  format in a translation. It works all the same.

### Extracting strings
`sgx` (Sundew.GetText.Extractor) reads the C# and XAML files of solutions, projects or folders (the current folder by default) and
keeps the catalogs in step with the code:
```
sgx extract Example.slnx            # one .pot per domain
sgx add da pt-BR --input Example.slnx   # a new da.po and pt-BR.po from every .pot
sgx update Example.slnx             # msgmerge every .po with its .pot
sgx export Example.slnx --language da   # a delta of the untranslated and fuzzy entries, for a translator
sgx import Catalogs/da.delta.po     # the translated delta back into da.po
sgx stats Example.slnx --check      # translated, fuzzy and untranslated counts, and msgfmt -c
sgx compile Example.slnx            # .mo files, for catalogs that are not compiled by the build
```
`extract` reads the calls to the shorthand `L`, `LC`, `LN`, `LNC` and `Localizable`, to the methods of `LocalizationManager` (such as
`Text`, `Plural`, `Format` and `GetString`) and of a catalog, the members of `[LocalizedEnum]` enums, and the texts of the XAML markup
extensions. The methods are recognised by their names alone, so a call to a method of your own that is named `Text`, `Plural` or `Format`,
for example, is read too: give it another name when its strings appear in the `.pot`.

A `.pot` goes to `--catalogs`, else to the folder of an existing
`<Domain>.pot`, else to the folder of the project's first catalog, else to `<project>/Catalogs`. `sgx <verb> --help` lists the options,
and each verb has a short form: `x`, `a`, `u`, `e`, `i`, `s` and `c`.
The other verbs find the `.po` files of a domain next to its `.pot`: `<lang>.po` beside it, or `<lang>/<Domain>.po` or
`<lang>/LC_MESSAGES/<Domain>.po` below it.

`add` starts languages. Each new `.po` goes where the other languages of its `.pot` are, else beside the `.pot`, or into
`<lang>/<Domain>.po` when several `.pot` files share the folder. A `.po` that exists is never changed. Repeat `--input` for each input,
as a second value without a `/` or `.` in it is taken as a language. Name a language as .NET does, such as `pt-BR` or `sr-Latn`; a name
.NET does not know, such as gettext's `sr@latin`, is an error. `sgx` knows the plural rules of gettext and of Unicode CLDR. For another
language, or to use another rule, give the rule yourself, for one language at a time:
```
sgx add <lang> --plural-forms "nplurals=2; plural=(n != 1);"
```

`update`, `stats` and `compile` use GNU gettext's `msgmerge` and `msgfmt`: from `--gettext` when it is given, else (on Windows) from
the newest Gettext.Tools package in the NuGet package folder, else from `PATH`.

`compile` writes each `.mo` next to its `.po`. `compile -o <folder>` writes them below that folder as `<culture>/<domain>.mo`, or
`<culture>/LC_MESSAGES/<domain>.mo` when the `.po` files are laid out so, where `FolderCatalogSource` finds them; a `da.po` beside
`Example.pot` becomes `da/Example.mo`. Name the culture as .NET does, such as `sr-Latn`, not gettext's `sr@latin`, which is not found.

`export -o` writes the deltas to another folder. `import --dry-run` and `add --dry-run` report what they would write, and
`import --machine-translated` keeps every imported entry fuzzy, so nothing machine-translated ships unreviewed. In a continuous
integration build, `extract --check` and `update --check` write nothing and fail when a file would change, and `stats` fails when a
`.po` is out of step with its `.pot`; `stats --check` also runs `msgfmt -c` and checks the
[formats in translations](#formats-in-translations):
```
sgx extract --check
sgx update --check
sgx stats --check
```
When a new text is similar to one that left the code, `update` moves the translation of the old text to the new one as a guess. A guess is
marked fuzzy and stays out of the `.mo`, so users do not see it until a translator has approved it. `update --no-fuzzy-matching` makes no
guesses: a new text starts untranslated, which suits a translator that translates every new text anyway, such as an AI. A translation that is
no longer used, and was not moved, stays in the `.po` as an obsolete entry (`#~`), and comes back when the same text does.
`update --remove-obsolete` deletes these entries.
Give `update --check` the same options as `update`, so that it compares with the same result.

`sgx --version` prints the version of `sgx`.

The exit code is 0 on success, 1 for errors in the sources or a file that `--check` found out of step, 2 for wrong arguments or an input
that cannot be read, 3 when GNU gettext is not found and 4 when a gettext tool fails.

Projects that do not reference Sundew.GetText, and test projects, are skipped. A project is also skipped when it sets
`<SundewGetTextExtract>false</SundewGetTextExtract>`, unless it is named as an input; if such a project has catalogs, every verb says
that it leaves them alone (the build still compiles its `.po` files), and `-v` names every skipped project.
A diagnostic is left out by `#pragma warning disable SGX0001` in the file or by `<NoWarn>$(NoWarn);SGX0001</NoWarn>` in the project,
see [How sgx reads projects](#how-sgx-reads-projects).

| Diagnostic | Meaning |
| ----------- | ----------- |
| SGX0020 (warning) | A XAML `NullText` has braces, which it shows as written: a `NullText` is never formatted. |

#### Your own wrapper methods
The simplest way to call the shorthand by another name is to have the method generated:
```xml
<ItemGroup>
  <SundewGetTextAlias Include="Tr" As="L" Generate="true" />
  <SundewGetTextAlias Include="TrN" As="LN" Generate="true" />
</ItemGroup>
```
```csharp
this.Title = Tr("Open");
this.Greeting = Tr($"Hello {name}");
this.Files = TrN($"{count} file", $"{count} files", count);
```
`Tr` is a method of the generated `Texts` class beside `L`, with the same overloads and the same behavior, and like `L` it needs no class name.
`As` is `L`, `LC`, `LN` or `LNC`; `Include="L" As="Tr"` means the same, and `Include="Tr;Translate"` gives two names. The method is in scope in every file,
so choose a name that is free there: `T` is hidden in a generic type or method with a type parameter `T`, and gettext's `_` cannot be generated,
because every discard (`_ = x`) would become an error. `sgx` and the analyzer treat its calls as calls of `L`. In XAML, `{sgt:Localize}` stays the way to translate. The items may also be in `Directory.Build.props`. When no method can
be generated, the build says why (SGT1005).

##### Wrappers you write yourself
Write the method yourself when it does more than `L` does or has other parameters. It is extracted and checked when it is declared as an alias
in the project, without `Generate`:
```xml
<ItemGroup>
  <SundewGetTextAlias Include="Tr" As="L" />
</ItemGroup>
```
```csharp
public static LocalizedText Tr(string text) => L(text);
```
For `sgx` alone, `sgx extract --alias Tr=L` declares it too; the item wins for the same name. The other order, `Include="L" As="Tr"` or
`--alias L=Tr`, means the same. `As` is the shape of the shorthand the wrapper passes its texts to: `L` (text), `LC` (context, text), `LN`
(text, plural, count) or `LNC` (context, text, plural, count). `sgx` reads the wrapper's body to see
which of its parameters are the context, the text and the plural, so the parameters may be in any order or named, the wrapper may be an
extension method or have overloads, also ones that call each other, and a call `x.Tr("Open")` or `Strings.Tr("Open")` is read like `Tr("Open")`; a call with another
receiver is still read by its name, with an info (SGX0022). When the body has several calls, the first one that passes only parameters on to
the shape of `As` counts, so `context is null ? L(text) : LC(context, text)` is an `LC`. A wrapper that fixes a part itself, such as
`TrMenu(string text) => LC("Menu", text)`, cannot be an alias: call `LC` where the text is. An alias call is extracted into the domain of
the project it is in, see [Wrappers in a shared library](#wrappers-in-a-shared-library).

The analyzer reads the body in the same way. In a declared wrapper it does not report the parameters that carry the context, the text and the
plural (SGT0001), and it checks the wrapper's calls like those of the shorthand: `Tr(name)` is reported, and a placeholder without a value in
a plural is an error (SGT0003), unless the wrapper may fill it in itself, such as with `string.Format`. The parameters may be a `string` or,
for a text with named holes, a `LocalizeFormat`:
```csharp
public static LocalizedText Tr(LocalizeFormat text) => L(text);

public static LocalizedPlural TrN(LocalizeFormat text, LocalizeFormat plural, long count, [CallerArgumentExpression(nameof(count))] string? countText = null)
    => LN(text, plural, count, countText);
```
A `LocalizedPlural` whose `Count` is set later replaces the hole written like the count. Take the text of the count as `TrN` does, so that it
is that of the caller, and declare `TrN` with `As="LN"`.

The analyzer knows which method a call binds, so an unrelated method with the wrapper's name is not checked. A call through an interface or
an abstract method is checked when all its implementations in the project that pass a text on use the parameters alike. An implementation that
passes none on, such as a fake for tests, does not matter. For a wrapper declared in another project or package, whose body is not seen and
which SGT0012 does not report, it checks the texts of a call (that they are constant, and the names of their holes) by the names or the order of the parameters, but not the
plural against its count. SGT0001 stays in a body that does not pass its parameters on unchanged (`L(text.Trim())`), passes them to a local
function under other names, fixes a part, or has another shape than its `As`. A lambda or a member of an `extension` block cannot be an alias.

##### Wrappers in a shared library
A wrapper uses the catalog of the project it is compiled in. So `public static LocalizedText Tr(string text) => L(text);` in a library looks the
texts of an application up in the library's catalog, while `sgx` puts them into the application's: they stay untranslated. Give each project a
wrapper of its own instead, with `Generate="true"` in every project that calls `Tr`, or once in a `Directory.Build.props`. A library that comes as
a package can do it for its applications in its `build/<package id>.props`, so they write nothing:
```xml
<!-- build/MyCompany.Ui.props in the package MyCompany.Ui -->
<Project>
  <ItemGroup>
    <SundewGetTextAlias Include="Tr" As="L" Generate="true" />
  </ItemGroup>
</Project>
```
The application needs a reference of its own to Sundew.GetText, and can leave the wrapper out with `<SundewGetTextAlias Remove="Tr" />` in its
project file. When the library also has a public `Tr` and the application imports its class with `using static`, the call `Tr("Open")` is
ambiguous (CS0121): remove that import. A `using static` inside a namespace wins over the generated `Tr` instead, and SGT0012 reports the call.
The generated method has only the overloads of `L`. When the library's `Tr` takes more, such as arguments for `string.Format`, write a wrapper
of your own for those calls; SGT0012 says so. It is no extension method either: `"Open".Tr()` becomes `Tr("Open")`.

SGT0012 warns about a call of a declared alias that binds to the wrapper of another project. The analyzer does not see the method's body, so it
reports only a method that nothing suggests another catalog for: a static one that takes texts, numbers, a culture or a manager and returns the
translation, in an assembly with catalogs of its own. A method that returns `string` is not reported when the project has a wrapper of that name
that it wrote itself, outside `Texts`, as the method may then be another one. SGT0012 is not reported for the library's own `Texts`, for a method
that shows a translated text, such as `Show(L("Save"))`, for a wrapper that is given its domain (a parameter, a type argument, an object or a
settable `Domain`), nor when the project registers catalogs for the library's domain itself with `LocalizationManager.RegisterCatalogs`. The
analyzer does not see a registration in another project. In that case, or when the text is one of the library's, write `manager.Text("MyCompany.Ui", "Open")`, or switch the warning off with `#pragma warning disable SGT0012` or
`<NoWarn>$(NoWarn);SGT0012</NoWarn>`.

Without a declared alias neither `sgx` nor the analyzer knows that `Tr` translates: the text is in no `.pot`, it shows untranslated, and nothing
is reported.

| Diagnostic | Meaning |
| ----------- | ----------- |
| SGT0012 (warning) | A call of an alias binds to the wrapper of another project, which looks the text up in that project's catalog. Generate the wrapper in this project, call this project's own, or write one that takes the arguments of the call; the message says which. |
| SGT1005 (warning) | No method is generated for a `SundewGetTextAlias` with `Generate`: `Generate` is neither `true` nor `false`, the item names no shape or no method name, the name is a C# keyword, `_` or `nameof`, or is taken in `Texts` (another overload in your own part of the partial class is fine), or `SundewGetTextTexts` is `false`. |
| SGX0008 (warning) | An alias call cannot say what it looks up: the wrapper fixes a part, has another shape than its `As`, its overloads pass their texts differently, or the call gives no text. Or a `{sgt:Localize}` or `{sgt:Plural}` in XAML cannot be read, such as one whose text is a binding, or has neither a text nor a `Value`. Nothing is extracted. |
| SGX0013 (info) | A text is given by a name that is no constant, such as a wrapper's parameter: declare the wrapper as an alias (the message says how). |
| SGX0021 (warning) | A `SundewGetTextAlias` cannot be used (no `As`, two shapes or none, a name `sgx` already extracts) or the same wrapper is given again with another shape, or its `Generate` is neither `true` nor `false`. The analyzer ignores an item that cannot be used without a message. |
| SGX0022 (info) | An alias call read by its name alone: the alias has no declaration in the project and is not generated, the call fits none, or its receiver is not the declaring type. |

#### How sgx reads projects
`sgx` asks MSBuild for the values of each project (`dotnet msbuild -getProperty`, .NET 8 SDK or later, run in the project's folder so
its `global.json` applies). So a `RootNamespace`, `AssemblyName`, reference, item or `NoWarn` set in `Directory.Build.props`, in an
import or with a property, such as `<RootNamespace>Acme.$(MSBuildProjectName)</RootNamespace>`, is seen. A project with
`TargetFrameworks` that references Sundew.GetText is asked once per target framework: a reference of any target framework counts, and
the names come from the first. A reference under a `TargetFramework` condition is seen when the `.csproj` writes it, not when
`Directory.Build.props` does. A project of a solution is asked with the solution's properties, such as `SolutionDir`, as the solution
builds it. A `Directory.Build.rsp` is not read. With `--project`, only the selected projects and the projects they reference are asked.
When MSBuild cannot evaluate a project that `sgx` would extract, `sgx` reads its `.csproj` alone and says so (SGX0023).
With `--no-msbuild`, `sgx` reads only the project file, which is faster but less exact: names and aliases set in `Directory.Build.props` or
imported files are missed, without a warning.

A diagnostic is left out, as the compiler would leave it out, by `#pragma warning disable SGX0001` in the file or by
`<NoWarn>$(NoWarn);SGX0001</NoWarn>` in the project. When `sgx` reads the `.csproj` alone, a `NoWarn` in `Directory.Build.props` is
not seen, and a `NoWarn` under a condition is taken as if the condition were true. As with the compiler, ids in `NoWarn` match in any case and
ids in `#pragma warning` only as written. `sgx` defines no symbols, so a `#pragma` inside `#if DEBUG` is not seen. A file that two
projects compile is left out only when both leave the diagnostic out. Errors are always reported.

`sgx` finds the library of an `{l:Localize}` or `{l:Plural}` (see [Translations in XAML](#translations-in-xaml)) as XAML does.
`using:MyLibrary` is a project that gets the extensions in that namespace: a library with XAML files that references
Sundew.GetText.Avalonia, Sundew.GetText.Wpf or Sundew.GetText.WinUI and does not set `SundewGetTextXaml` or `SundewGetTextXamlExtensions`
to `false`. The XAML file's own project comes first, then the projects it references, then the other input projects. When that still
leaves several, the text is skipped (SGX0024): name the assembly with `clr-namespace:MyLibrary;assembly=MyLibrary`, which is the input
project with that assembly name, or set `Domain=`. On WPF, `clr-namespace:MyLibrary` without `;assembly=` is the XAML file's own project.
On WinUI, reference only the library, or set `Domain=`.

| Diagnostic | Meaning |
| ----------- | ----------- |
| SGX0023 (warning) | MSBuild could not evaluate a project that `sgx` would extract, so its `.csproj` is read alone: values from `Directory.Build.props`, imports and properties are not seen. The message says why. |
| SGX0024 (warning) | A library's `{l:Localize}` or `{l:Plural}` maps the namespace of several input projects that get the extensions, and the projects the XAML file's project references do not decide it. Nothing is extracted; name the assembly (Avalonia), reference only the library (WinUI), or set `Domain=`. |

### Catalogs in the build
A project that references Sundew.GetText (directly, or through a XAML package such as Sundew.GetText.Avalonia) compiles every `.po` file
below its folder with GNU gettext's `msgfmt -c` into `obj` and embeds the `.mo`, so only the `.po` files are kept in source control. The
`.po` files may live in any folder: `Resources/Translations/da/LC_MESSAGES/App.po` is embedded as
`Sundew.GetText.Catalogs/Resources/Translations/da/LC_MESSAGES/App.mo`, and the run time finds a catalog by the end of its path
(`<culture>/<domain>.mo`, `<culture>/LC_MESSAGES/<domain>.mo` or `<culture>.mo`). A `.po` outside the project folder is added with
`<SundewGetTextPo Include="..\Shared\da\App.po" Link="Locales\da\App.po" />`; `sgx`'s `*.delta.po` and `*.rej.po` files are never compiled.
A `.po` in a hidden folder (such as `.l10n`) is not found, as the SDK's own globs skip such folders; list it as a `SundewGetTextPo` item.
`msgfmt` runs only for a `.po` that changed since its `.mo` was written (once per target framework), and fuzzy entries are left out.

On Windows, `msgfmt` comes from the Gettext.Tools package:
```xml
<PackageReference Include="Gettext.Tools" Version="1.0.0" PrivateAssets="all" />
```
Elsewhere, install gettext (`apt install gettext`, `brew install gettext`), or set `GettextToolsDir` to the folder of `msgfmt`.

| Property | Default | Meaning |
| ----------- | ----------- | ----------- |
| `SundewGetTextPoCatalogs` | `Compile` | `Compile` compiles the `.po` files and embeds the `.mo` files, in every configuration; `Embed` embeds the `.po` files themselves, see [Edit translations while the app runs](#edit-translations-while-the-app-runs); `None` leaves them alone. |
| `SundewGetTextLiveCatalogs` | `true` | Only with `Embed`: `false` reads the embedded `.po` files and does not follow the files on disk. |
| `EnableDefaultSundewGetTextPoItems` | `true` | `false` uses only the `SundewGetTextPo` items the project lists. |
| `GettextToolsDir` | set by Gettext.Tools | The folder of `msgfmt`; a folder that does not exist is an error, one without `msgfmt` falls back to `PATH`. |

Committed `.mo` files are embedded with `<SundewGetTextCatalog Include="Locales\**\*.mo" />`.

| Diagnostic | Meaning |
| ----------- | ----------- |
| SGT2001 (warning) | A catalog outside the project folder has no `Link`, so it is embedded without its folders. |
| SGT2002 (warning, WinUI) | A XAML file outside the project folder has no `Link`, so its argument names are not found at run time; give it a `Link`. |
| SGT2003 (error) | `msgfmt` was not found, or `GettextToolsDir` does not exist. |
| SGT2004 (error) | `msgfmt -c` rejected a `.po` file; reported at the file and line. The `.mo` is not written, so the next build checks the `.po` again. |
| SGT2005 (warning) | A committed `.mo` is also built from its `.po`; the `.po` wins and the `.mo` is not embedded. |
| SGT2006 (error) | `SundewGetTextPoCatalogs` is not `Compile`, `Embed` or `None`. |
| SGT2007 (error) | A `SundewGetTextPo` has a `Link` that is rooted or goes up with `..`. |
| SGT2008 (error) | Two `.po` files would be embedded under one name (such as `..\Shared\da\App.po` and `..\Shared\de\App.po` without a `Link`). |
| SGT2009 (error) | A `SundewGetTextPo` names a `.po` file that does not exist, is a folder or cannot be read; `msgfmt` is not started. |
| SGT2010 (warning) | A translation has a format that is written for Python, such as `{price:.2f}`, or a width that is not a number, see [Formats in translations](#formats-in-translations). Reported at the file and line when the `.po` is compiled, so an unchanged build does not repeat it. Where the project makes it an error, with `<WarningsAsErrors>SGT2010</WarningsAsErrors>` or `MSBuildTreatWarningsAsErrors` (`TreatWarningsAsErrors` alone does not), the `.mo` is not written and the next build reports it again. |

### Edit translations while the app runs
A developer who works on translations can build with the `.po` files themselves. The running application then shows each saved change at
once, and the build needs no gettext. This is a setting of that developer's machine: the default, other developers and the continuous
integration build keep compiling `.mo` files.

1. Import a user file at the end of the `Directory.Build.props` beside the solution, unless it does so already. When there is no such file,
   create it, with `<Project>` before this line and `</Project>` after it:
   ```xml
   <Import Project="Directory.Build.props.user" Condition="Exists('Directory.Build.props.user')" />
   ```
   Commit this line, but not the user file: the usual `.gitignore` for .NET leaves out `*.user`.
2. Beside it, write a `Directory.Build.props.user`:
   ```xml
   <Project>
     <PropertyGroup>
       <SundewGetTextPoCatalogs Condition="'$(Configuration)' == 'Debug' OR '$(Configuration)' == ''">Embed</SundewGetTextPoCatalogs>
     </PropertyGroup>
   </Project>
   ```
   The condition keeps a `Release` build, such as that of `dotnet pack` or `dotnet publish`, on `.mo` files. `Configuration` is still empty
   here when neither the command line nor Visual Studio sets it, and becomes `Debug`.

   For a single project, put this content in a `MyApp.csproj.user` beside `MyApp.csproj` instead, and leave out step 1.
3. Build and start the application, with or without the debugger, and switch it to the language.
4. Edit and save a `.po` file: the open windows change. `sgx add nl` adds a language while the application runs, and a
   [language menu](#language-menu) lists it.

What to know:
* Such a build does not check the translations. A placeholder missing from a translation, which fails a normal build (SGT2004), or a format
  written for Python (SGT2010) is not reported. Run `sgx stats --check` before committing; the continuous integration build checks them too.
* A `.po` file saved with an error keeps the texts it had, and `LocalizationManager.CatalogLoadFailed` reports the file and the line. The next
  good save is shown.
* A new text in the code still needs a build, `sgx extract` and `sgx update`.
* Every `.po` file in the folders of the project's catalogs is read, also one that the project leaves out. So the list of languages can be
  longer than in a normal build.
* The assembly holds the full paths of its `.po` files, so do not ship such a build. With `ContinuousIntegrationBuild` set to `true` the paths
  are always left out. Where the files are not found, such as on another machine, the embedded `.po` files are used.
* The files are not followed where the system does not report changes, such as in a folder of the Windows Subsystem for Linux that an
  application on Windows uses. A trace message then names the folder, and `CatalogMode` is `Po`.
* `dotnet build` notices when the user file is added, changed or deleted. Visual Studio, while the solution is open, notices only a change: to
  switch back, change `Embed` to `Compile` in the file, or save `Directory.Build.props` again after adding or deleting the file.

`SundewGetTextPoCatalogs` can also be set for one build (`dotnet build -p:SundewGetTextPoCatalogs=Embed`), as an environment variable, in a
project, or for one project in a `MyApp.csproj.user` beside it, which needs no import. `SundewGetTextLiveCatalogs` set to `false`, or the
AppContext switch `Sundew.GetText.LiveCatalogs` set to `false` at run time, reads the `.po` files that are embedded and follows none.

`LocalizationManager.CatalogMode` says which catalogs the application uses: `Compiled`, `Po` (embedded or in a folder, not followed) or
`LivePo` (followed). It is the highest of these among all registered catalogs, so one project that embeds its `.po` files is enough. An
indicator that shows only when it is not `Compiled`:
```xml
<Window xmlns:core="using:Sundew.GetText" ...>
  <Border IsVisible="{Binding CatalogMode, Source={x:Static core:LocalizationManager.Default},
                              Converter={x:Static ObjectConverters.NotEqual}, ConverterParameter={x:Static core:CatalogMode.Compiled}}">
    <TextBlock Text="{Binding CatalogMode, Source={x:Static core:LocalizationManager.Default}, StringFormat='Catalogs: {0}'}" />
  </Border>
</Window>
```

### Catalogs of referenced assemblies
An assembly registers its embedded catalogs in a generated module initializer. Under the JIT, that runs only when code of the
assembly first runs, so `manager.GetString("Library", "Open")` would not be translated until then. So the module initializer of every
project that references Sundew.GetText also runs those of the referenced assemblies (direct and transitive) that register catalogs.
Such an assembly is marked with `[assembly: AssemblyMetadata("Sundew.GetText.Catalogs", "<domain>")]`, and it is named through one of its
public types. Under NativeAOT, every module initializer runs at startup anyway.

This changes when the code of a referenced assembly starts. Under the JIT, every marked assembly is loaded before `Main`, even one the
app never uses, and all of its module initializers run then, not only the one that registers its catalogs: also your own and those of
other source generators. So a module initializer that needs something `Main` sets up first fails. Such a failure is written with
`Trace.TraceError` before `Main` can add a trace listener, and the assembly's first use then throws a `TypeInitializationException`.
A test project that references an app runs the app's module initializers too. Set `SundewGetTextReferencedCatalogs` to `false` in
such a case.

| Property | Default | Meaning |
| ----------- | ----------- | ----------- |
| `SundewGetTextReferencedCatalogs` | `true` | `false` leaves the referenced assemblies to register their catalogs when their code first runs. |

| Diagnostic | Meaning |
| ----------- | ----------- |
| SGT1004 (info) | A referenced assembly registers catalogs, but it has no public type this assembly can name, it is marked `[Experimental]` or `[RequiresPreviewFeatures]`, or it is referenced through an extern alias only. Its catalogs are registered when its code first runs. |

### Catalogs in a code page charset
Catalogs in UTF-8 need nothing else. For a catalog in a code page charset, such as KOI8-R or CP1251, register the code page
encodings once at startup, before the first translation:
```csharp
using System.Text;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
```
`CodePagesEncodingProvider` is part of .NET 8 and later; on .NET Standard 2.1 it comes from the `System.Text.Encoding.CodePages`
package. Otherwise the catalog is not loaded: its texts show untranslated, and `LocalizationManager.CatalogLoadFailed` reports the
failure. A catalog converted to UTF-8 (`msgconv --to-code=UTF-8` on the `.po` file before `msgfmt`) needs no registration. A `.po` file that
is read at run time follows the same rule. In a `.po` file, name a Windows code page as gettext does, such as `CP1251`: `msgfmt` refuses
`windows-1251`.

### NativeAOT
The translations in code, `LocalizationManager`, the embedded catalogs, the plural rules and the XAML markup extensions work under NativeAOT
and trimming (not on WPF, which supports neither). An application published trimmed or with NativeAOT does not contain the code that follows
`.po` files, unless its project embeds them. `CatalogManager.Catalog` does not work there, because it needs the calling assembly: use
`CatalogManager<TEnum>.Catalog` or `CatalogManager.GetCatalog(...)`. A reflection binding in a translation is empty under NativeAOT; use
compiled bindings (SGT3301).

### Generator and XAML properties
The generators read these properties of the project. A property the project does not set has the default.

| Property | Default | Meaning |
| ----------- | ----------- | ----------- |
| `SundewGetTextTexts` | `true` | `false` generates no `Texts` class. |
| `SundewGetTextGlobalUsing` | `true` | `false` leaves out the `global using static` of `Texts`, so the shorthand needs `Texts.L(...)` or a `using static`. |
| `SundewGetTextEnumTexts` | `true` | `false` generates no texts for the `[LocalizedEnum]` enums of the project. |
| `SundewGetTextPluralRules` | `false` | `true` generates C# for the plural formulas of the project's `.po` files that are not built in (SGT1201 to SGT1203 report a bad `Plural-Forms` header). |
| `SundewGetTextXaml` | `true` | Read by the XAML packages, such as Sundew.GetText.Avalonia: `false` turns off the XAML scan: no XAML checks and no extensions of a library. |
| `SundewGetTextXamlExtensions` | `true` | Read by the XAML packages: `false` generates no `Localize` and `Plural` for a library. |
| `SundewGetTextExtract` | | Read by `sgx`: `false` skips the project, see [Extracting strings](#extracting-strings). |

## Differences on WPF
Reference Sundew.GetText.Wpf instead of Sundew.GetText.Avalonia. The markup extensions, `xmlns:sgt` and the forms in
[Translations in XAML](#translations-in-xaml) are the same. WPF has no compiled bindings, so leave out `x:DataType`. The other differences:

* A namespace is written with `clr-namespace:`: `xmlns:local="clr-namespace:MyApp"` for the application, `xmlns:l="clr-namespace:MyLibrary"`
  in the XAML of a library, and `xmlns:core="clr-namespace:Sundew.GetText;assembly=Sundew.GetText"` for `LocalizationManager`.
* A [language menu](#language-menu) needs no `ItemTemplate`: `DisplayMemberPath="NativeName"` on the `ComboBox` shows the names. It shows no
  validation error when the chosen language comes back. When `Culture` changes to one that is not in the list, a menu bound to the manager
  itself keeps showing the previous language.
* A converter implements `System.Windows.Data.IValueConverter`, whose method is
  `object Convert(object value, Type targetType, object parameter, CultureInfo culture)`. `Binding.DoNothing` and
  `DependencyProperty.UnsetValue` clear the text. A converter has no error to return here, so the trace warning is for one that throws.
* A text follows a language change only on a dependency property, in a style setter, as the `Source` of a binding and as an argument of
  another translation. It is also translated once in the `Value` of a trigger or a `Condition` (SGT3023).
* In a binding with a translation as its `Source`, a written `Path` is `Path=Text`.
* A quoted text that lacks the escape `{}`, such as `'{0} files'`, fails with an error of the XAML compiler, MC3074 (the tag '0' does not
  exist).
* A translation that is an argument of another one works as on Avalonia. But a `{sgt:Localize}` with arguments or a `Value`, or a
  `{sgt:Plural}`, cannot be a child of a `MultiBinding` or `PriorityBinding` that you write, because WPF takes only a `Binding` there:
  loading the view throws a `NotSupportedException`. Write the whole text as one `{sgt:Localize}`, with the inner one as an argument.
* For the same reason a `MultiBinding` or `PriorityBinding` cannot be an argument. A `{DynamicResource}` cannot be one either: use
  `{StaticResource}`. A `{TemplateBinding}` works as a positional argument, also inside a positional `{sgt:Arg W, {TemplateBinding Tag}}`,
  but not as `Argument0=`, `Value=`, `Count=` or a child (SGT3203, an error). So in a `ControlTemplate`, give a plural its count as an argument
  and name it: `{sgt:Plural '{}{FileCount} file', '{}{FileCount} files', {TemplateBinding FileCount}, Count=FileCount}`. A `Value` takes
  `{Binding Status, RelativeSource={RelativeSource TemplatedParent}}`, which works in the other places too.
* XAML that the generator never sees, such as XAML loaded with `XamlReader`, is translated in the application's domain, which the generated
  code of the application sets. An application without that code calls `LocalizeExtension.SetApplicationDomain(Texts.Domain)` at startup.
* WPF supports neither trimming nor NativeAOT.

An indicator for [`CatalogMode`](#edit-translations-while-the-app-runs) that shows only when it is not `Compiled`:
```xml
<Border xmlns:core="clr-namespace:Sundew.GetText;assembly=Sundew.GetText">
  <Border.Style>
    <Style TargetType="Border">
      <Style.Triggers>
        <DataTrigger Binding="{Binding CatalogMode, Source={x:Static core:LocalizationManager.Default}}" Value="Compiled">
          <Setter Property="Visibility" Value="Collapsed" />
        </DataTrigger>
      </Style.Triggers>
    </Style>
  </Border.Style>
  <TextBlock Text="{Binding CatalogMode, Source={x:Static core:LocalizationManager.Default}, StringFormat='Catalogs: {0}'}" />
</Border>
```

## Differences on WinUI
Reference Sundew.GetText.WinUI instead of Sundew.GetText.Avalonia, and declare the namespace as WinUI does:
```xml
xmlns:sgt="using:Sundew.GetText"
```
WinUI's markup extensions take neither positional arguments nor bindings. So the text is always named (`Text=`), as in
`{sgt:Localize Text='Open file'}`, and the arguments are bound to attached `sgt:Localizations` properties of the same element. A quoted
text that starts with a brace needs the escape `\` instead of `{}`, as in `'\{0} files'`. Without it the build fails with an error of the XAML
compiler, WMC9997.

### WinUI forms
The forms are those of [Translations in XAML](#translations-in-xaml), whose notes on what each form does apply here too:

| Form | Example | Notes |
| ----------- | ----------- | ----------- |
| Text | `Text="{sgt:Localize Text='Open file'}"` | The text is always named. |
| Text in a context | `Text="{sgt:Localize Text=Open, Context=Menu}"` | |
| Element syntax | `<sgt:LocalizeExtension Text="Cancel" />` | The element has the long name, `LocalizeExtension`. |
| Numbered arguments | `Text="{sgt:Localize Text='Signed in as {0}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.UserName, Mode=OneWay}"` | `Argument0` to `Argument9`. |
| Named arguments | `Text="{sgt:Localize Text='\{Done} of {Total} files'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done, Mode=OneWay}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total, Mode=OneWay}"` | |
| Arguments with a given name | `<sgt:Localizations.Arguments><sgt:Arg Placeholder="Who" Value="{x:Bind ViewModel.UserName, Mode=OneWay}" /></sgt:Localizations.Arguments>` | A child of the element with `Text="{sgt:Localize Text='\{Who} signed in'}"`. |
| Enum | `Text="{sgt:Localize}" sgt:Localizations.Value="{x:Bind ViewModel.Status, Mode=OneWay}"` | |
| Enum in a text | `Text="{sgt:Localize Text='Status: {0}'}" sgt:Localizations.Value="{x:Bind ViewModel.Status, Mode=OneWay}"` | |
| Text from a bound string | `Text="{sgt:Localize}" sgt:Localizations.Value="{x:Bind ViewModel.Caption, Mode=OneWay}"` | |
| Live text | `Text="{sgt:Localize}" sgt:Localizations.Value="{x:Bind ViewModel.SignedIn, Mode=OneWay}"` | Simpler: `Text="{x:Bind ViewModel.SignedIn.Text, Mode=OneWay}"`. |
| Text from a converter | `Text="{sgt:Localize Converter={StaticResource StatusToText}}" sgt:Localizations.Value="{x:Bind ViewModel.Status, Mode=OneWay}"` | |
| Plural | `Text="{sgt:Plural Text='\{0} file', PluralText='\{0} files'}" sgt:Localizations.Count="{x:Bind ViewModel.FileCount, Mode=OneWay}"` | A number is written as `sgt:Localizations.Count="2"`: `Count=` takes only the name of an argument. |
| Plural counted by a named argument | `Text="{sgt:Plural Text='\{Done} of {Total} file', PluralText='\{Done} of {Total} files', Count=Total}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done, Mode=OneWay}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total, Mode=OneWay}"` | |
| Plural without a count yet | `Text="{sgt:Plural Text='\{0} file', PluralText='\{0} files', NullText='No count yet'}" sgt:Localizations.Count="{x:Bind ViewModel.FileCount, Mode=OneWay}"` | |
| Style setter | `<Setter Property="Text" Value="{sgt:Localize Text=Ready}" />` | Named arguments in a setter need `sgt:Localizations.Arguments` on the styled elements (SGT3107). |
| Source of a binding | `Text="{Binding Source={sgt:Localize Text=Open}}"` | If you write the `Path`, it is `Path=Text`. Not in a style setter, where it never updates (SGT3105). |
| Translation as an argument | `Text="{sgt:Localize Text='Status: {0}'}" sgt:Localizations.Argument0="{sgt:Localize Text=Open}"` | For an inner text without arguments. It follows a language change too. |
| Another domain | `Text="{sgt:Localize Text=Open, Domain=Other}"` | |
| Text of a library | `Text="{l:Localize Text=Open}"` | With `xmlns:l="using:MyLibrary"`, as on Avalonia. |

* The names of named arguments come from a source generator that reads the project's XAML files. When one file uses the same text twice
  with the arguments in a different order, give both elements an `x:Name` (SGT3007).
* The generated code also updates a plain .NET property of type `string` or `object` after a language change.
* A `{sgt:Localize}` inside another markup extension is translated once, except as the `Source` of a binding (SGT3103).
* A converter implements `Microsoft.UI.Xaml.Data.IValueConverter`, whose method is
  `object Convert(object value, Type targetType, object parameter, string language)`. It gets the name of the language's culture as its
  `language`.
* A WinUI `Window` has no resources, so the converter is a resource of a `Page` or of the `Application`.
* XAML that the generator never sees, such as XAML loaded with `XamlReader`, is translated in the application's domain, which the generated
  code of the application sets. An application without that code calls `LocalizeExtension.SetApplicationDomain(Texts.Domain)` at startup.
  A property in such XAML that is neither a WinUI property nor one that the application's compiled XAML knows is translated once, and a
  trace warning says so; keep it live with `[assembly: LocalizableProperty(typeof(MyControl), nameof(MyControl.Caption))]`.

### WinUI threads
A binding to `LocalizationManager.Default.Culture` follows only changes made on the UI thread, so set `Culture` there: on another thread the
language changes too, but the setter then throws the exception of the bound control, and the task of `SetCultureAsync` fails with it.

### WinUI language menu
Use a view model: a menu bound to the manager itself does not follow a change made on another thread, and with `{x:Bind}` it sets
`Culture` back when the list does not have it. Under NativeAOT, a menu with `{Binding}` is empty, and `{x:Bind}` to `AvailableCultures`
itself throws. The view model is the one of [Language menu](#language-menu) with two changes.

A binding does not bring a change from another thread to the UI thread, such as a language that is added while the application
[follows its `.po` files](#edit-translations-while-the-app-runs). The binding then throws, which is only traced, and the menu keeps its old
list. So create the view model on the UI thread, and let its constructor send the changes there. NativeAOT also needs a list type that the
application creates itself. Replace these two members of the view model:
```csharp
public LanguageMenu()
{
    // Keeps this object alive as long as the manager, so create one for the application.
    var dispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
    this.manager.PropertyChanged += (_, _) => dispatcherQueue.TryEnqueue(() =>
    {
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.Languages)));
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.Selected)));
    });
}

public List<CultureInfo> Languages => this.manager.AvailableCultures.ToList();
```
The menu, where `Menu` is a property of the page or window that returns the view model:
```xml
<ComboBox xmlns:globalization="using:System.Globalization"
          ItemsSource="{x:Bind Menu.Languages, Mode=OneWay}"
          SelectedItem="{x:Bind Menu.Selected, Mode=TwoWay}">
  <ComboBox.ItemTemplate>
    <DataTemplate x:DataType="globalization:CultureInfo">
      <TextBlock Text="{x:Bind NativeName}" />
    </DataTemplate>
  </ComboBox.ItemTemplate>
</ComboBox>
```

### WinUI indicator for CatalogMode
Set the text from code, and handle `PropertyChanged` through the window's `DispatcherQueue`. The event may be raised on another thread,
where setting the text or a binding to `CatalogMode` throws; that is only traced, and the old text stays. With a `TextBlock` named
`Catalogs`:
```csharp
public MainWindow()
{
    this.InitializeComponent();
    this.ShowCatalogMode();
    LocalizationManager.Default.PropertyChanged += (_, _) => this.DispatcherQueue.TryEnqueue(this.ShowCatalogMode);
}

private void ShowCatalogMode() => this.Catalogs.Text = "Catalogs: " + LocalizationManager.Default.CatalogMode;
```

## Coming from GetText.NET
Sundew.GetText keeps the catalog API of GetText.NET, with these differences:
* The package is Sundew.GetText, and the namespaces start with `Sundew.GetText` instead of `GetText`, such as `Sundew.GetText.Loaders`
  and `Sundew.GetText.Plural`.
* The catalog methods take an interpolated string as `LocalizeFormat` instead of `FormattableString`. An interpolated string written in the call
  still compiles, and it is still looked up by its numbered format. A `FormattableString` variable no longer compiles: format it first,
  or pass the interpolated string in the call.
* `sgx` replaces GetText.NET's extractor. It extracts `$"Hello, {name}!"` as `Hello, {name}!`, which the catalog API does not find, see
  below.
* The lowest target is .NET Standard 2.1, so .NET Framework is not supported. Projects build with the .NET 11 SDK and C# 10 or later.
* Plural formulas evaluate the count as unsigned, as GNU gettext does: a negative count is read as a large positive one.
* `MoLoader` uses the `Plural-Forms` header of every catalog, so `MoAstPluralLoader`, `AstPluralRuleGenerator` and the `Plural.Ast` types are
  gone. A plural rule generator is used only for a catalog without a valid header. The default one differs from GetText.NET's for
  twelve languages: for Arabic, Icelandic, Latvian and Welsh it has the formulas gettext catalogs commonly use, for Brazilian Portuguese,
  Hungarian, Irish and Turkish the ones that GNU `msginit` writes into a new catalog, and for Azerbaijani, Georgian, Kannada and Persian
  the ones that `sgx add` writes.
* `MoFileParser` and `MoFile` are not public. A catalog is read in the charset its `Content-Type` header names, or as UTF-8 when it names
  none.
* `GetParticularPluralString(context, text, pluralText, n)` fills in the count for `{0}`, as `GetPluralString(text, pluralText, n)` does,
  and neither throws for a translation with a malformed placeholder.
* The API is annotated for nullable reference types.
* GetText.NET's Windows Forms support is not part of Sundew.GetText.

New code is better off with the translations of [Translations in code](#translations-in-code): they follow a language change, and they
use the catalogs that the build embeds.

### The Catalog API
The catalog API does not follow a language change. A catalog holds the translations of one domain for one culture. The `.mo` file is
looked up as `<localeDir>/<culture>/<domain>.mo`, where the culture folder is tried as `ru_RU`, `ru-RU` and `ru` in that order. Only
`.mo` files on disk are found, not the catalogs that the build embeds. Run `sgx compile -o locales` in the project's folder: a `ru.po` beside
`Example.pot`, or a `ru/Example.po` below it, becomes `locales/ru/Example.mo`. A `ru/LC_MESSAGES/Example.po` keeps its `LC_MESSAGES`
folder, where `FolderCatalogSource` finds it but `Catalog` does not. Then ship the folder with the application, for example with
`<None Include="locales\**\*.mo" CopyToOutputDirectory="PreserveNewest" />`. A relative `localeDir` is read from the current folder.
```csharp
using System.Globalization;
using Sundew.GetText;

var name = "Ada";
var count = 5;
ICatalog catalog = new Catalog("Example", "./locales", new CultureInfo("ru-RU"));

string greeting = catalog.GetString("Hello, World!");
string message = catalog.GetString("Hello, {0}!", name);
string files = catalog.GetPluralString("{0} file", "{0} files", count);
string menu = catalog.GetParticularString("Menu", "Open");
```
A `.po` file is read with `new Catalog(new PoLoader("locales/ru.po"), new CultureInfo("ru-RU"))`, with `using Sundew.GetText.Loaders;`. A
malformed one throws a `CatalogLoadingException` with the line number.

Interpolated strings are looked up by their numbered format here: `$"Hello, {name}!"` is looked up as `Hello, {0}!`, but `sgx` extracts it
as `Hello, {name}!`, so its translation is not found. Write the numbered format, as above. A translation is formatted as it is written:
[Formats in translations](#formats-in-translations) does not apply here.

`CatalogManager.Catalog` caches one catalog per domain and `CultureInfo.CurrentUICulture`, which `LocalizationManager.Default.Culture`
sets too when `LocalizationManager.Default.SynchronizeUICulture` is `true`. By default the domain is the name of the calling assembly;
`CatalogManager.SetCatalogDomainPattern` sets a fixed domain or a pattern and the locale folder. Under NativeAOT, where the calling
assembly is not known, use `CatalogManager<TEnum>.Catalog`, where `TEnum` is an enum of the assembly whose catalog is used, or
`CatalogManager.GetCatalog(assembly)` or `CatalogManager.GetCatalog(domain)`.

## Credits
* [NGettext](https://github.com/VitaliiTsilnyk/NGettext), copyright (c) 2012 Vitaly Zilnik.
* [GetText.NET](https://github.com/perpetualKid/GetText.NET), copyright (c) 2020 perpetualKid.

Both are licensed under the MIT license, as is Sundew.GetText. See [LICENSE](https://github.com/sundews/Sundew.GetText/blob/main/LICENSE).
