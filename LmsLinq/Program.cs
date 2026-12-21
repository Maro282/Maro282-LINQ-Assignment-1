using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;
using System.Data.Common;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);


// ================== 01 ================= 
// Method Syntax

var admissionFrom = new DateOnly(2025, 1, 1);
var to = new DateOnly(2026, 1, 1);
var loginFrom30Days = DateTime.UtcNow.AddDays(-30);
var result = db.StudentList
    .Where(sp => sp.AdmissionDate >= admissionFrom && sp.AdmissionDate < to)
    .Where(sp => sp.User.LastLoginAtUtc < loginFrom30Days || sp.User.LastLoginAtUtc is null)
    .OrderBy(sp => sp.User.LastLoginAtUtc)
    .Select(sp => new
    {
        sp.StudentNumber,
        sp.User.FirstName,
        sp.User.LastName,
        LastLogin = sp.User.LastLoginAtUtc == null ? "Never" : sp.User.LastLoginAtUtc!.Value.ToString()
    });

// Query Syntax

var querySyntaxResult = from sp in db.StudentList
                        where sp.AdmissionDate >= admissionFrom && sp.AdmissionDate < to
                        where sp.User.LastLoginAtUtc < loginFrom30Days || sp.User.LastLoginAtUtc == null
                        orderby sp.User.LastLoginAtUtc
                        select new
                        {
                            sp.StudentNumber,
                            sp.User.FirstName,
                            sp.User.LastName,
                            LastLogin = sp.User.LastLoginAtUtc == null
                                ? "Never"
                                : sp.User.LastLoginAtUtc.Value.ToString()
                        };

//foreach (var item in result)
//{
//    Console.WriteLine(item);
//}


// ================== 02 ================= 
// Method Syntax

var plan = db.CourseList
    .Where(c => c.Code == "CS101")
    .SelectMany(c => c.Modules)
    .OrderBy(cm => cm.Id)
    .Take(1)
    .SelectMany(cm => cm.Lessons)
    .Select(l => new
    {
        l.Title,
        Time = l.EstimatedMinutes!.Value.ToString() + " min"
    });


var querySyntaxPlan = (from course in db.CourseList
                       where course.Code == "CS101"
                       from module in course.Modules
                       orderby module.Id
                       select module)
           .Take(1)
           .SelectMany(module => module.Lessons)
           .Select(lesson => new
           {
               lesson.Title,
               Time = lesson.EstimatedMinutes!.Value.ToString() + " min"
           });



//foreach (var item in plan)
//{
//    Console.WriteLine(item);
//}


// ================== 03 ================= 

var emptySections = db.SectionList
    .Where(s => s.Term.TermCode == "2026-SPRING" && !s.Enrollments.Any())
    .Select(s => new
    {
        s.Course,
        s.Capacity
    });


//foreach (var item in emptySections)
//{
//    Console.WriteLine(item);
//}

// ================== 04 ================= 

var seniorInstructors = db.DepartmentList
    .Where(d => d.Code == "SE")
    .SelectMany(d => d.Instructors)
    .OrderBy(ip => ip.HireDate)
    .ThenBy(ip => ip.User.FirstName)
    .Take(5)
    .Select(ip => new
    {
        ip.HireDate,
        Name = ip.User.FirstName + " " + ip.User.LastName,
        ip.AcademicTitle
    });

//foreach (var item in seniorInstructors)
//{
//    Console.WriteLine(item);
//}

// ================== 05 ================= 

var week = db.StudentList
    .Where(sp => sp.StudentNumber == "S202500108")
    .SelectMany(sp => sp.Enrollments)
    .Where(e => e.EnrollmentStatus.Code == "ENROLLED" && e.Section.Term.TermCode == "2026-SPRING")
    .Select(e => e.Section)
    .SelectMany(s => s.MeetingSlots)
    .Select(ms => new
    {
        ms.DayCode,
        ms.StartTime,
        ms.Section.Course.Code,
        ms.Section.Course.Title,
        ms.Section.Location
    })
    .OrderBy(response =>
                                    response.DayCode == 'S' ? 1
                                    : response.DayCode == 'M' ? 2
                                    : response.DayCode == 'T' ? 3
                                    : response.DayCode == 'W' ? 4
                                    : response.DayCode == 'R' ? 5
                                    : response.DayCode == 'F' ? 6
                                    : 7)
    .ThenBy(response => response.StartTime)
    .ThenBy(response => response.Location);


//foreach (var item in week)
//{
//    Console.WriteLine(item);
//}


// ================== 06 =================

// note the result contains duplication because of the course code
// may be in many sections with the same instructor

var instructorDashboard = db.SectionInstructorList
    .Where(si => si.Instructor.EmployeeNumber == "EMP-2015-1000"
              && si.Section.Term.TermCode == "2026-SPRING")
    .Select(si => new
    {
        si.Section.Course.Code,
        enrolled = si.Section.Enrollments.Where(e => e.EnrollmentStatus.Code == "ENROLLED").Count(),
        si.Section.Capacity,
        FillRate = si.Section.Enrollments.Count(e => e.EnrollmentStatus.Code == "ENROLLED") * 100 / si.Section.Capacity,
        Waitlist = si.Section.Enrollments.Where(e => e.EnrollmentStatus.Code == "WAITLISTED").Count()
    })
    .OrderByDescending(response => response.FillRate);


//foreach (var item in instructorDashboard)
//{
//    Console.WriteLine(
//        $"{item.Code} {item.enrolled}/{item.Capacity} ({item.FillRate:F0}%) waitlist {item.Waitlist}");
//}


// ================== 07 =================

var paymentReport = db.PaymentList
    .GroupBy(p => p.PaymentMethod.Code)
    .Select(g => new
    {
        PaymentMethod = g.Key,
        Total = g.Sum(p => p.Amount),
        Largest = g.Max(p => p.Amount)
    })
    .OrderByDescending(response => response.Total);


//foreach (var item in paymentReport)
//{
//    Console.WriteLine(
//        $"{item.PaymentMethod} {item.Total} EGP  Largest = {item.Largest}");
//}

// ================== 08 =================

var freeInstructors = db.InstructorList
    .Where(ins => !ins.SectionAssignments.Any(assignment => assignment.Section.Term.TermCode == "2026-SPRING"))
    ;

//foreach (var instructor in freeInstructors)
//{
//    Console.WriteLine(
//        $"{instructor.Department.Code} {instructor.User.FirstName} {instructor.User.LastName}  {instructor.AcademicTitle}");
//}


// ================== 09 =================

var searchBoxResult = db.CourseList
    .Where(c => c.Title.Contains("data", StringComparison.OrdinalIgnoreCase))
    .Cast<object>() // the idea of solution is here
    .Concat(db.ProgramList
               .Where(p => p.Name.Contains("data", StringComparison.OrdinalIgnoreCase))
               )
    .Concat(db.DepartmentList
               .Where(d => d.Name.Contains("data", StringComparison.OrdinalIgnoreCase))
               )
               ;

var coursesList = searchBoxResult.OfType<Course>().ToList();

//Console.WriteLine($"{searchBoxResult.Count()} Results; Courses tab : ");
//foreach (var item in coursesList)
//{
//    Console.WriteLine(
//        $"{item.Code} {item.Title}");
//}


// ================== 10 =================

var freeSections = db.SectionList
    .Where(s => s.Term.TermCode == "2026-SPRING"
    && s.Enrollments.Any(e => e.EnrollmentStatusId == 3) && s.Enrollments.Where(e => e.EnrollmentStatusId == 2).Count() < s.Capacity)
    .Select(s => new
    {
        s.SectionCode,
        Enrolled = s.Enrollments.Count(e => e.EnrollmentStatusId == 2),
        s.Capacity,
        FirstStudentToPromote = s.Enrollments.Where(e => e.EnrollmentStatusId == 3 && !e.Student.User.IsDeleted)
                          .OrderBy(e => e.WaitlistPosition)
                          .Take(1)
                          .Select(e => e.Student.StudentNumber)
                          .FirstOrDefault()

    })
   ;

//foreach (var section in freeSections)
//{
//    Console.WriteLine($" {section.SectionCode} Promote : {section.FirstStudentToPromote}");
//}


// ================== 11 =================

int pageSize = 10;
int pageNumber = 2;

var page2 = db.SectionList
    .Where(s => s.SectionCode == "CS101-T6-S1")
    .SelectMany(s => s.Enrollments)
    .Where(e => e.EnrollmentStatus.Code == "ENROLLED")
    .Select(e => new
    {
        e.Student.User.FirstName,
        e.Student.User.LastName,

    })
    .OrderBy(x => x.LastName)
    .ThenBy(x => x.FirstName)
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize);



//foreach (var element in page2)
//{
//    Console.Write($" {element.LastName}, {element.FirstName} | ");
//}

// ================== 12 =================

var invoiceDetails = db.InvoiceList
    .Where(i => i.InvoiceNumber == "INV-2026-SPRING-S202100014")
    .Select(i => new
    {
        i.InvoiceNumber,
        Items = i.Items,
        i.TotalAmount,
        i.PaidAmount,
        Remaining = i.TotalAmount - i.PaidAmount

    })
    ;


//foreach (var invoice in invoiceDetails)
//{
//    foreach (var item in invoice.Items)
//        Console.WriteLine($"{item.Description}       {item.UnitPrice}");

//    Console.WriteLine($"Total {invoice.TotalAmount}  Paid {invoice.PaidAmount} Remaining {invoice.Remaining}");
//}


// ================== 13 =================

var studentsAweInvoices = db.StudentList
    .Where(sp => sp.Invoices.Any(i => i.TotalAmount > i.PaidAmount))
    .Select(sp => sp.User.Email)
    .Chunk(100);


//foreach (var chunck in studentsAweInvoices)
//{
//    int i = 0;
//    Console.WriteLine("Batch of 100 : ");
//    foreach (var email in chunck)
//        Console.WriteLine($" {i += 1}-  {email}");

//}


// ================== 14 =================


//var studentRecommendation = db.CourseList
//    .Where(c => c.IsActive && c.ProgramCourses.Any( pc => 
//               db.ProgramMembershipList.Any(pm => pm.ProgramId == pc.ProgramId 
//                  && pm.Student.StudentNumber == "S202400059"
//                  && pm.IsActive && ! pm.IsDeleted))
//    && !c.Sections.Any(s => s.Enrollments.Any(e => e.Student.StudentNumber == "S202400059" 
//                                                 && e.FinalScore >= c.PassingScore))
//              &&
//              c.Prerequisites.All(pre => pre.PrerequisiteCourse.Sections.Any(s => s.Enrollments.Any(e =>
//                e.Student.StudentNumber == "S202400059"
//                && e.FinalScore >= p.MinimumGradePercent)))

//    )

//    ;

//foreach (var item in studentRecommendation)
//{
//    Console.WriteLine(item.Section.Course.Code);
//}



// ================== 15 =================


var studentsGpa = db.EnrollmentList
    .Where(e => e.Student.CurrentGpa < 2
             && e.Section.Term.TermCode == "2026-SPRING"
             && e.EnrollmentStatus.Code == "ENROLLED"
             && e.AttendanceRecords.Any(a => a.AttendanceStatus.Code == "ABSENT"))
    .Select(e => new
    {
        e.Student.StudentNumber,
        e.Student.CurrentGpa,
        e.Section.Course.Code

    })
    .OrderBy(x => x.CurrentGpa);

//foreach (var student in studentsGpa)
//{

//    Console.WriteLine($"{student.StudentNumber}  {student.CurrentGpa}  {student.Code} ");

//}


// ================== 16 =================

var awarded = db.EnrollmentList
    .Where(e => e.Section.Term.TermCode == "2026-SPRING"
    && e.EnrollmentStatus.Code == "ENROLLED"
    && e.Section.AttendanceSessions.Any()
    && e.Section.AttendanceSessions.Count() == e.AttendanceRecords.Count(record => record.AttendanceStatus.Code == "PRESENT" && record.MinutesLate == 0))
    .Select(e => new
    {
        e.Student.StudentNumber,
        e.Section.Course.Code,
        NumberOfSessions = e.Section.AttendanceSessions.Count(),
    })
    ;

//foreach (var row in awarded)
//{
//    Console.WriteLine($"{row.StudentNumber} {row.Code} ({row.NumberOfSessions} sessions)");
//}



// ================== 17 =================


var riskStudents = db.EnrollmentList
    .Where(e => e.Student.CurrentGpa < 2
             && e.Section.Term.TermCode == "2026-SPRING"
             && e.EnrollmentStatus.Code == "ENROLLED"
             && e.Student.Invoices.Any(i => i.TotalAmount > i.PaidAmount))
    .Select(e => new
    {
        e.Student.StudentNumber,
        e.Student.CurrentGpa,
        dbet = e.Student.Invoices.Sum(i => (i.TotalAmount - i.PaidAmount))

    })
    .OrderBy(x => x.CurrentGpa)
    .ThenByDescending(x => x.dbet)
    .Distinct() //  ميظهرش اكتر من مرةcourse عشان لو الطالب مسجل في اكتر من 
    .ToList()
    ;


//foreach (var row in riskStudents)
//{
//    Console.WriteLine($"{row.StudentNumber}  GPA : {row.CurrentGpa} Owes {row.dbet} )");
//}



// ================== 18 =================

var hardestCourses = db.EnrollmentList
    .Where(e => e.Section.Term.TermCode == "2025-SPRING"
    && e.FinalScore != null)
    .GroupBy(e => e.Section.Course.Code)
    .Select(group => new
    {
        Code = group.Key,
        Avg = group.Average(e => e.FinalScore!.Value),
        min = group.Min(e => e.FinalScore!.Value),
        max = group.Max(e => e.FinalScore!.Value)


    })
    .OrderBy(x => x.Avg)
    .Take(5);


//foreach (var row in hardestCourses)
//{
//    Console.WriteLine($"{row.Code}  avg : {row.Avg:F2} min {row.min}  max {row.max} ");
//}

// ================== 19 =================

var graded = db.EnrollmentList
    .Where(e => e.Student.StudentNumber == "S202300178" && e.FinalGrade != null)
    .Select(e => new
    {
        e.Section.Term.Name,
        e.Section.Course.Code,
        e.FinalGrade,
        e.Section.Course.CreditHours

    });

//foreach (var row in graded)
//{
//    Console.WriteLine($"{row.Name} | {row.Code} | {row.FinalGrade} | {row.CreditHours} credit hours");
//}



// ================== 20 =================

var fullCapacityCourses = db.CourseList
    .Where(c =>
            c.Sections.Any(s => s.Term.TermCode == "2026-SPRING") &&  // Sure that course has sections in this term
            c.Sections.Where(s => s.Term.TermCode == "2026-SPRING") // get all sections of course in this term
            .All(s =>
            s.Enrollments.Count(e => e.EnrollmentStatus.Code == "ENROLLED") * 100 >= s.Capacity * 80
            && s.Enrollments.Any(e => e.EnrollmentStatusId == 3))) // making sure that each course has a 80% full or more with a waited list students
    .Select(c => new
    {
        c.Code,
        TotalSection = c.Sections.Count(s => s.Term.TermCode == "2026-SPRING")

    });

foreach (var c in fullCapacityCourses)
{
    Console.WriteLine($"{c.Code} : {c.TotalSection} sections");
}

