# UI decisions

Status: Draft

The product owner decides here how the whole system looks. Claude turns the answers into clear requirements in
`ui-final.md`.

## How to fill this in

1. Write after **Your answer:**. Short notes are enough; spelling and grammar do not matter.
2. Leave an answer empty to accept the proposal.
3. Questions with a ★ have no good proposal. Please answer them yourself.
4. When words are not enough, use the two reference lines under each question. Both are optional:
   - **Reference website:** a link, and which part you like (colours, menu, tables, the whole page).
   - **Reference image:** the file name of a screenshot or sketch that you put in `docs/ui/images/` (PNG or JPG).
     More in `docs/ui/images/README.md`.

   For example:

   ```
   - Your answer: like the menu on this site, but in our blue
   - Reference website: https://example.edu/portal (only the side menu)
   - Reference image: menu-example.png
   ```

5. When you have finished, change the second line of this file to `Status: Ready` and run `/finalize-ui`.

Good to know:

- The system uses Bootstrap 5.3, which is already installed. No React, Angular or similar.
- These points are already in the requirements, so they are not asked again: pages work on a phone 360 px wide
  (NFR-USA-01), colours are easy to read (NFR-USA-02), errors say what to do (NFR-USA-04), the interface is in English.

---

## A. Identity and colours

**D-01 ★ Name of the university, full and short**

- Proposal: "University Automation System" and "UAS", as today
- Your answer: Agreed with the proposal.
- Reference website:
- Reference image:

**D-02 ★ Logo**

- Proposal: no logo yet; the short name is shown as text. To add one, save it as `docs/ui/images/logo.png` (or `.svg`)
  and write "logo.png" here. This image is used in the system, not only as an idea
- Your answer:
- Reference website:
- Reference image:

**D-03 ★ Websites or systems whose look you like (one to three links, and what you like about each)**

- Proposal: none
- Your answer:
- Reference website:
- Reference image:

**D-04 Main colour (header, main buttons, links)**

- Proposal: dark blue `#1F4E79`, darker `#163A5A` under the mouse
- Your answer:
- Reference website:
- Reference image:

**D-05 Background**

- Proposal: very light grey page `#F5F7FA`, white boxes, thin grey borders `#D5DCE4`
- Your answer:
- Reference website:
- Reference image:

**D-06 Meaning of colours, the same everywhere**

- Proposal: green = done or active, amber = waiting, red = refused, ended or dangerous, blue = information,
  grey = not active. The text always says it too, never the colour alone
- Your answer:
- Reference website:
- Reference image:

**D-07 Font**

- Proposal: the standard font of the device (fast, nothing to download); for Bangla text Noto Sans Bengali, if the
  device has it
- Your answer:
- Reference website:
- Reference image:

**D-08 Dark mode**

- Proposal: no, only the light look
- Your answer:
- Reference website:
- Reference image:

**D-09 General style**

- Proposal: simple and flat, slightly round corners (6 px), very light shadow on boxes, no animations
- Your answer:
- Reference website:
- Reference image:

## B. Shared layout

**D-10 Which layouts are there?**

- Proposal: three. _Public_ (website, notices, results), _Sign-in_ (one small box in the middle) and _Portal_ (all pages
  after sign-in). Every page uses one of them
- Your answer:
- Reference website:
- Reference image:

**D-11 Header of the portal**

- Proposal: logo and short name on the left; on the right the notices, then the user's name with a small menu
  (my account, sign out). It stays visible when scrolling
- Your answer:
- Reference website:
- Reference image:

**D-12 Footer**

- Proposal: one line with the university name, the year and a contact link. On the public website also address, telephone,
  email and useful links
- Your answer:
- Reference website:
- Reference image:

**D-13 ★ Contact details for the footer (address, telephone, email)**

- Proposal: placeholders clearly marked as such
- Your answer:
- Reference website:
- Reference image:

**D-14 Width of the content**

- Proposal: full width in the portal, because tables need room; forms and long texts not wider than 720 px; the public
  website at most 1200 px
- Your answer:
- Reference website:
- Reference image:

**D-15 Top of each page**

- Proposal: the path (Administration / Users), the title, and the main button on the right
- Your answer:
- Reference website:
- Reference image:

## C. Menu

**D-16 Where is the menu in the portal?**

- Proposal: a dark side menu on the left (`#12304B`), 250 px wide
- Your answer:
- Reference website:
- Reference image:

**D-17 Can it be folded?**

- Proposal: on a computer it folds to icons only; on a phone it is hidden and opens with the menu button
- Your answer:
- Reference website:
- Reference image:

**D-18 How is it ordered?**

- Proposal: Dashboard first, then one group per module with its pages. Only the group in use is open. Pages that a
  user may not open are not shown
- Your answer:
- Reference website:
- Reference image:

**D-19 Current page and mouse-over**

- Proposal: current page with a lighter blue background `#2C6AA0` and white text; mouse-over slightly lighter
- Your answer:
- Reference website:
- Reference image:

**D-20 Menu of the public website**

- Proposal: at the top: Home, About, Departments, Admission, Notices, Results, Contact, and a Sign in button
- Your answer:
- Reference website:
- Reference image:

**D-21 Icons**

- Proposal: yes, Bootstrap Icons (free), in the menu, on the dashboard boxes and on common buttons, always next to a word.
  This adds one library, so it needs your approval: an answer here counts as approval
- Your answer:
- Reference website:
- Reference image:

## D. Layout for each role

**D-22 One look or a different look for each role?**

- Proposal: the same portal layout and colours for everybody. Only the menu and the dashboard differ. This is easier to
  learn and to maintain
- Your answer:
- Reference website:
- Reference image:

**D-23 A person with several roles (for example a teacher who is also Chairman)**

- Proposal: one menu with the pages of all their roles, and one dashboard with the boxes of all their roles.
  No switching between roles
- Your answer:
- Reference website:
- Reference image:

**D-24 A person with an acting appointment**

- Proposal: a small note in the header, for example "Acting Registrar until 30 Jun 2027"
- Your answer:
- Reference website:
- Reference image:

**D-25 Student portal on a phone**

- Proposal: students and applicants mostly use phones, so their pages are designed for the phone first; staff pages for
  the computer first, but they also work on a phone
- Your answer:
- Reference website:
- Reference image:

## E. Dashboards

Each box appears when its module is built. The requirements ask for dashboards for the Registrar, the Controller, the
Chairmen and the Accountant (FR-SEC-11). The others are a proposal made from what each user needs to see (UR-01 to UR-40).

**D-26 What does a dashboard look like?**

- Proposal: up to four number boxes at the top, then "To do" (things that wait for this person), then one or two charts or
  short tables, then the latest notices
- Your answer:
- Reference website:
- Reference image:

**D-27 Student**

- Proposal: attendance, dues, CGPA, next class or examination; to do: registration, payment, exam form; today's routine
- Your answer:
- Reference website:
- Reference image:

**D-28 Applicant**

- Proposal: state of the application step by step, next deadline, admit card, result
- Your answer:
- Reference website:
- Reference image:

**D-29 Teacher, Mentor and Examiner**

- Proposal: today's classes, attendance not yet recorded, marks not yet entered; for a mentor the students with low attendance
- Your answer:
- Reference website:
- Reference image:

**D-30 Department Chairman and Coordinator**

- Proposal: students per batch, offerings without a teacher, requests to approve, attendance and results of the department
- Your answer:
- Reference website:
- Reference image:

**D-31 Registrar**

- Proposal: students per department and status, registrations of this semester, requests to approve, admissions
- Your answer:
- Reference website:
- Reference image:

**D-32 Controller, examination office and Examination Committee**

- Proposal: examination events, mark submission per course, results waiting for approval, re-scrutiny requests
- Your answer:
- Reference website:
- Reference image:

**D-33 Accountant**

- Proposal: collected today and this semester, dues outstanding, payments to check, collection per department
- Your answer:
- Reference website:
- Reference image:

**D-34 System Administrator**

- Proposal: active users, locked accounts, failed messages, last backup, latest important audit entries
- Your answer:
- Reference website:
- Reference image:

**D-35 Other roles (Admission Committee, Tabulator, Clearance Officer, Website Editor)**

- Proposal: only "To do", their own pages and the latest notices
- Your answer:
- Reference website:
- Reference image:

**D-36 Charts**

- Proposal: simple bar and line charts, always with the numbers visible. This needs one chart library; Claude proposes one
  for your approval when the first dashboard is built
- Your answer:
- Reference website:
- Reference image:

## F. Tables and lists

Most pages show information, so one table design is used everywhere.

**D-37 Look of a table**

- Proposal: white, light blue-grey heading row `#E9EFF5` in bold, thin lines between rows, no coloured stripes
- Your answer:
- Reference website:
- Reference image:

**D-38 Mouse over a row**

- Proposal: light blue `#EEF4FA`. The first column (name or number) is the link to the details
- Your answer:
- Reference website:
- Reference image:

**D-39 Columns**

- Proposal: text on the left, numbers and money on the right, status as a small coloured label, buttons in the last column
- Your answer:
- Reference website:
- Reference image:

**D-40 Sorting**

- Proposal: click a column heading to sort; a small arrow shows the direction. Only where sorting is useful
- Your answer:
- Reference website:
- Reference image:

**D-41 Search and filters**

- Proposal: in one line above the table: search box, filters, Search button, and Clear to remove all filters
- Your answer:
- Reference website:
- Reference image:

**D-42 Pages of a list**

- Proposal: 20 rows per page, with Previous, page numbers, Next and the total
- Your answer:
- Reference website:
- Reference image:

**D-43 Empty list**

- Proposal: a sentence that says why it is empty and what to do, for example "No account matches. Change the filters."
- Your answer:
- Reference website:
- Reference image:

**D-44 Tables on a phone**

- Proposal: each row becomes a small box with the column names in front of the values, so nobody scrolls sideways
- Your answer:
- Reference website:
- Reference image:

**D-45 Large entry tables (marks, attendance)**

- Proposal: the heading row and the student name stay visible when scrolling; the keyboard moves from field to field; wrong
  values are marked at once
- Your answer:
- Reference website:
- Reference image:

## G. Buttons

**D-46 Colours of the buttons**

- Proposal:

    | Kind    | Used for                                     | Look                                                                           |
    | ------- | -------------------------------------------- | ------------------------------------------------------------------------------ |
    | Main    | Save, Create, Submit, Search                 | filled blue `#1F4E79`; only one filled button per form                         |
    | Approve | Approve, Publish, Confirm payment            | filled green `#1E7B4A`                                                         |
    | Danger  | Delete, Deactivate, Revoke, Withdraw, Reject | red `#B42318`: red outline in lists and pages, filled on the last confirmation |
    | Normal  | Edit, View, Back, Previous, Next             | grey outline                                                                   |
    | Export  | Excel, PDF, Print                            | blue outline with an icon                                                      |
    | Cancel  | Cancel                                       | text only                                                                      |

- Your answer:
- Reference website:
- Reference image:

**D-47 "Delete"**

- Proposal: academic and financial records are never deleted (BR-42). There the button says what really happens: Deactivate,
  Revoke, Withdraw. "Delete" appears only where something may really be removed, for example an unsent draft
- Your answer:
- Reference website:
- Reference image:

**D-48 Size, shape and mouse-over**

- Proposal: normal size, small inside tables, slightly round corners; darker under the mouse; on a phone full width
- Your answer:
- Reference website:
- Reference image:

**D-49 Order**

- Proposal: main button first on the left, then the others, Cancel last
- Your answer:
- Reference website:
- Reference image:

**D-50 After a click**

- Proposal: the button is switched off and shows "Saving…", so nobody sends a form twice
- Your answer:
- Reference website:
- Reference image:

**D-51 Confirmation of a dangerous action**

- Proposal: a page of its own that says what will happen and asks for the reason, as today. A small window (pop-up) only when
  no reason is needed
- Your answer:
- Reference website:
- Reference image:

## H. Forms

**D-52 Labels and fields**

- Proposal: label above the field; one column on a phone, two on a computer when the fields belong together
- Your answer:
- Reference website:
- Reference image:

**D-53 Required fields**

- Proposal: a red star after the label, and one line above the form: "Fields with \* are required"
- Your answer:
- Reference website:
- Reference image:

**D-54 Errors**

- Proposal: in red under the field, and a short summary at the top of the form. What was typed is kept
- Your answer:
- Reference website:
- Reference image:

**D-55 Long forms (admission, student profile)**

- Proposal: split into steps with the names of the steps at the top; each step is saved
- Your answer:
- Reference website:
- Reference image:

**D-56 File upload**

- Proposal: a normal file field; allowed types and largest size are written under it
- Your answer:
- Reference website:
- Reference image:

## I. Boxes, messages and details

**D-57 Boxes (cards)**

- Proposal: white with a thin border and a title; used for dashboard numbers and for groups of information
- Your answer:
- Reference website:
- Reference image:

**D-58 Details page (one student, one user)**

- Proposal: name, number, status and buttons at the top; below it groups in boxes, or tabs when there are more than four groups
- Your answer:
- Reference website:
- Reference image:

**D-59 Messages after an action**

- Proposal: a green bar at the top of the page for success, red for an error, amber for a warning. It stays until the next page
- Your answer:
- Reference website:
- Reference image:

**D-60 History (audit, versions, decisions)**

- Proposal: a table with the newest on top: when, who, what, old value, new value
- Your answer:
- Reference website:
- Reference image:

**D-61 Dates, money and numbers**

- Proposal: 21 Dec 2026; 2:30 PM; ৳ 12,500.00; marks 78.50; GPA 3.75
- Your answer:
- Reference website:
- Reference image:

**D-62 Error pages (not found, no permission)**

- Proposal: the normal layout with a clear sentence and a button back to the dashboard
- Your answer:
- Reference website:
- Reference image:

**D-63 Printing**

- Proposal: menu, header and buttons are left out, and the university name and the date are at the top. Official
  documents are always made as PDF
- Your answer:
- Reference website:
- Reference image:

**D-64 Warning before the session ends**

- Proposal: two minutes before, a small window asks "Stay signed in?"
- Your answer:
- Reference website:
- Reference image:

## J. How the CSS is organised

**D-65 Where may CSS be written?**

- Proposal: clean `.cshtml` files only: no `style="..."` and no `<style>` blocks. First Bootstrap classes; what is missing goes
  into the shared CSS files. One change then changes the whole system
- Your answer:
- Reference website:
- Reference image:

**D-66 CSS files**

- Proposal: in `wwwroot/css/`: `theme.css` (colours, font, sizes as variables), `layout.css` (header, menu, footer),
  `components.css` (tables, buttons, boxes, labels), `print.css`. Colours are written only in `theme.css`
- Your answer:
- Reference website:
- Reference image:

**D-67 Shared parts**

- Proposal: table, page title, filter line, status label, number box, empty list and confirmation are built once and used by
  every module. A page never makes its own version
- Your answer:
- Reference website:
- Reference image:

**D-68 JavaScript**

- Proposal: as little as possible, in files in `wwwroot/js/`, never inside the page
- Your answer:
- Reference website:
- Reference image:

**D-69 Example page**

- Proposal: one page, visible only during development, that shows every button, table, form and box. You can check the look
  there before it is used everywhere
- Your answer:
- Reference website:
- Reference image:

## K. Anything else

**D-70 Other wishes**

- Proposal: none
- Your answer:
- Reference website:
- Reference image:
