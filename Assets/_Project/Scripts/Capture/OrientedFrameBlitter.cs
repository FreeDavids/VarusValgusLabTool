using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace VarusValgus.Capture
{
    /// <summary>
    /// Copies raw source frames into an upright, un-mirrored <see cref="RenderTexture"/> on the GPU.
    /// Shared by all <see cref="ICameraSource"/> implementations.
    /// </summary>
    /// <remarks>
    /// The target is created once and recreated only when the output size changes, so the
    /// per-frame <see cref="Blit"/> does not allocate.
    /// </remarks>
    internal sealed class OrientedFrameBlitter : IDisposable
    {
        private static readonly int UvRow0Id = Shader.PropertyToID("_UvRow0");
        private static readonly int UvRow1Id = Shader.PropertyToID("_UvRow1");

        private Material _material;
        private RenderTexture _target;

        /// <param name="orientShader">The <c>Hidden/VarusValgus/OrientBlit</c> shader. Referenced
        /// explicitly (not via Shader.Find) so it is included in builds.</param>
        public OrientedFrameBlitter(Shader orientShader)
        {
            if (orientShader == null)
            {
                throw new ArgumentNullException(nameof(orientShader));
            }

            _material = new Material(orientShader) { hideFlags = HideFlags.HideAndDontSave };
        }

        /// <summary>The upright frame; null before the first <see cref="Blit"/>.</summary>
        public RenderTexture Target => _target;

        /// <summary>Copies <paramref name="source"/> into <see cref="Target"/> applying <paramref name="orientation"/>.</summary>
        public void Blit(Texture source, FrameOrientation orientation)
        {
            Vector2Int size = orientation.GetOutputSize(source.width, source.height);
            EnsureTarget(size.x, size.y);

            orientation.GetUvTransform(out Vector4 row0, out Vector4 row1);
            _material.SetVector(UvRow0Id, row0);
            _material.SetVector(UvRow1Id, row1);
            Graphics.Blit(source, _target, _material);
        }

        public void Dispose()
        {
            ReleaseTarget();
            DestroyObject(_material);
            _material = null;
        }

        private void EnsureTarget(int width, int height)
        {
            if (_target != null && _target.width == width && _target.height == height)
            {
                return;
            }

            ReleaseTarget();
            _target = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
            {
                name = "UprightFrame",
                hideFlags = HideFlags.HideAndDontSave
            };
            _target.Create();
        }

        private void ReleaseTarget()
        {
            if (_target == null)
            {
                return;
            }

            _target.Release();
            DestroyObject(_target);
            _target = null;
        }

        private static void DestroyObject(Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(obj);
            }
            else
            {
                Object.DestroyImmediate(obj);
            }
        }
    }
}
