namespace Binsera.Core.Leads.Enums
{
    public enum LeadConnectionState
    {
        None = 1,
        RequestSentPending = 2,
        RequestReceivedPending = 3,
        Connected = 4,
        CoolOff = 5,
        Blocked = 6,
        Withdrawn = 7
    }
}
