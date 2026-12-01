// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Native;

using System;

/// <summary>
/// Handles the cursor clipping with the Windows API.
/// </summary>
public static class MouseHandler
{
    private static readonly object ClipStateLock = new ();
    private static NativeMethods.NativeRectangle? lastTargetRectangle;
    private static NativeMethods.NativeRectangle? lastAppliedClipRectangle;

    /// <summary>
    /// Locks the cursor to the given border, skipping the call when the same lock is still in place.
    /// </summary>
    /// <param name="border">The border to lock the cursor to.</param>
    /// <returns>Whether the cursor is locked to the border.</returns>
    public static bool LockCursorToBorder(BorderDimensions border)
    {
        var rect = default(NativeMethods.NativeRectangle);
        rect.top = border.Top;
        rect.bottom = border.Bottom;
        rect.left = border.Left;
        rect.right = border.Right;

        lock (ClipStateLock)
        {
            // Skip re-clipping when the target is unchanged and our clip is still in place; repeated ClipCursor calls make the pointer stutter.
            // Windows clamps the clip to the screen, so compare against the clip it reported after our last apply, not the raw target.
            if (lastTargetRectangle is { } previousTarget
                && lastAppliedClipRectangle is { } previousClip
                && AreRectanglesEqual(previousTarget, rect)
                && NativeMethods.GetClipCursor(out var currentClip)
                && AreRectanglesEqual(currentClip, previousClip))
            {
                return true;
            }

            if (!NativeMethods.ClipCursor(rect))
            {
                lastTargetRectangle = null;
                lastAppliedClipRectangle = null;
                return false;
            }

            lastTargetRectangle = rect;
            lastAppliedClipRectangle = NativeMethods.GetClipCursor(out var appliedClip) ? appliedClip : null;

            return true;
        }
    }

    /// <summary>
    /// Removes the cursor clips and unlocks it for free movement.
    /// </summary>
    /// <returns>Whether the removal of the cursor clipping was a success.</returns>
    public static bool UnlockCursor()
    {
        lock (ClipStateLock)
        {
            lastTargetRectangle = null;
            lastAppliedClipRectangle = null;
        }

        return NativeMethods.ClipCursor(IntPtr.Zero);
    }

    /// <summary>
    /// Compares two rectangles by their edges.
    /// </summary>
    /// <param name="firstRectangle">The first rectangle.</param>
    /// <param name="secondRectangle">The second rectangle.</param>
    /// <returns>Whether both rectangles have the same edges.</returns>
    private static bool AreRectanglesEqual(NativeMethods.NativeRectangle firstRectangle, NativeMethods.NativeRectangle secondRectangle)
    {
        return firstRectangle.left == secondRectangle.left
            && firstRectangle.top == secondRectangle.top
            && firstRectangle.right == secondRectangle.right
            && firstRectangle.bottom == secondRectangle.bottom;
    }
}
