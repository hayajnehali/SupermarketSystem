using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;

namespace Supermarket.Infrastructure.Shared.Persistence;

/// <summary>
/// يبحث في الأسماء دون اعتبار الهمزات والتاء المربوطة والألف المقصورة والحركات وشكل الأرقام، فيجد "ارز" المنتج "أرز" (TD-67).
/// </summary>
/// <remarks>No SQL Server collation does this. The stored name never changes; only the comparison is simplified.</remarks>
public static class NameSearch
{
    private static readonly MethodInfo ContainsMethod = ((Func<string, bool>)string.Empty.Contains).Method;
    private const string BinaryCollation = "Latin1_General_100_BIN2";
    private const char Removed = '\u0640';

    // Every letter below has its replacement at the same position. Vowel marks become one character that is then removed.
    private const string Letters = "\u0623\u0625\u0622\u0671\u0649\u0629\u0624\u0626";
    private const string PlainLetters = "\u0627\u0627\u0627\u0627\u064A\u0647\u0648\u064A";
    private const string ArabicDigits = "\u0660\u0661\u0662\u0663\u0664\u0665\u0666\u0667\u0668\u0669";
    private const string Digits = "0123456789";
    private const string VowelMarks = "\u064B\u064C\u064D\u064E\u064F\u0650\u0651\u0652";
    private const string From = Letters + ArabicDigits + VowelMarks;
    private static readonly string To = PlainLetters + Digits + new string(Removed, VowelMarks.Length);

    /// <summary>Keeps the rows where one of these texts contains what the user typed. An empty search keeps all rows.</summary>
    public static IQueryable<T> WhereAnyTextContains<T>(this IQueryable<T> query, string? search, params Expression<Func<T, string?>>[] texts)
    {
        if (string.IsNullOrWhiteSpace(search) || Simplify(search.Trim()) is not { Length: > 0 } term)
            return query;
        var row = Expression.Parameter(typeof(T), "x");
        // The member of an object becomes a parameter of the query, so the database can reuse its plan.
        Expression<Func<string>> termParameter = () => term;
        var matches = texts.Select(text => Expression.Call(
            Expression.Call(((Func<string, string>)Simplify).Method, ReplacingExpressionVisitor.Replace(text.Parameters[0], row, text.Body)),
            ContainsMethod, termParameter.Body));
        return query.Where(Expression.Lambda<Func<T, bool>>(matches.Aggregate<Expression>(Expression.OrElse), row));
    }

    /// <summary>The simplified text. In a query it runs in the database, with the same result.</summary>
    public static string Simplify(string text)
    {
        var simplified = text.ToLowerInvariant().Select(x => From.IndexOf(x) is >= 0 and var index ? To[index] : x).Where(x => x != Removed);
        return string.Concat(simplified);
    }

    public static void Register(ModelBuilder modelBuilder)
        => modelBuilder.HasDbFunction(((Func<string, string>)Simplify).Method).HasTranslation(arguments =>
        {
            var text = arguments[0];
            SqlExpression Literal(string value) => new SqlConstantExpression(value, typeof(string), text.TypeMapping);
            SqlExpression Call(string function, params SqlExpression[] values) => new SqlFunctionExpression(
                function, values, nullable: true, [.. values.Select((_, index) => index == 0)], typeof(string), text.TypeMapping);
            // A binary comparison tells the letters apart exactly, and it is faster than a linguistic one.
            return Call("REPLACE",
                Call("TRANSLATE", Call("LOWER", new CollateExpression(text, BinaryCollation)), Literal(From), Literal(To)),
                Literal(Removed.ToString()), Literal(string.Empty));
        });
}
