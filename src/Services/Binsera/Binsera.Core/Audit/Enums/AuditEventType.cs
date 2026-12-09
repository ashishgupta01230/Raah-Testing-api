namespace Binsera.Core.Audit.Enums
{
    public enum AuditEventType
    {
        // Values for removed modules are left as gaps rather than renumbered/reused, since this
        // enum is persisted as an int in historical audit log rows.
        CommissionRunCompleted = 7,
        CommissionRunApproved = 8,
        WalletCredited = 11,
        WalletDebited = 12,
        // 13 = retired BulkBusinessApproved (same reason as above).
        ProfileNameChanged = 101,
        ProfileMobileChanged = 102,
        ProfilePhotoChanged = 103,
        ProfilePhotoRemoved = 104,
        EmailChangeRequested = 105,
        EmailChanged = 106,
        VehicleChanged = 107,
        RoleChangeRequested = 108,
        RoleChanged = 109,
        AccountSelfDeactivated = 110,
        RouteCreated = 201,
        RouteDraftSaved = 202,
        RouteVersionCreated = 203,
        RouteReturnLegRemoved = 204,
        RouteActivated = 205,
        RouteReactivated = 206,
        RouteDeactivated = 207,
        RouteCityRequested = 208
    }
}
