using System.Globalization;

namespace UA.Web.UI.Tests.DemoData;

/// <param name="Department">The code of the department.</param>
/// <param name="Roll">The roll within the batch. It gives the section: A has the rolls 1 to 40, B 41 to 80, and so on.</param>
/// <param name="Home">The upazila and the district of the family.</param>
/// <param name="Status">A name of StudentStatus.</param>
/// <param name="IsComplete">False for a record that still lacks what the old lists did not hold, as after a real import.</param>
/// <param name="Exams">The examinations that count as SSC and as HSC, with the GPA, separated by "|".</param>
internal sealed record DemoStudent(
    string Department, int Roll, string Name, string Bangla, string Father, string Mother, string Gender, string? Blood, string Home,
    string Status, bool IsComplete, string Exams)
{
    /// <summary>The admission year (2), the intake (1), the department (2) and the roll (3) of BR-04.</summary>
    /// <param name="year">The admission year of the first batch of the demo university.</param>
    public string IdIn(int year) => string.Create(CultureInfo.InvariantCulture, $"{year % 100:00}1{DepartmentNumber}{Roll:000}");

    public string Section => ((char)('A' + ((Roll - 1) / 40))).ToString();

    public DateOnly BornFor(int year) => new(year - 19, (Roll % 12) + 1, (Roll * 7 % 28) + 1);

    /// <summary>No operator of Bangladesh has the prefix 010, so these numbers belong to nobody.</summary>
    /// <param name="line">1 for the student, 2 for the guardian, 3 for the emergency contact.</param>
    public string MobileOf(int line) => string.Create(CultureInfo.InvariantCulture, $"0100{DepartmentNumber}{Roll:000}{line:00}");

    /// <summary>Invented as well: a birth registration number of 17 digits starts with the year of birth.</summary>
    public string BirthRegistrationFor(int year) => string.Create(CultureInfo.InvariantCulture, $"{BornFor(year).Year}00000000{DepartmentNumber}{Roll:000}");

    private string DepartmentNumber => Department switch
    {
        "CSE" => "01",
        "BBA" => "02",
        "CIVIL" => "03",
        "ENG" => "04",
        _ => throw new InvalidOperationException($"The department {Department} has no number.")
    };
}

/// <summary>Invented students of the first batch of the demo university. Any likeness to a real person is by chance.</summary>
internal static class DemoStudents
{
    private const string General = "SSC|5.00|HSC|4.83";

    /// <summary>The mother's name of this student has a typing mistake in the import, corrected later on a paper approval (FR-STU-16).</summary>
    public const string Corrected = "Mehedi Hasan Rifat";
    public const string MisspelledMother = "Rahima Khaton";

    /// <summary>From section B to another section of the batch (FR-STU-06).</summary>
    public const string Moved = "Arnob Saha";

    /// <summary>Active in the import; the studentship was cancelled afterwards (FR-STU-03).</summary>
    public const string Cancelled = "Saad Bin Amin";

    /// <summary>Expelled by mistake, and taken back (BR-42).</summary>
    public const string ExpelledByMistake = "Fariha Zaman";

    /// <summary>Moved to a hostel, and changed the address and the phone in the portal (FR-STU-16).</summary>
    public const string ChangedOwnContact = "Maliha Chowdhury";

    /// <summary>The old list had the wrong day of the admission (FR-STU-16).</summary>
    public const string AdmissionCorrected = "Nusaiba Karim";

    public static IReadOnlyList<DemoStudent> All { get; } =
    [
        new("CSE", 1, "Tahsin Rahman", "তাহসিন রহমান", "Md. Lutfor Rahman", "Shahnaz Parvin", "Male", "B+", "Savar, Dhaka", "Active", true, General),
        new("CSE", 2, "Anika Tabassum", "আনিকা তাবাসসুম", "Nazmul Huda", "Farida Yasmin", "Female", "O+", "Boalia, Rajshahi", "Active", true, "SSC|5.00|HSC|5.00"),
        new("CSE", 3, Corrected, "মেহেদী হাসান রিফাত", "Abul Kalam Azad", "Rahima Khatun", "Male", "A+", "Kotwali, Cumilla", "Active", true, "SSC|4.89|HSC|4.75"),
        new("CSE", 41, "Sumaiya Islam", "সুমাইয়া ইসলাম", "Md. Shahidul Islam", "Monowara Begum", "Female", null, "Daulatpur, Khulna", "Active", false, General),
        new("CSE", 42, "Arnob Saha", "অর্ণব সাহা", "Dilip Kumar Saha", "Shikha Rani Saha", "Male", "AB+", "Sadar, Narayanganj", "Active", true, "SSC|5.00|HSC|4.92"),
        new("CSE", 81, "Nafisa Anjum", "নাফিসা আনজুম", "Golam Kibria", "Hosne Ara Begum", "Female", "B+", "Panchlaish, Chattogram", "Withdrawn", false, General),

        new("BBA", 1, "Sabbir Hossain", "সাব্বির হোসেন", "Md. Alamgir Hossain", "Kohinoor Begum", "Male", "O+", "Bogura Sadar, Bogura", "Active", true, "SSC|4.72|HSC|4.58"),
        new("BBA", 2, "Maliha Chowdhury", "মালিহা চৌধুরী", "Rezaul Chowdhury", "Nilufar Chowdhury", "Female", "A-", "Gulshan, Dhaka", "Active", true, "OLevel|4.50|ALevel|4.20"),
        new("BBA", 3, "Fardin Khan", "ফারদিন খান", "Shamsul Alam Khan", "Rehana Khanam", "Male", null, "Sonagazi, Feni", "Suspended", false, General),
        new("BBA", 41, "Jannatul Ferdous Mim", "জান্নাতুল ফেরদৌস মিম", "Md. Abdul Mannan", "Rokeya Begum", "Female", "B+", "Trishal, Mymensingh", "Active", true, "Dakhil|4.94|Alim|4.86"),
        new("BBA", 42, "Pritom Barua", "প্রীতম বড়ুয়া", "Sujit Barua", "Mita Barua", "Male", "O-", "Ramu, Cox's Bazar", "Active", false, General),
        new("BBA", 43, "Tasfia Nawar", "তাসফিয়া নাওয়ার", "Mostafizur Rahman", "Dilruba Yasmin", "Female", "A+", "Sadar, Jashore", "Active", true, "SSC|4.61|HSC|4.50"),

        new("CIVIL", 1, "Rakib Uddin", "রাকিব উদ্দিন", "Md. Helal Uddin", "Ayesha Khatun", "Male", "A+", "Beanibazar, Sylhet", "Active", true, "SSC|5.00|HSC|4.67"),
        new("CIVIL", 2, "Nusaiba Karim", "নুসাইবা করিম", "Fazlul Karim", "Shamima Karim", "Female", "O+", "Mirpur, Dhaka", "Active", true, General),
        new("CIVIL", 3, "Shuvo Mondal", "শুভ মণ্ডল", "Bimal Mondal", "Sabita Mondal", "Male", "B-", "Batiaghata, Khulna", "Active", false, "SSC|4.78|HSC|4.42"),
        new("CIVIL", 41, "Ashikur Rahman", "আশিকুর রহমান", "Md. Motiur Rahman", "Jahanara Begum", "Male", "AB+", "Pirganj, Rangpur", "AwaitingReadmission", true, "SSC|4.83|Diploma|3.71"),
        new("CIVIL", 42, "Tanjila Akter", "তানজিলা আক্তার", "Abdul Jalil Mia", "Morium Begum", "Female", null, "Madhabdi, Narsingdi", "Active", false, General),
        new("CIVIL", 43, "Saad Bin Amin", "সাদ বিন আমিন", "Nurul Amin", "Tahera Amin", "Male", "O+", "Hathazari, Chattogram", "Active", true, General),

        new("ENG", 1, "Samira Haque", "সামিরা হক", "Enamul Haque", "Laila Haque", "Female", "A+", "Mohammadpur, Dhaka", "Active", true, "SSC|4.67|HSC|4.75"),
        new("ENG", 2, "Rifat Mahmud", "রিফাত মাহমুদ", "Md. Sultan Mahmud", "Nasima Khatun", "Male", "B+", "Kushtia Sadar, Kushtia", "Active", true, "Dakhil|4.75|Alim|4.60"),
        new("ENG", 3, "Mong Sing Marma", "মং সিং মারমা", "Thui Aung Marma", "Mra Ching Marma", "Male", "O+", "Rowangchhari, Bandarban", "Active", true, "SSC|4.44|HSC|4.33"),
        new("ENG", 41, "Fariha Zaman", "ফারিহা জামান", "Kamruzzaman Khan", "Selina Zaman", "Female", null, "Bakerganj, Barishal", "Active", false, "SSC|4.89|HSC|4.92"),
        new("ENG", 42, "Tonmoy Das", "তন্ময় দাস", "Ranjit Das", "Purnima Das", "Male", "A+", "Sreemangal, Moulvibazar", "Active", true, General),
        new("ENG", 43, "Labiba Noor", "লাবিবা নূর", "Nur Mohammad", "Afroza Noor", "Female", "AB-", "Sadar, Pabna", "Active", false, "SSC|4.56|HSC|4.67")
    ];

    /// <summary>The group and the subjects that go with the department. A result has the grade that fits its GPA.</summary>
    public static (string Group, string[] Subjects) SubjectsOf(string department) => department switch
    {
        "CSE" or "CIVIL" => ("Science", ["Bangla", "English", "Physics", "Chemistry", "Mathematics"]),
        "BBA" => ("Business Studies", ["Bangla", "English", "Accounting", "Finance and Banking", "Business Organisation"]),
        _ => ("Humanities", ["Bangla", "English", "History", "Economics", "Logic"])
    };

    /// <summary>The education board of the home district, or the body that holds the examination.</summary>
    public static string BoardOf(string exam, string home) => exam switch
    {
        "Dakhil" or "Alim" => "Bangladesh Madrasah Education Board",
        "Diploma" => "Bangladesh Technical Education Board",
        "OLevel" or "ALevel" => "Pearson Edexcel",
        _ => home[(home.LastIndexOf(' ') + 1)..] switch
        {
            "Rajshahi" or "Bogura" or "Pabna" => "Rajshahi",
            "Khulna" or "Jashore" or "Kushtia" => "Jashore",
            "Cumilla" or "Feni" => "Cumilla",
            "Chattogram" or "Bazar" or "Bandarban" => "Chattogram",
            "Sylhet" or "Moulvibazar" => "Sylhet",
            "Barishal" => "Barishal",
            "Rangpur" => "Dinajpur",
            "Mymensingh" => "Mymensingh",
            _ => "Dhaka"
        }
    };
}
