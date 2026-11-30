using System;

namespace ScanditMeta.Scanning
{
    /// <summary>
    /// One frame processed by Scandit MatrixScan, as sent by ScanditBridge.java: every barcode currently
    /// tracked, with its corners in camera-frame pixels (origin top-left, y down).
    /// </summary>
    [Serializable]
    public sealed class ScanditFrame
    {
        public int w;
        public int h;
        public int orientation;

        /// <summary>When the camera captured the frame, on Android's System.nanoTime() clock.</summary>
        public long captureNs;

        public TrackedBarcode[] barcodes;
    }

    [Serializable]
    public sealed class TrackedBarcode
    {
        public int id;
        public string data;
        public string symbology;

        /// <summary>Corners as x,y pairs: top-left, top-right, bottom-right, bottom-left.</summary>
        public float[] quad;
    }

    /// <summary>Calibration of the passthrough camera Scandit opened (Android Camera2 conventions).</summary>
    [Serializable]
    public sealed class CameraCalibration
    {
        public string id;
        public float fx, fy, cx, cy;
        public int sensorW, sensorH;
        public float tx, ty, tz;
        public float qx, qy, qz, qw;
    }
}
