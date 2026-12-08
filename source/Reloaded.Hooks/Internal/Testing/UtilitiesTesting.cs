using Reloaded.Hooks.Tools;

namespace Reloaded.Hooks.Internal.Testing
{
    /// <summary>
    /// [TESTING USE ONLY]
    /// </summary>
    internal static class UtilitiesTesting
    {
        /// <summary>
        /// [TESTING USE ONLY]
        /// Finds or creates a buffer in the given range and moves it to the front of the buffer list,
        /// so it is the first one considered by later allocations. Outputs the buffer's previous position,
        /// or -1 if it was newly created.
        /// </summary>
        public static MemoryBuffer FindOrCreateBufferFirst(int size, nuint minimumAddress, nuint maximumAddress, out int originalIndex)
        {
            lock (Utilities._bufferLock)
            {
                int countBefore = Utilities._buffers.Count;
                var buffer = Utilities.FindOrCreateBufferInRange(size, minimumAddress, maximumAddress);
                int index = Utilities._buffers.IndexOf(buffer);
                originalIndex = Utilities._buffers.Count > countBefore ? -1 : index;

                Utilities._buffers.RemoveAt(index);
                Utilities._buffers.Insert(0, buffer);
                return buffer;
            }
        }

        /// <summary>
        /// [TESTING USE ONLY]
        /// Undoes <see cref="FindOrCreateBufferFirst"/>. A newly created buffer is removed; an existing one
        /// goes back to its previous position, since other code may live in it.
        /// </summary>
        public static void RestoreBuffer(MemoryBuffer buffer, int originalIndex)
        {
            lock (Utilities._bufferLock)
            {
                Utilities._buffers.Remove(buffer);
                if (originalIndex >= 0)
                    Utilities._buffers.Insert(originalIndex, buffer);
            }
        }
    }
}
