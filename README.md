# VGC College - Multi-Branch Student & Course Management

ASP.NET Core MVC application for Acme Global College (VGC) with Identity-based authentication, role-based authorization, SQLite persistence, seed data, and xUnit tests.

## Repository Structure

- src/VgcCollege.Web  MVC web app
- tests/VgcCollege.Tests  xUnit tests
- .github/workflows/ci.yml  GitHub Actions CI pipeline (restore, build, test)

## Tech Stack

- ASP.NET Core MVC (.NET 8)
- Entity Framework Core + SQLite
- ASP.NET Core Identity (roles: Administrator, Faculty, Student)
- xUnit + EF Core InMemory for deterministic unit tests

## Features Implemented

### A Student registration & enrolment

- Student profile view/edit with server-side validation
- Student enrolment into courses (admin workflow)
- Attendance tracking per enrolment and weekly session (create + view)
- Simplified timetables per course (weekly slots: day, time, room, label) — admin CRUD; faculty and students view published slots

### B Academic progress tracking

- Assignment definitions + assignment result entry (gradebook + feedback)
- Exam definitions + exam result entry (no uploads, per brief)
- Exam release toggle (`ResultsReleased`): students see **provisional/pending** until released

### C Faculty views

- Data limited to assigned courses (server-side checks + filtered queries)
- Gradebook and exam marks for assigned courses
- Contact details (email/phone) only for students in courses where the faculty member is marked tutor on the staff assignment (IsTutor); all assigned learners listed by name for teaching context
- Published timetable for assigned courses

### D Admin management

- Branches, courses, optional modules, timetable slots, assignments, exams
- Staff assignments (faculty ↔ course, including tutor flag)
- Enrolments, attendance, full delete/maintenance tools
- Exam result release (toggle) and exam/assignment lifecycle

## Authentication & Roles

Login path: /Account/Login

Seeded demo accounts (must match DbInitializer — domain is @vgc.ie):

- **Admin**: `admin@vgc.ie` / `Admin123!`
- **Faculty**: `faculty@vgc.ie` / `Faculty123!`
- **Student 1**: `student1@vgc.ie` / `Student123!`
- **Student 2**: `student2@vgc.ie` / `Student123!`



## Run Locally

1. Restore: `dotnet restore VgcCollege.sln`
2. Apply database:
   - `dotnet tool restore`
   - `dotnet tool run dotnet-ef database update --project src/VgcCollege.Web/VgcCollege.Web.csproj --startup-project src/VgcCollege.Web/VgcCollege.Web.csproj`
3. Run: `dotnet run --project src/VgcCollege.Web/VgcCollege.Web.csproj`
4. Open `/Account/Login` (HTTPS URL in console)

## Run Tests

From repository root :

```bash
dotnet test VgcCollege.sln --configuration Release
```

## CI (GitHub Actions)

Workflow: .github/workflows/ci.yml  .github/workflows/ci.yml

- Triggers:  push and pull request to `main` , plus Run workflow (manual) from the Actions tab.
- Steps: `dotnet restore VgcCollege.sln` → `dotnet build` (Release) `dotnet test` (Release, `--no-build`, normal verbosity).



