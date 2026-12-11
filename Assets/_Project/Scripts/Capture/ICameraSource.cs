using System;
using UnityEngine;

namespace VarusValgus.Capture
{
    /// <summary>
    /// A source of video frames (camera or video file) for the analysis pipeline.
    /// </summary>
    /// <remarks>
    /// Every implementation delivers frames <b>upright and un-mirrored</b>: rotation and
    /// mirroring are corrected at the source, so consumers never deal with device orientation.
    /// Consumers poll <see cref="FrameIndex"/> and process a frame only when it changes.
    /// </remarks>
    public interface ICameraSource : IDisposable
    {
        /// <summary>
        /// The latest upright, un-mirrored frame. May be replaced by a new texture when the
        /// frame size changes, so read it again whenever <see cref="FrameIndex"/> changes.
        /// Null until the first frame.
        /// </summary>
        Texture Texture { get; }

        /// <summary>True once at least one frame has been delivered since <see cref="Play"/>.</summary>
        bool IsReady { get; }

        /// <summary>Width divided by height of <see cref="Texture"/>; NaN while not ready.</summary>
        float AspectRatio { get; }

        /// <summary>Time of the current frame, in seconds, on a monotonic clock.</summary>
        double Timestamp { get; }

        /// <summary>Incremented once per new frame.</summary>
        long FrameIndex { get; }

        /// <summary>
        /// True when the camera faces the user. The UI shows such feeds mirrored (selfie view);
        /// the analysis always uses the un-mirrored <see cref="Texture"/>.
        /// </summary>
        bool IsFrontFacing { get; }

        /// <summary>Starts or resumes delivering frames.</summary>
        void Play();

        /// <summary>Stops delivering frames; <see cref="IsReady"/> becomes false.</summary>
        void Stop();
    }
}
