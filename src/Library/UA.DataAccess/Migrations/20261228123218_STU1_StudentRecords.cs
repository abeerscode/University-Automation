using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class STU1_StudentRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "stu");

            migrationBuilder.CreateTable(
                name: "Student",
                schema: "stu",
                columns: table => new
                {
                    StudentId = table.Column<string>(type: "char(8)", unicode: false, fixedLength: true, maxLength: 8, nullable: false),
                    UserAccountId = table.Column<int>(type: "int", nullable: false),
                    AdmissionBatchId = table.Column<int>(type: "int", nullable: false),
                    SectionId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AdmissionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EarlierReadmissions = table.Column<byte>(type: "tinyint", nullable: false),
                    NameEnglish = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameBangla = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FatherName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MotherName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: false),
                    Gender = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nationality = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Bangladeshi"),
                    BloodGroup = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    IdentityNumberType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    IdentityNumberCiphertext = table.Column<byte[]>(type: "varbinary(64)", maxLength: 64, nullable: true),
                    PresentAddress = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PermanentAddress = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    GuardianName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    GuardianRelation = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    GuardianMobile = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    EmergencyContactName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    EmergencyContactRelation = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    EmergencyContactMobile = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PhotoDocumentId = table.Column<int>(type: "int", nullable: true),
                    SignatureDocumentId = table.Column<int>(type: "int", nullable: true),
                    ImportBatchId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Student", x => x.StudentId);
                    table.CheckConstraint("CK_Student_BloodGroup", "[BloodGroup] IN (N'A+', N'A-', N'B+', N'B-', N'AB+', N'AB-', N'O+', N'O-')");
                    table.CheckConstraint("CK_Student_Complete", "[ImportBatchId] IS NOT NULL OR ([NameBangla] IS NOT NULL AND [IdentityNumberType] IS NOT NULL AND [PresentAddress] IS NOT NULL AND [PermanentAddress] IS NOT NULL AND [GuardianName] IS NOT NULL AND [GuardianRelation] IS NOT NULL AND [GuardianMobile] IS NOT NULL AND [PhotoDocumentId] IS NOT NULL AND [SignatureDocumentId] IS NOT NULL)");
                    table.CheckConstraint("CK_Student_EmergencyContact", "([EmergencyContactName] IS NULL AND [EmergencyContactRelation] IS NULL AND [EmergencyContactMobile] IS NULL) OR ([EmergencyContactName] IS NOT NULL AND [EmergencyContactRelation] IS NOT NULL AND [EmergencyContactMobile] IS NOT NULL)");
                    table.CheckConstraint("CK_Student_Gender", "[Gender] IN (N'Male', N'Female', N'Other')");
                    table.CheckConstraint("CK_Student_IdentityNumber", "([IdentityNumberType] IS NULL AND [IdentityNumberCiphertext] IS NULL) OR ([IdentityNumberType] IS NOT NULL AND [IdentityNumberCiphertext] IS NOT NULL)");
                    table.CheckConstraint("CK_Student_IdentityNumberType", "[IdentityNumberType] IN (N'NationalId', N'BirthRegistration')");
                    table.CheckConstraint("CK_Student_Status", "[Status] IN (N'Active', N'AwaitingReadmission', N'Suspended', N'Withdrawn', N'StudentshipCancelled', N'Expelled', N'Graduated', N'Alumni')");
                    table.CheckConstraint("CK_Student_StudentId", "[StudentId] LIKE '[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]' AND RIGHT([StudentId], 3) <> '000'");
                    table.ForeignKey(
                        name: "FK_Student_Batch_AdmissionBatchId",
                        column: x => x.AdmissionBatchId,
                        principalSchema: "aca",
                        principalTable: "Batch",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Student_ImportBatch",
                        column: x => x.ImportBatchId,
                        principalSchema: "sec",
                        principalTable: "ImportBatch",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Student_Section",
                        column: x => x.SectionId,
                        principalSchema: "aca",
                        principalTable: "Section",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Student_UploadedDocument_PhotoDocumentId",
                        column: x => x.PhotoDocumentId,
                        principalSchema: "sec",
                        principalTable: "UploadedDocument",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Student_UploadedDocument_SignatureDocumentId",
                        column: x => x.SignatureDocumentId,
                        principalSchema: "sec",
                        principalTable: "UploadedDocument",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Student_UserAccount",
                        column: x => x.UserAccountId,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Student_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Student_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StudentDocument",
                schema: "stu",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    UploadedDocumentId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentDocument", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentDocument_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_StudentDocument_UploadedDocument",
                        column: x => x.UploadedDocumentId,
                        principalSchema: "sec",
                        principalTable: "UploadedDocument",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentDocument_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentDocument_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StudentPlacement",
                schema: "stu",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    SectionId = table.Column<int>(type: "int", nullable: false),
                    Cause = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: true),
                    CorrectsId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentPlacement", x => x.Id);
                    table.CheckConstraint("CK_StudentPlacement_Approval", "([Cause] IN (N'Admission', N'Migration') AND [CorrectsId] IS NULL) OR ([ApprovalRecordId] IS NOT NULL AND [Reason] IS NOT NULL)");
                    table.CheckConstraint("CK_StudentPlacement_Cause", "[Cause] IN (N'Admission', N'Migration', N'Readmission', N'SuspensionReturn', N'SectionChange')");
                    table.ForeignKey(
                        name: "FK_StudentPlacement_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentPlacement_Section",
                        column: x => x.SectionId,
                        principalSchema: "aca",
                        principalTable: "Section",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentPlacement_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_StudentPlacement_StudentPlacement_CorrectsId",
                        column: x => x.CorrectsId,
                        principalSchema: "stu",
                        principalTable: "StudentPlacement",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentPlacement_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentPlacement_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StudentPriorExam",
                schema: "stu",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    ExamLevel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ExamName = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Board = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RollNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    RegistrationNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    PassingYear = table.Column<short>(type: "smallint", nullable: false),
                    GroupName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Gpa = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentPriorExam", x => x.Id);
                    table.CheckConstraint("CK_StudentPriorExam_ExamLevel", "[ExamLevel] IN (N'SSC', N'HSC')");
                    table.CheckConstraint("CK_StudentPriorExam_ExamName", "([ExamLevel] = N'SSC' AND [ExamName] IN (N'SSC', N'Dakhil', N'OLevel', N'Foreign')) OR ([ExamLevel] = N'HSC' AND [ExamName] IN (N'HSC', N'Alim', N'Diploma', N'ALevel', N'Foreign'))");
                    table.CheckConstraint("CK_StudentPriorExam_Gpa", "[Gpa] BETWEEN 0 AND 5");
                    table.CheckConstraint("CK_StudentPriorExam_PassingYear", "[PassingYear] BETWEEN 1980 AND 2100");
                    table.ForeignKey(
                        name: "FK_StudentPriorExam_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_StudentPriorExam_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentPriorExam_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StudentRecordChange",
                schema: "stu",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentRecordChange", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentRecordChange_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentRecordChange_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_StudentRecordChange_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentRecordChange_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StudentStatusHistory",
                schema: "stu",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    OldStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    NewStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: true),
                    SuspendedUntil = table.Column<DateOnly>(type: "date", nullable: true),
                    ReturnYear = table.Column<short>(type: "smallint", nullable: true),
                    ReturnSemester = table.Column<byte>(type: "tinyint", nullable: true),
                    CorrectsId = table.Column<int>(type: "int", nullable: true),
                    ReversesId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentStatusHistory", x => x.Id);
                    table.CheckConstraint("CK_StudentStatusHistory_Approval", "[ApprovalRecordId] IS NOT NULL OR ([OldStatus] IS NULL AND [NewStatus] = N'Active' AND [CorrectsId] IS NULL)");
                    table.CheckConstraint("CK_StudentStatusHistory_Change", "[OldStatus] IS NULL OR [OldStatus] <> [NewStatus]");
                    table.CheckConstraint("CK_StudentStatusHistory_Link", "([CorrectsId] IS NULL OR [ReversesId] IS NULL) AND ([ReversesId] IS NULL OR [OldStatus] IS NOT NULL)");
                    table.CheckConstraint("CK_StudentStatusHistory_NewStatus", "[NewStatus] IN (N'Active', N'AwaitingReadmission', N'Suspended', N'Withdrawn', N'StudentshipCancelled', N'Expelled', N'Graduated', N'Alumni')");
                    table.CheckConstraint("CK_StudentStatusHistory_OldStatus", "[OldStatus] IN (N'Active', N'AwaitingReadmission', N'Suspended', N'Withdrawn', N'StudentshipCancelled', N'Expelled', N'Graduated', N'Alumni')");
                    table.CheckConstraint("CK_StudentStatusHistory_Reason", "[Reason] IS NOT NULL OR ([OldStatus] IS NULL AND [CorrectsId] IS NULL)");
                    table.CheckConstraint("CK_StudentStatusHistory_Return", "([NewStatus] IN (N'AwaitingReadmission', N'Suspended') AND [ReturnYear] IS NOT NULL AND [ReturnSemester] IS NOT NULL AND [ReturnYear] BETWEEN 2000 AND 2100 AND [ReturnSemester] IN (1, 2)) OR ([NewStatus] NOT IN (N'AwaitingReadmission', N'Suspended') AND [ReturnYear] IS NULL AND [ReturnSemester] IS NULL)");
                    table.CheckConstraint("CK_StudentStatusHistory_SuspendedUntil", "([NewStatus] = N'Suspended' AND [SuspendedUntil] IS NOT NULL AND [SuspendedUntil] > [EffectiveDate]) OR ([NewStatus] <> N'Suspended' AND [SuspendedUntil] IS NULL)");
                    table.ForeignKey(
                        name: "FK_StudentStatusHistory_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentStatusHistory_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_StudentStatusHistory_StudentStatusHistory_CorrectsId",
                        column: x => x.CorrectsId,
                        principalSchema: "stu",
                        principalTable: "StudentStatusHistory",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentStatusHistory_StudentStatusHistory_ReversesId",
                        column: x => x.ReversesId,
                        principalSchema: "stu",
                        principalTable: "StudentStatusHistory",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentStatusHistory_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentStatusHistory_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StudentPriorExamSubject",
                schema: "stu",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentPriorExamId = table.Column<int>(type: "int", nullable: false),
                    SubjectName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LetterGrade = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentPriorExamSubject", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentPriorExamSubject_StudentPriorExam",
                        column: x => x.StudentPriorExamId,
                        principalSchema: "stu",
                        principalTable: "StudentPriorExam",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentPriorExamSubject_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentPriorExamSubject_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "Permission",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IsExport", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 301, "STU.Student.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See the list of students", null, null },
                    { 302, "STU.PersonalData.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See the personal data of students", null, null },
                    { 303, "STU.Student.Export", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Export the list of students", null, null },
                    { 304, "STU.Student.Edit", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Change student records", null, null },
                    { 305, "STU.IdentityNumber.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See the NID or birth registration number of students", null, null },
                    { 306, "STU.Status.Change", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Change the status of students", null, null },
                    { 307, "STU.Section.Change", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Move students to another section", null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "RolePermission",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "IsAllowed", "PermissionId", "RoleId", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 30105, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 301, 5, null, null },
                    { 30106, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 301, 6, null, null },
                    { 30111, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 301, 11, null, null },
                    { 30112, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 301, 12, null, null },
                    { 30113, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 301, 13, null, null },
                    { 30115, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 301, 15, null, null },
                    { 30205, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 302, 5, null, null },
                    { 30206, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 302, 6, null, null },
                    { 30213, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 302, 13, null, null },
                    { 30305, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 303, 5, null, null },
                    { 30313, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 303, 13, null, null },
                    { 30413, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 304, 13, null, null },
                    { 30513, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 305, 13, null, null },
                    { 30611, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 306, 11, null, null },
                    { 30613, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 306, 13, null, null },
                    { 30706, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 307, 6, null, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Student_AdmissionBatchId",
                schema: "stu",
                table: "Student",
                column: "AdmissionBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_Student_ImportBatchId",
                schema: "stu",
                table: "Student",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_Student_NameEnglish",
                schema: "stu",
                table: "Student",
                column: "NameEnglish");

            migrationBuilder.CreateIndex(
                name: "IX_Student_PhotoDocumentId",
                schema: "stu",
                table: "Student",
                column: "PhotoDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_Student_SectionId_Status",
                schema: "stu",
                table: "Student",
                columns: new[] { "SectionId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Student_SignatureDocumentId",
                schema: "stu",
                table: "Student",
                column: "SignatureDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_Student_Status",
                schema: "stu",
                table: "Student",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_Student_UserAccountId",
                schema: "stu",
                table: "Student",
                column: "UserAccountId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocument_StudentId",
                schema: "stu",
                table: "StudentDocument",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_StudentDocument_UploadedDocumentId",
                schema: "stu",
                table: "StudentDocument",
                column: "UploadedDocumentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentPlacement_ApprovalRecordId",
                schema: "stu",
                table: "StudentPlacement",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentPlacement_SectionId_StartDate",
                schema: "stu",
                table: "StudentPlacement",
                columns: new[] { "SectionId", "StartDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentPlacement_StudentId_StartDate",
                schema: "stu",
                table: "StudentPlacement",
                columns: new[] { "StudentId", "StartDate" });

            migrationBuilder.CreateIndex(
                name: "UX_StudentPlacement_CorrectsId",
                schema: "stu",
                table: "StudentPlacement",
                column: "CorrectsId",
                unique: true,
                filter: "[CorrectsId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_StudentPlacement_First",
                schema: "stu",
                table: "StudentPlacement",
                column: "StudentId",
                unique: true,
                filter: "[Cause] IN (N'Admission', N'Migration') AND [CorrectsId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_StudentPriorExam_StudentId_ExamLevel",
                schema: "stu",
                table: "StudentPriorExam",
                columns: new[] { "StudentId", "ExamLevel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_StudentPriorExamSubject_StudentPriorExamId_SubjectName",
                schema: "stu",
                table: "StudentPriorExamSubject",
                columns: new[] { "StudentPriorExamId", "SubjectName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentRecordChange_ApprovalRecordId",
                schema: "stu",
                table: "StudentRecordChange",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentRecordChange_StudentId",
                schema: "stu",
                table: "StudentRecordChange",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentStatusHistory_ApprovalRecordId",
                schema: "stu",
                table: "StudentStatusHistory",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentStatusHistory_NewStatus_EffectiveDate",
                schema: "stu",
                table: "StudentStatusHistory",
                columns: new[] { "NewStatus", "EffectiveDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentStatusHistory_StudentId_EffectiveDate",
                schema: "stu",
                table: "StudentStatusHistory",
                columns: new[] { "StudentId", "EffectiveDate" });

            migrationBuilder.CreateIndex(
                name: "UX_StudentStatusHistory_CorrectsId",
                schema: "stu",
                table: "StudentStatusHistory",
                column: "CorrectsId",
                unique: true,
                filter: "[CorrectsId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_StudentStatusHistory_First",
                schema: "stu",
                table: "StudentStatusHistory",
                column: "StudentId",
                unique: true,
                filter: "[OldStatus] IS NULL AND [CorrectsId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_StudentStatusHistory_ReversesId",
                schema: "stu",
                table: "StudentStatusHistory",
                column: "ReversesId",
                unique: true,
                filter: "[ReversesId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudentDocument",
                schema: "stu");

            migrationBuilder.DropTable(
                name: "StudentPlacement",
                schema: "stu");

            migrationBuilder.DropTable(
                name: "StudentPriorExamSubject",
                schema: "stu");

            migrationBuilder.DropTable(
                name: "StudentRecordChange",
                schema: "stu");

            migrationBuilder.DropTable(
                name: "StudentStatusHistory",
                schema: "stu");

            migrationBuilder.DropTable(
                name: "StudentPriorExam",
                schema: "stu");

            migrationBuilder.DropTable(
                name: "Student",
                schema: "stu");

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30105);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30106);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30111);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30112);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30113);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30115);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30205);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30206);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30213);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30305);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30313);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30413);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30513);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30611);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30613);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 30706);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 301);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 302);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 303);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 304);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 305);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 306);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 307);
        }
    }
}
