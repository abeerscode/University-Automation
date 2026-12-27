using UA.Framework.Security;

namespace UA.Web.UI.Tests.DemoData;

/// <param name="Department">The code of the department; null for a person who works in an office.</param>
/// <param name="Office">The code of the office; null for a person who works in a department.</param>
/// <param name="FacultyType">FullTime, PartTime or Guest; null for a person who does not teach.</param>
/// <param name="Roles">Codes of <see cref="Roles"/>. A department role is for <paramref name="Department"/>.</param>
/// <param name="Degrees">Degree, subject, institution and year, separated by "|".</param>
internal sealed record DemoPerson(
    string UserName, string Name, string Bangla, string? Department, string? Office, string Designation, string? FacultyType,
    string? Specialisation, string[] Roles, string[] Degrees)
{
    /// <summary>"example.com" belongs to nobody, so no real person can ever get a message.</summary>
    public string Email => $"{UserName}@example.com";
}

/// <summary>Invented people of the demo university. Any likeness to a real person is by chance.</summary>
internal static class DemoPeople
{
    public const string Registrar = "anwar.hossain";
    public const string DeputyRegistrar = "selina.akter";
    public const string Controller = "abdul.karim";
    public const string Administrator = "tanvir.ahmed";
    public const string TeacherOnLeave = "nusrat.jahan";

    public static IReadOnlyList<DemoPerson> All { get; } =
    [
        // Offices
        Staff(Registrar, "Md. Anwar Hossain", "মো. আনোয়ার হোসেন", "REG", "Registrar", Roles.Registrar),
        Staff(DeputyRegistrar, "Selina Akter", "সেলিনা আক্তার", "REG", "Deputy Registrar", Roles.AdmissionCommittee),
        Staff(Controller, "Dr. Abdul Karim", "ড. আব্দুল করিম", "COE", "Controller of Examinations", Roles.ControllerOfExaminations),
        Staff("nasrin.sultana", "Nasrin Sultana", "নাসরিন সুলতানা", "COE", "Section Officer", Roles.ExamOfficeStaff),
        Staff("rafiqul.islam", "Md. Rafiqul Islam", "মো. রফিকুল ইসলাম", "ACC", "Accounts Officer", Roles.Accountant),
        Staff(Administrator, "Tanvir Ahmed", "তানভীর আহমেদ", "IT", "System Administrator", Roles.SystemAdministrator),
        Staff("shirin.begum", "Shirin Begum", "শিরিন বেগম", "LIB", "Assistant Librarian", Roles.ClearanceOfficer),
        Staff("habibur.rahman", "Habibur Rahman", "হাবিবুর রহমান", "HALL", "Hall Supervisor", Roles.ClearanceOfficer),

        // Computer Science and Engineering
        Chairman("mahbubur.rahman", "Dr. Md. Mahbubur Rahman", "ড. মো. মাহবুবুর রহমান", "CSE", "Machine learning, data mining",
            "PhD|Computer Science|Kyushu University|2009", "MSc|Computer Science and Engineering|BUET|2003"),
        Coordinator("sadia.afrin", "Sadia Afrin", "সাদিয়া আফরিন", "CSE", "Software engineering, human-computer interaction",
            "MSc|Computer Science and Engineering|BUET|2016", "BSc|Computer Science and Engineering|KUET|2012"),
        Teacher("ashraful.kabir", "Dr. Ashraful Kabir", "ড. আশরাফুল কবির", "CSE", "AssociateProfessor", "FullTime", "Computer networks, network security",
            "PhD|Information Engineering|University of Malaya|2014"),
        Teacher(TeacherOnLeave, "Nusrat Jahan", "নুসরাত জাহান", "CSE", "Lecturer", "FullTime", "Natural language processing for Bangla",
            "BSc|Computer Science and Engineering|RUET|2021"),
        Teacher("rakibul.hasan", "Rakibul Hasan", "রাকিবুল হাসান", "CSE", "Lecturer", "FullTime", "Algorithms, competitive programming",
            "BSc|Computer Science and Engineering|SUST|2022"),
        Teacher("fahim.shahriar", "Fahim Shahriar", "ফাহিম শাহরিয়ার", "CSE", "Lecturer", "PartTime", "Web and mobile applications",
            "MSc|Software Engineering|University of Dhaka|2019"),
        DepartmentStaff("delwar.hossain", "Delwar Hossain", "দেলোয়ার হোসেন", "CSE", "Laboratory Technician"),

        // Business Administration
        Chairman("kamrul.hasan", "Dr. Kamrul Hasan", "ড. কামরুল হাসান", "BBA", "Corporate finance, capital markets",
            "PhD|Finance|University of Dhaka|2011", "MBA|Finance|University of Dhaka|2002"),
        Coordinator("imran.chowdhury", "Imran Chowdhury", "ইমরান চৌধুরী", "BBA", "Marketing, consumer behaviour",
            "MBA|Marketing|IBA, University of Dhaka|2014"),
        Teacher("sharmin.nahar", "Sharmin Nahar", "শারমিন নাহার", "BBA", "AssistantProfessor", "FullTime", "Human resource management",
            "MBA|Human Resource Management|University of Rajshahi|2013"),
        Teacher("ziaul.haque", "Ziaul Haque", "জিয়াউল হক", "BBA", "Lecturer", "FullTime", "Cost and management accounting",
            "MBA|Accounting|University of Chittagong|2019"),
        Teacher("mahfuza.khatun", "Mahfuza Khatun", "মাহফুজা খাতুন", "BBA", "Lecturer", "Guest", "Banking law and practice",
            "LLM|Commercial Law|University of Rajshahi|2010"),
        DepartmentStaff("shafiqul.alam", "Shafiqul Alam", "শফিকুল আলম", "BBA", "Office Assistant"),

        // Civil Engineering
        Chairman("jahangir.alam", "Dr. Jahangir Alam", "ড. জাহাঙ্গীর আলম", "CIVIL", "Structural engineering, earthquake-resistant design",
            "PhD|Structural Engineering|Saitama University|2007", "MSc|Civil Engineering|BUET|2001"),
        Coordinator("mizanur.rahman", "Mizanur Rahman", "মিজানুর রহমান", "CIVIL", "Geotechnical engineering, soft soils",
            "MSc|Geotechnical Engineering|BUET|2015"),
        Teacher("tasnim.ferdous", "Tasnim Ferdous", "তাসনিম ফেরদৌস", "CIVIL", "AssistantProfessor", "FullTime", "Water resources, river engineering",
            "MSc|Water Resources Engineering|BUET|2016"),
        Teacher("arif.mahmud", "Arif Mahmud", "আরিফ মাহমুদ", "CIVIL", "Lecturer", "FullTime", "Transportation engineering",
            "BSc|Civil Engineering|CUET|2020"),
        Teacher("golam.mostafa", "Golam Mostafa", "গোলাম মোস্তফা", "CIVIL", "AssociateProfessor", "PartTime", "Construction management",
            "MEng|Construction Management|Asian Institute of Technology|2005"),
        DepartmentStaff("ruhul.amin", "Ruhul Amin", "রুহুল আমিন", "CIVIL", "Laboratory Technician"),

        // English
        Chairman("rokeya.sultana", "Dr. Rokeya Sultana", "ড. রোকেয়া সুলতানা", "ENG", "Postcolonial literature, South Asian writing",
            "PhD|English Literature|University of Leeds|2010", "MA|English|University of Dhaka|2001"),
        Coordinator("tahmina.haque", "Tahmina Haque", "তাহমিনা হক", "ENG", "Applied linguistics, English language teaching",
            "MA|Applied Linguistics and ELT|University of Dhaka|2013"),
        Teacher("saiful.azam", "Saiful Azam", "সাইফুল আজম", "ENG", "AssistantProfessor", "FullTime", "Shakespeare, Renaissance drama",
            "MA|English Literature|Jahangirnagar University|2012"),
        Teacher("lamia.tabassum", "Lamia Tabassum", "লামিয়া তাবাসসুম", "ENG", "Lecturer", "FullTime", "Modern poetry, translation",
            "MA|English|University of Rajshahi|2021"),
        Teacher("monirul.huda", "Monirul Huda", "মনিরুল হুদা", "ENG", "Lecturer", "Guest", "Sociolinguistics",
            "MA|Linguistics|University of Dhaka|2017"),
        DepartmentStaff("parvin.akter", "Parvin Akter", "পারভীন আক্তার", "ENG", "Office Assistant")
    ];

    public static string ChairmanOf(string department) => WithRole(department, Roles.DepartmentChairman);

    public static string CoordinatorOf(string department) => WithRole(department, Roles.DepartmentCoordinator);

    private static string WithRole(string department, string role) =>
        All.Single(person => person.Department == department && person.Roles.Contains(role)).UserName;

    private static DemoPerson Staff(string userName, string name, string bangla, string office, string designation, string role) =>
        new(userName, name, bangla, null, office, designation, null, null, [role], []);

    private static DemoPerson DepartmentStaff(string userName, string name, string bangla, string department, string designation) =>
        new(userName, name, bangla, department, null, designation, null, null, [], []);

    private static DemoPerson Chairman(
        string userName, string name, string bangla, string department, string specialisation, params string[] degrees) =>
        new(userName, name, bangla, department, null, "Professor", "FullTime", specialisation,
            [Roles.Teacher, Roles.DepartmentChairman], degrees);

    private static DemoPerson Coordinator(
        string userName, string name, string bangla, string department, string specialisation, params string[] degrees) =>
        new(userName, name, bangla, department, null, "AssistantProfessor", "FullTime", specialisation,
            [Roles.Teacher, Roles.DepartmentCoordinator], degrees);

    private static DemoPerson Teacher(
        string userName, string name, string bangla, string department, string designation, string type, string specialisation,
        params string[] degrees) =>
        new(userName, name, bangla, department, null, designation, type, specialisation, [Roles.Teacher], degrees);
}
