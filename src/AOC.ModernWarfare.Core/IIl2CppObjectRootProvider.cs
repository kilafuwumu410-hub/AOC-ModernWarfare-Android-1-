using System;
namespace AOC.ModernWarfare
{
    /// <summary>A host provider must return a verified game-owned root that remains rooted until captured.</summary>
    public interface IIl2CppObjectRootProvider
    {
        bool TryGetBorrowedObject(string rootKey, out IntPtr borrowedObject);
    }
}