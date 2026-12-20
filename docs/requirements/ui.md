# UAS requirements: user interface (UI)

> Source of truth for the UAS. Claude must not edit files in `docs/requirements/` (blocked by a hook).
> If something here is unclear or contradictory, add it to `docs/questions.md` and continue with other work.
> **Interim – based on the temporary note** of the product owner of 21 Dec 2026 in `docs/ui/ui-decision.md`. When the
> product owner answers a question D-nn there, requirement UI-nn is replaced. Made from `docs/ui/ui-final.md`.

**Applies to:** every page of every module.
**Main reference:** `docs/ui/reference/dashboard-demo.html` (portal) and `docs/ui/reference/public-website-demo.html`
(public website). They are pictures only: their inline styles are not copied (UI-65).
**Cross-cutting requirements:** NFR-USA-01 to NFR-USA-04 in `nfr.md`.

## Look

| ID | Requirement | Pri |
|---|---|---|
| UI-01 | The system shall be named "University Automation System", short "UAS". | M |
| UI-02 | Until a logo is provided, the system shall show "UAS" in bold with "University Automation System" in small gray text under it, at the top of the side menu and in the public top menu. | M |
| UI-03 | Pages shall look like the two demos in `docs/ui/reference/`. | M |
| UI-04 | The only colours shall be black `#111111`, white `#FFFFFF`, the grays `#F5F5F5`, `#DDDDDD`, `#949494` (form fields only), `#666666`, `#333333`, `#2B2B2B`, and red `#C8102E`. Blue, green and amber shall not be used. Black with white text is the main contrast: text, main buttons, side menu. | M |
| UI-05 | Pages and boxes shall be white. Borders shall be `#DDDDDD`. Light gray `#F5F5F5` shall be used for mouse-over, the table heading row and every second section of the public website. Secondary text shall be `#666666`. | M |
| UI-06 | Red shall be used only for dangerous actions and for errors and bad states (refused, ended, locked, overdue), never as decoration. A status label shall always contain the word for the state: black filled = active or done; black outline = waiting; gray text `#666666` on `#F5F5F5` with a `#DDDDDD` border = not active; red outline = refused, ended, locked or overdue. | M |
| UI-07 | Text shall use the standard font of the device; Bangla text shall use Noto Sans Bengali when the device has it. | M |
| UI-08 | There shall be no dark mode. | M |
| UI-09 | The design shall be flat: corners of 6 px on boxes and buttons and 4 px on labels, no shadows, no animations except the submenus of UI-18. | M |

## Layouts

| ID | Requirement | Pri |
|---|---|---|
| UI-10 | Every page shall use one of three layouts. *Portal:* every page after sign-in, with the side menu and no header or footer. *Sign-in:* one small white box in the middle of the page. *Public:* the website, with a white top menu (UI-20), a black block with the title, a short text and two buttons on the home page, sections with boxes and the latest notices, and the footer of UI-12. | M |
| UI-11 | The portal shall have no header. The user's name, role and acting appointment, the links My account and Sign out, and small Help and About links shall be at the bottom of the side menu. Notices shall be a normal page in the side menu. | M |
| UI-12 | The portal shall have no footer. The public website shall have a black footer with the university name, the contact details of UI-13, "Useful links" (Admission, Notices, Results), "Help" (Contact, About, Sign in) and "© <current year> University Automation System". | M |
| UI-13 | Until the university provides them, the address, telephone and email shall be the gray italic placeholders "[Address – to be provided]", "[Telephone – to be provided]" and "[Email – to be provided]". | M |
| UI-14 | In the portal the content shall use the full width next to the side menu, with 24 px space around it. The public website shall be at most 1200 px wide with 20 px space at the sides. Forms and long texts shall be at most 720 px wide. | M |
| UI-15 | The top of each portal page shall show a small gray path (for example "Home / Users"), the title in bold under it, and the main button on the right, which moves under the title on a phone. | M |

## Menus

| ID | Requirement | Pri |
|---|---|---|
| UI-16 | The portal side menu shall be black `#111111` and 240 px wide. From 992 px width it is always open and stays in place when the page scrolls. | M |
| UI-17 | Below 992 px the side menu shall be hidden. A "☰ Menu" button at the top of the page opens it from the left over the page, with a button to close it. The side menu shall not fold to icons. | M |
| UI-18 | The side menu shall start with Dashboard, followed by one main item per module. A click on a main item opens or closes its submenu with the pages of that module, with a smooth slide of about 0.2 seconds and an arrow that turns. Opening one submenu closes the others. The submenu of the current page is open when the page loads. Pages a user may not open are not shown, nor is a module without such pages. The menu works with the keyboard and does not move when the device asks for less motion. | M |
| UI-19 | The current page in the side menu shall have a white background and black bold text, and its main item shall be bold. Under the mouse an item shall be `#2B2B2B` with white text. | M |
| UI-20 | The public website shall have a white top menu with Home, About, Departments, Admission, Notices, Results and Contact, and a black "Sign in" button on the right. The current page is bold with a black line under it; an item under the mouse is light gray. On a phone the menu folds behind a menu button. | M |
| UI-21 | The system shall use no icon library. Buttons and menus show words; the menu button uses the character ☰. | M |

## Roles

| ID | Requirement | Pri |
|---|---|---|
| UI-22 | Every role shall use the same portal layout and colours. Only the side menu and the dashboard differ. | M |
| UI-23 | A person with several roles shall see one side menu with the pages of all their roles and one dashboard with the boxes of all their roles, without switching between roles. | M |
| UI-24 | A person with an acting appointment shall see it under their name at the bottom of the side menu, for example "Acting Registrar until 30 Jun 2027". | M |
| UI-25 | The pages of students and applicants shall be designed for the phone first, staff pages for the computer first; both work on a phone. | M |

## Dashboards

Each box appears when its module is built.

| ID | Requirement | Pri |
|---|---|---|
| UI-26 | A dashboard shall show up to four number boxes (small gray label, large bold number), then "To do" (each line a link to the thing that waits, with a status label) next to a short table or chart, then a list or the latest notices, as in the portal demo. | M |
| UI-27 | The student dashboard shall show attendance, dues, CGPA and the next class or examination; to do: registration, payment and the exam entry form; and today's routine. | S |
| UI-28 | The applicant dashboard shall show the state of the application step by step, the next deadline, the admit card and the result. | S |
| UI-29 | The dashboard of a teacher, mentor or examiner shall show today's classes, attendance not yet recorded and marks not yet entered; for a mentor also the students of the section with low attendance. | S |
| UI-30 | The dashboard of a Department Chairman or Coordinator shall show students per batch, offerings without a teacher, requests to approve, and the attendance and results of the department. | S |
| UI-31 | The Registrar's dashboard shall show students per department and status, the registrations of the current semester, requests to approve and admissions. | S |
| UI-32 | The dashboard of the Controller, the examination office and the Examination Committee shall show examination events, mark submission per course, results waiting for approval and re-scrutiny requests. | S |
| UI-33 | The Accountant's dashboard shall show the amount collected today and this semester, dues outstanding, payments to check and collection per department. | S |
| UI-34 | The System Administrator's dashboard shall show active users, locked accounts, failed messages, the last backup and the latest important audit entries. | S |
| UI-35 | The dashboard of the Admission Committee, a Tabulator, a Clearance Officer or a Website Editor shall show "To do", links to their pages and the latest notices. | S |
| UI-36 | Charts shall be simple bar or line charts with the numbers visible, in black and grays; red only for a bad value. The chart library needs an ADR approved by the product owner. | S |

## Tables and lists

| ID | Requirement | Pri |
|---|---|---|
| UI-37 | A table shall be white with a `#DDDDDD` border, a heading row in bold on `#F5F5F5`, thin lines between rows and no stripes. Tables inside dashboard boxes are compact. | M |
| UI-38 | A row under the mouse shall be `#F5F5F5`. The first column (name or number) shall be the link to the details, in bold black. | M |
| UI-39 | Text shall be left-aligned, numbers and money right-aligned, the status shown as a label (UI-06), and buttons small in the last column on the right. | M |
| UI-40 | Where sorting is useful, a click on a column heading shall sort the list, and a black arrow shows the direction. | S |
| UI-41 | Search and filters shall be in one line above the table: small labels above the fields, the search box, the filters, a black Search button and "Clear" as a text link that removes all filters. | M |
| UI-42 | A list shall show 20 rows per page, with "Showing 1–20 of 236" on the left and Previous, page numbers and Next on the right; the current page filled black, the others with a gray outline. | M |
| UI-43 | An empty list shall show, in gray, a sentence that says why it is empty and what to do, for example "No account matches. Change the filters." | M |
| UI-44 | On the pages of applicants and students each table row shall become a small box on a phone, with the column names in front of the values. On staff pages a wide table may scroll sideways inside its box. | M |
| UI-45 | In large entry tables (marks, attendance) the heading row and the student's name shall stay visible when scrolling, the keyboard shall move from field to field, and a wrong value shall get a red border and a red message at once. | M |

## Buttons

| ID | Requirement | Pri |
|---|---|---|
| UI-46 | Buttons shall look as follows. *Main* (Save, Create, Submit, Search) and *Approve* (Approve, Publish, Confirm payment): filled black, `#333333` under the mouse; a form has one filled black button. *Danger* (Delete, Deactivate, Revoke, Withdraw, Reject): red outline, filled red under the mouse and on the last confirmation. *Normal* (Edit, View, Back, Previous, Next) and *Export* (Excel, PDF, Print): white with a `#DDDDDD` border and black text, light gray under the mouse. *Cancel* and *Clear*: gray underlined text. | M |
| UI-47 | Where records are never deleted (BR-42), the button shall name what really happens (Deactivate, Revoke, Withdraw). "Delete" shall appear only where something may really be removed, for example an unsent draft. | M |
| UI-48 | Buttons shall have 6 px corners, be small in tables, filter lines and page numbers, and use the full width on a phone at the end of a form. | M |
| UI-49 | The main button shall come first on the left, then the others, and Cancel last. | M |
| UI-50 | After a click a button that sends a form shall be switched off and say "Saving…", so a form is never sent twice. | M |
| UI-51 | A dangerous action shall be confirmed on a page of its own that says what will happen and asks for the reason; its last button is filled red. A small window may be used only when no reason is needed. | M |

## Forms

| ID | Requirement | Pri |
|---|---|---|
| UI-52 | A label shall be above its field. Fields shall be in one column on a phone and in two on a computer when they belong together. Fields shall have a `#949494` border; a field in use shall have a black border with a light gray ring. | M |
| UI-53 | A required field shall have a black star after its label, and the line "Fields with * are required" shall be above the form. | M |
| UI-54 | An error shall appear in red under its field and in a short summary at the top of the form. What the user typed is kept. | M |
| UI-55 | Long forms (admission, student profile) shall be split into steps with their names at the top; each step is saved. | S |
| UI-56 | A file field shall say under it which file types and which largest size are allowed. | M |

## Boxes, messages and other parts

| ID | Requirement | Pri |
|---|---|---|
| UI-57 | A box shall be white with a 1 px `#DDDDDD` border, 6 px corners, 16 px space inside, no shadow and a small bold title. On the public website a box that is a link shall get a `#BBBBBB` border under the mouse. | M |
| UI-58 | A details page (one student, one user) shall show the name, number, status and buttons at the top, and below them the groups in boxes, or in tabs when there are more than four groups. | M |
| UI-59 | A message after an action shall be a light gray bar `#F5F5F5` with a gray border and a 4 px left edge: black for success and warnings, with "Warning:" at the start of a warning, and red for errors. It stays until the next page. | M |
| UI-60 | A history (audit, versions, decisions) shall be a table with the newest on top: when, who, what, old value and new value. | M |
| UI-61 | Dates shall be shown as "21 Dec 2026", times as "2:30 PM", date and time as "21 Dec 2026, 9:14 AM", money as "৳ 12,500.00", marks as "78.50" and GPA as "3.75". | M |
| UI-62 | Error pages (not found, no permission) shall use the normal layout with a clear sentence and a button back to the dashboard. | M |
| UI-63 | A printed page shall leave out the side menu, the top menu and the buttons, and show the university name and the date at the top. Official documents are always made as PDF. | S |
| UI-64 | Two minutes before a session ends, a small window shall ask "Stay signed in?". | S |

## How the pages are built

| ID | Requirement | Pri |
|---|---|---|
| UI-65 | `.cshtml` files shall contain no `style="..."` attributes and no `<style>` blocks. Bootstrap classes come first; what is missing goes into the shared CSS files. | M |
| UI-66 | The CSS shall be in `wwwroot/css/`: `theme.css` (colours, font and sizes as variables such as `--uas-black` and `--uas-red`), `layout.css` (side menu, top menu, footer), `components.css` (tables, buttons, boxes, labels) and `print.css`. Colour values shall be written only in `theme.css`. | M |
| UI-67 | The table, the top of the page, the filter line, the status label, the number box, the empty list and the confirmation shall each be built once and used by every module. A page never makes its own version. | M |
| UI-68 | JavaScript shall be as little as possible, in files in `wwwroot/js/`, never inside a page. The side menu uses the Bootstrap script that is already installed. | M |
| UI-69 | A page visible only during development shall show every button, table, form field, box, label and message, so the look can be checked in one place. | S |
| UI-70 | No further wishes for now. | C |
