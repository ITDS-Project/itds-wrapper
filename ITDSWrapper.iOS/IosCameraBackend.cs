using System;
using System.Threading;
using Avalonia.Controls;
using AVFoundation;
using CoreFoundation;
using CoreMedia;
using CoreVideo;
using Foundation;
using ITDSWrapper.AudioVideo;

namespace ITDSWrapper.iOS;

public class IosCameraBackend : ICameraBackend
{
    private AVCaptureSession? _session;
    private AVCaptureVideoDataOutput? _output;
    private readonly DispatchQueue _sessionQueue = new("itds.camera.session", false);
    private readonly DispatchQueue _frameQueue = new("itds.camera.frames", false);
    private FrameDelegate? _frameDelegate;
    private bool _askedThisSession;

    private readonly Lock _frameLock = new();
    private uint[] _writeBuffer = [], _readyBuffer = [], _readBuffer = [];
    private uint _readyWidth, _readyHeight;
    private bool _frameReady;

    public bool IsActive { get; private set; }

    public bool Start(TopLevel? topLevel = null)
    {
        IsActive = true;
        switch (AVCaptureDevice.GetAuthorizationStatus(AVAuthorizationMediaType.Video))
        {
            case AVAuthorizationStatus.Authorized:
                _sessionQueue.DispatchAsync(StartSession);
                return true;

            case AVAuthorizationStatus.NotDetermined when !_askedThisSession:
                _askedThisSession = true;
                AVCaptureDevice.RequestAccessForMediaType(AVAuthorizationMediaType.Video, granted =>
                {
                    if (granted && IsActive)
                        _sessionQueue.DispatchAsync(StartSession);
                });
                return false;
            default:
                return false;
        }
    }

    public void Stop()
    {
        IsActive = false;
        _askedThisSession = false;
        _sessionQueue.DispatchAsync(() =>
        {
            if (!IsActive)
            {
                _session?.StopRunning();
            }
        });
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

    private void StartSession()
    {
        if (!IsActive)
            return;
        if (_session is null)
        {
            AVCaptureDevice? device =
                AVCaptureDevice.GetDefaultDevice(AVCaptureDeviceType.BuiltInWideAngleCamera, AVMediaTypes.Video,
                    AVCaptureDevicePosition.Back) ?? AVCaptureDevice.GetDefaultDevice(
                    AVCaptureDeviceType.BuiltInWideAngleCamera, AVMediaTypes.Video, AVCaptureDevicePosition.Front);
            if (device is null)
                return;

            AVCaptureDeviceInput? input = AVCaptureDeviceInput.FromDevice(device);
            _session = new() { SessionPreset = AVCaptureSession.Preset640x480 };
            _session.BeginConfiguration();
            if (input is not null && _session.CanAddInput(input))
            {
                _session.AddInput(input);
            }

            _output = new()
            {
                AlwaysDiscardsLateVideoFrames = true,
                WeakVideoSettings = new CVPixelBufferAttributes { PixelFormatType = CVPixelFormatType.CV32BGRA }
                    .Dictionary,
            };
            _frameDelegate = new(this);
            _output.SetSampleBufferDelegate(_frameDelegate, _frameQueue);
            if (_session.CanAddOutput(_output))
                _session.AddOutput(_output);
            AVCaptureConnection? connection =
                _output.ConnectionFromMediaType(AVMediaTypes.Video.GetConstant() ?? new NSString());
            if (connection is not null && OperatingSystem.IsIOSVersionAtLeast(17))
            {
                if (connection.IsVideoRotationAngleSupported(90))
                {
                    connection.VideoRotationAngle = 90;
                }
            }
            else if (connection is not null)
            {
                connection.VideoOrientation = AVCaptureVideoOrientation.Portrait;
            }

            _session.CommitConfiguration();
        }
        if (!_session.Running)
            _session.StartRunning();
    }

    private unsafe void ProcessImage(CVPixelBuffer pixelBuffer)
    {
        pixelBuffer.Lock(CVPixelBufferLock.ReadOnly);
        try
        {
            int width = (int)pixelBuffer.Width;
            int height = (int)pixelBuffer.Height;
            int rowStride = (int)pixelBuffer.BytesPerRow;
            byte* source = (byte*)pixelBuffer.BaseAddress;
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
                        destinationRow[x] = sourceRow[x] & 0x00FFFFFF;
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
        finally
        {
            pixelBuffer.Unlock(CVPixelBufferLock.ReadOnly);
        }
    }

    private class FrameDelegate(IosCameraBackend backend) : AVCaptureVideoDataOutputSampleBufferDelegate
    {
        public override void DidOutputSampleBuffer(AVCaptureOutput captureOutput, CMSampleBuffer sampleBuffer, AVCaptureConnection connection)
        {
            try
            {
                using CVPixelBuffer? pixelBuffer = sampleBuffer.GetImageBuffer() as CVPixelBuffer;
                if (pixelBuffer is not null)
                {
                    backend.ProcessImage(pixelBuffer);
                }
            }
            finally
            {
                sampleBuffer.Dispose();
            }
        }
    }
}