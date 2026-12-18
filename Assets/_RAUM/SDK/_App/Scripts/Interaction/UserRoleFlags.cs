namespace _App.Scripts.VR.Interaction
{
    /// <summary>
    /// SDK-facing mirror of <c>UserRole.UserRoleEnum</c>. Values MUST stay identical — they are
    /// serialized as int in customer content and cast 1:1 to the internal enum.
    /// </summary>
    [System.Flags]
    public enum UserRoleFlags
    {
        none = 0,
        guest = (1 << 1),
        user = (1 << 2),
        host = (1 << 3),
        admin = (1 << 4),
        owner = (1 << 5),
        billinguser = (1 << 6),
        support = (1 << 7),
        superadmin = (1 << 8),
        all = ~0
    }
}
