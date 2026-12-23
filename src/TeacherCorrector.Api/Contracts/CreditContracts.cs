using System.ComponentModel.DataAnnotations;

namespace TeacherCorrector.Api.Contracts;

/// <summary>The AI credits of an account for the current week.</summary>
/// <param name="Total">The weekly allowance and what was added to this week.</param>
/// <param name="RenewsOn">The Monday when the allowance comes back.</param>
/// <param name="InSchool">The weekly allowance they would have in a school, null when they are in one.</param>
public sealed record CreditsDto(int Remaining, int Total, DateOnly RenewsOn, int? InSchool);

public sealed record CreditGrantRequest([Range(1, 10000)] int Credits);
