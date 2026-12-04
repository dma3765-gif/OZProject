using System;

/// <summary>
/// 문자열 확장 메소드 모음
/// </summary>
public static class StringExtension
{
    /// <summary>
    /// 대소문자를 무시하고 문자열을 비교
    /// </summary>
    public static bool EqualsIC(this string str, string other)
    {
        if (str == null)
        {
            TraceEx.Log($"str is null. comparing with {other}", 2);
        }

        return string.Equals(str, other, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 대소문자를 무시하고 문자열이 포함되어 있는지 확인
    /// </summary>
    public static bool ContainsIC(this string str, string substring)
    {
        if (str == null)
        {
            TraceEx.Log($"str is null. comparing with {substring}", 2);
        }

        return str?.IndexOf(substring, StringComparison.OrdinalIgnoreCase) >= 0;
    }


    /// <summary>
    /// 대소문자를 무시하고 문자열이 특정 접두사로 시작하는지 확인 
    /// </summary>
    public static bool StartsWithIC(this string str, string prefix)
    {
        if (str == null)
        {
            TraceEx.Log($"str is null. comparing with {prefix}", 2);
        }

        return str?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ?? false;
    }    
}

