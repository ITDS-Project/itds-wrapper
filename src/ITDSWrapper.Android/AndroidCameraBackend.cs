using System;
using System.Threading;
using Android;
using Android.Content.PM;
using Android.Views;
using AndroidX.Camera.Core;
using AndroidX.Camera.Lifecycle;
using AndroidX.Core.Content;
using Avalonia.Controls;
using Google.Common.Util.Concurrent;
using ITDSWrapper.AudioVideo;
using Java.Lang;
using Java.Util.Concurrent;

namespace ITDSWrapper.Android;

public class AndroidCameraBackend : ICameraBackend
{
    private ProcessCameraProvider? _cameraProvider;
    private ImageAnalysis? _analysis;
    private readonly IExecutorService _analysisExecutor = Executors.NewSingleThreadExecutor()!;
    private bool _bound;
    private bool _askedThisSession;
    
    private readonly Lock _frameLock = new();
    private uint[] _writeBuffer = [], _readyBuffer = [], _readBuffer = [];
    private uint _readyWidth, _readyHeight;
    private bool _frameReady;

    public MainActivity? Activity
    {
        get => field;
        set
        {
            field = value;
            _bound = false;
            if (IsActive)
                value?.RunOnUiThread(Bind);
        }
    }
    
    public bool IsActive { get; private set; }
    public bool Start(TopLevel? topLevel = null)
    {
        if (Activity is null)
            return false;

        IsActive = true;

        if (ContextCompat.CheckSelfPermission(Activity, Manifest.Permission.Camera) != Permission.Granted)
        {
            if (!_askedThisSession)
            {
                _askedThisSession = true;
                Activity.RunOnUiThread(() => Activity.RequestPermissions([Manifest.Permission.Camera], 1002));
            }

            return false;
        }
        
        Activity.RunOnUiThread(Bind);
        return true;
    }

    public void Stop()
    {
        IsActive = false;
        _askedThisSession = false;
        Activity?.RunOnUiThread(Unbind);
        lock (_frameLock)
        {
            _frameReady = false;
        }
    }

    public uint[] GetFrame(out uint width, out uint height)
    {
        lock (_frameLock)
        {
            width = _readyWidth;
            height = _readyHeight;
            if (!_frameReady)
                return [];

            (_readyBuffer, _readBuffer) = (_readBuffer, _readyBuffer);
            _frameReady = false;
            return _readBuffer;
        }
    }

    public void UpdateRotation()
    {
        if (_analysis is null || Activity is null)
            return;

        Display? display = OperatingSystem.IsAndroidVersionAtLeast(30)
            ? Activity.Display
            : Activity.WindowManager?.DefaultDisplay;
        if (display is not null)
            _analysis.TargetRotation = (int)display.Rotation;
    }
    
    private void Bind()
    {
        if (!IsActive || _bound || Activity is null)
            return;

        if (_cameraProvider is null)
        {
            IListenableFuture future = ProcessCameraProvider.GetInstance(Activity);
            future.AddListener(new Runnable(() =>
            {
                try
                {
                    _cameraProvider = (ProcessCameraProvider)future.Get()!;
                    Bind();
                }
                catch
                {
                    Console.WriteLine("Failed to bind camera");
                }
            }), ContextCompat.GetMainExecutor(Activity));
            return;
        }

        try
        {
            CameraSelector selector = _cameraProvider.HasCamera(CameraSelector.DefaultBackCamera!)
                ? CameraSelector.DefaultBackCamera!
                : CameraSelector.DefaultFrontCamera!;

            _analysis ??= new ImageAnalysis.Builder()
                .SetBackpressureStrategy(ImageAnalysis.StrategyKeepOnlyLatest)!
                .SetOutputImageFormat(ImageAnalysis.OutputImageFormatRgba8888)!
                .SetOutputImageRotationEnabled(true)!
                .Build()!;
            _analysis.SetAnalyzer(_analysisExecutor, new FrameAnalyzer(this));

            _cameraProvider.Unbind(_analysis);
            _cameraProvider.BindToLifecycle(Activity, selector, _analysis);
            _bound = true;
        }
        catch
        {
            Console.WriteLine("Failed to bind camera");
        }
    }

    private void Unbind()
    {
        if (IsActive || !_bound)
            return;

        if (_analysis is not null)
        {
            _analysis.ClearAnalyzer();
            _cameraProvider?.Unbind(_analysis);
        }

        _bound = false;
    }

    private unsafe void ProcessImage(IImageProxy image)
    {
        int width = image.Width;
        int height = image.Height;
        IImageProxyPlaneProxy? plane = image.GetPlanes()?[0];
        if (plane?.Buffer is null || width <= 0 || height <= 0)
            return;

        int rowStride = plane.RowStride;
        byte* source = (byte*)plane.Buffer.GetDirectBufferAddress();
        if (source == null)
            return;
        
        if (_writeBuffer.Length != width * height)
            _writeBuffer = new uint[width * height];

        fixed (uint* destination = _writeBuffer)
        {
            for (int y = 0; y < height; y++)
            {
                uint* sourceRow = (uint*)(source + (long)y * rowStride);
                uint* destinationRow = destination + (long)y * width;
                for (int x = 0; x < width; x++)
                {
                    uint rgba = sourceRow[x];
                    destinationRow[x] = ((rgba & 0xFF) << 16) | (rgba & 0xFF00) | ((rgba >> 16) & 0xFF);
                }
            }
        }

        lock (_frameLock)
        {
            (_writeBuffer, _readyBuffer) = (_readyBuffer, _writeBuffer);
            _readyWidth = (uint)width;
            _readyHeight = (uint)height;
            _frameReady = true;
        }
    }

    private class FrameAnalyzer(AndroidCameraBackend backend) : Java.Lang.Object, ImageAnalysis.IAnalyzer
    {
        public void Analyze(IImageProxy? p0)
        {
            if (p0 is null)
                return;

            try
            {
                backend.ProcessImage(p0);
            }
            finally
            {
                p0.Close();
            }
        }
    }
}