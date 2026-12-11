using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VarusValgus.Capture;

namespace VarusValgus.Tests.PlayMode
{
    /// <summary>
    /// Needs a physical camera and turns it on, so it is opt-in: it is ignored unless the
    /// Editor session flag <see cref="EnableFlag"/> is set (SessionState, cleared when the Editor
    /// closes). It saves the upright frame to Temp/Captures/webcam.png for a visual orientation check.
    /// </summary>
    /// <remarks>NUnit [Explicit] is not used because the command-line runner cannot select explicit tests.</remarks>
    [Category("Hardware")]
    public class WebCamSourceHardwareTests
    {
        /// <summary>Set with <c>UnityEditor.SessionState.SetBool(EnableFlag, true)</c> to run this fixture.</summary>
        public const string EnableFlag = "VarusValgus.RunHardwareTests";

        private const float StartupTimeoutSeconds = 10f;
        private const float SamplingSeconds = 1f;

        private GameObject _host;

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
            {
                Object.Destroy(_host);
            }
        }

        [SetUp]
        public void SetUp()
        {
#if UNITY_EDITOR
            bool enabled = UnityEditor.SessionState.GetBool(EnableFlag, false);
#else
            bool enabled = false;
#endif
            if (!enabled)
            {
                Assert.Ignore($"Hardware tests are opt-in: set SessionState '{EnableFlag}' to true.");
            }

            if (WebCamTexture.devices.Length == 0)
            {
                Assert.Ignore("No camera device available.");
            }
        }

        [UnityTest]
        public IEnumerator WebCam_DeliversUprightFrames()
        {
            _host = new GameObject("WebCamSourceTest");
            _host.SetActive(false);
            WebCamSource source = _host.AddComponent<WebCamSource>();
#if UNITY_EDITOR
            var serialized = new UnityEditor.SerializedObject(source);
            serialized.FindProperty("_orientShader").objectReferenceValue = Shader.Find("Hidden/VarusValgus/OrientBlit");
            serialized.ApplyModifiedPropertiesWithoutUndo();
#endif
            _host.SetActive(true);

            source.Play();
            float start = Time.realtimeSinceStartup;
            while (!source.IsReady && Time.realtimeSinceStartup - start < StartupTimeoutSeconds)
            {
                yield return null;
            }

            Assert.IsTrue(source.IsReady, "Camera did not deliver a frame in time.");
            Assert.IsNotNull(source.Texture);
            Assert.Greater(source.AspectRatio, 0f);

            long firstIndex = source.FrameIndex;
            double firstTimestamp = source.Timestamp;
            start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < SamplingSeconds)
            {
                yield return null;
            }

            Assert.Greater(source.FrameIndex, firstIndex, "No new frames.");
            Assert.Greater(source.Timestamp, firstTimestamp, "Timestamp did not advance.");

            SavePng(source.Texture, Path.Combine("Temp", "Captures", "webcam.png"));
            Debug.Log($"[WebCamSourceHardwareTests] device={source.DeviceName} " +
                      $"frontFacing={source.IsFrontFacing} size={source.Texture.width}x{source.Texture.height} " +
                      $"frames/s≈{(source.FrameIndex - firstIndex) / SamplingSeconds}");
        }

        private static void SavePng(Texture texture, string path)
        {
            var renderTexture = (RenderTexture)texture;
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = renderTexture;
            var readback = new Texture2D(renderTexture.width, renderTexture.height, TextureFormat.RGBA32, false);
            readback.ReadPixels(new Rect(0, 0, renderTexture.width, renderTexture.height), 0, 0);
            readback.Apply();
            RenderTexture.active = previous;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, readback.EncodeToPNG());
            Object.Destroy(readback);
        }
    }
}
