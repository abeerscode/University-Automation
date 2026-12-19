# Schema: <Module name> (<KEY>)

- Status: Draft, waiting for approval in `../approvals.md`
- Requirements covered: FR-..., BR-...
- Depends on approved keys: SEC1, ...

## Tables

### <schema>.<Table>

Purpose: <one sentence>. Requirements: <IDs>.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ... | | | | | |
| CreatedAt | datetimeoffset(0) | No | | | audit |
| CreatedBy | int | No | FK | sec.UserAccount.Id | audit |
| UpdatedAt | datetimeoffset(0) | Yes | | | audit |
| UpdatedBy | int | Yes | FK | sec.UserAccount.Id | audit |
| RowVersion | rowversion | No | | | concurrency |

Indexes: `UX_<Table>_<Cols>` (unique), `IX_<Table>_<Cols>`.
Check constraints: `CK_<Table>_<Col>`: <allowed values>.
Seed data: <rows, or none>.

## Relationships

```mermaid
erDiagram
    PARENT ||--o{ CHILD : has
```

## Open points for the product owner

- <question, with the proposed answer>
