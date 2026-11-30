using System;

namespace ScanditMeta.Scanning
{
    /// <summary>
    /// Turns barcodes seen by the passthrough cameras into events. The Scandit implementation
    /// comes in the Scandit bridge milestone (see roadmap #1); until then <see cref="NoBarcodeScanner"/> is used.
    /// </summary>
    public interface IBarcodeScanner
    {
        string Status { get; }

        /// <summary>data, symbology</summary>
        event Action<string, string> BarcodeScanned;

        void StartScanning();
        void StopScanning();
    }

    public sealed class NoBarcodeScanner : IBarcodeScanner
    {
        public string Status => "Scanner not connected yet (Scandit bridge is a later milestone).";

        public event Action<string, string> BarcodeScanned;

        public void StartScanning()
        {
        }

        public void StopScanning()
        {
        }

        /// <summary>Editor simulator: pretend a code was scanned.</summary>
        public void Simulate(string data, string symbology = "ean13")
        {
            BarcodeScanned?.Invoke(data, symbology);
        }
    }
}
