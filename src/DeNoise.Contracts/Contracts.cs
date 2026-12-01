namespace DeNoise.Contracts;

// DTOs of the application API (06). camelCase on the wire; the OpenAPI document generated from DeNoise.Api is the contract.

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, string? NextCursor, int? Total);

public sealed record TeamRef(Guid Id, string Name);
public sealed record UserRef(Guid Id, string Username, string DisplayName);

public sealed record EpisodeListItem(
    Guid Id, string Severity, string? Summary, string? ResourceName, string? Service, string? Environment,
    string ConditionState, string HandlingState, TeamRef? OwningTeam, UserRef? Assignee,
    DateTimeOffset FirstSeen, DateTimeOffset LastSeen, int OccurrenceCount, bool OccurrenceCountExact,
    DateTimeOffset? AckDeadlineAt, bool AckOverdue, DateTimeOffset? NextEscalationAt, DateTimeOffset? AutoResolveAt, bool AutoResolveSuspended,
    string CoverageState, bool Stale, DateTimeOffset? SuppressedUntil, bool DeliveryFailure, Guid? GroupId, bool RoutingCorrectionRequired,
    Guid IntegrationId, string IntegrationName, string AccessScope, bool IsActionable, DateTimeOffset? ClosedAt, string? ClosureReason, string? ResolutionEvidence, int Version,
    int ReopenCount = 0, bool Flapping = false, DateTimeOffset? ClosureHoldUntil = null,
    Guid? DependsOnEpisodeId = null, bool DependencyReleased = false, int Dependents = 0);

public sealed record IdentityComponentDto(string Name, string Value);
public sealed record RoutingDto(Guid? RuleId, string? RuleName, string? Why);
public sealed record ClosureDto(string Reason, string? Evidence, string? Note, DateTimeOffset? At, UserRef? By, string? RestoredFromReason);
public sealed record TimerDto(string Kind, DateTimeOffset At, string Status);
public sealed record LifecycleDto(string? Profile, int? PolicyVersion, DateTimeOffset? AutoResolveAt, bool Suspended);

public sealed record EpisodeDetail(
    EpisodeListItem Item, string? SourceAlertId, string Fingerprint, IReadOnlyList<IdentityComponentDto> IdentityComponents, LifecycleDto Lifecycle,
    RoutingDto Routing, ClosureDto? Closure, string? SourceUrl, string? RunbookUrl, bool RawPayloadAvailable, Guid? PreviousEpisodeId,
    IReadOnlyList<TimerDto> Timers, string Explanation, DateTimeOffset? AcknowledgedAt, UserRef? AcknowledgedBy, string? IdentityConfidence);

public sealed record TimelineEntry(Guid Id, DateTimeOffset At, string Kind, string Source, UserRef? Actor, Guid? EventId, string? Detail, string? DeliveryStatus, string? DestinationName);

public sealed record RelatedEpisodes(Guid? PreviousEpisodeId, Guid? NextEpisodeId, IReadOnlyList<EpisodeListItem> SameIdentity, IReadOnlyList<EpisodeListItem> GroupMembers,
    EpisodeListItem? DependsOn = null, IReadOnlyList<EpisodeListItem>? Dependents = null);

public sealed record AckRequest(bool Force = false);
public sealed record AssignRequest(Guid? TeamId, Guid? UserId);
public sealed record NoteRequest(string Text);
public sealed record CloseRequest(string Reason);
public sealed record RestoreRequest(string? Reason);
public sealed record SilenceRequest(DateTimeOffset Until, string Reason);
public sealed record BulkRequest(IReadOnlyList<Guid> Ids, string Action, System.Text.Json.JsonElement? Params);
public sealed record BulkItemResult(Guid Id, bool Ok, ProblemDto? Problem);
public sealed record BulkResponse(IReadOnlyList<BulkItemResult> Results);

public sealed record ProblemDto(string Type, int Status, string Title, string? Detail);

public sealed record LoginRequest(string Username, string Password, bool KeepSignedIn = false);
public sealed record ChangePasswordRequest(string Current, string New);
/// <summary><c>Local</c> is <c>Auth:Local:Enabled</c>: when false the login page shows a break-glass link instead of the password form. <c>Oidc</c> is null unless SSO is configured.</summary>
public sealed record ProvidersResponse(bool Local, OidcProvider? Oidc, bool SelfServiceReset);
/// <summary><c>LoginUrl</c> starts the server-side authorization code flow (<c>GET /auth/oidc/start</c>); append <c>?returnTo=</c> with a local path.</summary>
public sealed record OidcProvider(string DisplayName, string LoginUrl);

/// <summary>White-label settings for the UI (ADR-19). Anonymous: the login page needs them. Accents are <c>#RRGGBB</c> or null (built-in).</summary>
public sealed record BrandingResponse(string ProductName, string? LogoUrl, string? AccentColor, string? AccentColorDark);

/// <summary>What is running: the release tag the image was built from (<c>v1.4.0</c>), or <c>dev</c> for a local build.</summary>
public sealed record AboutResponse(string Version);
public sealed record CsrfResponse(string Token);

public sealed record MeResponse(Guid Id, string Username, string DisplayName, string? Email, IReadOnlyList<string> Roles, IReadOnlyList<string> Scopes,
    IReadOnlyList<string> Permissions, IReadOnlyList<TeamRef> Teams, bool MustChangePassword, string Credential);

public sealed record UserSummary(Guid Id, string Username, string DisplayName, string? Email, IReadOnlyList<string> Roles, IReadOnlyList<string> Scopes,
    string AuthProvider, bool Disabled, bool Locked, bool MustChangePassword, DateTimeOffset? LastLoginAt, DateTimeOffset CreatedAt, int Version,
    bool LocalOnly = false, DateTimeOffset? RolesProjectedAt = null);
public sealed record CreateUserRequest(string Username, string DisplayName, string? Email, string[] Roles, string[] Scopes);
/// <summary><c>LocalOnly</c> (platform_admin only) exempts the account from Entra projection and keeps its password usable when local sign-in is disabled.</summary>
public sealed record UpdateUserRequest(string? DisplayName, string? Email, string[]? Roles, string[]? Scopes, bool? LocalOnly = null);
public sealed record TemporaryPasswordResponse(UserSummary User, string TemporaryPassword);

public sealed record TokenSummary(Guid Id, string Name, string KeyId, IReadOnlyList<string> Scopes, DateTimeOffset? ExpiresAt, DateTimeOffset? LastUsedAt, DateTimeOffset CreatedAt);
public sealed record CreateTokenRequest(string Name, string[] Scopes, DateTimeOffset? ExpiresAt);
public sealed record TokenCreatedResponse(TokenSummary Token, string Plaintext);
public sealed record SessionSummary(string Id, DateTimeOffset CreatedAt, DateTimeOffset LastSeenAt, DateTimeOffset ExpiresAt, string? Ip, string? UserAgent, bool Current);

public sealed record TeamSummary(Guid Id, string Name, IReadOnlyList<string> AccessScopes, bool IsTriage, Guid? FallbackTeamId, Guid? DefaultEscalationPolicyId, int MemberCount, int Version);
public sealed record CreateTeamRequest(string Name, string[] AccessScopes, bool IsTriage = false, Guid? FallbackTeamId = null, Guid? DefaultEscalationPolicyId = null);

/// <summary>One configured environment class (ADR-17). <c>inDefaultView</c> marks the classes the queue opens on (spec §15.5: production and unknown).</summary>
public sealed record EnvironmentDto(string Key, string Label, int SortOrder, bool BuiltIn, bool InDefaultView, int Version);
public sealed record CreateEnvironmentRequest(string Key, string Label, int? SortOrder = null);
public sealed record UpdateEnvironmentRequest(string? Label = null, int? SortOrder = null);
public sealed record TeamOverview(TeamSummary Team, int Unassigned, int AckOverdue, int AcknowledgedActive, int Stale, int OpenTotal, IReadOnlyList<EpisodeListItem> UnassignedItems, IReadOnlyList<EpisodeListItem> OverdueItems);

public sealed record SavedFilterDto(Guid Id, string Name, string Query);
public sealed record SaveFilterRequest(string Name, string Query);

public sealed record IntegrationSummary(Guid Id, string Name, string Type, string AccessScope, Guid? OwnerTeamId, string IngestKeyId, bool Active, bool Shadow, int Version, DateTimeOffset ActivatedAt,
    bool HmacConfigured = false, HmacSettings? Hmac = null, string Capabilities = "{}", string Coverage = "{}", string ProfileDefaults = "{}", IReadOnlyList<string>? IpAllowList = null,
    bool StateQuery = false, string? AtlasGroupId = null, string? AtlasBaseUrl = null, bool AtlasCredentials = false);
/// <summary>Webhook signature settings (07 §3): algorithm sha1|sha256, header name, encoding base64|hex, whether a missing signature is refused.</summary>
public sealed record HmacSettings(string Algorithm = "sha1", string Header = "X-MMS-Signature", string Encoding = "base64", bool Required = false);
public sealed record CreateIntegrationRequest(string Name, string Type, string AccessScope, Guid? OwnerTeamId,
    string? HmacSecret = null, HmacSettings? Hmac = null, string? Capabilities = null, string? Coverage = null, string? ProfileDefaults = null);
/// <summary>Atlas Admin API access for <c>queryable_state</c> and <c>api_probe</c>; the keys are stored encrypted and never returned.</summary>
public sealed record AtlasApiCredentials(string GroupId, string PublicKey, string PrivateKey, string? BaseUrl = null);
public sealed record UpdateIntegrationRequest(string? Name = null, string? AccessScope = null, Guid? OwnerTeamId = null, bool ClearOwnerTeam = false,
    string? Capabilities = null, string? Coverage = null, string? ProfileDefaults = null, string[]? IpAllowList = null,
    string? HmacSecret = null, HmacSettings? Hmac = null, bool ClearHmac = false, AtlasApiCredentials? AtlasApi = null, bool? Active = null, bool? Shadow = null);

public sealed record MappingVersionDto(Guid MappingId, int Version, Guid IntegrationId, string? Name, int Order, bool Active, DateTimeOffset? ActivatedAt, DateTimeOffset? DeactivatedAt,
    int IdentityVersion, string? CreatedBy, DateTimeOffset CreatedAt, string? Yaml, System.Text.Json.JsonElement? Samples);
/// <summary><c>samples</c>: <c>[{ name?, body, headers?, expected: { field: value } }]</c> — verified on save and again on activation (07 §1).</summary>
public sealed record CreateMappingRequest(string Yaml, string? Name = null, int? Order = null, Guid? MappingId = null, System.Text.Json.JsonElement? Samples = null);
public sealed record ReferenceMappingDto(string Name, int Order, string Yaml, System.Text.Json.JsonElement Samples);
/// <summary>Preview inputs: stored raw events by id and/or one pasted body; <c>yaml</c> previews an unsaved draft instead of a stored version.</summary>
public sealed record MappingPreviewRequest(Guid[]? RawEventIds = null, System.Text.Json.JsonElement? Body = null, Dictionary<string, string>? Headers = null, string? Yaml = null, bool IncludeRouting = true);
public sealed record RoutingPreviewDto(Guid? TeamId, string? TeamName, Guid? RuleId, string? RuleName, bool CorrectionRequired, string Why);
public sealed record MappingPreviewItemDto(string Source, bool Applies, bool Ok, string? Error, string? ErrorField, Dictionary<string, string?> Fields,
    IReadOnlyList<IdentityComponentDto> Identity, string? Fingerprint, string? DeliveryKey, string? LifecycleProfileHint, RoutingPreviewDto? Routing);
public sealed record MappingPreviewResponse(int MappingVersion, IReadOnlyList<MappingPreviewItemDto> Items);
public sealed record MappingFailureDto(Guid Id, Guid EventId, DateTimeOffset ReceivedAt, int? MappingVersion, string Error, string? Field, bool Quarantined, DateTimeOffset? ResolvedAt, string? RawExcerpt);
/// <summary><c>mode</c>: <c>retry_failed</c> (quarantined events, optionally a subset) or <c>historical</c> (raw events in [from, to)); <c>preview</c> is the synchronous mapping preview.</summary>
public sealed record StartReplayRequest(string Mode, Guid IntegrationId, Guid[]? EventIds = null, DateTimeOffset? From = null, DateTimeOffset? To = null, int? MappingVersion = null, int Limit = 5000);
public sealed record ReplayStatus(Guid JobId, string Status, string Mode, Guid IntegrationId, int Attempts, string? LastError, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, System.Text.Json.JsonElement? Result);
public sealed record IntegrationCreatedResponse(IntegrationSummary Integration, string IngestPath, string IngestToken);

public sealed record PolicyVersionDto(Guid Id, string Kind, int Version, string? Name, bool Active, DateTimeOffset? ActivatedAt, DateTimeOffset? DeactivatedAt, string? CreatedBy, DateTimeOffset CreatedAt, string? Yaml);
public sealed record CreatePolicyRequest(string Yaml, Guid? PolicyId, string? Name);
public sealed record RollbackRequest(int ToVersion);

public sealed record DestinationSummary(Guid Id, string Name, string ChannelType, Guid? TeamId, string? Method, IReadOnlyList<string> EventTypes, Guid FallbackDestinationId, bool Active,
    DateTimeOffset? LastSuccessAt, DateTimeOffset? LastFailureAt, int ConsecutiveFailures, IReadOnlyList<string>? EmailTo, string? UrlMasked, int Version,
    Guid? BodyTemplateId = null, string? Timeout = null, bool HasHeaders = false, bool HasSigningSecret = false);
public sealed record CreateDestinationRequest(string Name, string ChannelType, Guid? TeamId, Guid? FallbackDestinationId, string? Url, string Method = "POST",
    Dictionary<string, string>? Headers = null, string? SigningSecret = null, string? Timeout = null, string[]? EventTypes = null, string[]? EmailTo = null);
public sealed record CreateDestinationPairRequest(CreateDestinationRequest Primary, CreateDestinationRequest Fallback);
public sealed record DestinationCreatedResponse(DestinationSummary Destination, string? SigningSecret);
public sealed record DestinationPairResponse(DestinationCreatedResponse Primary, DestinationCreatedResponse Fallback);
public sealed record DeliveryAttemptDto(Guid Id, Guid OutboxId, DateTimeOffset AttemptedAt, string Channel, string Outcome, int? HttpStatus, int LatencyMs, string? Error, bool UsedFallback, string? ResponseExcerpt);

public sealed record ChangeEventDto(string Type, long Id, string Scope, System.Text.Json.JsonElement Data);

// --- Milestone 5: lifecycle impact, integration health, hub health ---
public sealed record PolicyImpactSampleDto(Guid EpisodeId, string? Summary, string Severity, DateTimeOffset LastSeen, DateTimeOffset? CurrentAutoResolveAt, DateTimeOffset? ProposedAutoResolveAt, string Note);
public sealed record PolicyImpactDto(string Kind, Guid PolicyId, int Version, int AffectedOpenEpisodes, IReadOnlyList<PolicyImpactSampleDto> Sample, string Explanation);
public sealed record IntegrationHealth(Guid IntegrationId, string Name, bool CoverageConfigured, string CoverageState, DateTimeOffset? CoverageSince, DateTimeOffset? LastSignalAt, int ConsecutiveSuccesses,
    Guid? CoverageEpisodeId, DateTimeOffset? LastProcessedAlertAt, int AcceptedLast15m, int MappingFailuresLast15m, int PendingNormalise, DateTimeOffset? OldestPendingSince, int SuspendedAutoResolve, int OpenEpisodes);
public sealed record HubComponent(string Component, string Instance, DateTimeOffset LastSeen, bool Healthy);
public sealed record QueueDepth(string Kind, int Pending, int Reserved, int Suspended, int Failed, DateTimeOffset? OldestPending);
public sealed record DeadmanStatus(bool Configured, DateTimeOffset? LastPingAt, bool Ok);
public sealed record HubHealth(DateTimeOffset At, bool DatabaseOk, IReadOnlyList<HubComponent> Components, IReadOnlyList<QueueDepth> Queues, int OutboxPending, DateTimeOffset? OutboxOldestPending, int OutboxFailed, int JobsFailed, DeadmanStatus Deadman);
public sealed record HubFailure(Guid Id, string Source, string Type, DateTimeOffset At, int Attempts, string? LastError, Guid? EpisodeId);

// --- Milestone 6: heartbeats ---
public sealed record HeartbeatScheduleDto(string Kind, string? Interval, string? Cron, string? Timezone, string Description);
public sealed record HeartbeatSummary(Guid Id, string Name, string? Description, string AccessScope, TeamRef? OwningTeam, Guid? AssigneeId, HeartbeatScheduleDto Schedule, string Grace,
    string SeverityOnMiss, Guid? RoutingPolicyId, Guid? BindsToIntegrationId, string? BoundIntegrationName, int RecoverySuccessesRequired, bool AutoPauseDuringMaintenance, string State,
    DateTimeOffset? ExpectedNext, DateTimeOffset? LastPingAt, string? LastPingIp, string? LastRunDuration, Guid? PausedBy, DateTimeOffset? PausedAt, string? PauseReason, bool PausedByMaintenance,
    Guid? MissEpisodeId, string KeyId, DateTimeOffset TokenRotatedAt, int Version, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
public sealed record HeartbeatRunDto(long Seq, DateTimeOffset? StartedAt, DateTimeOffset FinishedAt, string Kind, int? ExitCode, string? Body, string? SourceIp);
public sealed record HeartbeatDetail(HeartbeatSummary Heartbeat, IReadOnlyList<HeartbeatRunDto> LastRuns, IReadOnlyList<DateTimeOffset> NextRuns);
public sealed record HeartbeatScheduleRequest(string Kind, string? Interval, string? Cron, string? Timezone);
public sealed record HeartbeatRequest(string Name, string? Description, Guid OwningTeamId, Guid? AssigneeId, HeartbeatScheduleRequest Schedule, string Grace, string SeverityOnMiss,
    Guid? RoutingPolicyId, Guid? BindsToIntegrationId, int RecoverySuccessesRequired = 1, bool AutoPauseDuringMaintenance = true, string? AccessScope = null);
public sealed record HeartbeatCreatedResponse(HeartbeatSummary Heartbeat, string PingUrl);
public sealed record PingUrlResponse(string PingUrl);
public sealed record PauseHeartbeatRequest(string Reason);
public sealed record SchedulePreviewRequest(HeartbeatScheduleRequest Schedule, int Count = 5);
public sealed record SchedulePreviewResponse(IReadOnlyList<DateTimeOffset> NextRuns, string Description);
public sealed record HeartbeatImportRequest(string Yaml, bool DryRun = true);
public sealed record HeartbeatImportEntryDto(string Name, string Action, Guid? HeartbeatId, IReadOnlyList<string> Changes, string? PingUrl);
public sealed record HeartbeatImportResponse(bool DryRun, IReadOnlyList<HeartbeatImportEntryDto> Entries, IReadOnlyList<string> Errors);

// --- Milestone 7: webhook templates and destination management ---
public sealed record WebhookTemplateDto(Guid Id, int Version, string Name, string? Description, string Format, string ContentType, bool Builtin, bool Active, DateTimeOffset? ActivatedAt, DateTimeOffset? DeactivatedAt, string? CreatedBy, DateTimeOffset CreatedAt, string? Body, string? SampleOutput);
public sealed record CreateTemplateRequest(string Name, string Format, string Body, string? ContentType = null, string? Description = null, Guid? TemplateId = null, System.Text.Json.JsonElement? SampleEvent = null);
public sealed record RenderTemplateRequest(Guid? EpisodeId = null, System.Text.Json.JsonElement? SampleEvent = null);
public sealed record RenderDraftRequest(string Format, string Body, string? ContentType = null, System.Text.Json.JsonElement? SampleEvent = null);
public sealed record RenderedTemplateResponse(string Body, string ContentType);
public sealed record UpdateDestinationRequest(string? Name = null, Guid? TeamId = null, Guid? FallbackDestinationId = null, string? Url = null, string? Method = null, Dictionary<string, string>? Headers = null,
    bool RotateSigningSecret = false, string? Timeout = null, string[]? EventTypes = null, string[]? EmailTo = null, Guid? BodyTemplateId = null, bool ClearBodyTemplate = false, bool? Active = null);
public sealed record DestinationUpdatedResponse(DestinationSummary Destination, string? SigningSecret);
public sealed record TestSendResponse(string Outcome, int? HttpStatus, int LatencyMs, string? Error, string? ResponseExcerpt, string RenderedBody, string ContentType);
public sealed record RevealUrlRequest(string Password);
public sealed record RevealUrlResponse(string? Url, Dictionary<string, string> Headers);

public sealed record SuppressionDto(Guid Id, string Kind, string? Name, System.Text.Json.JsonElement Scope, string ScopeText, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string TimeZone, string Window,
    string Reason, bool AutoPauseHeartbeats, string? CreatedBy, DateTimeOffset CreatedAt, DateTimeOffset? CancelledAt, DateTimeOffset? StartedAt, DateTimeOffset? SummarySentAt, bool Active);
/// <summary>Either instants (<c>startsAt</c>/<c>endsAt</c>) or wall-clock times in <c>timeZone</c> (<c>startsLocal</c>/<c>endsLocal</c>, no offset); the zone is always required.</summary>
public sealed record CreateSuppressionRequest(string Kind, System.Text.Json.JsonElement Scope, string TimeZone, string Reason, DateTimeOffset? StartsAt = null, DateTimeOffset? EndsAt = null,
    DateTime? StartsLocal = null, DateTime? EndsLocal = null, bool AutoPauseHeartbeats = true, string? Name = null);
public sealed record SuppressionEndedResponse(int EpisodesReleased, int NotificationsMuted, int TeamsSummarised, int SummaryRows);
public sealed record AlertGroupDto(Guid Id, string AccessScope, Guid RuleId, System.Text.Json.JsonElement KeyValues, DateTimeOffset OpenedAt, DateTimeOffset WindowEndsAt, string Severity, int MemberCount, DateTimeOffset? ClosedAt,
    DateTimeOffset? HardEndAt = null, DateTimeOffset? LastMemberAt = null, int ExtensionCount = 0, int AdoptedCount = 0, DateTimeOffset? DigestNextAt = null, DateTimeOffset? DigestLastAt = null, Guid? ContinuedFromGroupId = null,
    IReadOnlyList<Guid>? AdoptedEpisodeIds = null);

// --- Milestone 10: config-as-code and the audit log ---
public sealed record ConfigImportRequest(string Yaml, bool DryRun = true);
public sealed record ConfigImportEntryDto(string Kind, Guid PolicyId, string? Name, string Action, int? Version, IReadOnlyList<string> Changes);
public sealed record ConfigImportResponse(bool DryRun, IReadOnlyList<ConfigImportEntryDto> Entries, IReadOnlyList<string> Errors, bool HasChanges);
public sealed record AuditEntryDto(Guid Id, DateTimeOffset At, string ActorType, string ActorId, string? ActorDisplay, string Action, string TargetType, string TargetId, string? AccessScope,
    System.Text.Json.JsonElement? Before, System.Text.Json.JsonElement? After, string? Reason, string CorrelationId, string? RequestIp);

// --- Milestone 11: retention and hub health ---
public sealed record RetentionReportDto(DateTimeOffset At, DateTimeOffset RawBoundary, IReadOnlyList<string> DroppedPartitions, IReadOnlyDictionary<string, int> Deleted, long DurationMs, int TotalDeleted);
public sealed record RetentionSettingsDto(int RawDays, int NormalisedClosedDays, int EpisodeClosedMonths, int DeliveryAttemptDays, int AuditMonths, int SessionExpiredDays, int LoginAttemptDays, int BatchSize, int RunAtUtcHour);
public sealed record RetentionStatusDto(RetentionSettingsDto Settings, DateTimeOffset RawBoundary, DateOnly? OldestPartition, DateOnly? NewestPartition, int PartitionCount, RetentionReportDto? LastRun, DateTimeOffset NextRunAt);

// --- Milestone 12: shadow mode divergence report ---
public sealed record DivergenceSampleDto(Guid EpisodeId, string? Summary, string Severity, DateTimeOffset LastSeen, string Outcome, string? Detail);
public sealed record DivergenceReportDto(Guid IntegrationId, DateTimeOffset At, bool Supported, string? Detail, int OpenEpisodes, int Agree, int Diverged, int Unknown,
    double? DivergenceShare, double Threshold, bool? WithinThreshold, IReadOnlyList<DivergenceSampleDto> Samples, long DurationMs);
