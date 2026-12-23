namespace TeacherCorrector.Api.Demo;

/// <summary>Who asks for a trial, as far as can be told without an account.</summary>
/// <param name="Address">The network of the visitor.</param>
/// <param name="DeviceId">A random number that the browser keeps in a cookie between two trials.</param>
public sealed record DemoVisitor(string Address, Guid DeviceId);
