using System.Drawing;
using Emgu.CV;
using Emgu.CV.CvEnum;

namespace FacialRecognitionSystem.Core.Camera;

/// <summary>
/// Captures frames on a background loop. The Mat passed to FrameCaptured is owned by
/// CameraService and disposed right after the (synchronous) event dispatch returns —
/// subscribers must not dispose it, and must Clone() if they need to keep it longer.
/// </summary>
public sealed class CameraService : IDisposable
{
    /// <summary>The underlying OpenCV video capture device.</summary>
    private readonly VideoCapture _capture;

    /// <summary>Signals the capture loop to stop; non-null only while the loop is running.</summary>
    private CancellationTokenSource? _cts;

    /// <summary>The background task running <see cref="CaptureLoop"/>; non-null only while the loop is running.</summary>
    private Task? _captureTask;

    /// <summary>
    /// Raised on a background thread for each frame read from the camera. Subscribers must not dispose
    /// the supplied <see cref="Mat"/> and must <c>Clone()</c> it to retain it beyond the handler call.
    /// </summary>
    public event EventHandler<Mat>? FrameCaptured;

    /// <summary>
    /// Opens the camera at the given device index. Does not start capturing; call <see cref="Start"/> for that.
    /// </summary>
    /// <param name="cameraIndex">The OS device index of the camera to open. Defaults to the first camera.</param>
    public CameraService(int cameraIndex = 0)
    {
        _capture = new VideoCapture(cameraIndex);
    }

    /// <summary>The camera's currently reported frame size, as exposed by the underlying capture device.</summary>
    public Size FrameSize => new(
        (int)_capture.Get(CapProp.FrameWidth),
        (int)_capture.Get(CapProp.FrameHeight));

    /// <summary>
    /// Reads one frame synchronously to get the camera's actual delivered resolution.
    /// VideoCapture's reported FrameSize property can lag the device's real negotiated
    /// format right after opening, which made FaceDetectorYN silently detect nothing
    /// when sized from FrameSize instead of an actual frame. Call before Start().
    /// </summary>
    /// <returns>The size of an actual captured frame, or <see cref="FrameSize"/> if no frame could be read.</returns>
    public Size GetActualFrameSize()
    {
        using var frame = new Mat();
        if (_capture.Read(frame) && !frame.IsEmpty) return frame.Size;
        return FrameSize;
    }

    /// <summary>
    /// Starts the background capture loop, if it is not already running. Frames are reported via
    /// <see cref="FrameCaptured"/> until <see cref="Stop"/> or <see cref="Dispose"/> is called.
    /// </summary>
    public void Start()
    {
        if (_captureTask is not null) return;

        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        _captureTask = Task.Run(() => CaptureLoop(token), token);
    }

    /// <summary>
    /// Signals the capture loop to stop and blocks until it has fully exited. Safe to call when not running.
    /// </summary>
    public void Stop()
    {
        if (_cts is null) return;

        _cts.Cancel();
        try
        {
            _captureTask?.Wait();
        }
        catch (AggregateException)
        {
            // expected on cancellation
        }

        _cts.Dispose();
        _cts = null;
        _captureTask = null;
    }

    /// <summary>
    /// Runs on a background thread for the lifetime of the capture session, repeatedly reading frames
    /// and raising <see cref="FrameCaptured"/>. Backs off briefly between retries when a read fails (e.g.
    /// no camera present) to avoid pegging a CPU core, while remaining promptly cancellable.
    /// </summary>
    /// <param name="token">Signals when the loop should stop.</param>
    private void CaptureLoop(CancellationToken token)
    {
        using var frame = new Mat();
        while (!token.IsCancellationRequested)
        {
            if (!_capture.Read(frame) || frame.IsEmpty)
            {
                token.WaitHandle.WaitOne(10);
                continue;
            }

            using var snapshot = frame.Clone();
            FrameCaptured?.Invoke(this, snapshot);
        }
    }

    /// <summary>Stops the capture loop, if running, and releases the underlying camera device.</summary>
    public void Dispose()
    {
        Stop();
        _capture.Dispose();
    }
}
