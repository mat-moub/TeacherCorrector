namespace TeacherCorrector.Api.Demo;

/// <summary>Lets the visitors of the demo use a route that asks for a session. Without it, they are refused.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class OpenToDemoAttribute : Attribute;
