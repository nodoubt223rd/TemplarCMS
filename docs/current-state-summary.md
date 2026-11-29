## Template composition correction (2026-09-16)

Item is now the domain base type. Standard inherits the eight reusable system section templates; Template and Folder inherit Standard. Page is seeded as an editable authored template and inherits Standard. Template definitions expose a separate defining template ID. Existing installations need the explicit JSON/content-ID conversion before deployment; see [ADR-0013](decisions/ADR-0013-items-and-template-composition.md).

# TemplarCMS - Current State Summary

## Five-role directory contract (TEM-13)

The directory uses the five catalog entries from
[ADR-0009](adr/ADR-0009-target-role-catalog-contract-and-boundary-validation.md).
The API exposes labels, descriptions, and assignment availability. Author,
Developer, FormsEditor, and TemplarAdmin can be assigned; planned
MarketingAutomationEditors can only be preserved or removed from an existing
profile. Empty and multiple direct memberships are valid. Unknown, retired,
duplicate, or incorrectly cased role keys return 400 ProblemDetails; updates
retain revision conflicts and the ManageUserDirectory operator policy.
The admin consumes that metadata through an unordered checkbox selector.
Storage remains a JSON array of string keys for both SQLite and SQL Server,
with no seeded accounts or schema change. Affected disposable review directory
records must be reset before running this catalog; no legacy mapping is provided.

## Content editor section grouping

The content editor shows Content first, followed by all custom sections from the
effective template (including inherited sections), then system-owned sections.
Section sort order applies within each group; fields remain together within their
section. Stored fields absent from the effective template appear last. The template
field collection includes optional `sectionMetadata`, preserving section ownership
without hiding author-visible fields inside system sections.

## Repository

Repository:

https://github.com/nodoubt223rd/TemplarCMS

Default branch:

```text
trunk
```

Summary scope:

```text
Current architecture state after the initial runtime conversion and
strong-typing slices.
```

This summary focuses on the current content-modeling architecture.
Later documentation-only branches may exist without changing the code
described below.

Recent implementation commits in this area:

```text
d676559
add initial typed field value conversion

a1bcf60
strengthen typed field value shape

f32215b
wire typed field conversion into runtime content

e8126e8
validate typed field values on save

0596ff4
add decimal and datetime typed field coverage

... later slices continued this area with stronger template typing,
catalog duplicate validation, and merged field-value write semantics.
```

---

# Architecture Status

## Template Modeling

Completed.

Supports:

```text
Single inheritance only
```

Example:

```text
BaseContent
    ↓
BasePage
    ↓
ArticlePage
```

Rejected:

```text
Multiple inheritance
```

Reasoning:

```text
Simpler mental model
Deterministic inheritance
Simpler resolution
No merge-order ambiguity
```

---

## Content Modeling Pipeline

Implemented.

Full authored-template pipeline:

```text
JSON
    ↓
JsonTemplateRepository
    ↓
TemplateDefinition
    ↓
TemplateValidator
    ↓
TemplateInheritanceResolver
    ↓
InheritedTemplateDefinition
    ↓
EffectiveTemplateBuilder
    ↓
EffectiveTemplateDefinition
```

Runtime consumption pipeline:

```text
EffectiveTemplateDefinition
    ↓
ContentItemResolver
    ↓
ResolvedContentItem
```

### JsonTemplateRepository

Purpose:

```text
Load authored templates from JSON files and map them into domain definitions.
```

Important:

```text
It does not perform validation, inheritance resolution, caching, or catalog construction.
```

### TemplateValidator

Purpose:

```text
Validate authored templates before inheritance resolution and effective template generation.
```

Current coverage includes:

```text
Duplicate section keys
Duplicate field keys within a section
Duplicate field keys across a template
Section and field key collisions
Case-insensitive comparisons
```

### InheritedTemplateDefinition

Purpose:

```text
Which templates participate in inheritance resolution?
```

Contains:

```csharp
TemplateDefinition Template
IReadOnlyList<TemplateDefinition> InheritanceChain
```

Inheritance chain includes the current template.

Example:

```text
BaseContent
BasePage
ArticlePage
```

### EffectiveTemplateDefinition

Purpose:

```text
What is the final runtime shape after inheritance and override rules are applied?
```

Contains:

```csharp
IReadOnlyList<TemplateSectionDefinition> Sections

IReadOnlyList<FieldDefinition> Fields
```

Fields are flattened from all sections.

Important:

```text
ContentItemResolver consumes EffectiveTemplateDefinition.
```

Not:

```text
InheritedTemplateDefinition
```

---

# Content Modeling

Implemented.

## ContentLanguage

```csharp
public readonly record struct ContentLanguage
```

Characteristics:

```text
Opaque identifier
Not tied to CultureInfo
Normalized to lowercase
```

Examples:

```text
en
en-us
fr-ca
marketing-preview
```

## ContentVersion

```csharp
public readonly record struct ContentVersion
```

Includes:

```csharp
ContentVersion.Shared
ContentVersion.First
```

Validation:

```text
Cannot be negative
```

## ContentItemDefinition

```csharp
public sealed class ContentItemDefinition
```

Owned by:

```text
TemplarCMS.Domain.Content
```

Contains:

```csharp
ContentItemId Id
Name
Key
TemplateId TemplateId
ContentItemId? ParentId
```

Intentionally does NOT contain:

```text
Path
URL
Language
Version
Field values
```

Path note:

```text
ContentItemDefinition does not store path.
```

Runtime content reads now project a computed `ContentPath` separately.

## ContentFieldValue

```csharp
public sealed class ContentFieldValue
```

Owned by:

```text
TemplarCMS.Domain.Content
```

Contains:

```csharp
ContentItemId ItemId
FieldId FieldId
string FieldKey
ContentLanguage Language
ContentVersion Version
Value
```

Value storage:

```csharp
string? Value
```

Not:

```csharp
object?
JsonElement
```

Reason:

```text
Keep persistence simple
Field converters can be layered above storage
```

## Typed Field Value Conversion

Implemented for the currently supported field set.

Current implementation:

```csharp
ITypedFieldValueConverter
TypedFieldValueConverter
ConvertedFieldValue
TypedFieldValue
```

Current supported conversions:

```text
SingleLineText -> StringTypedFieldValue
MultiLineText -> StringTypedFieldValue
RichText -> StringTypedFieldValue
Integer -> IntegerTypedFieldValue
Decimal -> DecimalTypedFieldValue
DateTime -> DateTimeTypedFieldValue
Checkbox -> BooleanTypedFieldValue
Missing/null -> NullTypedFieldValue
```

Current behavior:

```text
Null stored values convert successfully to null
Invalid authored values return validation errors
Unsupported field types return validation errors
```

Admin authoring note:

```text
The Vue admin client now consumes the field-type catalog endpoint for
both content editing and template design. Field labels, help text,
input hints, and editor-kind behavior are driven from the same server
metadata, and legacy unsupported template field types remain visible in
the designer until an author explicitly replaces them.
```

Icon authoring note:

```text
Templates use a catalog-backed icon key, and content items can optionally
override that template icon. Both API write paths accept only keys shipped in
the CMS icon catalog; adding an icon is a UX catalog release rather than an
authoring action.
```

Runtime consumption note:

```text
Content item resolution now projects typed field values into the
resolved runtime item in addition to preserving the original stored
field values.
```

Write-path note:

```text
Content item field writes now validate typed conversion before
persistence so invalid authored values are rejected before they are
stored.

Stored field value writes now merge into the current item set by field,
language, and version identity instead of replacing unrelated stored
values.
```

---

# Field Scope

Implemented.

## FieldValueScope

```csharp
public enum FieldValueScope
{
    Shared,
    Unversioned,
    Versioned
}
```

Owned by:

```csharp
FieldDefinition
```

Not:

```csharp
ContentFieldValue
```

FieldDefinition exposes:

```csharp
ValueScope
```

while retaining:

```csharp
IsShared
IsUnversioned
IsVersioned
```

---

# Field Value Resolution

Implemented.

## FieldValueResolutionContext

Purpose:

```text
Represents a field value resolution request.
```

Owned by:

```text
TemplarCMS.Domain.Content
```

Contains:

```csharp
ContentLanguage Language
ContentVersion Version
```

Important architectural decision:

Use:

```csharp
FieldValueResolutionContext
```

instead of passing:

```csharp
ContentLanguage
ContentVersion
```

throughout the resolution pipeline.

## IFieldValueResolutionPolicy

```csharp
public interface IFieldValueResolutionPolicy
```

Owned by:

```text
TemplarCMS.ContentModeling.Abstractions
```

Current implementation:

```csharp
ExactMatchFieldValueResolutionPolicy
```

Current matching behavior:

### Shared

```text
Requested language is ignored
Requested version is ignored

Current policy matches:
Version = Shared
```

Note:

```text
This is the current matching behavior.
If stricter storage invariants are desired for shared values, they should be enforced separately.
```

### Unversioned

```text
Match requested language
Ignore requested version

Current policy matches:
Language = requested language
Version = Shared
```

### Versioned

```text
Match requested language
Match requested version
```

## IFieldValueResolver

Implemented.

Owned by:

```text
TemplarCMS.ContentModeling.Abstractions
```

Current implementation:

```csharp
FieldValueResolver
```

Responsibility:

```text
Delegate resolution to policy
```

Contains no additional business logic.

---

# Content Item Resolution

Implemented.

## ResolvedContentItem

```csharp
public sealed class ResolvedContentItem
```

Owned by:

```text
TemplarCMS.Domain.Content
```

Contains:

```csharp
ContentItemDefinition Item
ContentPath Path

IReadOnlyDictionary<string, ContentFieldValue?> Fields

IReadOnlyDictionary<string, TypedFieldValue> ConvertedFields
```

Path behavior:

```text
Root key `home` resolves to `/home`
Child key `articles` under `/home` resolves to `/home/articles`
Nested key `hello-world` resolves to `/home/articles/hello-world`
```

The path is computed at runtime from the parent chain and item key.

## Path Lookup Contract

Implemented.

Current contract:

```text
Content paths are absolute.
Content paths are normalized to lowercase.
Content paths are matched case-insensitively through normalization.
Root items resolve to `/{key}`.
Descendants resolve to `{parent-path}/{key}`.
```

Examples:

```text
/home
/home/articles
/home/articles/hello-world
```

Read behavior:

```text
`IContentRepository.GetItemAsync(ContentPath)` accepts a canonical
absolute path value object.

`IContentItemService.GetItemAsync(ContentPath, ...)` is the
application-layer entry point for path-based reads.
```

Current invariants:

```text
Sibling keys must be unique.
Missing ancestors are treated as invalid stored state and fail path
resolution.
Existing items cannot change parent or key until explicit move/rename
semantics are implemented.
```

Boundary note:

```text
Path lookup is currently intended for read scenarios.
Stored content identity remains the stable content item id.
```

Current guardrail:

```text
Changing an existing item's parent or key is currently rejected until
explicit move/rename semantics are implemented.
```

## Template Delete Dependency Contract

Implemented.

Current API behavior:

```text
GET /api/v1/templates/{id}/dependencies
```

Response intent:

```text
Expose whether a template can currently be deleted without relying on
trial-and-error against DELETE.
```

Current dependency coverage:

```text
Authored descendant templates that inherit from the requested template.
Stored content items assigned directly to the requested template.
```

Current note:

```text
This is a preflight/read contract only.
It does not imply cascade delete, soft delete, or recycle-bin behavior.
```

## Content Delete Dependency Contract

Implemented.

Current API behavior:

```text
GET /api/v1/content/{id}/dependencies?lang=en&version=1
```

Response intent:

```text
Expose whether a content item can currently be deleted without relying
on trial-and-error against DELETE.
```

Current dependency coverage:

```text
Direct child content items only.
```

Current note:

```text
This is a preflight/read contract only.
It keeps future cascade, soft-delete, or recycle-bin decisions open.
```

## Content Metadata Update Contract

Implemented.

Current API behavior:

```text
PUT /api/v1/content/{id}
```

Current update scope:

```text
Content item name only.
```

Current guardrail:

```text
The API intentionally preserves key, parent, and template identity for
this update contract so it does not blur into rename, move, or template
reassignment semantics.
```

## ProblemDetails Catalog

Implemented as an initial API baseline.

Current behavior:

```text
Content and template endpoints now use a shared API ProblemDetails
catalog rather than scattering inline titles and detail messages across
handlers.
```

Current note:

```text
This centralizes wording consistency now while leaving room for future
error codes or more strongly typed error factories later.
```

Dictionary key:

```text
Field key
```

Not:

```text
Field id
```

Reason:

```text
Consumers think in field keys such as:
title
body
metaDescription
```

Converted field dictionary values:

```text
StringTypedFieldValue
IntegerTypedFieldValue
DecimalTypedFieldValue
DateTimeTypedFieldValue
BooleanTypedFieldValue
NullTypedFieldValue
```

## IContentItemResolver

Implemented.

Owned by:

```text
TemplarCMS.ContentModeling.Abstractions
```

Current implementation:

```csharp
ContentItemResolver
```

Consumes:

```csharp
EffectiveTemplateDefinition
```

Important:

Does NOT consume:

```csharp
InheritedTemplateDefinition
```

Reason:

```text
Effective template building is already complete.
```

## ContentItemResolver Responsibilities

```text
For each effective field:

    Filter candidate values by field id

    Call IFieldValueResolver

    Convert the resolved stored value into a typed runtime value

    Store resolved value by field key

    Store typed runtime value by field key

Return ResolvedContentFields
```

Does NOT perform:

```text
Template inheritance
Effective template building
Persistence
Caching
Fallback selection
Path computation
```

Path computation now belongs to `ContentPathResolver` in the application
layer, and `ContentItemService` composes the final `ResolvedContentItem`
with a guaranteed path.

---

# Important Architectural Decisions

## Candidate Value Filtering

Chosen:

```text
Option A
```

Meaning:

```text
ContentItemResolver
    supplies candidate values

Policy
    resolves values
```

Rejected:

```text
Policy filters values itself
```

Reason:

```text
Cleaner separation
Less work per resolution
More scalable
```

## Fallbacks

Not implemented.

Future plans may include:

```text
LatestVersionFieldValueResolutionPolicy
LanguageFallbackPolicy
Composite policies
```

Current behavior:

```text
Exact match only
```

Intentional.

---

# Test Status

Reported green in the current implementation snapshot.

Coverage includes:

```text
ContentLanguageTests
ContentVersionTests
ContentItemDefinitionTests
ContentFieldValueTests
FieldDefinitionTests

FieldValueResolutionContextTests

ExactMatchFieldValueResolutionPolicyTests

FieldValueResolverTests

ResolvedContentItemTests

ContentItemResolverTests
```

---

# Backlog

Document exists:

```text
docs/backlog.md
```

Notable future item:

```text
Cookie Management
```

Potential location:

```text
TemplarCMS.Web
```

Possible abstractions:

```csharp
ICookieService
ICookieSerializer
```

---

# Current Architecture Snapshot

```text
JSON
    ↓
JsonTemplateRepository
    ↓
TemplateDefinition
    ↓
TemplateValidator
    ↓
TemplateInheritanceResolver
    ↓
InheritedTemplateDefinition
    ↓
EffectiveTemplateBuilder
    ↓
EffectiveTemplateDefinition
    ↓
ContentItemResolver
    ↓
ResolvedContentItem

                ↑

        FieldValueResolver
                ↑

ExactMatchFieldValueResolutionPolicy
```

---

# Suggested Next Discussion

Potential next topics:

```text
Abstractions and persistence

IContentRepository

Persistence implementation for content storage

Typed field value conversion
Rendering pipeline

Publishing pipeline

Fallback policies
```

Current recommendation:

```text
Continue typed field coverage and runtime consumption before fallback
policies.
```

## Current Boundary Note

The runtime content concepts now live outside
`TemplarCMS.ContentModeling`.

- `TemplarCMS.Domain.Content` owns content items, field values,
  language/version value objects, field value resolution context, and
  resolved content shapes.
- `TemplarCMS.Abstractions.Content` owns `IContentRepository`.
- `TemplarCMS.ContentModeling.Abstractions` owns content modeling
  contracts such as content and field value resolver interfaces.
- `TemplarCMS.ContentModeling` remains focused on template definitions,
  inheritance, validation, effective template building, JSON template
  mapping, and the current resolver implementations.
# Tree actions (2026-09-25)

Template organization defaults (2026-09-26): startup creates Common, System, and an empty Media folder beneath Templates. Folder and Template Folder belong to Common; the section templates and Template belong to System. Standard remains hidden in the author UI and is grouped with System internally. Existing folder keys and template placements are preserved, and Page stays in its current location. The defaults apply to both new and existing installations without a SQL migration.

The TEM-7/TEM-8 feature branch connects content and template workspace action menus to the authoring APIs. Content actions create children/folders, rename, move, reorder, and perform guarded deletion. Template and folder actions create, rename, move, and perform guarded deletion. Actions target the clicked identity independently of editor selection. Branch refreshes preserve unrelated drafts and use the active language/version.

Template organization is revisioned JSON under the configured template directory's `Organization` subdirectory; template mutations use a recovery journal. The template tree renders nested folders and definitions, retains expansion, and labels move destinations with full folder paths. Content ordering writes shared `__sortorder` values transactionally. No SQL schema migration is introduced.

Tree and selected-item icons follow the effective template unless explicitly overridden. Template detail responses distinguish effective `icon` from nullable `authoredIcon`. Icon updates preserve unsaved content fields; reordering reconciles the selected sibling's draft order without resetting other edits. See [ADR-0014](decisions/ADR-0014-template-containment-and-content-ordering.md) for recovery, revisions, routes, and deployment preservation.

The completion slice adds isolated browser checks, application restart/readback, permission-denied routes, concurrent SQLite writers, nested-tree/dialog regressions, and inherited-icon display coverage. Optional SQL Server rehearsal tests remain separately configured and were not run against a live database.

# Admin identity (2026-10-12)

Admin authoring now uses account sessions with security enabled by default. A
local setup command provisions exactly one TemplarAdmin identity and displays a
unique temporary password once. Password change is mandatory before authoring;
local recovery issues a replacement and revokes old sessions without reseeding
or reactivating accounts. Identity/marker schema is additive for SQLite and
operator-provisioned for SQL Server through 007-admin-identity.sql.

The Vue workspace waits for unrestricted login, keeps drafts in memory during
expiry, and clears account state on logout/account change. The System directory
uses the shared session; pending profiles still have no credentials or login
access. The Admin proxy isolates browser cookies. See README and
[ADR-0015](decisions/ADR-0015-admin-identity-and-delivery-authentication.md).

Site delivery API keys are now implemented (2026-10-30). Local
`generate-delivery-key` produces a random key/digest without database access.
Named digests live in protected CMS configuration; raw keys remain on consuming
site servers. Content ID/path/children and media-byte reads accept keys or
unrestricted admin sessions. All administration remains account-only, including
for mixed credentials; delivery DTOs omit administration links. Protected API
responses are private/no-store, including media ranges. Rotation/revocation
requires a restart, with keys snapshotted before the first request. OpenAPI
describes the key/cookie alternatives. No delivery schema migration is required.
Rendered sample HTML, content-free discovery, and health remain public. No
production deployment or live SQL Server rehearsal has been performed.

# API discovery (2026-11-28)

The public, content-free `/api/v1` root now filters links through the existing
ReadContent and AuthorContent policies. Anonymous and restricted account-only
callers receive the self link; delivery callers receive content-root children;
unrestricted admins retain the full discovery set, with OpenAPI when enabled.
Unavailable links are omitted rather than serialized as null. Mixed credentials
use the target routes' existing eligibility rules, and responses remain
private/no-store. This closes the deferred discovery-link follow-up.
