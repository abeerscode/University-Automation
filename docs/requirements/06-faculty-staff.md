# UAS requirements: Faculty and Staff (FAC)

> Source of truth for the UAS. Claude must not edit files in `docs/requirements/` (blocked by a hook).
> If something here is unclear or contradictory, add it to `docs/questions.md` and continue with other work.
> Section numbers in the text refer to the full specification: Sections 4, 5 and 13 → `00-business-rules.md`; 8 and 10 → `nfr.md`; 11 → `docs/database/entities.md`; 12 → `reports-notifications.md`; the rest → `00-overview.md`.

**Module code:** FAC  
**Release:** 1 Foundation (FR-FAC-01 to 04); 2 Academics and fees (05 to 11)  
**Business rules used most:** BR-30, BR-43 (see `00-business-rules.md`)  
**Reports and notifications:** see `reports-notifications.md`  
**Cross-cutting requirements:** `nfr.md` (SR and NFR apply to every module)

## 9.6 Faculty and Staff (FAC)

This module holds the academic profile of teachers and staff and links them to courses and examination duties. Salary, leave and service records belong to the later HR module.

| ID | Functional requirement | Pri |
|---|---|---|
| FR-FAC-01 | The system shall keep a faculty profile: name (English and Bangla), department, designation (Lecturer, Assistant Professor, Associate Professor, Professor), qualifications, specialisation, official email, phone and photo. The designation is used for the committee rank rules (BR-30). | M |
| FR-FAC-02 | The system shall record faculty type: full-time, part-time or guest. A guest or part-time teacher sees only their assigned offerings and class lists (ID, name, photo), and enters attendance and marks. They see no student contact data, department lists or reports, and cannot export. The account expires 30 days after the result of the last assigned offering is published. | M |
| FR-FAC-03 | Every faculty and staff member shall carry a unique employee reference, so the future HR module can link to the same person. | M |
| FR-FAC-04 | The system shall keep a profile of each non-faculty staff member: name, designation, office or department, employee reference, phone, official email, photo and status. | M |
| FR-FAC-05 | The department shall assign one or more teachers to each offering, including teachers of other departments. When an offering has two teachers, each mark component and each part of the paper is assigned to one of them. Assignment history is kept. | M |
| FR-FAC-06 | The system shall record external examiners and external committee members from other universities, with limited accounts that reach only their assigned scripts or committee. | M |
| FR-FAC-07 | The faculty portal shall show assigned offerings, class lists (regular students only), personal class routine, attendance entry, in-course marks entry, examination duties (setter, examiner, tabulator, committee, invigilation) and notices. | M |
| FR-FAC-08 | Only the assigned teacher shall enter attendance and in-course marks for an offering, and only the assigned examiner enters semester-final marks. A teacher sees no data of offerings they are not assigned to. | M |
| FR-FAC-09 | The system shall keep faculty status (Active, On leave, Left), which controls new assignments, and support reassignment of an offering with history. | M |
| FR-FAC-10 | The department shall assign a mentor to each section, who follows the section’s attendance, results and promotion standing. | S |
| FR-FAC-11 | The system shall report teaching load (credit hours) and examination duties per teacher per semester. | S |

## User requirements served

| ID | User | The user needs to… | Module |
|---|---|---|---|
| UR-15 | Teacher | See assigned offerings, class lists and the personal routine | FAC |
| UR-18 | Mentor | Follow the attendance, results and promotion standing of the assigned section | FAC |
