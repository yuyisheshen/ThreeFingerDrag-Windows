using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ThreeFingerDrag {
  sealed class DragController {
    readonly Logger logger;
    readonly Func<bool> adminPrompt;
    bool down;
    bool textSelection;
    bool awaitingTextContinuation;
    DateTime last = DateTime.MinValue;
    DateTime textContinuationDeadline = DateTime.MinValue;
    double? lastX;
    double? lastY;
    double carryX;
    double carryY;
    int screenWidth = 1;
    int screenHeight = 1;
    const int StaleMilliseconds = 180;
    const int TextContinuationMilliseconds = 2000;
    public double Scale = 1.0;

    public DragController(Logger logger, Func<bool> adminPrompt) {
      this.logger = logger;
      this.adminPrompt = adminPrompt;
    }
    public bool IsDown { get { return down; } }

    public void Handle(List<TouchContact> contacts) {
      DateTime now = DateTime.UtcNow;
      last = now;
      if (contacts.Count != 3) {
        if (down && textSelection) BeginTextContinuation(now, "contacts=" + contacts.Count);
        else Release("contacts=" + contacts.Count);
        return;
      }

      double x = 0, y = 0;
      foreach (TouchContact contact in contacts) {
        x += contact.NX;
        y += contact.NY;
      }
      x /= 3;
      y /= 3;

      if (awaitingTextContinuation) {
        if (now >= textContinuationDeadline) {
          Release("text continuation timeout");
          return;
        }
        awaitingTextContinuation = false;
        lastX = x;
        lastY = y;
        carryX = carryY = 0;
        logger.Info("Text selection continued");
        return;
      }

      if (!down) {
        if (Native.ForegroundWindowRequiresElevation()) {
          lastX = lastY = null;
          carryX = carryY = 0;
          if (adminPrompt != null && adminPrompt()) {
            logger.Info("Admin permission prompt shown");
          }
          return;
        }
        down = true;
        textSelection = Native.IsTextSelectionCursor();
        screenWidth = Native.ScreenWidth;
        screenHeight = Native.ScreenHeight;
        lastX = x;
        lastY = y;
        logger.Info(textSelection
          ? "Three fingers down: text selection start"
          : "Three fingers down: drag start");
        Native.LeftDown();
        return;
      }
      if (!lastX.HasValue) {
        lastX = x;
        lastY = y;
        return;
      }

      double dx = (x - lastX.Value) * screenWidth * Scale + carryX;
      double dy = (y - lastY.Value) * screenHeight * Scale + carryY;
      int moveX = (int)Math.Round(dx);
      int moveY = (int)Math.Round(dy);
      carryX = dx - moveX;
      carryY = dy - moveY;
      lastX = x;
      lastY = y;
      if (moveX != 0 || moveY != 0) Native.MoveBy(moveX, moveY);
    }

    public void ReleaseIfStale() {
      if (!down) return;
      DateTime now = DateTime.UtcNow;
      if (awaitingTextContinuation) {
        if (now >= textContinuationDeadline) Release("text continuation timeout");
        return;
      }
      if (now - last <= TimeSpan.FromMilliseconds(StaleMilliseconds)) return;
      if (!textSelection) {
        Release("timeout");
        return;
      }
      BeginTextContinuation(last, "input timeout");
      if (now >= textContinuationDeadline) Release("text continuation timeout");
    }

    public void ForceRelease(string reason) { Release(reason); }

    void BeginTextContinuation(DateTime started, string reason) {
      if (awaitingTextContinuation) return;
      awaitingTextContinuation = true;
      textContinuationDeadline = started.AddMilliseconds(TextContinuationMilliseconds);
      lastX = lastY = null;
      carryX = carryY = 0;
      logger.Info("Text selection waiting for continuation: " + reason);
    }

    void Release(string reason) {
      if (!down) return;
      down = false;
      textSelection = false;
      awaitingTextContinuation = false;
      textContinuationDeadline = DateTime.MinValue;
      lastX = lastY = null;
      carryX = carryY = 0;
      logger.Info("Drag release: " + reason);
      Native.LeftUp();
    }
  }

  sealed class InputWindow : NativeWindow, IDisposable {
    readonly Logger logger;
    readonly DragController drag;
    readonly Action<string> statusSink;
    readonly Dictionary<IntPtr, HidDevice> devices = new Dictionary<IntPtr, HidDevice>();
    readonly Timer staleTimer = new Timer();
    IntPtr buffer = IntPtr.Zero;
    int capacity;
    int rawReports;
    DateTime lastStatus = DateTime.MinValue;
    bool disposed;
    public bool Enabled = true;

    public InputWindow(Logger logger, DragController drag, Action<string> statusSink) {
      this.logger = logger;
      this.drag = drag;
      this.statusSink = statusSink;
      CreateParams parameters = new CreateParams();
      parameters.Caption = "ThreeFingerDrag.Input";
      parameters.Parent = new IntPtr(-3);
      CreateHandle(parameters);
      staleTimer.Interval = 80;
      staleTimer.Tick += delegate {
        drag.ReleaseIfStale();
        if (!drag.IsDown) staleTimer.Stop();
      };
    }

    public void Register() {
      RAWINPUTDEVICE[] devices = new RAWINPUTDEVICE[1];
      devices[0].usUsagePage = 0x0D;
      devices[0].usUsage = 0x05;
      devices[0].dwFlags = Native.RIDEV_INPUTSINK | Native.RIDEV_DEVNOTIFY;
      devices[0].hwndTarget = Handle;
      if (!Native.RegisterRawInputDevices(devices, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE)))) {
        int error = Marshal.GetLastWin32Error();
        statusSink("Raw Input registration failed: " + error);
        logger.Error("RegisterRawInputDevices failed: " + error);
        return;
      }
      statusSink("Three-finger drag is enabled. Pause it to use native Windows three-finger gestures.");
      logger.Info("Registered HID touchpad Raw Input");
    }

    protected override void WndProc(ref Message message) {
      if (message.Msg == Native.WM_INPUT) {
        if (Enabled) HandleInput(message.LParam);
        else {
          drag.ForceRelease("paused");
          staleTimer.Stop();
        }
      } else if (message.Msg == Native.WM_INPUT_DEVICE_CHANGE && message.WParam.ToInt32() == Native.GIDC_REMOVAL) {
        HidDevice device;
        if (devices.TryGetValue(message.LParam, out device)) {
          device.Dispose();
          devices.Remove(message.LParam);
        }
      }
      base.WndProc(ref message);
    }

    void EnsureBuffer(int needed) {
      if (capacity >= needed) return;
      int next = Math.Max(needed, capacity == 0 ? 256 : capacity * 2);
      IntPtr replacement = Marshal.AllocHGlobal(next);
      if (buffer != IntPtr.Zero) Marshal.FreeHGlobal(buffer);
      buffer = replacement;
      capacity = next;
    }

    void HandleInput(IntPtr inputHandle) {
      uint size = 0;
      uint headerSize = (uint)Marshal.SizeOf(typeof(RAWINPUTHEADER));
      if (Native.GetRawInputData(inputHandle, Native.RID_INPUT, IntPtr.Zero, ref size, headerSize) != 0 || size == 0) return;
      EnsureBuffer((int)size);
      if (Native.GetRawInputData(inputHandle, Native.RID_INPUT, buffer, ref size, headerSize) == uint.MaxValue) {
        logger.Error("GetRawInputData failed: " + Marshal.GetLastWin32Error());
        return;
      }

      try {
        RAWINPUTHEADER header = (RAWINPUTHEADER)Marshal.PtrToStructure(buffer, typeof(RAWINPUTHEADER));
        if (header.dwType != Native.RIM_TYPEHID || header.hDevice == IntPtr.Zero) return;
        rawReports++;
        if (rawReports == 1) logger.Info("First raw HID report received");
        RAWHID hid = (RAWHID)Marshal.PtrToStructure(
          IntPtr.Add(buffer, Marshal.SizeOf(typeof(RAWINPUTHEADER))), typeof(RAWHID));

        HidDevice device;
        if (!devices.TryGetValue(header.hDevice, out device)) {
          device = HidDevice.Create(header.hDevice, logger);
          devices[header.hDevice] = device;
        }
        if (!device.Ok) {
          ThrottledStatus("HID data received, but finger coordinates could not be parsed. Reports: " + rawReports);
          return;
        }

        int offset = Marshal.SizeOf(typeof(RAWINPUTHEADER)) + Marshal.SizeOf(typeof(RAWHID));
        for (uint i = 0; i < hid.dwCount; i++) {
          List<TouchContact> contacts = device.Parse(
            IntPtr.Add(buffer, offset + (int)(i * hid.dwSizeHid)), (int)hid.dwSizeHid);
          if (contacts == null) continue;
          ThrottledRunningStatus(contacts.Count);
          drag.Handle(contacts);
          if (drag.IsDown && !staleTimer.Enabled) staleTimer.Start();
          if (!drag.IsDown && staleTimer.Enabled) staleTimer.Stop();
        }
      } catch (Exception exception) {
        logger.Error(exception.ToString());
        statusSink("Input processing failed. Copy the diagnostics for troubleshooting.");
      }
    }

    void ThrottledStatus(string text) {
      if ((DateTime.UtcNow - lastStatus).TotalMilliseconds < 800) return;
      lastStatus = DateTime.UtcNow;
      statusSink(text);
    }

    void ThrottledRunningStatus(int contactCount) {
      if ((DateTime.UtcNow - lastStatus).TotalMilliseconds < 800) return;
      lastStatus = DateTime.UtcNow;
      statusSink("Running. Contacts: " + contactCount + "; reports: " + rawReports);
    }

    public void Dispose() {
      if (disposed) return;
      disposed = true;
      staleTimer.Stop();
      staleTimer.Dispose();
      drag.ForceRelease("input disposed");
      foreach (HidDevice device in devices.Values) device.Dispose();
      devices.Clear();
      if (buffer != IntPtr.Zero) Marshal.FreeHGlobal(buffer);
      buffer = IntPtr.Zero;
      capacity = 0;
      DestroyHandle();
    }
  }

  sealed class HidDevice : IDisposable {
    const ushort DigitizerPage = 0x0D;
    const ushort GenericDesktopPage = 0x01;
    const ushort TipSwitch = 0x42;
    const ushort ContactIdentifier = 0x51;
    const ushort ContactCount = 0x54;
    const ushort X = 0x30;
    const ushort Y = 0x31;
    const int HidOk = 0x00110000;
    IntPtr preparsed;
    readonly List<FingerLink> links;
    readonly List<TouchContact> contacts = new List<TouchContact>(5);
    readonly ushort[] usages = new ushort[16];
    readonly Logger logger;
    bool disposed;
    public bool Ok;

    HidDevice(IntPtr preparsed, List<FingerLink> links, Logger logger, bool ok) {
      this.preparsed = preparsed;
      this.links = links;
      this.logger = logger;
      Ok = ok;
    }

    public static HidDevice Create(IntPtr handle, Logger logger) {
      logger.Diagnostic("Device: " + GetName(handle));
      uint size = 0;
      Native.GetRawInputDeviceInfo(handle, Native.RIDI_PREPARSEDDATA, IntPtr.Zero, ref size);
      if (size == 0) {
        logger.Error("No preparsed HID data");
        return new HidDevice(IntPtr.Zero, new List<FingerLink>(), logger, false);
      }

      IntPtr data = Marshal.AllocHGlobal((int)size);
      if (Native.GetRawInputDeviceInfo(handle, Native.RIDI_PREPARSEDDATA, data, ref size) == uint.MaxValue) {
        logger.Error("RIDI_PREPARSEDDATA failed");
        Marshal.FreeHGlobal(data);
        return new HidDevice(IntPtr.Zero, new List<FingerLink>(), logger, false);
      }

      HIDP_CAPS caps;
      int status = Native.HidP_GetCaps(data, out caps);
      if (status != HidOk) {
        logger.Error("HidP_GetCaps 0x" + status.ToString("X8"));
        Marshal.FreeHGlobal(data);
        return new HidDevice(IntPtr.Zero, new List<FingerLink>(), logger, false);
      }

      logger.Diagnostic("Caps UsagePage=0x" + caps.UsagePage.ToString("X2") +
        " Usage=0x" + caps.Usage.ToString("X2") + " Values=" + caps.NumberInputValueCaps);
      VC[] values = GetValueCaps(data, caps, logger);
      List<FingerLink> links = BuildLinks(values);
      logger.Info("Finger coordinate links: " + links.Count);
      return new HidDevice(data, links, logger, links.Count > 0);
    }

    public List<TouchContact> Parse(IntPtr report, int length) {
      contacts.Clear();
      foreach (FingerLink link in links) {
        bool tip;
        if (TryTip(report, length, link.Id, out tip) && !tip) continue;
        int x, y;
        if (!TryValue(report, length, GenericDesktopPage, link.Id, X, out x) ||
            !TryValue(report, length, GenericDesktopPage, link.Id, Y, out y)) continue;
        if (x == 0 && y == 0) continue;
        int id;
        TryValue(report, length, DigitizerPage, link.Id, ContactIdentifier, out id);
        contacts.Add(new TouchContact(id, x, y, link));
      }

      int count;
      if (logger.Verbose && contacts.Count == 0 &&
          TryValue(report, length, DigitizerPage, 0, ContactCount, out count) && count > 0) {
        logger.Diagnostic("ContactCount=" + count + " but parsed contacts=0");
      }
      return contacts.Count > 0 ? contacts : null;
    }

    bool TryValue(IntPtr report, int length, ushort page, ushort link, ushort usage, out int value) {
      uint raw;
      int status = Native.HidP_GetUsageValue(HIDP_REPORT_TYPE.HidP_Input,
        page, link, usage, out raw, preparsed, report, length);
      value = unchecked((int)raw);
      return status == HidOk;
    }

    bool TryTip(IntPtr report, int length, ushort link, out bool down) {
      uint count = (uint)usages.Length;
      int status = Native.HidP_GetUsages(HIDP_REPORT_TYPE.HidP_Input,
        DigitizerPage, link, usages, ref count, preparsed, report, length);
      down = false;
      if (status != HidOk) return false;
      for (int i = 0; i < count; i++) {
        if (usages[i] == TipSwitch) { down = true; break; }
      }
      return true;
    }

    static VC[] GetValueCaps(IntPtr data, HIDP_CAPS caps, Logger logger) {
      ushort count = caps.NumberInputValueCaps;
      if (count == 0) return new VC[0];
      VC[] values = new VC[count];
      int status = Native.HidP_GetValueCaps(HIDP_REPORT_TYPE.HidP_Input,
        values, ref count, data);
      if (status != HidOk) {
        logger.Error("HidP_GetValueCaps 0x" + status.ToString("X8"));
        return new VC[0];
      }
      VC[] result = new VC[count];
      Array.Copy(values, result, count);
      return result;
    }

    static List<FingerLink> BuildLinks(VC[] values) {
      List<ushort> ids = new List<ushort>();
      foreach (VC cap in values) {
        if (cap.LinkCollection != 0 &&
            (Has(cap, GenericDesktopPage, X) || Has(cap, GenericDesktopPage, Y)) &&
            !ids.Contains(cap.LinkCollection)) ids.Add(cap.LinkCollection);
      }
      ids.Sort();

      List<FingerLink> result = new List<FingerLink>();
      foreach (ushort id in ids) {
        VC? x = null, y = null;
        foreach (VC cap in values) {
          if (cap.LinkCollection == id && Has(cap, GenericDesktopPage, X)) x = cap;
          if (cap.LinkCollection == id && Has(cap, GenericDesktopPage, Y)) y = cap;
        }
        if (x.HasValue && y.HasValue) {
          result.Add(new FingerLink(id, x.Value.LogicalMin, x.Value.LogicalMax,
            y.Value.LogicalMin, y.Value.LogicalMax));
        }
      }
      return result;
    }

    static bool Has(VC cap, ushort page, ushort usage) {
      if (cap.UsagePage != page) return false;
      return cap.IsRange != 0
        ? usage >= cap.RangeUsageMin && usage <= cap.RangeUsageMax
        : cap.NotRangeUsage == usage;
    }

    static string GetName(IntPtr handle) {
      uint size = 0;
      Native.GetRawInputDeviceInfo(handle, Native.RIDI_DEVICENAME, IntPtr.Zero, ref size);
      if (size == 0) return "(unnamed)";
      IntPtr buffer = Marshal.AllocHGlobal((int)size * 2);
      try {
        return Native.GetRawInputDeviceInfo(handle, Native.RIDI_DEVICENAME, buffer, ref size) == uint.MaxValue
          ? "(name failed)"
          : (Marshal.PtrToStringUni(buffer) ?? string.Empty);
      } finally {
        Marshal.FreeHGlobal(buffer);
      }
    }

    public void Dispose() {
      if (disposed) return;
      disposed = true;
      if (preparsed != IntPtr.Zero) Marshal.FreeHGlobal(preparsed);
      preparsed = IntPtr.Zero;
      Ok = false;
    }
  }

  sealed class FingerLink {
    public readonly ushort Id;
    public readonly int X0, X1, Y0, Y1;
    public FingerLink(ushort id, int x0, int x1, int y0, int y1) {
      Id = id; X0 = x0; X1 = x1; Y0 = y0; Y1 = y1;
    }
  }

  struct TouchContact {
    public readonly int Id, X, Y;
    readonly FingerLink link;
    public TouchContact(int id, int x, int y, FingerLink link) {
      Id = id; X = x; Y = y; this.link = link;
    }
    public double NX { get { return Normalize(X, link.X0, link.X1); } }
    public double NY { get { return Normalize(Y, link.Y0, link.Y1); } }
    static double Normalize(int value, int min, int max) {
      if (max <= min) return value;
      double result = (double)(value - min) / (max - min);
      return result < 0 ? 0 : result > 1 ? 1 : result;
    }
  }

}
