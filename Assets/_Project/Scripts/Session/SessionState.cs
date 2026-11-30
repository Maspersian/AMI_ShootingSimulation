namespace AMI.Sessions
{
    public enum SessionState
    {
        NotStarted,
        Running,
        Paused,
        Ended
    }

    public enum SessionEndReason
    {
        None,
        UserEnded,
        TimeExpired,
        ShotLimitReached
    }
}