using UnityEngine;

namespace VarusValgus.Capture
{
    /// <summary>
    /// <see cref="ICameraSource"/> backed by a device camera (<see cref="WebCamTexture"/>).
    /// Prefers the front-facing camera; falls back to the first available device (e.g. a PC webcam).
    /// </summary>
    /// <remarks>
    /// Runs before default scripts so consumers see the frame of the current Update.
    /// Camera permission on Android is handled in Step 7.
    /// </remarks>
    [DefaultExecutionOrder(-100)]
    public sealed class WebCamSource : MonoBehaviour, ICameraSource
    {
        // WebCamTexture reports a 16x16 placeholder size until the first real frame arrives.
        private const int PlaceholderSize = 16;

        [SerializeField, Tooltip("Hidden/VarusValgus/OrientBlit. Referenced here so it is included in builds.")]
        private Shader _orientShader;

        [SerializeField, Tooltip("Use the user-facing camera when the device has one.")]
        private bool _preferFrontFacing = true;

        // 720p at 30 fps: well above BlazePose's input resolution (256x256) while keeping camera
        // bandwidth and blit cost low on mid-range devices; 30 fps is the project's target rate.
        [SerializeField, Tooltip("Requested capture width in pixels; the device may choose another size.")]
        private int _requestedWidth = 1280;

        [SerializeField, Tooltip("Requested capture height in pixels; the device may choose another size.")]
        private int _requestedHeight = 720;

        [SerializeField, Tooltip("Requested capture frame rate.")]
        private int _requestedFps = 30;

        [SerializeField, Tooltip("Mirror the upright frame horizontally. Enable only if this device delivers a mirrored image (verify per device).")]
        private bool _mirrorX;

        private WebCamTexture _webCam;
        private OrientedFrameBlitter _blitter;

        public Texture Texture => _blitter?.Target;

        public bool IsReady { get; private set; }

        public float AspectRatio
        {
            get
            {
                Texture texture = Texture;
                return IsReady && texture != null ? (float)texture.width / texture.height : float.NaN;
            }
        }

        public double Timestamp { get; private set; }

        public long FrameIndex { get; private set; }

        public bool IsFrontFacing { get; private set; }

        /// <summary>Name of the device in use; null before <see cref="Play"/>.</summary>
        public string DeviceName => _webCam != null ? _webCam.deviceName : null;

        public void Play()
        {
            if (_webCam != null)
            {
                _webCam.Play();
                return;
            }

            WebCamDevice[] devices = WebCamTexture.devices;
            if (devices.Length == 0)
            {
                Debug.LogError("[WebCamSource] No camera device found.", this);
                return;
            }

            int index = 0;
            if (_preferFrontFacing)
            {
                for (int i = 0; i < devices.Length; i++)
                {
                    if (devices[i].isFrontFacing)
                    {
                        index = i;
                        break;
                    }
                }
            }

            _blitter ??= new OrientedFrameBlitter(_orientShader);
            IsFrontFacing = devices[index].isFrontFacing;
            _webCam = new WebCamTexture(devices[index].name, _requestedWidth, _requestedHeight, _requestedFps);
            _webCam.Play();
        }

        public void Stop()
        {
            if (_webCam != null)
            {
                _webCam.Stop();
            }

            IsReady = false;
        }

        public void Dispose()
        {
            Stop();

            if (_webCam != null)
            {
                Destroy(_webCam);
                _webCam = null;
            }

            _blitter?.Dispose();
            _blitter = null;
        }

        private void Update()
        {
            if (_webCam == null || !_webCam.isPlaying || !_webCam.didUpdateThisFrame)
            {
                return;
            }

            if (_webCam.width <= PlaceholderSize)
            {
                return;
            }

            var orientation = new FrameOrientation(
                _webCam.videoRotationAngle, _mirrorX, _webCam.videoVerticallyMirrored);
            _blitter.Blit(_webCam, orientation);

            Timestamp = Time.realtimeSinceStartupAsDouble;
            FrameIndex++;
            IsReady = true;
        }

        private void OnDestroy()
        {
            Dispose();
        }
    }
}
