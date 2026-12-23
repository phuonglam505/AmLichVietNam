using System.Runtime.InteropServices;

namespace AmLichDesktop.Services;

/// <summary>
/// Zero-dependency native Windows Location API (LocationApi.dll COM interop).
/// Uses GPS, Wi-Fi BSSID triangulation, Windows Default Location, or Microsoft's Location DB
/// without bundling the 25 MB WinRT SDK projection DLL.
/// </summary>
public static class WindowsLocationHelper
{
    private static readonly Guid ClsidLocation = new("E5B8E079-EE6D-4E33-A438-C87F2E959254");
    private static readonly Guid IidLatLongReport = new("7FED806D-0EF8-4F07-80AC-36A0BEAE3134");

    private enum LocationReportStatus
    {
        NotSupported = 0,
        Error = 1,
        AccessDenied = 2,
        Initializing = 3,
        Running = 4
    }

    [ComImport]
    [Guid("AB2ECE69-56D9-4F28-B525-DE1B0EE44237")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ILocation
    {
        void RegisterForReport(IntPtr pEvents, ref Guid reportType, uint dwRequestedReportInterval);
        void UnregisterForReport(ref Guid reportType);
        [PreserveSig]
        int GetReport(ref Guid reportType, [MarshalAs(UnmanagedType.Interface)] out ILocationReport? ppLocationReport);
        [PreserveSig]
        int GetReportStatus(ref Guid reportType, out LocationReportStatus pStatus);
        uint GetReportInterval(ref Guid reportType);
        void SetReportInterval(ref Guid reportType, uint millisecondsRequested);
        uint GetDesiredAccuracy(ref Guid reportType);
        void SetDesiredAccuracy(ref Guid reportType, uint desiredAccuracy);
        [PreserveSig]
        int RequestPermissions(IntPtr hParent, [MarshalAs(UnmanagedType.LPArray)] Guid[] pReportTypes, uint count, [MarshalAs(UnmanagedType.Bool)] bool fModal);
    }

    [ComImport]
    [Guid("C8B7F7EE-75D0-4DB9-B62D-7A0F369CA456")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ILocationReport
    {
        Guid GetSensorID();
        void GetTimestamp(out long pCreationTime);
        void GetValue(IntPtr pKey, IntPtr pValue);
    }

    [ComImport]
    [Guid("7FED806D-0EF8-4F07-80AC-36A0BEAE3134")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ILatLongReport : ILocationReport
    {
        new Guid GetSensorID();
        new void GetTimestamp(out long pCreationTime);
        new void GetValue(IntPtr pKey, IntPtr pValue);
        double GetLatitude();
        double GetLongitude();
        double GetErrorRadius();
        double GetAltitude();
        double GetAltitudeError();
    }

    public readonly record struct NativeLocationFix(double Latitude, double Longitude, double ErrorRadiusMeters);

    public static Task<NativeLocationFix?> TryGetLocationAsync(
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            object? comObj = null;
            ILocationReport? report = null;
            try
            {
                Type? locType = Type.GetTypeFromCLSID(ClsidLocation);
                if (locType is null) return (NativeLocationFix?)null;

                comObj = Activator.CreateInstance(locType);
                if (comObj is not ILocation location) return null;

                Guid reportGuid = IidLatLongReport;
                Guid[] requestGuids = [reportGuid];
                location.RequestPermissions(IntPtr.Zero, requestGuids, 1, fModal: false);

                // 1 = LOCATION_DESIRED_ACCURACY_HIGH
                try { location.SetDesiredAccuracy(ref reportGuid, 1); } catch { }

                DateTime deadline = DateTime.UtcNow + timeout;
                while (DateTime.UtcNow < deadline && !cancellationToken.IsCancellationRequested)
                {
                    int statusHr = location.GetReportStatus(ref reportGuid, out var status);
                    if (statusHr >= 0 && status == LocationReportStatus.Running)
                    {
                        int repHr = location.GetReport(ref reportGuid, out report);
                        if (repHr >= 0 && report is ILatLongReport latLong)
                        {
                            double lat = latLong.GetLatitude();
                            double lon = latLong.GetLongitude();
                            double errRadius = 0;
                            try { errRadius = latLong.GetErrorRadius(); } catch { }

                            if (!double.IsNaN(lat) && !double.IsNaN(lon) &&
                                lat >= -90 && lat <= 90 && lon >= -180 && lon <= 180 &&
                                (Math.Abs(lat) > 0.0001 || Math.Abs(lon) > 0.0001))
                            {
                                return new NativeLocationFix(lat, lon, errRadius);
                            }
                        }
                    }
                    else if (status is LocationReportStatus.AccessDenied or LocationReportStatus.NotSupported or LocationReportStatus.Error)
                    {
                        return null;
                    }

                    Thread.Sleep(200);
                }

                return null;
            }
            catch
            {
                return null;
            }
            finally
            {
                if (report is not null) Marshal.ReleaseComObject(report);
                if (comObj is not null) Marshal.ReleaseComObject(comObj);
            }
        }, cancellationToken);
    }
}
