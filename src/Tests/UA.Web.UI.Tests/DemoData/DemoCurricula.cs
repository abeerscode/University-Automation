using System.Globalization;

namespace UA.Web.UI.Tests.DemoData;

/// <param name="Type">Theory, Sessional, ProjectThesis, Internship or VivaVoce.</param>
/// <param name="Semesters">2 for a thesis over the last two semesters.</param>
internal sealed record DemoCourse(int Year, int Semester, string Code, string Title, decimal Credits, string Type, int Semesters, string[] Requires);

/// <summary>
/// Four complete curricula in the style of Bangladeshi public universities. One line is: year-semester | code | title |
/// credits | type | prerequisites. The types are T theory, S sessional, P2 thesis over two semesters, I internship, V viva voce.
/// </summary>
internal static class DemoCurricula
{
    public static IReadOnlyDictionary<string, IReadOnlyList<DemoCourse>> All { get; } = new Dictionary<string, IReadOnlyList<DemoCourse>>
    {
        ["CSE"] = Read("""
            1-1|CSE 1101|Structured Programming|3|T
            1-1|CSE 1102|Structured Programming Laboratory|1.5|S
            1-1|EEE 1101|Basic Electrical Engineering|3|T
            1-1|EEE 1102|Basic Electrical Engineering Laboratory|1.5|S
            1-1|PHY 1101|Physics|3|T
            1-1|PHY 1102|Physics Laboratory|1.5|S
            1-1|MATH 1101|Differential and Integral Calculus|3|T
            1-1|HUM 1101|Technical English|2|T
            1-2|CSE 1201|Object Oriented Programming|3|T|CSE 1101
            1-2|CSE 1202|Object Oriented Programming Laboratory|1.5|S
            1-2|CSE 1203|Discrete Mathematics|3|T
            1-2|EEE 1201|Electronic Devices and Circuits|3|T|EEE 1101
            1-2|EEE 1202|Electronic Devices and Circuits Laboratory|1.5|S
            1-2|MATH 1201|Differential Equations|3|T|MATH 1101
            1-2|CHEM 1201|Chemistry|3|T
            2-1|CSE 2101|Data Structures|3|T|CSE 1201
            2-1|CSE 2102|Data Structures Laboratory|1.5|S
            2-1|CSE 2103|Digital Logic Design|3|T|EEE 1201
            2-1|CSE 2104|Digital Logic Design Laboratory|1.5|S
            2-1|MATH 2101|Linear Algebra and Vector Analysis|3|T
            2-1|STAT 2101|Probability and Statistics|3|T
            2-1|HUM 2101|Bangladesh Studies|3|T
            2-2|CSE 2201|Design and Analysis of Algorithms|3|T|CSE 2101, CSE 1203
            2-2|CSE 2202|Algorithms Laboratory|1.5|S
            2-2|CSE 2203|Computer Architecture|3|T|CSE 2103
            2-2|CSE 2205|Numerical Methods|3|T|MATH 1201
            2-2|CSE 2206|Numerical Methods Laboratory|1|S
            2-2|MATH 2201|Complex Variables and Fourier Analysis|3|T
            2-2|ACC 2201|Financial and Managerial Accounting|2|T
            2-2|ECO 2201|Engineering Economics|2|T
            3-1|CSE 3101|Database Systems|3|T|CSE 2101
            3-1|CSE 3102|Database Systems Laboratory|1.5|S
            3-1|CSE 3103|Operating Systems|3|T|CSE 2203
            3-1|CSE 3104|Operating Systems Laboratory|1.5|S
            3-1|CSE 3105|Theory of Computation|3|T|CSE 1203
            3-1|CSE 3107|Data Communication|3|T
            3-1|CSE 3109|Microprocessors and Microcontrollers|3|T|CSE 2103
            3-1|CSE 3110|Microprocessors and Microcontrollers Laboratory|1|S
            3-2|CSE 3201|Computer Networks|3|T|CSE 3107
            3-2|CSE 3202|Computer Networks Laboratory|1.5|S
            3-2|CSE 3203|Software Engineering|3|T|CSE 3101
            3-2|CSE 3204|Software Development Project|1.5|S
            3-2|CSE 3205|Compiler Design|3|T|CSE 3105
            3-2|CSE 3206|Compiler Design Laboratory|1|S
            3-2|CSE 3207|Artificial Intelligence|3|T|CSE 2201
            3-2|CSE 3208|Artificial Intelligence Laboratory|1.5|S
            4-1|CSE 4000|Thesis|6|P2
            4-1|CSE 4101|Machine Learning|3|T|CSE 3207, STAT 2101
            4-1|CSE 4102|Machine Learning Laboratory|1.5|S
            4-1|CSE 4103|Computer Graphics|3|T
            4-1|CSE 4104|Computer Graphics Laboratory|1.5|S
            4-1|CSE 4105|Information Security|3|T|CSE 3201
            4-1|CSE 4107|Digital Image Processing|3|T
            4-1|HUM 4101|Professional Ethics|2|T
            4-2|CSE 4201|Distributed Systems and Cloud Computing|3|T|CSE 3103, CSE 3201
            4-2|CSE 4203|Human-Computer Interaction|3|T
            4-2|CSE 4205|Bioinformatics|3|T
            4-2|CSE 4207|Software Project Management|2|T|CSE 3203
            4-2|CSE 4290|Industrial Training|1|I
            4-2|CSE 4299|Comprehensive Viva Voce|1|V
            """),
        ["BBA"] = Read("""
            1-1|BUS 1101|Introduction to Business|3|T
            1-1|ACC 1101|Principles of Accounting|3|T
            1-1|ECO 1101|Microeconomics|3|T
            1-1|MAT 1101|Business Mathematics|3|T
            1-1|ENG 1101|Business English|3|T
            1-1|CIT 1101|Computer Applications in Business|3|T
            1-2|MGT 1201|Principles of Management|3|T
            1-2|ACC 1201|Intermediate Accounting|3|T|ACC 1101
            1-2|ECO 1201|Macroeconomics|3|T|ECO 1101
            1-2|STA 1201|Business Statistics|3|T|MAT 1101
            1-2|MKT 1201|Principles of Marketing|3|T
            1-2|HUM 1201|Bangladesh Studies|3|T
            2-1|FIN 2101|Principles of Finance|3|T|ACC 1101
            2-1|MGT 2101|Organizational Behaviour|3|T|MGT 1201
            2-1|ACC 2101|Cost Accounting|3|T|ACC 1201
            2-1|LAW 2101|Legal Environment of Business|3|T
            2-1|MKT 2101|Marketing Management|3|T|MKT 1201
            2-1|ENG 2101|Business Communication|3|T|ENG 1101
            2-2|FIN 2201|Financial Management|3|T|FIN 2101
            2-2|HRM 2201|Human Resource Management|3|T
            2-2|ACC 2201|Management Accounting|3|T|ACC 2101
            2-2|BNK 2201|Bank Management|3|T
            2-2|QNT 2201|Quantitative Analysis for Decisions|3|T|STA 1201
            2-2|TAX 2201|Taxation in Bangladesh|3|T
            3-1|FIN 3101|Financial Markets and Institutions|3|T
            3-1|MGT 3101|Operations Management|3|T
            3-1|MIS 3101|Management Information Systems|3|T
            3-1|MKT 3101|Consumer Behaviour|3|T|MKT 2101
            3-1|ENT 3101|Entrepreneurship and Small Business|3|T
            3-1|RES 3101|Business Research Methods|3|T|STA 1201
            3-2|FIN 3201|Investment Analysis|3|T|FIN 2201
            3-2|MGT 3201|Supply Chain Management|3|T|MGT 3101
            3-2|INB 3201|International Business|3|T
            3-2|ETH 3201|Business Ethics and Corporate Governance|3|T
            3-2|ACC 3201|Auditing|3|T|ACC 2201
            3-2|MKT 3201|Services Marketing|3|T
            4-1|MGT 4101|Strategic Management|3|T
            4-1|FIN 4101|Corporate Finance|3|T|FIN 3201
            4-1|FIN 4103|Islamic Banking and Finance|3|T
            4-1|HRM 4101|Industrial Relations|3|T|HRM 2201
            4-1|MKT 4101|Digital Marketing|3|T
            4-1|MIS 4101|E-Commerce|3|T|MIS 3101
            4-2|FIN 4201|Portfolio Management|3|T|FIN 3201
            4-2|MKT 4201|Brand Management|3|T
            4-2|HRM 4201|Strategic Human Resource Management|3|T|HRM 2201
            4-2|MGT 4201|Project Management|3|T
            4-2|BUS 4290|Internship|4|I
            4-2|BUS 4299|Comprehensive Viva Voce|2|V
            """),
        ["CIVIL"] = Read("""
            1-1|CE 1101|Engineering Mechanics|4|T
            1-1|CE 1102|Civil Engineering Drawing|1.5|S
            1-1|PHY 1101|Physics|3|T
            1-1|PHY 1102|Physics Laboratory|1.5|S
            1-1|CHEM 1101|Chemistry|3|T
            1-1|CHEM 1102|Chemistry Laboratory|1.5|S
            1-1|MATH 1101|Calculus|3|T
            1-1|HUM 1101|Technical English|2|T
            1-2|CE 1201|Surveying|3|T
            1-2|CE 1202|Practical Surveying|1.5|S
            1-2|CE 1203|Engineering Geology|3|T
            1-2|CSE 1201|Computer Programming|3|T
            1-2|CSE 1202|Computer Programming Laboratory|1.5|S
            1-2|MATH 1201|Differential Equations|3|T|MATH 1101
            1-2|HUM 1201|Bangladesh Studies|3|T
            2-1|CE 2101|Mechanics of Solids I|3|T|CE 1101
            2-1|CE 2103|Engineering Materials|3|T
            2-1|CE 2104|Engineering Materials Laboratory|1.5|S
            2-1|CE 2105|Fluid Mechanics|3|T
            2-1|CE 2106|Fluid Mechanics Laboratory|1.5|S
            2-1|MATH 2101|Linear Algebra and Statistics|3|T
            2-1|ECO 2101|Engineering Economics|2|T
            2-2|CE 2201|Mechanics of Solids II|3|T|CE 2101
            2-2|CE 2202|Structural Mechanics Laboratory|1.5|S
            2-2|CE 2203|Open Channel Flow|3|T|CE 2105
            2-2|CE 2204|Open Channel Flow Laboratory|1.5|S
            2-2|CE 2205|Construction Management|3|T
            2-2|CE 2206|Quantity Surveying and Estimating|1.5|S
            2-2|CE 2208|Computer Aided Drafting|1.5|S
            2-2|MATH 2201|Numerical Methods|3|T|MATH 1201
            3-1|CE 3101|Structural Analysis I|3|T|CE 2201
            3-1|CE 3103|Design of Concrete Structures I|3|T|CE 2201, CE 2103
            3-1|CE 3104|Concrete Structures Design Sessional|1.5|S
            3-1|CE 3105|Geotechnical Engineering|3|T|CE 1203
            3-1|CE 3106|Geotechnical Engineering Laboratory|1.5|S
            3-1|CE 3107|Environmental Engineering I|3|T
            3-1|CE 3108|Environmental Engineering Laboratory|1.5|S
            3-1|CE 3109|Transportation Engineering I|3|T
            3-2|CE 3201|Structural Analysis II|3|T|CE 3101
            3-2|CE 3203|Design of Concrete Structures II|3|T|CE 3103
            3-2|CE 3205|Foundation Engineering|3|T|CE 3105
            3-2|CE 3207|Environmental Engineering II|3|T|CE 3107
            3-2|CE 3209|Transportation Engineering II|3|T|CE 3109
            3-2|CE 3210|Transportation Engineering Laboratory|1.5|S
            3-2|CE 3211|Hydrology|3|T|CE 2203
            4-1|CE 4000|Thesis|6|P2
            4-1|CE 4101|Design of Steel Structures|3|T|CE 3201
            4-1|CE 4102|Steel Structures Design Sessional|1.5|S
            4-1|CE 4103|Irrigation and Flood Control|3|T|CE 3211
            4-1|CE 4105|Earthquake Engineering|3|T|CE 3201
            4-1|CE 4107|Water Supply and Sanitation|3|T|CE 3207
            4-1|CE 4109|Traffic Engineering|2|T|CE 3209
            4-1|HUM 4101|Professional Ethics|2|T
            4-2|CE 4201|Prestressed Concrete|3|T|CE 3203
            4-2|CE 4203|Disaster Management and Climate Resilience|3|T
            4-2|CE 4205|Project Planning and Management|3|T|CE 2205
            4-2|CE 4290|Professional Practice|1|I
            4-2|CE 4299|Comprehensive Viva Voce|1|V
            """),
        ["ENG"] = Read("""
            1-1|ENG 1101|Introduction to Poetry|3|T
            1-1|ENG 1103|Reading and Writing Skills|3|T
            1-1|ENG 1105|Introduction to Prose|3|T
            1-1|ENG 1108|Listening and Speaking Skills|3|S
            1-1|HUM 1101|Bangladesh Studies|3|T
            1-1|BAN 1101|Bangla Language and Literature|3|T
            1-2|ENG 1201|Introduction to Drama|3|T
            1-2|ENG 1203|History of English Literature I|3|T
            1-2|ENG 1205|Composition|3|T|ENG 1103
            1-2|ENG 1207|Introduction to Linguistics|3|T
            1-2|SOC 1201|Introduction to Sociology|3|T
            1-2|ICT 1201|Computer Skills|3|T
            2-1|ENG 2101|Elizabethan and Jacobean Drama|3|T|ENG 1201
            2-1|ENG 2103|Seventeenth and Eighteenth Century Poetry|3|T|ENG 1101
            2-1|ENG 2105|History of English Literature II|3|T|ENG 1203
            2-1|ENG 2107|Phonetics and Phonology|3|T|ENG 1207
            2-1|PHI 2101|Introduction to Philosophy|3|T
            2-1|HIS 2101|History of Bengal|3|T
            2-2|ENG 2201|Eighteenth Century Fiction|3|T|ENG 1105
            2-2|ENG 2203|Romantic Poetry|3|T|ENG 2103
            2-2|ENG 2205|Classics in Translation|3|T
            2-2|ENG 2207|Morphology and Syntax|3|T|ENG 1207
            2-2|ENG 2209|Academic Writing|3|T|ENG 1205
            2-2|POL 2201|Introduction to Political Thought|3|T
            3-1|ENG 3101|Victorian Literature|3|T
            3-1|ENG 3103|Shakespeare|3|T|ENG 2101
            3-1|ENG 3105|American Literature I|3|T
            3-1|ENG 3107|Sociolinguistics|3|T|ENG 1207
            3-1|ENG 3109|Literary Criticism|3|T
            3-1|ENG 3111|Research Methodology|3|T|ENG 2209
            3-2|ENG 3201|Modern Poetry|3|T|ENG 2203
            3-2|ENG 3203|Modern Drama|3|T
            3-2|ENG 3205|The Twentieth Century Novel|3|T|ENG 2201
            3-2|ENG 3207|English Language Teaching Methodology|3|T
            3-2|ENG 3209|South Asian Writing in English|3|T
            3-2|ENG 3211|Psycholinguistics|3|T|ENG 1207
            4-1|ENG 4000|Dissertation|6|P2
            4-1|ENG 4101|Postcolonial Literature|3|T
            4-1|ENG 4103|Literary Theory|3|T|ENG 3109
            4-1|ENG 4105|American Literature II|3|T|ENG 3105
            4-1|ENG 4107|Language Testing and Assessment|3|T|ENG 3207
            4-1|ENG 4109|Translation Studies|3|T
            4-2|ENG 4201|Bangladeshi Literature in English|3|T
            4-2|ENG 4203|World Literature|3|T
            4-2|ENG 4205|Syllabus and Materials Design|3|T|ENG 3207
            4-2|ENG 4299|Comprehensive Viva Voce|3|V
            """)
    };

    /// <summary>The second CSE curriculum: these courses leave it.</summary>
    public static string[] LeavingCse { get; } = ["CHEM 1201", "CSE 4205"];

    /// <summary>And these come in.</summary>
    public static IReadOnlyList<DemoCourse> NewInCse { get; } = Read("""
        1-2|CSE 1205|Introduction to Computer Systems|3|T
        3-2|CSE 3209|Web and Mobile Application Development|2|T|CSE 2101
        4-2|CSE 4209|Natural Language Processing|3|T
        """);

    /// <summary>The program outcomes that every program of the demo university shares (title and description).</summary>
    public static (string Title, string Description)[] ProgramOutcomes { get; } =
    [
        ("Knowledge", "Apply the knowledge of the discipline to practical and complex problems."),
        ("Problem analysis", "Identify, formulate and analyse problems with the help of the literature."),
        ("Design of solutions", "Design solutions that meet needs with regard to public health, safety, culture and environment."),
        ("Investigation", "Plan research, interpret data and reach valid conclusions."),
        ("Use of modern tools", "Choose and use modern methods and tools, and know their limits."),
        ("Ethics", "Follow professional ethics and the norms of practice."),
        ("Teamwork and communication", "Work as a member or leader of a team, and communicate in speech and writing."),
        ("Lifelong learning", "Recognise the need for independent learning and prepare for it.")
    ];

    public static string[] ObjectivesOf(string department) =>
    [
        $"Graduates will work successfully in {Field(department)} at home and abroad.",
        "Graduates will take part in higher studies, research and continuous professional development.",
        "Graduates will serve society with integrity, leadership and responsibility for the environment."
    ];

    /// <summary>Course outcomes: course | text | number of the program outcome : strength.</summary>
    public static IReadOnlyDictionary<string, string[]> CourseOutcomes { get; } = new Dictionary<string, string[]>
    {
        ["CSE"] =
        [
            "CSE 1101|Explain variables, control flow, functions and arrays in C.|1:3",
            "CSE 1101|Write and test programs that solve everyday problems.|2:2,5:2",
            "CSE 2101|Compare lists, stacks, queues, trees and graphs for a given task.|1:3,2:2",
            "CSE 2101|Implement a suitable data structure and measure its cost.|3:2,5:1",
            "CSE 3101|Design a normalised relational database from written requirements.|2:2,3:3",
            "CSE 3101|Write SQL queries and transactions for a real application.|5:3"
        ],
        ["BBA"] =
        [
            "ACC 1101|Prepare journal, ledger and trial balance of a small business.|1:3",
            "ACC 1101|Read the financial statements of a Bangladeshi company.|2:2",
            "MKT 1201|Explain the marketing mix with examples from the local market.|1:2,7:1"
        ],
        ["CIVIL"] =
        [
            "CE 1101|Draw free-body diagrams and solve the equilibrium of rigid bodies.|1:3,2:2",
            "CE 1101|Work out the forces in simple trusses and frames.|2:3",
            "CE 1201|Plan and carry out a levelling and traverse survey of a site.|4:2,5:2,7:2"
        ],
        ["ENG"] =
        [
            "ENG 1101|Identify metre, imagery and form in short poems.|1:3",
            "ENG 1103|Write clear paragraphs and short essays on familiar topics.|7:3",
            "ENG 1103|Summarise and discuss a newspaper article.|2:2,7:2"
        ]
    };

    private static string Field(string department) => department switch
    {
        "CSE" => "software and information technology",
        "BBA" => "business, banking and public service",
        "CIVIL" => "the planning, design and construction of infrastructure",
        _ => "teaching, media, publishing and public service"
    };

    private static IReadOnlyList<DemoCourse> Read(string lines) =>
    [
        .. lines.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(line =>
        {
            var part = line.Split('|');
            var type = part[4] switch
            {
                "T" => "Theory", "S" => "Sessional", "P2" => "ProjectThesis", "I" => "Internship", "V" => "VivaVoce",
                _ => throw new FormatException($"Unknown course type in \"{line}\".")
            };
            return new DemoCourse(part[0][0] - '0', part[0][2] - '0', part[1], part[2], decimal.Parse(part[3], CultureInfo.InvariantCulture), type,
                part[4] == "P2" ? 2 : 1, part.Length > 5 ? part[5].Split(", ") : []);
        })
    ];
}
