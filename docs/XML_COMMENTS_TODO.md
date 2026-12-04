# Files Needing XML Doc Comments (CS1591)

These files are in `frontend/BusinessAsUsual.Web` (the only project in the solution with
`GenerateDocumentationFile` enabled, which is why CS1591 warnings only surface here). Each
file below has one or more public types/members missing a `<summary>` XML doc comment.
List extracted from the `dotnet publish` warning output during a `docker compose up -d --build web` run.

## frontend/BusinessAsUsual.Web

- [ ] `Controllers/LMSMediaController.cs`
  - `LMSMediaController` (class)
  - `LMSMediaController(IMediaStorageService, UploadMediaCommandHandler, ILogger<LMSMediaController>)` (constructor)
  - `UploadMedia(IFormFile, string, Guid?, string?, string?)`
  - `GetMediaAsset(Guid)`
  - `DeleteMediaAsset(Guid)`

- [ ] `Services/AuthenticationService.cs`
  - `AuthenticationService.DefaultCompanyName`
  - `AuthenticationService.DefaultTenantDbName`

- [ ] `Services/CookieAuthenticationStateProvider.cs`
  - `CookieAuthenticationStateProvider(IHttpContextAccessor, AuthenticationService, IAccessTokenAccessor?)` (constructor)
  - `GetAuthenticationStateAsync()`
  - Note: also has a separate warning (CS1574) — `<see cref="UserSession"/>` in a doc comment could not be resolved; the referenced type name may have moved/renamed.

- [ ] `Services/LMSService.cs`
  - `LMSService` (class)
  - `LMSService(ICourseRepository, IAssignmentRepository, ICourseCompletionRepository, ICertificateRepository, ILearnerProgressRepository, ILogger<LMSService>)` (constructor)
  - `GetPublishedCoursesAsync()`
  - `GetMyCoursesAsync(string)`
  - `GetMyCompletionsAsync(string)`
  - `GetAdminStatsAsync()`
  - `GetRecentCoursesAsync(int)`
  - `GetRecentCompletionsAsync(int)`
  - `GetUserAssignmentsAsync(string)`
  - `GetProgressAsync(Guid)`
  - `GetUserCertificatesAsync(string)`
  - `UpdateProgressAsync(Guid, decimal, string?)`
  - `CourseDto` (class) and members: `Id`, `Title`, `Description`, `DifficultyLevel`, `EstimatedDuration`, `Status`, `CreatedAt`, `UpdatedAt`
  - `CompletionDto` (class) and members: `Id`, `CourseId`, `CourseTitle`, `UserId`, `UserName`, `CompletedAt`, `Score`, `CertificateIssued`
  - `AdminStatsDto` (class) and members: `TotalCourses`, `ActiveAssignments`, `Completions`, `CompletionRate`
  - `AssignmentDto` (class) and members: `Id`, `CourseId`, `CourseTitle`, `UserId`, `AssignedDate`, `DueDate`, `Status`, `IsMandatory`, `PercentComplete`
  - `ProgressDto` (class) and members: `Id`, `AssignmentId`, `PercentComplete`, `StartedDate`, `CompletionDate`, `Score`, `TimeSpentMinutes`, `CurrentModule`, `LastAccessedDate`
  - `CertificateDto` (class) and members: `Id`, `CertificateNumber`, `CourseTitle`, `UserId`, `IssuedDate`, `ExpirationDate`, `Score`, `Status`, `CertificateUrl`

- [ ] `Services/PlatformTenantContextAdapter.cs`
  - `PlatformTenantContextAdapter(ITenantContext)` (constructor)
  - `CompanyId`
  - `UserId`
  - `IsResolved`

- [ ] `Services/TenantContextCircuitHandler.cs`
  - `TenantContextCircuitHandler(ITenantContext, ITenantContextAccessor, IHttpContextAccessor, ILogger<TenantContextCircuitHandler>)` (constructor)
  - `OnCircuitOpenedAsync(Circuit, CancellationToken)`
  - `OnConnectionUpAsync(Circuit, CancellationToken)`

- [ ] `Services/TenantDatabaseResetService.cs`
  - `TenantDatabaseResetService(IServiceProvider, IHttpClientFactory, ILogger<TenantDatabaseResetService>)` (constructor)

- [ ] `Themes/CustomThemeDefinition.cs`
  - `Name`
  - `Light`
  - `Dark`
  - `CreateDefault(MudTheme)`
  - `ToMudTheme()`

## Notes

- This list was generated from a single build's warning output and may not be exhaustive —
  some files/members could have warnings that only surface once other warnings are fixed,
  or on an incremental vs. clean build. Run a clean build
  (`dotnet build frontend/BusinessAsUsual.Web/BusinessAsUsual.Web.csproj -c Release`) and
  re-grep for `warning CS1591` to get a fully up-to-date list before starting.
- Also worth revisiting: `Services/CookieAuthenticationStateProvider.cs` line ~20's
  `<see cref="UserSession"/>` (CS1574) — the referenced type apparently no longer resolves
  and the cref should be updated or removed.
