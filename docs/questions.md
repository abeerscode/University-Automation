# Open questions for the product owner

Claude adds a question here when the requirements are unclear, contradictory or silent on something a
feature needs. Claude does not guess: it marks the item BLOCKED in `progress.md` and moves on.
The product owner answers under "Answer (product owner)"; Claude then turns the answer into code (and, if it
changes behaviour, an ADR). Requirements files themselves are changed only by the product owner.

The status of every question stands only in the chart below; click a number to go to the question. A new question gets a
row in the chart and a block at the end, in the same form.

## Status chart

| Question      | Topic                                                        | Status                |
| ------------- | ------------------------------------------------------------ | --------------------- |
| [Q-01](#q-01) | Payment gateway                                              | Open                  |
| [Q-02](#q-02) | Email and SMS providers                                      | Open                  |
| [Q-03](#q-03) | Fee amounts                                                  | Open                  |
| [Q-04](#q-04) | How timestamps are stored                                    | Applied               |
| [Q-05](#q-05) | Who sees marks in the audit log                              | Applied               |
| [Q-06](#q-06) | When security settings take effect                           | Applied               |
| [Q-07](#q-07) | Sign-in limit per address                                    | Applied               |
| [Q-08](#q-08) | Reverse proxy in front of the site                           | Applied               |
| [Q-09](#q-09) | Test project for the website                                 | Applied               |
| [Q-10](#q-10) | Who may manage accounts and permissions                      | Applied               |
| [Q-11](#q-11) | Approval records of another department                       | Applied               |
| [Q-12](#q-12) | Who may order an acting appointment                          | Applied               |
| [Q-13](#q-13) | Lowest and highest parameter values                          | Applied               |
| [Q-14](#q-14) | Abandoned notice drafts                                      | Applied in the design |
| [Q-15](#q-15) | System Administrator widening their own access               | Partly applied        |
| [Q-16](#q-16) | Excel and PDF packages                                       | Applied               |
| [Q-17](#q-17) | Where the backups are kept                                   | Applied               |
| [Q-18](#q-18) | Authenticator app for privileged roles                       | Applied               |
| [Q-19](#q-19) | Who orders the acting appointment for each office            | Applied               |
| [Q-20](#q-20) | Who approves the list of appointing bodies                   | Applied               |
| [Q-21](#q-21) | Who enters changes to that list                              | Applied               |
| [Q-22](#q-22) | How a change to that list is confirmed                       | Applied               |
| [Q-23](#q-23) | Same list for permanent privileged roles                     | Applied               |
| [Q-24](#q-24) | Session timeout: 15 or 30 minutes                            | Applied               |
| [Q-25](#q-25) | Session limit of 8 hours                                     | Applied               |
| [Q-26](#q-26) | Upper limits of the academic parameters                      | Applied               |
| [Q-27](#q-27) | PDF library (SkiaSharp)                                      | Applied               |
| [Q-28](#q-28) | Who resets a lost authenticator                              | Open                  |
| [Q-29](#q-29) | Who else needs the authenticator                             | Open                  |
| [Q-30](#q-30) | Failed messages and important audit entries on the dashboard | Open                  |
| [Q-31](#q-31) | Sections when the seats do not divide evenly                 | Open                  |
| [Q-32](#q-32) | Withdrawing an approved curriculum                           | Open                  |
| [Q-33](#q-33) | Removed draft lines and who wrote a curriculum               | Open                  |
| [Q-34](#q-34) | From which day registration is counted                       | Applied               |
| [Q-35](#q-35) | Make-up days: working or calendar days                       | Applied               |
| [Q-36](#q-36) | Limits of changing registration dates by hand                | Open                  |
| [Q-37](#q-37) | What counts as an unusually large change                     | Open                  |
| [Q-38](#q-38) | Make-up day moving into the next semester                    | Open                  |
| [Q-39](#q-39) | Adjusting and cancelling course offerings                    | Open                  |
| [Q-40](#q-40) | Guest teacher who has another role                           | Open                  |
| [Q-41](#q-41) | Batch of the current year at go-live                         | Open                  |
| [Q-42](#q-42) | Who may reassign or discard a notice draft                   | Open                  |
| [Q-43](#q-43) | When a notice draft counts as abandoned                      | Open                  |
| [Q-44](#q-44) | Who approves wider permissions                               | Open                  |
| [Q-45](#q-45) | Which permission changes need approval                       | Open                  |
| [Q-46](#q-46) | Regular review of permission changes                         | Open                  |
| [Q-47](#q-47) | Attendance with two teachers                                 | Open                  |
| [Q-48](#q-48) | Teaching load with shared courses                            | Open                  |
| [Q-49](#q-49) | Who may be a mentor                                          | Open                  |
| [Q-50](#q-50) | Help and About in the portal                                 | Applied               |
| [Q-51](#q-51) | Edit button in lists                                         | Applied               |
| [Q-52](#q-52) | Who approves a website page                                  | Open                  |
| [Q-53](#q-53) | Who assigns website pages to an editor                       | Open                  |
| [Q-54](#q-54) | What a website page may contain                              | Open                  |
| [Q-55](#q-55) | Correcting an order with a line not used yet                 | Open                  |
| [Q-56](#q-56) | Taking back a status when the old section is full            | Open                  |
| [Q-57](#q-57) | Same approval reference for a correction                     | Open                  |
| [Q-58](#q-58) | Unfair-means case that is not proven                         | Open                  |
| [Q-59](#q-59) | Third examiner for a paper with two parts                    | Open                  |
| [Q-60](#q-60) | Retake of a project, thesis, internship or viva voce course  | Open                  |
| [Q-61](#q-61) | Mark of a viva voce course                                   | Open                  |
| [Q-62](#q-62) | Marks per question for course outcomes                       | Open                  |
| [Q-63](#q-63) | Who approves a medical case                                  | Open                  |
| [Q-64](#q-64) | Which readmissions count toward the limit of two             | Open                  |
| [Q-65](#q-65) | Who records the conferment of degrees                        | Open                  |
| [Q-66](#q-66) | What a retake changes in the published GPA                   | Open                  |
| [Q-67](#q-67) | Retake after the mark scheme changed                         | Open                  |
| [Q-68](#q-68) | One new course for two failed old courses                    | Open                  |
| [Q-69](#q-69) | Merit positions when some students graduate later            | Open                  |
| [Q-70](#q-70) | Readmission that runs past the 7-year limit                  | Open                  |
| [Q-71](#q-71) | Which parts a mark scheme may have                           | Open                  |
| [Q-72](#q-72) | Phone of a student changed by the System Administrator       | Open                  |
| [Q-73](#q-73) | Student counts on the Coordinator's dashboard                | Open                  |
| [Q-74](#q-74) | When a registration is late, and what days 11 to 15 are for  | Open                  |
| [Q-75](#q-75) | Attendance before the registration is confirmed              | Open                  |
| [Q-76](#q-76) | The 3 days for changing attendance                           | Open                  |
| [Q-77](#q-77) | How the average attendance is made                           | Open                  |
| [Q-78](#q-78) | Examination fee that differs by course type                  | Open                  |
| [Q-79](#q-79) | Due dates outside the calendar, and unpaid requests          | Open                  |
| [Q-80](#q-80) | More money received than owed                                | Open                  |
| [Q-81](#q-81) | Who is selected after the admission test                     | Open                  |
| [Q-82](#q-82) | A wrong admission test mark after the publication            | Open                  |
| [Q-83](#q-83) | Quota seats that nobody fills                                | Open                  |
| [Q-84](#q-84) | Subject conditions for A Level applicants                    | Open                  |
| [Q-85](#q-85) | Using an approval that one recorded oneself                  | Open                  |
| [Q-86](#q-86)  | The semester fee of an unregistered student                  | Open                  |
| [Q-87](#q-87)  | Paid in time, but recorded after the last registration day   | Open                  |
| [Q-88](#q-88)  | The late fine when the registration opened late              | Open                  |
| [Q-89](#q-89)  | Correcting a wrong opening balance                           | Open                  |
| [Q-90](#q-90)  | Late fine for a course added to the exam entry form           | Open                  |
| [Q-91](#q-91) | Entering and correcting in-course marks                       | Open                  |
| [Q-92](#q-92) | Sittings, halls and changes of the examination routine        | Open                  |

- **Open**: not applied yet. It needs your answer, or something else is still missing.
- **Applied in the design**: part of a database design that waits for your approval.
- **Partly applied**: "What was done" in the question says what is left.

---

## Q-01

Payment gateway (2026-12-19; SR-19, ADR-0009)

**Question**

Which payment gateway (bank gateway, bKash, Nagad) will the university contract?

**Claude's proposed answer**

Build behind `IPaymentGateway` with a fake adapter until it is chosen

**Answer (product owner)**

Not Decided yet, but likely to be bKash.

[Back to the status chart](#status-chart)

---

## Q-02

Email and SMS providers (2026-12-19; SR-16, NFR-INT-07)

**Question**

Which email and SMS providers will be used?

**Claude's proposed answer**

Build behind ports with a fake adapter that logs messages. Since FR-SEC-02 an email provider must be set up before the first deployment: without it the five roles with a second step, the System Administrator included, cannot sign in

**Answer (product owner)**

No paid provider for now. Use the terminal in development and for the demonstration. Connect a free or university email account before going live. No SMS.

[Back to the status chart](#status-chart)

---

## Q-03

Fee amounts (2026-12-19; BR-37)

**Question**

What are the fee amounts approved by the Syndicate?

**Explained:** students and applicants pay fixed fees (BR-37), and the system needs the amount of each in Taka, per department: application fee per unit, admission fee, semester fee, examination fee per semester, fee per retake, improvement or special-examination course, non-collegiate fine, readmission fee, late fine, re-scrutiny fee per course, and the fees for a transcript, certificate, duplicate certificate and ID card. The specification gives no amounts. Do you have the list, or may Claude use invented amounts for now?

**Claude's proposed answer**

Start with invented amounts that are clearly marked as placeholders. The Accountant replaces them on the fee screen before go-live, without new software. Needed first in Release 2 (FIN1)

**Answer (product owner)**

Use a provisional fee schedule based on University of Dhaka fee references and reasonable estimated amounts for development and testing.

The initial fee amounts in BDT shall be:

- Application fee: 1,200 per unit

- Admission fee: 6,000
- Semester fee: 2,000 per semester

- Examination fee: 3,000 per semester

- Retake fee: 1,000 per course

- Improvement fee: 1,000 per course

- Special examination fee: 1,500 per course

- Non-collegiate fine: 1,000
- Readmission fee: 3,000
- Late fine: 500 per late action

- Re-scrutiny fee: 800 per course

- Transcript fee: 700
- Certificate fee: 315
- Duplicate certificate fee: 415
- Student ID card fee: 200

These shall be seeded as provisional, configurable values, not hardcoded business constants. The system must support department, admission unit, applicable batch, charging unit, effective academic term and Syndicate approval references.

The Accountant shall replace or approve these provisional amounts through the fee configuration screen before production use, without requiring source-code changes or redeployment. Previously generated dues, receipts and payment records must remain historically accurate.

[Back to the status chart](#status-chart)

---

## Q-04

How timestamps are stored (2026-12-19; SR-21, ADR-0008)

**Question**

`docs/architecture.md` section 5 stores timestamps as `datetime2`; `docs/database/schema.md` and the entity rules say `datetimeoffset(0)`. Which one holds?

**Claude's proposed answer**

`datetimeoffset(0)`, as the base entity now uses; correct section 5 of architecture.md to match

**Answer (product owner)**

i will go with the datetimeoffset(0)

[Back to the status chart](#status-chart)

---

## Q-05

Who sees marks in the audit log (2026-12-19; FR-SEC-07, NFR-SEC-06, NFR-SEC-07, Section 3)

**Question**

The audit log holds old and new marks and the System Administrator may read the whole log, but Section 3 says the System Administrator "sees no marks unless assigned", and semester-final marks are hidden until both examiners submit. Which rule wins?

**Claude's proposed answer**

The entry stays visible to the System Administrator (who, when, which record), but the mark values are masked. The Registrar and Controller see them, semester-final marks only after both examiners have submitted

**Answer (product owner)**

Agreed to claude proposal

**What was done**

Applied as a rule; the masking is built with the marks (FR-EXM-12, FR-EXM-13; TODO in AuditLogService)

[Back to the status chart](#status-chart)

---

## Q-06

When security settings take effect (2026-12-19; FR-SEC-08, FR-SEC-01, Section 13)

**Question**

Parameter changes apply "from the next semester or batch". Does this also hold for the session timeout and the lockout?

**Explained:** suppose that in March the System Administrator shortens the time after which an idle user is signed out from 30 to 15 minutes, for example after a security incident. Read literally, the rule makes the change wait until 1 July, the next semester. That is right for academic rules, because nobody should change them in the middle of a semester, but it is slow for a security setting. Should these settings (session timeout, failed sign-ins before a lock, length of the lock) work at once?

**Claude's proposed answer**

Yes: these three settings apply at once; all other parameters wait for the next semester or batch. Until answered, they follow the rule as written

**Answer (product owner)**

Yes. Session timeout, maximum failed login attempts and account lockout duration shall take effect immediately after being saved by the authorized System Administrator, without requiring a new semester, batch or software restart.

Academic and financial parameters shall continue to follow their applicable effective semester or batch rules to prevent retrospective changes.

Security parameter changes must be validated and recorded in the audit log, including the previous value, new value, responsible administrator and timestamp.

[Back to the status chart](#status-chart)

---

## Q-07

Sign-in limit per address (2026-12-19; NFR-SEC-05, FR-SEC-01)

**Question**

Sign-in is limited to 10 requests per minute per address. Many students on the campus network may share one public address, so a computer lab could be refused on registration day. Should the limit stay per address?

**Claude's proposed answer**

Keep 10 per minute, but count per address and user name together, with a higher limit (for example 300 per minute) per address alone. Until answered, the rule is built as written

**Answer (product owner)**

agreed to claude proposal

[Back to the status chart](#status-chart)

---

## Q-08

Reverse proxy in front of the site (2026-12-19; NFR-SEC-01, NFR-SEC-05)

**Question**

Will a reverse proxy (for example nginx or a load balancer) stand in front of the site? Behind one, every visitor seems to come from the proxy's address, so all users would share the 10 sign-ins per minute, and pages with forms would fail.

**Claude's proposed answer**

Name the proxy addresses in the configuration and trust the forwarded address only from them. Nothing is needed when the site runs directly or in IIS. Must be settled before the first deployment

**Answer (product owner)**

agreed to claude proposal

[Back to the status chart](#status-chart)

---

## Q-09

Test project for the website (2026-12-19; NFR-SEC-05, NFR-SEC-01, FR-SEC-01)

**Question**

May Claude add a test project for the web host with the package `Microsoft.AspNetCore.Mvc.Testing` (ADR-0011)? The rate limit and the session are checked by hand until then.

**Claude's proposed answer**

Yes: accept ADR-0011 and add `UA.Web.UI.Tests` to the architecture check script, which only you may edit

**Answer (product owner)**

agreed to claude proposal

**What was done**

Applied (ADR-0011: `src/Tests/UA.Web.UI.Tests` tests the sign-in, the session, the rate limits and the access by role; the payment callback comes with its module)

[Back to the status chart](#status-chart)

---

## Q-10

Who may manage accounts and permissions (2026-12-20; FR-SEC-03, FR-SEC-04, FR-SEC-05)

**Question**

The permission matrix is configurable, but someone who may manage accounts, permissions or acting appointments could give themselves any role. May the System Administrator pass these three permissions on to another role?

**Claude's proposed answer**

No: they stay with the System Administrator, whom FR-SEC-04 and FR-SEC-05 name. Built this way until answered

**Answer (product owner)**

No. Account management, permission management, and acting appointment management shall remain protected, non-delegable permissions exclusive to the System Administrator.

The system shall maintain a centralized, configurable permission matrix with mandatory authorization constraints. Temporary administrative appointments shall grant only explicitly authorized permissions for a defined scope and duration, without inheriting unrestricted System Administrator privileges.Self-promotion, unauthorized role assignment, self-extension of temporary access, and modification of protected authorization rules shall be prohibited. Permanent privileged role assignments shall require independent authorization. Academic and financial operations shall remain subject to their respective business permissions and separation-of-duties rules.

All restrictions shall be enforced at the backend, temporary privileges shall expire automatically, and privileged operations shall be recorded in the audit log.

**What was done**

Applied (SEC1a: a privileged role only on a line of a written order, recorded by another person; which body may order it: SEC1c, Q-23)

[Back to the status chart](#status-chart)

---

## Q-11

Approval records of another department (2026-12-20; BR-41, FR-SEC-05, SR-04)

**Question**

An approval record of a departmental body belongs to one department. Must the system refuse it for an action in another department, for example an order recorded for BBA that is used to appoint the acting Chairman of CSE? The requirements do not say so

**Claude's proposed answer**

Yes: refuse it when the record has a department and the action is for another one. Until answered, only the reference number and the type are checked

**Answer (product owner)**

Yes. Department-specific approval records shall only authorize actions within their associated department. The backend shall validate the approval reference, approval type, issuing authority and departmental scope, rejecting any cross-department mismatch.University-level or multi-department approval records may authorize actions across departments only when their explicitly defined approval scope covers the requested action. Missing departmental information shall not automatically grant university-wide authorization.

**What was done**

Applied (SEC1a: each record states the whole university, the departments named or its own department)

[Back to the status chart](#status-chart)

---

## Q-12

Who may order an acting appointment (2026-12-20; FR-SEC-05, BR-41)

**Question**

Which bodies may order an acting appointment? FR-SEC-05 asks only for "a written order with a reference", but your answer to Q-11 asks the system to check the issuing authority. Today an order of any body is accepted, for example one of the Unfair Means Committee for an acting Registrar

**Claude's proposed answer**

The Syndicate or the Registrar for every office; a department body for none. Until answered, the number, the type and the department are checked, not the body

**Answer (product owner)**

The system shall validate the issuing authority of every acting appointment order against a configurable, office-specific authority mapping. The Syndicate, Registrar, or any other authorized role or governing body may issue acting appointment orders only for offices within its approved jurisdiction.

Unauthorized issuing authorities shall be rejected, and all changes to appointment authority mappings shall be recorded in an audit log. However, the existing requirements do not sufficiently define the governing authority responsible for approving these mappings, the administrative role responsible for configuring them, or the appointment authority for each individual office.

Therefore, additional requirements clarification is necessary to establish:

1. The authorized appointing body for each category of university office.
2. The governing authority responsible for approving appointment permissions.
3. The system role responsible for configuring, modifying, and revoking these permissions.
4. The approval mechanism and conflict-of-interest restrictions applicable to such modifications.

Raise separate clarification questions wherever these responsibilities are not already defined in the existing requirements. Do not assume or hardcode specific authorities without explicit confirmation.

**What was done**

Applied (SEC1c, page Administration → Who may order appointments): the body of an order is checked against the list when the order is recorded and again when it is used. The four points above became Q-19 to Q-22

[Back to the status chart](#status-chart)

---

## Q-13

Lowest and highest parameter values (2026-12-20; FR-SEC-08, FR-SEC-01, Section 13)

**Question**

What are the lowest and highest values of the parameters? Section 13 gives a limit only for the collegiate threshold (75%). You asked in Q-06 that the security settings are validated, but a session timeout of one year is accepted today, which in effect turns it off. Also, 0 is accepted for some values, such as the maximum duration

**Claude's proposed answer**

Session timeout 5 to 120 minutes; 3 to 10 failed sign-ins; lock of 5 to 1,440 minutes; at least 1 for the maximum duration and the class tests. Until answered, only impossible values are refused: 0 for the security settings and the section size, percentages above 100, grade points above 4, and a minimum above its maximum

**Answer (product owner)**

Proposed Parameter Definition Matrix

| Parameter                        | Minimum | Maximum          | Default           |
| -------------------------------- | ------- | ---------------- | ----------------- |
| Idle session timeout (minutes)   | 5       | 30               | 15                |
| Absolute session timeout (hours) | 1       | 8                | 8                 |
| Failed login attempts            | 3       | 10               | 5                 |
| Account lockout (minutes)        | 5       | 60               | 15                |
| Percentage                       | 0%      | 100%             | Context-dependent |
| Collegiate threshold             | 75%\*   | 100%             | 75%               |
| Grade points (4.00 scale)        | 0.00    | 4.00             | Not applicable    |
| Section size                     | 1       | To be determined | To be determined  |
| Maximum duration                 | 1       | Policy-dependent | To be determined  |
| Number of class tests            | 0       | Policy-dependent | Course-dependent  |

\*Assuming Section 13 establishes 75% as the minimum collegiate threshold rather than a fixed value. Revised Answer to the Agent Adopt the values specified in the Parameter Definition Matrix above as the proposed validation boundaries.

All configurable parameters must have a defined data type, unit, minimum, maximum, default value where applicable, and authorized configuration role.

Apply server-side range validation and cross-parameter validation, including ensuring that a configured minimum does not exceed its corresponding maximum.

Review all parameters defined in Section 13 and the related functional requirements. Raise separate clarification questions for any missing values, ambiguous parameter definitions, or undefined configuration authorities. Do not assign arbitrary academic or administrative limits.

**What was done**

Applied (the limits given here; what is still open is in Q-24 to Q-26)

[Back to the status chart](#status-chart)

---

## Q-14

Abandoned notice drafts (2026-12-20; FR-SEC-10, FR-WEB-07)

**Question**

Only its author can go on with the draft of a notice, so that nobody approves a text they helped to write. If the author leaves, their draft blocks every later version, and the notice can only be withdrawn. May another editor of the same department (or of the university) discard the draft?

**Claude's proposed answer**

Yes: discard it with a reason. It stays in the history as rejected. Until answered, the notice has to be withdrawn and written again

**Answer (product owner)**

An abandoned notice draft may be reassigned or discarded by an authorized role operating within the applicable departmental or university-wide jurisdiction. Both operations shall require a documented reason and shall preserve the original draft, authorship, contribution history and audit trail. A discarded draft shall receive a distinct Discarded status rather than Rejected. Discarding a draft shall not withdraw the notice or affect an already published version. For reassigned drafts, all users who have contributed to the version's content shall remain ineligible to approve that version, preserving separation of duties.

Review the existing requirements to identify which roles have authority to reassign or discard drafts at departmental and university levels. Raise separate clarification questions if these permissions or their authorization scope are not already defined.

**What was done**

Applied in the design of SEC1d, waiting for approval; the roles and the moment: Q-42, Q-43

[Back to the status chart](#status-chart)

---

## Q-15

System Administrator widening their own access (2026-12-20; FR-SEC-03, BR-43)

**Question**

In Q-10 you prohibit self-promotion. May a System Administrator allow the role System Administrator a new action in the permission matrix, for example approving notices? This widens their own access. But if it is refused, nobody could give back a permission that was removed by mistake, because only System Administrators change the matrix

**Claude's proposed answer**

Yes, but only with a second System Administrator who confirms the change. Until answered it is allowed and recorded in the audit log

**Answer (product owner)**

A System Administrator shall not unilaterally modify the permission matrix in a manner that increases their own effective privileges, whether directly or indirectly through role permissions. Such modifications shall require approval from a separately authorized authority that does not benefit from the proposed permission change. Confirmation by a second System Administrator alone shall not be sufficient where both administrators inherit the additional privileges. The system shall maintain versioned permission configurations and provide a controlled mechanism for restoring previously approved permissions that were accidentally removed. Critical authorization and recovery capabilities must be protected against accidental removal. All permission changes shall record the requester, approver, justification, previous configuration, new configuration and timestamp in the audit log. Review the existing requirements to identify the authority responsible for approving privileged permission changes, the authorized recovery mechanism and the applicable audit responsibilities. Raise separate clarification questions where these authorities or procedures are undefined. Do not assume or introduce new privileged roles without confirmation.

**What was done**

Partly applied: nobody can allow a new action to a role they hold, a reason is required, and the critical permissions cannot be removed. The approval, the versions and giving back a permission need new tables, designed as SEC1e; the undefined authorities: Q-44 to Q-46

[Back to the status chart](#status-chart)

---

## Q-16

Excel and PDF packages (2026-12-20; FR-SEC-12, FR-SEC-14, SR-17, SR-18, ADR-0013)

**Question**

May Claude add the packages ClosedXML (Excel) and QuestPDF (PDF)? ClosedXML is free for every use. QuestPDF is free only for small organisations, charities and academic institutions that are publicly funded or non-profit. Is the university such an institution?

**Claude's proposed answer**

Yes to both: accept ADR-0013. If the university does not qualify, choose a paid QuestPDF licence or ask Claude for another library

**Answer (product owner)**

Approve ClosedXML for local Excel generation.

For PDF generation, prioritize a locally executable library that permits development and commercial deployment without mandatory subscription fees, external API calls, account registration or premium access.QuestPDF may be considered if its applicable licensing conditions can be satisfied. Otherwise, propose a suitably licensed alternative before integrating it.

The system must remain fully operational in the local development environment without external service dependencies. No paid licenses or subscriptions shall be purchased without explicit approval.

Integrate document-generation libraries through replaceable interfaces, and update ADR-0013 accordingly.

**What was done**

Applied for Excel (ADR-0013 accepted, ClosedXML). QuestPDF does not meet the condition of free commercial deployment; the PDF library is proposed in ADR-0016 (Q-27)

[Back to the status chart](#status-chart)

---

## Q-17

Where the backups are kept (2026-12-20; FR-SEC-13, NFR-AVL-02, NFR-AVL-03, NFR-SEC-04)

**Question**

Where will the backups be kept, and who keeps their certificate? The system needs a backup folder on the database server, a folder at another place for the second copy, and a certificate, without which no backup can be restored. The folder of uploaded files is not in the database and needs a daily copy of its own. The SQL login of the site also needs the right to make backups and to create the copy for the restore test

**Claude's proposed answer**

The IT office names both folders and keeps the certificate and the key of the uploaded files in a safe place apart from the backups. It copies the uploaded files every day with the tools of the server. Until then no backup is made, and the page Backups says so in red

**Answer (product owner)**

Defer the implementation of automated database backups, secondary backup storage, encryption certificate management, uploaded-file backup automation and restoration testing until the production infrastructure and deployment planning phase.

The system is currently being developed locally using SQL Server in Docker. Do not introduce additional database instances, background backup services, external storage dependencies or infrastructure requirements at this stage.

Retain the existing backup and disaster recovery requirements for future implementation. Where necessary, mark the associated functionality as pending deployment configuration, without blocking the development of other modules.

Revisit these requirements once the final hosting environment, storage architecture, security policies and infrastructure responsibilities have been established.

**What was done**

Applied: deferred to the deployment phase. Nothing runs until the server settings exist, the page Backups says so, and the rest of the system is not blocked

[Back to the status chart](#status-chart)

---

## Q-18

Authenticator app for privileged roles (2026-12-21; FR-SEC-02, FR-SEC-01)

**Question**

The link for a new password and the code of the second step go to the same email address or mobile number. Someone who controls the mailbox of, for example, the Registrar can therefore pass both steps. Is this enough, or should these roles use an authenticator app on their phone?

**Claude's proposed answer**

Keep the code by email or SMS for now, as approved with SEC1 (open point 5). An authenticator app is safer, needs one more column and can be added later as SEC1b

**Answer (product owner)**

Do not consider password recovery and second-step authentication through the same communication channel sufficient protection for privileged accounts.

Adopt TOTP-based authentication for users possessing privileged or sensitive permissions. Authentication policies shall be configurable according to role and effective privileges.

Utilize locally executable authentication mechanisms and existing framework capabilities where possible. Do not introduce paid authentication services, live SMS gateways or external authentication providers during the current development phase.

Password recovery shall not automatically disable or bypass an enrolled second authentication factor. Authenticator enrollment, replacement and recovery shall follow separate, authorized and audited procedures.

If secure TOTP integration requires substantial changes to the existing authentication module, defer its completion to SEC1b, but require it before production deployment for privileged accounts.

Review existing requirements for authentication policy administration, recovery authorization and privileged role definitions. Raise further clarification questions wherever these responsibilities are undefined.

**What was done**

Applied: authenticator codes (TOTP) for the roles that require them are designed as SEC1b, needed before production; who replaces a lost authenticator: Q-28

[Back to the status chart](#status-chart)

---

## Q-19

Who orders the acting appointment for each office (2026-12-21; FR-SEC-05, BR-41)

**Question**

Follow-up to Q-12, point 1: which body or officer may order an acting appointment for each office (Registrar, Controller of Examinations, Accountant, Department Chairman)? The requirements do not say

**Claude's proposed answer**

The Syndicate for all four offices; the Registrar also for the Accountant and the Department Chairman, never for an acting Registrar. Until answered, the body is not checked

**Answer (product owner)**

agreed to the claude proposal

**What was done**

Applied (SEC1c): these are the first entries for acting appointments. No office can be put on the list for its own holder

[Back to the status chart](#status-chart)

---

## Q-20

Who approves the list of appointing bodies (2026-12-21; FR-SEC-05, FR-SEC-09, BR-41)

**Question**

Follow-up to Q-12, point 2: which governing authority approves the list of who may order which appointment, and every change to it?

**Claude's proposed answer**

The Syndicate, by a decision recorded as an approval record. Nothing is built until this is answered

**Answer (product owner)**

agreed to the claude proposal

**What was done**

Applied (SEC1c): a change needs an approval record of the Syndicate of the new type AUTH, for the whole university

[Back to the status chart](#status-chart)

---

## Q-21

Who enters changes to that list (2026-12-21; FR-SEC-03, FR-SEC-05, FR-SEC-07)

**Question**

Follow-up to Q-12, point 3: which system role enters, changes and revokes the entries of that list?

**Claude's proposed answer**

The System Administrator, only with the approval record of Q-20; every change is written to the audit log. Nothing is built until this is answered

**Answer (product owner)**

agreed to the claude proposal

**What was done**

Applied (SEC1c): only a System Administrator proposes changes, with that record and a reason; everything is in the audit log. The two entries for the System Administrator role itself cannot be changed on the page

[Back to the status chart](#status-chart)

---

## Q-22

How a change to that list is confirmed (2026-12-21; BR-43, FR-SEC-05, FR-SEC-07)

**Question**

Follow-up to Q-12, point 4: how is a change to the list approved in the system, and who must stay out of it because of a conflict of interest?

**Claude's proposed answer**

A second person confirms the change before it counts. Neither the person who enters it nor the one who confirms it may gain a role or an office by it, and they are not the same person. The list needs new tables, designed as a new key (SEC1b or later) after Q-19 to Q-22 are answered

**Answer (product owner)**

agreed to the claude proposal

**What was done**

Applied (SEC1c): a change counts only after a second System Administrator confirms it. That person did not enter it, did not record the decision, and neither of the two has the office or role concerned

[Back to the status chart](#status-chart)

---

## Q-23

Same list for permanent privileged roles (2026-12-21; FR-SEC-04, BR-41)

**Question**

SEC1a, point 4, was approved with a fixed answer: the Syndicate may order all five privileged roles, the Registrar also the Accountant, the Department Chairman and the System Administrator. In Q-12 you ask that no authority is hard-coded. Does the list of Q-19 also cover permanent privileged roles?

**Claude's proposed answer**

Yes: one list for permanent roles and acting appointments, with the approved answer of SEC1a as its first entries. Until answered, the approved answer of SEC1a applies to permanent roles

**Answer (product owner)**

Yes. Use one configurable authority list for both permanent privileged roles and acting appointments. Each entry shall state the appointing authority, the role or office, and the appointment type (permanent or acting), so that permission for one type does not automatically allow the other.

The initial permanent-role entries shall follow the approved SEC1a rule, and the initial acting-appointment entries shall follow Q-19. Every later change shall follow Q-20 to Q-22: Syndicate approval recorded in the system, entry by the System Administrator, confirmation by a second person, conflict-of-interest restrictions and audit logging.

Changes to the list shall apply only to new appointments and shall not alter appointments already recorded.

**What was done**

Applied (SEC1c): one list with acting and permanent entries, kept apart. The list fixed in the code is gone. Earlier appointments are not checked again

[Back to the status chart](#status-chart)

---

## Q-24

Session timeout: 15 or 30 minutes (2026-12-21; FR-SEC-01, Section 13)

**Question**

Follow-up to Q-13: your matrix gives a default of 15 minutes for the session timeout without activity. FR-SEC-01 and Section 13 say 30 minutes. Which one is right?

**Claude's proposed answer**

Keep 30 minutes, the value of the specification. It is now also the highest value allowed, and the System Administrator can choose 15 on the page Parameters. If you want 15 as the default, please change FR-SEC-01 and Section 13 too. Until answered it stays 30

**Answer (product owner)**

agreed to the claude proposal

**What was done**

Applied: 30 minutes is the default and the highest value

[Back to the status chart](#status-chart)

---

## Q-25

Session limit of 8 hours (2026-12-21; FR-SEC-01, Section 13)

**Question**

Follow-up to Q-13: your matrix has an absolute session timeout of 1 to 8 hours (default 8), after which a user signs in again even when active. The requirements do not have this rule. Shall it be added, and for every user?

**Claude's proposed answer**

Yes, for every user, as a new parameter that the System Administrator changes. Please add it to FR-SEC-01 and Section 13. Until answered it is not built, and an active user stays signed in

**Answer (product owner)**

agreed to the claude proposal

**What was done**

Applied: parameter `SEC.SessionLimitHours` (default 8, 1 to 8). Waiting for the product owner to add it to FR-SEC-01 and Section 13

[Back to the status chart](#status-chart)

---

## Q-26

Upper limits of the academic parameters (2026-12-21; FR-SEC-08, Section 13)

**Question**

Follow-up to Q-13: the highest section size, program duration and number of class tests are "to be determined" or depend on a policy. The other numbers of days, weeks, months, credits, seats, attempts and persons in Section 13 have no limits either. Which limits apply, and who sets them?

**Claude's proposed answer**

No upper limit in the system. The role that changes the value, and the Academic Council where Section 13 names it, are responsible for it. Until answered, these values have no upper limit, and 0 is refused only for the section size and the program duration

**Answer (product owner)**

Do not introduce arbitrary academic or administrative maximums. Where the requirements define no upper limit, the system shall not enforce a business maximum, apart from the technical limits of the data type.

The role named in Section 13 is responsible for changing the value. Where Section 13 also names the Academic Council, the change shall require its approval reference.

The system shall refuse negative values, and zero for section size, program duration and seats per intake. It shall check related values against each other, for example that the number of class tests counted does not exceed the number held, and that minimum credits per semester do not exceed the maximum.

An unusually large change shall show a warning and require confirmation before saving. Every change shall be versioned, audited and applied according to FR-SEC-08 and Q-06. An explicit maximum may be added later through an approved requirement change.

**What was done**

Applied (seats per intake at least 1; the pairs, the CGPA for distinction and the registration days are checked against each other; a large change is confirmed first, see Q-37)

[Back to the status chart](#status-chart)

---

## Q-27

PDF library (SkiaSharp) (2026-12-22; SR-17, FR-SEC-12, ADR-0016)

**Question**

Follow-up to Q-16: may Claude add SkiaSharp and SkiaSharp.HarfBuzz (both MIT) for PDF documents? They run locally, need no account and cost nothing, whoever runs the system. Unlike PDFsharp they join Bangla letters correctly. Claude must write the page layout (line breaks, long tables, page numbers) itself, which QuestPDF would have given

**Claude's proposed answer**

Yes: accept ADR-0016. Until answered, PDF export and every PDF document (admit cards, receipts, transcripts) wait; Excel export is built

**Answer (product owner)**

Agreed.

[Back to the status chart](#status-chart)

---

## Q-28

Who resets a lost authenticator (2026-12-22; FR-SEC-02, FR-SEC-03, BR-43)

**Question**

Follow-up to Q-18: who may reset the authenticator of a person who lost their phone, and how is the person identified? The requirements name nobody. A reset lets someone register a new phone, so whoever does it can take over the account

**Claude's proposed answer**

The System Administrator, after seeing the person and their university ID card, with a reason that goes to the audit log; never for their own account. The authenticator of a System Administrator is reset by another System Administrator. Until answered, SEC1b is designed this way

**Answer (product owner)**

Recovery codes are issued at enrolment, each usable once. A user who has lost both the authenticator and the codes may ask for a reset. A System Administrator verifies them in person with their university ID card and records a reason. The Registrar confirms the reset. For the Registrar's account or a System Administrator's account, another System Administrator confirms it. Nobody may reset or confirm their own.

The reset removes the old authenticator, ends active sessions and notifies the user, who then enrols a new one. It is recorded in the audit log. At least two System Administrator accounts shall exist. This is built with SEC1b, before production.

[Back to the status chart](#status-chart)

---

## Q-29

Who else needs the authenticator (2026-12-22; FR-SEC-02, FR-SEC-03, Q-18)

**Question**

Follow-up to Q-18: you ask for the authenticator by role and by effective privileges. FR-SEC-02 names five roles. The Department Chairman is a privileged role since SEC1a but has no second step, and the Chairman and the Admission Committee may change parameters and approve notices. Who else needs the authenticator?

**Claude's proposed answer**

Keep the five roles of FR-SEC-02, plus everyone who holds one of the four permissions that manage accounts and access (today only the System Administrator). Each later key marks its own sensitive permissions, for example marks, results and payments, so the Chairman needs it where they hold one. Until answered, SEC1b is designed this way

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-30

Failed messages and important audit entries on the dashboard (2026-12-22; UI-34, FR-SEC-07, FR-SEC-15)

**Question**

The System Administrator's dashboard shows "failed messages" and "the latest important audit entries", but neither is defined. Which messages count, and which audit entries are important?

**Claude's proposed answer**

Failed messages: emails and SMS that could not be delivered in the last 7 days. Important entries: the 5 latest changes and exports in the administration (accounts, roles, permissions, acting appointments, parameters, notices, templates), not what was only read. Built this way until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-31

Sections when the seats do not divide evenly (2026-12-23; FR-ACA-01, FR-ACA-06, BR-03)

**Question**

BR-03 gives 120 seats in 3 sections of 40, and both values can be changed. How many sections are there when the seats are not a multiple of the section size, for example 130 seats in sections of 40?

**Claude's proposed answer**

One more section that takes the rest: 4 sections, rolls 1–40, 41–80, 81–120 and 121–130. Built this way until answered; FR-ACA-06 creates the sections the same way

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-32

Withdrawing an approved curriculum (2026-12-23; FR-ACA-02, BR-05, BR-41)

**Question**

The Academic Council approves a curriculum version. Before any batch follows it, the Registrar can withdraw it with a reason. Is that withdrawal also a paper decision of the Academic Council that needs its reference number?

**Claude's proposed answer**

Yes: withdrawing an approved version needs a decision of the Academic Council (type "Curriculum version"), stored with the version like its approval. This needs one more column, so a new schema key. Until answered, the Registrar withdraws it with a reason only, and the audit log keeps who did it. A draft is withdrawn with a reason only

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-33

Removed draft lines and who wrote a curriculum (2026-12-23; FR-ACA-02, BR-43, FR-SEC-07)

**Question**

Nobody approves a curriculum they wrote (BR-43). The system finds the writers in the version, its lines and the audit log. The approved ACA1 design does not log the removal of a draft line or a prerequisite link, so someone whose only part was such a removal is not found. This matters only for a person who may both write curricula and record their approval, which no role may do by default.

**The same holds for objectives and outcomes removed from a draft (FR-ACA-03) and for the equivalence tables (FR-ACA-04)**: a Coordinator who only set a course back to "Not decided" and later becomes acting Chairman could approve that table

**Claude's proposed answer**

Leave it as designed: the default roles keep writing (Chairman, Coordinator) and approving (Registrar) apart. If you want it closed, removals of draft lines must also be logged, which changes the approved design (a new schema key)

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-34

From which day registration is counted (2026-12-23; FR-ACA-05, BR-09)

**Question**

BR-09 opens registration for "the first 5 working days of the semester". From which day are they counted: from 1 January or 1 July, as the approved design defines the semester (BR-02), or from the day teaching starts? When teaching starts late in January, the registration may otherwise close before the first class

**Claude's proposed answer**

From 1 January and 1 July. The system works the three registration dates out from the holidays and the parameters of BR-09, so the Registrar does not type them; to change their length, the Registrar changes the parameters. Built this way until answered

**Answer (product owner)**

No. Registration working days shall be counted from the teaching start date set by the Registrar in the academic calendar, beginning with that day if it is a working day. Weekends and declared holidays shall not be counted.

The system shall calculate the registration, late registration and last registration dates from the BR-09 parameters and show them to the Registrar for review before the calendar is published. Any manual adjustment shall require a reason, stay within the BR-09 limits and be recorded in the audit log.

**What was done**

Applied (counted from the start of teaching and shown before publishing); the manual adjustment waits for Q-36

[Back to the status chart](#status-chart)

---

## Q-35

Make-up days: working or calendar days (2026-12-23; FR-ACA-05, BR-34, Section 13)

**Question**

BR-34 has 2 to 3 make-up days after the examination period. Are these working days or calendar days? The parameter only says "days"

**Claude's proposed answer**

Working days, so that a weekend between two make-up days does not count. Built this way until answered

**Answer (product owner)**

Yes. Make-up days shall be counted as university working days after the examination period. Weekends and holidays defined in the academic calendar shall not be counted.

The number of make-up days shall be configurable from 2 to 3 by the Controller of Examinations, in line with Section 13. If a holiday is declared on a scheduled make-up day, the affected examination shall move to the next working day, and the affected students shall be notified of the revised schedule.

**What was done**

Applied (working days, 2 to 3; a holiday on a make-up day moves the make-up days); moving the papers and telling the students comes with FR-EXM-07

[Back to the status chart](#status-chart)

---

## Q-36

Limits of changing registration dates by hand (2026-12-26; FR-ACA-05, BR-09)

**Question**

Follow-up to Q-34: a manual adjustment of the registration dates must "stay within the BR-09 limits". Which limits are meant?

**Explained:** with 5 + 5 working days and 15 as the last day, may the Registrar keep the registration open for 8 working days as long as everything ends by day 15 (reading A)? Or are 5 and 5 also limits, so that a window can only become shorter or start later (reading B)?

**Claude's proposed answer**

Reading A: the registration starts no earlier than teaching, the late registration follows it, and nothing lies after the last registration day that BR-09 gives. The adjustment needs a reason, which goes to the audit log. When the start of teaching or a holiday later changes the calculated dates, the adjustment lapses and the calendar says so. Until answered, the dates cannot be adjusted by hand; the Registrar can change the parameters for a later semester

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-37

What counts as an unusually large change (2026-12-26; FR-SEC-08)

**Question**

Follow-up to Q-26: when is the change of a parameter "unusually large", so that the system warns and asks for a confirmation?

**Claude's proposed answer**

More than double the present value, or less than half of it. Built this way until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-38

Make-up day moving into the next semester (2026-12-26; FR-ACA-05, BR-02, BR-34)

**Question**

Follow-up to Q-35: may a make-up day move into the next semester?

**Explained:** the make-up days are 30 and 31 December, and 31 December is declared a holiday. The next working day is in January, but every date except the result due date must lie in its own semester

**Claude's proposed answer**

No: the calendar refuses the holiday until the Registrar gives the make-up days earlier dates, so plan them with some days to spare. Built this way until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-39

Adjusting and cancelling course offerings (2026-12-26; FR-ACA-07, FR-ACA-08)

**Question**

What may a department adjust in the generated offerings, and until when? The requirement says only "adjust them manually", and nothing says what happens to students who are registered in an offering that is cancelled

**Claude's proposed answer**

The department may cancel an offering with a reason, set it active again, and offer a section another course of its own curriculum. All of this is possible until the last day of the semester; after that the offerings are history. Once registration exists (FR-ACA-08), an offering with registered students can be cancelled only until the last registration day, and those students lose the course from their registration and are told. The first part is built this way until answered; the part about registered students comes with FR-ACA-08

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-40

Guest teacher who has another role (2026-12-27; FR-FAC-02, SR-04)

**Question**

A part-time or guest teacher "sees only their assigned offerings" and "cannot export". Does this also hold when the same person has another role?

**Explained:** a guest teacher of CSE is also an officer in the Accounts Office with the role Accountant. May they still see and export the lists of the Accountant?

**Claude's proposed answer**

The limits are about what the person gets as a teacher. Another role, which the System Administrator gives on purpose, keeps its own rights. Built this way until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-41

Batch of the current year at go-live (2026-12-27; FR-SEC-14, FR-ACA-06, A-07)

**Question**

Who makes the batch of the current year when the system goes live in January? A job makes it from the parameters for seats and section size (ACA1, open point 5), and the import then leaves that batch out.

**Explained:** the go-live is on 5 January 2027 and CSE really admitted 100 students in 2 sections of 50. If the job runs with the usual 120 seats and sections of 40, the batch of 2027 is wrong, and nobody can change it

**Claude's proposed answer**

Before the go-live the Registrar and the Admission Committee set the seats and section size of that year in the parameters, so the job makes the right batch; or the batch is imported before the site is opened. The job waits while an imported curriculum that the batch would follow is still a draft. Built this way until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-42

Who may reassign or discard a notice draft (2026-12-27; FR-SEC-10, FR-SEC-03, SR-04)

**Question**

Follow-up to Q-14: which roles may reassign or discard the draft of somebody else, and for which notices? The requirements say who edits and who approves notices, but not this

**Claude's proposed answer**

Those who may approve notices: the Registrar and the Controller for every notice, the Department Chairman for the notices of the own department. It is a permission of its own in the matrix, so it can be changed later. Designed this way in SEC1d until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-43

When a notice draft counts as abandoned (2026-12-27; FR-SEC-10)

**Question**

Follow-up to Q-14: when does a draft count as abandoned?

**Explained:** a teacher has not touched their draft for two days because they are ill. May the Chairman already give it to somebody else?

**Claude's proposed answer**

Yes: the authorised person decides and writes down the reason; there is no waiting time. The author still sees the original in the history of the notice. Designed this way in SEC1d until answered

**Answer (product owner)**

Agreed

[Back to the status chart](#status-chart)

---

## Q-44

Who approves wider permissions (2026-12-27; FR-SEC-03, BR-43)

**Question**

Follow-up to Q-15: who approves a change of the permission matrix that widens access? The requirements name no authority for it

**Claude's proposed answer**

The Registrar, who also orders the permanent appointment of a System Administrator (Q-23); the Controller when the Registrar asked for the change or would gain by it. Nobody who holds the role that gains may approve, and the permission to approve can never be given to a System Administrator. No new role is made. Designed this way in SEC1e until answered

**Answer (product owner)**

Agreed, with additions. The Registrar shall approve changes that widen access. The Controller of Examinations shall approve when the Registrar requested the change or would benefit from it. No person who requested the change, holds the gaining role or would otherwise benefit may approve it, including an acting office holder. If both are conflicted or unavailable, the change shall require a Syndicate approval record. The approval permission shall never be given to the System Administrator role or to anyone holding it. No new role shall be created.

[Back to the status chart](#status-chart)

---

## Q-45

Which permission changes need approval (2026-12-27; FR-SEC-03, BR-43)

**Question**

Follow-up to Q-15: which changes need that approval?

**Explained:** a System Administrator allows the role Website Editor to approve notices. They do not hold that role, but they could make a second account with it for themselves. And what if a permission was taken away by mistake a minute ago?

**Claude's proposed answer**

Every change that allows any role a new action needs it, also giving back what was removed by mistake; the history of the role offers this as one step. Taking an action away works at once. Until SEC1e is built, only the direct way is closed: nobody can allow an action to a role they hold, and nobody can give back what was taken from the role System Administrator, except the critical permissions, which cannot be taken away

**Answer (product owner)**

Agreed

[Back to the status chart](#status-chart)

---

## Q-46

Regular review of permission changes (2026-12-27; FR-SEC-07, NFR-SEC-06)

**Question**

Follow-up to Q-15: must somebody review the permission changes regularly? NFR-SEC-06 names who may read the audit log, but no duty to do so

**Claude's proposed answer**

No periodic review is built. The Registrar and the Controller can open the history of every role at any time, next to the audit log. Designed this way in SEC1e until answered

**Answer (product owner)**

Agreed

[Back to the status chart](#status-chart)

---

## Q-47

Attendance with two teachers (2026-12-27; FR-FAC-05, FR-ACA-12, BR-10)

**Question**

Who records the attendance of an offering with two teachers? FR-FAC-05 gives each mark component to one of them, but the attendance mark is computed from the classes.

**Explained:** Teacher A holds the class on Sunday and Teacher B the one on Tuesday

**Claude's proposed answer**

Each teacher records the classes that they hold, as the routine says. Designed this way in FAC2 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-48

Teaching load with shared courses (2026-12-27; FR-FAC-11)

**Question**

How is the teaching load (credit hours) counted when two teachers share an offering, when a teacher is replaced in the middle of the semester, and for a project or thesis over two semesters?

**Claude's proposed answer**

The credits are divided equally among the teachers who are current at the end of the semester; someone who was replaced is listed with the dates and without credits; half the credits of a two-semester project count in each semester. The report only computes this, so the answer changes no table

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-49

Who may be a mentor (2026-12-27; FR-FAC-10, FR-FAC-02)

**Question**

Who may be the mentor of a section? The requirement only says that the department assigns one

**Claude's proposed answer**

A full-time teacher of the own department, because part-time and guest teachers see no student data beyond their class lists (FR-FAC-02). A teacher may follow more than one section. Designed this way in FAC2 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-50

Help and About in the portal (2026-12-27; UI-11, UI-18)

**Question**

Where do Help and About belong in the portal? UI-11 puts two small links at the bottom of the side menu

**Claude's proposed answer**

- **Answer (product owner)**

About belongs to the website and is removed from the side menu. Help becomes a normal item in the main list of the side menu.

**What was done**

Applied: Help is the last item, after the modules; About stays in the top menu and footer of the website. Waiting for the product owner to change UI-11 and UI-18

[Back to the status chart](#status-chart)

---

## Q-51

Edit button in lists (2026-12-27; UI-38, UI-39)

**Question**

How does a user find out how to edit a row of a list? UI-38 makes the name the link to the details, and the Edit button was only there

**Claude's proposed answer**

- **Answer (product owner)**

Every list whose rows can be edited gets a column of its own with an Edit button, in all modules, also in the future ones.

**What was done**

Applied: a last column "Actions" with small buttons, shown only where the user may do it; the name stays the link to the details. The rule for later pages is in `.claude/rules/web-ui.md`. Waiting for the product owner to change UI-38 and UI-39

[Back to the status chart](#status-chart)

---

## Q-52

Who approves a website page (2026-12-27; FR-WEB-07, FR-WEB-02, BR-43)

**Question**

Who approves a page of the website? FR-WEB-07 only asks for "an approver other than its author".

**Explained:** the Coordinator of CSE changes the page of the department. Does the Chairman approve it, or the Registrar? And who approves the page About?

**Claude's proposed answer**

The Registrar for every page, and the Department Chairman for the page of the own department. When the Chairman wrote the text, the Registrar approves it. The same people may reassign or discard a draft of somebody else, and an author may always discard their own draft. Designed this way in WEB1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-53

Who assigns website pages to an editor (2026-12-27; FR-WEB-07, FR-SEC-03)

**Question**

The Website Editor edits "assigned pages". Who assigns them, and may an editor also create a page?

**Claude's proposed answer**

The System Administrator assigns the pages together with the role. A Website Editor may create pages under About and Admission and is assigned to them at once; they become public only after the approval. Designed this way in WEB1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-54

What a website page may contain (2026-12-27; FR-WEB-01, FR-WEB-07)

**Question**

What may the text of a page contain? The requirements do not mention formatting, pictures or files to download

**Claude's proposed answer**

Headings, lists, bold text and links. No pictures and no attached files for now; they can be added later. HTML is not accepted, so nobody can bring a script to the website. Designed this way in WEB1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-55

Correcting an order with a line not used yet (2026-12-27; BR-41, FR-SEC-09)

**Question**

An order names two persons. One has the role already, the other not yet. Then the body that gave the order leaves the list of who may order appointments. Somebody now corrects a wrong date in the record of this order. May both lines stay as they are on the paper? SEC1c says that used lines are not checked again and that new and changed lines are; it does not speak of a line that is unchanged but not used yet

**Claude's proposed answer**

Yes, an unchanged line may stay, so that the record agrees with the paper. The second person still gets no role from this order, because the list is checked again when a role is given. Until answered, the correction is refused while such a line is in it

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-56

Taking back a status when the old section is full (2026-12-29; FR-STU-06, BR-03, STU1)

**Question**

A student was expelled by mistake and the seat in the section was given to somebody else. When the Registrar takes the expulsion back, the student needs another section of the batch. May the Registrar choose it in the same step? FR-STU-06 lets only the Department Coordinator change a section; STU1 says that it happens "in the same step"

**Claude's proposed answer**

Yes, but only when the old section is full, and only with the Chairman's approval of the section change (type SECT). In every other case the Coordinator moves the student. Built this way until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-57

Same approval reference for a correction (2026-12-29; BR-41, BR-42, FR-STU-03)

**Question**

A clerk types a wrong date for a suspension. The paper decision was right. May the correcting entry use the reference number of the same decision, or does it need a new paper? STU1 says that a correction needs its "own" approval reference

**Claude's proposed answer**

The same reference may be used, because the paper has not changed and the entry now agrees with it. A new decision, for example a longer suspension, has its own number. The system cannot tell the two apart, so it accepts any valid reference of the type STAT and always asks for the reason. Built this way until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-58

Unfair-means case that is not proven (2026-12-29; BR-35, FR-EXM-24)

**Question**

The Unfair Means Committee may find that a reported student did nothing wrong. BR-35 lists four effects, and all of them are a penalty. What does the system record then?

**Claude's proposed answer**

A fifth effect, "Not proven", also with the reference of the decision. It releases the withheld result as it was marked. Designed this way in EXM1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-59

Third examiner for a paper with two parts (2026-12-29; BR-31, FR-EXM-13)

**Question**

Part A and Part B of a paper have their own examiners. Is the 20% difference that calls a third examiner measured on each part or on the whole script?

**Claude's proposed answer**

On each part, against the maximum of that part: 20% of 30 marks is 6 marks. Designed this way in EXM1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-60

Retake of a project, thesis, internship or viva voce course (2026-12-29; BR-19, FR-EXM-14)

**Question**

BR-19 says what is examined again in a theory and in a sessional course. What happens after an F in a project, thesis, internship or viva voce course?

**Claude's proposed answer**

The student is marked again in every component, and no mark carries forward. The attempts count as for other courses. Designed this way in EXM1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-61

Mark of a viva voce course (2026-12-29; BR-15, FR-EXM-14)

**Question**

A viva voce course is marked by the Examination Committee. Does the committee give one mark together, or does each member give a mark?

**Claude's proposed answer**

Each member who takes part enters a whole mark, and the average counts, as for the board of a defense. Designed this way in EXM1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-62

Marks per question for course outcomes (2026-12-29; FR-EXM-28, FR-EXM-13)

**Question**

FR-EXM-28 links questions of the final paper to course outcomes, but examiners enter only one mark per script. Where do the marks per question come from?

**Claude's proposed answer**

The course teacher, as the first examiner, may also enter the marks of the linked questions. They serve only the outcomes and never change a grade. Designed this way in EXM1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-63

Who approves a medical case (2026-12-29; BR-24, FR-STU-09)

**Question**

A student who missed all semester-final examinations for illness may take readmission with an "approved medical case". Who approves it?

**Claude's proposed answer**

The Department Coordinator enters the medical certificate and the Department Chairman decides, as for an excused absence (FR-ACA-13). Designed this way in STU2 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-64

Which readmissions count toward the limit of two (2026-12-29; BR-24)

**Question**

A student may be readmitted at most twice. Do a readmission for illness and one after a suspension count as well?

**Claude's proposed answer**

Yes, all of them, because BR-24 makes no exception. Designed this way in STU2 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-65

Who records the conferment of degrees (2026-12-29; BR-44, FR-STU-21)

**Question**

The Syndicate confers the degree, and the status becomes Alumni. BR-44 gives the Controller only the status Graduated. Who records the conferment?

**Claude's proposed answer**

The Registrar, because BR-44 gives every status except Graduated to the Registrar. Designed this way in STU2 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-66

What a retake changes in the published GPA (2026-12-29; BR-18, BR-19, FR-EXM-18)

**Question**

A student passes a course in a retake. BR-18 leaves the old F out of GPA and CGPA. Does the published GPA of the old semester change, or only the CGPA from now on?

**Claude's proposed answer**

The GPA of the old semester gets a new version with the new grade, and the version from before stays in the history. The CGPA changes from the semester of the retake on. Designed this way in EXM1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-67

Retake after the mark scheme changed (2026-12-29; BR-19, FR-EXM-11)

**Question**

In-course marks carry forward to a retake. What happens when the department changed the scheme in between, for example from 40 in-course marks and a paper of 60 to 50 and 50?

**Claude's proposed answer**

The mark of the new paper is scaled to the maximum that it had in the first attempt, so that the total is again out of 100. Designed this way in EXM1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-68

One new course for two failed old courses (2026-12-29; FR-ACA-04, BR-19, BR-24)

**Question**

After a readmission, one course of the new curriculum may be the equivalent of two old courses that the student failed. Does the student sit the paper once or twice?

**Claude's proposed answer**

Once, with one fee, and the mark counts for both old courses. Designed this way in EXM1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-69

Merit positions when some students graduate later (2026-12-29; BR-26, FR-EXM-27)

**Question**

BR-26 ranks the graduates of a batch who graduate with that batch. Some students of the batch finish their clearance or a special examination later. Are they ranked too, although the first list is already published?

**Claude's proposed answer**

Yes, if they had no readmission. The merit list carries its date, and a later graduate may move others down. Designed this way in STU2 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-70

Readmission that runs past the 7-year limit (2026-12-29; BR-02, BR-24, BR-44)

**Question**

A student asks for readmission, but the repeated semesters would end after the 7 years. Is the readmission refused, or allowed until the limit is reached?

**Claude's proposed answer**

Allowed, with a warning to the Registrar. The studentship is cancelled only when the limit is reached (BR-44). Designed this way in STU2 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-71

Which parts a mark scheme may have (2026-12-30; BR-13 to BR-15, FR-EXM-11)

**Question**

A Chairman may change the mark schemes of the department. May they only change the marks of the parts that BR-13 to BR-15 name, or also use a part of another course type, for example a presentation in a theory course?

**Claude's proposed answer**

Only the parts that the rule of the course type names: theory has attendance, continuous assessment and the semester-final examination; sessional has attendance, lab performance, final lab test and viva voce; project, thesis and internship have a report and a presentation; a viva voce course has the viva. A department may leave a part out, except the semester-final examination of a theory course. Built this way in FR-EXM-11 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-72

Phone of a student changed by the System Administrator (2026-12-30; FR-STU-16, Q-10, STU1)

**Question**

Students change their own phone. The System Administrator can also change it in the account, for example when a student has no email address and so cannot do it. Does that need a paper approval, as for the email address?

**Claude's proposed answer**

No approval while there is no SMS (Q-02), because nothing is sent to the phone. Before SMS is switched on: the same approval as for the email address, and the codes that verify a new phone and a new email address are built then. Built this way in FR-STU-16 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-73

Student counts on the Coordinator's dashboard (2026-12-30; UI-30, FR-SEC-11, FR-SEC-03)

**Question**

UI-30 gives the Department Coordinator a dashboard with the students per batch. FR-SEC-11 and the permission "See the dashboards" name the Registrar, the Controller, the Chairmen and the Accountant, but not the Coordinator. May the Coordinator see the counts?

**Claude's proposed answer**

Yes, for the own department. The Coordinator may already open the list of these students, so the counts show nothing new, and they depend on the permission for that list. Built this way until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-74

When a registration is late, and what days 11 to 15 are for (2026-12-30; FR-ACA-08, BR-09, BR-39)

**Question**

BR-09 opens the registration for 5 working days, then 5 more with a late fine, and allows none after 15. What can a student still do on days 11 to 15? And does the late fine depend on the day of registering or on the day of paying?

**Claude's proposed answer**

The student submits the registration on days 1 to 5, or on days 6 to 10 with the late fine. After day 10 nobody can submit, but a submitted registration can still be paid and confirmed until day 15. The day of submitting decides the fine. Designed this way in ACA2 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-75

Attendance before the registration is confirmed (2026-12-30; FR-ACA-09, FR-ACA-12, BR-09)

**Question**

Teaching starts on the first day of the registration window. Whose attendance does the teacher record in the first 15 working days, while many students have not registered or paid yet?

**Claude's proposed answer**

Every student of the section whose registration is not cancelled. Whoever is not confirmed on the last registration day leaves the class list, and those records do not count. For a confirmed student the attendance counts from the first class. Designed this way in ACA2 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-76

The 3 days for changing attendance (2026-12-30; FR-ACA-12)

**Question**

"Entries can be changed for 3 days": from the day of the class or from the day the teacher recorded it? And may a teacher record a class for the first time after more than 3 days?

**Claude's proposed answer**

From the first save, until the end of the third calendar day after it. A class can be recorded for the first time on any day before the attendance lock. Designed this way in ACA2 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-77

How the average attendance is made (2026-12-30; FR-ACA-14, BR-11)

**Question**

BR-11 decides the standing on "the average attendance across the semester's theory and sessional courses". Does every course count the same, or does a course with more classes or credits count more?

**Claude's proposed answer**

Every course counts the same: the plain average of the course percentages. It is kept to 2 decimals, rounded half up, and the standing is read from that value, so 74.99 is non-collegiate, but 74.996 becomes 75.00 and is collegiate. A course in which no class counted is left out. Designed this way in ACA2 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-78

Examination fee that differs by course type (2026-12-30; FR-FIN-01, BR-37)

**Question**

BR-37 says the examination fee is per semester and "may differ by course type". How is it worked out when a semester has theory and sessional courses?

**Claude's proposed answer**

One amount per semester, as in your list (3,000). If the Syndicate later sets amounts by course type, each course on the exam entry form is charged by its type, and the sum is one due. Designed this way in FIN1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-79

Due dates outside the calendar, and unpaid requests (2026-12-30; FR-FIN-10, FR-STU-18, FR-EXM-23, BR-39)

**Question**

The calendar has a due date only for the semester fee and the examination fee. When are the other fees due? And should an unpaid request, for example for a transcript, become overdue and so block the student's registration?

**Claude's proposed answer**

Fines, special examination and re-scrutiny: 7 days. Readmission and document requests: 15 days. The Accountant can change the days. An unpaid request (transcript, certificate, ID card, re-scrutiny) is cancelled with its due when the date passes, so it never blocks. Designed this way in FIN1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-80

More money received than owed (2026-12-30; FR-FIN-08, FR-FIN-12, BR-40)

**Question**

What happens to money that no longer fits a due, for example when a student pays the same due twice online?

**Claude's proposed answer**

It is recorded and stays as a credit in the ledger. The Accountant uses it for an open due that it covers in full, or refunds it with an approval reference. The system never uses it by itself. Designed this way in FIN1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-81

Who is selected after the admission test (2026-12-30; FR-ADM-11, FR-ADM-12, BR-28)

**Question**

"Each selected applicant shall rank the departments", but nothing says who is selected from the merit list. Is there a pass mark, a number of positions, or both?

**Claude's proposed answer**

Both are possible: the committee may set a pass mark per unit, and names with the publication the last merit position that may rank departments. It can raise that position while seats are vacant. Designed this way in ADM1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-82

A wrong admission test mark after the publication (2026-12-30; FR-ADM-10, FR-ADM-11)

**Question**

May a test mark still be corrected after the merit list is published? It would move the positions of other applicants

**Claude's proposed answer**

No: from the publication on, marks and positions are fixed, so the committee checks them before. Designed this way in ADM1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-83

Quota seats that nobody fills (2026-12-30; FR-ADM-13, BR-28)

**Question**

Are quota seats part of the department's seats or extra? And what happens to a quota seat for which there is no applicant?

**Claude's proposed answer**

They are part of the seats of the department, and a quota seat that nobody fills becomes a merit seat in the last round. Designed this way in ADM1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-84

Subject conditions for A Level applicants (2026-12-30; FR-ADM-04, FR-ADM-05, BR-27)

**Question**

CSE and Civil Engineering ask for HSC Physics, Chemistry and Higher Mathematics, and English asks for HSC English. An A Level certificate has "Mathematics", and often no English. How do these conditions apply to an A Level applicant?

**Claude's proposed answer**

With the equivalence, the Admission Committee names the subject of the list that each A Level subject counts as, for example Mathematics as Higher Mathematics. A condition without a matching subject is not met. Designed this way in ADM1 until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

## Q-85

Using an approval that one recorded oneself (2026-12-30; FR-FIN-01, FR-FIN-12, FR-FIN-15, BR-41, BR-43)

**Question**

The Accountant may record approvals taken on paper, and also uses them for refunds, free-studentships and fees. May the same person record the approval and then use it? For the appointment of people the system refuses this already.

**Claude's proposed answer**

No for money: the person who recorded the approval of a refund, a free-studentship or a fee cannot use it; somebody else, for example the Registrar, records it. Until answered it is allowed, because the decision itself is taken on paper by a body, and the audit log shows who did both

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

## Q-86

The semester fee of an unregistered student (2026-12-30; FR-ACA-09, FR-FIN-04, FR-FIN-10, BR-09)

**Question**

The semester fee is charged when the registration opens. A student who never registers, or does not pay by the last registration day, takes no classes in that semester. Is the unpaid fee (and an unpaid late fine) still owed? The requirements cancel it only for a readmission or a withdrawal, so now it stays, becomes overdue and blocks the next registration.

**Claude's proposed answer**

It stays owed, as the text says, until the student is readmitted or withdraws: then it is cancelled with the registration. Built this way until answered

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

## Q-87

Paid in time, but recorded after the last registration day (2026-12-30; FR-ACA-08, FR-FIN-06, BR-09)

**Question**

A student pays at the bank booth on the last registration day, and the Accountant records the slip the day after. Does the date on the slip count, or the day on which it is recorded?

The same can happen online: a student pays shortly before midnight on the last day, the message of the gateway is lost, and the answer comes after midnight.

A second small point: a student who becomes Active again after the due date of the semester fee gets a new due. Which day is its due date?

**Claude's proposed answer**

The date on the slip (or the time of the payment at the gateway) should count, for some working days that you choose, for example 3. Until answered the day of recording counts, because BR-09 allows no registration after the last day. The new due of a returning student is due on the day of the return, because no other date is given; 7 days, as for other fees, would be kinder

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

## Q-88

The late fine when the registration opened late (2026-12-30; FR-ACA-08, FR-FIN-14, BR-09)

**Question**

When a section gets its registrations only on day 6 or later, for example because the fees of the semester were not set in time, its students can submit only in the late window. Do they pay the late fine, although the delay was not theirs? For a student who becomes Active after day 10 the approved design waives it.

**Claude's proposed answer**

No late fine for a registration that was opened after day 5: the student gets the rest of the late window without it. Until answered the late fine is charged, because BR-09 knows no exception

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

## Q-89

Correcting a wrong opening balance (2026-12-30; FR-SEC-14, FR-FIN-11, FR-FIN-12)

**Question**

FR-SEC-14 imports the outstanding dues as opening balances, one due for each student. When a sum was wrong in the paper books, who corrects it, and how? FR-FIN-11 and FR-FIN-12 correct payments, but no requirement names a person who cancels a due that was imported wrongly.

**Claude's proposed answer**

The Accountant cancels the opening balance in the ledger of the student with a reason, as long as nothing is paid for it; the entry stays in the ledger with its reversing line and is in the audit log. The right sum is then imported again. Until answered an imported due cannot be cancelled on a page

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

## Q-90

Late fine for a course added to the exam entry form (2026-12-30; FR-EXM-04, FR-FIN-14, BR-33, BR-39)

**Question**

A student submits the exam entry form in time, and adds a retake or improvement course in the late window. Is that a late action with the late fine?

A second point: a form can be submitted only when the department has named its examination committee. When the department does that too late, its students can submit only in the late window. Do they pay the late fine?

**Claude's proposed answer**

Yes for the first: the added course is entered late, so the form costs the late fine once, however many courses are added; taking a course off costs nothing. For the second, no late fine, because the delay is not theirs. Until answered both cost the late fine, because BR-39 knows no exception

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

## Q-91

Entering and correcting in-course marks (2026-12-30; FR-EXM-12, BR-13, BR-14, BR-16, FR-FAC-08)

**Question**

1. A teacher marked a student absent by mistake and gives marks later. Is this allowed without an approval? BR-16 asks for the Chairman's approval only for a make-up test, and the system cannot tell the two cases apart.
2. A student changes the section in the middle of the semester. Do the tests of the old section count, or does the new teacher enter marks for all tests?
3. Until when may the marks change? The requirements name no last day.
4. The Coordinator asks for a make-up test before the teacher has entered anything for that test, and the Chairman refuses. If the student was there after all, the teacher can enter only "absent". Shall a request be possible only once the absence is entered?

**Claude's proposed answer**

1. Yes, as a correction. The page says that a make-up test needs the approval first, and the audit log keeps the old and the new entry with the name of the teacher. Once a make-up test was asked for, only the approval opens the entry.
2. The new teacher enters the marks for the tests of the new section, also those that the student wrote in the old one. The marks of the old section stay stored there and do not count.
3. Until the committee submits the result to the Controller. This is built now
4. No: a student with a certificate should not have to wait for the teacher. In the rare wrong case the Coordinator asks again and the Chairman approves. This is built now.

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)

---

## Q-92

Sittings, halls and changes of the examination routine (2026-12-31; FR-EXM-06, BR-29, FR-ACA-10)

**Question**

1. How long is a semester-final paper, and at what times of the day are papers sat? The requirements name no times and no length.
2. In which rooms are the examinations? FR-ACA-10 has the type "examination hall", but asks for seat rows and columns only "for halls".
3. A holiday is declared on a day of the examination period after the routine is made. Q-35 answers this only for the make-up days.
4. May the examination office change a published routine, or only the Controller?

**Claude's proposed answer**

1. The examination office enters up to three sittings of a day when it plans the routine, and every paper of the plan gets one of them. A single paper can get another time.
2. In every room that is in use and has seat rows and columns, also a classroom. The seats of all of them together limit how many students sit at the same time.
3. The routine marks each paper that lies on such a day, and the Controller moves it. The system moves nothing by itself, because the whole order of a batch can change.
4. Only the Controller, because students and teachers are told of each change at once. The office prepares the draft.

This is built now.

**Answer (product owner)**

_Write your answer here._

[Back to the status chart](#status-chart)
