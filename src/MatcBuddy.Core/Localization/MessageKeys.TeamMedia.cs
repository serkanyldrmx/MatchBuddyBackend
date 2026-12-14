namespace MatcBuddy.Core.Localization
{
    public static partial class MessageKeys
    {
        public static partial class Tournament
        {
            public const string Created = "MSG_TOURNAMENT_CREATED";
            public const string TeamRegistered = "MSG_TOURNAMENT_TEAM_REGISTERED";
            public const string TeamWithdrawn = "MSG_TOURNAMENT_TEAM_WITHDRAWN";
            public const string Started = "MSG_TOURNAMENT_STARTED";
            public const string ResultSaved = "MSG_TOURNAMENT_RESULT_SAVED";
            public const string ResultSavedFinished = "MSG_TOURNAMENT_RESULT_SAVED_FINISHED";   // {0} şampiyon
            public const string FixtureDateUpdated = "MSG_TOURNAMENT_FIXTURE_DATE_UPDATED";
            public const string Deleted = "MSG_TOURNAMENT_DELETED";
            public const string CreatedPendingStadium = "MSG_TOURNAMENT_CREATED_PENDING_STADIUM";
            public const string TeamRequestSent = "MSG_TOURNAMENT_TEAM_REQUEST_SENT";
            public const string TeamApproved = "MSG_TOURNAMENT_TEAM_APPROVED";
            public const string TeamRejected = "MSG_TOURNAMENT_TEAM_REJECTED";
            public const string StadiumApproved = "MSG_TOURNAMENT_STADIUM_APPROVED";
            public const string StadiumRejected = "MSG_TOURNAMENT_STADIUM_REJECTED";
            public const string StadiumChanged = "MSG_TOURNAMENT_STADIUM_CHANGED";
            public const string StadiumChangedPending = "MSG_TOURNAMENT_STADIUM_CHANGED_PENDING";

            public const string NotifStadiumRequest = "NOTIF_TOURNAMENT_STADIUM_REQUEST";      // {0} organizatör, {1} turnuva, {2} saha, {3} başlangıç
            public const string NotifStadiumApproved = "NOTIF_TOURNAMENT_STADIUM_APPROVED";    // {0} saha, {1} turnuva
            public const string NotifStadiumRejected = "NOTIF_TOURNAMENT_STADIUM_REJECTED";    // {0} saha, {1} turnuva, {2} gerekçe
            public const string NotifTeamRequest = "NOTIF_TOURNAMENT_TEAM_REQUEST";            // {0} takım, {1} turnuva
            public const string NotifTeamApproved = "NOTIF_TOURNAMENT_TEAM_APPROVED";          // {0} takım, {1} turnuva
            public const string NotifTeamRejected = "NOTIF_TOURNAMENT_TEAM_REJECTED";          // {0} takım, {1} turnuva

            public const string NotifStarted = "NOTIF_TOURNAMENT_STARTED";      // {0} turnuva, {1} başlangıç tarihi
            public const string NotifResult = "NOTIF_TOURNAMENT_RESULT";        // {0} turnuva, {1} ev, {2}-{3} skor, {4} deplasman
            public const string NotifFinished = "NOTIF_TOURNAMENT_FINISHED";    // {0} turnuva, {1} şampiyon

            public const string LabelName = "LABEL_TOURNAMENT_NAME";
            public const string LabelDescription = "LABEL_TOURNAMENT_DESCRIPTION";
        }
    }
}
