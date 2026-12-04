# Module Overhaul Playbook: Extracting Modules from BusinessAsUsual.Web

## Why

`frontend/BusinessAsUsual.Web` (the shell) was found to directly reference several
modules' `*.Domain` / `*.Application` / `*.Infrastructure` / `*.API` projects and, in
LMS's case, a **fully duplicated UI tree** (`Modules/LMS/*`). This causes:

- Two parallel implementations of the same feature drifting apart (LMS
  `CourseBuilder` existed both in the shell and in `services/LearningManagement/LMS.Web`).
- The shell process directly opening `DbContext`/repositories that belong to a
  module's own service, defeating service isolation.
- Bug fixes landing in the wrong branch of the solution (the duplicate), while the
  authoritative module app remains broken.

**Target end state:** `BusinessAsUsual.Web` is a shell only. All module UI, domain,
application, and infrastructure code lives under `services/<Module>`. Any
shell-to-module interaction happens over HTTP against that module's `*.API`,
never via direct project references to `*.Domain`/`*.Application`/`*.Infrastructure`.

## Status

| Module | Duplicate UI in frontend? | Direct Infra/Domain refs in shell? | Status |
|---|---|---|---|
| LMS | Yes (`Modules/LMS/*`) | Yes (`LMS.Domain/Application/Infrastructure/API`) | **In progress (this doc)** |
| HR | No | Yes (`HR.Application/Domain/Infrastructure`, plus `HR.Web` for in-process Razor) | Backlog |
| CRM | No | Yes (`CRM.Infrastructure`, plus `CRM.Web`) | Backlog |
| Finance | No | `Finance.Web` only (no Infra/Domain ref found yet) | Backlog - verify |
| Inventory | No | Yes (`Inventory.Infrastructure`, plus `Inventory.Web`) | Backlog |
| Sales | No | Yes (`Sales.Infrastructure`, plus `Sales.Web`) | Backlog |
| Services | No | Yes (`Services.Infrastructure`, plus `Services.Web`) | Backlog |
| Platform | No | Yes (`Platform.Infrastructure`, plus `Platform.Web`) | Backlog |

## Repeatable Steps (apply per module)

1. **Inventory**: `get_files_in_project` on the module's `*.Web`/`*.API` projects and
   on `frontend/BusinessAsUsual.Web` to find any `Modules/<Module>/*` duplicate tree,
   plus any shell `Services/*Service.cs` or `Controllers/*Controller.cs` that inject
   that module's repositories/DbContext/Application handlers directly.
2. **Gap analysis**: Diff the duplicate/shell-embedded UI feature list against what
   already exists in `services/<Module>/<Module>.Web`. List missing pages/components.
3. **API coverage check**: Confirm `services/<Module>/<Module>.API` exposes the
   endpoints the missing pages need. Add any missing controller actions there
   (never add business logic to the shell).
4. **Build an HttpClient service layer** in `<Module>.Web` (e.g.
   `Services/<Module>ApiClient.cs` + typed DTOs) that calls `<Module>.API` instead of
   touching `<Module>.Domain`/`Infrastructure` directly for the newly-ported pages.
   Register it with `AddHttpClient<...>(...)` and the module API's base address from
   configuration.
5. **Port pages/components** verbatim (keep UI text/strings identical) from the
   frontend duplicate (or write new ones if there's no duplicate) into
   `<Module>.Web`, rewriting data access to use the new API client.
6. **Delete the duplicate** frontend tree (`frontend/BusinessAsUsual.Web/Modules/<Module>/*`)
   and any shell-side service/controller that embedded the module's backend
   (e.g. `LMSService.cs`, `LMSMediaController.cs`).
7. **Strip project references**: remove `<Module>.Domain/Application/Infrastructure/API`
   `ProjectReference`s from `BusinessAsUsual.Web.csproj`. Decide per-module whether
   `<Module>.Web` stays referenced for in-process Razor component assembly loading
   (current pattern) — **this decision is deferred** until after the LMS pass; revisit
   with the user before changing it for any module.
8. **Clean Program.cs**: remove `Add<Module>Application()` / `Add<Module>Infrastructure()`
   calls and related `using`s from `BusinessAsUsual.Web/Program.cs` once no shell code
   needs them.
9. **Build & smoke-test** before moving to the next module.

## LMS Pass — Concrete Plan

### Missing pages/components to port into `services/LearningManagement/LMS.Web`
(from `frontend/BusinessAsUsual.Web/Modules/LMS/*`)

- `Components/QuizEditor.razor`, `Components/QuizViewer.razor` — quiz authoring/taking (original trigger for this work).
- `Components/CertificateCard.razor`, `Components/MediaUploader.razor`, `Components/NotificationBell.razor`.
- `Components/FileBlock.razor`, `Components/ImageBlock.razor`, `Components/VideoBlock.razor` (content-block renderers for viewer).
- `Pages/Admin/CourseBuilder.razor` (superseded by the already-fixed authoritative `Builder.razor`, but **its QuizEditor integration is new** and must be merged in).
- `Pages/Admin/{AnalyticsDashboard,CourseAssignments,CourseManagement,Dashboard,LearnerProgress,LearningAnalyticsDashboard,LearningPaths,QuizAnalytics}.razor`.
- `Pages/{Courses,CourseViewer,MyCertificates,MyCourses}.razor`.

### LMS.API endpoint coverage (already sufficient for most pages)

- Courses: `CoursesController` (CRUD, builder, publish).
- Media: `MediaController` (`POST /api/media/upload`, `GET /api/media/download`, `DELETE /api/media`).
- Assignments: `AssignmentsController` (user/all assignments, assign, cancel).
- Progress/Completion: `ProgressController` (`GET/PUT /api/progress/{userId}/{courseId}`, `.../complete`).
- Learning (learner-facing): `LearningController` (my-courses, enroll, start, progress, complete).
- Analytics: `AnalyticsController` (`/api/lms/analytics/...` quiz analytics, learner history, CSV export).
- Learning Paths: `LearningPathsController` (`/api/lms/learning-paths`).
- Gamification: `GamificationController` (`/api/lms/gamification/stats/{employeeId}`, leaderboard - leaderboard is TODO).
- Reports: `ReportsController` (`/api/lms/reports/generate`, PDF export).
- **Gap**: No explicit Quiz CRUD controller — quizzes are nested under `Course`/`Lesson`
  via `CoursesController`'s builder endpoints (`GetCourseBuilderQuery`/`UpdateCourseCommand`),
  consistent with the `Quiz.LessonId`/`Quiz.CourseId` optional FK design. The ported
  `QuizEditor` should read/write quizzes as part of the course graph through those
  existing endpoints rather than needing a new controller, unless gap analysis during
  porting proves otherwise.

### Shell coupling to remove once porting is complete

- `frontend/BusinessAsUsual.Web/Services/LMSService.cs` (direct repositories) → delete;
  any shell page using `ILMSService` should link/navigate to the standalone LMS.Web
  app instead (shell integration mechanism TBD, see open question below).
- `frontend/BusinessAsUsual.Web/Controllers/LMSMediaController.cs` (direct
  Application/Infrastructure use) → delete; media upload is already served by
  `LMS.API`'s `MediaController`.
- `BusinessAsUsual.Web.csproj` references to `LMS.API`, `LMS.Infrastructure`,
  `LMS.Application`, `LMS.Domain` → remove.
- `Program.cs` `using LMS.Application;` / `using LMS.Infrastructure;` and any
  `AddLMSApplication()`/`AddLMSInfrastructure()` calls → remove.

### Progress log (LMS pass)

- [x] `services/LearningManagement/LMS.Web/Components/Shared/QuizEditor.razor` ported (verbatim UI/text).
- [x] `Course.Quizzes` navigation property added (course-level final test), `LMSDbContext` and
      `CourseRepository` updated to include/reconcile it alongside lesson-level quizzes.
- [x] `Builder.razor` wired for lesson quizzes ("📝 Lesson Quiz" under each lesson's content
      blocks) and a course-level "🏁 Final Test" section (left panel button + right panel editor).
      **User has verified this builds and tested successfully.**
- [x] `services/LearningManagement/LMS.Web/Components/Shared/QuizViewer.razor` ported (verbatim
      UI/text; also fixed a latent bug where the original frontend component defined
      `Dispose()` without `@implements IDisposable`, so its timer was never cleaned up by
      Blazor - added `@implements IDisposable` in the port).
- [x] `CourseDetail.razor` (learner-facing course page) updated: lessons are now expandable,
      showing `ContentBlockViewer` for content blocks and `QuizViewer` for lesson quizzes; a
      "Final Test" section renders `QuizViewer` for each course-level quiz. Uses a placeholder
      `EmployeeId = "admin"` pending real shell auth context flowing into LMS.Web (tracked as a
      follow-up, not in scope for this structural pass).
- [ ] Remaining frontend-only pages not yet ported: Analytics, Assignments, LearningPaths,
      QuizAnalytics, CourseManagement, LearnerProgress, MyCourses, MyCertificates,
      CertificateCard, MediaUploader, NotificationBell, File/Image/Video block renderers.
- [ ] Frontend duplicate (`frontend/BusinessAsUsual.Web/Modules/LMS/*`) not yet deleted.
- [ ] Shell LMS backend coupling (`LMSService.cs`, `LMSMediaController.cs`, csproj/Program.cs
      references) not yet removed.



Whether the shell keeps referencing `LMS.Web` for in-process Razor component
assembly loading, or switches to links/iframe to a standalone LMS.Web app, is
**undecided** per user direction ("not sure, revisit after LMS cleanup"). Do not
change this wiring as part of this pass — only remove the backend
(`Domain/Application/Infrastructure/API`) references, which are unambiguously wrong
regardless of that decision.

## Constraints carried over from original request

- UI text/strings must remain the same or equivalent after porting — this is a
  structural move, not a redesign.
- Do not resume the original breadcrumbs/side-menu/dashboard-cards/localization
  initiative until the LMS pass is complete and verified building.
