# UI decisions

> **When you have answered the questions yourself, type this one command in Claude Code:**
>
> ```
> /finalize-ui final
> ```
>
> Claude then removes the temporary note and every "Implement now (interim)" line, stops using the demos as the main
> reference, and runs the normal flow with your own answers (see `ui-final.md`, "The whole flow").
> A question you left empty then takes its **Proposal**, not the interim value. To keep an interim value, copy it into
> **Your answer** first. Claude lists every question whose result changes, so nothing changes without you seeing it.

> ## TEMPORARY NOTE FROM THE PRODUCT OWNER: read this before the questions below
>
> I can't fill in all the UI decisions in this file right now. Until I do, use this note as my answer for the whole
> file. Write `ui-final.md` from it and mark it **"Interim – based on the temporary note"**. Later I will delete this
> note and answer each question myself. My own answers will then replace anything decided here.
>
> **What I want:** a very simple, beginner-level design. Few colours, no decoration, small and clean.
>
> **Look at these first. They are the main reference.**
> - `docs/ui/reference/dashboard-demo.html`: the portal (everything after sign-in)
> - `docs/ui/reference/public-website-demo.html`: the public website
>
> Copy their look: colours, spacing, side menu, tables, buttons and labels. They are demos only. The real code still
> follows D-65 to D-69: no inline styles or `<style>` blocks in `.cshtml`, and colours only in `theme.css`.
>
> **Websites to look at (optional, if you can open the web):**
> - https://getbootstrap.com/docs/5.3/examples/sidebars/ : the side menu style (the first, simple one)
> - https://getbootstrap.com/docs/5.3/examples/dashboard/ : only the content area. Ignore its top header, because I don't want one
> - https://getbootstrap.com/docs/5.3/examples/headers/ and https://getbootstrap.com/docs/5.3/examples/footers/ : simple menu and footer for the public website
>
> **Colours (D-04, D-05, D-06): only black, white, gray and red. No blue, green or amber anywhere.**
> - Black `#111111` and white `#FFFFFF` are the main contrast of the whole system: text, main buttons, side menu.
> - Gray is for hover, table borders, table heading row, secondary text and inactive things:
>   `#F5F5F5` (hover, heading row), `#DDDDDD` (borders), `#666666` (secondary text), `#2B2B2B` (hover inside the black side menu).
> - Red `#C8102E` only for dangerous actions (Delete, Deactivate, Revoke, Withdraw, Reject) and for errors or bad states
>   (refused, locked, overdue). Never as decoration.
> - Status labels: black filled = active or done; black outline = waiting; gray = not active; red outline = refused,
>   ended, locked or overdue. The word always says the state too.
>
> **Layout (D-10 to D-17)**
> - Portal: **side menu only. No header and no footer.** The side menu is black, 240 px wide, always open on a
>   computer. On a phone it is hidden and opens with a "Menu" button. No folding to icons.
> - The things the proposal put in the header go at the bottom of the side menu instead: user name, role,
>   My account, Sign out, and small Help and About links. Notices go in the menu as a normal page.
> - Current menu item: white background, black bold text. Hover: `#2B2B2B`.
> - Sign-in layout: one small white box in the middle, as proposed.
> - Public website: white top menu with the pages from D-20 and a black Sign in button. Black footer with name,
>   contact placeholders (D-13) and useful links.
>
> **Side menu with submenus (D-18), added later:** the side menu has submenus, so that the main menu looks clean and
> organised. Each main item opens a dropdown with the pages that belong to it. Opening and closing must be smooth.
>
> **Buttons (D-46)**
> - Main (Save, Create, Submit, Search) and Approve (Approve, Publish, Confirm payment): filled black.
> - Danger: red outline in lists and pages, filled red on the last confirmation.
> - Normal and Export: gray outline (`#DDDDDD` border, black text).
> - Cancel: text only.
>
> **Messages (D-59):** light gray bar `#F5F5F5` with a black left edge for success and warnings (the text says
> "Warning" when it is one). Red left edge for errors.
>
> **Icons (D-21):** no icon library for now. Words only.
>
> **Charts (D-36):** keep the proposal, but charts use black and grays only. Red only for a bad value.
>
> **Everything else:** for every question not mentioned in this note (D-01 to D-70), accept the proposal written under
> that question. Replace any blue, green or amber in a proposal with the colours above.

Status: Ready (interim: the temporary note above answers every question for now)

The product owner decides here how the whole system looks. Claude turns the answers into clear requirements in
`ui-final.md`.

## How to fill this in

1. **Implement now (interim)** under each question says what the system uses until you answer that question yourself.
   It follows the temporary note and the demos. You do not need to change it: your answer replaces it.
2. Write after **Your answer:**. Short notes are enough; spelling and grammar do not matter.
3. Leave an answer empty to accept the proposal.
4. Questions with a ★ have no good proposal. Please answer them yourself.
5. When words are not enough, use the two reference lines under each question. Both are optional:
   - **Reference website:** a link, and which part you like (colours, menu, tables, the whole page).
   - **Reference image:** the file name of a screenshot or sketch that you put in `docs/ui/images/` (PNG or JPG).
     More in `docs/ui/images/README.md`.

   For example:

   ```
   - Your answer: like the menu on this site, but in our blue
   - Reference website: https://example.edu/portal (only the side menu)
   - Reference image: menu-example.png
   ```

6. When you have finished, run `/finalize-ui final` (see the box at the top). You do not need to delete anything yourself.

Good to know:

- The system uses Bootstrap 5.3, which is already installed. No React, Angular or similar.
- These points are already in the requirements, so they are not asked again: pages work on a phone 360 px wide
  (NFR-USA-01), colours are easy to read (NFR-USA-02), errors say what to do (NFR-USA-04), the interface is in English.

---

## A. Identity and colours

**D-01 ★ Name of the university, full and short**

- Proposal: "University Automation System" and "UAS", as today
- Implement now (interim): "University Automation System" and "UAS", as proposed
- Your answer: Agreed with the proposal.
- Reference website:
- Reference image:

**D-02 ★ Logo**

- Proposal: no logo yet; the short name is shown as text. To add one, save it as `docs/ui/images/logo.png` (or `.svg`)
  and write "logo.png" here. This image is used in the system, not only as an idea
- Implement now (interim): no logo: "UAS" in bold with "University Automation System" in small gray text under it, at the top of the side menu and in the public top menu
- Your answer:
- Reference website:
- Reference image:

**D-03 ★ Websites or systems whose look you like (one to three links, and what you like about each)**

- Proposal: the two demos in `docs/ui/reference/`, and the Bootstrap 5.3 examples "Sidebars" and "Dashboard", because they
  use the same library as the system and need no extra code
- Implement now (interim): the two demos in `docs/ui/reference/` are the main reference; for the side menu also the first Bootstrap "Sidebars" example, and for the content area the Bootstrap "Dashboard" example without its top header
- Your answer:
- Reference website:
- Reference image:

**D-04 Main colour (header, main buttons, links)**

- Proposal: dark blue `#1F4E79`, darker `#163A5A` under the mouse
- Implement now (interim): black `#111111` with white text; `#333333` under the mouse. No blue
- Your answer:
- Reference website:
- Reference image:

**D-05 Background**

- Proposal: very light grey page `#F5F7FA`, white boxes, thin grey borders `#D5DCE4`
- Implement now (interim): white page and white boxes; borders `#DDDDDD`; light gray `#F5F5F5` for mouse-over, the table heading row and every second section of the public website
- Your answer:
- Reference website:
- Reference image:

**D-06 Meaning of colours, the same everywhere**

- Proposal: green = done or active, amber = waiting, red = refused, ended or dangerous, blue = information,
  grey = not active. The text always says it too, never the colour alone
- Implement now (interim): only black, white, gray and red. Labels: black filled = active or done; black outline = waiting; gray = not active; red outline = refused, ended, locked or overdue. The word always says the state
- Your answer:
- Reference website:
- Reference image:

**D-07 Font**

- Proposal: the standard font of the device (fast, nothing to download); for Bangla text Noto Sans Bengali, if the
  device has it
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

**D-08 Dark mode**

- Proposal: no, only the light look
- Implement now (interim): no dark mode
- Your answer:
- Reference website:
- Reference image:

**D-09 General style**

- Proposal: simple and flat, slightly round corners (6 px), very light shadow on boxes, no animations
- Implement now (interim): simple and flat; corners 6 px on boxes and buttons, 4 px on labels; no shadows. The only movement is the opening and closing of a submenu (D-18)
- Your answer:
- Reference website:
- Reference image:

## B. Shared layout

**D-10 Which layouts are there?**

- Proposal: three. _Public_ (website, notices, results), _Sign-in_ (one small box in the middle) and _Portal_ (all pages
  after sign-in). Every page uses one of them
- Implement now (interim): the three layouts as proposed. Portal: side menu only, no header and no footer. Public website: white top menu, a plain black block with the title, short text and two buttons, then sections with boxes and the latest notices, then the black footer
- Your answer:
- Reference website:
- Reference image:

**D-11 Header of the portal**

- Proposal: logo and short name on the left; on the right the notices, then the user's name with a small menu
  (my account, sign out). It stays visible when scrolling
- Implement now (interim): no header in the portal. User name, role, acting appointment, My account, Sign out, and small Help and About links are at the bottom of the side menu. Notices are a normal page in the menu
- Your answer:
- Reference website:
- Reference image:

**D-12 Footer**

- Proposal: one line with the university name, the year and a contact link. On the public website also address, telephone,
  email and useful links
- Implement now (interim): no footer in the portal. Public website: black footer with the university name, the contact details (D-13), "Useful links" (Admission, Notices, Results), "Help" (Contact, About, Sign in) and "© <this year> University Automation System"
- Your answer:
- Reference website:
- Reference image:

**D-13 ★ Contact details for the footer (address, telephone, email)**

- Proposal: placeholders clearly marked as such
- Implement now (interim): placeholders in gray italic text: "[Address – to be provided]", "[Telephone – to be provided]", "[Email – to be provided]"
- Your answer:
- Reference website:
- Reference image:

**D-14 Width of the content**

- Proposal: full width in the portal, because tables need room; forms and long texts not wider than 720 px; the public
  website at most 1200 px
- Implement now (interim): portal: content uses the full width next to the side menu, with 24 px space around it. Public website: at most 1200 px wide, 20 px space at the sides. Forms and long texts: at most 720 px
- Your answer:
- Reference website:
- Reference image:

**D-15 Top of each page**

- Proposal: the path (Administration / Users), the title, and the main button on the right
- Implement now (interim): a small gray path ("Home / Dashboard"), the title in bold below it, and the main button on the right. On a phone the button moves under the title
- Your answer:
- Reference website:
- Reference image:

## C. Menu

**D-16 Where is the menu in the portal?**

- Proposal: a dark side menu on the left (`#12304B`), 250 px wide
- Implement now (interim): black side menu (`#111111`), 240 px wide, always open on a computer (992 px wide or more). It stays in place when the page scrolls
- Your answer:
- Reference website:
- Reference image:

**D-17 Can it be folded?**

- Proposal: on a computer it folds to icons only; on a phone it is hidden and opens with the menu button
- Implement now (interim): no folding to icons. Below 992 px the side menu is hidden; a "☰ Menu" button at the top of the page opens it from the left over the page, with a close button
- Your answer:
- Reference website:
- Reference image:

**D-18 How is it ordered?**

- Proposal: Dashboard first, then one main item per module. A click on it opens a submenu with the pages of that module,
  with a short slide and an arrow that turns. Only the group in use is open. Pages that a user may not open are not shown,
  and a module without such pages is not shown at all
- Implement now (interim): Dashboard first, then one main item per module (for example Students, Examinations, Accounts, Administration). A click opens or closes its submenu with a smooth slide of about 0.2 seconds and an arrow that turns. Opening one closes the others. The submenu of the current page is open when the page loads. Pages a user may not open are hidden, and so is a module without such pages. It works with the keyboard, and does not move for people whose device asks for less motion
- Your answer:
- Reference website:
- Reference image:

**D-19 Current page and mouse-over**

- Proposal: current page with a lighter blue background `#2C6AA0` and white text; mouse-over slightly lighter
- Implement now (interim): current page: white background, black bold text. Mouse-over: `#2B2B2B` with white text. The main item of the current page is shown in bold
- Your answer:
- Reference website:
- Reference image:

**D-20 Menu of the public website**

- Proposal: at the top: Home, About, Departments, Admission, Notices, Results, Contact, and a Sign in button
- Implement now (interim): white top menu: Home, About, Departments, Admission, Notices, Results, Contact. Current page in bold with a black line under it; light gray under the mouse; black "Sign in" button on the right. On a phone the menu folds behind a menu button
- Your answer:
- Reference website:
- Reference image:

**D-21 Icons**

- Proposal: yes, Bootstrap Icons (free), in the menu, on the dashboard boxes and on common buttons, always next to a word.
  This adds one library, so it needs your approval: an answer here counts as approval
- Implement now (interim): no icon library; words only. The menu button uses the character ☰
- Your answer:
- Reference website:
- Reference image:

## D. Layout for each role

**D-22 One look or a different look for each role?**

- Proposal: the same portal layout and colours for everybody. Only the menu and the dashboard differ. This is easier to
  learn and to maintain
- Implement now (interim): the same portal layout and colours for everybody, as proposed
- Your answer:
- Reference website:
- Reference image:

**D-23 A person with several roles (for example a teacher who is also Chairman)**

- Proposal: one menu with the pages of all their roles, and one dashboard with the boxes of all their roles.
  No switching between roles
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

**D-24 A person with an acting appointment**

- Proposal: a small note in the header, for example "Acting Registrar until 30 Jun 2027"
- Implement now (interim): shown under the user's name at the bottom of the side menu, for example "Acting Registrar until 30 Jun 2027", because the portal has no header
- Your answer:
- Reference website:
- Reference image:

**D-25 Student portal on a phone**

- Proposal: students and applicants mostly use phones, so their pages are designed for the phone first; staff pages for
  the computer first, but they also work on a phone
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

## E. Dashboards

Each box appears when its module is built. The requirements ask for dashboards for the Registrar, the Controller, the
Chairmen and the Accountant (FR-SEC-11). The others are a proposal made from what each user needs to see (UR-01 to UR-40).

**D-26 What does a dashboard look like?**

- Proposal: up to four number boxes at the top, then "To do" (things that wait for this person), then one or two charts or
  short tables, then the latest notices
- Implement now (interim): up to four number boxes (small gray label, large bold number), then "To do" (each line a link with a status label) next to a short table, then a full list or the latest notices, as in the portal demo
- Your answer:
- Reference website:
- Reference image:

**D-27 Student**

- Proposal: attendance, dues, CGPA, next class or examination; to do: registration, payment, exam form; today's routine
- Implement now (interim): as proposed, in the style of the portal demo
- Your answer:
- Reference website:
- Reference image:

**D-28 Applicant**

- Proposal: state of the application step by step, next deadline, admit card, result
- Implement now (interim): as proposed, in the style of the portal demo
- Your answer:
- Reference website:
- Reference image:

**D-29 Teacher, Mentor and Examiner**

- Proposal: today's classes, attendance not yet recorded, marks not yet entered; for a mentor the students with low attendance
- Implement now (interim): as proposed, in the style of the portal demo
- Your answer:
- Reference website:
- Reference image:

**D-30 Department Chairman and Coordinator**

- Proposal: students per batch, offerings without a teacher, requests to approve, attendance and results of the department
- Implement now (interim): as proposed, in the style of the portal demo
- Your answer:
- Reference website:
- Reference image:

**D-31 Registrar**

- Proposal: students per department and status, registrations of this semester, requests to approve, admissions
- Implement now (interim): as proposed, in the style of the portal demo, which shows a Registrar
- Your answer:
- Reference website:
- Reference image:

**D-32 Controller, examination office and Examination Committee**

- Proposal: examination events, mark submission per course, results waiting for approval, re-scrutiny requests
- Implement now (interim): as proposed, in the style of the portal demo
- Your answer:
- Reference website:
- Reference image:

**D-33 Accountant**

- Proposal: collected today and this semester, dues outstanding, payments to check, collection per department
- Implement now (interim): as proposed, in the style of the portal demo
- Your answer:
- Reference website:
- Reference image:

**D-34 System Administrator**

- Proposal: active users, locked accounts, failed messages, last backup, latest important audit entries
- Implement now (interim): as proposed, in the style of the portal demo
- Your answer:
- Reference website:
- Reference image:

**D-35 Other roles (Admission Committee, Tabulator, Clearance Officer, Website Editor)**

- Proposal: only "To do", their own pages and the latest notices
- Implement now (interim): as proposed, in the style of the portal demo
- Your answer:
- Reference website:
- Reference image:

**D-36 Charts**

- Proposal: simple bar and line charts, always with the numbers visible. This needs one chart library; Claude proposes one
  for your approval when the first dashboard is built
- Implement now (interim): simple bar and line charts with the numbers visible, in black and grays only; red only for a bad value. The library is proposed when the first dashboard is built
- Your answer:
- Reference website:
- Reference image:

## F. Tables and lists

Most pages show information, so one table design is used everywhere.

**D-37 Look of a table**

- Proposal: white, light blue-grey heading row `#E9EFF5` in bold, thin lines between rows, no coloured stripes
- Implement now (interim): white, border `#DDDDDD`, heading row `#F5F5F5` in bold, thin lines between rows, no stripes. Tables inside dashboard boxes are more compact
- Your answer:
- Reference website:
- Reference image:

**D-38 Mouse over a row**

- Proposal: light blue `#EEF4FA`. The first column (name or number) is the link to the details
- Implement now (interim): mouse-over `#F5F5F5`. The first column (name or number) is the link to the details, in bold black
- Your answer:
- Reference website:
- Reference image:

**D-39 Columns**

- Proposal: text on the left, numbers and money on the right, status as a small coloured label, buttons in the last column
- Implement now (interim): as proposed; status labels as in D-06; small buttons in the last column, on the right
- Your answer:
- Reference website:
- Reference image:

**D-40 Sorting**

- Proposal: click a column heading to sort; a small arrow shows the direction. Only where sorting is useful
- Implement now (interim): as proposed, with a black arrow
- Your answer:
- Reference website:
- Reference image:

**D-41 Search and filters**

- Proposal: in one line above the table: search box, filters, Search button, and Clear to remove all filters
- Implement now (interim): one line above the table: small labels above the fields, the search box, the filters, a black Search button and "Clear" as a text link
- Your answer:
- Reference website:
- Reference image:

**D-42 Pages of a list**

- Proposal: 20 rows per page, with Previous, page numbers, Next and the total
- Implement now (interim): 20 rows per page. "Showing 1–20 of 236" on the left; Previous, page numbers and Next on the right; the current page filled black, the others with a gray outline
- Your answer:
- Reference website:
- Reference image:

**D-43 Empty list**

- Proposal: a sentence that says why it is empty and what to do, for example "No account matches. Change the filters."
- Implement now (interim): as proposed, in gray text
- Your answer:
- Reference website:
- Reference image:

**D-44 Tables on a phone**

- Proposal: each row becomes a small box with the column names in front of the values, so nobody scrolls sideways
- Implement now (interim): as proposed for the pages of applicants and students (NFR-USA-01). On staff pages a wide table may scroll sideways inside its box, as in the demo
- Your answer:
- Reference website:
- Reference image:

**D-45 Large entry tables (marks, attendance)**

- Proposal: the heading row and the student name stay visible when scrolling; the keyboard moves from field to field; wrong
  values are marked at once
- Implement now (interim): as proposed: a wrong value gets a red border and a red message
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

- Implement now (interim): Main and Approve: filled black, `#333333` under the mouse. Danger: red outline, filled red under the mouse and on the last confirmation. Normal and Export: white with a gray border `#DDDDDD` and black text, light gray under the mouse. Cancel and Clear: gray underlined text
- Your answer:
- Reference website:
- Reference image:

**D-47 "Delete"**

- Proposal: academic and financial records are never deleted (BR-42). There the button says what really happens: Deactivate,
  Revoke, Withdraw. "Delete" appears only where something may really be removed, for example an unsent draft
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

**D-48 Size, shape and mouse-over**

- Proposal: normal size, small inside tables, slightly round corners; darker under the mouse; on a phone full width
- Implement now (interim): corners 6 px; small buttons in tables, filter lines and page numbers; full width on a phone where a form ends
- Your answer:
- Reference website:
- Reference image:

**D-49 Order**

- Proposal: main button first on the left, then the others, Cancel last
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

**D-50 After a click**

- Proposal: the button is switched off and shows "Saving…", so nobody sends a form twice
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

**D-51 Confirmation of a dangerous action**

- Proposal: a page of its own that says what will happen and asks for the reason, as today. A small window (pop-up) only when
  no reason is needed
- Implement now (interim): as proposed; the last button of a confirmation is filled red
- Your answer:
- Reference website:
- Reference image:

## H. Forms

**D-52 Labels and fields**

- Proposal: label above the field; one column on a phone, two on a computer when the fields belong together
- Implement now (interim): as proposed. A field in use gets a black border with a light gray ring
- Your answer:
- Reference website:
- Reference image:

**D-53 Required fields**

- Proposal: a red star after the label, and one line above the form: "Fields with \* are required"
- Implement now (interim): a black star after the label (red is only for errors and danger), and the line "Fields with * are required" above the form
- Your answer:
- Reference website:
- Reference image:

**D-54 Errors**

- Proposal: in red under the field, and a short summary at the top of the form. What was typed is kept
- Implement now (interim): as proposed: red message under the field and a short summary at the top
- Your answer:
- Reference website:
- Reference image:

**D-55 Long forms (admission, student profile)**

- Proposal: split into steps with the names of the steps at the top; each step is saved
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

**D-56 File upload**

- Proposal: a normal file field; allowed types and largest size are written under it
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

## I. Boxes, messages and details

**D-57 Boxes (cards)**

- Proposal: white with a thin border and a title; used for dashboard numbers and for groups of information
- Implement now (interim): white, 1 px border `#DDDDDD`, corners 6 px, 16 px space inside, no shadow, a small bold title. On the public website a box that is a link gets a darker border `#BBBBBB` under the mouse
- Your answer:
- Reference website:
- Reference image:

**D-58 Details page (one student, one user)**

- Proposal: name, number, status and buttons at the top; below it groups in boxes, or tabs when there are more than four groups
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

**D-59 Messages after an action**

- Proposal: a green bar at the top of the page for success, red for an error, amber for a warning. It stays until the next page
- Implement now (interim): light gray bar `#F5F5F5` with a gray border and a black left edge 4 px wide for success and warnings ("Warning:" at the start of a warning); a red left edge for errors
- Your answer:
- Reference website:
- Reference image:

**D-60 History (audit, versions, decisions)**

- Proposal: a table with the newest on top: when, who, what, old value, new value
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

**D-61 Dates, money and numbers**

- Proposal: 21 Dec 2026; 2:30 PM; ৳ 12,500.00; marks 78.50; GPA 3.75
- Implement now (interim): as proposed; date with time as "21 Dec 2026, 9:14 AM"
- Your answer:
- Reference website:
- Reference image:

**D-62 Error pages (not found, no permission)**

- Proposal: the normal layout with a clear sentence and a button back to the dashboard
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

**D-63 Printing**

- Proposal: menu, header and buttons are left out, and the university name and the date are at the top. Official
  documents are always made as PDF
- Implement now (interim): as proposed; the side menu is left out too
- Your answer:
- Reference website:
- Reference image:

**D-64 Warning before the session ends**

- Proposal: two minutes before, a small window asks "Stay signed in?"
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

## J. How the CSS is organised

**D-65 Where may CSS be written?**

- Proposal: clean `.cshtml` files only: no `style="..."` and no `<style>` blocks. First Bootstrap classes; what is missing goes
  into the shared CSS files. One change then changes the whole system
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

**D-66 CSS files**

- Proposal: in `wwwroot/css/`: `theme.css` (colours, font, sizes as variables), `layout.css` (header, menu, footer),
  `components.css` (tables, buttons, boxes, labels), `print.css`. Colours are written only in `theme.css`
- Implement now (interim): as proposed. The colours of the temporary note are variables in `theme.css`, such as `--uas-black` and `--uas-red`
- Your answer:
- Reference website:
- Reference image:

**D-67 Shared parts**

- Proposal: table, page title, filter line, status label, number box, empty list and confirmation are built once and used by
  every module. A page never makes its own version
- Implement now (interim): as proposed; their look comes from the demos
- Your answer:
- Reference website:
- Reference image:

**D-68 JavaScript**

- Proposal: as little as possible, in files in `wwwroot/js/`, never inside the page
- Implement now (interim): as proposed. The side menu and its submenus use the Bootstrap script that is already installed
- Your answer:
- Reference website:
- Reference image:

**D-69 Example page**

- Proposal: one page, visible only during development, that shows every button, table, form and box. You can check the look
  there before it is used everywhere
- Implement now (interim): as proposed
- Your answer:
- Reference website:
- Reference image:

## K. Anything else

**D-70 Other wishes**

- Proposal: none. Write here anything the questions above miss, for example a wish for one page only
- Implement now (interim): nothing more
- Your answer:
- Reference website:
- Reference image:
