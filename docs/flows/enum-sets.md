# Enum sets

_Step 3 of 11 in the [reading order](../README.md#reading-order)._

`AddEnum<TEnum>(key)` serves a C# enum as a set, so the front end never keeps its own copy.

```csharp
public enum FileKind
{
    Csv = 1,
    Xlsx = 2,
    PdfReport = 3,

    [Obsolete("Use PdfReport.")]
    Pdf = 4,
}

builder.Services.AddLookups()
    .AddEnum<FileKind>("file-kind", labels: new Dictionary<string, string> { ["Csv"] = "CSV", ["Xlsx"] = "Excel" });
```

```json
{ "key": "file-kind", "entries": [
  { "value": "1", "name": "Csv", "label": "CSV" },
  { "value": "2", "name": "Xlsx", "label": "Excel" },
  { "value": "3", "name": "PdfReport", "label": "Pdf Report" }
] }
```

## How each entry is made

```mermaid
flowchart TD
    A[Public fields of TEnum] --> B{Marked Obsolete or isRetired?}
    B -- yes --> X[Left out, number stays reserved]
    B -- no --> C[value = number, or the name with EnumValuesByName; name = C# name]
    C --> D[label = Humanize name]
    D --> E{labels has the name?}
    E -- yes --> F[label replaced]
    E -- no --> G[label kept]
    F --> H[attributes from the attributes function, empty map stored as none]
    G --> H
    H --> I[Ordered by number, then name]
```

- **Value** is the member's number as text, because that is what most APIs store and send. For an API that reads
  enums by name, see [Values by name](#values-by-name).
- **Name** is the C# name. Branch on it in client code (`entry.name === 'Csv'`): it survives a relabel.
- **Label** is the name split into words, keeping acronym runs whole: `DateTime` reads "Date Time", `URLPath` reads
  "URL Path". The `labels` map overrides it by name.
- **Order** is by number, then name, so moving members around in the source never changes the ETag.
- **Aliases** (`Navy = Blue`) are separate entries with the same value; `lookupLabel` in Angular shows the first.

## Values by name

An API that reads enums by name (`JsonStringEnumConverter`) rejects `"5"`. Two ways to send names:

- **On the server, for every client:** turn on `EnumValuesByName`. Each enum entry's value becomes its name, so any
  client that sends an entry's value (Flutter, a generated client, a plain `<select>`) sends the name.

  ```csharp
  builder.Services.AddLookups(options => options.EnumValuesByName = true)
      .AddEnum<Priority>("priority");
  ```

  ```json
  { "value": "High", "name": "High", "label": "High" }
  ```

- **On the server, for one set:** pass `valuesByName` to `AddEnum`. It wins over the option either way, so one set can
  move to names, or stay on numbers, without changing the values or the ETag of the others.

  ```csharp
  builder.Services.AddLookups()
      .AddEnum<Priority>("priority", valuesByName: true)   // "High"
      .AddEnum<FileKind>("file-kind");                     // 0, 1, 2
  ```

- **In the clients only:** keep numbers and bind `enumOptions('priority')` in the JavaScript or Dart client or the
  Angular stores, which values each option by name.

With `EnumValuesByName` on, `options()` and `enumOptions()` give the same options, and `label('priority', 'High')`
finds the label; a number such as `label('priority', 5)` no longer matches and returns the fallback. Order, labels,
attributes and retired members work as before. Sets from your own providers keep the values they return. Turning it on
changes the ETag of the sets it moves, so clients reload them once.

## Retired members

A member marked `[Obsolete]` is left out of the set. Old rows that still hold its number keep working on the server,
but nobody can pick it again. To retire members without `[Obsolete]`, pass `isRetired`:

```csharp
.AddEnum<Plan>("plan", isRetired: plan => plan is Plan.Legacy2019 or Plan.Legacy2021)
```

Retired members are left out by default, so an old row shows its raw value unless the screen passes a fallback:
`lookups.label('plan', row.plan, 'Retired plan')`.

To show the real label on old rows, keep retired members in the set. Each one is sent with the attribute
`"retired": "true"`: `label()` still finds it, while `options()` and `enumOptions()` in the JavaScript, Angular and
Dart clients leave it out, so nobody can pick it for a new row.

```csharp
builder.Services.AddLookups(options => options.KeepRetiredEnumMembers = true)   // every enum set
    .AddEnum<Plan>("plan")
    .AddEnum<Priority>("priority", keepRetired: false);                        // this set: left out
```

`keepRetired` on `AddEnum` wins over the option either way. `[Obsolete]` aliases of a current member, such as
`[Obsolete] Minor = Low`, are always left out, so one value never has two labels. Clients older than
`@masonlab/lookups` 0.3.0 and `@masonlab/ng-lookups` 0.3.0 don't read the mark and would offer retired members as
options: update them before you turn this on. Your own code can test an entry with `isRetiredLookup(entry)`
(JavaScript, Dart) or `EnumLookups.IsRetired(entry)` (.NET).

## Attributes

Give entries facets the client needs, such as a badge colour:

```csharp
.AddEnum<Priority>("priority", attributes: priority => priority switch
{
    Priority.High => new Dictionary<string, string> { ["colour"] = "red" },
    _ => null,
})
```

Entries without attributes omit the `attributes` property in JSON, and add nothing to the ETag.

## Without the builder

`EnumLookups.From<TEnum>()` (with `keepRetired`), `EnumLookups.Relabel(entries, labels)` and
`EnumLookups.Humanize(name)` are public, for a provider of your own that mixes enum and table sets.

## Previous and next

- Previous: [The catalogue and its ETag](catalogue-and-etag.md)
- Next: [Table sets](table-sets.md)
