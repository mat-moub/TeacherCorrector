namespace TeacherCorrector.Api.Auth;

/// <summary>The "Registration" section.</summary>
public sealed class RegistrationOptions
{
    /// <summary>Whether teachers can create their account themselves. It also needs the "Mail" section.</summary>
    public bool IsOpen { get; set; }
}
