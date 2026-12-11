using System;
using UnityEngine;

namespace VarusValgus.Capture
{
    /// <summary>
    /// Describes how to turn a raw source frame into an upright, un-mirrored frame:
    /// a clockwise rotation, an optional source vertical flip and an optional horizontal mirror.
    /// </summary>
    /// <remarks>
    /// UV convention: Unity texture coordinates, origin bottom-left, v up. The mapping goes
    /// from an output UV to the source UV to sample, so it can drive a blit shader directly.
    /// Order (from output back to source): undo mirror → undo rotation → undo vertical flip.
    /// </remarks>
    public readonly struct FrameOrientation
    {
        /// <summary>Creates an orientation.</summary>
        /// <param name="rotationDegrees">
        /// Clockwise rotation to apply to the source to make it upright (e.g.
        /// <c>WebCamTexture.videoRotationAngle</c>). Must be a multiple of 90; normalized to 0..270.
        /// </param>
        /// <param name="mirrorX">Mirror the upright frame horizontally (undo a mirrored camera image).</param>
        /// <param name="flipY">The source is stored upside down (e.g. <c>WebCamTexture.videoVerticallyMirrored</c>).</param>
        /// <exception cref="ArgumentException"><paramref name="rotationDegrees"/> is not a multiple of 90.</exception>
        public FrameOrientation(int rotationDegrees, bool mirrorX, bool flipY)
        {
            if (rotationDegrees % 90 != 0)
            {
                throw new ArgumentException("Rotation must be a multiple of 90 degrees.", nameof(rotationDegrees));
            }

            RotationDegrees = ((rotationDegrees % 360) + 360) % 360;
            MirrorX = mirrorX;
            FlipY = flipY;
        }

        /// <summary>Clockwise rotation in degrees: 0, 90, 180 or 270.</summary>
        public int RotationDegrees { get; }

        /// <summary>Mirror the upright frame horizontally.</summary>
        public bool MirrorX { get; }

        /// <summary>The source is stored upside down.</summary>
        public bool FlipY { get; }

        /// <summary>True when the rotation swaps width and height (90° or 270°).</summary>
        public bool SwapsDimensions => RotationDegrees == 90 || RotationDegrees == 270;

        /// <summary>Size of the upright frame for a source of the given size.</summary>
        public Vector2Int GetOutputSize(int sourceWidth, int sourceHeight)
        {
            return SwapsDimensions
                ? new Vector2Int(sourceHeight, sourceWidth)
                : new Vector2Int(sourceWidth, sourceHeight);
        }

        /// <summary>Source UV sampled for a given output UV.</summary>
        public Vector2 SourceUv(Vector2 outputUv)
        {
            float u = MirrorX ? 1f - outputUv.x : outputUv.x;
            float v = outputUv.y;

            Vector2 source;
            switch (RotationDegrees)
            {
                case 90:
                    source = new Vector2(1f - v, u);
                    break;
                case 180:
                    source = new Vector2(1f - u, 1f - v);
                    break;
                case 270:
                    source = new Vector2(v, 1f - u);
                    break;
                default:
                    source = new Vector2(u, v);
                    break;
            }

            if (FlipY)
            {
                source.y = 1f - source.y;
            }

            return source;
        }

        /// <summary>
        /// The same mapping as <see cref="SourceUv"/> as an affine transform:
        /// <c>source.u = dot(row0.xyz, (u, v, 1))</c>, <c>source.v = dot(row1.xyz, (u, v, 1))</c>.
        /// </summary>
        public void GetUvTransform(out Vector4 row0, out Vector4 row1)
        {
            // The mapping is affine, so three points define it.
            Vector2 origin = SourceUv(Vector2.zero);
            Vector2 alongU = SourceUv(Vector2.right) - origin;
            Vector2 alongV = SourceUv(Vector2.up) - origin;

            row0 = new Vector4(alongU.x, alongV.x, origin.x, 0f);
            row1 = new Vector4(alongU.y, alongV.y, origin.y, 0f);
        }
    }
}
