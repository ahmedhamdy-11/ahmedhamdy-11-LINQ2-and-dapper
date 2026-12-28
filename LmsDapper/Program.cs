using ClosedXML.Excel;
using Dapper;
using LmsDapper;
using LmsDapper.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using RepoDb.SqlServer;
using System.Data;
using System.Globalization;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json")
    .Build();

var connectionString = configuration
    .GetConnectionString("DefaultConnection");

using var connection = new SqlConnection(connectionString);

StudentBulkUpdater.Initialize();

await connection.OpenAsync();

Console.WriteLine("Database Connected Successfully!");


// D01

var sql = """
    SELECT
        c.Code,
        c.Title,
        c.CreditHours,
        d.Name AS DepartmentName
    FROM academic.Courses c
    INNER JOIN academic.Departments d
        ON c.DepartmentId = d.Id
    WHERE
        (@DepartmentCode IS NULL OR d.Code = @DepartmentCode)
        AND (@Title IS NULL OR c.Title LIKE '%' + @Title + '%')
        AND (@MinHours IS NULL OR c.CreditHours >= @MinHours)
    ORDER BY c.Title
    OFFSET @Offset ROWS
    FETCH NEXT @PageSize ROWS ONLY;
    """;

var parameters = new DynamicParameters();

parameters.Add("DepartmentCode", "CS");
parameters.Add("Title", "data");
parameters.Add("MinHours", 3);
parameters.Add("Offset", 0);
parameters.Add("PageSize", 10);

var courses = await connection.QueryAsync<CourseRow>(
    sql,
    parameters
);

Console.WriteLine("\n-------- D01 PAGE 1 --------");

foreach (var course in courses)
{
    Console.WriteLine(
        $"{course.Code} | {course.Title} | {course.CreditHours} | {course.DepartmentName}"
    );
}


// D01 - Page 2

var page2Parameters = new DynamicParameters();

page2Parameters.Add("DepartmentCode", null);
page2Parameters.Add("Title", null);
page2Parameters.Add("MinHours", null);
page2Parameters.Add("Offset", 10);
page2Parameters.Add("PageSize", 10);

var page2Courses = await connection.QueryAsync<CourseRow>(
    sql,
    page2Parameters
);

Console.WriteLine("\n-------- D01 PAGE 2 --------");

foreach (var course in page2Courses)
{
    Console.WriteLine(
        $"{course.Code} | {course.Title} | {course.CreditHours} | {course.DepartmentName}"
    );
}


// D02 - Existing Email

var loginSql = """
    SELECT
        Id,
        FirstName,
        Status
    FROM [identity].Users
    WHERE Email = @Email
      AND IsDeleted = 0;
    """;

var loginParameters = new DynamicParameters();
loginParameters.Add("Email", "it.admin@northbridge.edu");

var user = await connection.QuerySingleOrDefaultAsync<LoginUser>(
    loginSql,
    loginParameters
);

Console.WriteLine("\n-------- LOGIN SCREEN --------");

if (user is null)
{
    Console.WriteLine("Wrong email or password.");
}
else
{
    Console.WriteLine($"Welcome {user.FirstName}");
}


// D02 - Wrong Email

loginParameters = new DynamicParameters();
loginParameters.Add("Email", "ghost@simulation.academy");

user = await connection.QuerySingleOrDefaultAsync<LoginUser>(
    loginSql,
    loginParameters
);

if (user is null)
{
    Console.WriteLine("Wrong email or password.");
}
else
{
    Console.WriteLine($"Welcome {user.FirstName}");
}


// D03

var checkSql = """
    SELECT Id
    FROM academic.Courses
    WHERE Code = @Code;
    """;

var courseId = await connection.QueryFirstOrDefaultAsync<int?>(
    checkSql,
    new { Code = "CS999" }
);

Console.WriteLine("\n-------- REGISTRAR --------");

if (courseId.HasValue)
{
    Console.WriteLine($"Course already exists. Id: {courseId}");
}
else
{
    var insertSql = """
        INSERT INTO academic.Courses
            (DepartmentId, Code, Title, CreditHours, IsActive, CreatedAtUtc)
        OUTPUT INSERTED.Id
        VALUES
            (
                (SELECT Id FROM academic.Departments WHERE Code = @DepartmentCode),
                @Code,
                @Title,
                @CreditHours,
                1,
                SYSUTCDATETIME()
            );
        """;

    courseId = await connection.ExecuteScalarAsync<int>(
        insertSql,
        new
        {
            DepartmentCode = "CS",
            Code = "CS999",
            Title = "Cloud Security",
            CreditHours = 3
        }
    );

    Console.WriteLine($"Course created. Id: {courseId}");
}


// D04

var termSql = """
    SELECT TOP 1
        Id,
        AcademicYear,
        TermCode,
        Name,
        StartDate,
        EndDate,
        RegistrationStartDate,
        RegistrationEndDate,
        Status
    FROM delivery.AcademicTerms
    WHERE Status = 1
    ORDER BY StartDate DESC;
    """;

var currentTerm = await connection.QueryFirstAsync<AcademicTerm>(
    termSql
);

Console.WriteLine("\n-------- STUDENT APP --------");
Console.WriteLine("Current Academic Term");
Console.WriteLine($"Code: {currentTerm.TermCode}");
Console.WriteLine($"Name: {currentTerm.Name}");


// D05

Console.WriteLine("\n-------- DEAN DASHBOARD --------");

// Active Students
Console.WriteLine("Checking Active Students...");

var activeStudents = await connection.ExecuteScalarAsync<int>(
    """
    SELECT COUNT(*)
    FROM [identity].StudentProfiles student
    WHERE EXISTS
    (
        SELECT 1
        FROM [identity].Users userAccount
        WHERE userAccount.Id = student.UserId
          AND userAccount.Status = @ActiveStatus
          AND userAccount.IsDeleted = 0
    );
    """,
    new { ActiveStatus = 1 },
    commandTimeout: 300
);

Console.WriteLine($"Active Students: {activeStudents}");


// Open Sections
Console.WriteLine("Checking Open Sections...");

var openSections = await connection.ExecuteScalarAsync<int>(
    """
    SELECT COUNT(*)
    FROM delivery.Sections section
    WHERE section.TermId = (
        SELECT TOP 1 Id
        FROM delivery.AcademicTerms
        WHERE Status = @TermStatus
        ORDER BY StartDate DESC
    )
    AND section.Status = @OpenStatus;
    """,
    new
    {
        TermStatus = 1,
        OpenStatus = 1
    },
    commandTimeout: 120
);

Console.WriteLine($"Open Sections: {openSections}");


// Unpaid Invoices
Console.WriteLine("Checking Unpaid Invoices...");

var unpaidInvoices = await connection.ExecuteScalarAsync<int>(
    """
    SELECT COUNT(*)
    FROM finance.Invoices
    WHERE TotalAmount > PaidAmount;
    """,
    commandTimeout: 120
);

Console.WriteLine($"Unpaid Invoices: {unpaidInvoices}");


// D06

var overdueSql = """
    SELECT COALESCE(
        SUM(TotalAmount - PaidAmount),
        0
    )
    FROM finance.Invoices
    WHERE DueAtUtc < @CurrentDate
      AND TotalAmount > PaidAmount;
    """;

var overdueAmount = await connection.ExecuteScalarAsync<decimal>(
    overdueSql,
    new
    {
        CurrentDate = DateTime.UtcNow
    }
);

Console.WriteLine("\n-------- CFO --------");
Console.WriteLine("Overdue Amount (EGP)");
Console.WriteLine(overdueAmount);


// D07

long sectionWithAnnouncements = 3983;
long sectionWithoutAnnouncements = 9213;

var announcementSql = """
    SELECT TOP 1
        section.SectionCode,
        announcement.PublishedAtUtc,
        announcement.Title
    FROM communication.Announcements announcement
    INNER JOIN delivery.Sections section
        ON announcement.SectionId = section.Id
    WHERE announcement.SectionId = @SectionId
      AND announcement.PublishedAtUtc IS NOT NULL
    ORDER BY announcement.PublishedAtUtc DESC;
    """;

var announcement = await connection.QueryFirstOrDefaultAsync<SectionAnnouncement>(
    announcementSql,
    new { SectionId = sectionWithAnnouncements }
);

Console.WriteLine("\n-------- STUDENT APP --------");

if (announcement is not null)
{
    Console.WriteLine($"Section: {announcement.SectionCode}");
    Console.WriteLine($"Title: {announcement.Title}");
    Console.WriteLine($"Published At: {announcement.PublishedAtUtc}");
}
else
{
    Console.WriteLine("No published announcements found.");
}

Console.WriteLine("------------------------------");

var noAnnouncement = await connection.QueryFirstOrDefaultAsync<SectionAnnouncement>(
    announcementSql,
    new { SectionId = sectionWithoutAnnouncements }
);

if (noAnnouncement is null)
{
    Console.WriteLine("This section has no published announcements.");
}
else
{
    Console.WriteLine($"Section: {noAnnouncement.SectionCode}");
    Console.WriteLine($"Title: {noAnnouncement.Title}");
}


// D08

var termStatsSql = """
    SELECT
        term.TermCode,
        COUNT(*) AS Enrolled,

        SUM(CASE
            WHEN enrollmentStatus.Code = 'COMPLETED' THEN 1
            ELSE 0
        END) AS Completed,

        SUM(CASE
            WHEN enrollmentStatus.Code = 'FAILED' THEN 1
            ELSE 0
        END) AS Failed,

        AVG(enrollment.FinalScore) AS AverageScore

    FROM delivery.Enrollments enrollment

    INNER JOIN delivery.Sections section
        ON enrollment.SectionId = section.Id

    INNER JOIN academic.Courses course
        ON section.CourseId = course.Id

    INNER JOIN delivery.AcademicTerms term
        ON section.TermId = term.Id

    INNER JOIN ref.EnrollmentStatuses enrollmentStatus
        ON enrollment.EnrollmentStatusId = enrollmentStatus.Id

    WHERE course.Code = @CourseCode

    GROUP BY term.TermCode

    HAVING COUNT(*) >= @MinimumEnrollments

    ORDER BY term.TermCode;
    """;

var termStats = await connection.QueryAsync<TermStats>(
    termStatsSql,
    new
    {
        CourseCode = "CS101",
        MinimumEnrollments = 20
    }
);

Console.WriteLine("\n-------- QUALITY OFFICE --------");

foreach (var term in termStats)
{
    Console.WriteLine($"Term: {term.TermCode}");
    Console.WriteLine($"Enrolled: {term.Enrolled}");
    Console.WriteLine($"Completed: {term.Completed}");
    Console.WriteLine($"Failed: {term.Failed}");
    Console.WriteLine($"Average Score: {term.AverageScore}");
    Console.WriteLine("--------------------------------");
}


// D09

var sectionsSql = """
    SELECT
        section.Id,
        section.SectionCode,
        section.CourseId,

        course.Id,
        course.Code,
        course.Title

    FROM delivery.Sections section

    INNER JOIN academic.Courses course
        ON section.CourseId = course.Id

    WHERE section.TermId = (
        SELECT TOP 1 Id
        FROM delivery.AcademicTerms
        WHERE Status = @TermStatus
        ORDER BY StartDate DESC
    )

    ORDER BY section.SectionCode;
    """;

var sections = await connection.QueryAsync<Section, Course, Section>(
    sectionsSql,
    (section, course) =>
    {
        section.Course = course;
        return section;
    },
    new { TermStatus = 1 },
    splitOn: "Id"
);

Console.WriteLine("\n-------- SCHEDULER --------");

foreach (var section in sections)
{
    Console.WriteLine(
        $"{section.SectionCode} -> {section.Course?.Title}"
    );
}


// D10

var course_Id = await connection.QueryFirstOrDefaultAsync<int?>(
    """
    SELECT Id
    FROM academic.Courses
    WHERE Code = @CourseCode;
    """,
    new { CourseCode = "CS999" }
);

Console.WriteLine("\n-------- COURSE DESIGNER --------");

if (course_Id is null)
{
    Console.WriteLine("Course CS999 was not found.");
}
else
{
    var modules = new[]
    {
        new { CourseId = course_Id.Value, Title = "Introduction", SortOrder = 1 },
        new { CourseId = course_Id.Value, Title = "Threat Models", SortOrder = 2 },
        new { CourseId = course_Id.Value, Title = "Cloud IAM", SortOrder = 3 },
        new { CourseId = course_Id.Value, Title = "Final Project", SortOrder = 4 }
    };

    var insertSqll = """
        INSERT INTO content.CourseModules
            (CourseId, Title, SortOrder, IsPublished)
        VALUES
            (@CourseId, @Title, @SortOrder, 0);
        """;

    var insertedRows = await connection.ExecuteAsync(
        insertSqll,
        modules
    );

    Console.WriteLine($"{insertedRows} Modules Added.");
}


// D11

var retireSql = """
    UPDATE academic.Courses
    SET IsActive = 0
    WHERE Code IN @Codes
      AND IsActive = 1;
    """;

var retiredCourses = await connection.ExecuteAsync(
    retireSql,
    new
    {
        Codes = new[] { "CS999", "OLD101", "OLD102" }
    }
);

Console.WriteLine("\n-------- CATALOG --------");
Console.WriteLine($"Retired Courses: {retiredCourses}");


// D12 - First transaction: Pay 500 EGP

using (var transaction = connection.BeginTransaction())
{
    var invoiceId = await connection.QueryFirstOrDefaultAsync<long?>(
        """
        SELECT TOP 1 Id
        FROM finance.Invoices WITH (UPDLOCK, ROWLOCK)
        WHERE CurrencyCode = @CurrencyCode
          AND TotalAmount > PaidAmount
        ORDER BY IssuedAtUtc, Id;
        """,
        new { CurrencyCode = "EGP" },
        transaction
    );

    Console.WriteLine("\n-------- CASHIER --------");

    if (invoiceId is null)
    {
        transaction.Rollback();
        Console.WriteLine("No unpaid invoice found.");
    }
    else
    {
        var remaining = await connection.QueryFirstAsync<decimal>(
            """
            SELECT TotalAmount - PaidAmount
            FROM finance.Invoices
            WHERE Id = @InvoiceId;
            """,
            new { InvoiceId = invoiceId },
            transaction
        );

        var paymentId = await connection.ExecuteScalarAsync<long>(
            """
            INSERT INTO finance.Payments
                (InvoiceId, PaymentMethodId, Amount,
                 CurrencyCode, PaidAtUtc, CreatedByUserId,
                 Kind, Status)
            OUTPUT INSERTED.Id
            VALUES
                (@InvoiceId, @PaymentMethodId, @Amount,
                 @CurrencyCode, @PaidAtUtc, @CreatedByUserId,
                 @Kind, @Status);
            """,
            new
            {
                InvoiceId = invoiceId,
                PaymentMethodId = 1,
                Amount = 500m,
                CurrencyCode = "EGP",
                PaidAtUtc = DateTime.UtcNow,
                CreatedByUserId = 1,
                Kind = 1,
                Status = 2
            },
            transaction
        );

        var updatedRows = await connection.ExecuteAsync(
            """
            UPDATE finance.Invoices
            SET PaidAmount = PaidAmount + @Amount
            WHERE Id = @InvoiceId
              AND PaidAmount + @Amount <= TotalAmount;
            """,
            new
            {
                InvoiceId = invoiceId,
                Amount = 500m
            },
            transaction
        );

        if (updatedRows == 0)
        {
            transaction.Rollback();
            Console.WriteLine("Payment rolled back.");
        }
        else
        {
            transaction.Commit();

            Console.WriteLine(
                $"Payment {paymentId} recorded, remaining {remaining - 500m} EGP"
            );
        }
    }
}


// D12 - Second transaction: Try to pay more than remaining

using (var transaction = connection.BeginTransaction())
{
    var invoiceId = await connection.QueryFirstAsync<long>(
        """
        SELECT TOP 1 Id
        FROM finance.Invoices
        WHERE Id = @InvoiceId;
        """,
        new { InvoiceId = 715546 },
        transaction
    );

    var remaining = await connection.QueryFirstAsync<decimal>(
        """
        SELECT TotalAmount - PaidAmount
        FROM finance.Invoices
        WHERE Id = @InvoiceId;
        """,
        new { InvoiceId = invoiceId },
        transaction
    );

    var amount = remaining + 1m;

    await connection.ExecuteScalarAsync<long>(
        """
        INSERT INTO finance.Payments
            (InvoiceId, PaymentMethodId, Amount,
             CurrencyCode, PaidAtUtc, CreatedByUserId,
             Kind, Status)
        OUTPUT INSERTED.Id
        VALUES
            (@InvoiceId, @PaymentMethodId, @Amount,
             @CurrencyCode, @PaidAtUtc, @CreatedByUserId,
             @Kind, @Status);
        """,
        new
        {
            InvoiceId = invoiceId,
            PaymentMethodId = 1,
            Amount = amount,
            CurrencyCode = "EGP",
            PaidAtUtc = DateTime.UtcNow,
            CreatedByUserId = 1,
            Kind = 1,
            Status = 2
        },
        transaction
    );

    var updatedRows = await connection.ExecuteAsync(
        """
        UPDATE finance.Invoices
        SET PaidAmount = PaidAmount + @Amount
        WHERE Id = @InvoiceId
          AND PaidAmount + @Amount <= TotalAmount;
        """,
        new
        {
            InvoiceId = invoiceId,
            Amount = amount
        },
        transaction
    );

    if (updatedRows == 0)
    {
        transaction.Rollback();

        Console.WriteLine(
            "Rolled back: payment is more than the remaining amount"
        );
    }
    else
    {
        transaction.Commit();
        Console.WriteLine("Payment recorded.");
    }
}


// B01

var userIds = (await connection.QueryAsync<long>(
    """
    SELECT Id
    FROM [identity].Users
    ORDER BY Id;
    """
)).ToList();

var beforeCount = await connection.ExecuteScalarAsync<int>(
    """
    SELECT COUNT(*)
    FROM operations.AuditLogs
    WHERE ActionCode = @ActionCode;
    """,
    new { ActionCode = "LOGIN" }
);

Console.WriteLine("\n========== B01 - Bulk Insert Audit Logs ==========");
Console.WriteLine($"Before: LOGIN rows: {beforeCount}");
Console.WriteLine($"Users loaded: {userIds.Count}");

var table = new DataTable();

table.Columns.Add("OccurredAtUtc", typeof(DateTime));
table.Columns.Add("ActorUserId", typeof(long));
table.Columns.Add("ActionCode", typeof(string));
table.Columns.Add("EntitySchema", typeof(string));
table.Columns.Add("EntityName", typeof(string));
table.Columns.Add("EntityKey", typeof(string));

var startDate = new DateTime(
    2025, 1, 1, 0, 0, 0, DateTimeKind.Utc
);

for (int i = 0; i < 50000; i++)
{
    long userId = userIds[i % userIds.Count];

    table.Rows.Add(
        startDate.AddMinutes(i),
        userId,
        "LOGIN",
        "identity",
        "Users",
        userId.ToString()
    );
}

Console.WriteLine($"Prepared rows: {table.Rows.Count}");

using (var transaction = connection.BeginTransaction())
{
    using (var bulkCopy = new SqlBulkCopy(
        connection,
        SqlBulkCopyOptions.Default,
        transaction))
    {
        bulkCopy.DestinationTableName = "operations.AuditLogs";
        bulkCopy.BatchSize = 5000;

        bulkCopy.ColumnMappings.Add("OccurredAtUtc", "OccurredAtUtc");
        bulkCopy.ColumnMappings.Add("ActorUserId", "ActorUserId");
        bulkCopy.ColumnMappings.Add("ActionCode", "ActionCode");
        bulkCopy.ColumnMappings.Add("EntitySchema", "EntitySchema");
        bulkCopy.ColumnMappings.Add("EntityName", "EntityName");
        bulkCopy.ColumnMappings.Add("EntityKey", "EntityKey");

        await bulkCopy.WriteToServerAsync(table);
    }

    transaction.Commit();
}

Console.WriteLine("50,000 rows copied in 10 batches");

var afterCount = await connection.ExecuteScalarAsync<int>(
    """
    SELECT COUNT(*)
    FROM operations.AuditLogs
    WHERE ActionCode = @ActionCode;
    """,
    new { ActionCode = "LOGIN" },
    commandTimeout: 120
);

Console.WriteLine($"After: LOGIN rows: {afterCount}");



// B02 - Registrar: Bulk Update Student Profiles

var excelPath = Path.GetFullPath(
    Path.Combine(
        AppContext.BaseDirectory,
        "../../../../LmsLinq/student-updates.xlsx"
    )
);

if (!File.Exists(excelPath))
{
    throw new FileNotFoundException("Excel file not found", excelPath);
}

using var workbook = new XLWorkbook(excelPath);

var worksheet = workbook.Worksheet("Students");
var lastRow = worksheet.LastRowUsed()!.RowNumber();

Console.WriteLine("\n========== B02 - Bulk Update Student Profiles ==========");
Console.WriteLine($"Excel file found: {excelPath}");
Console.WriteLine($"Last row: {lastRow}");


// 1. Load existing student numbers

var existingStudents = (await connection.QueryAsync<string>(
    """
    SELECT StudentNumber
    FROM [identity].StudentProfiles;
    """
))
.ToHashSet(StringComparer.OrdinalIgnoreCase);

Console.WriteLine($"Existing students: {existingStudents.Count}");


// 2. Load current student data

var currentStudents = (await connection.QueryAsync<StudentUpdateRow>(
    """
    SELECT StudentNumber, CurrentGpa, EmergencyContactPhone
    FROM [identity].StudentProfiles;
    """
))
.ToDictionary(
    student => student.StudentNumber,
    StringComparer.OrdinalIgnoreCase
);


// 3. Prepare updates

var updates = new Dictionary<string, StudentUpdateRow>(
    StringComparer.OrdinalIgnoreCase
);

int rejected = 0;
int invalidGpa = 0;
int unknownStudents = 0;
int duplicates = 0;

for (int rowNumber = 2; rowNumber <= lastRow; rowNumber++)
{
    string studentNumber = worksheet.Cell(rowNumber, 1).GetString().Trim();

    if (string.IsNullOrWhiteSpace(studentNumber))
    {
        rejected++;
        continue;
    }

    // Check if student exists

    if (!existingStudents.Contains(studentNumber))
    {
        rejected++;
        unknownStudents++;
        continue;
    }

    // Read GPA

    decimal? gpa = null;

    var gpaCell = worksheet.Cell(rowNumber, 2);

    if (!gpaCell.IsEmpty())
    {
        if (!decimal.TryParse(
            gpaCell.GetString(),
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out decimal parsedGpa))
        {
            if (!gpaCell.TryGetValue<decimal>(out parsedGpa))
            {
                rejected++;
                invalidGpa++;
                continue;
            }
        }

        if (parsedGpa < 0 || parsedGpa > 4)
        {
            rejected++;
            invalidGpa++;
            continue;
        }

        gpa = parsedGpa;
    }

    // Read emergency phone

    string phone = worksheet.Cell(rowNumber, 3).GetString().Trim();

    var currentStudent = currentStudents[studentNumber];

    var update = new StudentUpdateRow
    {
        StudentNumber = studentNumber,

        // Keep current GPA if Excel GPA is empty
        CurrentGpa = gpa ?? currentStudent.CurrentGpa,

        // Empty phone should become NULL
        EmergencyContactPhone = string.IsNullOrWhiteSpace(phone)
            ? null
            : phone
    };

    // Last valid row wins

    if (updates.ContainsKey(studentNumber))
    {
        duplicates++;
    }

    updates[studentNumber] = update;
}


// 4. Convert updates to list

var updateRows = updates.Values.ToList();

Console.WriteLine($"Rows: {lastRow - 1}");
Console.WriteLine($"Rejected: {rejected}");
Console.WriteLine($"Unknown students: {unknownStudents}");
Console.WriteLine($"Invalid GPA: {invalidGpa}");
Console.WriteLine($"Duplicates removed: {duplicates}");
Console.WriteLine($"Sent: {updateRows.Count}");


// 5. Bulk update inside transaction

using (var transaction = connection.BeginTransaction())
{
    try
    {
        var affectedRows = StudentBulkUpdater.UpdateStudents(
                  connection,
                  updateRows,
                  transaction
         );

        transaction.Commit();

        Console.WriteLine($"Updated: {affectedRows}");
    }
    catch
    {
        transaction.Rollback();
        throw;
    }
}