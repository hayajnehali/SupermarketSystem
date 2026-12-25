# TD-14 — Domain Relationship Governance

**Status:** Active relationship governance under TD-54

## Source of truth

Domain entities and their aggregate relationships define the current model. This document does not define tables, columns, foreign keys, indexes, SQL types, or physical database mappings. The former table-oriented relationship matrix and its physical reconciliation addenda were retired with the physical-schema documents at the owner's direction.

## Relationship rules

- Model aggregate boundaries explicitly in the owning Central or Branch Domain.
- Access and mutate child entities through their owning aggregate root.
- Cross-aggregate references use identity and do not expose or mutate another aggregate's internals.
- Central and Branch remain separate authorities. Cross-database identifiers are correlations; never model a cross-database relationship as a local navigation.
- Add a Domain relationship only when required by an approved business rule. Do not infer one from a former table listing.
- EF Core maps the approved Domain relationship through conventions wherever possible. Any required explicit mapping must be strongly typed and preserve the relationship.

## Persistence sequence

Follow TD-54: approve the Domain relationship, implement the authorized DbContext, apply shared conventions, verify the actual EF model, then generate and review migrations and run isolated database integration tests. Do not use a physical-schema register as a prerequisite or source of truth.
