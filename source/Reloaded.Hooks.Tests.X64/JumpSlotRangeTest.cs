using System;
using Reloaded.Hooks.Internal;
using Reloaded.Hooks.Internal.Testing;
using Reloaded.Hooks.Tools;
using Xunit;

namespace Reloaded.Hooks.Tests.X64;

/// <summary>
/// Checks that an x64 absolute jump assembles to 7 bytes even when a buffer at or above
/// 0x80000000 is the first one available for its pointer slot.
/// Previously, when above 0x80000000, the jump would be 8 bytes and would overwrite the
/// instruction after a hook that only reserved 7 bytes.
/// </summary>
public class JumpSlotRangeTest : IDisposable
{
    private const uint HighRangeMin = 0x80000000;
    private const int HighBufferRequestSize = 64;
    private const int ExpectedJumpLength = 7;

    // Only stored in the pointer slot. This jump is never executed.
    private const uint JumpTarget = 0x12345678;

    private MemoryBuffer _highBuffer;
    private int _originalIndex;

    public JumpSlotRangeTest()
    {
        // Gets a buffer between 0x80000000 and 0xFFFFFFFF, first in line for the jump's pointer slot.
        // A slot in this range is what makes the jump 8 bytes, so the bug only shows up here.
        _highBuffer = UtilitiesTesting.FindOrCreateBufferFirst(HighBufferRequestSize, HighRangeMin, UInt32.MaxValue, out _originalIndex);
    }

    // Clean up our changes to the global buffer list for test isolation.
    public void Dispose()
    {
        UtilitiesTesting.RestoreBuffer(_highBuffer, _originalIndex);
    }

    [Fact]
    public void HighBufferAbsoluteJump()
    {
        // Ensure we set the test up correctly.
        Assert.True(_highBuffer.CanFit(HighBufferRequestSize, HighRangeMin, UInt32.MaxValue),
            $"buffer 0x{(ulong)_highBuffer.BaseAddress:X} to 0x{(ulong)_highBuffer.EndAddress:X} " +
            $"(write pointer 0x{(ulong)_highBuffer.WritePointer:X}) has no {HighBufferRequestSize} free bytes between " +
            $"0x{HighRangeMin:X} and 0x{UInt32.MaxValue:X}.");

        byte[] jump = Utilities.AssembleAbsoluteJump(JumpTarget, true);

        Assert.True(jump.Length == ExpectedJumpLength,
            $"Expected a {ExpectedJumpLength}-byte absolute jump but got {jump.Length} bytes: {BitConverter.ToString(jump).Replace('-', ' ')}");
    }
}
