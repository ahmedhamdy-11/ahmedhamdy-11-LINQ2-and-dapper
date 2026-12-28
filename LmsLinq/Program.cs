using LmsLinq.Data;
using LmsLinq.Models;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);

// Q01
var readyCourses = db.CourseList
    .Where(course => course.Code.StartsWith("AI")
        && course.IsActive
        && course.CreditHours >= 3)
    .Select(course => new
    {
        CourseCode = course.Code,
        CourseTitle = course.Title,
        CreditHours = course.CreditHours,
        PublishedModules = course.Modules.Count(module => module.IsPublished)
    })
    .Where(course => course.PublishedModules > 0)
    .OrderByDescending(course => course.CreditHours)
    .ThenBy(course => course.CourseTitle);

Console.WriteLine("\n========== Q01 ==========");
foreach (var course in readyCourses)

{
    Console.WriteLine(
        $"{course.CourseCode} | {course.CourseTitle} | {course.CreditHours} | {course.PublishedModules}");
}

// Q02
var instructorStats = db.DepartmentList
    .Where(department => department.Code == "CS")
    .SelectMany(
        department => department.Courses,
        (department, course) => new { department, course })
    .SelectMany(
        departmentCourse => departmentCourse.course.Sections
            .Where(section => section.Term.TermCode == "2026-SPRING"),
        (departmentCourse, section) => new
        {
            departmentCourse.course,
            section
        })
    .SelectMany(
        courseSection => courseSection.section.Instructors,
        (courseSection, sectionInstructor) => new
        {
            sectionInstructor.Instructor,
            courseSection.course,
            courseSection.section
        })
    .GroupBy(item => item.Instructor)
    .Select(instructorGroup => new
    {
        Instructor = instructorGroup.Key,
        Sections = instructorGroup
            .Select(item => item.section.Id)
            .Distinct()
            .Count(),
        DifferentCourses = instructorGroup
            .Select(item => item.course.Id)
            .Distinct()
            .Count()
    })
    .OrderByDescending(item => item.Sections);

Console.WriteLine("\n========== Q02 ==========");
foreach (var item in instructorStats)
{
    Console.WriteLine(
        $"{item.Instructor.User.FirstName} {item.Instructor.User.LastName} | " +
        $"{item.Instructor.AcademicTitle} | " +
        $"{item.Sections} | {item.DifferentCourses}");
}

// Q03
var departmentStats = db.EnrollmentList
    .Where(enrollment => enrollment.FinalScore.HasValue)
    .GroupBy(enrollment => new
    {
        Term = enrollment.Section.Term,
        Department = enrollment.Section.Course.Department
    })
    .Select(group => new
    {
        Term = group.Key.Term,
        Department = group.Key.Department,
        Graded = group.Count(),
        AverageScore = group.Average(enrollment => enrollment.FinalScore!.Value)
    })
    .Where(item => item.Graded >= 50)
    .OrderBy(item => item.Term.TermCode)
    .ThenByDescending(item => item.AverageScore);

Console.WriteLine("\n========== Q03 ==========");
foreach (var item in departmentStats)
{
    Console.WriteLine(
        $"{item.Term.TermCode} | {item.Department.Code} | " +
        $"{item.Graded} | {item.AverageScore:F2}");
}

// Q04
var studentDebts = db.InvoiceList
    .AggregateBy(
        invoice => invoice.Student,
        (Owed: 0m, Invoices: 0),
        (total, invoice) => (
            Owed: total.Owed + invoice.TotalAmount - invoice.PaidAmount,
            Invoices: total.Invoices + 1
        ))
    .Where(result => result.Value.Owed > 15000)
    .OrderByDescending(result => result.Value.Owed);

Console.WriteLine("\n========== Q04 ==========");
foreach (var result in studentDebts)
{
    Console.WriteLine(
        $"{result.Key.StudentNumber} | " +
        $"{result.Key.User.FirstName} {result.Key.User.LastName} | " +
        $"{result.Value.Invoices} | " +
        $"{result.Value.Owed:N0}");
}


// Q05
var refundCandidates = db.InvoiceList
    .Where(invoice => invoice.Term.TermCode == "2026-SPRING")
    .Where(invoice => !db.EnrollmentList.Any(enrollment =>
        enrollment.StudentId == invoice.StudentId
        && enrollment.Section.Term.TermCode == "2026-SPRING"
        && enrollment.EnrollmentStatus.Code == "ENROLLED" ))
    .OrderByDescending(invoice => invoice.PaidAmount);

Console.WriteLine("\n========== Q05 ==========");
foreach (var invoice in refundCandidates)
{
    Console.WriteLine(
        $"{invoice.InvoiceNumber} | " +
        $"{invoice.Student.StudentNumber} | " +
        $"{invoice.TotalAmount:N0} | " +
        $"{invoice.PaidAmount:N0}");
}


// Q06
var termStats = db.AcademicTermList
    .LeftJoin(
        db.InvoiceList,
        term => term.Id,
        invoice => invoice.TermId,
        (term, invoice) => new
        {
            Term = term,
            Invoice = invoice
        })
    .GroupBy(item => item.Term)
    .Select(group => new
    {
        Term = group.Key,
        Invoices = group.Count(item => item.Invoice != null),
        Billed = group.Sum(item =>
            item.Invoice == null ? 0m : item.Invoice.TotalAmount),
        Collected = group.Sum(item =>
            item.Invoice == null ? 0m : item.Invoice.PaidAmount)
    })
    .OrderBy(item => item.Term.TermCode);

Console.WriteLine("\n========== Q06 ==========");
foreach (var item in termStats)
{
    Console.WriteLine(
        $"{item.Term.TermCode} | " +
        $"{item.Invoices} | " +
        $"{item.Billed:N0} | " +
        $"{item.Collected:N0}");
}


// Q07
var successfulSections = db.SectionList
    .Select(section => new
    {
        Section = section,
        CompletedEnrollments = section.Enrollments
            .Where(enrollment => enrollment.EnrollmentStatus.Code == "COMPLETED")
    })
    .Where(item => item.CompletedEnrollments.Count() >= 10
        && item.CompletedEnrollments.All(enrollment =>
            enrollment.FinalScore >= item.Section.Course.PassingScore))
    .Select(item => new
    {
        Section = item.Section,
        Term = item.Section.Term,
        CompletedStudents = item.CompletedEnrollments.Count(),
        LowestScore = item.CompletedEnrollments.Min(enrollment =>
            enrollment.FinalScore!.Value)
    })
    .OrderBy(item => item.LowestScore);

Console.WriteLine("\n========== Q07 ==========");
foreach (var item in successfulSections)
{
    Console.WriteLine(
        $"{item.Section.SectionCode} | " +
        $"{item.Term.TermCode} | " +
        $"{item.CompletedStudents} | " +
        $"{item.LowestScore:F2}");
}


// Q08
var passedAfterFailure = db.EnrollmentList
    .Where(failedEnrollment => failedEnrollment.FinalGrade == "F")
    .SelectMany(
        failedEnrollment => db.EnrollmentList
            .Where(passedEnrollment =>
                passedEnrollment.StudentId == failedEnrollment.StudentId
                && passedEnrollment.Section.CourseId == failedEnrollment.Section.CourseId
                && passedEnrollment.Section.Term.StartDate > failedEnrollment.Section.Term.StartDate
                && passedEnrollment.FinalScore >= passedEnrollment.Section.Course.PassingScore),
        (failedEnrollment, passedEnrollment) => new
        {
            Student = failedEnrollment.Student,
            Course = failedEnrollment.Section.Course,
            FailedIn = failedEnrollment.Section.Term,
            PassedIn = passedEnrollment.Section.Term,
            PassingScore = passedEnrollment.FinalScore
        })
    .OrderBy(item => item.Student.StudentNumber)
    .ThenBy(item => item.Course.Code);

Console.WriteLine("\n========== Q08 ==========");
foreach (var item in passedAfterFailure)
{
    Console.WriteLine(
        $"{item.Student.StudentNumber} | " +
        $"{item.Course.Code} | " +
        $"{item.FailedIn.TermCode} | " +
        $"{item.PassedIn.TermCode} | " +
        $"{item.PassingScore:F2}");
}



// Q09
var student = db.StudentList
    .First(student => student.StudentNumber == "S202000001");

var activeProgram = db.ProgramMembershipList
    .First(membership =>
        membership.StudentId == student.Id
        && membership.IsActive);

var completedCourseIds = db.EnrollmentList
    .Where(enrollment =>
        enrollment.StudentId == student.Id
        && enrollment.EnrollmentStatus.Code == "COMPLETED")
    .Select(enrollment => enrollment.Section.CourseId);

var remainingCourses = activeProgram.Program.ProgramCourses
    .Where(programCourse => programCourse.IsRequired)
    .ExceptBy(
        completedCourseIds,
        programCourse => programCourse.CourseId)
    .OrderBy(programCourse => programCourse.RecommendedTerm)
    .ThenBy(programCourse => programCourse.Course.Code);

Console.WriteLine("\n========== Q09 ==========");
foreach (var programCourse in remainingCourses)
{
    Console.WriteLine(
        $"{programCourse.RecommendedTerm} | " +
        $"{programCourse.Course.Code} | " +
        $"{programCourse.Course.Title}");
}


// Q10
var busiestSection = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .OrderByDescending(section => section.Enrollments.Count(enrollment =>
        enrollment.EnrollmentStatus.Code == "ENROLLED"))
    .First();

var instructorEmails = busiestSection.Instructors
    .Select(sectionInstructor => new
    {
        Role = "Instructor",
        Email = sectionInstructor.Instructor.User.Email
    });

var studentEmails = busiestSection.Enrollments
    .Where(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED")
    .Select(enrollment => new
    {
        Role = "Student",
        Email = enrollment.Student.User.Email
    });

var allEmails = instructorEmails
    .UnionBy(studentEmails, person => person.Email);

Console.WriteLine("\n========== Q10 ==========");
foreach (var person in allEmails)
{
    Console.WriteLine(
        $"{busiestSection.SectionCode} | {person.Role} | {person.Email}");
}

// Q11
var passedEnrollments = db.EnrollmentList
    .Where(enrollment => enrollment.FinalScore.HasValue)
    .ToLookup(enrollment =>
        (enrollment.StudentId, enrollment.Section.CourseId));

var missingPrerequisites = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Section.Term.TermCode == "2026-SPRING"
        && enrollment.Section.Course.Department.Code == "CS")
    .SelectMany(
        enrollment => enrollment.Section.Course.Prerequisites,
        (enrollment, prerequisite) => new
        {
            Enrollment = enrollment,
            Prerequisite = prerequisite
        })
    .Where(item => !passedEnrollments[
        (item.Enrollment.StudentId, item.Prerequisite.PrerequisiteCourseId)]
        .Any(previousEnrollment =>
            previousEnrollment.Section.Term.StartDate
                < item.Enrollment.Section.Term.StartDate
            && previousEnrollment.FinalScore
                >= item.Prerequisite.MinimumGradePercent))
    .OrderBy(item => item.Enrollment.Student.StudentNumber)
    .ThenBy(item => item.Enrollment.Section.Course.Code);

Console.WriteLine("\n========== Q11 ==========");
foreach (var item in missingPrerequisites)
{
    Console.WriteLine(
        $"{item.Enrollment.Student.StudentNumber} | " +
        $"{item.Enrollment.Section.Course.Code} | " +
        $"{item.Prerequisite.PrerequisiteCourse.Code} | " +
        $"{item.Prerequisite.MinimumGradePercent}");
}


// Q12
var sectionDictionary = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .ToDictionary(
        section => section.Id,
        section => new
        {
            Section = section,
            Enrolled = section.Enrollments.Count(enrollment =>
                enrollment.EnrollmentStatus.CountsTowardCapacity)
        });

var overCapacitySections = sectionDictionary.Values
    .Where(item => item.Enrolled > item.Section.Capacity)
    .Select(item => new
    {
        item.Section,
        item.Enrolled,
        OverBy = item.Enrolled - item.Section.Capacity
    })
    .OrderByDescending(item => item.OverBy);

Console.WriteLine("\n========== Q12 ==========");
foreach (var item in overCapacitySections)
{
    Console.WriteLine(
        $"{item.Section.SectionCode} | " +
        $"{item.Section.Course.Code} | " +
        $"{item.Section.Capacity} | " +
        $"{item.Enrolled} | " +
        $"{item.OverBy}");
}


// Q13
var gradeCounts = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Section.Term.TermCode == "2025-SPRING"
        && enrollment.Section.Course.Department.Code == "CS"
        && enrollment.FinalGrade != null)
    .CountBy(enrollment => enrollment.FinalGrade!);

var totalStudents = gradeCounts.Sum(grade => grade.Value);

Console.WriteLine("\n========== Q13 ==========");
foreach (var grade in gradeCounts.OrderBy(grade => grade.Key))
{
    var percentage = grade.Value * 100m / totalStudents;

    Console.WriteLine(
        $"{grade.Key} | {grade.Value} | {percentage:F1}%");
}


// Q14
var programPaths = db.ProgramList
    .Where(program => program.IsActive)
    .Select(program => new
    {
        ProgramCode = program.Code,
        StudyPath = program.ProgramCourses
            .Where(programCourse => programCourse.IsRequired)
            .OrderBy(programCourse => programCourse.RecommendedTerm)
            .ThenBy(programCourse => programCourse.Course.Code)
            .Take(5)
            .Select(programCourse => programCourse.Course.Code)
            .Aggregate(
                "",
                (path, courseCode) => string.IsNullOrEmpty(path)
                    ? courseCode
                    : $"{path}  -> {courseCode}")
    });

Console.WriteLine("\n========== Q14 ==========");
foreach (var program in programPaths)
{
    Console.WriteLine($"{program.ProgramCode} | {program.StudyPath}");
}


// Q15
var courseSections = db.SectionList
    .Where(section =>
        section.Term.TermCode == "2026-SPRING"
        && section.Course.Department.Code == "CS")
    .Select(section => new
    {
        Section = section,
        Students = section.Enrollments.Count(enrollment =>
            enrollment.EnrollmentStatus.Code == "ENROLLED")
    })
    .GroupBy(item => item.Section.Course);

var sectionStats = courseSections
    .Where(courseGroup => courseGroup.Count() > 1)
    .Select(courseGroup => new
    {
        CourseCode = courseGroup.Key.Code,
        Busiest = courseGroup.MaxBy(item => item.Students)!,
        Quietest = courseGroup.MinBy(item => item.Students)!
    });

Console.WriteLine("\n========== Q15 ==========");
foreach (var item in sectionStats)
{
    Console.WriteLine(
        $"{item.CourseCode} | " +
        $"{item.Busiest.Section.SectionCode} | " +
        $"{item.Busiest.Students} | " +
        $"{item.Quietest.Section.SectionCode} | " +
        $"{item.Quietest.Students}");
}


// Q16
var examStudents = db.SectionList
    .Where(section =>
        section.Course.Code == "CS101"
        && section.Term.TermCode == "2026-SPRING")
    .SelectMany(section => section.Enrollments)
    .Where(enrollment =>
        enrollment.EnrollmentStatus.Code == "ENROLLED")
    .Select(enrollment => enrollment.Student)
    .OrderBy(student => student.User.LastName)
    .ThenBy(student => student.User.FirstName)
    .ToList();

var halls = examStudents.Chunk(40);

var hallNumber = 1;

Console.WriteLine("\n========== Q16 ==========");
foreach (var hall in halls)
{
    Console.WriteLine(
        $"Hall {hallNumber} | {hall.Length} | " +
        $"{hall.First().StudentNumber} | " +
        $"{hall.Last().StudentNumber}");

    hallNumber++;
}

// Q17
var rankedStudents = db.StudentList
    .OrderByDescending(student => student.CurrentGpa)
    .ThenBy(student => student.StudentNumber)
    .Index()
    .Select(item => new
    {
        Rank = item.Index + 1,
        Student = item.Item
    });

Console.WriteLine("\n========== Q17 ==========");

foreach (var item in rankedStudents.Skip(20).Take(10))
{
    Console.WriteLine(
        $"{item.Rank} | " +
        $"{item.Student.StudentNumber} | " +
        $"{item.Student.User.FirstName} {item.Student.User.LastName} | " +
        $"{item.Student.CurrentGpa:F2}");
}

var rank100 = rankedStudents.ElementAtOrDefault(99);
if (rank100 != null)
{
    Console.WriteLine(
        $"{rank100.Rank} | " +
        $"{rank100.Student.StudentNumber} | " +
        $"{rank100.Student.User.FirstName} {rank100.Student.User.LastName} | " +
        $"{rank100.Student.CurrentGpa:F2}");
}


// Q18
var mostGradedCourse = db.EnrollmentList
    .Where(enrollment => enrollment.FinalScore.HasValue)
    .GroupBy(enrollment => enrollment.Section.Course)
    .OrderByDescending(courseGroup => courseGroup.Count())
    .First()
    .Key;

var courseTermAverages = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Section.CourseId == mostGradedCourse.Id
        && enrollment.FinalScore.HasValue)
    .GroupBy(enrollment => enrollment.Section.Term)
    .Select(termGroup => new
    {
        Term = termGroup.Key,
        AverageScore = termGroup.Average(enrollment =>
            enrollment.FinalScore!.Value)
    })
    .OrderBy(item => item.Term.StartDate)
    .TakeLast(5)
    .ToList();

var termChanges = courseTermAverages
    .Zip(
        courseTermAverages.Skip(1),
        (previous, current) => new
        {
            Term = current.Term,
            AverageScore = current.AverageScore,
            Change = current.AverageScore - previous.AverageScore
        });

Console.WriteLine("\n========== Q18 ==========");
foreach (var item in termChanges)
{
    Console.WriteLine(
        $"{mostGradedCourse.Code} | " +
        $"{item.Term.TermCode} | " +
        $"{item.AverageScore:F2} | " +
        $"{item.Change:+0.00;-0.00;0.00}");
}

// Q19
var mobileWalletStudentIds = db.PaymentList
    .Where(payment => payment.PaymentMethod.Code == "WALLET")
    .Select(payment => payment.Invoice.StudentId)
    .ToHashSet();

var studentsWithOpenInvoices = db.InvoiceList
    .Where(invoice =>
        mobileWalletStudentIds.Contains(invoice.StudentId)
        && invoice.TotalAmount > invoice.PaidAmount)
    .GroupBy(invoice => invoice.Student)
    .Select(studentGroup => new
    {
        StudentNumber = studentGroup.Key.StudentNumber,
        StudentName = studentGroup.Key.User.FirstName + " " +
                      studentGroup.Key.User.LastName,
        OpenInvoices = studentGroup.Count(),
        Remaining = studentGroup.Sum(invoice =>
            invoice.TotalAmount - invoice.PaidAmount)
    })
    .OrderByDescending(student => student.Remaining);

Console.WriteLine("\n========== Q19 ==========");

foreach (var st in studentsWithOpenInvoices)
{
    Console.WriteLine(
        $"{st.StudentNumber} | " +
        $"{st.StudentName} | " +
        $"{st.OpenInvoices} | " +
        $"{st.Remaining:N0}");
}


// Q20
var latestEnrollments = db.EnrollmentList
    .OrderByDescending(enrollment => enrollment.EnrolledAtUtc)
    .DistinctBy(enrollment => enrollment.StudentId)
    .Where(enrollment =>
        enrollment.EnrollmentStatus.Code == "DROPPED"
        || enrollment.EnrollmentStatus.Code == "WITHDRAWN");

Console.WriteLine("\n========== Q20 ==========");
foreach (var enrollment in latestEnrollments)
{
    Console.WriteLine(
        $"{enrollment.Student.StudentNumber} | " +
        $"{enrollment.Section.Course.Code} | " +
        $"{enrollment.EnrollmentStatus.Name} | " +
        $"{enrollment.EnrolledAtUtc:yyyy-MM-dd}");
}


// Q21
var attendanceStats = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Section.Term.TermCode == "2026-SPRING")
    .Select(enrollment => new
    {
        Enrollment = enrollment,
        Sessions = enrollment.AttendanceRecords.Count(),
        Absences = enrollment.AttendanceRecords.Count(record =>
            !record.AttendanceStatus.CountsAsPresent)
    })
    .Where(item =>
        item.Sessions >= 6
        && item.Absences * 100m / item.Sessions > 25)
    .OrderByDescending(item =>
        item.Absences * 100m / item.Sessions)
    .ThenBy(item => item.Enrollment.Student.StudentNumber);

Console.WriteLine("\n========== Q21 ==========");
foreach (var item in attendanceStats)
{
    Console.WriteLine(
        $"{item.Enrollment.Student.StudentNumber} | " +
        $"{item.Enrollment.Section.SectionCode} | " +
        $"{item.Sessions} | " +
        $"{item.Absences} | " +
        $"{item.Absences * 100m / item.Sessions:F0}%");
}



// Q22
var questionStats = db.AttemptAnswerList
    .Where(answer =>
        answer.SelectedChoiceId.HasValue
        && answer.Question.QuestionType == 1)
    .GroupBy(answer => answer.Question)
    .Select(questionGroup => new
    {
        Question = questionGroup.Key,
        Answers = questionGroup.Count(),
        Correct = questionGroup.Count(answer =>
            answer.SelectedChoice.IsCorrect)
    })
    .Where(item => item.Answers >= 50)
    .Select(item => new
    {
        item.Question,
        item.Answers,
        item.Correct,
        CorrectPercentage = item.Correct * 100m / item.Answers
    })
    .OrderBy(item => item.CorrectPercentage)
    .Take(10);

Console.WriteLine("\n========== Q22 ==========");
foreach (var item in questionStats)
{
    Console.WriteLine(
        $"{item.Question.Id} | " +
        $"{item.Question.Prompt[..Math.Min(30, item.Question.Prompt.Length)]} | " +
        $"{item.Answers} | " +
        $"{item.CorrectPercentage:F1}%");
}



// Q23
var instructorWorkload = db.SectionInstructorList
    .Where(sectionInstructor =>
        sectionInstructor.Section.Term.TermCode == "2026-SPRING")
    .GroupBy(sectionInstructor => sectionInstructor.Instructor)
    .Select(instructorGroup => new
    {
        Instructor = instructorGroup.Key,
        Sections = instructorGroup
            .Select(item => item.Section)
            .DistinctBy(section => section.Id)
            .ToList()
    })
    .Select(item => new
    {
        item.Instructor,
        CreditHours = item.Sections.Sum(section =>
            section.Course.CreditHours),
        SectionCount = item.Sections.Count,
        Students = item.Sections
            .SelectMany(section => section.Enrollments)
            .Where(enrollment =>
                enrollment.EnrollmentStatus.Code == "ENROLLED")
            .Select(enrollment => enrollment.StudentId)
            .Distinct()
            .Count()
    })
    .Where(item => item.CreditHours > 12)
    .OrderByDescending(item => item.CreditHours);

Console.WriteLine("\n========== Q23 ==========");
foreach (var item in instructorWorkload)
{
    Console.WriteLine(
        $"{item.Instructor.EmployeeNumber} | " +
        $"{item.Instructor.User.FirstName} {item.Instructor.User.LastName} | " +
        $"{item.CreditHours} | " +
        $"{item.SectionCount} | " +
        $"{item.Students}");
}



// Q24
var paymentsByMonth = db.PaymentList
    .Where(payment =>
        payment.PaidAtUtc.HasValue
        && payment.PaidAtUtc.Value.Year == 2025)
    .ToLookup(payment => payment.PaidAtUtc!.Value.Month);

decimal runningTotal = 0;

Console.WriteLine("\n========== Q24 ==========");
foreach (var month in Enumerable.Range(1, 12))
{
    var collected = paymentsByMonth[month]
        .Sum(payment => payment.Amount);

    runningTotal += collected;

    var monthName = new DateTime(2025, month, 1)
        .ToString("MMM", System.Globalization.CultureInfo.InvariantCulture);

    Console.WriteLine(
        $"{monthName} | {collected:N0} | {runningTotal:N0}");
}


// Q25
var successfulStudents = db.ProgramMembershipList
    .Where(membership => membership.IsActive)
    .Select(membership => new
    {
        Membership = membership,
        FirstTermCourses = membership.Program.ProgramCourses
            .Where(programCourse =>
                programCourse.IsRequired
                && programCourse.RecommendedTerm == 1)
            .ToList()
    })
    .Where(item =>
        item.FirstTermCourses.Any()
        && item.FirstTermCourses.All(programCourse =>
            db.EnrollmentList.Any(enrollment =>
                enrollment.StudentId == item.Membership.StudentId
                && enrollment.Section.CourseId == programCourse.CourseId
                && enrollment.FinalScore.HasValue
                && enrollment.FinalScore.Value >=
                   programCourse.Course.PassingScore)))
    .OrderBy(item => item.Membership.Program.Code)
    .ThenBy(item => item.Membership.Student.StudentNumber);

Console.WriteLine("\n========== Q25 ==========");
foreach (var item in successfulStudents)
{
    Console.WriteLine(
        $"{item.Membership.Program.Code} | " +
        $"{item.Membership.Student.StudentNumber} | " +
        $"{item.Membership.Student.User.FirstName} " +
        $"{item.Membership.Student.User.LastName} | " +
        $"{item.FirstTermCourses.Count}");
}