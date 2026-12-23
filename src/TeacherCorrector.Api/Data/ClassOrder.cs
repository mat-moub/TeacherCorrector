namespace TeacherCorrector.Api.Data;

/// <summary>The order of the class list, the same on every screen.</summary>
public static class ClassOrder
{
    public static IOrderedQueryable<Student> InClassOrder(this IQueryable<Student> students) =>
        students.OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ThenBy(s => s.Id);

    public static IOrderedQueryable<Submission> InClassOrder(this IQueryable<Submission> copies) =>
        copies.OrderBy(s => s.Student!.LastName).ThenBy(s => s.Student!.FirstName).ThenBy(s => s.StudentId);
}
