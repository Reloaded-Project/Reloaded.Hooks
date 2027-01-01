using Reloaded.Hooks.Tools;

// Sewer note: This relies on `xunit.runner.json` setting a max concurrency of
//             1 for tests. Do not parallelise the tests!
namespace Reloaded.Hooks.Internal.Testing
{
    /// <summary>
    /// [TESTING USE ONLY]
    /// </summary>
    internal static class UtilitiesTesting
    {
        /// <summary>
        /// [TESTING USE ONLY]
        /// Finds or creates a buffer in the given range and moves it to the front of the buffer list.
        /// 
        /// - This makes it first one considered by later allocations.
        /// </summary>
        /// <returns>
        /// Outputs the buffer's previous position, or -1 if it was newly created.
        /// </returns>
        public static MemoryBuffer FindOrCreateBufferFirst(int size, nuint minimumAddress, nuint maximumAddress, out int originalIndex)
        {
            lock (Utilities._bufferLock)
            {
                int countBefore = Utilities._buffers.Count;
                var buffer = Utilities.FindOrCreateBufferInRange(size, minimumAddress, maximumAddress);
                int index = Utilities._buffers.IndexOf(buffer);

                originalIndex = Utilities._buffers.Count > countBefore ? -1     // newly created 
                                                                       : index; // existing

                // Now move it to front by re-insertion.
                Utilities._buffers.RemoveAt(index);
                Utilities._buffers.Insert(0, buffer); // Moves everything across but w/e; this is test code.
                return buffer;
            }
        }

        /// <summary>
        /// [TESTING USE ONLY]
        /// Undoes <see cref="FindOrCreateBufferFirst"/>.
        /// 
        /// - The newly created buffer is removed.
        /// - An existing one goes back to its previous position.
        /// - Since other code may live in it.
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
