package com.mohsen.scanditmeta.scandit;

import android.content.Context;
import android.hardware.camera2.CameraCharacteristics;
import android.hardware.camera2.CameraManager;
import android.util.Log;

import com.scandit.datacapture.barcode.batch.capture.BarcodeBatch;
import com.scandit.datacapture.barcode.batch.capture.BarcodeBatchListener;
import com.scandit.datacapture.barcode.batch.capture.BarcodeBatchSession;
import com.scandit.datacapture.barcode.batch.capture.BarcodeBatchSettings;
import com.scandit.datacapture.barcode.batch.data.TrackedBarcode;
import com.scandit.datacapture.barcode.data.Symbology;
import com.scandit.datacapture.core.capture.DataCaptureContext;
import com.scandit.datacapture.core.capture.DataCaptureContextListener;
import com.scandit.datacapture.core.common.ContextStatus;
import com.scandit.datacapture.core.common.geometry.Point;
import com.scandit.datacapture.core.common.geometry.Quadrilateral;
import com.scandit.datacapture.core.data.FrameData;
import com.scandit.datacapture.core.source.Camera;
import com.scandit.datacapture.core.source.CameraPosition;
import com.scandit.datacapture.core.source.CameraSettings;
import com.scandit.datacapture.core.source.FrameSource;
import com.scandit.datacapture.core.source.FrameSourceListener;
import com.scandit.datacapture.core.source.FrameSourceState;

import org.json.JSONArray;
import org.json.JSONObject;

import java.util.HashSet;
import java.util.Map;
import java.util.Set;

/**
 * Bridge between Unity and Scandit MatrixScan (BarcodeBatch) on the Quest 3 passthrough camera.
 * Unity calls start()/stop(); results go back through the Listener (an AndroidJavaProxy in C#)
 * and are also written to logcat under the tag "ScanditBridge".
 */
public final class ScanditBridge {
    public interface Listener {
        void onStatus(String message);
        void onBarcodes(String json);
    }

    private static final String TAG = "ScanditBridge";
    private static DataCaptureContext context;
    private static Camera camera;
    private static BarcodeBatch batch;
    private static Listener listener;
    private static long frameCount;

    private ScanditBridge() {}

    /**
     * Calibration of the first world-facing (back) camera, the one Scandit opens:
     * intrinsics (fx, fy, cx, cy), sensor size, and lens pose relative to the head, as JSON.
     */
    public static String getCalibration(Context appContext) {
        try {
            CameraManager mgr = (CameraManager) appContext.getSystemService(Context.CAMERA_SERVICE);
            for (String id : mgr.getCameraIdList()) {
                CameraCharacteristics c = mgr.getCameraCharacteristics(id);
                Integer facing = c.get(CameraCharacteristics.LENS_FACING);
                if (facing == null || facing != CameraCharacteristics.LENS_FACING_BACK) continue;
                float[] k = c.get(CameraCharacteristics.LENS_INTRINSIC_CALIBRATION);
                float[] t = c.get(CameraCharacteristics.LENS_POSE_TRANSLATION);
                float[] r = c.get(CameraCharacteristics.LENS_POSE_ROTATION);
                android.graphics.Rect sensor = c.get(CameraCharacteristics.SENSOR_INFO_PRE_CORRECTION_ACTIVE_ARRAY_SIZE);
                if (k == null || t == null || r == null || sensor == null) continue;
                JSONObject o = new JSONObject();
                o.put("id", id);
                o.put("fx", k[0]); o.put("fy", k[1]); o.put("cx", k[2]); o.put("cy", k[3]);
                o.put("sensorW", sensor.width()); o.put("sensorH", sensor.height());
                o.put("tx", t[0]); o.put("ty", t[1]); o.put("tz", t[2]);
                o.put("qx", r[0]); o.put("qy", r[1]); o.put("qz", r[2]); o.put("qw", r[3]);
                Log.i(TAG, "Calibration: " + o);
                return o.toString();
            }
            return status("FAIL: no back camera with lens calibration found");
        } catch (Exception e) {
            return status("FAIL: calibration read failed: " + e);
        }
    }

    /** Converts a Scandit frame timestamp to System.nanoTime() (CLOCK_MONOTONIC) nanoseconds. */
    private static long toMonotonicNanos(long ts) {
        long mono = System.nanoTime();
        long boot = android.os.SystemClock.elapsedRealtimeNanos();
        long wallNs = System.currentTimeMillis() * 1_000_000L;
        long[] candidates = {ts, ts * 1000L, ts * 1_000_000L}; // ns, us, ms
        long best = mono;
        long bestErr = Long.MAX_VALUE;
        for (long c : candidates) {
            long[][] clocks = {{mono, 0}, {boot, boot - mono}, {wallNs, wallNs - mono}};
            for (long[] clk : clocks) {
                long err = Math.abs(clk[0] - c);
                if (err < bestErr) { bestErr = err; best = c - clk[1]; }
            }
        }
        if (!loggedClock) {
            loggedClock = true;
            Log.i(TAG, "Frame timestamp raw=" + ts + " nanoTime=" + mono + " elapsedRealtimeNanos=" + boot
                    + " -> capture age " + ((mono - best) / 1e6) + " ms (match error " + (bestErr / 1e6) + " ms)");
        }
        // If nothing matched within 1 s, the base is unknown: treat the frame as current.
        return bestErr < 1_000_000_000L ? best : mono;
    }

    private static boolean loggedClock;

    /** Lists the Camera2 devices the app can see, so we know what Scandit can pick from. */
    public static String describeCameras(Context appContext) {
        StringBuilder sb = new StringBuilder();
        try {
            CameraManager mgr = (CameraManager) appContext.getSystemService(Context.CAMERA_SERVICE);
            for (String id : mgr.getCameraIdList()) {
                CameraCharacteristics c = mgr.getCameraCharacteristics(id);
                Integer facing = c.get(CameraCharacteristics.LENS_FACING);
                String f = facing == null ? "?" : facing == CameraCharacteristics.LENS_FACING_BACK ? "back"
                        : facing == CameraCharacteristics.LENS_FACING_FRONT ? "front" : "external";
                sb.append("cam ").append(id).append(" (").append(f).append(") ");
            }
        } catch (Exception e) {
            sb.append("camera list failed: ").append(e);
        }
        String s = sb.toString().trim();
        Log.i(TAG, "Camera2 devices: " + s);
        return s;
    }

    public static synchronized String start(String licenseKey, Listener l) {
        listener = l;
        try {
            if (context == null) {
                context = DataCaptureContext.forLicenseKey(licenseKey);
                context.addListener(new DataCaptureContextListener() {
                    @Override
                    public void onStatusChanged(DataCaptureContext ctx, ContextStatus status) {
                        status("License/context status: " + status.getCode() + " valid=" + status.isValid()
                                + " " + status.getMessage());
                    }
                });

                BarcodeBatchSettings settings = new BarcodeBatchSettings();
                Set<Symbology> symbologies = new HashSet<>();
                symbologies.add(Symbology.EAN13_UPCA);
                symbologies.add(Symbology.EAN8);
                symbologies.add(Symbology.UPCE);
                symbologies.add(Symbology.CODE128);
                symbologies.add(Symbology.QR);
                settings.enableSymbologies(symbologies);

                batch = BarcodeBatch.forDataCaptureContext(context, settings);
                batch.addListener(new BarcodeBatchListener() {
                    @Override
                    public void onSessionUpdated(BarcodeBatch mode, BarcodeBatchSession session, FrameData frame) {
                        publish(session, frame);
                    }
                });
            }

            if (camera == null) {
                CameraSettings camSettings = BarcodeBatch.createRecommendedCameraSettings();
                camera = Camera.getCamera(CameraPosition.WORLD_FACING, camSettings);
                if (camera == null) {
                    camera = Camera.getDefaultCamera(camSettings);
                }
                if (camera == null) {
                    return status("FAIL: Scandit found no camera (getCamera(WORLD_FACING) and getDefaultCamera returned null)");
                }
                camera.addListener(new FrameSourceListener() {
                    @Override
                    public void onStateChanged(FrameSource source, FrameSourceState state) {
                        status("Camera state: " + state);
                    }

                    @Override
                    public void onFrameOutput(FrameSource source, FrameData frame) {
                        frameCount++;
                        if (frameCount == 1 || frameCount % 150 == 0) {
                            status("Frames received: " + frameCount + " (" + frame.getImageBuffer().getWidth()
                                    + "x" + frame.getImageBuffer().getHeight() + ", orientation "
                                    + frame.getOrientation() + ")");
                        }
                    }
                });
                context.setFrameSource(camera);
            }

            camera.switchToDesiredState(FrameSourceState.ON);
            batch.setEnabled(true);
            return status("Started: Scandit camera position=" + camera.getPosition());
        } catch (Throwable t) {
            Log.e(TAG, "start failed", t);
            return status("FAIL: " + t);
        }
    }

    public static synchronized void stop() {
        if (batch != null) batch.setEnabled(false);
        if (camera != null) camera.switchToDesiredState(FrameSourceState.OFF);
        status("Stopped");
    }

    private static void publish(BarcodeBatchSession session, FrameData frame) {
        try {
            int w = frame.getImageBuffer().getWidth();
            int h = frame.getImageBuffer().getHeight();
            JSONObject root = new JSONObject();
            root.put("w", w);
            root.put("h", h);
            root.put("orientation", frame.getOrientation());
            root.put("captureNs", toMonotonicNanos(frame.getTimestamp()));
            JSONArray arr = new JSONArray();
            for (Map.Entry<Integer, TrackedBarcode> e : session.getTrackedBarcodes().entrySet()) {
                TrackedBarcode tb = e.getValue();
                Quadrilateral q = tb.getLocation();
                JSONObject o = new JSONObject();
                o.put("id", tb.getIdentifier());
                o.put("data", tb.getBarcode().getData());
                o.put("symbology", String.valueOf(tb.getBarcode().getSymbology()));
                o.put("quad", quad(q));
                arr.put(o);
            }
            root.put("barcodes", arr);
            if (!session.getAddedTrackedBarcodes().isEmpty()) {
                for (TrackedBarcode tb : session.getAddedTrackedBarcodes()) {
                    Log.i(TAG, "NEW barcode " + tb.getBarcode().getData() + " " + tb.getBarcode().getSymbology()
                            + " at " + tb.getLocation());
                }
            }
            Listener l = listener;
            if (l != null) l.onBarcodes(root.toString());
        } catch (Throwable t) {
            Log.e(TAG, "publish failed", t);
        }
    }

    private static JSONArray quad(Quadrilateral q) throws Exception {
        JSONArray a = new JSONArray();
        for (Point p : new Point[]{q.getTopLeft(), q.getTopRight(), q.getBottomRight(), q.getBottomLeft()}) {
            a.put(p.getX());
            a.put(p.getY());
        }
        return a;
    }

    private static String status(String msg) {
        Log.i(TAG, msg);
        Listener l = listener;
        if (l != null) {
            try { l.onStatus(msg); } catch (Throwable ignored) {}
        }
        return msg;
    }
}
