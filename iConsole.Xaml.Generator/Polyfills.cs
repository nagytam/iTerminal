// netstandard2.0 has no init-only setters or records; the compiler needs this type to accept them.
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}
