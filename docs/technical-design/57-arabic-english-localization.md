# TD-57 — Arabic and English Localization

**Status:** Owner-approved decision (2026-12-27); stages 1 and 2 and the `Branch.Name` part of stage 3 are implemented
**Depends on:** AGENTS.md (Arabic and English localization governance), TD-07, TD-54 and TD-56
**Scope:** User-facing messages of Central.Api and Branch.Api, bilingual business data, and the contract with the future frontends.

## State before this decision

Inspected on 2026-12-27, before implementation:

- Neither host has request localization, resources or `Accept-Language` handling. Every API message is English.
- The repository has no frontend project. Branch.Api has no endpoints.
- `LocalizedString` is used by Product Catalog only. It requires both languages, and responses return both.
- Catalog search already matches the Arabic and the English name.

Messages reach a client from these sources:

| Source | Stable identifier today | What is missing |
|---|---|---|
| Application errors (`BrandErrors` and similar) | Specific code, such as `Brand.CodeInUse` | Values are already merged into the English text |
| Domain rule rejections (409) | Only `Product.RuleViolation` for every rule of the aggregate | A code for each rule |
| Domain and value object input rejections (400) | Only `Validation` | A key for each message |
| FluentValidation | Built-in rule codes; custom rules have only text | Codes for custom rules |
| ASP.NET Core model state | None | Localized text |
| Status responses, save conflicts and ASP.NET Core Identity | Specific codes | Localized text |

The main gap is in Domain. Its exceptions carry English text without an identifier. Central.Domain has at least 520 distinct messages and Branch.Domain at least 310, and most belong to modules that no API exposes yet.

## Decisions

### 1. Language selection

- `Accept-Language` is the only source. The query string and cookie providers of ASP.NET Core are removed.
- Supported languages are `ar` and `en`, and regional values such as `ar-JO` use their parent. Anything else falls back to Arabic.
- Only the UI culture changes. The formatting culture stays invariant, so the language never changes how numbers and dates are read or written.
- Responses carry `Content-Language`.
- Localization runs before `UseApiErrorResponses`. A test showed that when it runs after the exception handler, error responses lose the requested language.
- Both hosts use one registration in `Supermarket.Infrastructure.Shared`.

### 2. Where translation happens

- Domain and Application produce a stable key and values, never a translated message. `ApiErrorResponses` translates in one place.
- `Error` gains a message key and a list of values. The key is the existing `Code`, except for input errors: their public code stays `Validation`, and the key selects the message.
- `Error.Description` stays English and serves logs and the setup command. Log messages are not translated.
- The JSON shape of `ApiResponse` does not change.

### 3. Domain rejections

`Supermarket.Domain.Shared` has two exceptions, each with a code and values:

| Type | Base type | Result |
|---|---|---|
| `InvalidInputException` | `ArgumentException` | 400 |
| `RuleViolationException` | `InvalidOperationException` | 409 |

They keep the current base types, so converted and unconverted code work side by side. Only modules that an API exposes are converted, each as part of its own slice. Conditions, types of result and business rules do not change.

An unconverted rejection returns a general localized message with the existing `RuleViolation` or `Validation` code, and its English text goes to the log.

This changes public codes: a broken product rule returns a specific code such as `Product.UnitCodeExists` instead of `Product.RuleViolation`. No client exists yet, so this is the cheapest time to do it.

**Alternative considered:** use the English text as the translation key. It needs no Domain change, but editing a sentence silently breaks its translation, and messages that contain values cannot be matched.

### 4. Validation messages

- Custom FluentValidation rules get a code through `WithErrorCode`. `RequestValidator` passes the rule code and its values on.
- FluentValidation includes Arabic text, but it puts the English property name inside the sentence. The project uses its own text without the property name, because `field` already identifies the input.
- Model state messages, including paging limits and unreadable JSON, use the same resources.

### 5. Resources

- Use the ASP.NET Core localizer and `.resx` files. No package is added.
- Shared technical messages live in `Supermarket.Infrastructure.Shared`. Business messages live with their module in the API project.
- The default file is Arabic, with an `en` file beside it.
- Startup fails when a key exists in one language only, in two files, or with different values in the two languages. A key missing from both returns the general message for its status and writes a warning.
- Messages do not show internal identifiers. For example, "The brand does not exist." replaces the text that contains a GUID.

### 6. Business data

- Responses keep returning both values of a `LocalizedString`. Editing needs both, and the client shows the one it needs.
- Mappings, required values and column lengths stay as they are. There are no translation tables.
- These names are stored in one language but can be shown to customers. They become `LocalizedString` before the first migration, while no stored data exists:

| Field | Where a customer sees it |
|---|---|
| `Branch.Name` | Pickup choice and invoices |
| `DeliveryCity.Name` and `DeliveryArea.Name` | Checkout |
| `Promotion.Name` and `Promotion.Description` | Online store and invoices |
| `PaymentProvider.Name` | Checkout |

- Names of people, warehouses, assets, devices and expense categories stay in one language, as do notes and complaint text.
- Core role and permission names are translated by the client from their stable codes.
- Branch projections that copy a converted field need the same change when synchronization is designed.

### 7. Frontend contract

- The client must always send `Accept-Language` from the saved preference. Otherwise the browser sends its own language, and an Arabic user with an English browser gets English messages.
- The client handles RTL and LTR, dates, numbers, currency and the saved preference. It makes decisions from `code` and `field`, never from message text.
- The choice between Angular's built-in localization and a runtime library belongs to the frontend design. A library needs the dependency review in TD-34.

## Implementation plan

| Stage | Work | Result |
|---|---|---|
| 1. Foundation | Language selection in both hosts, `Error` keys and values, resources, status, save conflict, model state and validation messages | Every general message is available in both languages |
| 2. Exposed modules | The two Domain exceptions; Product Catalog, sessions and accounts; module resources | Every message the current API can return is available in both languages |
| 3. Business data | `Branch.Name` now, because it is already mapped; the other fields in the slice of their module | Bilingual names before the first migration |
| 4. Later slices | Each new module arrives with codes and both resource files | No untranslated messages are added |
| 5. Frontend | Follows its own design when the project exists | Interface in both languages |

Stages 1 and 2 change no table. Stage 3 changes the model, and any migration still needs its own approval.

## Verification

The solution has no test projects, so each stage is checked through the real API on a temporary database:

- Arabic, English, a missing header, an unsupported language and regional values.
- The same request returns the same status, `code` and `field` in both languages.
- No Arabic response contains English sentences, exception text or parameter names.
- Exceptions, 401, 403, 404 and 429 responses follow the requested language.
- Decimals and dates are read the same way in both languages.
- Both `LocalizedString` values are unchanged after a save and a read.
- The generated database script is unchanged after stages 1 and 2.

## How to add a message

1. In Domain, throw `RuleViolationException` or `InvalidInputException` with a code such as `Product.UnitCodeExists`. In Application, use the code of the `Error`. In a validator, use `WithMessageKey`.
2. Add the code to both files of the module, for example `ProductCatalogMessages.resx` and `ProductCatalogMessages.en.resx`. General input messages use `ValidationMessageKeys` and `SharedMessages`.
3. Pass the values that the message shows, in the order of its placeholders.
4. For a new module, add its message type to `AddApiLocalization` in the host.

A code without a message is not detected at startup. The client gets the general message and the log gets a warning, so check the log when a module is tried.

## Implementation notes

- Required values are checked by the Application validators only. The implicit check of ASP.NET Core is off, because its message cannot be translated. Every write Request therefore needs a validator for its required values.
- `Supermarket.Infrastructure.Shared` does not reference Domain, so each host tells `AddApiConventions` how to read a rejected value object. Central uses `DomainRejections.ToError`. Branch returns the general message until one of its requests carries a value object.
- The Domain methods for product attributes, media and branch availability keep uncoded rejections, because no endpoint uses them. So do the guards that only a programming error can reach.

## Not covered

- Arabic search that treats forms such as `أ` and `ا` as the same letter.
- Printed receipts, reports, SMS and email.
- A language preference stored on the employee or customer account.
- The terminal text of the setup command, which stays English.
