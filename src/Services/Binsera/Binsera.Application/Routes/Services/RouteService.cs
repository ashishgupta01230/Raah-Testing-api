using System.Text.Json;
using System.Text.RegularExpressions;
using Binsera.Core.Audit.Contracts;
using Binsera.Core.Audit.Enums;
using Binsera.Core.Cities.Contracts;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Members.Contracts.Gateways;
using Binsera.Core.Members.Enums;
using Binsera.Core.Routes.Contracts;
using Binsera.Core.Routes.Contracts.Gateways;
using Binsera.Core.Routes.Domain.Raah;
using Binsera.Core.Routes.Enums;
using Binsera.Core.Routes.Models.Raah;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Routes.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class RouteService(
        IUnitOfWork unitOfWork,
        IMemberStatusService memberStatusService,
        IMemberIdentityService identityService,
        IMemberProfileGateway memberProfileGateway,
        ICityDirectory cityDirectory,
        ICityRequestService cityRequestService,
        IAppConfigReader config,
        IAuditService auditService,
        IRouteNumberGenerator routeNumberGenerator,
        IPointMatchService pointMatchService,
        IMatchingEngineGateway matchingEngineGateway,
        ILeadWithdrawalGateway leadWithdrawalGateway,
        IPendingRequestGateway pendingRequestGateway) : IRouteService, IRoutePublicReader
    {
        private const int DefaultMinPoints = 2;
        private const int DefaultMaxPoints = 5;
        private const int DefaultDuplicateThreshold = 70;
        private const int PointMinLength = 2;
        private const int PointMaxLength = 100;

        private static readonly string[] DefaultDays = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
        private static readonly Regex PointAllowed = new(@"^[A-Za-z0-9 .,\-'/&()]+$", RegexOptions.Compiled);
        private static readonly Regex DigitRun = new(@"\d{10,}", RegexOptions.Compiled);

        private readonly IRepository<Route> _routeRepository = unitOfWork.Repository<Route>();
        private readonly IRepository<RouteVersion> _versionRepository = unitOfWork.Repository<RouteVersion>();
        private readonly IRepository<RouteLeg> _legRepository = unitOfWork.Repository<RouteLeg>();
        private readonly IRepository<RoutePoint> _pointRepository = unitOfWork.Repository<RoutePoint>();
        private readonly IRepository<RouteLegDay> _dayRepository = unitOfWork.Repository<RouteLegDay>();

        public async Task<ProfileResult<RouteDto>> GetCurrentAsync(long memberId, CancellationToken ct = default)
        {
            var routes = await _routeRepository.TableNoTracking
                .Where(x => x.MemberId == memberId)
                .OrderByDescending(x => x.ModifiedDate ?? x.CreatedDate)
                .ToListAsync(ct);

            var route = routes.FirstOrDefault(x => x.Status == RouteStatus.Active)
                ?? routes.FirstOrDefault(x => x.Status == RouteStatus.Draft)
                ?? routes.FirstOrDefault();

            if (route == null)
                return ProfileResult<RouteDto>.Ok(null);

            var version = await GetVersionForDisplayAsync(route, ct);
            return ProfileResult<RouteDto>.Ok(await BuildRouteDtoAsync(route, version, ct));
        }

        public async Task<ProfileResult<RouteOptionsDto>> GetOptionsAsync(long memberId, CancellationToken ct = default)
        {
            var profile = await memberProfileGateway.GetRoleAndVehicleAsync(memberId, ct);
            var maxPoints = config.GetInt(RaahConfigKeys.RouteMaxPoints, DefaultMaxPoints);
            var days = GetAllowedDays();

            var options = new RouteOptionsDto
            {
                MinPoints = config.GetInt(RaahConfigKeys.RouteMinPoints, DefaultMinPoints),
                MaxPoints = maxPoints,
                MaxIntermediate = Math.Max(0, maxPoints - 2),
                Days = days.Select(x => new RouteOptionItemDto { Value = x, Label = x }).ToList(),
                ReturnLegRequired = config.GetInt(RaahConfigKeys.RouteReturnRequired, 0) == 1,
                DuplicateThreshold = config.GetInt(RaahConfigKeys.RouteDuplicateThreshold, DefaultDuplicateThreshold),
                Vehicle = profile?.JourneyRole == JourneyRole.Raahi ? profile.VehicleType?.ToString() : null,
                PointMin = PointMinLength,
                PointMaxLength = PointMaxLength
            };

            return ProfileResult<RouteOptionsDto>.Ok(options);
        }

        public async Task<ProfileResult<IReadOnlyList<CityDto>>> GetCitiesAsync(string search, CancellationToken ct = default)
        {
            var cities = await cityDirectory.GetActiveCitiesAsync(search, ct);
            var result = cities
                .Select(x => new CityDto { Id = x.Id, Name = x.Name })
                .ToList();

            return ProfileResult<IReadOnlyList<CityDto>>.Ok(result);
        }

        public async Task<ProfileResult<RouteDto>> CreateDraftAsync(long memberId, string actorName, CancellationToken ct = default)
        {
            var status = await memberStatusService.GetStatusAsync(memberId, ct);
            if (!string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
                return ProfileResult<RouteDto>.Fail(403, "MEMBER_NOT_ACTIVE", "Verify your email to manage your route.");

            var existingDraft = await _routeRepository.Table
                .Where(x => x.MemberId == memberId && x.Status == RouteStatus.Draft)
                .OrderByDescending(x => x.CreatedDate)
                .FirstOrDefaultAsync(ct);

            if (existingDraft != null)
            {
                var existingVersion = await GetVersionForDisplayAsync(existingDraft, ct);
                return ProfileResult<RouteDto>.Ok(await BuildRouteDtoAsync(existingDraft, existingVersion, ct));
            }

            var profile = await memberProfileGateway.GetRoleAndVehicleAsync(memberId, ct);
            if (profile?.JourneyRole == null)
                return ProfileResult<RouteDto>.Fail(400, "ROUTE_TYPE_LOCKED", "Complete your profile before creating a route.");

            var route = Route.Create(
                memberId,
                profile.JourneyRole == JourneyRole.Raahi ? RouteType.Raahi : RouteType.Saathi,
                await routeNumberGenerator.NextAsync(ct));

            await _routeRepository.Save(route);

            var version = RouteVersion.Create(route.Id, 1, RouteChangeReason.Created);
            await _versionRepository.Save(version);

            await auditService.LogAsync(AuditEventType.RouteCreated,
                "Member created a route draft.", route.Id, "Route", memberId, actorName,
                JsonSerializer.Serialize(new { routeNumber = route.RouteNumber, routeType = route.RouteType.ToString() }));

            return ProfileResult<RouteDto>.Ok(await BuildRouteDtoAsync(route, version, ct), 201);
        }

        public async Task<ProfileResult<RouteDto>> GetByIdAsync(long memberId, long routeId, CancellationToken ct = default)
        {
            var route = await GetOwnedRouteAsync(memberId, routeId, ct);
            if (route == null)
                return ProfileResult<RouteDto>.Fail(404, "ROUTE_NOT_FOUND", "Route not found.");

            var version = await GetVersionForDisplayAsync(route, ct);
            return ProfileResult<RouteDto>.Ok(await BuildRouteDtoAsync(route, version, ct));
        }

        public async Task<ProfileResult<RouteDto>> SaveAsync(long memberId, string actorName, long routeId, SaveRouteRequest request, CancellationToken ct = default)
        {
            var route = await GetOwnedRouteAsync(memberId, routeId, ct);
            if (route == null)
                return ProfileResult<RouteDto>.Fail(404, "ROUTE_NOT_FOUND", "Route not found.");

            if (route.Status == RouteStatus.UnderReview)
                return ProfileResult<RouteDto>.Fail(409, "ROUTE_UNDER_REVIEW", "This route is under review. You cannot change it for now.");

            var isActiveEdit = route.Status == RouteStatus.Active;
            if (route.Status != RouteStatus.Draft && !isActiveEdit)
                return ProfileResult<RouteDto>.Fail(409, "ROUTE_NOT_EDITABLE", "This route cannot be edited now.");

            if (request?.Going == null)
                return ProfileResult<RouteDto>.Fail(400, "ROUTE_POINT_COUNT", "A leg needs at least 2 points, including Start and End.");

            var maxPoints = config.GetInt(RaahConfigKeys.RouteMaxPoints, DefaultMaxPoints);
            var minPoints = config.GetInt(RaahConfigKeys.RouteMinPoints, DefaultMinPoints);
            var threshold = config.GetInt(RaahConfigKeys.RouteDuplicateThreshold, DefaultDuplicateThreshold);
            var allowedDays = GetAllowedDays();
            var requireComplete = isActiveEdit;

            var going = BuildLeg(request.Going, requireComplete, minPoints, maxPoints, threshold, allowedDays);
            if (!going.Ok)
                return ProfileResult<RouteDto>.Fail(400, going.ErrorCode, going.Message);

            NormalizedLeg returnLeg = null;
            if (request.Return != null)
            {
                var builtReturn = BuildLeg(request.Return, requireComplete, minPoints, maxPoints, threshold, allowedDays);
                if (!builtReturn.Ok)
                    return ProfileResult<RouteDto>.Fail(400, builtReturn.ErrorCode, builtReturn.Message);
                returnLeg = builtReturn.Leg;
            }

            var cities = await ValidateCitiesAsync(request.StartCityId, request.EndCityId, ct);
            if (!cities.Ok)
                return ProfileResult<RouteDto>.Fail(400, cities.ErrorCode, cities.Message);

            if (isActiveEdit)
                return await SaveActiveEditAsync(route, going.Leg, returnLeg, request, cities, actorName, ct);

            return await SaveDraftAsync(route, going.Leg, returnLeg, request, cities, actorName, ct);
        }

        public async Task<ProfileResult<ValidatePointsResultDto>> ValidatePointsAsync(long memberId, long routeId, ValidatePointsRequest request, CancellationToken ct = default)
        {
            var route = await GetOwnedRouteAsync(memberId, routeId, ct);
            if (route == null)
                return ProfileResult<ValidatePointsResultDto>.Fail(404, "ROUTE_NOT_FOUND", "Route not found.");

            var threshold = config.GetInt(RaahConfigKeys.RouteDuplicateThreshold, DefaultDuplicateThreshold);
            var result = new ValidatePointsResultDto();
            var points = request?.Points ?? Array.Empty<string>();

            for (var i = 0; i < points.Length; i++)
            {
                var name = NormalizePoint(points[i]);
                var item = new PointValidationDto { Order = i + 1, Name = name };
                var error = ValidatePointText(name);
                if (error != null)
                {
                    item.ErrorCode = error.Value.Code;
                    item.Message = error.Value.Message;
                }
                result.Points.Add(item);
            }

            for (var i = 0; i < result.Points.Count; i++)
            {
                for (var j = 0; j < i; j++)
                {
                    if (!pointMatchService.AreSamePlace(result.Points[i].Name, result.Points[j].Name, threshold))
                        continue;

                    var message = $"{result.Points[j].Name} and {result.Points[i].Name} look like the same place.";
                    result.Points[i].ErrorCode ??= "ROUTE_DUPLICATE_POINT";
                    result.Points[i].Message ??= message;
                    result.Points[i].ConflictsWithOrder ??= result.Points[j].Order;
                    result.Points[j].ErrorCode ??= "ROUTE_DUPLICATE_POINT";
                    result.Points[j].Message ??= message;
                    result.Points[j].ConflictsWithOrder ??= result.Points[i].Order;

                    if (j == 0 && i == result.Points.Count - 1)
                    {
                        result.Points[i].ErrorCode = "ROUTE_SAME_PLACE";
                        result.Points[j].ErrorCode = "ROUTE_SAME_PLACE";
                    }
                }
            }

            result.HasErrors = result.Points.Any(x => !string.IsNullOrEmpty(x.ErrorCode));
            return ProfileResult<ValidatePointsResultDto>.Ok(result);
        }

        public async Task<ProfileResult<ReviewResultDto>> ReviewAsync(long memberId, long routeId, ReviewRouteRequest request, CancellationToken ct = default)
        {
            var route = await GetOwnedRouteAsync(memberId, routeId, ct);
            if (route == null)
                return ProfileResult<ReviewResultDto>.Fail(404, "ROUTE_NOT_FOUND", "Route not found.");

            if (request?.Going == null)
            {
                var storedVersion = await GetVersionForDisplayAsync(route, ct);
                var stored = await LoadNormalizedFromStoredAsync(storedVersion, ct);
                return ProfileResult<ReviewResultDto>.Ok(await BuildReviewAsync(route, stored, storedVersion, ct));
            }

            var maxPoints = config.GetInt(RaahConfigKeys.RouteMaxPoints, DefaultMaxPoints);
            var minPoints = config.GetInt(RaahConfigKeys.RouteMinPoints, DefaultMinPoints);
            var threshold = config.GetInt(RaahConfigKeys.RouteDuplicateThreshold, DefaultDuplicateThreshold);
            var allowedDays = GetAllowedDays();

            var going = BuildLeg(request.Going, false, minPoints, maxPoints, threshold, allowedDays);
            if (!going.Ok)
                return ProfileResult<ReviewResultDto>.Fail(400, going.ErrorCode, going.Message);

            NormalizedLeg returnLeg = null;
            if (request.Return != null)
            {
                var builtReturn = BuildLeg(request.Return, false, minPoints, maxPoints, threshold, allowedDays);
                if (!builtReturn.Ok)
                    return ProfileResult<ReviewResultDto>.Fail(400, builtReturn.ErrorCode, builtReturn.Message);
                returnLeg = builtReturn.Leg;
            }

            var normalized = new NormalizedRoute
            {
                StartCityId = request.StartCityId,
                EndCityId = request.EndCityId,
                Going = going.Leg,
                Return = returnLeg
            };

            return ProfileResult<ReviewResultDto>.Ok(await BuildReviewAsync(route, normalized, null, ct));
        }

        public async Task<ProfileResult<ActivationResultDto>> ActivateAsync(long memberId, string actorName, long routeId, CancellationToken ct = default)
        {
            var route = await GetOwnedRouteAsync(memberId, routeId, ct);
            if (route == null)
                return ProfileResult<ActivationResultDto>.Fail(404, "ROUTE_NOT_FOUND", "Route not found.");

            if (route.Status != RouteStatus.Draft && route.Status != RouteStatus.Inactive)
                return ProfileResult<ActivationResultDto>.Fail(409, "ROUTE_NOT_ACTIVATABLE", "This route cannot be activated.");

            var status = await memberStatusService.GetStatusAsync(memberId, ct);
            if (!string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
                return ProfileResult<ActivationResultDto>.Fail(403, "MEMBER_NOT_ACTIVE", "Verify your email to manage your route.");

            var version = await GetVersionForDisplayAsync(route, ct);
            var normalized = await LoadNormalizedFromStoredAsync(version, ct);
            var review = await BuildReviewAsync(route, normalized, version, ct);
            if (!review.CanActivate)
            {
                return ProfileResult<ActivationResultDto>.Fail(400, "ROUTE_INCOMPLETE",
                    "Complete the highlighted fields before activating.",
                    review.Checks.Where(x => !x.Passed).ToList());
            }

            if (normalized.StartCityId == null || normalized.EndCityId == null
                || !await cityDirectory.IsActiveCityAsync(normalized.StartCityId.Value, ct)
                || !await cityDirectory.IsActiveCityAsync(normalized.EndCityId.Value, ct))
            {
                return ProfileResult<ActivationResultDto>.Fail(400, "ROUTE_CITY_REQUIRED", "Choose the start and end city.");
            }

            var alreadyActive = await _routeRepository.TableNoTracking
                .AnyAsync(x => x.MemberId == memberId && x.Id != route.Id && x.Status == RouteStatus.Active, ct);
            if (alreadyActive)
                return ProfileResult<ActivationResultDto>.Fail(409, "ROUTE_ALREADY_ACTIVE", "You already have an Active route. Deactivate it first.");

            if (route.RouteType == RouteType.Raahi)
            {
                var profile = await memberProfileGateway.GetRoleAndVehicleAsync(memberId, ct);
                if (profile?.VehicleType == null)
                    return ProfileResult<ActivationResultDto>.Fail(400, "VEHICLE_REQUIRED", "Choose Bike or Car before activating a Raahi route.");
            }

            var now = DateTime.UtcNow;
            var reactivation = route.Status == RouteStatus.Inactive;

            await unitOfWork.StartTransactionAsync(ct);
            try
            {
                route.Activate(now, reactivation);
                await _routeRepository.Save(route);

                if (version != null)
                {
                    version.Activate(now);
                    await _versionRepository.Save(version);
                }

                await unitOfWork.CommitAsync(ct);
            }
            catch
            {
                await unitOfWork.RollbackAsync(ct);
                throw;
            }

            var matchingQueued = await matchingEngineGateway.RecalculateAsync(memberId, route.Id, ct);

            await auditService.LogAsync(
                reactivation ? AuditEventType.RouteReactivated : AuditEventType.RouteActivated,
                reactivation ? "Member reactivated their route." : "Member activated their route.",
                route.Id, "Route", memberId, actorName,
                JsonSerializer.Serialize(new { previousStatus = reactivation ? "Inactive" : "Draft", newStatus = "Active" }));

            return ProfileResult<ActivationResultDto>.Ok(new ActivationResultDto
            {
                Status = route.Status.ToString(),
                VersionNo = version?.VersionNo ?? route.CurrentVersionNo,
                RouteNumber = route.RouteNumber,
                MatchingQueued = matchingQueued,
                LeadsWithdrawn = 0
            });
        }

        public async Task<ProfileResult<DeactivationResultDto>> DeactivateAsync(long memberId, string actorName, long routeId, DeactivateRouteRequest request, CancellationToken ct = default)
        {
            if (request?.Confirm != true)
                return ProfileResult<DeactivationResultDto>.Fail(400, "CONFIRMATION_REQUIRED", "Confirm that you understand what will happen.");

            var route = await GetOwnedRouteAsync(memberId, routeId, ct);
            if (route == null)
                return ProfileResult<DeactivationResultDto>.Fail(404, "ROUTE_NOT_FOUND", "Route not found.");

            if (route.Status != RouteStatus.Active)
                return ProfileResult<DeactivationResultDto>.Fail(409, "ROUTE_NOT_ACTIVE", "This route is not active.");

            var version = await GetVersionForDisplayAsync(route, ct);
            var now = DateTime.UtcNow;

            await unitOfWork.StartTransactionAsync(ct);
            try
            {
                route.Deactivate(now, RouteDeactivationReason.Member);
                await _routeRepository.Save(route);

                if (version != null)
                {
                    version.Deactivate(now);
                    await _versionRepository.Save(version);
                }

                await unitOfWork.CommitAsync(ct);
            }
            catch
            {
                await unitOfWork.RollbackAsync(ct);
                throw;
            }

            var leadsWithdrawn = await leadWithdrawalGateway.WithdrawAllForRouteAsync(route.Id, ct);
            var pendingWithdrawn = await pendingRequestGateway.WithdrawPendingAsync(memberId, ct);

            await auditService.LogAsync(AuditEventType.RouteDeactivated,
                "Member deactivated their route.", route.Id, "Route", memberId, actorName,
                JsonSerializer.Serialize(new
                {
                    previousStatus = "Active",
                    newStatus = "Inactive",
                    leadsWithdrawn,
                    pendingRequestsWithdrawn = pendingWithdrawn
                }));

            return ProfileResult<DeactivationResultDto>.Ok(new DeactivationResultDto
            {
                Status = route.Status.ToString(),
                LeadsWithdrawn = leadsWithdrawn,
                PendingRequestsWithdrawn = pendingWithdrawn,
                ConnectionsKept = true
            });
        }

        public async Task<ProfileResult<CityRequestResponse>> SubmitCityRequestAsync(long memberId, string actorName, long routeId, CityRequestDto request, CancellationToken ct = default)
        {
            var route = await GetOwnedRouteAsync(memberId, routeId, ct);
            if (route == null)
                return ProfileResult<CityRequestResponse>.Fail(404, "ROUTE_NOT_FOUND", "Route not found.");

            var name = request?.CityName?.Trim();
            if (string.IsNullOrWhiteSpace(name) || name.Length < 2 || name.Length > 120)
                return ProfileResult<CityRequestResponse>.Fail(400, "ROUTE_CITY_REQUIRED", "Enter the city name.");

            var result = await cityRequestService.SubmitAsync(memberId, name, ct);
            if (!result.Success)
                return ProfileResult<CityRequestResponse>.Fail(409, result.ErrorCode, result.Message);

            await auditService.LogAsync(AuditEventType.RouteCityRequested,
                "Member requested a new city.", route.Id, "Route", memberId, actorName,
                JsonSerializer.Serialize(new { cityName = name }));

            return ProfileResult<CityRequestResponse>.Ok(new CityRequestResponse
            {
                Message = "We have told Admin. You can save a draft but cannot activate until the city is added."
            }, 202);
        }

        public async Task<ProfileResult<RouteHistoryDto>> GetHistoryAsync(long memberId, string cursor, int take, CancellationToken ct = default)
        {
            take = take <= 0 ? 20 : Math.Min(take, 100);

            long? cursorId = null;
            if (!string.IsNullOrWhiteSpace(cursor) && long.TryParse(cursor, out var parsed))
                cursorId = parsed;

            var query = _routeRepository.TableNoTracking
                .Where(x => x.MemberId == memberId);

            if (cursorId.HasValue)
                query = query.Where(x => x.Id < cursorId.Value);

            var routes = await query
                .OrderByDescending(x => x.Id)
                .Take(take + 1)
                .ToListAsync(ct);

            var hasMore = routes.Count > take;
            if (hasMore)
                routes = routes.Take(take).ToList();

            var history = new RouteHistoryDto();
            foreach (var route in routes)
            {
                var versions = await _versionRepository.TableNoTracking
                    .Where(x => x.RouteId == route.Id)
                    .OrderByDescending(x => x.VersionNo)
                    .ToListAsync(ct);

                history.Routes.Add(new RouteHistoryItemDto
                {
                    RouteId = route.Id,
                    RouteNumber = route.RouteNumber,
                    RouteType = route.RouteType.ToString(),
                    Status = route.Status.ToString(),
                    Versions = versions.Select(x => new RouteHistoryVersionDto
                    {
                        VersionNo = x.VersionNo,
                        StartCity = x.StartCityId == null && string.IsNullOrWhiteSpace(x.StartCityName)
                            ? null
                            : new RouteCityDto { Id = x.StartCityId ?? 0, Name = x.StartCityName },
                        EndCity = x.EndCityId == null && string.IsNullOrWhiteSpace(x.EndCityName)
                            ? null
                            : new RouteCityDto { Id = x.EndCityId ?? 0, Name = x.EndCityName },
                        ActivatedAtUtc = x.ActivatedAtUtc,
                        DeactivatedAtUtc = x.DeactivatedAtUtc,
                        ChangeReason = x.ChangeReason.ToString()
                    }).ToList()
                });
            }

            history.NextCursor = hasMore ? routes.Last().Id.ToString() : null;
            return ProfileResult<RouteHistoryDto>.Ok(history);
        }

        public async Task<PublicRouteSummaryDto> GetActiveRouteAsync(long memberId, CancellationToken ct = default)
        {
            var route = await _routeRepository.TableNoTracking
                .Where(x => x.MemberId == memberId && x.Status == RouteStatus.Active)
                .OrderByDescending(x => x.ActiveSinceUtc)
                .FirstOrDefaultAsync(ct);

            return route == null ? null : await BuildPublicRouteAsync(route, ct);
        }

        public async Task<PublicRouteSummaryDto> GetRouteAsync(long routeId, CancellationToken ct = default)
        {
            var route = await _routeRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.Id == routeId, ct);

            return route == null ? null : await BuildPublicRouteAsync(route, ct);
        }

        private async Task<ProfileResult<RouteDto>> SaveDraftAsync(
            Route route,
            NormalizedLeg going,
            NormalizedLeg returnLeg,
            SaveRouteRequest request,
            CityValidation cities,
            string actorName,
            CancellationToken ct)
        {
            var version = await GetCurrentVersionTrackedAsync(route.Id, ct);
            if (version == null)
            {
                version = RouteVersion.Create(route.Id, route.CurrentVersionNo, RouteChangeReason.DraftSave);
                await _versionRepository.Save(version);
            }

            var cityNames = await ResolveCityNamesAsync(request.StartCityId, request.EndCityId, ct);
            version.SetCities(request.StartCityId, request.EndCityId, cityNames.StartName, cityNames.EndName);
            version.SetHasReturnLeg(returnLeg != null);
            version.SetChangeReason(RouteChangeReason.DraftSave);
            await _versionRepository.Save(version);

            await ReplaceLegsAsync(version.Id, going, returnLeg, ct);

            await auditService.LogAsync(AuditEventType.RouteDraftSaved,
                "Member saved a route draft.", route.Id, "Route", route.MemberId, actorName,
                JsonSerializer.Serialize(new
                {
                    startCity = cityNames.StartName,
                    endCity = cityNames.EndName,
                    hasReturnLeg = returnLeg != null,
                    goingPoints = going.Points.Count
                }));

            return ProfileResult<RouteDto>.Ok(await BuildRouteDtoAsync(route, version, ct));
        }

        private async Task<ProfileResult<RouteDto>> SaveActiveEditAsync(
            Route route,
            NormalizedLeg going,
            NormalizedLeg returnLeg,
            SaveRouteRequest request,
            CityValidation cities,
            string actorName,
            CancellationToken ct)
        {
            var current = await GetCurrentVersionTrackedAsync(route.Id, ct);
            var previousHadReturn = current?.HasReturnLeg == true;
            var nextVersionNo = (current?.VersionNo ?? route.CurrentVersionNo) + 1;

            if (current != null)
            {
                current.SetCurrent(false);
                await _versionRepository.Save(current);
            }

            var cityNames = await ResolveCityNamesAsync(request.StartCityId, request.EndCityId, ct);
            var version = RouteVersion.Create(route.Id, nextVersionNo, RouteChangeReason.ActiveEdit);
            version.SetCities(request.StartCityId, request.EndCityId, cityNames.StartName, cityNames.EndName);
            version.SetHasReturnLeg(returnLeg != null);
            await _versionRepository.Save(version);

            route.SetCurrentVersion(nextVersionNo);
            await _routeRepository.Save(route);

            await ReplaceLegsAsync(version.Id, going, returnLeg, ct);

            var leadsWithdrawn = previousHadReturn && returnLeg == null
                ? await leadWithdrawalGateway.WithdrawReturnOnlyLeadsAsync(route.Id, version.Id, ct)
                : await leadWithdrawalGateway.WithdrawNoLongerMatchingAsync(route.Id, version.Id, ct);

            await matchingEngineGateway.RecalculateAsync(route.MemberId, route.Id, ct);

            await auditService.LogAsync(AuditEventType.RouteVersionCreated,
                "Member edited an Active route.", route.Id, "Route", route.MemberId, actorName,
                JsonSerializer.Serialize(new
                {
                    previousVersion = current?.VersionNo,
                    newVersion = version.VersionNo,
                    leadsWithdrawn
                }));

            if (previousHadReturn && returnLeg == null)
            {
                await auditService.LogAsync(AuditEventType.RouteReturnLegRemoved,
                    "Member removed the Return leg from an Active route.", route.Id, "Route", route.MemberId, actorName,
                    JsonSerializer.Serialize(new { hadReturn = true, hasReturn = false, leadsWithdrawn }));
            }

            return ProfileResult<RouteDto>.Ok(await BuildRouteDtoAsync(route, version, ct));
        }

        private async Task ReplaceLegsAsync(long versionId, NormalizedLeg going, NormalizedLeg returnLeg, CancellationToken ct)
        {
            var existingLegs = await _legRepository.Table
                .Where(x => x.RouteVersionId == versionId)
                .ToListAsync(ct);

            foreach (var leg in existingLegs)
            {
                var points = await _pointRepository.Table.Where(x => x.RouteLegId == leg.Id).ToListAsync(ct);
                if (points.Count > 0)
                    await _pointRepository.DeleteAll(points);

                var days = await _dayRepository.Table.Where(x => x.RouteLegId == leg.Id).ToListAsync(ct);
                if (days.Count > 0)
                    await _dayRepository.DeleteAll(days);
            }

            if (existingLegs.Count > 0)
                await _legRepository.DeleteAll(existingLegs);

            await AddLegAsync(versionId, LegType.Going, going, ct);

            if (returnLeg != null)
                await AddLegAsync(versionId, LegType.Return, returnLeg, ct);
        }

        private async Task AddLegAsync(long versionId, LegType legType, NormalizedLeg input, CancellationToken ct)
        {
            var leg = RouteLeg.Create(versionId, legType, input.DepartureMinutes);
            await _legRepository.Save(leg);

            for (var i = 0; i < input.Points.Count; i++)
            {
                var point = input.Points[i];
                await _pointRepository.Save(RoutePoint.Create(leg.Id, i + 1, point.Name, point.Normalized));
            }

            foreach (var day in input.Days)
                await _dayRepository.Save(RouteLegDay.Create(leg.Id, day));
        }

        private async Task<RouteDto> BuildRouteDtoAsync(Route route, RouteVersion version, CancellationToken ct)
        {
            var profile = await memberProfileGateway.GetRoleAndVehicleAsync(route.MemberId, ct);
            var going = version == null ? new RouteLegDto() : await BuildLegDtoAsync(version.Id, LegType.Going, ct);
            var returnLeg = version == null ? null : await BuildLegDtoOrNullAsync(version.Id, LegType.Return, ct);

            var dto = new RouteDto
            {
                RouteId = route.Id,
                RouteNumber = route.RouteNumber,
                Status = route.Status.ToString(),
                RouteType = route.RouteType.ToString(),
                Vehicle = route.RouteType == RouteType.Raahi ? profile?.VehicleType?.ToString() : null,
                VersionNo = version?.VersionNo ?? route.CurrentVersionNo,
                StartCity = version == null || (version.StartCityId == null && string.IsNullOrWhiteSpace(version.StartCityName))
                    ? null
                    : new RouteCityDto { Id = version.StartCityId ?? 0, Name = version.StartCityName },
                EndCity = version == null || (version.EndCityId == null && string.IsNullOrWhiteSpace(version.EndCityName))
                    ? null
                    : new RouteCityDto { Id = version.EndCityId ?? 0, Name = version.EndCityName },
                Going = going,
                Return = returnLeg,
                ActiveSinceUtc = route.ActiveSinceUtc,
                DeactivatedAtUtc = route.DeactivatedAtUtc,
                RowVersion = route.RowVersion,
                CanEdit = route.Status == RouteStatus.Draft || route.Status == RouteStatus.Active,
                CanDeactivate = route.Status == RouteStatus.Active,
                EditBlockedReason = route.Status == RouteStatus.UnderReview
                    ? "This route is under review. You cannot change it for now."
                    : null
            };

            if (route.Status == RouteStatus.Inactive)
            {
                dto.CanReactivate = !await _routeRepository.TableNoTracking
                    .AnyAsync(x => x.MemberId == route.MemberId && x.Id != route.Id && x.Status == RouteStatus.Active, ct);
            }

            if (route.Status == RouteStatus.Draft || route.Status == RouteStatus.Inactive)
            {
                var normalized = await LoadNormalizedFromStoredAsync(version, ct);
                var review = await BuildReviewAsync(route, normalized, version, ct);
                dto.CanActivate = review.CanActivate;
            }

            return dto;
        }

        private async Task<RouteLegDto> BuildLegDtoAsync(long versionId, LegType legType, CancellationToken ct)
        {
            var leg = await _legRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.RouteVersionId == versionId && x.LegType == legType, ct);

            return leg == null ? new RouteLegDto() : await BuildLegDtoAsync(leg, ct);
        }

        private async Task<RouteLegDto> BuildLegDtoOrNullAsync(long versionId, LegType legType, CancellationToken ct)
        {
            var leg = await _legRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.RouteVersionId == versionId && x.LegType == legType, ct);

            return leg == null ? null : await BuildLegDtoAsync(leg, ct);
        }

        private async Task<RouteLegDto> BuildLegDtoAsync(RouteLeg leg, CancellationToken ct)
        {
            var points = await _pointRepository.TableNoTracking
                .Where(x => x.RouteLegId == leg.Id)
                .OrderBy(x => x.Order)
                .Select(x => new RoutePointDto { Order = x.Order, Name = x.Name })
                .ToListAsync(ct);

            var days = await _dayRepository.TableNoTracking
                .Where(x => x.RouteLegId == leg.Id)
                .OrderBy(x => x.DayOfWeek)
                .Select(x => x.DayOfWeek)
                .ToListAsync(ct);

            return new RouteLegDto
            {
                Points = points,
                Days = days.Select(x => x.ToString()).ToList(),
                DepartureTime = leg.DepartureTimeMinutes == null ? null : FormatMinutes(leg.DepartureTimeMinutes.Value)
            };
        }

        private async Task<PublicRouteSummaryDto> BuildPublicRouteAsync(Route route, CancellationToken ct)
        {
            var version = await GetVersionForDisplayAsync(route, ct);
            if (version == null)
                return null;

            return new PublicRouteSummaryDto
            {
                RouteNumber = route.RouteNumber,
                StartCity = version.StartCityId == null
                    ? null
                    : new RouteCityDto { Id = version.StartCityId.Value, Name = version.StartCityName },
                EndCity = version.EndCityId == null
                    ? null
                    : new RouteCityDto { Id = version.EndCityId.Value, Name = version.EndCityName },
                Going = ToPublicLeg(await BuildLegDtoAsync(version.Id, LegType.Going, ct)),
                Return = ToPublicLeg(await BuildLegDtoOrNullAsync(version.Id, LegType.Return, ct))
            };
        }

        private static PublicLegDto ToPublicLeg(RouteLegDto leg)
            => leg == null
                ? null
                : new PublicLegDto
                {
                    Points = leg.Points,
                    Days = leg.Days,
                    DepartureTime = leg.DepartureTime
                };

        private async Task<ReviewResultDto> BuildReviewAsync(Route route, NormalizedRoute normalized, RouteVersion version, CancellationToken ct)
        {
            var identity = await identityService.GetAsync(route.MemberId, ct);
            var profile = await memberProfileGateway.GetRoleAndVehicleAsync(route.MemberId, ct);
            var maxPoints = config.GetInt(RaahConfigKeys.RouteMaxPoints, DefaultMaxPoints);
            var minPoints = config.GetInt(RaahConfigKeys.RouteMinPoints, DefaultMinPoints);
            var returnRequired = config.GetInt(RaahConfigKeys.RouteReturnRequired, 0) == 1;

            var checks = new List<ReviewCheckDto>
            {
                new()
                {
                    Code = "EMAIL_VERIFIED",
                    Label = "Email verified",
                    Passed = identity?.EmailVerified == true,
                    Message = identity?.EmailVerified == true ? null : "Verify your email to activate your route."
                },
                new()
                {
                    Code = "CITIES_CHOSEN",
                    Label = "Cities chosen",
                    Tab = "Cities",
                    Passed = normalized.StartCityId != null && normalized.EndCityId != null,
                    Message = normalized.StartCityId != null && normalized.EndCityId != null ? null : "Choose the start and end city."
                },
                new()
                {
                    Code = "GOING_COMPLETE",
                    Label = "Going leg complete",
                    Tab = "Going",
                    Passed = IsComplete(normalized.Going, minPoints, maxPoints),
                    Message = IsComplete(normalized.Going, minPoints, maxPoints) ? null : "Complete the Going leg."
                }
            };

            if (returnRequired || normalized.Return != null)
            {
                checks.Add(new ReviewCheckDto
                {
                    Code = "RETURN_COMPLETE",
                    Label = "Return leg complete",
                    Tab = "Return",
                    Passed = IsComplete(normalized.Return, minPoints, maxPoints),
                    Message = IsComplete(normalized.Return, minPoints, maxPoints) ? null : "Complete the Return leg."
                });
            }

            var vehiclePassed = route.RouteType == RouteType.Saathi || profile?.VehicleType != null;
            checks.Add(new ReviewCheckDto
            {
                Code = "VEHICLE_PRESENT",
                Label = "Vehicle",
                Passed = vehiclePassed,
                Message = vehiclePassed ? null : "Choose Bike or Car before activating a Raahi route."
            });

            return new ReviewResultDto
            {
                CanActivate = checks.All(x => x.Passed),
                Checks = checks,
                NormalizedRoute = await BuildDtoFromNormalizedAsync(route, normalized, version, profile, ct)
            };
        }

        private async Task<RouteDto> BuildDtoFromNormalizedAsync(
            Route route,
            NormalizedRoute normalized,
            RouteVersion version,
            MemberRoleAndVehicle profile,
            CancellationToken ct)
        {
            string startName = version?.StartCityName;
            string endName = version?.EndCityName;

            if (normalized.StartCityId != null)
                startName = (await cityDirectory.GetCityAsync(normalized.StartCityId.Value, ct))?.Name ?? startName;
            if (normalized.EndCityId != null)
                endName = (await cityDirectory.GetCityAsync(normalized.EndCityId.Value, ct))?.Name ?? endName;

            return new RouteDto
            {
                RouteId = route.Id,
                RouteNumber = route.RouteNumber,
                Status = route.Status.ToString(),
                RouteType = route.RouteType.ToString(),
                Vehicle = route.RouteType == RouteType.Raahi ? profile?.VehicleType?.ToString() : null,
                VersionNo = version?.VersionNo ?? route.CurrentVersionNo,
                StartCity = normalized.StartCityId == null && string.IsNullOrWhiteSpace(startName)
                    ? null
                    : new RouteCityDto { Id = normalized.StartCityId ?? 0, Name = startName },
                EndCity = normalized.EndCityId == null && string.IsNullOrWhiteSpace(endName)
                    ? null
                    : new RouteCityDto { Id = normalized.EndCityId ?? 0, Name = endName },
                Going = ToLegDto(normalized.Going),
                Return = ToLegDto(normalized.Return),
                ActiveSinceUtc = route.ActiveSinceUtc,
                DeactivatedAtUtc = route.DeactivatedAtUtc,
                RowVersion = route.RowVersion,
                CanEdit = route.Status == RouteStatus.Draft || route.Status == RouteStatus.Active,
                CanDeactivate = route.Status == RouteStatus.Active,
                EditBlockedReason = route.Status == RouteStatus.UnderReview
                    ? "This route is under review. You cannot change it for now."
                    : null
            };
        }

        private static RouteLegDto ToLegDto(NormalizedLeg leg)
            => leg == null
                ? null
                : new RouteLegDto
                {
                    Points = leg.Points.Select((x, index) => new RoutePointDto { Order = index + 1, Name = x.Name }).ToList(),
                    Days = leg.Days.Select(x => x.ToString()).ToList(),
                    DepartureTime = leg.DepartureMinutes == null ? null : FormatMinutes(leg.DepartureMinutes.Value)
                };

        private async Task<NormalizedRoute> LoadNormalizedFromStoredAsync(RouteVersion version, CancellationToken ct)
        {
            if (version == null)
                return new NormalizedRoute { Going = new NormalizedLeg() };

            return new NormalizedRoute
            {
                StartCityId = version.StartCityId,
                EndCityId = version.EndCityId,
                Going = await LoadNormalizedLegAsync(version.Id, LegType.Going, ct) ?? new NormalizedLeg(),
                Return = await LoadNormalizedLegAsync(version.Id, LegType.Return, ct)
            };
        }

        private async Task<NormalizedLeg> LoadNormalizedLegAsync(long versionId, LegType legType, CancellationToken ct)
        {
            var leg = await _legRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.RouteVersionId == versionId && x.LegType == legType, ct);

            if (leg == null)
                return null;

            var points = await _pointRepository.TableNoTracking
                .Where(x => x.RouteLegId == leg.Id)
                .OrderBy(x => x.Order)
                .Select(x => new PointValue { Name = x.Name, Normalized = x.NormalizedName })
                .ToListAsync(ct);

            var days = await _dayRepository.TableNoTracking
                .Where(x => x.RouteLegId == leg.Id)
                .Select(x => x.DayOfWeek)
                .ToListAsync(ct);

            return new NormalizedLeg
            {
                Points = points,
                Days = days,
                DepartureMinutes = leg.DepartureTimeMinutes
            };
        }

        private async Task<Route> GetOwnedRouteAsync(long memberId, long routeId, CancellationToken ct)
            => await _routeRepository.Table.FirstOrDefaultAsync(x => x.Id == routeId && x.MemberId == memberId, ct);

        private async Task<RouteVersion> GetVersionForDisplayAsync(Route route, CancellationToken ct)
        {
            var current = await _versionRepository.TableNoTracking
                .Where(x => x.RouteId == route.Id && x.IsCurrent)
                .OrderByDescending(x => x.VersionNo)
                .FirstOrDefaultAsync(ct);

            if (route.Status == RouteStatus.Draft || route.Status == RouteStatus.Active
                || route.Status == RouteStatus.UnderReview)
                return current;

            return current ?? await _versionRepository.TableNoTracking
                .Where(x => x.RouteId == route.Id)
                .OrderByDescending(x => x.VersionNo)
                .FirstOrDefaultAsync(ct);
        }

        private async Task<RouteVersion> GetCurrentVersionTrackedAsync(long routeId, CancellationToken ct)
            => await _versionRepository.Table
                .Where(x => x.RouteId == routeId && x.IsCurrent)
                .OrderByDescending(x => x.VersionNo)
                .FirstOrDefaultAsync(ct)
                ?? await _versionRepository.Table
                    .Where(x => x.RouteId == routeId)
                    .OrderByDescending(x => x.VersionNo)
                    .FirstOrDefaultAsync(ct);

        private IReadOnlyList<string> GetAllowedDays()
            => config.GetStringList(RaahConfigKeys.RouteAllowedDays, DefaultDays);

        private LegBuildResult BuildLeg(RouteLegInput input, bool requireComplete, int minPoints, int maxPoints,
            int threshold, IReadOnlyList<string> allowedDays)
        {
            var points = input?.Points ?? Array.Empty<string>();

            if (points.Length < minPoints || points.Length > maxPoints)
                return LegBuildResult.Fail("ROUTE_POINT_COUNT",
                    $"A leg can have between {minPoints} and {maxPoints} points, including Start and End.");

            var normalized = new List<PointValue>();
            for (var i = 0; i < points.Length; i++)
            {
                var name = NormalizePoint(points[i]);
                var error = ValidatePointText(name);
                if (error != null)
                    return LegBuildResult.Fail(error.Value.Code, error.Value.Message);

                normalized.Add(new PointValue { Name = name, Normalized = pointMatchService.Normalize(name) });
            }

            for (var i = 0; i < normalized.Count; i++)
            {
                for (var j = 0; j < i; j++)
                {
                    if (!pointMatchService.AreSamePlace(normalized[i].Name, normalized[j].Name, threshold))
                        continue;

                    if (i == normalized.Count - 1 && j == 0)
                        return LegBuildResult.Fail("ROUTE_SAME_PLACE", "Start and End look like the same place.");

                    return LegBuildResult.Fail("ROUTE_DUPLICATE_POINT",
                        $"{normalized[j].Name} and {normalized[i].Name} look like the same place.");
                }
            }

            var days = ParseDays(input?.Days, allowedDays);
            if (days.Count == 0)
                return LegBuildResult.Fail("ROUTE_DAYS_REQUIRED", "Choose at least one day.");

            int? departureMinutes = null;
            if (!string.IsNullOrWhiteSpace(input?.DepartureTime))
            {
                if (!TryParseTime(input.DepartureTime, out var parsed))
                    return LegBuildResult.Fail("ROUTE_TIME_REQUIRED", "Enter the departure time.");
                departureMinutes = parsed;
            }
            else if (requireComplete)
            {
                return LegBuildResult.Fail("ROUTE_TIME_REQUIRED", "Enter the departure time.");
            }

            return LegBuildResult.Success(new NormalizedLeg
            {
                Points = normalized,
                Days = days,
                DepartureMinutes = departureMinutes
            });
        }

        private async Task<CityValidation> ValidateCitiesAsync(int? startCityId, int? endCityId, CancellationToken ct)
        {
            if (startCityId != null && !await cityDirectory.IsActiveCityAsync(startCityId.Value, ct))
                return CityValidation.Fail("ROUTE_CITY_INACTIVE", "This city is not available. Choose another.");

            if (endCityId != null && !await cityDirectory.IsActiveCityAsync(endCityId.Value, ct))
                return CityValidation.Fail("ROUTE_CITY_INACTIVE", "This city is not available. Choose another.");

            return new CityValidation { Ok = true };
        }

        private async Task<CityNames> ResolveCityNamesAsync(int? startCityId, int? endCityId, CancellationToken ct)
        {
            var startName = startCityId == null ? null : (await cityDirectory.GetCityAsync(startCityId.Value, ct))?.Name;
            var endName = endCityId == null ? null : (await cityDirectory.GetCityAsync(endCityId.Value, ct))?.Name;
            return new CityNames { StartName = startName, EndName = endName };
        }

        private static List<TravelDay> ParseDays(string[] values, IReadOnlyList<string> allowedDays)
        {
            var result = new List<TravelDay>();
            if (values == null)
                return result;

            var allowed = new HashSet<TravelDay>();
            foreach (var value in allowedDays)
            {
                if (TryParseDay(value, out var day))
                    allowed.Add(day);
            }

            foreach (var value in values)
            {
                if (!TryParseDay(value, out var day))
                    continue;

                if (allowed.Count > 0 && !allowed.Contains(day))
                    continue;

                if (!result.Contains(day))
                    result.Add(day);
            }

            return result;
        }

        private static bool TryParseDay(string value, out TravelDay day)
        {
            day = default;
            if (string.IsNullOrWhiteSpace(value))
                return false;

            return Enum.TryParse(value.Trim(), true, out day) && Enum.IsDefined(day);
        }

        private static (string Code, string Message)? ValidatePointText(string name)
        {
            if (name.Length < PointMinLength || name.Length > PointMaxLength)
                return ("ROUTE_POINT_LENGTH", "Each point must be 2 to 100 characters.");

            if (DigitRun.IsMatch(name) || name.Contains("://", StringComparison.Ordinal)
                || name.Contains("www.", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                return ("ROUTE_POINT_PHONE_OR_LINK",
                    "Please do not enter phone numbers or links. Use chat after connecting.");
            }

            if (!PointAllowed.IsMatch(name))
                return ("ROUTE_POINT_CHARS", "Use letters, numbers and simple punctuation only.");

            return null;
        }

        private static string NormalizePoint(string value)
            => Regex.Replace((value ?? "").Trim(), @"\s+", " ");

        private static bool TryParseTime(string value, out int minutes)
        {
            minutes = 0;
            var formats = new[] { "H:mm", "HH:mm", "h:mm tt", "hh:mm tt", "h:mmtt", "hh:mmtt" };
            if (!DateTime.TryParseExact(value.Trim(), formats, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var parsed))
                return false;

            minutes = parsed.Hour * 60 + parsed.Minute;
            return minutes is >= 0 and <= 1439;
        }

        private static string FormatMinutes(int minutes)
            => $"{minutes / 60:D2}:{minutes % 60:D2}";

        private static bool IsComplete(NormalizedLeg leg, int minPoints, int maxPoints)
            => leg != null
               && leg.Points.Count >= minPoints
               && leg.Points.Count <= maxPoints
               && leg.Days.Count > 0
               && leg.DepartureMinutes != null;

        private sealed class PointValue
        {
            public string Name { get; set; }
            public string Normalized { get; set; }
        }

        private sealed class NormalizedLeg
        {
            public List<PointValue> Points { get; set; } = new();
            public List<TravelDay> Days { get; set; } = new();
            public int? DepartureMinutes { get; set; }
        }

        private sealed class NormalizedRoute
        {
            public int? StartCityId { get; set; }
            public int? EndCityId { get; set; }
            public NormalizedLeg Going { get; set; }
            public NormalizedLeg Return { get; set; }
        }

        private sealed class LegBuildResult
        {
            public bool Ok { get; private set; }
            public string ErrorCode { get; private set; }
            public string Message { get; private set; }
            public NormalizedLeg Leg { get; private set; }

            public static LegBuildResult Success(NormalizedLeg leg)
                => new() { Ok = true, Leg = leg };

            public static LegBuildResult Fail(string code, string message)
                => new() { Ok = false, ErrorCode = code, Message = message };
        }

        private sealed class CityValidation
        {
            public bool Ok { get; set; }
            public string ErrorCode { get; set; }
            public string Message { get; set; }

            public static CityValidation Fail(string code, string message)
                => new() { Ok = false, ErrorCode = code, Message = message };
        }

        private sealed class CityNames
        {
            public string StartName { get; set; }
            public string EndName { get; set; }
        }
    }
}
