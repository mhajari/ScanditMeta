using System;

namespace ScanditMeta.Scanning
{
    /// <summary>
    /// Turns barcodes seen by the passthrough cameras into events: <see cref="ScanditBarcodeScanner"/> on the
    /// Quest 3, <see cref="NoBarcodeScanner"/> (scans simulated from the Voice Simulator window) in the editor.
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
        public string Status => "Simulated scanner (editor): use Window > ScanditMeta > Voice Simulator to fake a scan.";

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
