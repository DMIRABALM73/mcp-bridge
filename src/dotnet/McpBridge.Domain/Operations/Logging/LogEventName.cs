namespace McpBridge.Domain.Operations.Logging;

// TODO(C-9): no references; link to a task or delete.
/// <summary>Catalogue of every protocol event that MUST be logged (spec 007, protocol "Events logged").</summary>
public static class LogEventName
{
    public static class Connection
    {
        public const string ListenStart = "connection.listen_start";
        public const string ListenStop = "connection.listen_stop";
        public const string Dial = "connection.dial";
        public const string TlsUp = "connection.tls_up";
        public const string BindingUsed = "connection.binding_used";
        public const string HeartbeatLost = "connection.heartbeat_lost";
        public const string Disconnect = "connection.disconnect";
    }

    public static class Trust
    {
        public const string CertTrustLevel = "trust.cert_level";
        public const string WarningShown = "trust.warning_shown";
        public const string WarningAccepted = "trust.warning_accepted";
        public const string WarningRejected = "trust.warning_rejected";
        public const string PinStored = "trust.pin_stored";
        public const string PinRotated = "trust.pin_rotated";
        public const string RevocationCheck = "trust.revocation_check";
    }

    public static class Auth
    {
        public const string ChallengeSent = "auth.challenge_sent";
        public const string ProofOk = "auth.proof_ok";
        public const string ProofFailed = "auth.proof_failed";
        public const string KeyRotated = "auth.key_rotated";
    }

    public static class Whitelist
    {
        public const string Request = "whitelist.request";
        public const string Pending = "whitelist.pending";
        public const string Approved = "whitelist.approved";
        public const string Denied = "whitelist.denied";
        public const string Active = "whitelist.active";
        public const string Expired = "whitelist.expired";
    }

    public static class Session
    {
        public const string Open = "session.open";
        public const string E2eAgreed = "session.e2e_agreed";
        public const string Accepted = "session.accepted";
        public const string Rekey = "session.rekey";
        public const string ResumeOk = "session.resume_ok";
        public const string ResumeRejected = "session.resume_rejected";
        public const string Close = "session.close";
    }

    public static class Transport
    {
        public const string CrcMismatch = "transport.crc_mismatch";
        public const string Nack = "transport.nack";
        public const string Retransmit = "transport.retransmit";
        public const string ReassemblyTimeout = "transport.reassembly_timeout";
        public const string RateLimited = "transport.rate_limited";
        public const string DecompressLimit = "transport.decompress_limit";
    }

    public static class Lem
    {
        public const string Metadata = "lem.metadata";
    }

    public static class Admin
    {
        public const string ConfigChange = "admin.config_change";
        public const string EndpointRegistered = "admin.endpoint_registered";
        public const string OperatorLogin = "admin.operator_login";
        public const string ApprovalDecision = "admin.approval_decision";
    }
}
