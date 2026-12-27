# كشكول · Kashkool

تطبيق إدارة حصص الدروس للمدرسين: تسجيل حضور الحصة بضغطة لكل طالب، ومتابعة مصاريف الشهر (مين دفع ومين متأخر) وزر تذكير على واتساب.
A tutoring-class manager: one tap per student to take attendance, a month view of who paid and who owes, and a WhatsApp reminder.

**شاشتين بس، عربي بالكامل، RTL، موبايل أولاً.**

---

## العربية

### الفكرة
المدرس بيدير ٦ مجموعات في دفتر وورقة. كشكول بيحوّل الحاجتين اللي بيعملهم كل شهر — تسجيل الحضور وتحصيل المصاريف — لشاشتين سريعتين على الموبايل.

1. **الحصة:** قايمة الطلبة، دوس على اللي حاضر، والزرار الأخضر بيحفظ.
2. **الشهر:** كل طالب ومدفوعيته، الإجمالي اللي اتحصّل والمتأخر، وزر واتساب بيجهّز رسالة تذكير لولي الأمر.

### المعمارية (Clean Architecture)
```
src/
  Kashkool.Domain          الكيانات والقواعد (Student, Session, Attendance, Payment, Workspace, AppUser, RefreshToken) — بدون أي اعتماديات
  Kashkool.Application     حالات الاستخدام: CQRS عبر MediatR + تحقق FluentValidation + الواجهات (IAppDbContext, ITokenService, IPasswordHasher)
  Kashkool.Infrastructure  EF Core + SQLite، JWT، PBKDF2، تسجيل الخدمات
  Kashkool.Api             ASP.NET Core Web API: Controllers، Swagger، JWT Bearer، استضافة ملفات Angular
client/                    تطبيق Angular 18 (standalone components) عربي RTL
tests/
  Kashkool.Domain.Tests        اختبارات قواعد العمل
  Kashkool.Application.Tests   اختبارات الـ handlers على قاعدة بيانات in-memory
```
الاعتماديات باتجاه واحد: `Api → Infrastructure → Application → Domain`. الـ Domain مبيعرفش حاجة عن EF أو ASP.NET.

### التشغيل محلياً
```bash
# API
dotnet run --project src/Kashkool.Api        # http://localhost:8080/swagger

# Client (في تيرمنال تاني)
cd client && npm install && npm start        # http://localhost:4200 مع proxy لـ /api
```

### المزايا
- **مجموعات ومواعيد:** كل مجموعة ليها أيامها وميعادها وطلبتها، والتطبيق بيفتح حصة النهاردة على طول من غير ما تسأل.
- **درجات وامتحانات:** درجة لكل طالب في كل امتحان، وتقدمه مع الوقت ومتوسط النسبة.
- **لينك ولي الأمر:** رابط عشوائي طويل لكل طالب، بيفتح من غير تسجيل دخول، وبيعرض الحضور والدرجات والمتأخر بس — للقراءة فقط.
- **تقارير PDF:** تقرير شهري لكل طالب وكل مجموعة (حضور، درجات، مصاريف).
- **غياب وتعويض:** كل طالب عليه كام حصة واتعوّض منها كام.
- **لوحة فلوس:** المتوقع مقابل اللي اتحصّل، لكل مجموعة وللإجمالي.

### الـ API
| Method | Route | الوظيفة |
| --- | --- | --- |
| POST | `/api/auth/register` | إنشاء مجموعة وحساب |
| POST | `/api/auth/login` | تسجيل دخول |
| POST | `/api/auth/refresh` | تجديد التوكن (تدوير الـ refresh token) |
| POST | `/api/auth/demo` | فتح مجموعة تجريبية جاهزة |
| GET/POST/PUT/DELETE | `/api/students` | إدارة الطلبة |
| GET/PUT | `/api/sessions/{date}` | قراءة/حفظ حضور يوم |
| GET | `/api/payments/{year}/{month}` | مصاريف الشهر |
| PUT | `/api/payments/{year}/{month}/{studentId}` | تسجيل/إلغاء دفع |

كل المسارات ما عدا `auth` محمية بـ JWT، وكل استعلام مقيّد بالـ workspace بتاع صاحب التوكن.

### التقارير PDF
التقارير بتتولد على السيرفر بـ QuestPDF بخط عربي مدمج (Amiri)، فالملف بيطلع عربي صح من غير أي معالجة في المتصفح.

### المصادقة
JWT قصير العمر (60 دقيقة) + refresh token في قاعدة البيانات لمدة 30 يوم، بيتدور عند كل تجديد. كلمات السر بـ PBKDF2-SHA256 (100 ألف دورة). الواجهة بتفتح جلسة تجريبية تلقائياً أول مرة، وبتجدّد التوكن لوحدها عند 401.

### قاعدة البيانات
نفس الصورة بتشتغل على SQLite أو Postgres: بتقرا `ConnectionStrings__Default`، ولو مش موجود بترجع لـ `DATABASE_URL` اللي بتحقنه منصات الاستضافة، وبتختار الـ provider من شكل الـ connection string. محلياً SQLite، وعلى النسخة المنشورة Postgres عشان البيانات تفضل موجودة بعد أي إعادة تشغيل.

أرقام الطلبة في البيانات التجريبية وهمية (`01000000001` وأخواتها، الجزء الأخير كله أصفار) — مش أرقام حقيقية، موجودة بس عشان تذكير الواتساب يبان شغال.

### النشر
صورة Docker واحدة بتبني Angular و ASP.NET Core وبتخدم الاتنين من نفس الـ URL:
```bash
docker build -t kashkool .
docker run -p 8080:8080 -e Jwt__Key="<32+ حرف>" kashkool
```

---

## English

### What it does
Kashkool turns the two things a tutor does every month — taking attendance and collecting fees — into two fast mobile screens, in Egyptian Arabic, right-to-left.

### Architecture
Clean Architecture with a strict dependency direction: `Api → Infrastructure → Application → Domain`. The domain holds the invariants (student name rules, phone normalisation, attendance uniqueness, payment periods) and knows nothing about EF Core or ASP.NET. The application layer is CQRS with MediatR, one handler per use case, FluentValidation running as a MediatR pipeline behaviour. Infrastructure supplies EF Core (SQLite), JWT issuing, and PBKDF2 password hashing. The API exposes REST controllers, Swagger, and serves the compiled Angular bundle as static files, so one image serves everything from one URL.

### Auth
Short-lived JWT access tokens (60 min) plus rotating refresh tokens persisted in the database. Every query is scoped to the workspace claim in the token, so one tutor can never read another's students.

### Tests, CI, deploy
`dotnet test` covers the domain invariants and the handlers against an in-memory database. GitHub Actions builds both projects and runs the tests on every push. The `Dockerfile` is a three-stage build (Angular → .NET publish → ASP.NET runtime) producing one image; `render.yaml` describes the deployment.

### Features
- **Groups and schedules** — each group has its own days, start time and student list; the app opens today's session directly.
- **Exams and grades** — a score per student per exam, plus a progress series with an average percentage.
- **Parent link** — a long random URL per student that opens with no login and shows only that student's attendance, grades and what is owed. Read-only.
- **PDF reports** — a monthly report per student and per group, generated server-side with an embedded Arabic font.
- **Absence and make-up tracking** — how many sessions each student owes.
- **Money dashboard** — expected against collected, per group and overall.

### Notes / known limits
- The same image runs on SQLite or Postgres. It reads `ConnectionStrings__Default`, falls back to the `DATABASE_URL` that managed hosts inject, and picks the provider from the connection string. Locally it uses SQLite; the live deployment runs on Postgres so data survives restarts.
- The demo students carry placeholder mobile numbers (`01000000001`, `01100000002`, `01200000003`, `01500000004`, `01000000005`, `01100000006`). The subscriber part is all zeros, so they are not real Egyptian numbers — they exist only so the WhatsApp reminder can be demonstrated end to end.
- v1 has no login screen by design: the client opens a demo workspace. The register/login/refresh endpoints are live and documented in Swagger.
