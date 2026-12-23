using System.Security.Cryptography;

namespace TeacherCorrector.Api.Services;

/// <summary>What a teacher types to join a school, such as "7K2M-9QXD": read aloud or copied from paper without a mistake.</summary>
public static class SchoolCode
{
    /// <summary>With its dash.</summary>
    public const int Length = (2 * GroupLength) + 1;
    private const int GroupLength = 4;

    /// <summary>Without what is taken for another character once handwritten (O and 0, I, L and 1, Z and 2, S and 5, G and 6, B and 8), nor vowels, which could spell a word.</summary>
    private const string Characters = "CDFHJKMNPQRTVWX23456789";

    public static string Create() => Group(RandomNumberGenerator.GetString(Characters, 2 * GroupLength));

    /// <summary>The code as it is kept, whatever the case, the spaces and the dashes it was typed with.</summary>
    public static string Normalize(string typed) => Group(new string([.. typed.Where(char.IsLetterOrDigit)]).ToUpperInvariant());

    private static string Group(string characters) => characters.Length > GroupLength ? characters.Insert(GroupLength, "-") : characters;
}
