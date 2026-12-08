namespace DeHetWoorden.Core.Contracts;

/// <summary>Account rules the server checks and the sign-up form explains.</summary>
public static class AccountRules
{
    /// <summary>Shortest password the server accepts (it also needs a digit and a lower-case letter).</summary>
    public const int MinPasswordLength = 8;
}
