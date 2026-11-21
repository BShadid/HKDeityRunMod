namespace System.Runtime.CompilerServices
{
    /// <summary>
    /// Lets C# 9 records (ChoiceCost derives from ItemChanger's Cost record) compile on .NET Framework 4.7.2,
    /// which doesn't ship this marker type.
    /// </summary>
    internal static class IsExternalInit { }
}
