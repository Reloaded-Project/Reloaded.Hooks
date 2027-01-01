using System;
using Reloaded.Hooks.Internal;
using Reloaded.Hooks.Internal.Testing;
using Reloaded.Hooks.Tools;
using Xunit;

namespace Reloaded.Hooks.Tests.X64;

// Use https://github.com/Reloaded-Project/Reloaded.Hooks/pull/32 for reference.
//
// On x64, we keep the pointer below 0x80000000.
//
// Reason illustrated below:
//
//    | Address    | Bytes                   |
//    |------------|-------------------------|
//    | 0x7FFF0000 | FF 24 25 00 00 FF 7F    |
//    | 0x80010000 | 67 FF 24 25 00 00 01 80 |
//
// When we build an absolute jump/call; an encoding that uses 8 bytes
// is needed instead of 7; due to signed/unsigned.
//
// However, our default library settings assume a limit of 7 bytes.
// So we need to cap where we set the target at.
//
// These tests are our means around it.

/// <summary>
/// Ensures x64 absolute jump/call assembles to <see cref="ExpectedLength"/> (7) bytes.
/// Even when a buffer at or above <see cref="HighRangeMin"/> (0x80000000) bytes.
///
/// Our library defaults cap to 7 bytes, so an unexpected write of 8, could go kaboom.
/// </summary>
public class AbsoluteSlotRangeTest : IDisposable
{
    private const uint HighRangeMin = 0x80000000;
    private const int HighBufferRequestSize = 64;
    private const int ExpectedLength = 7;

    // Dummy value inside buffer in high mem.
    private const uint Target = 0x12345678;

    // Buffer in the > 0x80000000 range.
    private MemoryBuffer _highBuffer;
    private int _originalIndex;

    public AbsoluteSlotRangeTest()
    {
        _highBuffer = UtilitiesTesting.FindOrCreateBufferFirst(HighBufferRequestSize, HighRangeMin, UInt32.MaxValue, out _originalIndex);
    }

    public void Dispose()
    {
        UtilitiesTesting.RestoreBuffer(_highBuffer, _originalIndex);
    }

    [Fact]
    public void AbsoluteJump_ShouldHaveExpectedLength_WhenUsingHighBuffer()
    {
        // Arrange
        AssertHighBufferFits();

        // Act
        byte[] jump = Utilities.AssembleAbsoluteJump(Target, true);

        // Assert
        Assert.Equal(ExpectedLength, jump.Length);
    }

    [Fact]
    public void AbsoluteCall_ShouldHaveExpectedLength_WhenUsingHighBuffer()
    {
        // Arrange
        AssertHighBufferFits();

        // Act
        byte[] call = Utilities.Assembler.Assemble(new[] { "use64", Utilities.GetAbsoluteCallMnemonics(Target, true) });

        // Assert
        Assert.Equal(ExpectedLength, call.Length);
    }

    // Ensure we set the test up correctly.
    private void AssertHighBufferFits()
    {
        Assert.True(_highBuffer.CanFit(HighBufferRequestSize, HighRangeMin, UInt32.MaxValue),
            $"buffer 0x{(ulong)_highBuffer.BaseAddress:X} to 0x{(ulong)_highBuffer.EndAddress:X} " +
            $"(write pointer 0x{(ulong)_highBuffer.WritePointer:X}) has no {HighBufferRequestSize} free bytes between " +
            $"0x{HighRangeMin:X} and 0x{UInt32.MaxValue:X}.");
    }
}
