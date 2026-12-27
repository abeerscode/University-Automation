# Schema: University Website (WEB1)

- Status: Draft, waiting for approval in `../approvals.md`
- Requirements covered: FR-WEB-01, FR-WEB-02, FR-WEB-07; the assigned pages of a Website Editor (FR-SEC-03, Section 3 of the
  overview); BR-42, BR-43, SR-04, SR-12, FR-SEC-07; UR-01, UR-21, UR-38, UI-12, UI-13, UI-20, UI-35. FR-WEB-03 to FR-WEB-06, FR-WEB-08
  and FR-WEB-09 need no table of this key: see "Coverage"
- Depends on approved keys: SEC1. Not on STU1, SEC1d or any other key that waits
- Size: 3 tables in the new database schema `web`, new seed rows (8 pages, 5 permissions and their matrix rows). No existing table changes

## How it works

1. **Written text and live data.** This key stores only what somebody writes: the text of a page. Everything the system already knows is
   read from its own module when the page is shown, so it is never typed twice: departments and programs (ACA1), the published academic
   calendar (ACA1), public notices (SEC1), teachers (FAC1), the admission circular and results (ADM1).
2. **The pages.** The four fixed pages Home, About, Admission and Contact, and one page per department, exist from the start. A Website
   Editor can create more pages; each belongs to the section About or Admission and is listed at the end of that page, because the
   top menu is fixed (UI-20). Departments, Notices, Results and the academic calendar are built from live data and have no text here.
3. **Publishing** (FR-WEB-07). Every change is a new version. The author submits it, and it becomes public only after somebody else approves
   it. The version shown before stays public until that moment and then becomes Replaced. Until the first publication, the sentence
   "This page is being prepared" stands in place of the written text on About, Admission, Contact and the department pages, and Home keeps
   its built-in title and text. The live data of a page is always shown. A Content page is listed and open only while it has a published
   version and is not withdrawn.
4. **Who writes.** A Website Editor writes only the pages assigned to them. The page of a department is written only by its Chairman
   and its Coordinator (FR-WEB-02): the Facade gives nobody else that right, also not a role with a university-wide scope that
   is later allowed to edit pages in the matrix.
5. **Drafts of somebody else.** The answer to Q-14 also names FR-WEB-07, so pages follow the same rules as notices (SEC1d): an authorised
   person may reassign or discard a draft with a reason, the original stays, and nobody who wrote a part of the text may approve it.
   This file states those rules itself. If SEC1d is approved differently and pages should follow, that is a later key (WEB1a).
6. **The text** is stored as plain text with a few simple marks for headings, lists, bold and links. HTML is never accepted: the page
   encodes everything and makes the few allowed elements itself, so a text can never bring a script to the website (Q-54).

## Conventions used in this file

- "Audited: yes" means that the table also has `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` and `RowVersion`, as defined in
  `07-administration-security.md`. Every table below is audited, so the columns are not repeated.
- All foreign keys are `ON DELETE NO ACTION`. No page, version or assignment is ever deleted (BR-42, FR-WEB-07).
- "The Facade" is the business layer: it checks what one row cannot show.

## Tables

### web.Page

Purpose: a page of the website; everything that can be edited is in its versions. Requirements: FR-WEB-01, FR-WEB-02, FR-WEB-07. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Kind | nvarchar(30) | No | UX | | Home, About, Admission, Contact, Department, Content. Never changes |
| DepartmentId | int | Yes | UX, FK | aca.Department.Id | only for Department, and then required |
| Section | nvarchar(30) | Yes | IX | | About or Admission: the page that lists this one. Only for Content, and then required |
| Slug | nvarchar(100) | Yes | UX | | the last part of the web address, for example `vision-and-mission`. Only for Content, and then required. Never changes, so links from outside keep working |
| WithdrawnAt | datetimeoffset(0) | Yes | | | takes a Content page off the website for good |
| WithdrawalReason | nvarchar(500) | Yes | | | required with WithdrawnAt |

Indexes: `UX_Page_Kind` (unique, where `Kind IN ('Home','About','Admission','Contact')`): each fixed page exists once;
`UX_Page_DepartmentId` (unique, where `DepartmentId IS NOT NULL`): one page per department; `UX_Page_Slug` (unique, where
`Slug IS NOT NULL AND WithdrawnAt IS NULL`): the address of a withdrawn page may be used again; `IX_Page_Section` (where
`Section IS NOT NULL`).
Check constraints: `CK_Page_Kind`: the six values; `CK_Page_Department`:
`(Kind = 'Department' AND DepartmentId IS NOT NULL) OR (Kind <> 'Department' AND DepartmentId IS NULL)`; `CK_Page_Content`:
`(Kind = 'Content' AND Section IS NOT NULL AND Slug IS NOT NULL) OR (Kind <> 'Content' AND Section IS NULL AND Slug IS NULL)`;
`CK_Page_Section`: `Section IS NULL OR Section IN ('About','Admission')`; `CK_Page_Slug`: `Slug IS NULL OR (Slug <> '' AND Slug
COLLATE Latin1_General_BIN2 NOT LIKE '%[^a-z0-9-]%')`; `CK_Page_Withdrawn`: `WithdrawnAt` and `WithdrawalReason` are both null or both
set, and only a Content page has them.
Seed data (8 rows): Home, About, Admission, Contact, and one Department page each for CSE, BBA, CIVIL and ENG. They have no version, so no
invented text is published. A department that is added later gets its page in the same transaction.

### web.PageVersion

Purpose: every version of the text of a page and its approval. Requirements: FR-WEB-01, FR-WEB-02, FR-WEB-07, BR-42, BR-43, FR-SEC-06,
Q-14, UI-13. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| PageId | int | No | FK | web.Page.Id | |
| VersionNo | int | No | UX | | 1, 2, 3 ... within the page |
| Title | nvarchar(300) | No | | | |
| Body | nvarchar(max) | No | | | the text with its simple marks, never HTML ("How it works", point 6). For Home it is the short text in the black block (UI-10) |
| Address | nvarchar(500) | Yes | | | only for Contact and Department |
| Telephone | nvarchar(100) | Yes | | | only for Contact and Department; one number, others go into the text |
| Email | nvarchar(254) | Yes | | | only for Contact and Department |
| Status | nvarchar(30) | No | IX | | Draft, PendingApproval, Published, Rejected, Replaced, Reassigned, Discarded |
| AuthorId | int | No | FK | sec.UserAccount.Id | who writes this version, the only one who may change it, and only while it is a Draft. Not always `CreatedBy`: whoever reassigns a draft creates the row for somebody else |
| ContinuesId | int | Yes | FK | web.PageVersion | composite key with PageId: the Reassigned or Rejected version of the same page whose text this one took over |
| DecidedBy | int | Yes | FK | sec.UserAccount.Id | who approved or rejected it; never an author |
| DecidedAt | datetimeoffset(0) | Yes | | | for a Published or Replaced version also the moment it became public, because an approval publishes at once |
| DecisionNote | nvarchar(500) | Yes | | | required when rejected |
| ClosedById | int | Yes | FK | sec.UserAccount.Id | who reassigned or discarded the draft |
| ClosedAt | datetimeoffset(0) | Yes | | | |
| ClosingReason | nvarchar(500) | Yes | | | the documented reason (Q-14) |

Indexes: `UX_PageVersion_PageId_VersionNo` (unique); `UX_PageVersion_Published` (unique on PageId, where `Status = 'Published'`): the
version that visitors see, while the page is not withdrawn; `UX_PageVersion_Open` (unique on PageId, where `Status IN ('Draft','PendingApproval')`): one person writes at a time;
`UX_PageVersion_Id_PageId` (unique key, for the composite foreign key); `UX_PageVersion_ContinuesId_PageId` (unique, where
`ContinuesId IS NOT NULL`): a text is taken over once; `IX_PageVersion_Status_CreatedAt` (what waits for approval);
`IX_PageVersion_AuthorId_Status` ("To do" of an editor, UI-35); `IX_PageVersion_DecidedBy`; `IX_PageVersion_ClosedById`.
Check constraints: `CK_PageVersion_Status`: the seven values; `CK_PageVersion_NotOwnApproval`: `DecidedBy IS NULL OR DecidedBy <> AuthorId`
(BR-43); `CK_PageVersion_Decided`: `DecidedBy` and `DecidedAt` are both null or both set, and set exactly for Published, Replaced and
Rejected; `CK_PageVersion_Rejected`: a Rejected version has a `DecisionNote`; `CK_PageVersion_Closed`: `ClosedById`, `ClosedAt` and `ClosingReason` are all set for Reassigned and Discarded, and all null
for every other status; `CK_PageVersion_Continues`: `ContinuesId IS NULL OR ContinuesId <> Id`; `CK_PageVersion_VersionNo`: `VersionNo > 0`.
Seed data: none.

- There is no page without approval, unlike a notice inside the portal: `CK_PageVersion_Decided` lets no version become public without
  the person who approved it.
- `SupersedesId` of the versioning pattern is not needed, as in `sec.NoticeVersion`: the versions are ordered by `VersionNo` under one page.
- The footer of the website (UI-12) shows the address, telephone and email of the published version of Contact. A value that is
  empty there shows the gray placeholder of UI-13. A department page shows its own values, or leaves them out.

### web.PageEditor

Purpose: the pages assigned to a Website Editor, from when to when. Requirements: FR-SEC-03, SR-04, UR-38, BR-42. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| PageId | int | No | FK | web.Page.Id | never a Department page |
| UserAccountId | int | No | FK | sec.UserAccount.Id | holds the role Website Editor when the page is assigned |
| EndedAt | datetimeoffset(0) | Yes | | | null: current. An assignment starts at once, so its start is `CreatedAt` |
| EndReason | nvarchar(500) | Yes | | | required with EndedAt |

Indexes: `UX_PageEditor_PageId_UserAccountId_Current` (unique, where `EndedAt IS NULL`): somebody is assigned once at a time, but may come back
later; `IX_PageEditor_PageId`; `IX_PageEditor_UserAccountId_EndedAt` (the pages of an editor).
Check constraints: `CK_PageEditor_Ended`: `EndedAt` and `EndReason` are both null or both set, and `EndedAt >= CreatedAt`.
Seed data: none.

A page may have several editors, but one open version at a time. Without the role in force, an assignment opens nothing.

### Rules kept by the Facade

They span several rows; the tests of WEB1 prove each one:

- The page of a department is written only by the Chairman and the Coordinator of that department, whatever the matrix says (FR-WEB-02).
- A `PageEditor` row is never made for a Department page, and its user holds the role Website Editor at that moment.
- `Address`, `Telephone` and `Email` are filled only for Contact and Department pages.
- A version is changed only while it is a Draft, and then only by its author. Everything else that happens to a version changes only its
  status and the columns of that step.
- The author may discard their own draft with a reason, and may take a version that waits for approval back to Draft, both without
  `WEB.Page.ManageDrafts`. So nobody blocks a page by mistake, and a text that no one is allowed to approve can go to another writer.
- The approver is none of the authors in the `ContinuesId` chain. The check constraint covers only the last one.
- Reassigned means that exactly one later version has its `Id` as `ContinuesId`. The version written directly after a
  Rejected one starts from the rejected text and continues it. After a Discarded version the next one starts from the published version, or
  empty when there is none, with `ContinuesId` null; never from the discarded text or an earlier rejected one. No other version is continued.
- The new writer of a reassigned draft may write that page at that moment.
- Approving publishes the new version and replaces the old one in one transaction. `RowVersion` finds the author who still saves, or a second
  approver (SR-12). Because a page has only one open and one published version, the old row is saved before the new one.
- **Two people at once** (SR-12). Everything that creates a version or changes its status also updates the row of its `web.Page`, so the
  `RowVersion` of the page finds somebody who withdraws the page or acts on another version at the same moment.
- A withdrawn page gets no new version and is not shown, although its last version keeps the status Published. A version that waits is decided before the withdrawal; an open draft is discarded with it, with
  the same reason.
- The slug is not one of the addresses that the website uses itself.

### sec.Permission and sec.RolePermission (new seed rows)

| Permission | Allowed roles |
|---|---|
| WEB.Page.Edit | WebsiteEditor (assigned pages), DepartmentChairman and DepartmentCoordinator (the page of the own department) |
| WEB.Page.Create | WebsiteEditor; a page that they create is assigned to them in the same transaction |
| WEB.Page.Approve | Registrar (every page), DepartmentChairman (the page of the own department); also withdraws a Content page |
| WEB.Page.ManageDrafts | Registrar, DepartmentChairman, for the same pages |
| WEB.PageEditor.Manage | SystemAdministrator, who also gives the role Website Editor (SEC1) |

None of them needs the authenticator of SEC1b by itself; the Registrar has the second step through the role (FR-SEC-02).

The requirements name the writers but neither the approvers (Q-52) nor who assigns the pages (Q-53). When the Chairman wrote the text of the
department page, the Registrar approves it.

## Audit log

Changes to the three tables go to the audit log. As with notices, the log names the text but does not repeat it, because every version
stays in its own row.

## Relationships

```mermaid
erDiagram
    Department ||--o| Page : has
    Page ||--o{ PageVersion : has
    Page ||--o{ PageEditor : "is assigned to"
    UserAccount ||--o{ PageEditor : edits
    UserAccount ||--o{ PageVersion : "writes (Author)"
    UserAccount |o--o{ PageVersion : "decides (DecidedBy)"
    UserAccount |o--o{ PageVersion : "closes (ClosedBy)"
    PageVersion |o--o| PageVersion : continues
```

## Coverage

| Requirement | Served by |
|---|---|
| FR-WEB-01 | Page and PageVersion for the home page, about, admission information, departments and contact; Department and Program (ACA1) for the programs; the calendar events of a published AcademicTerm (ACA1); Notice (SEC1) |
| FR-WEB-02 | the Department page, "How it works" point 4 |
| FR-WEB-03 | Notice and NoticeVersion with `IsPublic` (SEC1). For routines and special-examination dates, EXM1 decides between a public notice, which goes through the normal approval, and showing the published routine as live data |
| FR-WEB-04 | read from the published circular of ADM1; the Admission page holds only the text around it |
| FR-WEB-05 | the published results and allocations of ADM1. Nothing is stored here |
| FR-WEB-06 | links only. Everyone uses the one sign-in page; the registration of applicants comes with FR-ADM-02 |
| FR-WEB-07 | PageVersion with its approval and status, PageEditor; notices are built (SEC1) |
| FR-WEB-08 | Employee, Faculty, FacultyQualification, Department, UserAccount.Email (FAC1, SEC1) |
| FR-WEB-09 | the issued documents. SEC1, open point 9, puts that table in EXM1, because grade sheets and transcripts need it in Release 3. EXM1 must give it: type, number, QR token, student, the name, program and CGPA or degree as printed, issue date, and valid or revoked |
| BR-42, BR-43 | nothing is deleted; `CK_PageVersion_NotOwnApproval` and the chain of authors |
| SR-04, FR-SEC-03 | the permissions with the assignment or the department, checked at every request |
| SR-12 | `UX_PageVersion_Open`, `UX_PageVersion_Published`, RowVersion of the version and of the page |
| FR-SEC-07 | the three tables are audited |
| NFR-PRF-06 | one read through `UX_PageVersion_Published`; the site may keep published pages in memory, and clears them at a publication and at a withdrawal |
| UI-12, UI-13 | Address, Telephone and Email of the published Contact page |
| UI-35 | `IX_PageVersion_AuthorId_Status`, `IX_PageVersion_Status_CreatedAt` |
| UR-01, UR-21, UR-38 | as FR-WEB-01, FR-WEB-02 and FR-WEB-07 |

## Open points for the product owner

Approving WEB1 accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **Who approves a page** (Q-52). Proposed: the Registrar for every page, and the Department Chairman for the page of the own department
   when the Coordinator wrote it. The same people may reassign or discard the draft of somebody else; an author may always discard their
   own draft or take back what waits for approval.
2. **Who assigns pages to a Website Editor, and who may create pages** (Q-53). Proposed: the System Administrator assigns them together with the
   role; a Website Editor may create pages, and is assigned to them at once.
3. **Formatting, pictures and files** (Q-54). Proposed: headings, lists, bold text and links, but no pictures or attached files,
   because no requirement asks for them. They can be added later with one more table.
4. **Contact details.** They have no place in the specification except the placeholders of UI-13. Proposed: they are part of the Contact page, so
   they too are approved before they are shown in the footer.
5. **More pages only under About and Admission**, because UI-20 fixes the top menu. They are listed there by title.
6. **A fixed page or department page cannot be withdrawn**, only replaced by a new version, because the menu leads to it.
7. **Issued documents** are listed with the website in `docs/database/entities.md`, but come with EXM1, as you approved with SEC1 (open point 9).
