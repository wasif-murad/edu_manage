using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using edu_manage.Data;
using edu_manage.Models;
using edu_manage.Services;

namespace edu_manage.Controllers
{
    public class HomeController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly ApplicationDbContext _context;
        private readonly StudentReviewService _reviewService;

        public HomeController(
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            ApplicationDbContext context,
            StudentReviewService reviewService)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _reviewService = reviewService;
        }

        // GET: / (Public Home Page with Logo, University Showcase, Login/Register)
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            ViewBag.IsAuthenticated = currentUser != null;
            ViewBag.CurrentUserName = currentUser?.FullName ?? "";
            ViewBag.CurrentUserEmail = currentUser?.Email ?? "";
            if (currentUser != null)
            {
                var roles = await _userManager.GetRolesAsync(currentUser);
                ViewBag.CurrentUserRole = roles.FirstOrDefault() ?? "Member";
            }

            ViewBag.Landmarks = GetLandmarks();

            // Load registered coaching institutes from database
            var dbCompanies = await _context.Companies
                .Include(c => c.Users)
                .Where(c => c.IsActive)
                .ToListAsync();

            var coachingList = new List<object>();
            foreach (var comp in dbCompanies)
            {
                int studentCount = 0;
                int teacherCount = 0;
                foreach (var u in comp.Users)
                {
                    if (await _userManager.IsInRoleAsync(u, "Student")) studentCount++;
                    else if (await _userManager.IsInRoleAsync(u, "Teacher")) teacherCount++;
                }

                coachingList.Add(new
                {
                    id = comp.CompanyId,
                    name = comp.CompanyName,
                    email = comp.Email ?? "info@edumanage.com",
                    phone = comp.Phone ?? "+880 1700-000000",
                    address = comp.Address ?? "Dhanmondi, Dhaka, Bangladesh",
                    city = (comp.Address != null && comp.Address.ToLower().Contains("chittagong")) ? "Chittagong" : "Dhaka",
                    category = "University Admission & HSC Comprehensive Care",
                    programs = new[] { "HSC Higher Math & Physics", "Engineering & BUET Model Tests", "Medical Admission Care" },
                    studentCount = studentCount > 0 ? studentCount : 1,
                    teacherCount = teacherCount > 0 ? teacherCount : 3,
                    rating = 4.95,
                    status = "Verified & Active"
                });
            }

            // Include notable partner campus branches for rich searchability
            coachingList.Add(new
            {
                id = 101,
                name = "EduManage Academic Care (Uttara Branch)",
                email = "uttara.branch@edumanage.com",
                phone = "+880 1711-223344",
                address = "Sector 4, Uttara, Dhaka - 1230",
                city = "Dhaka",
                category = "HSC Science & University Admission",
                programs = new[] { "HSC Science Comprehensive", "Varsity 'Ka' Unit Prep", "ICT & English Special" },
                studentCount = 45,
                teacherCount = 4,
                rating = 4.88,
                status = "Partner Branch"
            });

            coachingList.Add(new
            {
                id = 102,
                name = "EduManage Premier Campus (Chattogram Branch)",
                email = "ctg.branch@edumanage.com",
                phone = "+880 1819-556677",
                address = "GEC Circle, Nasirabad, Chattogram",
                city = "Chittagong",
                category = "Engineering & Medical Admission Comprehensive",
                programs = new[] { "BUET & CUET Engineering Care", "Medical Admission Model Tests", "HSC Board Exam Revision" },
                studentCount = 38,
                teacherCount = 5,
                rating = 4.92,
                status = "Partner Branch"
            });

            ViewBag.CoachingCenters = coachingList;
            return View();
        }

        // GET: /Home/Dashboard (Role-Aware Secured Portal: Student, Teacher, Manager, Admin)
        [Authorize]
        public async Task<IActionResult> Dashboard()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var model = new DashboardViewModel();

            if (currentUser != null)
            {
                model.CurrentUserId = currentUser.Id;
                model.CurrentUserFullName = currentUser.FullName;
                model.CurrentUserEmail = currentUser.Email ?? "";

                var userRoles = await _userManager.GetRolesAsync(currentUser);
                model.CurrentUserRole = userRoles.FirstOrDefault() ?? "Student";

                if (currentUser.CompanyId.HasValue)
                {
                    var company = await _context.Companies.FindAsync(currentUser.CompanyId.Value);
                    model.BranchCompany = company;
                    model.CurrentUserCompany = company?.CompanyName ?? "EduManage Coaching Institute";
                }
                else
                {
                    model.CurrentUserCompany = "EduManage Central Institute";
                }

                // If user is Admin or Manager, load the 3 PostgreSQL Tables
                if (model.IsAdmin || model.IsManager)
                {
                    model.Companies = await _context.Companies
                        .OrderBy(c => c.CompanyId)
                        .ToListAsync();

                    model.Roles = await _roleManager.Roles
                        .OrderBy(r => r.Name)
                        .ToListAsync();

                    var usersQuery = _userManager.Users
                        .Include(u => u.Company)
                        .AsQueryable();

                    // Administrators see the entire system; managers are limited to their own branch.
                    if (model.IsManager)
                    {
                        var branchId = currentUser.CompanyId;
                        usersQuery = usersQuery.Where(u => branchId.HasValue && u.CompanyId == branchId.Value);
                    }

                    var allUsers = await usersQuery
                        .OrderBy(u => u.FullName)
                        .ToListAsync();

                    foreach (var u in allUsers)
                    {
                        var roles = await _userManager.GetRolesAsync(u);
                        var userItem = new UserDisplayItem
                        {
                            Id = u.Id,
                            FullName = u.FullName,
                            Email = u.Email ?? "",
                            Role = roles.FirstOrDefault() ?? "None",
                            CompanyName = u.Company?.CompanyName ?? "Not Assigned"
                        };
                        model.Users.Add(userItem);

                        if (currentUser.CompanyId.HasValue && u.CompanyId == currentUser.CompanyId)
                        {
                            if (userItem.Role == "Student") model.BranchStudents.Add(userItem);
                            else if (userItem.Role == "Teacher") model.BranchTeachers.Add(userItem);
                        }
                    }
                }
                else
                {
                    // For Student or Teacher: only fetch teachers/students in their own branch
                    if (currentUser.CompanyId.HasValue)
                    {
                        var branchUsers = await _userManager.Users
                            .Include(u => u.Company)
                            .Where(u => u.CompanyId == currentUser.CompanyId.Value)
                            .ToListAsync();

                        foreach (var u in branchUsers)
                        {
                            var roles = await _userManager.GetRolesAsync(u);
                            var role = roles.FirstOrDefault() ?? "None";
                            var userItem = new UserDisplayItem
                            {
                                Id = u.Id,
                                FullName = u.FullName,
                                Email = u.Email ?? "",
                                Role = role,
                                CompanyName = u.Company?.CompanyName ?? model.CurrentUserCompany
                            };

                            if (role == "Student") model.BranchStudents.Add(userItem);
                            else if (role == "Teacher") model.BranchTeachers.Add(userItem);
                        }
                    }
                }

                // Academic Notices (Relevant for all users)
                model.InstituteNotices = new List<InstituteNoticeItem>
                {
                    new InstituteNoticeItem
                    {
                        Title = "Monthly Tuition Fee Settlement Notice (Due by 5th)",
                        Date = "Nov 25, 2026",
                        Category = "Tuition & Accounts",
                        Description = "All enrolled students are requested to clear their upcoming monthly tuition fees directly at the coaching front desk / accounts office by the 5th of next month. In case of any financial constraints or issues, please contact the branch administration office immediately.",
                        IsUrgent = true
                    },
                    new InstituteNoticeItem
                    {
                        Title = "Model Test 04 & HSC Special Exam — Physical Admit Card Mandatory",
                        Date = "Nov 22, 2026",
                        Category = "Exam Schedule",
                        Description = "The comprehensive Model Test 04 covering Higher Math, Physics, and Chemistry will take place on Sunday at 10:00 AM. Admit cards must be collected directly in person from the coaching center front desk before exam commencement (Deadline: Sunday before 10:00 AM). Online download is not available. Without physical admit card, entry into the exam hall will not be permitted.",
                        IsUrgent = true
                    },
                    new InstituteNoticeItem
                    {
                        Title = "Dhaka University & BUET Admission Strategy Workshop",
                        Date = "Nov 25, 2026",
                        Category = "Seminar",
                        Description = "Special interactive seminar with alumni and faculty members on question patterns, time management, and university admission tips.",
                        IsUrgent = false
                    },
                    new InstituteNoticeItem
                    {
                        Title = "Digital Library & Doubt Clearance Session Hours",
                        Date = "Nov 20, 2026",
                        Category = "Academic Support",
                        Description = "Branch lecture rooms 201 and 204 are open daily from 8:00 AM to 8:00 PM for self-study and one-on-one mentor assistance.",
                        IsUrgent = false
                    }
                };

                // Student Specific Courses & Results
                if (model.IsStudent)
                {
                    var teacher1 = model.BranchTeachers.FirstOrDefault()?.FullName ?? "Engr. Tanvir Ahmed";
                    var teacher2 = model.BranchTeachers.Skip(1).FirstOrDefault()?.FullName ?? "Dr. Nusrat Jahan";

                    model.StudentCourses = new List<StudentCourseItem>
                    {
                        new StudentCourseItem
                        {
                            SubjectName = "Higher Mathematics (Calculus & Vectors)",
                            SubjectCode = "MATH-201",
                            TeacherName = teacher1,
                            Schedule = "Sun, Tue, Thu (10:00 AM - 11:30 AM)",
                            Room = "Room 302 (Auditorium)",
                            ProgressPercent = 85,
                            BadgeColor = "primary"
                        },
                        new StudentCourseItem
                        {
                            SubjectName = "Physics (Electricity & Modern Physics)",
                            SubjectCode = "PHYS-202",
                            TeacherName = teacher2,
                            Schedule = "Mon, Wed (09:00 AM - 10:30 AM)",
                            Room = "Lab 104",
                            ProgressPercent = 90,
                            BadgeColor = "success"
                        },
                        new StudentCourseItem
                        {
                            SubjectName = "Chemistry (Organic Chemistry & Solutions)",
                            SubjectCode = "CHEM-203",
                            TeacherName = "Prof. Rafiqul Islam",
                            Schedule = "Sat, Mon (11:30 AM - 01:00 PM)",
                            Room = "Science Hall 2",
                            ProgressPercent = 78,
                            BadgeColor = "warning"
                        },
                        new StudentCourseItem
                        {
                            SubjectName = "English for University Admission",
                            SubjectCode = "ENG-101",
                            TeacherName = "Fatima Rahman, MA",
                            Schedule = "Wed, Fri (03:00 PM - 04:30 PM)",
                            Room = "Room 205",
                            ProgressPercent = 92,
                            BadgeColor = "info"
                        },
                        new StudentCourseItem
                        {
                            SubjectName = "Information & Communication Technology (ICT)",
                            SubjectCode = "ICT-105",
                            TeacherName = "Mahmudul Hasan, B.Sc.",
                            Schedule = "Fri (09:00 AM - 11:00 AM)",
                            Room = "Computer Lab A",
                            ProgressPercent = 95,
                            BadgeColor = "secondary"
                        }
                    };

                    model.StudentExamResults = new List<StudentExamResultItem>
                    {
                        new StudentExamResultItem
                        {
                            ExamTitle = "Weekly Model Test 03",
                            Subject = "Higher Mathematics",
                            Date = "Nov 18, 2026",
                            MarksObtained = 94,
                            TotalMarks = 100,
                            Grade = "A+",
                            RankInBatch = "#3 in Branch",
                            Remarks = "Outstanding analytical clarity in differential calculus."
                        },
                        new StudentExamResultItem
                        {
                            ExamTitle = "Weekly Model Test 02",
                            Subject = "Physics",
                            Date = "Nov 12, 2026",
                            MarksObtained = 88,
                            TotalMarks = 100,
                            Grade = "A+",
                            RankInBatch = "#5 in Branch",
                            Remarks = "Excellent problem-solving speed in electromagnetism."
                        },
                        new StudentExamResultItem
                        {
                            ExamTitle = "Organic Chemistry Pop Quiz",
                            Subject = "Chemistry",
                            Date = "Nov 08, 2026",
                            MarksObtained = 24,
                            TotalMarks = 25,
                            Grade = "A+",
                            RankInBatch = "#2 in Branch",
                            Remarks = "Clean reaction mechanisms."
                        },
                        new StudentExamResultItem
                        {
                            ExamTitle = "Monthly Combined Assessment",
                            Subject = "Math & Science Comprehensive",
                            Date = "Oct 28, 2026",
                            MarksObtained = 185,
                            TotalMarks = 200,
                            Grade = "A+",
                            RankInBatch = "#4 in Branch",
                            Remarks = "Top-tier performance across the coaching branch."
                        }
                    };
                }

                // Teacher Specific Batches
                if (model.IsTeacher)
                {
                    model.TeacherSchedules = new List<TeacherScheduleItem>
                    {
                        new TeacherScheduleItem
                        {
                            BatchName = "HSC Science Model Batch - A",
                            Subject = "Higher Mathematics",
                            Timing = "Sun, Tue, Thu (10:00 AM - 11:30 AM)",
                            Room = "Room 302",
                            DayOfWeek = "Sun, Tue, Thu",
                            TotalStudents = model.BranchStudents.Count > 0 ? model.BranchStudents.Count : 38
                        },
                        new TeacherScheduleItem
                        {
                            BatchName = "Engineering Admission Advanced Batch",
                            Subject = "Applied Calculus & Vectors",
                            Timing = "Mon, Wed (11:30 AM - 01:00 PM)",
                            Room = "Room 205",
                            DayOfWeek = "Mon, Wed",
                            TotalStudents = 26
                        },
                        new TeacherScheduleItem
                        {
                            BatchName = "Weekend Problem Solving Session",
                            Subject = "Math Doubt Clearing",
                            Timing = "Friday (09:00 AM - 11:30 AM)",
                            Room = "Auditorium Hall",
                            DayOfWeek = "Friday",
                            TotalStudents = 45
                        }
                    };
                }
                // Monthly Student Reviews & Reports (Direct to Manager)
                string currentMonth = DateTime.Now.ToString("MMMM yyyy");

                if (model.IsStudent)
                {
                    model.HasSubmittedMonthlyReview = await _reviewService.HasStudentReviewedAsync(currentUser.Id, currentMonth);
                    model.CurrentMonthReview = await _reviewService.GetStudentReviewForMonthAsync(currentUser.Id, currentMonth);
                    model.StudentReviewHistory = await _reviewService.GetReviewsByStudentAsync(currentUser.Id);
                }
                else if (model.IsManager)
                {
                    int branchId = currentUser.CompanyId ?? 1;
                    model.BranchReviewReports = await _reviewService.GetReviewsByCompanyAsync(branchId);
                    if (model.BranchReviewReports.Any())
                    {
                        model.BranchCoachingAvgRating = model.BranchReviewReports.Average(r => r.CoachingRating);
                        model.BranchTeacherAvgRating = model.BranchReviewReports.Average(r => r.TeacherOverallRating);
                        model.PendingReviewCount = model.BranchReviewReports.Count(r => !r.IsViewedByManager);
                    }
                }
                else if (model.IsAdmin)
                {
                    model.BranchReviewReports = await _reviewService.GetAllReviewsAsync();
                    if (model.BranchReviewReports.Any())
                    {
                        model.BranchCoachingAvgRating = model.BranchReviewReports.Average(r => r.CoachingRating);
                        model.BranchTeacherAvgRating = model.BranchReviewReports.Average(r => r.TeacherOverallRating);
                        model.PendingReviewCount = model.BranchReviewReports.Count(r => !r.IsViewedByManager);
                    }
                }
            }

            return View(model);
        }

        // Admin: all system accounts. Manager: accounts in their assigned branch only.
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> UserDirectory()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var isAdmin = User.IsInRole("Admin");
            var usersQuery = _userManager.Users.Include(u => u.Company).AsQueryable();

            if (!isAdmin)
            {
                if (!currentUser.CompanyId.HasValue) return Forbid();
                usersQuery = usersQuery.Where(u => u.CompanyId == currentUser.CompanyId.Value);
            }

            var users = await usersQuery.OrderBy(u => u.FullName).ToListAsync();
            var items = new List<UserDisplayItem>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                items.Add(new UserDisplayItem
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? "",
                    Role = roles.FirstOrDefault() ?? "None",
                    CompanyName = user.Company?.CompanyName ?? "Not Assigned"
                });
            }

            ViewBag.IsAdmin = isAdmin;
            ViewBag.DirectoryTitle = isAdmin ? "System User Directory" : "Branch User Directory";
            return View(items);
        }

        [Authorize]
        public async Task<IActionResult> UserDetails(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var user = await _userManager.Users
                .Include(u => u.Company)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                return NotFound();
            }

            // Only admins can inspect any account. Managers can inspect accounts in their branch.
            if (!User.IsInRole("Admin"))
            {
                if (!User.IsInRole("Manager")) return Forbid();
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.CompanyId == null || currentUser.CompanyId != user.CompanyId)
                    return Forbid();
            }

            var roles = await _userManager.GetRolesAsync(user);

            var model = new UserDetailsViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? "",
                UserName = user.UserName ?? "",
                PhoneNumber = user.PhoneNumber ?? "Not provided",
                Role = roles.FirstOrDefault() ?? "Student",
                CompanyId = user.CompanyId,
                CompanyName = user.Company?.CompanyName ?? "No Organization Assigned",
                CompanyEmail = user.Company?.Email ?? "N/A",
                CompanyAddress = user.Company?.Address ?? "N/A",
                EmailConfirmed = user.EmailConfirmed
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        private List<InstitutionLandmark> GetLandmarks()
        {
            return new List<InstitutionLandmark>
            {
                new InstitutionLandmark
                {
                    Id = 1,
                    Title = "Teacher-Student Centre (TSC)",
                    BengaliTitle = "Teacher-Student Centre (TSC)",
                    InstitutionName = "University of Dhaka",
                    Location = "Nilkhet, Dhaka",
                    Established = "1964",
                    Category = "Cultural & Student Life Hub",
                    ShortDescription = "Historic epicenter of progressive youth leadership, literary heritage, and socio-cultural movements in Bangladesh.",
                    DetailedDescription = "The Teacher-Student Centre (TSC) at the University of Dhaka is an iconic national landmark designed by renowned Greek architect Constantinos Doxiadis. Featuring auditoriums, cafeterias, and vibrant societies, it serves as the beating heart of intellectual exchange and cultural events for generations of scholars.",
                    ImageUrl = "https://images.unsplash.com/photo-1541339907198-e08756dedf3f?auto=format&fit=crop&w=1000&q=80",
                    FallbackGradient = "linear-gradient(135deg, #1e3c72 0%, #2a5298 100%)",
                    Tag = "DU TSC"
                },
                new InstitutionLandmark
                {
                    Id = 2,
                    Title = "Curzon Hall",
                    BengaliTitle = "Curzon Hall - Faculty of Science",
                    InstitutionName = "University of Dhaka",
                    Location = "High Court Road, Dhaka",
                    Established = "1904",
                    Category = "Colonial Mughal Heritage",
                    ShortDescription = "A magnificent architectural blend of Victorian and Mughal grandeur, housing the prestigious Faculty of Science.",
                    DetailedDescription = "Commissioned in 1904 by Lord Curzon, this red-brick masterpiece became an integral landmark of the University of Dhaka upon its founding in 1921. It holds a sacred place in national history as the venue where students voiced the earliest protests during the historic 1948 Language Movement.",
                    ImageUrl = "https://images.unsplash.com/photo-1562774053-701939374585?auto=format&fit=crop&w=1000&q=80",
                    FallbackGradient = "linear-gradient(135deg, #b31217 0%, #e52d27 100%)",
                    Tag = "Curzon Hall"
                },
                new InstitutionLandmark
                {
                    Id = 3,
                    Title = "BUET Academic Campus & ECE",
                    BengaliTitle = "BUET Campus & ECE Complex",
                    InstitutionName = "Bangladesh University of Engineering and Technology (BUET)",
                    Location = "Palashi, Dhaka",
                    Established = "1962 (Origin 1876)",
                    Category = "Premier Engineering & Technology",
                    ShortDescription = "The nation's foremost cradle of technological innovation, engineering excellence, and international research.",
                    DetailedDescription = "Originating from the historic Dhaka Survey School established in 1876, BUET has consistently nurtured world-class engineers, computer scientists, and researchers whose pioneering breakthroughs empower global technology industries and academia.",
                    ImageUrl = "https://images.unsplash.com/photo-1523050854058-8df90110c9f1?auto=format&fit=crop&w=1000&q=80",
                    FallbackGradient = "linear-gradient(135deg, #093028 0%, #237a57 100%)",
                    Tag = "BUET Campus"
                },
                new InstitutionLandmark
                {
                    Id = 4,
                    Title = "Jahangirnagar Shaheed Minar",
                    BengaliTitle = "JU Shaheed Minar & Scenic Campus",
                    InstitutionName = "Jahangirnagar University (JU)",
                    Location = "Savar, Dhaka",
                    Established = "1970",
                    Category = "Residential University & Nature Sanctuary",
                    ShortDescription = "The country's premier fully residential university campus featuring the nation's tallest modernist Shaheed Minar.",
                    DetailedDescription = "Designed by distinguished architect Rabiul Husain, the 71-foot geometric monument is the tallest Shaheed Minar in Bangladesh. Surrounded by undulating red-clay hills, serene migratory bird lakes, and lush biodiversity, JU provides an exceptional academic sanctuary.",
                    ImageUrl = "https://images.unsplash.com/photo-1498243691581-b145c3f54a5a?auto=format&fit=crop&w=1000&q=80",
                    FallbackGradient = "linear-gradient(135deg, #134e5e 0%, #71b280 100%)",
                    Tag = "JU Campus"
                },
                new InstitutionLandmark
                {
                    Id = 5,
                    Title = "Paris Road, Rajshahi University",
                    BengaliTitle = "Historic Paris Road",
                    InstitutionName = "University of Rajshahi (RU)",
                    Location = "Motihar, Rajshahi",
                    Established = "1953",
                    Category = "Scenic Avenue & Higher Research",
                    ShortDescription = "The iconic canopy-lined boulevard draped in sky-high trees, symbolizing academic serenity in Northern Bangladesh.",
                    DetailedDescription = "Planted in 1966 with grand canopy trees, Paris Road is celebrated as one of the most breathtaking campus avenues in South Asia. Rajshahi University's expansive green grounds at Motihar stand as a venerable bastion of scientific inquiry, culture, and intellectual advancement.",
                    ImageUrl = "https://images.unsplash.com/photo-1509062522246-3755977927d7?auto=format&fit=crop&w=1000&q=80",
                    FallbackGradient = "linear-gradient(135deg, #2b5876 0%, #4e4376 100%)",
                    Tag = "RU Paris Road"
                },
                new InstitutionLandmark
                {
                    Id = 6,
                    Title = "Chittagong University Shuttle Train",
                    BengaliTitle = "Historic Shuttle Train & Hilly Campus",
                    InstitutionName = "University of Chittagong (CU)",
                    Location = "Fatehpur, Hathazari, Chattogram",
                    Established = "1966",
                    Category = "Hilly Landscape & Locomotive Transport",
                    ShortDescription = "The world's only university featuring a dedicated locomotive shuttle train traversing lush countryside for student transit.",
                    DetailedDescription = "Spanning over 1,750 acres of tropical greenery and tranquil hills, Chittagong University is visually unparalleled. Its legendary student shuttle train serves not only as daily transport, but as a rich musical and cultural tradition cherished by student generations.",
                    ImageUrl = "https://images.unsplash.com/photo-1519452635265-7b1fbfd1e4e0?auto=format&fit=crop&w=1000&q=80",
                    FallbackGradient = "linear-gradient(135deg, #0f2027 0%, #203a43 50%, #2c5364 100%)",
                    Tag = "CU Shuttle Train"
                },
                new InstitutionLandmark
                {
                    Id = 7,
                    Title = "SUST One Kilometer Road & Central Library",
                    BengaliTitle = "One Kilometer Avenue & Tech Campus",
                    InstitutionName = "Shahjalal University of Science & Technology (SUST)",
                    Location = "Kumargaon, Sylhet",
                    Established = "1986",
                    Category = "Science & Technology Innovation",
                    ShortDescription = "Pioneer of modern computer science curriculum, credit semester systems, and ICT research in Bangladesh.",
                    DetailedDescription = "Nestled among Sylhet's picturesque tea gardens, SUST introduced modern semester curricula and high-tech computational laboratories in Bangladesh. Its grand 1-km entrance boulevard and state-of-the-art central library inspire relentless innovation.",
                    ImageUrl = "https://images.unsplash.com/photo-1497633762265-9d179a990aa6?auto=format&fit=crop&w=1000&q=80",
                    FallbackGradient = "linear-gradient(135deg, #3a1c71 0%, #d76d77 50%, #ffaf7b 100%)",
                    Tag = "SUST Tech"
                },
                new InstitutionLandmark
                {
                    Id = 8,
                    Title = "Notre Dame College Academic Building",
                    BengaliTitle = "Notre Dame College (NDC)",
                    InstitutionName = "Notre Dame College (NDC)",
                    Location = "Arambagh, Motijheel, Dhaka",
                    Established = "1949",
                    Category = "Premier Academic Excellence",
                    ShortDescription = "A venerable institution celebrated for uncompromising academic discipline, holistic education, and student merit.",
                    DetailedDescription = "Founded in 1949 by the Congregation of Holy Cross, Notre Dame College is widely regarded as the most prestigious higher-secondary educational institution in Bangladesh, consistently producing top scholars across national university entrance examinations.",
                    ImageUrl = "https://images.unsplash.com/photo-1546410531-bb4caa6b424d?auto=format&fit=crop&w=1000&q=80",
                    FallbackGradient = "linear-gradient(135deg, #4b1248 0%, #f0c27b 100%)",
                    Tag = "NDC Dhaka"
                }
            };
        }
    }
}
